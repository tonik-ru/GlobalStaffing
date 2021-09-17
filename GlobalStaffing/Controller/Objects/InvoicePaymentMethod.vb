Imports System.Data.SqlClient

Public Class InvoicePaymentMethod
    Public Property id As Integer
    Public Property status As eStatus
    Public Property coinCode As String
    Public Property network As String
    Public Property walletAddress As String
    <System.Xml.Serialization.XmlIgnore()> Public Property secretKeyID As String
End Class
