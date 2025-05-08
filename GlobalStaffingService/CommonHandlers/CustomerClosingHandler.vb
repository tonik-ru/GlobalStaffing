Option Strict On

Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Net
Imports System.Security.Cryptography
Imports System.ServiceModel.Configuration
Imports System.Web.UI.WebControls
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.CustClosing
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports SumSub

<WorkingPeriod(60)>
Public Class CustomerClosingHandler
    Inherits CommonHandlerBase

    Protected Shared Shadows Logger As New Logger With {.Prefix = "CustomerClosing"}
    Private _apps As List(Of CustomerApp)
    Private _appBalances As Dictionary(Of Integer, CustomerBalance) = New Dictionary(Of Integer, CustomerBalance)()
    Private _custService As CustomerService
    Private _custClosingService As CustomerClosingService
    Private _transactionsService As TransactionsService
    Private dormantLastDate As DateTime
    Private Shared maxFeeFiat As Decimal

    Private Class CustomerClosingException
        Inherits Exception
        Public Sub New(message As String)
            MyBase.New(message)
        End Sub
    End Class

    Shared Sub New()
        maxFeeFiat = GlobalStaffing.Common.ConvertDecimal(ConfigurationManager.AppSettings.Item("CustomerClosingMaxTransactionFeeFiat"))
    End Sub
    Public Sub New()
        _custService = ServiceFactory.GetCustomerService()
        _transactionsService = ServiceFactory.GetTransactionsService()
        _custClosingService = ServiceFactory.GetCustomerClosingService()
        dormantLastDate = DateTime.MinValue
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        'Return
        Dim tasks = Await _custClosingService.GetPendingClosings().ConfigureAwait(False)

        For Each t In tasks
            Try
                t.LastError = Nothing
                Select Case t.ConfirmStatus
                    Case eCustomerClosingStatus.Step1
                        Await ProcessStep1(t).ConfigureAwait(False)
                    Case eCustomerClosingStatus.Step2
                        Await ProcessStep2(t).ConfigureAwait(False)
                    Case eCustomerClosingStatus.Step3
                        Await ProcessStep3(t).ConfigureAwait(False)
                    Case eCustomerClosingStatus.Step4
                        Await ProcessStep4(t).ConfigureAwait(False)
                    Case eCustomerClosingStatus.Step5
                        Await ProcessStep5(t).ConfigureAwait(False)
                    Case eCustomerClosingStatus.Step6
                        Await ProcessStep6(t).ConfigureAwait(False)
                    Case eCustomerClosingStatus.Step7
                        Await ProcessStep7(t).ConfigureAwait(False)
                    Case eCustomerClosingStatus.Step8
                        Await ProcessStep8(t).ConfigureAwait(False)
                    Case eCustomerClosingStatus.Step9
                        Await ProcessStep9(t).ConfigureAwait(False)
                End Select
            Catch ex As CustomerClosingException
                t.LastError = ex.Message
                _custClosingService.SaveAsync(t).GetAwaiter().GetResult()
            Catch ex As Exception
                Logger.Log("CustomerClosingHandler", New Exception($"Closing Id: {t.Id}, Step: {t.ConfirmStatus}", ex))
            End Try
        Next
        'Await CheckDormantCustomers(tasks).ConfigureAwait(False)
    End Function

    Private Async Function CheckDormantCustomers(tasks As List(Of CustomerClosing)) As Task
        If dormantLastDate >= Today Then Return
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spGetInactiveCustomers").ConfigureAwait(False)
        For Each R In dt.Select()
            Dim customerID = GlobalStaffing.Common.ConvertInteger(R("id"))
            If tasks.Exists(Function(x) x.CustomerId = customerID) Then Continue For
            Dim altInactiveDate As Date = GlobalStaffing.Common.ConvertDate(R("lastVisit")).AddMonths(6)
            Dim inactiveDate As Date = GlobalStaffing.Common.ConvertDate(R("inactiveDate"))
            If altInactiveDate.AddYears(1) < Now Then ' 6 months to  inactive + 12 months to dormant
                If altInactiveDate.AddMonths(30) < Now Then ' 18 months to dormant + 18 months to removal
                    Await AssignCustomerClosing(customerID).ConfigureAwait(False)
                Else
                    Await DustAccounts(customerID).ConfigureAwait(False)
                End If
            End If
        Next

    End Function

    Public Async Function AssignCustomerClosing(customerID As Integer, Optional preserveToPool As Boolean = True) As Task
        Dim apps = GetAppsForCustomer(customerID)
        Dim cc As New CustomerClosing() With {
            .Id = 0,
            .Dt = Now,
            .ConfirmStatus = 0,
            .CustomerId = customerID,
            .Details = New List(Of CustomerClosingDetails),
            .CreatedByUserId = 0,
            .GasStationBalanceFiat = 0,
            .GasStationTransactionId = 0,
            .EstimatedWithdrawalFeeFiat = 0
            }
        Await _custClosingService.SaveAsync(cc).ConfigureAwait(False)

        Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(ReservePoolMgr.GetCustomerClosingPoolId()).ConfigureAwait(False)

        For Each A In apps
            If Not String.IsNullOrEmpty(A.apiKey) OrElse (String.IsNullOrEmpty(A.secretKeyID) AndAlso String.IsNullOrEmpty(A.bbSecretKeyID)) Then Continue For
            If A.lockedType = eAppLockType.NftStorage Then Continue For

            Dim coin = CoinList.FindCoin(A.bankName, A.Network)
            Dim rw As ReserveWallet = Nothing
            If preserveToPool Then
                rw = pool.Wallets.FirstOrDefault(Function(x) x.Preferred > 0 AndAlso x.coinCode.ToLower = A.bankName.ToLower AndAlso x.network.ToLower = A.Network.ToLower)
                If rw Is Nothing Then rw = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = A.bankName.ToLower AndAlso x.network.ToLower = A.Network.ToLower)
            End If
            Dim preserveWallet = If(rw Is Nothing OrElse Not preserveToPool, coin.preserveWallet, rw.address)

            Dim d = New CustomerClosingDetails With {
                .CustomerClosingId = cc.Id,
                .CustomerAppId = A.ID,
                .WithdrawalAddress = preserveWallet
                }
            cc.Details.Add(d)
            Await _custClosingService.SaveDetailsAsync(d).ConfigureAwait(False)
        Next
        cc.ConfirmStatus = eCustomerClosingStatus.Step1

        Await _custClosingService.SaveAsync(cc).ConfigureAwait(False)

    End Function

    Private Async Function DustAccounts(customerID As Integer) As Task
        Dim apps = GetAppsForCustomer(customerID)
        Dim feeCache = New Dictionary(Of String, Decimal)
        Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(ReservePoolMgr.GetCustomerClosingPoolId()).ConfigureAwait(False)
        For Each A In apps
            If Not String.IsNullOrEmpty(A.apiKey) OrElse (String.IsNullOrEmpty(A.secretKeyID) AndAlso String.IsNullOrEmpty(A.bbSecretKeyID)) Then Continue For
            Dim ab = Await GetAppBalance(A).ConfigureAwait(False)
            ab.AmountFiat = Await CoinRates.ConvertAmountAsync(A.bankName, "USD", ab.AmountCoin).ConfigureAwait(False)

            If feeCache.ContainsKey(A.bankName.ToLower()) = False Then
                feeCache(A.bankName.ToLower()) = GasMgr.NetworkFeeV2(A.bankName, A.Network, eTransferSpeed.Fast)
            End If
            If ab.AmountFiat < feeCache(A.bankName.ToLower()) * 2 Then Continue For
            If ab.AmountCoinPending <> 0 Then Continue For
            Dim coin = CoinList.FindCoin(A.bankName, A.Network)

            Dim rw = pool.Wallets.FirstOrDefault(Function(x) x.Preferred > 0 AndAlso x.coinCode.ToLower = A.bankName.ToLower AndAlso x.network.ToLower = A.Network.ToLower)
            If rw Is Nothing Then rw = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = A.bankName.ToLower AndAlso x.network.ToLower = A.Network.ToLower)
            Dim preserveWallet = If(rw Is Nothing, coin.preserveWallet, rw.address)

            Await CreateTransferToExternal(A, New CustomerClosingDetails() With {.Id = 0, .WithdrawalAddress = preserveWallet}, "Dormant account preserve coins").ConfigureAwait(False)
        Next

    End Function

    Private Sub LoadAppsForCustomer(customerId As Integer)
        _apps = GetAppsForCustomer(customerId)
    End Sub

    Private Function GetAppsForCustomer(customerID As Integer) As List(Of CustomerApp)
        Return SessionBasket.Apps(customerID).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
    End Function


    'estimate fees and send funds to primary wallet if we dont have enough on gas account
    Private Async Function ProcessStep1(cc As CustomerClosing) As Task
        LoadAppsForCustomer(cc.CustomerId)

        If cc.EstimatedWithdrawalFeeFiat = 0 Then
            cc.EstimatedWithdrawalFeeFiat = EstimateWithdrawalFee(cc)
            Await UpdateWithdrawFee(cc).ConfigureAwait(False)
            Logger.Info("CustomerClosingHandler", $"ClosingId: {cc.Id}, EstimatedWithdrawalFeeFiat: {cc.EstimatedWithdrawalFeeFiat}")
        End If
        Dim feeFunds = SessionBasket.AvailableFeeFunds(cc.CustomerId)
        cc.GasStationBalanceFiat = CDec(feeFunds.Value) - CDec(feeFunds.Value2)
        Dim additionalFeeFundsNeeded = cc.EstimatedWithdrawalFeeFiat - cc.GasStationBalanceFiat
        If additionalFeeFundsNeeded > 0 Then
            Dim cust = Await _custService.GetById(cc.CustomerId).ConfigureAwait(False)
            Dim incomingWallet = GetPrimaryAccount(cust)
            Dim app = _apps.FirstOrDefault(Function(x) x.ID = incomingWallet.AppID)
            If app Is Nothing Then Throw New CustomerClosingException($"ClosingId: {cc.Id}, Primary app not found")
            Dim bal = Await GetAppBalance(app).ConfigureAwait(False)
            If bal.AmountCoin < additionalFeeFundsNeeded AndAlso cc.CreatedByUserId > 0 Then
                Await SendToPrimaryForGas(cc, additionalFeeFundsNeeded).ConfigureAwait(False)
                cc.GasStationTransactionId = Await CreateGasReplenishment(cc, cust, additionalFeeFundsNeeded).ConfigureAwait(False)
                Await _custClosingService.SaveAsync(cc).ConfigureAwait(False)
                Return
            End If

        End If

        cc.ConfirmStatus = eCustomerClosingStatus.Step2
        Await _custClosingService.SaveStatus(cc).ConfigureAwait(False)
    End Function

    'send funds to destination wallets
    Private Async Function ProcessStep2(cc As CustomerClosing) As Task
        If Await GasTransactionReady(cc).ConfigureAwait(False) = False Then Return
        LoadAppsForCustomer(cc.CustomerId)
        Dim cust = Await _custService.GetById(cc.CustomerId).ConfigureAwait(False)
        Dim incomingWallet = GetPrimaryAccount(cust)

        For Each d In cc.Details
            If d.TransactionId.HasValue Then Continue For
            'If d.TransactionId.HasValue Then
            '    Dim tx = Await _transactionsService.GetTransactionById(d.TransactionId.Value, cc.CustomerId).ConfigureAwait(False)
            '    If tx.confirmStatus <> eTransactionStatus.Cancelled Then
            '        Continue For
            '    End If
            'End If

            Dim app = _apps.FirstOrDefault(Function(x) x.ID = d.CustomerAppId)
            If app Is Nothing Then
                Logger.Log("CustomerClosingHandler", New Exception($"App not found. Id: {d.CustomerAppId}, CustomerId: {cc.CustomerId}"))
                Return
            End If

            If app.ID = incomingWallet.AppID Then Continue For

            Dim ab = Await GetAppBalance(app).ConfigureAwait(False)
            Dim amountCoin = ab.AmountCoin
            If amountCoin <= 0 OrElse ab.AmountFiat < 50 Then Continue For ' Customer pays transaction fee. send even if amount less than fee.
            'd.AmountCoin = amountCoin
            d.BalanceAmountCoin = amountCoin
            d.BalanceAmountFiat = Await CoinRates.ConvertAmountAsync(app.bankName, cust.fiatCode, amountCoin).ConfigureAwait(False)

            Await CreateTransferToExternal(app, d).ConfigureAwait(False)
        Next
        cc.ConfirmStatus = eCustomerClosingStatus.Step3
        Await _custClosingService.SaveStatus(cc).ConfigureAwait(False)
    End Function

    'check if all transactions finished
    Private Async Function ProcessStep3(cc As CustomerClosing) As Task
        If cc.Dt.AddMinutes(5) > DateTime.Now Then Return
        Dim allConfirmed = True
        Dim stepback = False
        Dim cust = Await _custService.GetById(cc.CustomerId).ConfigureAwait(False)
        Dim incomingWallet = GetPrimaryAccount(cust)

        For Each d In cc.Details
            If d.TransactionId.HasValue = False Then Continue For
            If d.CustomerAppId = incomingWallet.AppID AndAlso (d.TransactionId.HasValue = False OrElse d.TransactionId.Value = 0) Then Continue For
            Dim tx = Await _transactionsService.GetTransactionById(d.TransactionId.Value, cc.CustomerId).ConfigureAwait(False)
            If tx Is Nothing Then Continue For ' dusting transaction was deleted due to zero wallet balance
            If tx.confirmStatus = eTransactionStatus.Complete Then
                d.AmountCoin = tx.toAmount
                d.AmountFiat = tx.toAmountFiat
                Dim pl = ParametersList.Create("id", d.Id) _
                    .Add("amountCoin", d.AmountCoin) _
                    .Add("amountFiat", d.AmountFiat)

                Await SaveCustomerClosingDetailsAsync(pl).ConfigureAwait(False)
            ElseIf tx.confirmStatus = eTransactionStatus.Cancelled Then
                stepback = True
                'allConfirmed = False
                'TODO move wallet to reserve pool if closing transaction was cancelled and log this
            Else
                allConfirmed = False
            End If
        Next
        'If stepback Then
        '    cc.ConfirmStatus = eCustomerClosingStatus.Step2
        '    Await _custClosingService.SaveStatus(cc).ConfigureAwait(False)
        '    Return
        'End If
        If Not allConfirmed Then Return

        LoadAppsForCustomer(cc.CustomerId)

        For Each d In cc.Details
            If d.TransactionId.HasValue Then Continue For

            Dim app = _apps.FirstOrDefault(Function(x) x.ID = d.CustomerAppId)
            If app Is Nothing Then
                Logger.Log("CustomerClosingHandler", New Exception($"App not found. Id: {d.CustomerAppId}, CustomerId: {cc.CustomerId}"))
                Return
            End If

            Dim ab = Await GetAppBalance(app).ConfigureAwait(False)
            Dim amountCoin = ab.AmountCoin
            If amountCoin <= 0 Then Continue For ' Customer pays transaction fee. send even if amount less than fee.
            'd.AmountCoin = amountCoin

            Await CreateTransferToExternal(app, d).ConfigureAwait(False)
            Return
        Next


        Logger.Info("CustomerClosingHandler", $"Closing Id: {cc.Id}. All txs finished")
        cc.ConfirmStatus = eCustomerClosingStatus.Step4
        Await _custClosingService.SaveStatus(cc).ConfigureAwait(False)
    End Function

    Private Async Function ProcessStep4(cc As CustomerClosing) As Task
        Dim br = SessionBasket.AvailableFeeFunds(cc.CustomerId)
        Dim balanceRest = CDec(br.Value) - CDec(br.Value2)

        If balanceRest > 0 Then
            LoadAppsForCustomer(cc.CustomerId)
            Await CreateTransferOfAvailableFeeFunds(cc, balanceRest).ConfigureAwait(False)
        End If

        cc.ConfirmStatus = eCustomerClosingStatus.Step5
        Await _custClosingService.SaveStatus(cc).ConfigureAwait(False)
    End Function
    Private Async Function ProcessStep5(cc As CustomerClosing) As Task
        'LoadAppsForCustomer(cc.CustomerId)
        Try
            Dim dsProfiles = Await SessionBasket.ProfilesForCustomerAsync(cc.CustomerId).ConfigureAwait(False)
            For Each R As DataRow In dsProfiles.Tables(0).Rows
                Await DeleteProfile(GlobalStaffing.Common.ConvertInteger(R("id"))).ConfigureAwait(False)
            Next
            Logger.Info("CustomerClosingHandler", $"Closing Id: {cc.Id}. All profiles marked deleted")
            cc.ConfirmStatus = eCustomerClosingStatus.Step6
            Await _custClosingService.SaveStatus(cc).ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("CustomerClosingHandler.ProcessStep5", ex)
        End Try
        SessionBasket.ResetProfilesForCustomer(cc.CustomerId)

    End Function
    Private Async Function ProcessStep6(cc As CustomerClosing) As Task
        Try

            Dim accList = Await GetCustomerAccounts(cc.CustomerId).ConfigureAwait(False)
            For Each acc In accList
                Await DeleteCustomerAccount(GlobalStaffing.Common.ConvertInteger(acc("id"))).ConfigureAwait(False)
            Next
            Logger.Info("CustomerClosingHandler", $"Closing Id: {cc.Id}. All wallets marked deleted")
            cc.ConfirmStatus = eCustomerClosingStatus.Step7
            Await _custClosingService.SaveStatus(cc).ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("CustomerClosingHandler.ProcessStep6", ex)
        End Try
    End Function

    Private Async Function ProcessStep7(cc As CustomerClosing) As Task
        Try
            Dim ScheduleList = Await SessionBasket.DepositScheduleAsync(cc.CustomerId).ConfigureAwait(False)
            For Each R In ScheduleList.Select
                Await DeleteDepositSchedule(GlobalStaffing.Common.ConvertInteger(R("id"))).ConfigureAwait(False)
            Next
            If ScheduleList.Rows.Count > 0 Then
                Logger.Info("CustomerClosingHandler", $"Closing Id: {cc.Id}. All deposit schedules marked deleted")
            Else
                Logger.Info("CustomerClosingHandler", $"Closing Id: {cc.Id}. Deposit schedules not found")
            End If
            cc.ConfirmStatus = eCustomerClosingStatus.Step8
            Await _custClosingService.SaveStatus(cc).ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("CustomerClosingHandler.ProcessStep7", ex)
        End Try

    End Function

    Private Async Function ProcessStep8(cc As CustomerClosing) As Task
        Try
            LoadAppsForCustomer(cc.CustomerId)
            For Each A In _apps
                Await DeleteCustomerApp(A.ID, A.groupID).ConfigureAwait(False)
            Next
            Logger.Info("CustomerClosingHandler", $"Closing Id: {cc.Id}. All customer apps marked deleted")
            cc.ConfirmStatus = eCustomerClosingStatus.Step9
            Await _custClosingService.SaveStatus(cc).ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("CustomerClosingHandler.ProcessStep8", ex)
        End Try
    End Function
    Private Async Function ProcessStep9(cc As CustomerClosing) As Task
        Try
            Await SumSubDelete(cc).ConfigureAwait(False)

            Await DeleteCustomer(cc.CustomerId).ConfigureAwait(False)

            cc.ConfirmStatus = eCustomerClosingStatus.Finished
            Await _custClosingService.SaveStatus(cc).ConfigureAwait(False)
            Logger.Info("CustomerClosingHandler", $"Closing Id: {cc.Id}. Customer marked deleted")
        Catch ex As Exception
            Logger.Log("CustomerClosingHandler.ProcessStep9", ex)
        End Try

    End Function

    Private Async Function GasTransactionReady(cc As CustomerClosing) As Task(Of Boolean)
        If cc.GasStationTransactionId.HasValue = False OrElse cc.GasStationTransactionId.Value = 0 Then Return True
        Dim T = Await _transactionsService.GetTransactionById(cc.GasStationTransactionId.Value, cc.CustomerId).ConfigureAwait(False)
        If T.confirmStatus = eTransactionStatus.Complete OrElse T.confirmStatus = eTransactionStatus.Cancelled Then Return True
        Return False
    End Function


    Private Async Function SumSubDelete(cc As CustomerClosing) As Task
        Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetUnusedApplicant", {New SqlParameter("@customerID", cc.CustomerId)}).ConfigureAwait(False)
        Dim applicantID As String = GlobalStaffing.Common.ConvertString(dt.Rows(0)("applicantID"))
        If String.IsNullOrEmpty(applicantID) Then Return
        Dim appToken = ConfigurationManager.AppSettings.Item("sumSubToken")
        Dim appSecret = ConfigurationManager.AppSettings.Item("subSubSecret")
        Dim sumSubClient As SumSubClient = New SumSubClient(appToken, appSecret, ("0" = ConfigurationManager.AppSettings.Item("sumSubEnv")))
        Try
            Await sumSubClient.ChangingTopLevelInfoAsync(applicantID, delete:=True).ConfigureAwait(False)
        Catch ex As Exception
            If ex.Message.IndexOf($"Applicant with id {applicantID} not found") >= 0 Then Return
            Throw New Exception("Error when deleting sumsub applicant", ex)
        End Try
    End Function

    Private Async Function DeleteCustomer(id As Integer) As Task
        Dim pl1 = ParametersList.Create("id", id) _
            .Add("versionStamp", 0) _
            .Add("reserveID", -1)

        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveCustomer", pl1).ConfigureAwait(False)
    End Function

    Private Async Function DeleteCustomerApp(id As Integer, groupID As Integer) As Task
        Dim pl1 = ParametersList.Create("id", id) _
            .Add("customerID", 0) _
            .Add("groupID", groupID)

        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveCustomerApp", pl1).ConfigureAwait(False)
    End Function

    Private Async Function DeleteDepositSchedule(id As Integer) As Task
        Dim pl1 = ParametersList.Create("id", id) _
            .Add("updateBy", DBNull.Value) _
            .Add("fromAppID", 0)

        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveDepositSchedule", pl1).ConfigureAwait(False)
    End Function

    Private Async Function DeleteCustomerAccount(id As Integer) As Task
        Dim pl1 = ParametersList.Create("id", id) _
            .Add("customerID", DBNull.Value) _
            .Add("typeID", 0)

        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveCustomerAccount", pl1).ConfigureAwait(False)
    End Function

    Private Async Function GetCustomerAccounts(id As Integer) As Task(Of DataRow())
        Dim pl1 = ParametersList.Create("id", id)
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "select id from customerAccount where customerID=@id and deleteDate is null;", pl1).ConfigureAwait(False)
        Return dt.Select()
    End Function

    Private Async Function DeleteProfile(id As Integer) As Task
        Dim pl1 = ParametersList.Create("id", id) _
            .Add("versionStamp", DBNull.Value) _
            .Add("type", -1)

        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveProfile", pl1).ConfigureAwait(False)

    End Function

    Private Function GetPrimaryAccount(cust As Customer) As Account
        Dim incomingWallet = cust.Accounts.FirstOrDefault(Function(x) x.Type = eAccountType.IncomeWallet)
        Return incomingWallet
    End Function

    Private Async Function SendToPrimaryForGas(cc As CustomerClosing, amount As Decimal) As Task(Of Boolean)
        Dim cust = Await _custService.GetById(cc.CustomerId).ConfigureAwait(False)

        Dim incomingWallet = GetPrimaryAccount(cust)
        If incomingWallet Is Nothing Then
            Throw New ApplicationException($"Deposit wallet not found for Customer Id: {cc.CustomerId}")
        End If

        Dim existingsTxs = Await FindGasReplenishmentTransactions(cc, incomingWallet.Address).ConfigureAwait(False)
        If existingsTxs.Any() Then Return True

        'first we try to find USDC-ETH wallet
        Dim bestWallet = Await FindBestWalletForGas(cust, amount, True).ConfigureAwait(False)
        If bestWallet Is Nothing Then
            If amount < 50 Then amount = 50
            bestWallet = Await FindBestWalletForGas(cust, amount, False).ConfigureAwait(False)
        End If

        If bestWallet Is Nothing Then
            Logger.Log("CustomerClosingHandler", New Exception($"No wallet found for Gas. CustomerId: {cust.ID}"))
            Return False
        End If
        Dim transactionId = Await CreateTransferToPrimary(cc, bestWallet, cust, amount).ConfigureAwait(False)
        Return True
    End Function

    Private Async Function CreateGasReplenishment(cc As CustomerClosing, cust As Customer, amount As Decimal) As Task(Of Integer)
        Dim incomingWallet = GetPrimaryAccount(cust)
        Dim dstProfile = (Await SessionBasket.ProfilesForCustomerAsync(cust.ID).ConfigureAwait(False)).Tables(0).Select("incomingTransfer=1").Select(Function(x) New DestinationProfile(x)).First()

        Dim pl1 = ParametersList.Create("id", 0) _
            .Add("customerID", cust.ID) _
            .Add("fromWallet", incomingWallet.Address) _
            .Add("toWallet", cust.FeeServiceWallet) _
            .Add("fromCoinCode", incomingWallet.CoinCode()) _
            .Add("toCoinCode", incomingWallet.CoinCode()) _
            .Add("toAmount", amount) _
            .Add("fromNetwork", incomingWallet.Network()) _
            .Add("network", incomingWallet.Network()) _
            .Add("type", eTransactionType.ServiceReplenish) _
            .Add("confirmStatus", eTransactionStatus.Pending) _
            .Add("confirmDate", Now) _
            .Add("destinationProfileID", dstProfile.ID) _
            .Add("transactionSpeeed", eTransferSpeed.Immediate) _
            .Add("toAmountFixed", True) _
            .Add("createBy", DBNull.Value) _
            .Add("notes", $"Closing: {cc.Id} Send to gas account")

        If String.IsNullOrEmpty(incomingWallet.bbWallet) = False Then
            pl1.Add("fromWalletBB", incomingWallet.bbWallet)
        End If
        Dim bbW = Await WalletPoolMgr.bbWallet(cust.FeeServiceWallet, incomingWallet.CoinCode).ConfigureAwait(False)
        If bbW IsNot Nothing Then
            pl1.Add("toWalletBB", bbW.BBaddress)
        End If

        Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1.ToArray).ConfigureAwait(False)
        Dim transactionId = dt.Rows(0).Field(Of Integer)("id")


        Return transactionId
    End Function

    Private Async Function FindBestWalletForGas(cust As Customer, amount As Decimal, onlyUsdc As Boolean) As Task(Of Account)
        For Each w In cust.Accounts.Where(Function(x) (x.Type = eAccountType.StorageWallet Or x.Type = eAccountType.IncomeWallet) AndAlso ((x.CoinCode() = "USDC" AndAlso x.Network() = CryptoCoin.NetworkEth And onlyUsdc) Or onlyUsdc = False))
            Dim app = _apps.First(Function(x) x.ID = w.AppID)
            Dim cb = Await GetAppBalance(app).ConfigureAwait(False)
            If cb.AmountFiat > amount Then
                Return w
            End If
        Next
        Return Nothing
    End Function

    Private Async Function CreateTransferToPrimary(cc As CustomerClosing, acc As Account, customer As Customer, amount As Decimal) As Task(Of Integer)
        Dim incomingWallet = GetPrimaryAccount(customer)
        Dim dstProfile = (Await SessionBasket.ProfilesForCustomerAsync(customer.ID).ConfigureAwait(False)).Tables(0).Select("incomingTransfer=1").Select(Function(x) New DestinationProfile(x)).First()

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
            .Add("fromAmountFiat", amount) _
            .Add("toAmount", amount) _
            .Add("toAmountFixed", True) _
            .Add("createBy", DBNull.Value) _
            .Add("confirmStatus", eTransactionStatus.Pending) _
            .Add("notes", $"Closing: {cc.Id} Send to Primary wallet")

        If String.IsNullOrEmpty(incomingWallet.bbWallet) = False Then
            pl1.Add("toWalletBB", incomingWallet.bbWallet)
        End If
        If String.IsNullOrEmpty(acc.bbWallet) = False Then
            pl1.Add("fromWalletBB", acc.bbWallet)
        End If

        Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1.ToArray).ConfigureAwait(False)
        Dim transactionId = dt.Rows(0).Field(Of Integer)("id")


        Return transactionId
    End Function

    Private Async Function GetGasStationCustomerID(address As String, coin As CryptoCoin) As Task(Of Integer)
        Dim pl1 = ParametersList.Create("bankId", address) _
            .Add("bankName", coin.CoinCode) _
            .Add("network", coin.Network)
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spFindCustomerApp", pl1).ConfigureAwait(False)
        Return GlobalStaffing.Common.ConvertInteger(dt.Rows(0)("customerID"))
    End Function

    Private Async Function CreateTransferOfAvailableFeeFunds(cc As CustomerClosing, amount As Decimal) As Task
        Dim cust = Await _custService.GetById(cc.CustomerId).ConfigureAwait(False)
        Dim gasStation = Await GetGasStationCustomerID(cust.FeeServiceWallet, cust.Coin).ConfigureAwait(False)
        'Dim C = Await _custService.GetById(gasStation).ConfigureAwait(False)
        Dim Profiles = Await SessionBasket.ProfilesForCustomerAsync(gasStation).ConfigureAwait(False)
        Dim iProfile = GlobalStaffing.Common.ConvertInteger(Profiles.Tables(0).Select("incomingTransfer=1").FirstOrDefault()("id"))
        Dim apps = _apps.Where(Function(y) y.bankName.ToLower() = cust.Coin.CoinCode.ToLower() AndAlso y.Network.ToLower() = cust.Coin.Network.ToLower())
        Dim det = cc.Details.FirstOrDefault(Function(x) apps.Select(Function(z) z.ID).Contains(x.CustomerAppId))


        Dim pl1 = ParametersList.Create("id", 0) _
           .Add("customerID", gasStation) _
           .Add("type", eTransactionType.Vendor) _
           .Add("destinationProfileID", iProfile) _
           .Add("fromWallet", cust.FeeServiceWallet) _
           .Add("toWallet", det.WithdrawalAddress) _
           .Add("fromCoinCode", cust.Coin.CoinCode) _
           .Add("toCoinCode", cust.Coin.CoinCode) _
           .Add("fromNetwork", cust.Coin.Network()) _
           .Add("network", cust.Coin.Network()) _
           .Add("transactionSpeeed", eTransferSpeed.Immediate) _
           .Add("fromAmount", amount) _
           .Add("fromAmountFixed", True) _
           .Add("createBy", DBNull.Value) _
           .Add("confirmStatus", eTransactionStatus.Pending) _
           .Add("notes", $"Closing account {cust.Name}, gas refund")

        Dim bbW = Await WalletPoolMgr.bbWallet(cust.FeeServiceWallet, cust.Coin.CoinCode).ConfigureAwait(False)
        If bbW IsNot Nothing Then
            pl1.Add("fromWalletBB", bbW.BBaddress)
        End If

        Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1.ToArray).ConfigureAwait(False)
        Await PendingTransactionHandler.InsertTransactionFeeAsync(cc.CustomerId, 0, 0, -amount, -amount, eTransactrionFeeType.AccountClosing, "", 0, 0).ConfigureAwait(False)
        'dt.Rows(0).Field(Of Integer)("id")
        cc.ConfirmStatus = eCustomerClosingStatus.Step5
    End Function

    Private Async Function CreateTransferToExternal(app As CustomerApp, det As CustomerClosingDetails, Optional notes As String = "") As Task
        Dim dstProfile = (Await SessionBasket.ProfilesForCustomerAsync(app.customerID).ConfigureAwait(False)).Tables(0).Select("incomingtransfer=1").Select(Function(x) New DestinationProfile(x)).First()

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
            .Add("fromAmountFixed", True) _
            .Add("toAmount", det.BalanceAmountCoin) _
            .Add("toAmountFiat", det.BalanceAmountFiat) _
            .Add("createBy", DBNull.Value) _
            .Add("confirmStatus", eTransactionStatus.Pending) _
            .Add("notes", If(String.IsNullOrEmpty(notes), $"Customer closing", notes))
        If String.IsNullOrEmpty(app.bbWallet) = False Then
            pl1.Add("fromWalletBB", app.bbWallet)
        End If

        Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1.ToArray).ConfigureAwait(False)
        Dim transactionId = dt.Rows(0).Field(Of Integer)("id")
        det.TransactionId = transactionId

        If det.Id > 0 Then

            Await _custClosingService.SaveDetailsAsync(det).ConfigureAwait(False)

            Logger.Info("CustomerClosingHandler", $"Created tx id: {det.TransactionId}, CustomerClosing Id: {det.CustomerClosingId}, Amount: -100")
        Else
            Logger.Info("CustomerClosingHandler", $"Created tx id: {det.TransactionId}, Dusting dormant , Amount: -100")
        End If
    End Function

    Private Async Function FindGasReplenishmentTransactions(cc As CustomerClosing, primaryWallet As String) As Task(Of List(Of Transaction))
        Dim pl = ParametersList.Create("customerID", cc.CustomerId) _
            .Add("type", eTransactionType.VendorAutoPay) _
            .Add("fromDt", cc.Dt) _
            .Add("toWallet", primaryWallet)

        Dim ds = Await DB.ExecuteDSAsync(CN, "spGetTransactions", pl).ConfigureAwait(False)
        Dim txs = ds.Tables(0).Select("confirmStatus not in(2,3)").Select(Function(x) New Transaction(Nothing, x)) _
            .Where(Function(x) x.notes IsNot Nothing AndAlso x.notes.Contains($"Closing: {cc.Id} Send to Primary wallet")) _
            .ToList()
        Return txs
    End Function

    Private Function EstimateWithdrawalFee(cc As CustomerClosing) As Decimal
        Dim totalFeeFiat = 0D

        For Each d In cc.Details
            Dim app = _apps.FirstOrDefault(Function(x) x.ID = d.CustomerAppId)
            If Not String.IsNullOrEmpty(app.apiKey) Then Continue For
            Dim feeFiat = GasMgr.NetworkFeeV2(app.bankName, app.Network, eTransferSpeed.Immediate)
            ' cc.CreatedByUserId = 0 means customer closing was automatically initiated by the service
            If cc.CreatedByUserId = 0 AndAlso feeFiat > maxFeeFiat Then Throw New Exception("Current transaction fee too much")
            totalFeeFiat += feeFiat
        Next

        Return totalFeeFiat
    End Function

    Private Async Function UpdateWithdrawFee(cc As CustomerClosing) As Task(Of CustomerClosing)
        Dim pl = ParametersList.Create("id", cc.Id) _
            .Add("estimatedWithdrawalFeeFiat", cc.EstimatedWithdrawalFeeFiat)
        Await _custClosingService.SaveAsync(pl).ConfigureAwait(False)
        Return cc
    End Function

    Private Async Function SaveCustomerClosingDetailsAsync(pl As ParametersList) As Task(Of DataTable)
        Return Await DB.ExecuteDTAsyncV2(CN, "spSaveCustomerClosingDetails", pl).ConfigureAwait(False)
    End Function

    Private Async Function GetAppBalance(app As CustomerApp) As Task(Of CustomerBalance)
        Dim cb As CustomerBalance = Nothing
        If _appBalances.TryGetValue(app.ID, cb) Then Return cb

        cb = Await _custService.GetAvailableBalanceAsync(app.customerID, app.bankID, app.bankName, False).ConfigureAwait(False)
        cb.AmountFiat = Await CoinRates.ConvertAmountAsync(app.bankName, "USD", cb.AmountCoin).ConfigureAwait(False)
        _appBalances(app.ID) = cb
        Return cb
    End Function
End Class
