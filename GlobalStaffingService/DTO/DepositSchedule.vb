Public Class DepositSchedule
    Public Sub New(R As DataRow, List As IEnumerable(Of SendWyreDeposit))
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        updateBy = GlobalStaffing.Common.ConvertInteger(R("updateBy"))
        updateDate = GlobalStaffing.Common.ConvertDate(R("updateDate"))
        sendWyreID = GlobalStaffing.Common.ConvertInteger(R("sendWyreID"))
        fromPlaidTokenID = GlobalStaffing.Common.ConvertInteger(R("fromPlaidTokenID"))
        fromBankID = GlobalStaffing.Common.ConvertString(R("fromBankID"))
        fromBankName = GlobalStaffing.Common.ConvertString(R("fromBankName"))
        fromSecretKeyID = GlobalStaffing.Common.ConvertString(R("fromSecretKeyID"))
        toType = GlobalStaffing.Common.ConvertByte(R("toType"))
        toBankID = GlobalStaffing.Common.ConvertString(R("toBankID"))
        toBankName = GlobalStaffing.Common.ConvertString(R("toBankName"))
        minBalance = GlobalStaffing.Common.ConvertDecimal(R("minBalance"))
        transferAmount = GlobalStaffing.Common.ConvertDecimal(R("transferAmount"))
        frequency = GlobalStaffing.Common.ConvertInteger(R("frequency"))
        lastRun = GlobalStaffing.Common.ConvertDate(R("lastRun"))
        active = GlobalStaffing.Common.ConvertBoolean(R("active"))

        Deposit = List.FirstOrDefault(Function(x) x.ID = sendWyreID)
        If Deposit IsNot Nothing Then
            PlaidToken = Deposit.Tokens.FirstOrDefault(Function(x) x.ID = fromPlaidTokenID)
        End If
    End Sub

    Public Property ID As Integer
    Public Property customerID As Integer
    Public Property createDate As Date
    Public Property updateBy As Integer
    Public Property updateDate As Date
    Public Property sendWyreID As Integer
    Public Property fromPlaidTokenID As Integer
    Public Property fromBankID As String
    Public Property fromBankName As String
    Public Property fromSecretKeyID As String
    Public Property toType As Byte
    Public Property toBankID As String
    Public Property toBankName As String
    Public Property minBalance As Decimal
    Public Property transferAmount As Decimal
    Public Property frequency As Integer
    Public Property lastRun As Date
    Public Property active As Boolean
    'Public Property company As String
    'Public Property institutionID As String
    'Public Property institutionName As String
    'Public Property accessToken As String

    Public Property Deposit As SendWyreDeposit
    Public Property PlaidToken As PlaidToken
End Class
