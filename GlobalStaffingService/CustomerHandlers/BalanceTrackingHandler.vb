Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.extListOfCryptoCoin
Imports GlobalStaffingService

'<DailyStartTime("2 am")>
<WorkingPeriod(300, 300)>
Public Class BalanceTrackingHandler
    Inherits HandlerBase

    'Protected PlaidAccounts As IEnumerable(Of PlaidAccount)
    'Protected PlaidTokens As IEnumerable(Of PlaidToken)
    'Protected Deposits As IEnumerable(Of SendWyreDeposit)
    Private profileID As Integer
    Private _msgService As MessagesService

    Public Sub New()
        _msgService = ServiceFactory.GetMessagesService()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try
            profileID = 0
            For Each W In Wallets
                If Service1.isPaused(CustomerID) Then Return
                Select Case W.typeID
                    'Case GlobalStaffing.eAccountType.StorageWallet ', GlobalStaffing.eAccountType.InterestWalet
                    '    ' code is implemented in StorageBalance handler
                    '    Continue For
                    '    'Await ProcessWallet(CustomerID, W, Coins.FirstOrDefault(Function(x) x.CoinCode = W.CoinCode), CN).ConfigureAwait(False)
                    Case GlobalStaffing.eAccountType.Bank
                        If W.balanceLastCheckDt.AddDays(1) < Now Then
                            Await ProcessBank(CustomerID, W, CN).ConfigureAwait(False)
                        End If
                    Case GlobalStaffing.eAccountType.Exchange
                        If W.balanceLastCheckDt.AddMinutes(30) < Now Then
                            Await ProcessExchange(CustomerID, W, CN).ConfigureAwait(False)
                        End If
                    Case GlobalStaffing.eAccountType.DebitCard
                        If W.balanceLastCheckDt.AddMinutes(30) < Now AndAlso Customer.ActiveStatus = Customer.eActiveStatus.Active Then
                            Await ProcessDebitCard(CustomerID, W, CN).ConfigureAwait(False)
                        End If
                        'Case eAccountType.IncomeWallet, eAccountType.StorageWallet
                        '    If (Not String.IsNullOrEmpty(W.App.secretKeyID) AndAlso Not String.IsNullOrEmpty(W.address)) OrElse
                        '        (Not String.IsNullOrEmpty(W.App.bbSecretKeyID) AndAlso Not String.IsNullOrEmpty(W.bbAddress)) Then
                        '        Await CheckWalletBalance(W).ConfigureAwait(False)
                        '    End If
                End Select
            Next

            For Each App In Apps
                If String.IsNullOrEmpty(App.apiKey) AndAlso App.plaidID = 0 AndAlso
                    ((Not String.IsNullOrEmpty(App.secretKeyID) OrElse App.Provider = eNetworkProvider.Wyre) OrElse (Not String.IsNullOrEmpty(App.bbSecretKeyID) AndAlso Not String.IsNullOrEmpty(App.bbWallet))) AndAlso
                    App.InvestTypeID = eInvestAccountType.Unknown AndAlso Not String.IsNullOrEmpty(App.bankName) AndAlso
                    Not String.IsNullOrEmpty(App.Network) Then

                    Dim W As CustomerAccount = Wallets.FirstOrDefault(Function(x) x.appGroupID = App.groupID)
                    If (Not String.IsNullOrEmpty(App.secretKeyID) AndAlso Not String.IsNullOrEmpty(App.bankID)) OrElse
                        (Not String.IsNullOrEmpty(App.bbSecretKeyID) AndAlso Not String.IsNullOrEmpty(App.bbWallet)) Then
                        Await CheckWalletBalance(App, W, Apps.Where(Function(x) Not String.IsNullOrEmpty(x.bbWallet) AndAlso x.bbWallet.ToLower = App.bbWallet.ToLower AndAlso x.bankName.ToLower = App.bankName.ToLower AndAlso x.ID <> App.ID).ToList).ConfigureAwait(False)
                    End If

                End If
            Next


            'Dim dsDeposits = Await GlobalStaffing.SessionBasket.DepositSendWyreAsync(CustomerID).ConfigureAwait(False)
            'PlaidAccounts = dsDeposits.Tables(2).Select.Select(Function(x) New PlaidAccount(x))
            'PlaidTokens = dsDeposits.Tables(1).Select.Select(Function(x) New PlaidToken(x, PlaidAccounts))
            'Deposits = dsDeposits.Tables(0).Select.Select(Function(x) New SendWyreDeposit(x, PlaidTokens))

            'Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBalanceTrakers", {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            'If dt.Rows.Count > 0 Then
            '    Dim Trackers = dt.Select.Select(Function(x) New BalanceTracker(x))
            '    For Each T In Trackers
            '        If T.lastCheckDt.Date < Today Then
            '            Await ProcessTracker(T).ConfigureAwait(False)
            '        End If
            '    Next

            'End If
        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("BalanceTrackingHandler.RunAsync", ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Shared lostGoodnessCache As New Dictionary(Of Integer, Date)
    Private Async Function CheckWalletBalance(A As CustomerApp, W As CustomerAccount, anotherApps As IEnumerable(Of CustomerApp)) As Task

        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@g", A.groupID))
        Dim DT = Await DB.ExecuteTextDTAsync(CN, "SELECT isnull(max(id),0) FROM transactions with (nolock) where fromGroupID=@g or toGroupID=@g", pList.ToArray, False).ConfigureAwait(False)
        Dim lastTxID = CInt(DT.Rows(0)(0))
        pList.Clear()
        pList.Add(New SqlParameter("@cid", CustomerID))
        pList.Add(New SqlParameter("@a", A.bankID))
        pList.Add(New SqlParameter("@c", A.bankName))
        pList.Add(New SqlParameter("@p", 1))
        DT = Await DB.ExecuteTextDTAsync(CN, "SELECT * FROM ftAvailableBalanaceV2 (@cid,@a,@c,@p)", pList.ToArray, False).ConfigureAwait(False)
        Dim dbAmount As Decimal = GlobalStaffing.Common.ConvertDecimal(DT.Rows(0)("amountCoin"))
        Dim dbPending As Decimal = GlobalStaffing.Common.ConvertDecimal(DT.Rows(0)("amountCoinPending")) +
                                   GlobalStaffing.Common.ConvertDecimal(DT.Rows(0)("toAmountCoinPending"))
        If anotherApps?.Count > 0 Then
            For Each App In anotherApps
                pList.Clear()
                pList.Add(New SqlParameter("@cid", CustomerID))
                pList.Add(New SqlParameter("@a", App.bankID))
                pList.Add(New SqlParameter("@c", App.bankName))
                pList.Add(New SqlParameter("@p", 1))
                DT = Await DB.ExecuteTextDTAsync(CN, "SELECT * FROM ftAvailableBalanaceV2 (@cid,@a,@c,@p)", pList.ToArray, False).ConfigureAwait(False)
                dbAmount += GlobalStaffing.Common.ConvertDecimal(DT.Rows(0)("amountCoin"))
                dbPending += GlobalStaffing.Common.ConvertDecimal(DT.Rows(0)("amountCoinPending")) +
                                   GlobalStaffing.Common.ConvertDecimal(DT.Rows(0)("toAmountCoinPending"))
            Next
        End If

        Dim address As String = A.bankID
        Dim coinCode As String = A.bankName
        Dim network As String = A.Network
        If Not String.IsNullOrEmpty(A.bbWallet) Then
            address = A.bbWallet
            coinCode = A.bbCoinCode
            network = "BB"
        End If
        Dim coin As CryptoCoin
        Try
            coin = Coins.FindCoin(coinCode, network)
        Catch ex As Exception
            Throw New Exception($"Error getting coin {coinCode}:{network} for appID:{A?.ID} / accID:{W?.ID}", ex)
        End Try
        Dim bcAmount As Decimal
        If coin IsNot Nothing Then

            For i = 1 To 5
                Try
                    bcAmount = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    Exit For
                Catch ex As Exception
                    If i = 5 Then
                        Throw
                    End If
                End Try
                Await Task.Delay(500).ConfigureAwait(False)
            Next
            Dim lastBlockNumber = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(coin).ConfigureAwait(False)
            Dim isGood = bcAmount = dbAmount OrElse bcAmount = (dbAmount + dbPending)

            If Not isGood AndAlso Not lostGoodnessCache.ContainsKey(A.ID) Then
                lostGoodnessCache(A.ID) = Now
            ElseIf isGood Then
                lostGoodnessCache.Remove(A.ID)
            End If

            If isGood OrElse lostGoodnessCache(A.ID).AddMinutes(8) < Now Then
                pList.Clear()
                pList.Add(New SqlParameter("@id", -1))
                pList.Add(New SqlParameter("@appID", A.ID))
                If W IsNot Nothing Then pList.Add(New SqlParameter("@accountID", W.ID))
                pList.Add(New SqlParameter("@blockchainBalance", bcAmount))
                pList.Add(New SqlParameter("@dbBalance", dbAmount))
                pList.Add(New SqlParameter("@dbPending", dbPending))
                pList.Add(New SqlParameter("@lastTxID", lastTxID))
                pList.Add(New SqlParameter("@lastBlockNumber", CLng(lastBlockNumber)))
                Dim dtSave As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBalanceTracking", pList.ToArray()).ConfigureAwait(False)
                If CInt(dtSave.Rows(0)("changed")) > 0 AndAlso CInt(dtSave.Rows(0)("isGood")) = 0 Then
                    Dim message As String = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") & " - Wallet balance changed to unsync. customerID: " & CustomerID & ", accID: " & If(W Is Nothing, "", W.ID.ToString) & ", appID: " & A.ID & ", address: " & address & ", coin: " & coin.CoinCode
                    If bcAmount < (dbAmount + dbPending) Then
                        message &= ", blockchain amount LESS than db"
                    Else
                        message &= ", blockchain amount GREATER than db"
                    End If
                    _msgService.EnqueueMessage(eTelegramDestination.BbaMonitor, message)
                End If
            End If
        End If

    End Function

    Friend Shared Async Function ProcessWallet(CustomerID As Integer, W As CustomerAccount, Coin As GlobalStaffingCrypto.CryptoCoin, CN As SqlConnection) As Task
        Dim errText As String = Nothing
        Try
            Dim B = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.App.bankID, Coin).ConfigureAwait(False)
            Dim amount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(Coin.CoinCode, "USD", CDec(B) / CDec(Math.Pow(10, Coin.Decimals))).ConfigureAwait(False)

            Dim entry As New BalanceTrackerEntry With {
                    .ID = -1,
                    .createDate = Now,
                    .currency = Coin.CoinCode,
                    .accountID = W.ID,
                    .amountFiat = amount,
                    .amountCoin = CDec(B) / CDec(Math.Pow(10, Coin.Decimals)),
                    .pending = False
                    }

            Dim DT As DataTable = Await SaveEntry(CustomerID, entry, CN).ConfigureAwait(False)
            If DT.Rows(0).Item("changed") = 1 Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, W.App.bankID, W.CoinCode)
            End If
        Catch ex As Exception
            errText = ex.ToString()
        End Try

        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", W.ID))
        pList.Add(New SqlParameter("@lastCheckDt", Now))
        If Not String.IsNullOrEmpty(errText) Then
            pList.Add(New SqlParameter("@lastError", errText))
        End If
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBalanceResult", pList.ToArray()).ConfigureAwait(False)

    End Function

    Friend Async Function ProcessBank(CustomerID As Integer, W As CustomerAccount, CN As SqlConnection) As Task
        SubTask.Enter("ProcessBank")
        Try
            Dim errText As String = Nothing
            Try
                Dim Plaid As PlaidToken = PlaidTokens.FirstOrDefault(Function(x) x.ID = W.plaidID)
                Dim client As New PlaidApiClient.ApiClient(GlobalStaffing.PlaidTokenController.PlaidEnv, GlobalStaffing.PlaidTokenController.client_id, GlobalStaffing.PlaidTokenController.Secret(), GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY)
                Dim accounts As PlaidApiClient.Models.ListAccountsResponse = Nothing

                accounts = client.GetBalances(Plaid.accessToken)
                If accounts IsNot Nothing Then
                    Dim acc As PlaidAccount = Plaid.Accounts.FirstOrDefault
                    If acc IsNot Nothing Then
                        Dim account = accounts.accounts.FirstOrDefault(Function(x) x.mask.ToLower = If(acc.maskCustom = "", acc.mask, acc.maskCustom).ToLower)
                        Dim currentBalance As Decimal = 0
                        If account IsNot Nothing AndAlso account.balances IsNot Nothing Then
                            If account.balances.available > 0 Then
                                currentBalance = account.balances.available
                            Else
                                currentBalance = account.balances.current
                            End If
                        End If

                        Dim entry As New BalanceTrackerEntry With {
                    .ID = -1,
                    .createDate = Now,
                    .currency = "",
                    .accountID = W.ID,
                    .amountFiat = currentBalance,
                    .amountCoin = currentBalance,
                    .pending = False
                    }

                        Dim DT As DataTable = Await SaveEntry(CustomerID, entry, CN).ConfigureAwait(False)
                        If DT.Rows(0).Item("changed") = 1 Then
                            GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, "plaid" & W.plaidID.ToString, W.CoinCode)
                        End If
                    End If
                    IO.File.AppendAllText("c:\log\plaidHit.txt", Now & " - balanceTracker - " & CustomerID & ": " & W.name & vbCrLf)
                End If
            Catch ex As Exception
                errText = ex.ToString()
            End Try

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", W.ID))
            pList.Add(New SqlParameter("@lastCheckDt", Now))
            If Not String.IsNullOrEmpty(errText) Then
                pList.Add(New SqlParameter("@lastError", errText))
            End If
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBalanceResult", pList.ToArray()).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Friend Async Function ProcessExchange(CustomerID As Integer, W As CustomerAccount, CN As SqlConnection) As Task
        SubTask.Enter("ProcessExchange")
        Try

            Dim errText As String = Nothing
            Try
                Dim exchangeID As GlobalStaffingCrypto.ExchangeService.Exchange = W.App.exchangeID

                Dim ec As New GlobalStaffingCrypto.ExchangeService.TokensExchangeServiceClient()
                Dim res As GlobalStaffingCrypto.ExchangeService.GetBalancesResult = ec.GetBalances(New GlobalStaffingCrypto.ExchangeService.GetBalancesRequest _
                                                                                                With {.Exchange = exchangeID,
                                                                                                      .ExchangeApi = New GlobalStaffingCrypto.ExchangeService.ExchangeApi With {.ApiKey = W.App.apiKey, .ApiSecret = W.App.SecretKey, .Email = W.App.Tag},
                                                                                                      .Proxy = New GlobalStaffingCrypto.ExchangeService.ProxyAccount With {.RawData = W.App.proxy}
                                                                                                })
                Dim changesMade As Boolean = False
                Dim dateStamp As DateTime = Now
                For Each a As GlobalStaffingCrypto.ExchangeService.BalanceInfo In res.Balances
                    Dim Coin As GlobalStaffingCrypto.CryptoCoin = Coins.FindCoin(a.Asset, If(a.Asset.ToLower = "btc", "btc", "eth"))
                    If Coin IsNot Nothing Then
                        Dim currentBalance As Decimal = a.Balance
                        If Coin.CoinCode = "USDC" Then 'add USD amount to it as well
                            Dim b = res.Balances.FirstOrDefault(Function(x) x.Asset = "USD")
                            If b IsNot Nothing Then
                                currentBalance += b.Balance
                            End If
                        End If
                        Dim amount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(Coin.CoinCode, "USD", currentBalance).ConfigureAwait(False)

                        Dim entry As New BalanceTrackerEntry With {
                        .ID = -1,
                        .createDate = dateStamp,
                        .currency = Coin.CoinCode,
                        .accountID = W.ID,
                        .amountFiat = amount,
                        .amountCoin = currentBalance,
                        .pending = False
                        }

                        Dim DT As DataTable = Await SaveEntry(CustomerID, entry, CN).ConfigureAwait(False)
                        If DT.Rows(0).Item("changed") = 1 Then
                            changesMade = True
                        End If
                    End If
                Next
                If changesMade Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, W.App.apiKey, W.CoinCode)
                End If
            Catch ex As Exception
                If ex.Message.Contains("TES: ") Then
                    errText = ex.Message
                Else
                    errText = ex.ToString()
                End If
            End Try

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", W.ID))
            pList.Add(New SqlParameter("@lastCheckDt", Now))
            If Not String.IsNullOrEmpty(errText) Then
                pList.Add(New SqlParameter("@lastError", errText))
            End If
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBalanceResult", pList.ToArray()).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try

    End Function

    Friend Async Function ProcessDebitCard(CustomerID As Integer, W As CustomerAccount, CN As SqlConnection) As Task
        SubTask.Enter("ProcessDebitCard")
        Try

            Dim errText As String = Nothing
            Try
                Dim ec As New GlobalStaffingCrypto.ExchangeService.TokensExchangeServiceClient()
                Dim res As GlobalStaffingCrypto.ExchangeService.GetTransactionHistoryResponse = ec.GetBitPayCardTransactionHistory(New GlobalStaffingCrypto.ExchangeService.GetBitPayCardTransactionHistoryRequest _
                                                                With {.Id = W.App.cardExternalID,
                                                                        .RawData = W.App.apiKey,
                                                                        .StartDate = Today.AddDays(-10),
                                                                        .EndDate = Today})
                Dim changesMade As Boolean = False
                Dim dateStamp As DateTime = Now
                Dim currentBalance As Decimal = res.Data.CurrentCardBalance
                Dim entry As New BalanceTrackerEntry With {
                        .ID = -1,
                        .createDate = dateStamp,
                        .currency = "USD",
                        .accountID = W.ID,
                        .amountFiat = currentBalance,
                        .amountCoin = currentBalance,
                        .pending = False
                        }

                Dim DT As DataTable = Await SaveEntry(CustomerID, entry, CN).ConfigureAwait(False)
                If DT.Rows(0).Item("changed") = 1 Then
                    changesMade = True

                    'find last charge
                    If res.Data.TransactionList IsNot Nothing AndAlso res.Data.TransactionList.Count > 0 Then
                        Dim ignoreList As New List(Of GlobalStaffingCrypto.ExchangeService.TransactionInfo1)
                        Dim goodList As New List(Of GlobalStaffingCrypto.ExchangeService.TransactionInfo1)
                        For Each x As GlobalStaffingCrypto.ExchangeService.TransactionInfo1 In res.Data.TransactionList
                            If ignoreList.Contains(x) Then
                                Continue For
                            ElseIf x.Type = "SE" Then
                                'ignore authorization void
                                ignoreList.AddRange(res.Data.TransactionList.Where(Function(z) z.Type = "BO" AndAlso x.Time = z.Time AndAlso x.Amount * -1 = z.Amount))
                                'ignore authoriaztion
                                ignoreList.AddRange(res.Data.TransactionList.Where(Function(z) z.Type = "AU" AndAlso x.Timestamp = z.Timestamp AndAlso x.Amount = z.Amount AndAlso x.Merchant.Name = z.Merchant.Name))
                            End If
                            If x.Amount < 0 Then 'debit
                                goodList.Add(x)
                            End If
                        Next

                        If goodList.Count > 0 Then
                            Dim tran = goodList.First
                            If tran.Merchant.Name.ToLower.Contains("deny code") Then
                                Dim index = tran.Merchant.Name.LastIndexOf("<br>")
                                Notifications.SendCardDeclineNotification(Me.Customer.themeURL, CustomerID, tran.Merchant.Name.Substring(0, index - 1), FormatCurrency(tran.Amount * -1))
                            Else
                                Notifications.SendCardChargeNotification(Me.Customer.themeURL, CustomerID, tran.Merchant.Name, FormatCurrency(tran.Amount * -1))
                            End If
                        End If
                    End If
                End If

                If changesMade Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, W.App.apiKey, W.CoinCode)
                End If

                If currentBalance > 0 AndAlso W.App.autoReplinish AndAlso W.App.autoReplinishMinTrigger >= currentBalance Then
                    If (Await PendingTransactionHandler.AllowToProceed(CN, CustomerID).ConfigureAwait(False)) = True Then
                        Logger.Info("BalanceTrackingHandler.ProcessDebitCard", "SUCCES - funding debit card " & W.ToString & " - customerid: " & W.customerID & " - balance: " & currentBalance & " / trigger: " & W.App.autoReplinishMinTrigger)
                        Await FundDebitCard(W, W.App.autoReplinishAmount).ConfigureAwait(False)
                    End If
                End If

            Catch ex As Exception
                errText = ex.Message
            End Try

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", W.ID))
            pList.Add(New SqlParameter("@lastCheckDt", Now))
            If Not String.IsNullOrEmpty(errText) Then
                pList.Add(New SqlParameter("@lastError", errText))
            End If
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBalanceResult", pList.ToArray()).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try

    End Function


    Private Async Function FundDebitCard(W As CustomerAccount, Amount As Decimal) As Task(Of Boolean)
        SubTask.Enter("FundDebitCard")
        Try
            Dim defaultProfile As String = "BitPay Debit " & W.name & " (" & W.App.bankID & ")"
            Dim rows = SessionBasket.ProfilesForCustomerAsync(CustomerID).GetAwaiter.GetResult.Tables(0).Select("name='" & defaultProfile & "'")
            If rows.Count = 0 Then
                Return False
            End If

            Dim app = SessionBasket.Apps(Customer.ID).Select("id=" & Customer.EntryWallet.AppID)(0)
            Dim walletFrom As New Account With {.Type = Customer.EntryWallet.Type, .AppID = app("id"), .Address = app("bankID").ToString, .bbWallet = app("bbWallet").ToString}
            Dim walletTo As New Account With {.Type = W.typeID, .AppID = W.appID}
            walletFrom.Coins.Add(New AccountCoin With {.coinCode = Customer.EntryWallet.CoinCode, .network = app("network").ToString.ToUpper})
            walletTo.Coins.Add(New AccountCoin With {.coinCode = W.CoinCode, .network = "ETH"})

            Dim Profile As DestinationProfile = New DestinationProfile(rows(0))
            'TODO Nick - refactor code to search coins by network
            Dim CoinFrom = Customer.AllCoins.FirstOrDefault(Function(x) x.Value.CoinCode.ToLower = walletFrom.CoinCode.ToLower AndAlso x.Value.Network.ToLower = walletFrom.Network.ToLower).Value

            Dim coinCode As String = If(walletTo.CoinCode = "USD" OrElse walletTo.CoinCode = "", "USDC", walletTo.CoinCode)  'needed for debit Visa card, as its USD
            Dim CoinTo = Customer.AllCoins.FirstOrDefault(Function(x) x.Value.CoinCode.ToLower = coinCode.ToLower AndAlso x.Value.Network.ToLower = walletTo.Network.ToLower).Value

            Dim usdcAmount As Decimal = Amount

            Dim fees As FeeInfo = SessionBasket.GetTransferFee(
                                        Customer,
                                        walletFrom,
                                        walletTo,
                                        Profile.ID,
                                        "",
                                        CoinFrom,
                                        Amount,
                                        CoinTo,
                                        CoinTo,
                                        usdcAmount,
                                        True,
                                        eTransferSpeed.Auto,
                                        1, False, False, eExchangeProviderType.SystemExchange, 0).FirstOrDefault(Function(x) x.Choosen)

            Dim avail As Decimal = SessionBasket.CheckAvailableFunds(Customer, Customer.EntryWallet, Amount, fees.SendingFee)
            If avail < 0 Then
                Return False
            End If

            Dim tierDT As DataTable = Await DB.ExecuteDTAsync(CN, "spGetCustomerTierValidation", New SqlParameter() {
                                                                                                    New SqlParameter("@customerID", Customer.ID),
                                                                                                    New SqlParameter("@amount", Amount)}).ConfigureAwait(False)
            If tierDT.Rows(0).Item(0).ToString <> "" Then
                Throw New Exception("Account Tier Error - " & tierDT.Rows(0).Item(0).ToString)
            End If

            'Dim reserveAmount As DataItem = ReservePoolMgr.CalculateReserveAmount(Amount,
            '                                                                            Customer.fiatCode,
            '                                                                             fees,
            '                                                                             eDestinationProfileType.BitPay,
            '                                                                             eTransactionType.Vendor,
            '                                                                             Profile.toAddress,
            '                                                                             "USDC",
            '                                                                             Profile.toCoinCode,
            '                                                                             Profile.Anonymous,
            '                                                                             0)
            'If reserveAmount.Value > 0 Then
            '    Dim ress As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.GetReserve(reserveAmount.ID, reserveAmount.Value, reserveAmount.Value3, True, 0)

            '    If ress Is Nothing Then
            '        Throw New Exception("Not enough reserve to cover full invoice balance")
            '    End If
            'End If


            Dim DT As DataTable
            Dim params As List(Of SqlParameter)

            Dim PublicInvoice = New Invoice With {.items = New List(Of InvoiceItem)}
            Dim PrivateInvoice = New Invoice With {.items = New List(Of InvoiceItem)}


            PrivateInvoice.addressID = Profile.addressID
            PrivateInvoice.exchangeFee = 0
            PrivateInvoice.networkFee = 0
            Dim newItem As New InvoiceItem
            newItem.Item = Profile.Name
            newItem.Price = Amount
            newItem.Qty = 1
            newItem.Description = ""
            PrivateInvoice.items.Add(newItem)


            PublicInvoice.addressID = Profile.publicAddressID
            PublicInvoice.exchangeFee = 0 'Request.Params("hExchangeFee")
            PublicInvoice.networkFee = 0 'Request.Params("hNetworkFee")
            newItem = New InvoiceItem
            newItem.Item = Profile.Name
            newItem.Price = Amount
            newItem.Qty = 1
            newItem.Description = ""
            PublicInvoice.items.Add(newItem)



            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", Customer.ID))
            params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor))
            params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
            params.Add(New SqlParameter("@fromWallet", Customer.EntryWallet.Address))
            params.Add(New SqlParameter("@toWallet", Profile.toAddress))

            params.Add(New SqlParameter("@fromCoinCode", "USDC"))
            params.Add(New SqlParameter("@toCoinCode", Profile.toCoinCode))
            params.Add(New SqlParameter("@fromNetwork", "ETH"))
            params.Add(New SqlParameter("@network", Profile.PreferredNetwork))
            params.Add(New SqlParameter("@fromAmountFiat", Amount))
            params.Add(New SqlParameter("@fromAmount", Amount))
            params.Add(New SqlParameter("@toAmountFiat", Amount))
            params.Add(New SqlParameter("@toAmount", Amount))

            params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", DBNull.Value))
            params.Add(New SqlParameter("@estimateFee", fees.SendingFee))
            params.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Auto))
            If walletFrom.IsBB Then
                params.Add(New SqlParameter("@fromWalletBB", walletFrom.bbWallet))
            End If
            Dim bbW = SessionBasket.AppBB(Profile.toAddress, Profile.toCoinCode)
            If bbW IsNot Nothing Then
                params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
            End If


            DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(params).ConfigureAwait(False)
            Dim transactionID As Integer = DT.Rows(0).Item("id")

            'Dim reserves As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.ReserveLock(Customer.ID, Customer.ReserveID)
            'If reserves IsNot Nothing Then
            '    ReservePoolMgr.SaveReserveLock(transactionID, reserves)
            '    ReservePoolMgr.ReserveLock(Customer.ID, 0) = Nothing
            'End If

            Await PrivateInvoice.SaveAsync(CN, Customer.ID, 1, transactionID).ConfigureAwait(False)
            Await PublicInvoice.SaveAsync(CN, Customer.ID, 2, transactionID).ConfigureAwait(False)

            'Notifications.SendPaymentNotification(Profile.Name, transactionID, FormatCurrency(Amount), ThemeURL)

            Return True
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Shared Async Function SaveEntry(CustomerID As Integer, entry As BalanceTrackerEntry, CN As SqlConnection) As Task(Of DataTable)
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", entry.ID))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@accountID", entry.accountID))
        pList.Add(New SqlParameter("@createDate", entry.createDate))
        pList.Add(New SqlParameter("@currency", entry.currency))
        pList.Add(New SqlParameter("@amountFiat", entry.amountFiat))
        pList.Add(New SqlParameter("@amountCoin", entry.amountCoin))
        pList.Add(New SqlParameter("@pending", entry.pending))
        Return Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBankBalance", pList.ToArray()).ConfigureAwait(False)
    End Function

    'Private Async Function AllowToProceed() As Task(Of Boolean)
    '    If Customer.ActiveStatus <> Customer.eActiveStatus.Active Then Return False
    '    Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@status", -1)}).ConfigureAwait(False)
    '    If DS.Tables(0).Rows.Count > 0 Then
    '        If DS.Tables(0).Select("confirmStatus not in (0,2,3)").Count > 0 Then
    '            Return False
    '        End If
    '    End If
    '    Return True
    'End Function
End Class
