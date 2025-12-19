
Imports System.Data.SqlClient
Imports System.IO
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingService

<WorkingPeriod(60.0)>
Public Class InterestWalletHandler
    Inherits HandlerBase

    Private Shared lastUpdated As New Dictionary(Of Integer, Date)
    Private Shared CoinChangeBaseUrl As String

    Shared Sub New()
        Dim reader = New System.Configuration.AppSettingsReader
        CoinChangeBaseUrl = reader.GetValue("CoinChangeBaseUrl", GetType(String)) 'https://api-gateway.coinchangetest.io
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try

            Dim currentTransaction As InvestTransaction = Nothing
            Try
                If StartDate > Now Then Return

                Dim tList = Await LoadTransactions(5).ConfigureAwait(False) ' Load interest transactions in progress step 5
                For Each T In tList
                    If Service1.isPaused(CustomerID) Then Return
                    T.ParentTransaction = Await LoadParentTransaction(T).ConfigureAwait(False)
                    currentTransaction = T
                    Dim W = FindInterestWallet(currentTransaction)
                    If W Is Nothing Then
                        Await CancelTransactionWithError(T, Nothing, Nothing, "Invest app not found").ConfigureAwait(False)
                        Return
                    End If
                    Await ProcessTransaction5(currentTransaction, W.App).ConfigureAwait(False)
                Next

                tList = Await LoadTransactions(4).ConfigureAwait(False) ' Load interest transactions in progress
                For Each T In tList
                    If Service1.isPaused(CustomerID) Then Return
                    T.ParentTransaction = Await LoadParentTransaction(T).ConfigureAwait(False)
                    currentTransaction = T
                    Dim W = FindInterestWallet(currentTransaction)
                    If W Is Nothing Then
                        Await CancelTransactionWithError(T, Nothing, Nothing, "Invest account not found").ConfigureAwait(False)
                        Return
                    End If
                    Await ProcessTransaction4(currentTransaction, W.App).ConfigureAwait(False)
                Next

                tList = Await LoadTransactions(1).ConfigureAwait(False) ' Load pending interest transactions
                For Each T In tList
                    If Service1.isPaused(CustomerID) Then Return
                    T.ParentTransaction = Await LoadParentTransaction(T).ConfigureAwait(False)
                    currentTransaction = T
                    Dim W = FindInterestWallet(currentTransaction)
                    If W Is Nothing Then
                        Await CancelTransactionWithError(T, Nothing, Nothing, "Interest account not found").ConfigureAwait(False)
                        Return
                    End If
                    Await ProcessTransaction(currentTransaction, W.App).ConfigureAwait(False)
                Next

            Catch ex As Exception
                If Not isDisposed Then
                    Logger.Log("InterestWalletHandler.RunAsync. customerID: " & CustomerID, ex)
                End If
            End Try
            Try
                Dim udt As DateTime
                If Not lastUpdated.TryGetValue(CustomerID, udt) OrElse (udt < Today AndAlso Now.Hour >= 5) Then ' Called once a day at 5am or on restart service
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetInvestBalances", New SqlParameter() {New SqlParameter("@customerID", CustomerID)})
                    Dim Accounts = DT.Select.Select(Function(x) New InvestBalanceOld(x)).ToList
                    For Each W In Wallets.Where(Function(x) x.typeID = GlobalStaffing.eAccountType.InterestWalet AndAlso x.App IsNot Nothing)
                        If (Not String.IsNullOrEmpty(W.App.InvestAccessKey) OrElse Not String.IsNullOrEmpty(W.App.InvestSecretKeyID)) AndAlso Not String.IsNullOrEmpty(W.App.InvestAccountID) Then
                            Dim acc = Accounts.FirstOrDefault(Function(x) x.accountID = W.ID)
                            If acc Is Nothing Then
                                acc = New InvestBalanceOld() With {.accountID = W.ID, .id = -1, .updateDate = Today.AddDays(-1)}
                                Accounts.Add(acc)
                            End If
                            Select Case W.App.InvestTypeID
                                Case eInvestAccountType.CoinLoan
                                    Await UpdateBalanceCoinLoan(W, acc).ConfigureAwait(False)
                                Case eInvestAccountType.SendWyre
                                    Await UpdateBalanceSendWyre(W, acc).ConfigureAwait(False)
                                Case eInvestAccountType.CoinChange
                                    Await UpdateBalanceCoinChange(W, acc).ConfigureAwait(False)
                            End Select
                        End If
                    Next
                    lastUpdated(CustomerID) = Now
                End If
            Catch ex As Exception
                If Not isDisposed Then
                    Logger.Log("InterestWalletHandler.RunAsync", ex)
                End If
            End Try
            Try
                For Each W In Wallets.Where(Function(x) x.typeID = GlobalStaffing.eAccountType.InterestWalet AndAlso x.App IsNot Nothing)
                    If Await isInvestProviderEnabled(W.App.InvestTypeID).ConfigureAwait(False) = False Then
                        Await EmptyAccount(W).ConfigureAwait(False)
                    End If
                Next
            Catch ex As Exception
                If Not isDisposed Then
                    Logger.Log("InterestWalletHandler.RunAsync", ex)
                End If
            End Try
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function isInvestProviderEnabled(provider As eInvestAccountType) As Task(Of Boolean)
        'todo check in db. for now it is hardcoded
        If provider = eInvestAccountType.CoinLoan OrElse
            provider = eInvestAccountType.SendWyre Then
            Return False
        End If
        Return True
    End Function

    Private Function FindInterestWallet(currentTransaction As InvestTransaction) As CustomerAccount
        Return Wallets.FirstOrDefault(Function(x) x.App IsNot Nothing AndAlso
                                                            x.typeID = eAccountType.InterestWalet AndAlso
                                                            x.App.bankID.ToLower = If(currentTransaction.typeID = eInvestTransactionType.Deposit, currentTransaction.toWallet.ToLower, currentTransaction.fromWallet.ToLower
                                                            )
                                                               )
    End Function

    Private Async Function LoadParentTransaction(T As InvestTransaction) As Task(Of Transaction)
        SubTask.Enter("LoadParentTransaction")
        Try
            Dim DS As DataSet
            Try
                DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", {
                                                            New SqlParameter("@customerID", CustomerID),
                                                            New SqlParameter("@type", -1),
                                                            New SqlParameter("@id", T.ParentTransactionID)}).ConfigureAwait(False)
                DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
            Catch ex As Exception
                Throw New Exception("customerID " & CustomerID, ex)
            End Try
            If DS.Tables(0).Rows.Count > 0 Then
                Return New Transaction(CN, DS.Tables(0).Rows(0))
            End If
            Return Nothing
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Function LoadTransactions(confirmStatus As Integer) As Task(Of List(Of InvestTransaction))
        SubTask.Enter("LoadTransactions(Integer)")
        Try
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@type", -1))
            pList.Add(New SqlParameter("@status", confirmStatus))
            Return LoadTransactions(pList)
        Finally
            SubTask.Exit()
        End Try
    End Function
    Private Async Function LoadTransactions(pList As List(Of SqlParameter)) As Task(Of List(Of InvestTransaction))
        SubTask.Enter("LoadTransactions(List)")
        Try
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetInvestTransaction", pList.ToArray).ConfigureAwait(False)
            Return DT.Select().Select(Function(x) New InvestTransaction(x)).ToList
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function EmptyAccount(W As CustomerAccount) As Task
        SubTask.Enter("EmptyAccount")
        Try
            Select Case W.App.InvestTypeID
                Case eInvestAccountType.CoinLoan
                    Await EmptyCoinLoan(W).ConfigureAwait(False)
                Case eInvestAccountType.SendWyre
                    Await EmptySendWyre(W).ConfigureAwait(False)
                Case Else
                    Throw New NotImplementedException
            End Select
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ProcessTransaction(T As InvestTransaction, A As CustomerApp) As Task
        SubTask.Enter("ProcessTransaction")
        Try
            If T.typeID = eInvestTransactionType.Deposit AndAlso Await isInvestProviderEnabled(A.InvestTypeID) = False Then
                Await CancelTransactionWithError(T, A, Nothing, "This interest wallet provider is disabled now").ConfigureAwait(False)
                Return
            End If
            Select Case A.InvestTypeID
                Case eInvestAccountType.CoinLoan
                    Await ProcessCoinLoan(T, A).ConfigureAwait(False)
                Case eInvestAccountType.SendWyre
                    Await ProcessSendWyre(T, A).ConfigureAwait(False)
                Case eInvestAccountType.CoinChange
                    Await ProcessCoinChange(T, A).ConfigureAwait(False)
                Case Else
                    Await CancelTransactionWithError(T, A, Nothing, "Unknown interest market type").ConfigureAwait(False)
                    Return
            End Select
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ProcessTransaction4(T As InvestTransaction, A As CustomerApp) As Task
        SubTask.Enter("ProcessTransaction4")
        Try
            Select Case A.InvestTypeID
                Case eInvestAccountType.CoinLoan
                    Await ProcessCoinLoan4(T, A).ConfigureAwait(False)
                Case eInvestAccountType.SendWyre
                    Await ProcessSendWyre4(T, A).ConfigureAwait(False)
                Case eInvestAccountType.CoinChange
                    Await ProcessCoinChange4(T, A).ConfigureAwait(False)
                Case Else
                    Await CancelTransactionWithError(T, A, Nothing, "Unknown interest market type").ConfigureAwait(False)
                    Return
            End Select
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ProcessTransaction5(T As InvestTransaction, A As CustomerApp) As Task
        SubTask.Enter("ProcessTransaction5")
        Try
            Select Case A.InvestTypeID
                Case eInvestAccountType.CoinLoan
                    Await ProcessCoinLoan5(T, A).ConfigureAwait(False)
                Case Else
                    Await CancelTransactionWithError(T, A, Nothing, "Unknown interest market type").ConfigureAwait(False)
                    Return
            End Select
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function CancelTransactionWithError(T As InvestTransaction, A As CustomerApp, Acc As CustomerAccount, errText As String) As Task
        SubTask.Enter("CancelTransactionWithError")
        Try
            T.confirmStatus = eTransactionStatus.Cancelled
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            'If A IsNot Nothing Then
            '    pList.Add(New SqlParameter("@appID", A.ID))
            'Else
            '    pList.Add(New SqlParameter("@appID", DBNull.Value))
            'End If
            If Acc IsNot Nothing Then
                pList.Add(New SqlParameter("@accountID", Acc.ID))
            Else
                pList.Add(New SqlParameter("@accountID", DBNull.Value))
            End If
            pList.Add(New SqlParameter("@confirmStatus", T.confirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            If Not String.IsNullOrEmpty(errText) Then pList.Add(New SqlParameter("@lastError", errText))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function SaveTransactionError(T As InvestTransaction, errText As String) As Task
        SubTask.Enter("CancelTransactionWithError")
        Try
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@lastError", errText))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

#Region "CoinLoan part"

    Private Async Function EmptyCoinLoan(W As CustomerAccount) As Task
        ' since we already have no this type of accounts it is not implemented
        Throw New NotImplementedException
    End Function
    Private Async Function ProcessCoinLoan(T As InvestTransaction, A As CustomerApp) As Task
        SubTask.Enter("ProcessCoinLoan")
        Try

            Dim api = New CoinLoanApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey, A.InvestUsername, A.InvestPassword)
            If T.typeID = eInvestTransactionType.Deposit Then
                Dim address = Await api.DepositAddress(T.coinCode).ConfigureAwait(False)
                Dim W = Wallets.FirstOrDefault(Function(x) x.address = T.fromWallet)
                If W Is Nothing Then
                    Await CancelTransactionWithError(T, A, W, T.fromWallet & " wallet not found").ConfigureAwait(False)
                    Return
                End If
                Dim coin = Coins.FindCoin(T.coinCode, T.network)
                If coin Is Nothing Then
                    Await CancelTransactionWithError(T, A, W, T.coinCode & " coin not found").ConfigureAwait(False)
                    Return
                End If
                If Customer.allowGasReplenish AndAlso coin.CoinCode.ToLower <> "btc" AndAlso PendingTransactionHandler.IsEthReplenishmentAvailable(Me.Customer.themeURL, coin) Then
                    Dim reserve As Decimal = 0
                    If coin.CoinCode.ToLower = "eth" Then
                        reserve = T.amount
                    End If
                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Me.Customer.themeURL, Nothing, 0, 0, T.id, GetReplenishmentConfig(eReplenishmentType.Regular, W), W.address, FiatCode, reserve, coin, "", True).ConfigureAwait(False)
                    If String.IsNullOrEmpty(id) Then
                        Return
                    End If
                End If
                Dim te = Await PendingTransactionHandler.SendAsync(CN, T.ParentTransaction, 0, 0, T.id, W.address, W.PrivateKey, W.SignerKey, W.PrivateKeyID, W.SignerKeyID, address, coin, T.amount * CDec(Math.Pow(10, coin.Decimals)), Nothing, T.lostTxID, False, False, "invest" & T.id).ConfigureAwait(False)
                If te.LastError IsNot Nothing AndAlso TypeOf te.LastError Is LostTransactionException Then
                    Dim ex = DirectCast(te.LastError, LostTransactionException)
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@lostTxID", ex.txID))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
                End If
                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                    Await CancelTransactionWithError(T, A, W, "Error on SendAsync: " & te?.LastError.Message).ConfigureAwait(False)
                    Return
                Else
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    'pList.Add(New SqlParameter("@appID", A.ID))
                    pList.Add(New SqlParameter("@accountID", W.ID))
                    'pList.Add(New SqlParameter("@toWallet", address))
                    pList.Add(New SqlParameter("@txID", te.TxID))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
                End If
            ElseIf T.typeID = eInvestTransactionType.Withdrawal Then
                Dim acc = Await api.GetAccount(A.InvestAccountID).ConfigureAwait(False)
                If acc IsNot Nothing Then
                    If acc.balance >= T.amount Then
                        T.marketTxID = Await api.Withdrawal(A.InvestAccountID, T.amount).ConfigureAwait(False)

                        Dim pList As New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@id", T.id))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        'pList.Add(New SqlParameter("@appID", A.ID))
                        pList.Add(New SqlParameter("@accountID", DBNull.Value))
                        pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
                    Else
                        Await CancelTransactionWithError(T, A, Nothing, "Not enough coins on balance").ConfigureAwait(False)
                        Return
                    End If
                End If
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ProcessCoinLoan4(T As InvestTransaction, A As CustomerApp) As Task
        SubTask.Enter("ProcessCoinLoan4")
        Try

            Dim newConfirmStatus As Integer
            Dim pList As New List(Of SqlParameter)
            Dim coin = Coins.FindCoin(T.coinCode, T.network)
            Dim api = New CoinLoanApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey, A.InvestUsername, A.InvestPassword)
            If T.typeID = eInvestTransactionType.Deposit Then
                Dim tsr = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(coin, T.txID), Nothing, coin, 2).ConfigureAwait(False)
                newConfirmStatus = tsr.Status
                If newConfirmStatus <> eTransactionStatus.Processing Then
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    'pList.Add(New SqlParameter("@appID", A.ID))
                    pList.Add(New SqlParameter("@accountID", DBNull.Value))
                    If newConfirmStatus = eTransactionStatus.Complete Then
                        Dim payList = Await api.PaymentList().ConfigureAwait(False)
                        Dim payment = payList.FirstOrDefault(Function(x) x?.details.hash = T.txID)
                        If payment IsNot Nothing AndAlso payment.details.confirmations >= payment.details.confirmations_target Then
                            Dim acc = Await PrepareCoinLoanSubAccount(A, T.coinCode).ConfigureAwait(False)
                            T.marketTxID = Await api.Deposit(acc, T.amount).ConfigureAwait(False)
                            pList.Add(New SqlParameter("@marketTxID", T.marketTxID))

                            'Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txID, coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                            'Dim gasUsedFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, details.gasUsedEth).ConfigureAwait(False)
                            'If gasUsedFiat <> 0 Then
                            '    Await PendingTransactionHandler.InsertTransactionFeeAsync(CustomerID, T.ParentTransactionID, 0, -gasUsedFiat, Customer.TotalFee(Customer.eFee.Wallet, gasUsedFiat, T.amountFiat).Amount * -1, eTransactrionFeeType.Transaction, T.txID, 0, 0).ConfigureAwait(False)
                            'End If
                            lastUpdated(CustomerID) = Today.AddDays(-1)
                        Else
                            Return
                        End If
                    ElseIf newConfirmStatus = eTransactionStatus.Cancelled Then
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
                    Else
                        Return
                    End If
                    pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray()).ConfigureAwait(False)
                End If
            ElseIf T.typeID = eInvestTransactionType.Withdrawal Then
                Dim mtx = Await api.GetTransaction(T.marketTxID).ConfigureAwait(False)
                If mtx.completed_at > #1/1/2000# Then
                    T.marketTxID = Await api.PaymentWithdrawal(T.toWallet, mtx.amount, T.coinCode).ConfigureAwait(False)
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    'pList.Add(New SqlParameter("@appID", A.ID))
                    pList.Add(New SqlParameter("@accountID", DBNull.Value))
                    pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.ProcessingInt))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
                ElseIf mtx.cancelled_at > #1/1/2000# Then
                    Await CancelTransactionWithError(T, A, Nothing, "Cancelled on interest market").ConfigureAwait(False)
                End If
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ProcessCoinLoan5(T As InvestTransaction, A As CustomerApp) As Task
        SubTask.Enter("ProcessCoinLoan5")
        Try
            Dim pList As New List(Of SqlParameter)
            Dim api = New CoinLoanApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey, A.InvestUsername, A.InvestPassword)
            If T.typeID = eInvestTransactionType.Deposit Then
                Await CancelTransactionWithError(T, A, Nothing, "Wrong transaction processing step for CoinLoan").ConfigureAwait(False)
            ElseIf T.typeID = eInvestTransactionType.Withdrawal Then
                Dim list = Await api.PaymentList().ConfigureAwait(False)
                Dim ph = list.FirstOrDefault(Function(x) x.id = T.marketTxID)
                If ph IsNot Nothing Then
                    If ph.status = "completed" AndAlso ph.details.confirmations >= ph.details.confirmations_target AndAlso Not String.IsNullOrEmpty(ph.details.hash) Then
                        pList.Add(New SqlParameter("@id", T.id))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        'pList.Add(New SqlParameter("@appID", A.ID))
                        pList.Add(New SqlParameter("@accountID", DBNull.Value))
                        pList.Add(New SqlParameter("@txID", ph.details.hash))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
                    ElseIf ph.status = "cancelled" Then
                        Await CancelTransactionWithError(T, A, Nothing, "Cancelled withdrawal from interest market")
                    End If
                End If
            End If
        Finally
            SubTask.Exit()
        End Try

    End Function

    Private Async Function PrepareCoinLoanSubAccount(A As CustomerApp, coinCode As String) As Task(Of String)
        SubTask.Enter("PrepareCoinLoanSubAccount")
        Try
            Dim api = New CoinLoanApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey, A.InvestUsername, A.InvestPassword)
            Dim accList = Await api.GetAccountList(coinCode, CustomerID.ToString()).ConfigureAwait(False)
            If accList?.results.Count > 0 Then
                Return accList.results(0).id
            End If
            Dim accID = Await api.CreateAccount(CustomerID.ToString(), coinCode).ConfigureAwait(False)
            If Not String.IsNullOrEmpty(accID) Then
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", A.ID))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@groupID", A.groupID))
                pList.Add(New SqlParameter("@investAccountID", accID))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pList.ToArray).ConfigureAwait(False)
            End If
            Return accID
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function UpdateBalanceCoinLoan(W As CustomerAccount, A As InvestBalanceOld) As Task
        SubTask.Enter("UpdateBalanceCoinLoan")
        Try
            Dim api = New CoinLoanApi.ApiClient(W.App.InvestAccessKey, W.App.InvestSecretKey, W.App.InvestUsername, W.App.InvestPassword)
            Dim acc = Await api.GetAccount(W.App.InvestAccountID).ConfigureAwait(False)
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", A.id))
            pList.Add(New SqlParameter("@accountID", W.ID))
            A.balance = acc.balance
            pList.Add(New SqlParameter("@balance", A.balance))
            A.customerID = CustomerID
            pList.Add(New SqlParameter("@customerID", CustomerID))
            If A.updateDate < Today Then
                A.pendingAccrual += A.dailyAccrual * Math.Floor((Today - A.updateDate.Date).TotalDays)
            End If
            If A.marketAccrued <> acc.total_accrued Then
                If A.nextPayoutDt <= Today Then
                    A.lastAccrualDt = A.nextPayoutDt
                Else
                    A.lastAccrualDt = Today
                End If
                pList.Add(New SqlParameter("@lastAccrualDt", A.lastAccrualDt))
                A.accrued += A.pendingAccrual
                pList.Add(New SqlParameter("@accrued", A.accrued))
                A.pendingAccrual = 0
            End If
            pList.Add(New SqlParameter("@pendingAccrual", A.pendingAccrual))
            A.marketAccrued = acc.total_accrued
            pList.Add(New SqlParameter("@marketAccrued", A.marketAccrued))
            A.marketDailyAccrual = acc.daily_accrual
            pList.Add(New SqlParameter("@marketDailyAccrual", A.marketDailyAccrual))
            A.marketPendingAccrual = acc.pending_accrual
            pList.Add(New SqlParameter("@marketPendingAccrual", A.marketPendingAccrual))
            A.nextPayoutDt = acc.next_payout_date
            pList.Add(New SqlParameter("@nextPayoutDt", A.nextPayoutDt))
            'TODO calculate daily accrual
            A.dailyAccrual = Math.Floor(1000000 * A.balance * W.investAPR / 36600D) / 1000000D ' daily percent
            If A.dailyAccrual > A.marketDailyAccrual Then A.dailyAccrual = A.marketDailyAccrual
            pList.Add(New SqlParameter("@dailyAccrual", A.dailyAccrual))

            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestBalances", pList.ToArray).ConfigureAwait(False)
            If dt.Rows.Count > 0 Then
                A.id = CInt(dt.Rows(0)("id"))
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function
#End Region
#Region "SendWyre part"
    Private Async Function EmptySendWyre(W As CustomerAccount) As Task
        Return
        'SubTask.Enter("EmptySendWyre")
        'Try
        '    If String.IsNullOrEmpty(W.App.InvestAccountID) Then Return
        '    Dim api = New WyreApi.ApiClient(W.App.InvestAccessKey, W.App.InvestSecretKey)
        '    Dim acc = Await api.GetWallet(W.App.InvestAccountID).ConfigureAwait(False)
        '    Dim notEmpty = acc.Balances.Where(Function(x) x.Value > 0).ToList
        '    If notEmpty.Count > 0 Then
        '        For Each coin In notEmpty
        '            Dim fiatAmount = Await GlobalStaffing.CoinRates.ConvertAmountAsync(coin.Key, FiatCode, coin.Value).ConfigureAwait(False)
        '            If fiatAmount > 20 Then
        '                Dim pList As New List(Of SqlParameter)
        '                pList.Add(New SqlParameter("@customerID", CustomerID))
        '                pList.Add(New SqlParameter("@status", -1))
        '                pList.Add(New SqlParameter("@type", -1))
        '                pList.Add(New SqlParameter("@walletAddress", W.address))
        '                Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray).ConfigureAwait(False)
        '                If DS.Tables(0).Rows.Count > 0 Then
        '                    Return
        '                End If
        '                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
        '                Dim profileID = dsProfiles.Tables(0).Select("incomingTransfer=1").FirstOrDefault()?.Item("id")

        '                'DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
        '                'todo create new transaction
        '                pList.Clear()
        '                pList.Add(New SqlParameter("@id", -1))
        '                pList.Add(New SqlParameter("@customerID", CustomerID))
        '                pList.Add(New SqlParameter("@fromWallet", W.address))
        '                pList.Add(New SqlParameter("@toWallet", IncomingAddress))
        '                pList.Add(New SqlParameter("@fromCoinCode", coin.Key))
        '                pList.Add(New SqlParameter("@toCoinCode", coin.Key))
        '                pList.Add(New SqlParameter("@fromAmount", coin.Value))
        '                pList.Add(New SqlParameter("@toAmount", coin.Value))
        '                pList.Add(New SqlParameter("@fromAmountFixed", 1))
        '                pList.Add(New SqlParameter("@fromAmountFiat", fiatAmount))
        '                pList.Add(New SqlParameter("@toAmountFiat", fiatAmount))
        '                pList.Add(New SqlParameter("@network", CheckingWallet.network))
        '                pList.Add(New SqlParameter("@fromNetwork", W.App.Network))
        '                'pList.Add(New SqlParameter("@txID", t.TxID))
        '                pList.Add(New SqlParameter("@type", eTransactionType.Transfer))
        '                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
        '                pList.Add(New SqlParameter("@confirmDate", Now))
        '                pList.Add(New SqlParameter("@notes", "Auto withdraw from interest account"))
        '                'pList.Add(New SqlParameter("@parentTransactionID", T.id))
        '                pList.Add(New SqlParameter("@destinationProfileID", If(profileID, DBNull.Value)))
        '                pList.Add(New SqlParameter("@createBy", DBNull.Value))
        '                pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
        '                Dim bbW = Await WalletPoolMgr.bbWallet(IncomingAddress, coin.Key).ConfigureAwait(False)
        '                If bbW IsNot Nothing Then
        '                    pList.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
        '                End If
        '                Dim DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
        '                Dim tID = CInt(DT.Rows(0)("id"))

        '            End If
        '        Next
        '    End If
        'Finally
        '    SubTask.Exit()
        'End Try
    End Function

    Private Async Function UpdateBalanceSendWyre(W As CustomerAccount, A As InvestBalanceOld) As Task
        Return
        'SubTask.Enter("UpdateBalanceSendWyre")
        'Try
        '    Dim api = New WyreApi.ApiClient(W.App.InvestAccessKey, W.App.InvestSecretKey)
        '    Dim acc = Await api.GetWallet(W.App.InvestAccountID).ConfigureAwait(False)
        '    Dim pList As New List(Of SqlParameter)
        '    pList.Add(New SqlParameter("@id", A.id))
        '    pList.Add(New SqlParameter("@accountID", W.ID))
        '    If acc.Balances.ContainsKey("USDC") Then
        '        A.balance = acc.Balances("USDC")
        '    Else
        '        A.balance = 0
        '    End If
        '    pList.Add(New SqlParameter("@balance", A.balance))
        '    A.customerID = CustomerID
        '    pList.Add(New SqlParameter("@customerID", CustomerID))
        '    If A.updateDate < Today Then
        '        A.pendingAccrual += A.dailyAccrual * Math.Round((Today - A.updateDate.Date).TotalDays)
        '    End If
        '    If acc.PendingInterestBalances("USDC") < A.marketPendingAccrual Then
        '        If A.nextPayoutDt <= Today Then
        '            A.lastAccrualDt = A.nextPayoutDt
        '        Else
        '            A.lastAccrualDt = Today
        '        End If
        '        pList.Add(New SqlParameter("@lastAccrualDt", A.lastAccrualDt))
        '        A.accrued += A.pendingAccrual
        '        pList.Add(New SqlParameter("@accrued", A.accrued))
        '        A.pendingAccrual = 0
        '        A.marketPendingAccrual = acc.PendingInterestBalances("USDC")
        '    End If
        '    pList.Add(New SqlParameter("@pendingAccrual", A.pendingAccrual))
        '    'A.marketAccrued = acc.total_accrued
        '    'pList.Add(New SqlParameter("@marketAccrued", A.marketAccrued))
        '    A.marketDailyAccrual = Math.Floor(1000000 * A.balance * acc.SavingRates("USDC") / 366D) / 1000000D ' daily percent
        '    pList.Add(New SqlParameter("@marketDailyAccrual", A.marketDailyAccrual))
        '    A.marketPendingAccrual = acc.PendingInterestBalances("USDC")
        '    pList.Add(New SqlParameter("@marketPendingAccrual", A.marketPendingAccrual))
        '    A.nextPayoutDt = New Date(Today.Year, Today.Month, 1).AddMonths(1)
        '    pList.Add(New SqlParameter("@nextPayoutDt", A.nextPayoutDt))
        '    'TODO calculate daily accrual
        '    A.dailyAccrual = Math.Floor(1000000 * A.balance * W.investAPR / 36600D) / 1000000D ' daily percent
        '    If A.dailyAccrual > A.marketDailyAccrual Then A.dailyAccrual = A.marketDailyAccrual
        '    pList.Add(New SqlParameter("@dailyAccrual", A.dailyAccrual))

        '    Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestBalances", pList.ToArray).ConfigureAwait(False)
        '    If dt.Rows.Count > 0 Then
        '        A.id = CInt(dt.Rows(0)("id"))
        '    End If
        'Finally
        '    SubTask.Exit()
        'End Try
    End Function

    Private Async Function ProcessSendWyre(T As InvestTransaction, A As CustomerApp) As Task
        Return
        'SubTask.Enter("ProcessSendWyre")
        'Try
        '    Dim lastException As Exception = Nothing
        '    Try
        '        Dim api = New WyreApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey)
        '        If T.typeID = eInvestTransactionType.Deposit Then
        '            If String.IsNullOrEmpty(A.InvestAccountID) Then
        '                Dim req = New WyreApi.Model.CreateWalletRequest() With {
        '                .Name = "Savings" & A.customerID.ToString & "-" & T.coinCode,
        '                .Type = "SAVINGS"
        '                }
        '                Dim resp = Await api.CreateWallet(req).ConfigureAwait(False)
        '                Dim pList As New List(Of SqlParameter)
        '                pList.Add(New SqlParameter("@id", A.ID))
        '                pList.Add(New SqlParameter("@customerID", A.customerID))
        '                pList.Add(New SqlParameter("@groupID", A.groupID))
        '                pList.Add(New SqlParameter("@investAccountID", resp.Id))
        '                Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pList.ToArray()).ConfigureAwait(False)
        '                If dt.Rows(0)("id") = A.ID Then
        '                    A.InvestAccountID = resp.Id
        '                    SessionBasket.Apps(CustomerID) = Nothing
        '                End If
        '            End If
        '            Dim acc = Await api.GetWallet(A.InvestAccountID).ConfigureAwait(False)
        '            Dim address = acc.DepositAddresses(If(T.coinCode.ToLower = "btc", "BTC", "ETH")) ' Deposit address for USDC is in ETH blockchain
        '            If Not String.IsNullOrEmpty(T.ParentTransaction.fromWalletBB) Then
        '                Dim BB As New BBTransactionProcessor(Me.Customer.themeURL, T.ParentTransaction, reserveID, address, FiatCode, T.amount)
        '                Dim status = Await BB.Process().ConfigureAwait(False)
        '                If status = eTransactionStatus.Cancelled Then
        '                    Await CancelTransactionWithError(T, A, Nothing, "Cancelled on bb processing" & If(String.IsNullOrWhiteSpace(BB.LastError), $": {BB.LastError}", "")).ConfigureAwait(False)
        '                    Return
        '                ElseIf status = eTransactionStatus.Complete Then
        '                    Dim pList As New List(Of SqlParameter)
        '                    pList.Add(New SqlParameter("@id", T.id))
        '                    pList.Add(New SqlParameter("@customerID", CustomerID))
        '                    pList.Add(New SqlParameter("@txID", BB.RT.txID))
        '                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
        '                    pList.Add(New SqlParameter("@confirmDate", Now))
        '                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
        '                End If
        '            Else
        '                Dim W = Wallets.FirstOrDefault(Function(x) x.address = T.fromWallet)
        '                If W Is Nothing Then
        '                    Await CancelTransactionWithError(T, A, W, T.fromWallet & " wallet not found").ConfigureAwait(False)
        '                    Return
        '                End If
        '                Dim coin = Coins.FindCoin(T.coinCode, T.network)
        '                If coin Is Nothing Then
        '                    Await CancelTransactionWithError(T, A, W, T.coinCode & " coin not found").ConfigureAwait(False)
        '                    Return
        '                End If
        '                If coin.CoinCode.ToLower <> "btc" AndAlso PendingTransactionHandler.IsEthReplenishmentAvailable(Me.Customer.themeURL, coin) Then
        '                    Dim reserve As Decimal = 0
        '                    If coin.CoinCode.ToLower = "eth" Then
        '                        reserve = T.amount
        '                    End If
        '                    Dim x = New GlobalStaffing.Transaction With {.id = 0, .Details = New List(Of GlobalStaffing.TransactionDetail), .transactionSpeed = T.transactionSpeed}
        '                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Me.Customer.themeURL, Nothing, 0, 0, T.id, PendingTransactionHandler.EthReplenishment, W.address, FiatCode, reserve, coin, "", True).ConfigureAwait(False)
        '                    If String.IsNullOrEmpty(id) Then
        '                        Return
        '                    End If
        '                End If

        '                Dim gasSpeed As String = Nothing
        '                If T.transactionSpeed = eTransferSpeed.Immediate Then
        '                    If coin.isEthBlockchain Then
        '                        Dim gasPrice = CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fastest"))
        '                        gasSpeed = "Special" & T.id.ToString()
        '                        GlobalStaffingCrypto.Crypto.RecommendedGasPrice(gasSpeed) = gasPrice
        '                    ElseIf coin.isBtcBlockchain Then
        '                        Dim gasPrice = CDec(GlobalStaffingCrypto.Crypto.RecommendedFeeRate("fastestBTC"))
        '                        gasSpeed = "Special" & T.id.ToString()
        '                        GlobalStaffingCrypto.Crypto.RecommendedFeeRate(gasSpeed) = gasPrice
        '                    Else
        '                        Dim netFromCoin = coin
        '                        Dim gasPrice = GlobalStaffingCrypto.Crypto.GetRecommendedFeeRates(netFromCoin)("fastest")
        '                        gasSpeed = $"Special{T.id}"
        '                        GlobalStaffingCrypto.Crypto.GetRecommendedFeeRates(netFromCoin)(gasSpeed) = gasPrice
        '                    End If
        '                End If
        '                'Dim z = Common.GetVaultStringAsync("u6MMGLpRavGkhKQBZsxFPCTQ4Uq4Cv1hET/RuOgv0+PN6EQKWUHf8/JzZlhpVAboFyjNZkjsRuinXCpK0vMeCSdsKKFjyGWay21Pks9Qkep8btSdyXIDfFXvAN4FNeGwipWgFmvxfj+RHXLlblvTw9pQGnimRih4gUc5XMlkv8L9su99dwwt5gwhVOXdmbmqIYrz9DTiuRbIF4VaD1A0ew==").GetAwaiter.GetResult

        '                Dim te = Await PendingTransactionHandler.SendAsync(CN, T.ParentTransaction, 0, 0, T.id, W.address, W.PrivateKey, W.SignerKey, W.PrivateKeyID, W.SignerKeyID, address, coin, T.amount * CDec(Math.Pow(10, coin.Decimals)), gasSpeed, T.lostTxID, False, False, "invest" & T.id).ConfigureAwait(False)
        '                If te.LastError IsNot Nothing AndAlso TypeOf te.LastError Is LostTransactionException Then
        '                    Dim ex = DirectCast(te.LastError, LostTransactionException)
        '                    Dim pList As New List(Of SqlParameter)
        '                    pList.Add(New SqlParameter("@id", T.id))
        '                    pList.Add(New SqlParameter("@customerID", CustomerID))
        '                    pList.Add(New SqlParameter("@lostTxID", ex.txID))
        '                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
        '                End If
        '                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
        '                    Await CancelTransactionWithError(T, A, W, "Error on SendAsync: " & te?.LastError.Message).ConfigureAwait(False)
        '                    Return
        '                Else
        '                    Dim pList As New List(Of SqlParameter)
        '                    pList.Add(New SqlParameter("@id", T.id))
        '                    pList.Add(New SqlParameter("@customerID", CustomerID))
        '                    'pList.Add(New SqlParameter("@appID", A.ID))
        '                    pList.Add(New SqlParameter("@accountID", W.ID))
        '                    'pList.Add(New SqlParameter("@toWallet", address))
        '                    pList.Add(New SqlParameter("@txID", te.TxID))
        '                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
        '                    pList.Add(New SqlParameter("@confirmDate", Now))
        '                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
        '                End If
        '            End If
        '        ElseIf T.typeID = eInvestTransactionType.Withdrawal Then
        '            Dim acc = Await api.GetWallet(A.InvestAccountID).ConfigureAwait(False)
        '            If acc IsNot Nothing Then
        '                If acc.AvailableBalances(T.coinCode) >= T.amount Then
        '                    Dim req As New WyreApi.Model.TransferRequest With {
        '                    .Source = acc.Srn,
        '                    .SourceAmount = T.amount,
        '                    .SourceCurrency = T.coinCode,
        '                    .Dest = If(T.coinCode.ToLower = "btc", "bitcoin:", "ethereum:") & T.toWallet,
        '                    .DestCurrency = T.coinCode,
        '                    .AutoConfirm = True,
        '                    .CustomId = "I" & T.id,
        '                    .AmountIncludesFees = True,
        '                    .Preview = False
        '                    }
        '                    Dim tr = Await api.Transfer(req).ConfigureAwait(False)
        '                    'Dim tr = Await api.CreateTransfer(acc.Srn, T.amount, "USDC", "ethereum:" & T.toWallet, 0, "USDC", True, "I" & T.id, True, False).ConfigureAwait(False)
        '                    T.marketTxID = tr.Id
        '                    Dim pList As New List(Of SqlParameter)
        '                    pList.Add(New SqlParameter("@id", T.id))
        '                    pList.Add(New SqlParameter("@customerID", CustomerID))
        '                    'pList.Add(New SqlParameter("@appID", A.ID))
        '                    pList.Add(New SqlParameter("@accountID", DBNull.Value))
        '                    pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
        '                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
        '                    pList.Add(New SqlParameter("@confirmDate", Now))
        '                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
        '                Else
        '                    Await CancelTransactionWithError(T, A, Nothing, "Not enough coins on balance").ConfigureAwait(False)
        '                    Return
        '                End If
        '            End If
        '        End If
        '    Catch ex As Exception
        '        lastException = ex
        '    End Try

        '    If lastException IsNot Nothing Then
        '        Dim pList As New List(Of SqlParameter)
        '        pList.Add(New SqlParameter("@id", T.ParentTransactionID))
        '        pList.Add(New SqlParameter("@customerID", CustomerID))
        '        pList.Add(New SqlParameter("@createBy", DBNull.Value))
        '        pList.Add(New SqlParameter("@confirmDate", Now))
        '        pList.Add(New SqlParameter("@lastError", lastException.Message))
        '        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)

        '        If lastException.ToString.Contains("Transfer limit exceeded") Then
        '            Await CancelTransactionWithError(T, A, Nothing, "Transfer limit exceeded").ConfigureAwait(False)
        '        Else
        '            Throw New Exception("Error processSendWyre", lastException)
        '        End If
        '    End If
        'Finally
        '    SubTask.Exit()
        'End Try
    End Function

    Private Async Function ProcessSendWyre4(T As InvestTransaction, A As CustomerApp) As Task
        Return
        'SubTask.Enter("ProcessSendWyre4")
        'Try

        '    Dim newConfirmStatus As Integer
        '    Dim pList As New List(Of SqlParameter)
        '    Dim coin = Coins.FindCoin(T.coinCode, T.network)
        '    Dim api = New WyreApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey)
        '    If T.typeID = eInvestTransactionType.Deposit Then
        '        newConfirmStatus = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(coin, T.txID), Nothing, coin, 2).ConfigureAwait(False)
        '        If newConfirmStatus <> eTransactionStatus.Processing Then
        '            pList.Add(New SqlParameter("@id", T.id))
        '            pList.Add(New SqlParameter("@customerID", CustomerID))
        '            'pList.Add(New SqlParameter("@appID", A.ID))
        '            pList.Add(New SqlParameter("@accountID", DBNull.Value))
        '            If newConfirmStatus = eTransactionStatus.Complete Then
        '                Dim trList = Await api.ListTransfers().ConfigureAwait(False)
        '                Dim tr = trList.Data.FirstOrDefault(Function(x) x?.BlockchainTxId = T.txID)
        '                If tr IsNot Nothing AndAlso tr.Status = "COMPLETED" Then
        '                    T.marketTxID = tr.Id
        '                    pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
        '                    lastUpdated(CustomerID) = Today.AddDays(-1)

        '                    Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txID, coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
        '                    Dim gasUsedFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, details.gasUsedEth).ConfigureAwait(False)
        '                    If gasUsedFiat <> 0 Then
        '                        Await PendingTransactionHandler.InsertTransactionFeeAsync(CustomerID, T.ParentTransactionID, 0, -gasUsedFiat, Customer.TotalFee(Customer.eFee.Wallet, gasUsedFiat, T.amountFiat).Amount * -1, eTransactrionFeeType.Transaction, T.txID, 0, 0).ConfigureAwait(False)
        '                    End If
        '                    lastUpdated(CustomerID) = Today.AddDays(-1)
        '                Else
        '                    Return
        '                End If
        '            Else
        '                Return
        '            End If
        '            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
        '            pList.Add(New SqlParameter("@confirmDate", Now))
        '            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray()).ConfigureAwait(False)
        '        End If
        '    ElseIf T.typeID = eInvestTransactionType.Withdrawal Then
        '        Dim mtx = Await api.GetTransfer(T.marketTxID).ConfigureAwait(False)
        '        If mtx?.CompletedAt.HasValue Then
        '            Dim txID = If(mtx.BlockchainTxId, If(mtx.BlockchainTx?.networkTxId, T.marketTxID))
        '            pList.Add(New SqlParameter("@id", T.id))
        '            pList.Add(New SqlParameter("@customerID", CustomerID))
        '            'pList.Add(New SqlParameter("@appID", A.ID))
        '            pList.Add(New SqlParameter("@accountID", DBNull.Value))
        '            pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
        '            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
        '            pList.Add(New SqlParameter("@confirmDate", Now))
        '            pList.Add(New SqlParameter("@txID", txID))
        '            pList.Add(New SqlParameter("@withdrawAmount", mtx.DestAmount))
        '            pList.Add(New SqlParameter("@withdrawAmountFiat", CoinRates.ConvertAmountAsync(T.coinCode, FiatCode, mtx.DestAmount)))
        '            pList.Add(New SqlParameter("@withdrawFeeAmount", mtx.TotalFees))
        '            pList.Add(New SqlParameter("@withdrawFeeAmountFiat", CoinRates.ConvertAmountAsync(T.coinCode, FiatCode, mtx.TotalFees)))

        '            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
        '            Await PendingTransactionHandler.InsertTransactionFeeAsync(CustomerID, T.ParentTransactionID, 0, -mtx.TotalFees, 0, eTransactrionFeeType.Transaction, txID, 0, 0).ConfigureAwait(False)
        '            lastUpdated(CustomerID) = Today.AddDays(-1)

        '        ElseIf mtx?.CancelledAt.HasValue Then
        '            Await CancelTransactionWithError(T, A, Nothing, "Cancelled on interest market").ConfigureAwait(False)
        '        End If
        '    End If
        'Finally
        '    SubTask.Exit()
        'End Try
    End Function
#End Region
#Region "CoinChange part"
    Private Async Function UpdateBalanceCoinChange(W As CustomerAccount, A As InvestBalanceOld) As Task
        SubTask.Enter("UpdateBalanceCoinChange")
        Try
            Dim api = New CoinChangeApi.ApiClient(CoinChangeBaseUrl, W.App.InvestSecretKey)
            Dim bList = Await api.GetClientBalancesAsync(W.App.InvestAccountID).ConfigureAwait(False)
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", A.id))
            pList.Add(New SqlParameter("@accountID", W.ID))
            Dim bal = bList.FirstOrDefault(Function(x) x.asset_id.ToLower = W.App.bankName.ToLower)
            If bal IsNot Nothing Then
                A.balance = bal.total
            Else
                A.balance = 0
            End If
            pList.Add(New SqlParameter("@balance", A.balance))
            A.customerID = CustomerID
            pList.Add(New SqlParameter("@customerID", CustomerID))
            If A.updateDate < Today Then
                A.pendingAccrual += A.dailyAccrual * Math.Round((Today - A.updateDate.Date).TotalDays)
            End If

            If bal.last_payout_date > A.lastAccrualDt Then
                A.lastAccrualDt = bal.last_payout_date
                pList.Add(New SqlParameter("@lastAccrualDt", A.lastAccrualDt))
                A.accrued += bal.last_payout_amount
                pList.Add(New SqlParameter("@accrued", A.accrued))
                'A.pendingAccrual = bal.earn_1d
                'A.marketPendingAccrual = bal.earn_1d
            End If
            pList.Add(New SqlParameter("@pendingAccrual", A.pendingAccrual))
            A.marketAccrued = CDec(If(bal.earn_total, 0))
            pList.Add(New SqlParameter("@marketAccrued", A.marketAccrued))
            A.marketDailyAccrual = CDec(If(bal.earn_1d, 0))
            pList.Add(New SqlParameter("@marketDailyAccrual", A.marketDailyAccrual))
            A.marketPendingAccrual = CDec(If(bal.earn_1d, 0))
            pList.Add(New SqlParameter("@marketPendingAccrual", A.marketPendingAccrual))
            A.nextPayoutDt = Today.AddDays(1)
            pList.Add(New SqlParameter("@nextPayoutDt", A.nextPayoutDt))
            A.dailyAccrual = CDec(If(bal.earn_1d, 0))
            pList.Add(New SqlParameter("@dailyAccrual", A.dailyAccrual))

            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestBalances", pList.ToArray).ConfigureAwait(False)
            If dt.Rows.Count > 0 Then
                A.id = CInt(dt.Rows(0)("id"))
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ProcessCoinChange(T As InvestTransaction, A As CustomerApp) As Task
        SubTask.Enter("ProcessCoinChange")
        Try

            Dim api = New CoinChangeApi.ApiClient(CoinChangeBaseUrl, A.InvestSecretKey)
            Dim assets = Await api.GetAssetsAsync().ConfigureAwait(False)
            If Not assets.Exists(Function(x) x.id = T.coinCode) Then
                Await CancelTransactionWithError(T, A, Nothing, "CoinChange: Coin code not found in the list of assets")
                Return
            End If
            If T.typeID = eInvestTransactionType.Deposit Then
                Dim W = Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.fromWallet.ToLower AndAlso x.CoinCode.ToLower = T.coinCode.ToLower AndAlso x.network.ToLower = T.network.ToLower)
                If W Is Nothing Then
                    Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(reserveID).ConfigureAwait(False)
                    Dim rwallet = pool.Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.fromWallet.ToLower)
                    If rwallet IsNot Nothing Then
                        W = New CustomerAccount() With {
                            .App = New CustomerApp() With {
                                .secretKeyID = rwallet.privateKeyID,
                                .bankID = rwallet.address
                            }
                        }
                    End If
                End If
                If W Is Nothing Then
                    Await CancelTransactionWithError(T, A, W, T.fromWallet & " wallet not found").ConfigureAwait(False)
                    Return
                End If
                If String.IsNullOrEmpty(A.InvestAccountID) Then
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@userID", masterUserID))
                    Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetUser", pList.ToArray).ConfigureAwait(False)
                    If dt.Rows.Count = 0 Then
                        Await CancelTransactionWithError(T, A, W, "User not found").ConfigureAwait(False)
                        Return
                    End If
                    Dim req As New CoinChangeApi.Model.CreateClientRequest With {
                        .client_id = "C" & CustomerID.ToString & "A" & A.ID.ToString,
                        .first_name = GlobalStaffing.Common.ConvertString(dt.Rows(0)("fname")),
                        .last_name = GlobalStaffing.Common.ConvertString(dt.Rows(0)("lname")),
                        .withdrawal_wallets = New List(Of CoinChangeApi.Model.WithdrawalWallet)({
                            New CoinChangeApi.Model.WithdrawalWallet() With {.address = IncomingAddress, .asset_id = A.bankName}})}
                    If A.Provider <> eNetworkProvider.Wyre Then
                        Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(reserveID).ConfigureAwait(False)
                        Dim rwallet = ReservePoolMgr.GetPoolConsolidationWallet(pool, A.bankName, A.Network)
                        req.withdrawal_wallets.Add(New CoinChangeApi.Model.WithdrawalWallet() With {.address = rwallet.address, .asset_id = A.bankName})
                    End If
                    Await api.CreateClientAsync(req).ConfigureAwait(False)
                    pList.Clear()
                    pList.Add(New SqlParameter("@id", A.ID))
                    pList.Add(New SqlParameter("@customerID", A.customerID))
                    pList.Add(New SqlParameter("@groupID", A.groupID))
                    pList.Add(New SqlParameter("@investAccountID", req.client_id))
                    dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pList.ToArray()).ConfigureAwait(False)
                    If dt.Rows(0)("id") = A.ID Then
                        A.InvestAccountID = req.client_id
                        SessionBasket.Apps(CustomerID) = Nothing
                    End If
                End If
                Dim wlts = Await api.GetClientDepositAddressAsync(A.InvestAccountID, T.coinCode).ConfigureAwait(False)
                Dim address = wlts.FirstOrDefault(Function(x) x.asset_id.ToLower = T.coinCode.ToLower)?.address
                If String.IsNullOrEmpty(address) Then
                    Await CancelTransactionWithError(T, A, W, T.coinCode & " deposit address not found").ConfigureAwait(False)
                    Return
                End If
                Dim coin = Coins.FindCoin(T.coinCode, T.network)
                If coin Is Nothing Then
                    Await CancelTransactionWithError(T, A, W, T.coinCode & " coin not found").ConfigureAwait(False)
                    Return
                End If
                If Customer.allowGasReplenish AndAlso coin.CoinCode.ToLower <> "btc" AndAlso PendingTransactionHandler.IsEthReplenishmentAvailable(Me.Customer.themeURL, coin) Then
                    Dim reserve As Decimal = 0
                    If coin.CoinCode.ToLower = "eth" Then
                        reserve = T.amount
                    End If
                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Me.Customer.themeURL, Nothing, 0, 0, T.id, GetReplenishmentConfig(eReplenishmentType.Regular, W), W.address, FiatCode, reserve, coin, "", True).ConfigureAwait(False)
                    If String.IsNullOrEmpty(id) Then
                        Await SaveTransactionError(T, "Waiting gas replenishment available").ConfigureAwait(False)
                        Return
                    End If
                End If
                Dim te = Await PendingTransactionHandler.SendAsync(CN, T.ParentTransaction, 0, 0, T.id, W.address, W.PrivateKey, W.SignerKey, W.PrivateKeyID, W.SignerKeyID, address, coin, T.amount * CDec(Math.Pow(10, coin.Decimals)), Nothing, T.lostTxID, False, False, "invest" & T.id).ConfigureAwait(False)
                If te.LastError IsNot Nothing AndAlso TypeOf te.LastError Is LostTransactionException Then
                    Dim ex = DirectCast(te.LastError, LostTransactionException)
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@lostTxID", ex.txID))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
                End If
                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                    Await CancelTransactionWithError(T, A, W, "Error on SendAsync: " & te?.LastError.Message).ConfigureAwait(False)
                    Return
                Else
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    'pList.Add(New SqlParameter("@appID", A.ID))
                    'If W.ID > 0 Then pList.Add(New SqlParameter("@accountID", W.ID)) 'commented due to ignoring this parameter in sp on update
                    'pList.Add(New SqlParameter("@toWallet", address))
                    pList.Add(New SqlParameter("@txID", te.TxID))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
                End If
            ElseIf T.typeID = eInvestTransactionType.Withdrawal Then

                Dim txPg = Await api.GetClientTransactionsAsync(A.InvestAccountID).ConfigureAwait(False)
                Dim mtx = txPg.results.FirstOrDefault(Function(x) x.external_tx_id = T.ParentTransactionID)
                'While mtx Is Nothing AndAlso Not String.IsNullOrEmpty(txPg.next) AndAlso txPg.count > 0
                '    txPg = Await api.GetClientTransactionsAsync(nextUrl:=txPg.next).ConfigureAwait(False)
                '    mtx = txPg.results.FirstOrDefault(Function(x) x.external_tx_id = T.ParentTransactionID)
                'End While
                If mtx Is Nothing Then
                    Dim acc = (Await api.GetClientBalancesAsync(A.InvestAccountID).ConfigureAwait(False))?.FirstOrDefault(Function(x) x.asset_id.ToLower = T.coinCode.ToLower)
                    If acc IsNot Nothing Then
                        If acc.available_for_withdrawal >= T.amount Then
                            Dim req As New CoinChangeApi.Model.CreateClientWithdrawalRequest With {
                            .asset_id = T.coinCode,
                            .amount = T.amount.ToString("N"),
                            .client_id = A.InvestAccountID,
                            .destination_address = T.toWallet,
                            .external_tx_id = T.ParentTransactionID}

                            Dim tx = Await api.ClientWithdrawAsync(req).ConfigureAwait(False)
                            If tx Is Nothing OrElse tx.status = CoinChangeApi.Model.eTransactionStatus.FAILED Then
                                Await CancelTransactionWithError(T, A, Nothing, "Failed to start withdrawal transaction on CoinChange side").ConfigureAwait(False)
                                Return
                            End If
                            T.marketTxID = tx.id
                            Dim pList As New List(Of SqlParameter)
                            pList.Add(New SqlParameter("@id", T.id))
                            pList.Add(New SqlParameter("@customerID", CustomerID))
                            pList.Add(New SqlParameter("@accountID", DBNull.Value))
                            pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
                            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                            pList.Add(New SqlParameter("@confirmDate", Now))
                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
                        Else
                            Await CancelTransactionWithError(T, A, Nothing, "Not enough coins on balance").ConfigureAwait(False)
                            Return
                        End If
                    Else
                        Await CancelTransactionWithError(T, A, Nothing, T.coinCode & " balance not found on client's account " & A.InvestAccountID)
                        Return
                    End If
                Else
                    T.marketTxID = mtx.id
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@accountID", DBNull.Value))
                    pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
                End If

            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ProcessCoinChange4(T As InvestTransaction, A As CustomerApp) As Task
        SubTask.Enter("ProcessCoinChange4")
        Try

            Dim newConfirmStatus As Integer
            Dim pList As New List(Of SqlParameter)
            Dim coin = Coins.FindCoin(T.coinCode, T.network)
            Dim api = New CoinChangeApi.ApiClient(CoinChangeBaseUrl, A.InvestSecretKey)
            If T.typeID = eInvestTransactionType.Deposit Then
                Dim tsr = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(coin, T.txID), Nothing, coin, 2).ConfigureAwait(False)
                newConfirmStatus = tsr.Status
                If newConfirmStatus <> eTransactionStatus.Processing Then
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    'pList.Add(New SqlParameter("@appID", A.ID))
                    pList.Add(New SqlParameter("@accountID", DBNull.Value))
                    If newConfirmStatus = eTransactionStatus.Complete Then
                        If T.confirmStatus <> eTransactionStatus.Complete Then ' to call DepositNotify just once and send right timestamp
                            Dim req As New CoinChangeApi.Model.ClientDepositNotifyRequest With {
                            .txhash = T.txID,
                            .amount = T.amount,
                            .asset_id = T.coinCode,
                            .client_id = A.InvestAccountID,
                            .tx_timestamp = T.confirmDate
                            }
                            Await api.ClientDepositNotifyAsync(req).ConfigureAwait(False)
                        End If
                        Dim txPg = Await api.GetClientTransactionsAsync(A.InvestAccountID).ConfigureAwait(False)
                        Dim tr = txPg.results.FirstOrDefault(Function(x) x.txhash = T.txID)
                        While tr Is Nothing AndAlso Not String.IsNullOrEmpty(txPg.next) AndAlso txPg.count > 0
                            txPg = Await api.GetClientTransactionsAsync(nextUrl:=txPg.next).ConfigureAwait(False)
                            tr = txPg.results.FirstOrDefault(Function(x) x.txhash = T.txID)
                        End While

                        If tr IsNot Nothing AndAlso tr.status = CoinChangeApi.Model.eTransactionStatus.SUCCESS Then
                            T.marketTxID = tr.id
                            pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
                            'lastUpdated(CustomerID) = Today.AddDays(-1) 'закомментировал потому, что ниже код повторяется

                            'Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txID, coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                            'Dim gasUsedFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, details.gasUsedEth).ConfigureAwait(False)
                            'If gasUsedFiat <> 0 Then
                            '    Await PendingTransactionHandler.InsertTransactionFeeAsync(CustomerID, T.ParentTransactionID, 0, -gasUsedFiat, Customer.TotalFee(Customer.eFee.Wallet, gasUsedFiat, T.amountFiat).Amount * -1, eTransactrionFeeType.Transaction, T.txID, 0, 0).ConfigureAwait(False)
                            'End If
                            lastUpdated(CustomerID) = Today.AddDays(-1)
                        Else
                            Return
                        End If
                    Else
                        Return
                    End If
                    pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray()).ConfigureAwait(False)
                End If
            ElseIf T.typeID = eInvestTransactionType.Withdrawal Then
                Dim txPg = Await api.GetClientTransactionsAsync(A.InvestAccountID).ConfigureAwait(False)
                Dim mtx = txPg?.results.FirstOrDefault(Function(x) x.id = T.marketTxID)
                'While mtx Is Nothing AndAlso Not String.IsNullOrEmpty(txPg.next) AndAlso txPg.count > 0
                '    txPg = Await api.GetClientTransactionsAsync(nextUrl:=txPg.next).ConfigureAwait(False)
                '    mtx = txPg.results.FirstOrDefault(Function(x) x.id = T.marketTxID)
                'End While
                If mtx?.status = CoinChangeApi.Model.eTransactionStatus.SUCCESS Then
                    Dim txID = If(mtx.txhash, T.marketTxID)
                    Dim d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(txID, coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                    Dim bAmount As Decimal = coin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, coin.Decimals))
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    'pList.Add(New SqlParameter("@appID", A.ID))
                    pList.Add(New SqlParameter("@accountID", DBNull.Value))
                    pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    pList.Add(New SqlParameter("@txID", txID))
                    pList.Add(New SqlParameter("@withdrawAmount", bAmount))
                    pList.Add(New SqlParameter("@withdrawAmountFiat", Decimal.Round(Await CoinRates.ConvertAmountAsync(T.coinCode, FiatCode, bAmount).ConfigureAwait(False), 4)))
                    'pList.Add(New SqlParameter("@withdrawFeeAmount", mtx.TotalFees))
                    'pList.Add(New SqlParameter("@withdrawFeeAmountFiat", CoinRates.ConvertAmountAsync(T.coinCode, FiatCode, mtx.TotalFees)))

                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
                    'Await PendingTransactionHandler.InsertTransactionFeeAsync(CustomerID, T.ParentTransactionID, 0, -mtx.TotalFees, 0, eTransactrionFeeType.Transaction, txID, 0, 0).ConfigureAwait(False)
                    lastUpdated(CustomerID) = Today.AddDays(-1)

                ElseIf mtx?.status = CoinChangeApi.Model.eTransactionStatus.FAILED Then
                    Await CancelTransactionWithError(T, A, Nothing, "Cancelled on interest market").ConfigureAwait(False)
                End If
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function
#End Region

    Public Shared Async Function GetDepositAddress(A As CustomerApp, coin As CryptoCoin) As Task(Of String)
        If A.InvestTypeID = eInvestAccountType.CoinLoan Then
            Dim api = New CoinLoanApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey, A.InvestUsername, A.InvestPassword)
            Dim address = Await api.DepositAddress(coin.CoinCode).ConfigureAwait(False)
            Return address
        ElseIf A.InvestTypeID = eInvestAccountType.SendWyre Then
            Dim api = New WyreApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey)
            Dim acc = Await api.GetWallet(A.InvestAccountID).ConfigureAwait(False)
            Dim address = acc.DepositAddresses(If(coin.isBtcBlockchain, "BTC", "ETH"))
            Return address
        ElseIf A.InvestTypeID = eInvestAccountType.CoinChange Then
            Dim api = New CoinChangeApi.ApiClient(CoinChangeBaseUrl, A.InvestSecretKey)
            Dim wallets = Await api.GetClientDepositAddressAsync(A.InvestAccountID, coin.CoinCode).ConfigureAwait(False)
            Return wallets.FirstOrDefault(Function(x) x.asset_id.ToLower = coin.CoinCode.ToLower)?.address
        Else
            Return Nothing
        End If
    End Function

End Class
