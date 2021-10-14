Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto

<WorkingPeriod(60)>
Public Class WalletConsolidationConfirmationHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Return


            Await RunAsyncImp()
        Catch ex As Exception
            Logger.Log("WalletConsolidationConfirmationHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function RunAsyncImp() As Task
        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spGetPendingConsolidationTransactions")
        Dim txs = dt.Select().Select(Function(x) New ConsolidationTransaction(x)).ToList()

        For Each tx In txs
            Try
                Await ProcessTx(tx)
            Catch ex As Exception
                Logger.Log("WalletConsolidationConfirmationHandler", ex)
            End Try
        Next
    End Function

    Private Async Function ProcessTx(ctx As ConsolidationTransaction) As Task
        Dim DS = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactions", ParametersList.Create("id", ctx.TransactionId).Add("customerID", ctx.CustomerId).Add("type", eTransactionType.Consolidation).ToArray()).ConfigureAwait(False)
        Dim tx = DS.Tables(0).Select().Select(Function(x) New Transaction(CN, x)).FirstOrDefault()

        If tx Is Nothing Then Return
        If tx.confirmStatus <> eTransactionStatus.Complete AndAlso tx.confirmStatus <> eTransactionStatus.Cancelled Then
            Return
        End If

        Dim dstCoin = CoinList.FindCoin(ctx.ToCoinCode, ctx.Network)
        'Dim newDstBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(ctx.ToWallet, dstCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, dstCoin.Decimals))
        Dim srcCoin = CoinList.FindCoin(ctx.FromCoinCode, ctx.Network)
        'Dim newSrcBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(ctx.FromWallet, srcCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, srcCoin.Decimals))

        'load wallet, its ok to load from cache
        Dim wSrc = Await ReservePoolMgr.GetReserveWalletAsync(ctx.FromWalletId)
        Dim wDst = Await ReservePoolMgr.GetReserveWalletAsync(ctx.ToWalletId)

        'refresh balance from blockchain
        'this may fail, so update database only after this call
        Await ReservePoolMgr.RefreshWalletBalance(wSrc, srcCoin)
        Await ReservePoolMgr.RefreshWalletBalance(wDst, dstCoin)

        Dim pl = ParametersList.Create("id", ctx.Id)
        Dim r = Await DB.ExecuteDTAsyncV2(CN, "spConfirmConsolidationTransaction", pl.ToArray())

        'load once more, because we need updated PendingIncome
        wSrc = Await ReservePoolMgr.LoadReserveWalletAsync(ctx.FromWalletId)
        wDst = Await ReservePoolMgr.LoadReserveWalletAsync(ctx.ToWalletId)

        'and cache it
        Await ReservePoolMgr.SetWalletBalanceV2(wSrc, wSrc.WalletBalance)
        Await ReservePoolMgr.SetWalletBalanceV2(wDst, wSrc.WalletBalance)

        Logger.Log($"WalletConsolidationConfirmationHandler", $"Tx confirmed. CTID: {ctx.Id}")
    End Function
End Class
