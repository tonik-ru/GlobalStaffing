Public Class BalanceTrackerEntry
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        trackerID = GlobalStaffing.Common.ConvertInteger(R("trackerID"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        amount = GlobalStaffing.Common.ConvertDecimal(R("amount"))
        currency = GlobalStaffing.Common.ConvertString(R("currency"))
        pending = GlobalStaffing.Common.ConvertBoolean(R("pending"))
    End Sub

    Public Sub New()

    End Sub

    Public Property ID As Integer
    Public Property trackerID As Integer
    Public Property createDate As Date
    Public Property amount As Decimal
    Public Property currency As String
    Public Property pending As Boolean
End Class
