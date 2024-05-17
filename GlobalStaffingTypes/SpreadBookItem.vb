Option Strict On

Public Class SpreadBookItem
    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        coinAmount = CDec(r("coinAmount")) * -1
        coinCode = r("coinCode").ToString
        exchangeAccountID = CInt(r("exchangeAccountID"))
        themeID = CInt(r("themeID"))
        id = CInt(r("id"))
        exchangeTaskID = GlobalStaffing.Common.ConvertInteger(r("exchangeTaskID"))
        bbBookID = GlobalStaffing.Common.ConvertInteger(r("bbBookID"))
        withdrawTaskId = GlobalStaffing.Common.ConvertInteger(r("withdrawTaskId"))
        mintTaskId = GlobalStaffing.Common.ConvertInteger(r("mintTaskId"))
        currentStatus = DirectCast(GlobalStaffing.Common.ConvertInteger(r("currentStatus")), eTransactionStatus)
    End Sub

    Public Shared Function FromTotals(r As DataRow) As SpreadBookItem
        Return New SpreadBookItem With {
            .coinAmount = CDec(r("coinAmount")),
            .coinCode = r("coinCode").ToString,
            .exchangeAccountID = CInt(r("exchangeAccountID")),
            .themeID = CInt(r("themeID")),
            .reserveId = CInt(r("reserveId"))}
    End Function

    Public Property exchangeAccountID As Integer
    Public Property themeID As Integer
    Public Property coinAmount As Decimal
    Public Property coinCode As String
    Public Property usdAmount As Decimal
    Public Property id As Integer
    Public Property exchangeTaskID As Integer
    Public Property bbBookID As Integer
    Public Property withdrawTaskId As Integer
    Public Property mintTaskId As Integer
    Public Property currentStatus As eTransactionStatus
    Public Property reserveId As Integer
End Class

Public Class SpreadBookPack
    Public Property Pending As List(Of SpreadBookItem)
    Public Property InProgress As List(Of SpreadBookItem)
    Public Property NotProcessed As List(Of SpreadBookItem)
End Class