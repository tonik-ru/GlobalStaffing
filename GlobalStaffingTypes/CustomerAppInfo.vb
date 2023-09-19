Option Strict On

Public Class CustomerAppInfo
    Public Property BankId As String
    Public Property BankName As String
    Public Property CustomerId As Integer
    Public Property ThemeId As Integer
    Public Property Network As String
    Public Property Provider As eNetworkProvider

    Public Property bbWallet As String

    Public Sub New(r As DataRow)
        BankId = GlobalStaffing.Common.ConvertString(r("bankId"))
        BankName = GlobalStaffing.Common.ConvertString(r("bankName"))
        CustomerId = GlobalStaffing.Common.ConvertInteger(r("customerId"))
        ThemeId = GlobalStaffing.Common.ConvertInteger(r("themeId"))
        Network = GlobalStaffing.Common.ConvertString(r("network"))
        Provider = DirectCast(GlobalStaffing.Common.ConvertInteger(r("providerId")), eNetworkProvider)
        bbWallet = GlobalStaffing.Common.ConvertString(r("bbWallet"))
    End Sub
End Class
