Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Biz.Services.Accounting

Public Class AccountingService

    Protected aps As AccountingPlanService
    Protected ars As AccountingRegisterService
    Protected cs As CoinService

    Public Sub New()
        ars = ServiceFactory.GetAccountingRegisterService()
        aps = ServiceFactory.GetAccountingPlanService()
        cs = ServiceFactory.GetCoinService()
    End Sub

    Public Async Function AccountingMintCoin(bbRow As Integer, AmountFiat As Decimal, bbCoinCode As String, amount As Decimal, toWallet As CustomerAccount, customerId As Integer) As Task
        Try
            Await AccountingMintCoinImp(bbRow, AmountFiat, bbCoinCode, amount, toWallet, customerId).ConfigureAwait(False)
        Catch ex As Exception
            HandlerBase.Logger.Info($"Accounting. BBRow: {bbRow}, bbCoinCode: {bbCoinCode}, toWallet: {toWallet}", ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingMintCoinImp(bbRow As Integer, AmountFiat As Decimal, bbCoinCode As String, amount As Decimal, toWallet As CustomerAccount, customerId As Integer) As Task
        Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.BBCoinBook, bbRow)
        If arMoves.Any() Then Return

        Dim ar = New AccountingRegisterItem With
        {
                .RecorderType = eDocumentType.BBCoinBook,
                .RecorderId = bbRow,
                .AccountIdDt = aps.GetByCode("5").Id,
                .AccountIdCt = aps.GetByCode("2").Id,
                .CustomerIdDt = customerId,
                .CustomerIdCt = Nothing,
                .AmountFiat = AmountFiat,
                .CoinIdDt = (Await cs.GetByCodeAsync(bbCoinCode)).Id,
                .CoinIdCt = (Await cs.GetByCodeAsync(bbCoinCode)).Id,
                .AmountCoinDt = amount,
                .AmountCoinCt = amount,
                .WalletTypeDt = eWalletType.Application,
                .WalletIdDt = toWallet.appID,
                .WalletAddressDt = toWallet.bbAddress,
                .WalletTypeCt = Nothing,
                .WalletIdCt = Nothing,
                .WalletAddressCt = Nothing,
                .TransferReason = eTransferReason.Incoming,
                .Comment = "AccountingMintCoinImp"
        }

        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(ar).ConfigureAwait(False)
    End Function
End Class
