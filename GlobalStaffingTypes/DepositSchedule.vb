Namespace GlobalStaffingType

    Public Class DepositSchedule
        Public Sub New(R As DataRow, AppList As IEnumerable(Of CustomerApp), Tokens As IEnumerable(Of PlaidToken))
            ID = GlobalStaffing.Common.ConvertInteger(R("id"))
            customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
            createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
            updateBy = GlobalStaffing.Common.ConvertInteger(R("updateBy"))
            updateDate = GlobalStaffing.Common.ConvertDate(R("updateDate"))
            fromAppID = GlobalStaffing.Common.ConvertInteger(R("fromAppID"))
            fromPlaidTokenID = GlobalStaffing.Common.ConvertInteger(R("fromPlaidTokenID"))
            toAppID = GlobalStaffing.Common.ConvertInteger(R("toAppID"))
            minBalance = GlobalStaffing.Common.ConvertDecimal(R("minBalance"))
            transferAmount = GlobalStaffing.Common.ConvertDecimal(R("transferAmount"))
            frequency = GlobalStaffing.Common.ConvertInteger(R("frequency"))
            lastRun = GlobalStaffing.Common.ConvertDate(R("lastRun"))
            lastError = GlobalStaffing.Common.ConvertString(R("lastError"))
            fromBankBalance = GlobalStaffing.Common.ConvertDecimal(R("fromBankBalance"))
            active = GlobalStaffing.Common.ConvertBoolean(R("active"))

            fromApp = AppList.FirstOrDefault(Function(x) x.ID = fromAppID)
            toApp = AppList.FirstOrDefault(Function(x) x.ID = toAppID)
            fromPlaid = Tokens.FirstOrDefault(Function(x) x.ID = fromPlaidTokenID)
        End Sub

        Public Property ID As Integer
        Public Property customerID As Integer
        Public Property createDate As Date
        Public Property updateBy As Integer
        Public Property updateDate As Date
        Public Property fromAppID As Integer
        Public Property fromPlaidTokenID As Integer
        Public Property toAppID As Integer
        Public Property minBalance As Decimal
        Public Property transferAmount As Decimal
        Public Property frequency As Integer
        Public Property lastRun As Date
        Public Property lastError As String
        Public Property fromBankBalance As Decimal
        Public Property active As Boolean

        Public Property fromApp As CustomerApp
        Public Property toApp As CustomerApp
        Public Property fromPlaid As PlaidToken

        'Public Property Deposit As SendWyreDeposit
        'Public Property PlaidToken As PlaidToken
    End Class
End Namespace
