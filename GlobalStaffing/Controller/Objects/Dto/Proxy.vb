Public Class Proxy
    Public Property id As Integer
    Public Property zoneName As String
    Public Property proxyZoneID As Integer
    Public Property name As String
    Public Property proxy As String
    Public Property proxyStatus As Integer

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        id = R("id")
        zoneName = R("zone").ToString
        proxyZoneID = Common.ConvertInteger(R("proxyZoneID"))
        name = R("name").ToString
        proxy = R("proxy").ToString
        proxyStatus = Common.ConvertInteger(R("status"))
    End Sub
End Class
