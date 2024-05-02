Option Strict On
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Biz.Services.Accounting
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports NBitcoin

<WorkingPeriod(60)>
Public Class WalletConsolidationConfirmationHandler
    Inherits CommonHandlerBase

    Private etherTokenService As EtherTokenService = ServiceFactory.GetEtherTokenService()
    Private cs As CoinService = ServiceFactory.GetCoinService()

    Protected Overrides Async Function RunAsync() As Task
        Try
            Await RunAsyncImp().ConfigureAwait(False)
            Await RunReserveCorrectionAsync().ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("WalletConsolidationConfirmationHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function RunAsyncImp() As Task
        Dim txs = Await ServiceFactory.GetConsolidationTransactionService().GetPendingConsolidationTransactions().ConfigureAwait(False)

        For Each tx In txs
            Try
                Await ProcessTx(tx).ConfigureAwait(False)
            Catch ex As Exception
                Logger.Log("WalletConsolidationConfirmationHandler", ex)
            End Try
        Next
    End Function

    Private Async Function ProcessTx(ctx As ConsolidationTransaction) As Task
        Dim DS = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactions", ParametersList.Create("id", ctx.TransactionId).Add("customerID", ctx.CustomerId).Add("type", eTransactionType.Consolidation).ToArray()).ConfigureAwait(False)
        Dim tx = DS.Tables(0).Select().Select(Function(x) New GlobalStaffing.Transaction(CN, x)).FirstOrDefault()

        If tx Is Nothing Then Return
        If tx.confirmStatus <> eTransactionStatus.Complete AndAlso tx.confirmStatus <> eTransactionStatus.Cancelled Then
            Return
        End If

        'we don't need this any more. everything should be done in respective procs of pending trnasactions handler
        'Await SaveInAccountingRegister(ctx, tx)

        Dim useDstWallet = ctx.ToWalletId.HasValue AndAlso ctx.ToWalletId > 0
        Dim wDst As ReserveWallet = Nothing

        'load wallet, its ok to load from cache
        Dim wSrc = Await ReservePoolMgr.GetReserveWalletAsync(ctx.FromWalletId).ConfigureAwait(False)
        If useDstWallet Then
            wDst = Await ReservePoolMgr.GetReserveWalletAsync(ctx.ToWalletId.Value).ConfigureAwait(False)
        End If

        Dim srcCoin = CoinList.FindCoin(wSrc.coinCode, wSrc.network)

        'Dim totalFeeFiat = Await GetTotalFeeFiat(ctx, tx)
        Dim pl = ParametersList.Create("id", ctx.Id)
        Dim r = Await DB.ExecuteDTAsyncV2(CN, "spConfirmConsolidationTransactionV2", pl.ToArray()).ConfigureAwait(False)


        'refresh balance from blockchain
        'this may fail, so try/catch
        Try
            Await ReservePoolMgr.RefreshWalletBalance(wSrc, srcCoin).ConfigureAwait(False)
            If useDstWallet Then
                Dim dstCoin = CoinList.FindCoin(wDst.coinCode, wDst.network)
                Await ReservePoolMgr.RefreshWalletBalance(wDst, dstCoin).ConfigureAwait(False)
            End If
        Catch ex As Exception

        End Try


        'load once more, because we need updated PendingIncome
        wSrc = Await ReservePoolMgr.LoadReserveWalletAsync(ctx.FromWalletId).ConfigureAwait(False)
        'and cache it
        Await ReservePoolMgr.SetWalletBalanceV2(wSrc, wSrc.WalletBalance).ConfigureAwait(False)

        If useDstWallet Then
            wDst = Await ReservePoolMgr.LoadReserveWalletAsync(ctx.ToWalletId.Value).ConfigureAwait(False)
            Await ReservePoolMgr.SetWalletBalanceV2(wDst, wDst.WalletBalance).ConfigureAwait(False)
        End If

        Logger.Info($"WalletConsolidationConfirmationHandler", $"Tx confirmed. CTID: {ctx.Id}")
    End Function

    Private Async Function GetTotalFeeFiat(ctx As ConsolidationTransaction, tx As GlobalStaffing.Transaction) As Task(Of Decimal)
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
        Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactionFeeDetails", pl.ToArray()).ConfigureAwait(False)
        Return ds.Tables(1).Select().Select(Function(x) New ExchangeFeeAmount(x)).ToList()
    End Function

    Protected Property CorrectionLastRun As Date

    Private Async Function RunReserveCorrectionAsync() As Task
        If Now.AddHours(-1) > CorrectionLastRun Then
            CorrectionLastRun = Now
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spGetConsolidationLosses").ConfigureAwait(False)
            If dt.Rows.Count = 0 Then Return
            Dim grp = dt.Select().GroupBy(Function(x) GlobalStaffing.Common.ConvertInteger(x("reserveID")))
            For Each G In grp
                'commented out: if we have a group so we have at least on record
                'If G.Count = 0 Then Continue For
                Dim reserveID = G.Key
                If reserveID <= 0 Then Continue For
                Dim amount = G.Sum(Function(x) GlobalStaffing.Common.ConvertDecimal(x("lossAmount")))
                ' if loss amount > 100 or last correction was more than 7 days ago then do correction now else check another reserveID
                If Math.Abs(amount) < 100 AndAlso G.Min(Function(x) GlobalStaffing.Common.ConvertDate(x("dt"))).AddDays(7) > Now Then Continue For
                ' if amount <0 then burn. but in case we have amount>0 (maybe never possible) then mint
                Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(reserveID).ConfigureAwait(False)
                Dim C = Await ServiceFactory.GetCustomerService().GetById(pool.MasterCustomerId).ConfigureAwait(False)
                Dim app = Await ServiceFactory.GetCustomerAppService().FindByAddress(C.FeeServiceWallet, "USDC", "ETH").ConfigureAwait(False)
                If app Is Nothing Then Continue For
                Dim bbID As Integer
                'Dim dtProfiles = Await DB.ExecuteDTAsyncV2(CN, "spGetProfiles", {New SqlParameter("@customerID", C.ID)}).ConfigureAwait(False)
                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(C.ID).ConfigureAwait(False)
                Dim profileID = dsProfiles.Tables(0).Select("incomingTransfer=1").Select(Function(x) GlobalStaffing.Common.ConvertInteger(x("id"))).FirstOrDefault()
                Dim coin = CoinList.FindCoin(app.BankName, app.Network)
                Dim bbcoin = CoinList.FindCoin(coin.bbCoinCode, "BB")
                Dim pList As New List(Of SqlParameter)
                Dim pID As Integer
                If amount < 0 Then
                    ' burn branch
                    Dim bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(app.bbWallet, bbcoin, 0, CryptoExtDataHelper.CreateExtData(app)).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    If bal < -amount Then
                        ' not enough coins to burn. post by telegram and wait next hour
                        'TODO telegram
                        Continue For
                    End If
                    Dim amountFiat = Await CoinRates.ConvertAmountAsync(coin.CoinCode, C.fiatCode, -amount).ConfigureAwait(False)

                    ' release burn transaction

                    pList.Add(New SqlParameter("@id", -1))
                    pList.Add(New SqlParameter("@customerID", C.ID))
                    pList.Add(New SqlParameter("@fromWallet", app.BankId))
                    pList.Add(New SqlParameter("@toWallet", "Burn"))
                    pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                    pList.Add(New SqlParameter("@toCoinCode", coin.CoinCode))
                    pList.Add(New SqlParameter("@fromAmount", -amount))
                    pList.Add(New SqlParameter("@toAmount", -amount))
                    pList.Add(New SqlParameter("@fromAmountFiat", amountFiat))
                    pList.Add(New SqlParameter("@toAmountFiat", amountFiat))
                    pList.Add(New SqlParameter("@network", coin.Network))
                    pList.Add(New SqlParameter("@fromNetwork", coin.Network))
                    pList.Add(New SqlParameter("@txID", "n/a"))
                    pList.Add(New SqlParameter("@type", eTransactionType.VendorAutoPay))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    pList.Add(New SqlParameter("@destinationProfileID", profileID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                    pList.Add(New SqlParameter("@fromWalletBB", app.bbWallet))
                    pList.Add(New SqlParameter("@toWalletBB", "0x0000000000000000000000000000000000000000"))
                    Dim dtT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                    pID = GlobalStaffing.Common.ConvertInteger(dtT.Rows(0)("id"))
                    Dim rID = "ConsolidationLoss_" & pID.ToString
                    bbID = Await BBCoinProcessor.RequestBurnCoin(rID, C.ID, bbcoin.CoinCode, app.bbWallet, -amount, Nothing, pID).ConfigureAwait(False)
                ElseIf amount > 0 Then
                    ' mint branch
                    Dim amountFiat = Await CoinRates.ConvertAmountAsync(Coin.CoinCode, C.fiatCode, amount).ConfigureAwait(False)
                    ' release mint transaction
                    pList.Add(New SqlParameter("@id", -1))
                    pList.Add(New SqlParameter("@customerID", C.ID))
                    pList.Add(New SqlParameter("@fromWallet", "Mint"))
                    pList.Add(New SqlParameter("@toWallet", app.BankId))
                    pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                    pList.Add(New SqlParameter("@toCoinCode", coin.CoinCode))
                    pList.Add(New SqlParameter("@fromAmount", amount))
                    pList.Add(New SqlParameter("@toAmount", amount))
                    pList.Add(New SqlParameter("@fromAmountFiat", amountFiat))
                    pList.Add(New SqlParameter("@toAmountFiat", amountFiat))
                    pList.Add(New SqlParameter("@network", coin.Network))
                    pList.Add(New SqlParameter("@fromNetwork", coin.Network))
                    pList.Add(New SqlParameter("@txID", "n/a"))
                    pList.Add(New SqlParameter("@type", eTransactionType.Incoming))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    pList.Add(New SqlParameter("@destinationProfileID", profileID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                    pList.Add(New SqlParameter("@fromWalletBB", "0x0000000000000000000000000000000000000000"))
                    pList.Add(New SqlParameter("@toWalletBB", app.bbWallet))
                    Dim dtT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                    pID = GlobalStaffing.Common.ConvertInteger(dtT.Rows(0)("id"))
                    Dim rID = "ConsolidationLoss_" & pID.ToString
                    bbID = Await BBCoinProcessor.RequestMintCoin(rID, C.ID, bbcoin.CoinCode, app.bbWallet, amount, Nothing, pID).ConfigureAwait(False)
                End If
                If bbID > 0 Then
                    pList.Clear()
                    pList.Add(New SqlParameter("@id", -1))
                    pList.Add(New SqlParameter("@transactionID", pID))
                    pList.Add(New SqlParameter("@bbBookID", bbID))
                    pList.Add(New SqlParameter("@considered", 1))
                    pList.Add(New SqlParameter("@consideredIDs", String.Join(",", G.Select(Function(x) GlobalStaffing.Common.ConvertInteger(x("id"))))))
                    pList.Add(New SqlParameter("@reserveID", reserveID))
                    pList.Add(New SqlParameter("@amount", -amount))
                    Await DB.ExecuteDTAsyncV2(CN, "spSaveConsolidationLosses", pList.ToArray).ConfigureAwait(False)
                End If
            Next
        End If
    End Function

End Class
