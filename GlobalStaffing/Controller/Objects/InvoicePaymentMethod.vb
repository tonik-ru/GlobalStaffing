Imports System.Data.SqlClient

<Serializable>
Public Class InvoicePaymentMethod
    Public Property ID As Integer
    Public Property CoinCode As String
    Public Property Network As String
    Public Property WalletAddress As String
    <System.Xml.Serialization.XmlIgnore()> Public Property SecretKeyID As String
End Class
