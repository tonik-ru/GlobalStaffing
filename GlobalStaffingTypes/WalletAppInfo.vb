Public Class WalletAppInfo
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        providerID = GlobalStaffing.Common.ConvertInteger(R("providerID"))
        providerData = GlobalStaffing.Common.ConvertString(R("providerData"))
        If Not String.IsNullOrEmpty(GlobalStaffing.Common.ConvertString(R("secretKeyID"))) OrElse providerID = 1 Then address = GlobalStaffing.Common.ConvertString(R("bankID"))
        bbAddress = GlobalStaffing.Common.ConvertString(R("bbWallet"))
        coinCode = GlobalStaffing.Common.ConvertString(R("bankName"))
        network = GlobalStaffing.Common.ConvertString(R("network"))
    End Sub

    Public Property customerID As Integer
    Public Property ID As Integer
    Public Property address As String
    Public Property bbAddress As String
    Public Property coinCode As String
    Public Property network As String
    Public Property providerID As Integer
    Public Property providerData As String
End Class
