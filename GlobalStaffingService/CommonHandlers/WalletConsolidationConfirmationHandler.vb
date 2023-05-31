Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Biz.Services.Accounting
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto

<WorkingPeriod(60)>
Public Class WalletConsolidationConfirmationHandler
    Inherits CommonHandlerBase

    Private etherTokenService As EtherTokenService = ServiceFactory.GetEtherTokenService()
    Private cs As CoinService = ServiceFactory.GetCoinService()

    Protected Overrides Async Function RunAsync() As Task
        Try
            Await RunAsyncImp()
        Catch ex As Exception
            Logger.Log("WalletConsolidationConfirmationHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function RunAsyncImp() As Task
        Dim txs = Await ServiceFactory.GetConsolidationTransactionService().GetPendingConsolidationTransactions()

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

        'we don't need this any more. everything should be done in respective procs of pending trnasactions handler
        'Await SaveInAccountingRegister(ctx, tx)

        'load wallet, its ok to load from cache
        Dim wSrc = Await ReservePoolMgr.GetReserveWalletAsync(ctx.FromWalletId)
        Dim wDst = Await ReservePoolMgr.GetReserveWalletAsync(ctx.ToWalletId)

        Dim dstCoin = CoinList.FindCoin(wDst.coinCode, wDst.network)
        'Dim newDstBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(ctx.ToWallet, dstCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, dstCoin.Decimals))
        Dim srcCoin = CoinList.FindCoin(wSrc.coinCode, wDst.network)
        'Dim newSrcBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(ctx.FromWallet, srcCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, srcCoin.Decimals))


        'Dim totalFeeFiat = Await GetTotalFeeFiat(ctx, tx)
        Dim pl = ParametersList.Create("id", ctx.Id)
        Dim r = Await DB.ExecuteDTAsyncV2(CN, "spConfirmConsolidationTransactionV2", pl.ToArray())


        'refresh balance from blockchain
        'this may fail, so try/catch
        Try
            Await ReservePoolMgr.RefreshWalletBalance(wSrc, srcCoin)
            Await ReservePoolMgr.RefreshWalletBalance(wDst, dstCoin)
        Catch ex As Exception

        End Try


        'load once more, because we need updated PendingIncome
        wSrc = Await ReservePoolMgr.LoadReserveWalletAsync(ctx.FromWalletId)
        wDst = Await ReservePoolMgr.LoadReserveWalletAsync(ctx.ToWalletId)

        'and cache it
        Await ReservePoolMgr.SetWalletBalanceV2(wSrc, wSrc.WalletBalance)
        Await ReservePoolMgr.SetWalletBalanceV2(wDst, wDst.WalletBalance)

        Logger.Info($"WalletConsolidationConfirmationHandler", $"Tx confirmed. CTID: {ctx.Id}")
    End Function

    Private Async Function GetTotalFeeFiat(ctx As ConsolidationTransaction, tx As Transaction) As Task(Of Decimal)
        Dim pl = ParametersList.Create("transactionID", tx.id)
        Dim res = Await DB.ExecuteScalarAsync(Of Decimal)(CN, "spGetTransactionDetails", pl.ToArray()).ConfigureAwait(False)
        Return res

        'Dim valueFiatDiff = tx.toAmountFiat - tx.fromAmountFiat
        'Return Task.FromResult(valueFiatDiff)

        'Dim td = Await GetTransactionDetailsAsync(tx.id)
        'Dim fromCC = CoinList.FindCoin(tx.fromCoinCode, tx.Network)
        'Dim feeFiat = td.GasFiat

        ''we are missing withdrawal fee here!!!!
        'Dim fees = Await GetFeeDetails(tx.id)
        'Dim feeAmount = fees.Where(Function(x) x.TypeId = eExchangeFeeType.Conversion OrElse x.TypeId = eExchangeFeeType.Withdrawal) _
        '    .Select(Function(x) -x.Amount) _
        '    .DefaultIfEmpty() _
        '    .Sum()

        'feeFiat = feeFiat + feeAmount
        'Return feeFiat
    End Function

    Private Async Function GetTransactionDetailsAsync(txId As Integer) As Task(Of TransactionDetail)
        Dim pl = ParametersList.Create("transactionID", txId).Add("status", 2)
        Dim res = Await DB.ExecuteListAsync(Of TransactionDetail)(CN, "spGetTransactionDetails", pl.ToArray()).ConfigureAwait(False)
        Return res.FirstOrDefault()
    End Function

    'Private Async Function SaveInAccountingRegister(ctx As ConsolidationTransaction, tx As Transaction) As Task
    '    Dim ars = ServiceFactory.GetAccountingRegisterService()
    '    Dim cs = ServiceFactory.GetCoinService()
    '    Dim aps = ServiceFactory.GetAccountingPlanService()

    '    Dim docMoves = New List(Of AccountingRegisterItem)()
    '    Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.ReserveConsolidation, ctx.Id)
    '    Dim arm = arMoves.FirstOrDefault()
    '    Dim td = Await GetTransactionDetailsAsync(tx.id)
    '    Dim fromCC = CoinList.FindCoin(tx.fromCoinCode, tx.Network)
    '    'Dim gasIncluded = tx.fromCoinCode = tx.toCoinCode AndAlso (tx.fromAmount - td.GasUsed = tx.toAmount)

    '    'in some cases we may send less, than requested. so we need partial to storno for this amount
    '    'if we send to binance we may send more (+gas)
    '    Dim change = 0D
    '    If arm IsNot Nothing Then
    '        change = arm.AmountCoinCt - tx.fromAmount
    '        Dim changeFiat = tx.toAmountFiat / tx.toAmount * change
    '        If change <> 0 Then
    '            Dim storno = New AccountingRegisterItem With
    '            {
    '                .RecorderType = arm.RecorderType,
    '                .RecorderId = arm.RecorderId,
    '                .AccountIdDt = arm.AccountIdDt,
    '                .AccountIdCt = arm.AccountIdCt,
    '                .CustomerIdDt = arm.CustomerIdDt,
    '                .CustomerIdCt = arm.CustomerIdCt,
    '                .AmountFiat = -changeFiat,
    '                .CoinIdDt = arm.CoinIdDt,
    '                .CoinIdCt = arm.CoinIdCt,
    '                .AmountCoinDt = -change,
    '                .AmountCoinCt = -change,
    '                .WalletTypeDt = arm.WalletTypeDt,
    '                .WalletIdDt = arm.WalletIdDt,
    '                .WalletAddressDt = arm.WalletAddressDt,
    '                .WalletTypeCt = arm.WalletTypeCt,
    '                .WalletIdCt = arm.WalletIdCt,
    '                .WalletAddressCt = arm.WalletAddressCt,
    '                .TransferReason = arm.TransferReason
    '            }
    '            'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(storno)
    '            docMoves.Add(storno)
    '        End If
    '    End If

    '    Dim gasIncluded = fromCC.IsNative
    '    Dim gasCoin = Await cs.GetByCodeAsync(fromCC.NativeCoinCode)
    '    Dim gasFee = td.GasUsed
    '    Dim fromAmount = tx.fromAmount
    '    If gasIncluded Then
    '        fromAmount = fromAmount - gasFee
    '    End If
    '    Dim ar = New AccountingRegisterItem With
    '    {
    '        .RecorderType = eDocumentType.ReserveConsolidation,
    '        .RecorderId = ctx.Id,
    '        .AccountIdDt = aps.GetByCode("1").Id,
    '        .AccountIdCt = aps.GetByCode("3").Id,
    '        .CustomerIdDt = ctx.CustomerId,
    '        .CustomerIdCt = ctx.CustomerId,
    '        .AmountFiat = tx.toAmountFiat,
    '        .CoinIdDt = (Await cs.GetByCodeAsync(ctx.ToCoinCode)).Id,
    '        .CoinIdCt = (Await cs.GetByCodeAsync(ctx.FromCoinCode)).Id,
    '        .AmountCoinDt = tx.toAmount,
    '        .AmountCoinCt = fromAmount,
    '        .WalletTypeDt = eWalletType.ReserveWallet,
    '        .WalletIdDt = ctx.ToWalletId,
    '        .WalletAddressDt = ctx.ToWallet,
    '        .WalletTypeCt = eWalletType.ReserveWallet,
    '        .WalletIdCt = ctx.FromWalletId,
    '        .WalletAddressCt = ctx.FromWallet,
    '        .TransferReason = CType(ctx.TransferReason, eTransferReason)
    '    }

    '    'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar)
    '    docMoves.Add(ar)

    '    'add gas to register
    '    If gasFee > 0 Then
    '        Dim accCt = If(gasIncluded, aps.GetByCode("3"), aps.GetByCode("1"))
    '        Dim arFee = New AccountingRegisterItem With
    '        {
    '            .RecorderType = eDocumentType.ReserveConsolidation,
    '            .RecorderId = ctx.Id,
    '            .AccountIdDt = aps.GetByCode("7").Id,
    '            .AccountIdCt = accCt.Id,
    '            .CustomerIdDt = ctx.CustomerId,
    '            .CustomerIdCt = ctx.CustomerId,
    '            .AmountFiat = td.GasFiat,
    '            .CoinIdDt = Nothing,
    '            .CoinIdCt = gasCoin.Id,
    '            .AmountCoinDt = 0,
    '            .AmountCoinCt = td.GasUsed,
    '            .WalletTypeDt = eWalletType.ReserveWallet,
    '            .WalletIdDt = ctx.FromWalletId,
    '            .WalletAddressDt = ctx.FromWallet,
    '            .WalletTypeCt = eWalletType.ReserveWallet,
    '            .WalletIdCt = ctx.ToWalletId,
    '            .WalletAddressCt = ctx.ToWallet,
    '            .TransferReason = eTransferReason.Gas
    '        }
    '        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(arFee)
    '        docMoves.Add(arFee)

    '    End If

    '    'we are missing withdrawal fee here!!!!
    '    Dim fees = Await GetFeeDetails(tx.id)
    '    Dim feeAmount = fees.Where(Function(x) x.TypeId = eExchangeFeeType.Conversion OrElse x.TypeId = eExchangeFeeType.Withdrawal) _
    '        .Select(Function(x) -x.Amount) _
    '        .DefaultIfEmpty() _
    '        .Sum()

    '    If feeAmount <> 0 Then
    '        Dim arFee = New AccountingRegisterItem With
    '        {
    '            .RecorderType = eDocumentType.ReserveConsolidation,
    '            .RecorderId = ctx.Id,
    '            .AccountIdDt = aps.GetByCode("7").Id,
    '            .AccountIdCt = aps.GetByCode("3").Id,
    '            .CustomerIdDt = ctx.CustomerId,
    '            .CustomerIdCt = ctx.CustomerId,
    '            .AmountFiat = feeAmount,
    '            .CoinIdDt = Nothing,
    '            .CoinIdCt = Nothing,
    '            .AmountCoinDt = 0,
    '            .AmountCoinCt = 0,
    '            .TransferReason = eTransferReason.ExchangeCommission
    '        }
    '        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(arFee)
    '        docMoves.Add(arFee)
    '    End If

    '    Dim rateDiff = arm.AmountFiat - change - tx.toAmountFiat - If(gasIncluded, td.GasFiat, 0) - feeAmount
    '    If rateDiff <> 0 Then
    '        Dim arRD = New AccountingRegisterItem With
    '        {
    '            .RecorderType = eDocumentType.ReserveConsolidation,
    '            .RecorderId = ctx.Id,
    '            .AccountIdDt = aps.GetByCode("7").Id,
    '            .AccountIdCt = aps.GetByCode("3").Id,
    '            .CustomerIdDt = ctx.CustomerId,
    '            .CustomerIdCt = ctx.CustomerId,
    '            .AmountFiat = rateDiff,
    '            .CoinIdDt = Nothing,
    '            .CoinIdCt = Nothing,
    '            .AmountCoinDt = 0,
    '            .AmountCoinCt = 0,
    '            .TransferReason = eTransferReason.RateDiff
    '        }
    '        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(arRD)
    '        docMoves.Add(arRD)
    '    End If

    '    Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(docMoves).ConfigureAwait(False)
    'End Function

    Private Async Function GetFeeDetails(id As Integer) As Task(Of List(Of ExchangeFeeAmount))
        Dim pl = ParametersList.Create("@transactionID", id)
        Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactionFeeDetails", pl.ToArray())
        Return ds.Tables(1).Select().Select(Function(x) New ExchangeFeeAmount(x)).ToList()
    End Function
End Class
