<Serializable()>
Public Class ApprovalRule
    Public Property ID As Integer
    Public Property CreateDate As DateTime
    Public Property CreateBy As Integer
    Public Property TriggerBy As Integer
    Public Property TriggerByName As String
    Public Property ApproveBy1 As Integer
    Public Property ApproveBy1Name As String
    Public Property ApproveBy1Mobile As String
    Public Property ApproveBy1Email As String
    Public Property ApproveBy2 As Integer
    Public Property ApproveBy2Name As String
    Public Property ApproveBy2Mobile As String
    Public Property ApproveBy2Email As String
    Public Property ApproveBy3 As Integer
    Public Property ApproveBy3Name As String
    Public Property ApproveBy3Mobile As String
    Public Property ApproveBy3Email As String
    Public Property ApproveBy4 As Integer
    Public Property ApproveBy4Name As String
    Public Property ApproveBy4Mobile As String
    Public Property ApproveBy4Email As String
    Public Property ApproveBy5 As Integer
    Public Property ApproveBy5Name As String
    Public Property ApproveBy5Mobile As String
    Public Property ApproveBy5Email As String
    Public Property FromAccountID As Integer
    Public Property FromAccountName As String
    Public Property ToGiftCard As Boolean
    Public Property ToProfile As Boolean
    Public Property ToAccount As Boolean
    Public Property ToProfileID As Integer
    Public Property ToProfileName As String
    Public Property ToAccountID As Integer
    Public Property ToAccountName As String
    Public Property AmountFiat As Decimal
    Public Property DayInterval As Integer

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        ID = Common.ConvertInteger(R("id"))
        CreateDate = Common.ConvertDate(R("createDate"))
        CreateBy = Common.ConvertInteger(R("CreateBy"))
        TriggerBy = Common.ConvertInteger(R("TriggerBy"))
        TriggerByName = Common.ConvertString(R("TriggerByName"))
        ApproveBy1 = Common.ConvertInteger(R("ApproveBy1"))
        ApproveBy2 = Common.ConvertInteger(R("ApproveBy2"))
        ApproveBy3 = Common.ConvertInteger(R("ApproveBy3"))
        ApproveBy4 = Common.ConvertInteger(R("ApproveBy4"))
        ApproveBy5 = Common.ConvertInteger(R("ApproveBy5"))
        ApproveBy1Name = Common.ConvertString(R("ApproveBy1Name"))
        ApproveBy2Name = Common.ConvertString(R("ApproveBy2Name"))
        ApproveBy3Name = Common.ConvertString(R("ApproveBy3Name"))
        ApproveBy4Name = Common.ConvertString(R("ApproveBy4Name"))
        ApproveBy5Name = Common.ConvertString(R("ApproveBy5Name"))
        ApproveBy1Mobile = Common.ConvertString(R("ApproveBy1Mobile"))
        ApproveBy2Mobile = Common.ConvertString(R("ApproveBy2Mobile"))
        ApproveBy3Mobile = Common.ConvertString(R("ApproveBy3Mobile"))
        ApproveBy4Mobile = Common.ConvertString(R("ApproveBy4Mobile"))
        ApproveBy5Mobile = Common.ConvertString(R("ApproveBy5Mobile"))
        ApproveBy1Email = Common.ConvertString(R("ApproveBy1Email"))
        ApproveBy2Email = Common.ConvertString(R("ApproveBy2Email"))
        ApproveBy3Email = Common.ConvertString(R("ApproveBy3Email"))
        ApproveBy4Email = Common.ConvertString(R("ApproveBy4Email"))
        ApproveBy5Email = Common.ConvertString(R("ApproveBy5Email"))
        FromAccountID = Common.ConvertInteger(R("FromAccountID"))
        FromAccountName = Common.ConvertString(R("FromAccountName"))
        ToGiftCard = Common.ConvertBoolean(R("ToGiftCard"))
        ToProfile = Common.ConvertBoolean(R("ToProfile"))
        ToAccount = Common.ConvertBoolean(R("ToAccount"))
        ToProfileID = Common.ConvertInteger(R("ToProfileID"))
        ToProfileName = Common.ConvertString(R("ToProfileName"))
        ToAccountID = Common.ConvertInteger(R("ToAccountID"))
        ToAccountName = Common.ConvertString(R("ToAccountName"))
        AmountFiat = Common.ConvertDecimal(R("AmountFiat"))
        DayInterval = Common.ConvertInteger(R("DayInterval"))
    End Sub

End Class
