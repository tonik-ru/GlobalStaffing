Public Class SendWyreDeposit
    Public Sub New(R As DataRow, List As IEnumerable(Of PlaidToken))
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        sendWyreApiKey = GlobalStaffing.Common.ConvertString(R("sendWyreApiKey"))
        sendWyreSecretKeyID = GlobalStaffing.Common.ConvertString(R("sendWyreSecretKeyID"))
        sendWyreProxy = GlobalStaffing.Common.ConvertString(R("sendWyreProxy"))
        company = GlobalStaffing.Common.ConvertString(R("company"))
        deleteDate = GlobalStaffing.Common.ConvertDate(R("deleteDate"))

        Tokens = List.Where(Function(x) x.sendWyreID = ID)
    End Sub
    Public Property ID As Integer
    Public Property customerID As Integer
    Public Property sendWyreApiKey As String
    Private Property sendWyreSecretKeyID As String
    Private _sendWyreSecretKey As String
    Public ReadOnly Property sendWyreSecretKey As String
        Get
            If String.IsNullOrEmpty(_sendWyreSecretKey) Then
                _sendWyreSecretKey = Service1.GetVaultString(sendWyreSecretKeyID)
            End If
            Return _sendWyreSecretKey
        End Get
    End Property

    Public Property sendWyreProxy As String
    Public Property company As String
    Public Property deleteDate As Date?

    Public Property Tokens As IEnumerable(Of PlaidToken)
End Class
