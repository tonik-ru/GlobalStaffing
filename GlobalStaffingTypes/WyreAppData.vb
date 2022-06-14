Option Strict On

Public Class WyreAppData
    Public Property Id As Integer
    Public Property CustomerId As Integer
    Public Property Address As String
    Public Property CoinCode As String
    Public Property ProviderData As String
    Public Property Provider As eNetworkProvider
    Public Property Network As String
    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        Id = r.Field(Of Integer)("Id")
        CustomerId = r.Field(Of Integer)("CustomerId")
        Address = r.Field(Of String)("Address")
        CoinCode = r.Field(Of String)("CoinCode")
        Network = r.Field(Of String)("Network")
        ProviderData = r.Field(Of String)("ProviderData")
        Provider = DirectCast(Common.ConvertInteger(r("ProviderId")), eNetworkProvider)
    End Sub
End Class
