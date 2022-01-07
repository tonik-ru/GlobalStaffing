Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffing.DbAccess

Namespace Biz.Services.Accounting
    Public Class AccountingRegisterService
        Inherits BaseService

        Public Async Function AddMovementAsync(item As AccountingRegisterItem) As Task
            ValidateInput(item)

            Dim pl = ParametersList.Create("recorderType", item.RecorderType) _
                .Add("recorderId", item.RecorderId) _
                .Add("accountIdDt", item.AccountIdDt) _
                .Add("accountIdCt", item.AccountIdCt) _
                .Add("customerIdDt", item.CustomerIdDt) _
                .Add("customerIdCt", item.CustomerIdCt) _
                .Add("amountFiat", item.AmountFiat) _
                .Add("coinIdDt", item.CoinIdDt) _
                .Add("coinIdCt", item.CoinIdCt) _
                .Add("amountCoinDt", item.AmountCoinDt) _
                .Add("amountCoinCt", item.AmountCoinCt) _
                .Add("comment", item.Comment) _
                .Add("walletTypeDt", item.WalletTypeDt) _
                .Add("walletIdDt", item.WalletIdDt) _
                .Add("walletAddressDt", item.WalletAddressDt) _
                .Add("walletTypeCt", item.WalletTypeCt) _
                .Add("walletIdCt", item.WalletIdCt) _
                .Add("walletAddressCt", item.WalletAddressCt) _
                .Add("transferReason", item.TransferReason) _
                .Add("recorderStep", item.RecorderStep)

            Await DB.ExecuteNonQueryAsync(CN, "spSaveAccountingRegisterItem", pl.ToArray())
        End Function

        Public Function AddMovementsAsync(items As List(Of AccountingRegisterItem)) As Task
            Return AddMovementsAsync(items.ToArray())
        End Function

        Public Function AddMovementsAsync(ParamArray items As AccountingRegisterItem()) As Task
            If items.Length = 0 Then Return Task.FromResult(True)

            Dim strParam = Newtonsoft.Json.JsonConvert.SerializeObject(items)
            Dim pl = ParametersList.Create("json", strParam)
            Return DB.ExecuteNonQueryAsync(CN, "spSaveAccountingRegisterBatch", pl.ToArray())
        End Function

        Private Sub ValidateInput(item As AccountingRegisterItem)
            Return
            If item.RecorderId = 0 Then Throw New ApplicationException("RecorderId is not set")
            If item.AccountIdDt = 0 Then Throw New ApplicationException("AccountIdDt is not set")
            If item.AccountIdCt = 0 Then Throw New ApplicationException("AccountIdCt is not set")
            If item.CoinIdDt = 0 Then Throw New ApplicationException("CoinIdDt is not set")
            If item.CoinIdCt = 0 Then Throw New ApplicationException("CoinIdCt is not set")
            If item.WalletTypeDt = 0 Then Throw New ApplicationException("WalletDtType is not set")
            If item.WalletIdDt = 0 Then Throw New ApplicationException("WalletDtId is not set")
            If item.WalletTypeCt = 0 Then Throw New ApplicationException("WalletCtType is not set")
            If item.WalletIdCt = 0 Then Throw New ApplicationException("WalletCtId is not set")
        End Sub

        Public Async Function GetAccountingRegisterMovements(docType As eDocumentType, docId As Integer) As Task(Of List(Of AccountingRegisterItem))
            Dim pl = ParametersList.Create("docType", docType) _
                .Add("docId", docId)

            Dim res = Await DB.ExecuteListAsync(Of AccountingRegisterItem)(CN, "spGetAccountingRegisterMovement", pl.ToArray())
            Return res
        End Function
    End Class
End Namespace