Public Class ApprovalRule
    Public Property ID As Integer
    Public Property CreateDate As DateTime
    Public Property CreateBy As Integer
    Public Property RuleType As eRuleType
    Public Property TriggerBy As Integer
    Public Property TriggerByName As String
    Public Property ApproveBy1a As Integer
    Public Property ApproveBy1aName As String
    Public Property ApproveBy1aMobile As String
    Public Property ApproveBy1aEmail As String
    Public Property ApproveBy1b As Integer
    Public Property ApproveBy1bName As String
    Public Property ApproveBy1bMobile As String
    Public Property ApproveBy1bEmail As String
    Public Property ApproveBy1c As Integer
    Public Property ApproveBy1cName As String
    Public Property ApproveBy1cMobile As String
    Public Property ApproveBy1cEmail As String
    Public Property ApproveBy2a As Integer
    Public Property ApproveBy2aName As String
    Public Property ApproveBy2aMobile As String
    Public Property ApproveBy2aEmail As String
    Public Property ApproveBy2b As Integer
    Public Property ApproveBy2bName As String
    Public Property ApproveBy2bMobile As String
    Public Property ApproveBy2bEmail As String
    Public Property ApproveBy2c As Integer
    Public Property ApproveBy2cName As String
    Public Property ApproveBy2cMobile As String
    Public Property ApproveBy2cEmail As String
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
    Public Property ToType As eRuleTransactionType
    Public Property ToID As Integer
    Public Property ToName As String
    Public Property AmountFiat As Decimal
    Public Property DayInterval As Integer

    Public Property status As eStatus

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        ID = Common.ConvertInteger(R("id"))
        CreateDate = Common.ConvertDate(R("createDate"))
        CreateBy = Common.ConvertInteger(R("CreateBy"))
        RuleType = Common.ConvertInteger(R("ruletypeid"))
        TriggerBy = Common.ConvertInteger(R("TriggerBy"))
        TriggerByName = Common.ConvertString(R("TriggerByName"))
        ApproveBy1a = Common.ConvertInteger(R("ApproveBy1a"))
        ApproveBy1b = Common.ConvertInteger(R("ApproveBy1b"))
        ApproveBy1c = Common.ConvertInteger(R("ApproveBy1c"))
        ApproveBy2a = Common.ConvertInteger(R("ApproveBy2a"))
        ApproveBy2b = Common.ConvertInteger(R("ApproveBy2b"))
        ApproveBy2c = Common.ConvertInteger(R("ApproveBy2c"))
        ApproveBy3 = Common.ConvertInteger(R("ApproveBy3"))
        ApproveBy4 = Common.ConvertInteger(R("ApproveBy4"))
        ApproveBy5 = Common.ConvertInteger(R("ApproveBy5"))
        ApproveBy1aName = Common.ConvertString(R("ApproveBy1aName"))
        ApproveBy1bName = Common.ConvertString(R("ApproveBy1bName"))
        ApproveBy1cName = Common.ConvertString(R("ApproveBy1cName"))
        ApproveBy2aName = Common.ConvertString(R("ApproveBy2aName"))
        ApproveBy2bName = Common.ConvertString(R("ApproveBy2bName"))
        ApproveBy2cName = Common.ConvertString(R("ApproveBy2cName"))
        ApproveBy3Name = Common.ConvertString(R("ApproveBy3Name"))
        ApproveBy4Name = Common.ConvertString(R("ApproveBy4Name"))
        ApproveBy5Name = Common.ConvertString(R("ApproveBy5Name"))
        ApproveBy1aMobile = Common.ConvertString(R("ApproveBy1aMobile"))
        ApproveBy1bMobile = Common.ConvertString(R("ApproveBy1bMobile"))
        ApproveBy1cMobile = Common.ConvertString(R("ApproveBy1cMobile"))
        ApproveBy2aMobile = Common.ConvertString(R("ApproveBy2aMobile"))
        ApproveBy2bMobile = Common.ConvertString(R("ApproveBy2bMobile"))
        ApproveBy2cMobile = Common.ConvertString(R("ApproveBy2cMobile"))
        ApproveBy3Mobile = Common.ConvertString(R("ApproveBy3Mobile"))
        ApproveBy4Mobile = Common.ConvertString(R("ApproveBy4Mobile"))
        ApproveBy5Mobile = Common.ConvertString(R("ApproveBy5Mobile"))
        ApproveBy1aEmail = Common.ConvertString(R("ApproveBy1aEmail"))
        ApproveBy1bEmail = Common.ConvertString(R("ApproveBy1bEmail"))
        ApproveBy1cEmail = Common.ConvertString(R("ApproveBy1cEmail"))
        ApproveBy2aEmail = Common.ConvertString(R("ApproveBy2aEmail"))
        ApproveBy2bEmail = Common.ConvertString(R("ApproveBy2bEmail"))
        ApproveBy2cEmail = Common.ConvertString(R("ApproveBy2cEmail"))
        ApproveBy3Email = Common.ConvertString(R("ApproveBy3Email"))
        ApproveBy4Email = Common.ConvertString(R("ApproveBy4Email"))
        ApproveBy5Email = Common.ConvertString(R("ApproveBy5Email"))
        FromAccountID = Common.ConvertInteger(R("FromAccountID"))
        FromAccountName = Common.ConvertString(R("FromAccountName"))
        ToID = Common.ConvertInteger(R("ToID"))
        ToType = Common.ConvertInteger(R("ToType"))
        ToName = Common.ConvertString(R("toName"))
        AmountFiat = Common.ConvertDecimal(R("AmountFiat"))
        DayInterval = Common.ConvertInteger(R("DayInterval"))
    End Sub

    Public Enum eRuleType As Integer
        None = 0
        Transaction = 1
        Wallet = 2
        TransferRule = 3
    End Enum

    Public Enum eRuleTransactionType As Integer
        None = 0
        GiftCard = 1
        Account = 2
        Profile = 3
    End Enum
End Class
