Option Strict On

Public Class CustomerAppInfo
    Public Property BankId As String
    Public Property BankName As String
    Public Property CustomerId As Integer
    Public Property ThemeId As Integer
    Public Property Network As String
    Public Property Provider As eNetworkProvider

    Public Sub New(r As DataRow)
        BankId = r.Field(Of String)("bankId")
        BankName = r.Field(Of String)("bankName")
        CustomerId = r.Field(Of Integer)("customerId")
        ThemeId = r.Field(Of Integer)("themeId")
        BankName = r.Field(Of String)("network")
        Provider = DirectCast(r.Field(Of Integer)("providerId"), eNetworkProvider)
    End Sub
End Class
