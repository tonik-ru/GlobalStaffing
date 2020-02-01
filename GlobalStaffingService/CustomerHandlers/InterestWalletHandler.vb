
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto
Imports GlobalStaffingService

<WorkingPeriod(900.0)>
Public Class InterestWalletHandler
    Inherits HandlerBase
    'Private Accounts As List(Of InterestAccount)
    'Private Markets As List(Of InterestMarket)

    Protected Overrides Async Function RunAsync() As Task
        Dim currentTransaction As InvestTransaction = Nothing
        'Dim DS = Await GlobalStaffing.SessionBasket.GetInterestAccountsAsync(CustomerID).ConfigureAwait(False)
        'Markets = DS.Tables(1).Select().Select(Function(R) New InterestMarket(R)).ToList
        'Accounts = DS.Tables(0).Select().Select(Function(R) New InterestAccount(R)).ToList

        Try
            If StartDate > Now Then Return

            Dim tList = Await LoadTransactions(5).ConfigureAwait(False) ' Load interest transactions in progress step 5
            For Each T In tList
                currentTransaction = T
                Dim A = Apps.FirstOrDefault(Function(x) x.ID = T.appID)
                If A Is Nothing Then
                    Await CancelTransactionWithError(T, Nothing, Nothing, "Invest app not found").ConfigureAwait(False)
                    Return
                End If
                Await ProcessTransaction5(currentTransaction, A).ConfigureAwait(False)
            Next

            tList = Await LoadTransactions(4).ConfigureAwait(False) ' Load interest transactions in progress
            For Each T In tList
                currentTransaction = T
                Dim A = Apps.FirstOrDefault(Function(x) x.ID = T.appID)
                If A Is Nothing Then
                    Await CancelTransactionWithError(T, Nothing, Nothing, "Invest account not found").ConfigureAwait(False)
                    Return
                End If
                Await ProcessTransaction4(currentTransaction, A).ConfigureAwait(False)
            Next

            tList = Await LoadTransactions(1).ConfigureAwait(False) ' Load pending interest transactions
            For Each T In tList
                currentTransaction = T
                Dim A = Apps.FirstOrDefault(Function(x) x.ID = T.appID)
                If A Is Nothing Then
                    Await CancelTransactionWithError(T, Nothing, Nothing, "Interest account not found").ConfigureAwait(False)
                    Return
                End If
                Await ProcessTransaction(currentTransaction, A).ConfigureAwait(False)
            Next

        Catch ex As Exception
            Logger.Log("InterestWalletHandler.RunAsync", ex)
        End Try
    End Function

    Private Function LoadTransactions(confirmStatus As Integer) As Task(Of List(Of InvestTransaction))
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@type", -1))
        pList.Add(New SqlParameter("@status", confirmStatus))
        Return LoadTransactions(pList)
    End Function
    Private Async Function LoadTransactions(pList As List(Of SqlParameter)) As Task(Of List(Of InvestTransaction))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetInvestTransaction", pList.ToArray).ConfigureAwait(False)
        Return DT.Select().Select(Function(x) New InvestTransaction(x)).ToList
    End Function

    Private Async Function ProcessTransaction(T As InvestTransaction, A As CustomerApp) As Task
        Select Case A.InvestTypeID
            Case 1
                Await ProcessCoinLoan(T, A).ConfigureAwait(False)
            Case Else
                Await CancelTransactionWithError(T, A, Nothing, "Unknown interest market type").ConfigureAwait(False)
                Return
        End Select
    End Function

    Private Async Function ProcessTransaction4(T As InvestTransaction, A As CustomerApp) As Task
        Select Case A.InvestTypeID
            Case 1
                Await ProcessCoinLoan4(T, A).ConfigureAwait(False)
            Case Else
                Await CancelTransactionWithError(T, A, Nothing, "Unknown interest market type").ConfigureAwait(False)
                Return
        End Select
    End Function

    Private Async Function ProcessTransaction5(T As InvestTransaction, A As CustomerApp) As Task
        Select Case A.InvestTypeID
            Case 1
                Await ProcessCoinLoan5(T, A).ConfigureAwait(False)
            Case Else
                Await CancelTransactionWithError(T, A, Nothing, "Unknown interest market type").ConfigureAwait(False)
                Return
        End Select
    End Function

    Private Async Function CancelTransactionWithError(T As InvestTransaction, A As CustomerApp, Acc As CustomerAccount, errText As String) As Task
        T.confirmStatus = 3
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", T.id))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        If A IsNot Nothing Then
            pList.Add(New SqlParameter("@appID", A.ID))
        Else
            pList.Add(New SqlParameter("@appID", DBNull.Value))
        End If
        If Acc IsNot Nothing Then
            pList.Add(New SqlParameter("@accountID", Acc.ID))
        Else
            pList.Add(New SqlParameter("@accountID", DBNull.Value))
        End If
        pList.Add(New SqlParameter("@confirmStatus", T.confirmStatus))
        pList.Add(New SqlParameter("@confirmDate", Now))
        If Not String.IsNullOrEmpty(errText) Then pList.Add(New SqlParameter("@lastError", errText))
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
    End Function

#Region "CoinLoan part"

    Private Async Function ProcessCoinLoan(T As InvestTransaction, A As CustomerApp) As Task
        Dim api = New CoinLoanApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey, A.InvestUsername, A.InvestPassword)
        If T.typeID = 1 Then
            Dim address = Await api.DepositAddress(T.coinCode).ConfigureAwait(False)
            Dim W = Wallets.FirstOrDefault(Function(x) x.address = T.fromWallet)
            If W Is Nothing Then
                Await CancelTransactionWithError(T, A, W, T.fromWallet & " wallet not found").ConfigureAwait(False)
                Return
            End If
            Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.coinCode.ToLower)
            If coin Is Nothing Then
                Await CancelTransactionWithError(T, A, W, T.coinCode & " coin not found").ConfigureAwait(False)
                Return
            End If
            Dim te = Await Crypto.SendAsync(W.address, W.PrivateKey, address, coin, T.amount, Nothing).ConfigureAwait(False)
            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                Await CancelTransactionWithError(T, A, W, "Error on SendAsync: " & te?.LastError.Message).ConfigureAwait(False)
                Return
            Else
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@appID", A.ID))
                pList.Add(New SqlParameter("@accountID", W.ID))
                pList.Add(New SqlParameter("@toWallet", address))
                pList.Add(New SqlParameter("@txID", te.TxID))
                pList.Add(New SqlParameter("@confirmStatus", 4))
                pList.Add(New SqlParameter("@confirmDate", Now))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray).ConfigureAwait(False)
            End If
        ElseIf T.typeID = 2 Then
            Dim acc = Await api.GetAccount(A.InvestAccountID).ConfigureAwait(False)
            If acc IsNot Nothing Then
                If acc.balance >= T.amount Then
                    T.marketTxID = Await api.Withdrawal(A.InvestAccountID, T.amount).ConfigureAwait(False)

                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@appID", A.ID))
                    pList.Add(New SqlParameter("@accountID", DBNull.Value))
                    pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
                    pList.Add(New SqlParameter("@confirmStatus", 4))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInterestTransaction", pList.ToArray).ConfigureAwait(False)
                Else
                    Await CancelTransactionWithError(T, A, Nothing, "Not enough coins on balance").ConfigureAwait(False)
                    Return
                End If
            End If
        End If
    End Function

    Private Async Function ProcessCoinLoan4(T As InvestTransaction, A As CustomerApp) As Task
        Dim newConfirmStatus As Integer
        Dim pList As New List(Of SqlParameter)
        Dim coin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = T.coinCode.ToLower)
        Dim api = New CoinLoanApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey, A.InvestUsername, A.InvestPassword)
        If T.typeID = 1 Then
            newConfirmStatus = Await Crypto.GetTransactionStatusAsync(T.txID, coin).ConfigureAwait(False)
            If newConfirmStatus <> 4 Then
                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@appID", A.ID))
                pList.Add(New SqlParameter("@accountID", DBNull.Value))
                If newConfirmStatus = 2 Then
                    Dim payList = Await api.PaymentList().ConfigureAwait(False)
                    Dim payment = payList.FirstOrDefault(Function(x) x?.details.hash = T.txID)
                    If payment IsNot Nothing AndAlso payment.details.confirmations >= payment.details.confirmations_target Then
                        Dim acc = Await PrepareCoinLoanSubAccount(A, T.coinCode).ConfigureAwait(False)
                        T.marketTxID = Await api.Deposit(acc, T.amount).ConfigureAwait(False)
                        pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
                    Else
                        Return
                    End If
                ElseIf newConfirmStatus = 3 Then
                    pList.Add(New SqlParameter("@confirmStatus", 3))
                Else
                    Return
                End If
                pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                pList.Add(New SqlParameter("@confirmDate", Now))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInterestTransaction", pList.ToArray()).ConfigureAwait(False)
            End If
        ElseIf T.typeID = 2 Then
            Dim mtx = Await api.GetTransaction(T.marketTxID).ConfigureAwait(False)
            If mtx.completed_at > #1/1/2000# Then
                T.marketTxID = Await api.PaymentWithdrawal(T.toWallet, mtx.amount, T.coinCode).ConfigureAwait(False)
                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@appID", A.ID))
                pList.Add(New SqlParameter("@accountID", DBNull.Value))
                pList.Add(New SqlParameter("@marketTxID", T.marketTxID))
                pList.Add(New SqlParameter("@confirmStatus", 5))
                pList.Add(New SqlParameter("@confirmDate", Now))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInterestTransaction", pList.ToArray).ConfigureAwait(False)
            ElseIf mtx.cancelled_at > #1/1/2000# Then
                Await CancelTransactionWithError(T, A, Nothing, "Cancelled on interest market").ConfigureAwait(False)
            End If
        End If
    End Function

    Private Async Function ProcessCoinLoan5(T As InvestTransaction, A As CustomerApp) As Task
        Dim pList As New List(Of SqlParameter)
        Dim api = New CoinLoanApi.ApiClient(A.InvestAccessKey, A.investSecretKey, A.InvestUsername, A.InvestPassword)
        If T.typeID = 1 Then
            Await CancelTransactionWithError(T, A, Nothing, "Wrong transaction processing step for CoinLoan").ConfigureAwait(False)
        ElseIf T.typeID = 2 Then
            Dim list = Await api.PaymentList().ConfigureAwait(False)
            Dim ph = list.FirstOrDefault(Function(x) x.id = T.marketTxID)
            If ph IsNot Nothing Then
                If ph.status = "completed" AndAlso ph.details.confirmations >= ph.details.confirmations_target AndAlso Not String.IsNullOrEmpty(ph.details.hash) Then
                    pList.Add(New SqlParameter("@id", T.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@appID", A.ID))
                    pList.Add(New SqlParameter("@accountID", DBNull.Value))
                    pList.Add(New SqlParameter("@txID", ph.details.hash))
                    pList.Add(New SqlParameter("@confirmStatus", 2))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInterestTransaction", pList.ToArray).ConfigureAwait(False)
                ElseIf ph.status = "cancelled" Then
                    Await CancelTransactionWithError(T, A, Nothing, "Cancelled withdrawal from interest market")
                End If
            End If
        End If

    End Function

    Private Async Function PrepareCoinLoanSubAccount(A As CustomerApp, coinCode As String) As Task(Of String)
        Dim api = New CoinLoanApi.ApiClient(A.InvestAccessKey, A.InvestSecretKey, A.InvestUsername, A.InvestPassword)
        Dim accList = Await api.GetAccountList(coinCode, CustomerID.ToString).ConfigureAwait(False)
        If accList?.results.Count > 0 Then
            Return accList.results(0).id
        End If
        Return Await api.CreateAccount(CustomerID.ToString(), coinCode).ConfigureAwait(False)
    End Function
#End Region

End Class
