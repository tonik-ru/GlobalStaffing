Public Class BalanceTrackerEntry
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        accountID = GlobalStaffing.Common.ConvertInteger(R("accountID"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        amountFiat = GlobalStaffing.Common.ConvertDecimal(R("amount"))
        currency = GlobalStaffing.Common.ConvertString(R("currency"))
        pending = GlobalStaffing.Common.ConvertBoolean(R("pending"))
    End Sub

    Public Sub New()

    End Sub

    Public Property ID As Integer
    Public Property accountID As Integer
    Public Property createDate As Date
    Public Property amountFiat As Decimal
    Public Property amountCoin As Decimal
    Public Property currency As String
    Public Property pending As Boolean
End Class
