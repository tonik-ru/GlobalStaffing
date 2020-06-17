Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingService

'<DailyStartTime("2 am")>
<WorkingPeriod(300)>
Public Class BalanceTrackingHandler
    Inherits HandlerBase

    'Protected PlaidAccounts As IEnumerable(Of PlaidAccount)
    'Protected PlaidTokens As IEnumerable(Of PlaidToken)
    'Protected Deposits As IEnumerable(Of SendWyreDeposit)

    Protected Overrides Async Function RunAsync() As Task
        Try
            For Each W In Wallets
                If Service1.isPaused(CustomerID) Then Return
                Select Case W.typeID
                    Case GlobalStaffing.eAccountType.StorageWallet ', GlobalStaffing.eAccountType.InterestWalet
                        ' code is implemented in StorageBalance handler
                        Continue For
                        'Await ProcessWallet(CustomerID, W, Coins.FirstOrDefault(Function(x) x.CoinCode = W.CoinCode), CN).ConfigureAwait(False)
                    Case GlobalStaffing.eAccountType.Bank
                        If W.balanceLastCheckDt.AddDays(1) < Now Then
                            Await ProcessBank(CustomerID, W, CN).ConfigureAwait(False)
                        End If
                    Case GlobalStaffing.eAccountType.Exchange
                        If W.balanceLastCheckDt.AddHours(1) < Now Then
                            Await ProcessExchange(CustomerID, W, CN).ConfigureAwait(False)
                        End If
                    Case GlobalStaffing.eAccountType.DebitCard
                        If W.balanceLastCheckDt.AddHours(1) < Now Then
                            Await ProcessDebitCard(CustomerID, W, CN).ConfigureAwait(False)
                        End If
                End Select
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
            Logger.Log("BalanceTrackingHandler.RunAsync", ex)
        End Try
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
        Dim errText As String = Nothing
        Try
            Dim Plaid As PlaidToken = PlaidTokens.FirstOrDefault(Function(x) x.ID = W.plaidID)
            Dim client As New PlaidApiClient.ApiClient(GlobalStaffing.PlaidTokenController.PlaidEnv, GlobalStaffing.PlaidTokenController.client_id, GlobalStaffing.PlaidTokenController.Secret, GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY)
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

    End Function

    Friend Async Function ProcessExchange(CustomerID As Integer, W As CustomerAccount, CN As SqlConnection) As Task
        Dim errText As String = Nothing
        Try
            Dim exchangeID As GlobalStaffingCrypto.ExchangeService.Exchange = W.App.exchangeID

            Dim ec As New GlobalStaffingCrypto.ExchangeService.TokensExchangeServiceClient()
            Dim res As GlobalStaffingCrypto.ExchangeService.GetBalancesResult = ec.GetBalances(New GlobalStaffingCrypto.ExchangeService.GetBalancesRequest _
                                                                                                With {.Exchange = exchangeID,
                                                                                                      .ExchangeApi = New GlobalStaffingCrypto.ExchangeService.ExchangeApi With {.ApiKey = W.App.apiKey, .ApiSecret = W.App.SecretKey},
                                                                                                      .Proxy = New GlobalStaffingCrypto.ExchangeService.ProxyAccount With {.RawData = W.App.proxy}
                                                                                                })
            Dim changesMade As Boolean = False
            Dim dateStamp As DateTime = Now
            For Each a As GlobalStaffingCrypto.ExchangeService.BalanceInfo In res.Balances
                Dim Coin As GlobalStaffingCrypto.CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode = a.Asset)
                If Coin IsNot Nothing Then
                    Dim currentBalance As Decimal = a.Balance
                    Dim amount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(Coin.CoinCode, "USD", currentBalance).ConfigureAwait(False)

                    Dim entry As New BalanceTrackerEntry With {
                        .ID = -1,
                        .createDate = dateStamp,
                        .currency = Coin.CoinCode,
                        .accountID = W.ID,
                        .amountFiat = amount,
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

    Friend Async Function ProcessDebitCard(CustomerID As Integer, W As CustomerAccount, CN As SqlConnection) As Task
        Dim errText As String = Nothing
        Try
            Dim ec As New GlobalStaffingCrypto.ExchangeService.TokensExchangeServiceClient()
            Dim res As GlobalStaffingCrypto.ExchangeService.GetTransactionHistoryResponse = ec.GetBitPayCardTransactionHistory(New GlobalStaffingCrypto.ExchangeService.GetBitPayCardTransactionHistoryRequest _
                                                                With {.Id = W.App.cardExternalID,
                                                                        .RawData = W.App.apiKey,
                                                                        .StartDate = Today.AddDays(-1),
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
                        .pending = False
                        }

            Dim DT As DataTable = Await SaveEntry(CustomerID, entry, CN).ConfigureAwait(False)
            If DT.Rows(0).Item("changed") = 1 Then
                changesMade = True
            End If

            If changesMade Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, W.App.apiKey, W.CoinCode)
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
End Class
