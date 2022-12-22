Option Strict On

Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Net
Imports System.Security.Cryptography
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.CustClosing
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto

<WorkingPeriod(60)>
Public Class CustomerClosingHandler
    Inherits CommonHandlerBase

    Private _apps As List(Of CustomerApp)
    Private _appBalances As Dictionary(Of Integer, CustomerBalance) = New Dictionary(Of Integer, CustomerBalance)()
    Private _custService As CustomerService
    Private _custClosingService As CustomerClosingService
    Private _transactionsService As TransactionsService

    Public Sub New()
        _custService = ServiceFactory.GetCustomerService()
        _transactionsService = ServiceFactory.GetTransactionsService()
        _custClosingService = ServiceFactory.GetCustomerClosingService()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Dim tasks = Await _custClosingService.GetPendingClosings()

        For Each t In tasks
            Try
                If t.ConfirmStatus = eCustomerClosingStatus.Step1 Then Await ProcessStep1(t)
                If t.ConfirmStatus = eCustomerClosingStatus.Step2 Then Await ProcessStep2(t)
                If t.ConfirmStatus = eCustomerClosingStatus.Step3 AndAlso t.Dt.AddMinutes(5) < DateTime.Now Then Await ProcessStep3(t)
                If t.ConfirmStatus = eCustomerClosingStatus.Step4 Then Await ProcessStep4(t)
            Catch ex As Exception
                Logger.Log("CustomerClosingHandler", $"Closing Id: {t.Id}, Error: {Environment.NewLine}{ex}")
            End Try
        Next

        Throw New NotImplementedException()
    End Function

    Private Sub LoadAppsForCustomer(customerId As Integer)
        _apps = SessionBasket.Apps(customerId).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
    End Sub

    'send funds to primary wallet if we dont have enough on gas account
    Private Async Function ProcessStep1(cc As CustomerClosing) As Task
        LoadAppsForCustomer(cc.CustomerId)

        If cc.EstimatedWithdrawalFeeFiat = 0 Then
            cc.EstimatedWithdrawalFeeFiat = EstimateWithdrawalFee(cc)
            Await UpdateWithdrawFee(cc)
            Logger.Info("CustomerClosingHandler", $"ClosingId: {cc.Id}, EstimatedWithdrawalFeeFiat: {cc.EstimatedWithdrawalFeeFiat}")
        End If

        Dim additionalFeeFundsNeeded = cc.EstimatedWithdrawalFeeFiat - cc.GasStationBalanceFiat
        If additionalFeeFundsNeeded > 0 Then
            If Not Await SendToPrimaryForGas(cc, additionalFeeFundsNeeded) Then
                Return
            End If
        End If

        cc.ConfirmStatus = eCustomerClosingStatus.Step2
        Await _custClosingService.SaveStatus(cc)
    End Function

    'send funds to destination wallets
    Private Async Function ProcessStep2(cc As CustomerClosing) As Task
        LoadAppsForCustomer(cc.CustomerId)

        For Each d In cc.Details
            If d.TransactionId.HasValue Then Continue For

            Dim app = _apps.FirstOrDefault(Function(x) x.ID = d.CustomerAppId)
            If app Is Nothing Then
                Logger.Log("CustomerClosingHandler", $"App not found. Id: {d.CustomerAppId}, CustomerId: {cc.CustomerId}")
                Return
            End If

            Dim ab = Await GetAppBalance(app)
            Dim amountCoin = ab.AmountCoin
            If amountCoin <= 0 Then Continue For

            Await CreateTransferToExternal(app, d)
        Next
        cc.ConfirmStatus = eCustomerClosingStatus.Step3
        Await _custClosingService.SaveStatus(cc)
    End Function

    'check if all transactions finished
    Private Async Function ProcessStep3(cc As CustomerClosing) As Task
        Dim allConfirmed = True

        For Each d In cc.Details
            Dim tx = Await _transactionsService.GetTransactionById(d.TransactionId.Value, cc.CustomerId)
            If tx.confirmStatus = eTransactionStatus.Complete Then
                d.AmountCoin = tx.fromAmount
                d.AmountFiat = tx.fromAmountFiat
                Dim pl = ParametersList.Create("id", d.Id) _
                    .Add("amountCoin", d.AmountCoin) _
                    .Add("amountFiat", d.AmountFiat)

                Await SaveCustomerClosingDetailsAsync(pl)
            Else
                allConfirmed = False
            End If
        Next

        If Not allConfirmed Then Return

        Logger.Info("CustomerClosingHandler", $"Closing Id: {cc.Id}. All txs finished")
        cc.ConfirmStatus = eCustomerClosingStatus.Step4
        Await _custClosingService.SaveStatus(cc)
    End Function

    Private Async Function ProcessStep4(cc As CustomerClosing) As Task
        Dim br = SessionBasket.AvailableFeeFunds(cc.CustomerId)
        Dim balanceRest = CDec(br.Value) - CDec(br.Value2)

        If balanceRest > 0 Then
            Await CreateTransferOfAvailableFeeFunds(cc, balanceRest)
            Await _custClosingService.SaveStatus(cc)
        End If

    End Function

    Private Function GetPrimaryAccount(cust As Customer) As Account
        Dim incomingWallet = cust.Accounts.FirstOrDefault(Function(x) x.Type = eAccountType.IncomeWallet)
        Return incomingWallet
    End Function

    Private Async Function SendToPrimaryForGas(cc As CustomerClosing, amount As Decimal) As Task(Of Boolean)
        Dim cust = Await _custService.GetById(cc.CustomerId)

        Dim incomingWallet = GetPrimaryAccount(cust)
        If incomingWallet Is Nothing Then
            Throw New ApplicationException($"Deposit wallet not found for Customer Id: {cc.CustomerId}")
        End If

        Dim existingsTxs = Await FindGasReplenishmentTransactions(cc, incomingWallet.Address)
        If existingsTxs.Any() Then Return True

        'first we try to find USDC-ETH wallet
        Dim bestWallet = Await FindBestWalletForGas(cust, amount, True)
        If bestWallet Is Nothing Then
            bestWallet = Await FindBestWalletForGas(cust, amount, False)
        End If

        If bestWallet Is Nothing Then
            Logger.Log("CustomerClosingHandler", $"No wallet found for Gas. CustomerId: {cust.ID}")
            Return False
        End If

        Dim transactionId = Await CreateTransferToPrimary(bestWallet, cust, amount)
        Return True
    End Function

    Private Async Function FindBestWalletForGas(cust As Customer, amount As Decimal, onlyUsdc As Boolean) As Task(Of Account)
        For Each w In cust.Accounts.Where(Function(x) x.Type = eAccountType.StorageWallet AndAlso ((x.CoinCode() = "USDC" AndAlso x.Network() = CryptoCoin.NetworkEth And onlyUsdc) Or onlyUsdc = False))
            Dim app = _apps.First(Function(x) x.ID = w.AppID)
            Dim cb = Await GetAppBalance(app)
            If cb.AmountFiat > amount Then
                Return w
            End If
        Next
        Return Nothing
    End Function

    Private Async Function CreateTransferToPrimary(acc As Account, customer As Customer, amount As Decimal) As Task(Of Integer)
        Dim incomingWallet = GetPrimaryAccount(customer)
        Dim dstProfile = (Await SessionBasket.ProfilesForCustomerAsync(customer.ID)).Tables(0).Select().Select(Function(x) New DestinationProfile(x)).First()

        Dim pl1 = ParametersList.Create("id", 0) _
            .Add("customerID", customer.ID) _
            .Add("type", eTransactionType.VendorAutoPay) _
            .Add("destinationProfileID", dstProfile.ID) _
            .Add("fromWallet", acc.Address) _
            .Add("toWallet", incomingWallet.Address) _
            .Add("fromCoinCode", acc.CoinCode()) _
            .Add("toCoinCode", incomingWallet.CoinCode()) _
            .Add("fromNetwork", acc.Network()) _
            .Add("network", incomingWallet.Network()) _
            .Add("transactionSpeeed", eTransferSpeed.Immediate) _
            .Add("toAmount", amount) _
            .Add("toAmountFixed", True) _
            .Add("createBy", DBNull.Value) _
            .Add("confirmStatus", eTransactionStatus.Pending) _
            .Add("notes", $"Send to Primary wallet")

        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveTransaction", pl1)
        Dim transactionId = dt.Rows(0).Field(Of Integer)("id")


        Return transactionId
    End Function

    Private Async Function CreateTransferOfAvailableFeeFunds(cc As CustomerClosing, amount As Decimal) As Task
        'Dim pl1 = ParametersList.Create("id", 0) _
        '   .Add("customerID", cc.CustomerId) _
        '   .Add("type", eTransactionType.VendorAutoPay) _
        '   .Add("destinationProfileID", dstProfile.ID) _
        '   .Add("fromWallet", acc.Address) _
        '   .Add("toWallet", incomingWallet.Address) _
        '   .Add("fromCoinCode", acc.CoinCode()) _
        '   .Add("toCoinCode", incomingWallet.CoinCode()) _
        '   .Add("fromNetwork", acc.Network()) _
        '   .Add("network", incomingWallet.Network()) _
        '   .Add("transactionSpeeed", eTransferSpeed.Immediate) _
        '   .Add("toAmount", amount) _
        '   .Add("toAmountFixed", True) _
        '   .Add("createBy", DBNull.Value) _
        '   .Add("confirmStatus", eTransactionStatus.Pending) _
        '   .Add("notes", $"Send to Primary wallet")

        'Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveTransaction", pl1)
        ''dt.Rows(0).Field(Of Integer)("id")
        'cc.ConfirmStatus = eCustomerClosingStatus.Step5
    End Function

    Private Async Function CreateTransferToExternal(app As CustomerApp, det As CustomerClosingDetails) As Task
        Dim dstProfile = (Await SessionBasket.ProfilesForCustomerAsync(app.customerID)).Tables(0).Select().Select(Function(x) New DestinationProfile(x)).First()

        'Dim ab = Await GetAppBalance(app)
        'Dim amount = ab.AmountCoin
        'Dim amountFiat = Await CoinRates.GetAmountFromCoinAsync(app.bankName, "USD", amount)

        Dim pl1 = ParametersList.Create("id", 0) _
            .Add("customerID", app.customerID) _
            .Add("type", eTransactionType.AccountClosing) _
            .Add("destinationProfileID", dstProfile.ID) _
            .Add("fromWallet", app.bankID) _
            .Add("toWallet", det.WithdrawalAddress) _
            .Add("fromCoinCode", app.bankName) _
            .Add("toCoinCode", app.bankName) _
            .Add("fromNetwork", app.Network) _
            .Add("network", app.Network) _
            .Add("transactionSpeeed", eTransferSpeed.Immediate) _
            .Add("fromAmount", -100) _
            .Add("createBy", DBNull.Value) _
            .Add("confirmStatus", eTransactionStatus.Pending) _
            .Add("notes", $"Customer closing")

        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveTransaction", pl1)
        Dim transactionId = dt.Rows(0).Field(Of Integer)("id")
        det.TransactionId = transactionId

        Dim pl = ParametersList.Create("id", det.Id) _
            .Add("transactionId", det.TransactionId)

        Await SaveCustomerClosingDetailsAsync(pl)

        Logger.Info("CustomerClosingHandler", $"Created tx id: {det.TransactionId}, CustomerClosing Id: {det.CustomerClosingId}, Amount: {det.AmountCoin}")
    End Function

    Private Async Function FindGasReplenishmentTransactions(cc As CustomerClosing, primaryWallet As String) As Task(Of List(Of Transaction))
        Dim pl = ParametersList.Create("customerID", cc.CustomerId) _
            .Add("type", eTransactionType.VendorAutoPay) _
            .Add("fromDt", cc.Dt) _
            .Add("toWallet", primaryWallet)

        Dim ds = Await DB.ExecuteDSAsync(CN, "spGetTransactions", pl)
        Dim txs = ds.Tables(0).Select().Select(Function(x) New Transaction(Nothing, x)) _
            .Where(Function(x) x.notes IsNot Nothing AndAlso x.notes.Contains("Send to Primary wallet")) _
            .ToList()
        Return txs
    End Function

    Private Function EstimateWithdrawalFee(cc As CustomerClosing) As Decimal
        Dim totalFeeFiat = 0D

        For Each d In cc.Details
            Dim app = _apps.FirstOrDefault(Function(x) x.ID = d.CustomerAppId)
            totalFeeFiat += GasMgr.NetworkFeeV2(app.bankName, app.Network, eTransferSpeed.Immediate)
        Next

        Return totalFeeFiat
    End Function

    Private Async Function UpdateWithdrawFee(cc As CustomerClosing) As Task(Of CustomerClosing)
        Dim pl = ParametersList.Create("id", cc.Id) _
            .Add("estimatedWithdrawalFeeFiat", cc.EstimatedWithdrawalFeeFiat)
        Await SaveCustomerClosingDetailsAsync(pl)
        Return cc
    End Function

    'Private Async Function SaveCustomerClosingDetailsAsync(d As CustomerClosingDetails) As Task(Of CustomerClosingDetails)
    '    Dim pl = ParametersList.Create("id", d.Id) _
    '        .Add("customerClosingId", d.CustomerClosingId) _
    '        .Add("amountCoin", d.AmountCoin) _
    '        .Add("amountFiat", d.AmountFiat) _
    '        .Add("withdrawalAddress", d.WithdrawalAddress) _
    '        .Add("transactionId", d.TransactionId) _
    '        .Add("balanceAmountCoin", d.BalanceAmountCoin) _
    '        .Add("balanceAmountFiat", d.BalanceAmountFiat) _
    '        .Add("customerAppId", d.CustomerAppId) _
    '        .Add("confirmStatus", d.ConfirmStatus)

    '    Dim r = Await DB.ExecuteDTAsyncV2(CN, "spSaveCustomerClosingDetails", pl)
    '    d.Id = r.Rows(0).Field(Of Integer)("id")
    '    Return d
    'End Function

    Private Function SaveCustomerClosingDetailsAsync(pl As ParametersList) As Task
        Return DB.ExecuteDTAsyncV2(CN, "spSaveCustomerClosingDetails", pl)
    End Function

    Private Async Function GetAppBalance(app As CustomerApp) As Task(Of CustomerBalance)
        Dim cb As CustomerBalance = Nothing
        If _appBalances.TryGetValue(app.ID, cb) Then Return cb

        cb = Await _custService.GetAvailableBalanceAsync(app.customerID, app.bankID, app.bankName, False)
        _appBalances(app.ID) = cb
        Return cb
    End Function
End Class
