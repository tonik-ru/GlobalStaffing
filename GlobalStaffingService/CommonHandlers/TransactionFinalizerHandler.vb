Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.BlockchainAccess.Kadena
Imports GlobalStaffingCrypto.BlockchainAccess.Model

<WorkingPeriod(60)>
Public Class TransactionFinalizerHandler
    Inherits CommonHandlerBase

    Private _tfs As FinalizationTransactionService
    Private _txService As TransactionsService

    Public Sub New()
        _tfs = ServiceFactory.GetFinalizationTransactionService()
        _txService = ServiceFactory.GetTransactionsService()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Dim pendingTxs = Await _tfs.FindPendingTransactions()

        For Each ftx In pendingTxs
            Try
                Await ProcessTransaction(ftx)
            Catch ex As Exception
                Logger.Log($"TransactionFinalizerHandler. Id: {ftx.Id}, ParentTransactionId: {ftx.ParentTransactionId}", ex)
            End Try
        Next
    End Function

    Private Async Function ProcessTransaction(ftx As FinalizationTransaction) As Task
        If ftx.TransactionConfirmStatus = eTransactionStatus.Cancelled Then
            ftx.Status = eFinalizationTrasactionStatus.Cancelled
            Await _tfs.SaveTransaction(ftx)
            Return
        End If

        If ftx.TransactionConfirmStatus <> eTransactionStatus.Complete Then Return

        If ftx.Status = eFinalizationTrasactionStatus.Pending Then
            Await ProcessStepPending(ftx)
            Return
        End If

        If ftx.Status = eFinalizationTrasactionStatus.TxSent Then
            Await ProcessStepConfirmation(ftx)
        End If

    End Function

    Private Async Function ProcessStepConfirmation(ftx As FinalizationTransaction) As Task
        Dim c = Await ResolveCoin(ftx)
        Dim tsr = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent With {.TxID = ftx.FinalizationTxId}, Nothing, c)
        If tsr.Status = TransactionStatus.Cancelled Then
            Logger.Log($"TransactionFinalizerHandler. Id: {ftx.Id}", "TransactionStatus = Cancelled")
            ftx.Status = eFinalizationTrasactionStatus.Failed
        ElseIf tsr.status = TransactionStatus.Completed Then
            Logger.Info($"TransactionFinalizerHandler. Id: {ftx.Id}", "Transaction confimed")
            ftx.Status = eFinalizationTrasactionStatus.Confirmed
        End If
        Await _tfs.SaveTransaction(ftx)
    End Function

    Private Async Function ProcessStepPending(ftx As FinalizationTransaction) As Task
        Dim accessor = Await ResolveAccessor(ftx)

        If String.IsNullOrEmpty(ftx.FinalizationTxId) Then
            'Dim parentTx = Await _txService.GetTransactionById(ftx.ParentTransactionId, -1)
            'Dim det = parentTx.Details.FirstOrDefault(Function(x) x.fromCoinCode = ftx.CoinCode AndAlso x.Network = ftx.Network AndAlso x.Status.HasValue AndAlso x.Status.Value = True)
            'If det Is Nothing Then
            '    Logger.Log($"TransactionFinalizerHandler. Id: {ftx.Id}", "TransactionDetails not found")
            '    Return
            'End If

            Dim te = Await accessor.GenerateContinuation(ftx.TxId)
            'ftx.TxId = det.txID
            ftx.FinalizationTxId = te.TxID
            ftx.FinalizationRawTx = te.RawTx
            Logger.Info($"TransactionFinalizerHandler. Id: {ftx.Id}", $"Created finalization txid {ftx.FinalizationTxId}")
            Await _tfs.SaveTransaction(ftx)
        End If

        Await accessor.SendTransaction(Nothing, New TransferEvent With {.RawTx = ftx.FinalizationRawTx})
        ftx.Status = eFinalizationTrasactionStatus.TxSent
        Await _tfs.SaveTransaction(ftx)
    End Function

    Private Async Function ResolveAccessor(ftx As FinalizationTransaction) As Task(Of KadenaAccessor)
        Dim c = Await ResolveCoin(ftx)
        Dim accessor = DirectCast(GlobalStaffingCrypto.Crypto.ResolveChainAccessor(c), KadenaAccessor)
        Return accessor
    End Function

    Private Async Function ResolveCoin(ftx As FinalizationTransaction) As Task(Of CryptoCoin)
        Dim allCoins = Await SessionBasket.AllCoins()
        Dim c = allCoins.FindCoin(ftx.CoinCode, ftx.Network)
        Return c
    End Function
End Class