Public Class PlaidToken
    Public Sub New(R As DataRow, List As IEnumerable(Of PlaidAccount))
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        'sendWyreID = GlobalStaffing.Common.ConvertInteger(R("sendWyreID"))
        institutionID = GlobalStaffing.Common.ConvertString(R("institutionID"))
        institutionName = GlobalStaffing.Common.ConvertString(R("institutionName"))
        itemID = GlobalStaffing.Common.ConvertString(R("itemID"))
        accessToken = GlobalStaffing.Common.ConvertString(R("accessToken"))
        deleteDate = GlobalStaffing.Common.ConvertDate(R("deleteDate"))

        If List IsNot Nothing Then
            Accounts = List.Where(Function(x) x.tokenID = ID)
        End If
    End Sub
    Public Property ID As Integer
    'Public Property sendWyreID As Integer
    Public Property institutionID As String
    Public Property institutionName As String
    Public Property itemID As String
    Public Property accessToken As String
    Public Property deleteDate As Date

    Public Property Accounts As IEnumerable(Of PlaidAccount)
End Class
