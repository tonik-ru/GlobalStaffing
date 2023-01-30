Imports System.Data.SqlClient
Imports System.IO
Imports QRCoder

Public Class InvoicePaymentMethod
    Public Property id As Integer
    Public Property status As eStatus
    Public Property coinCode As String
    Public Property network As String
    Public Property walletAddress As String
    Public Property amount As Decimal
    'Public Property QR As Byte()
    <System.Xml.Serialization.XmlIgnore()> <Newtonsoft.Json.JsonIgnoreAttribute> Public Property secretKeyID As String

    <System.Xml.Serialization.XmlIgnore()> <Newtonsoft.Json.JsonIgnoreAttribute> Public Property invoiceID As Integer 'used in incomingTransactionHander
    <System.Xml.Serialization.XmlIgnore()> <Newtonsoft.Json.JsonIgnoreAttribute> Public Property customerID As Integer  'used in incomingTransactionHander
    <System.Xml.Serialization.XmlIgnore()> <Newtonsoft.Json.JsonIgnoreAttribute> Public Property toAccountID As Integer 'used in incomingTransactionHander
    <System.Xml.Serialization.XmlIgnore()> <Newtonsoft.Json.JsonIgnoreAttribute> Public Property toWallet As String 'used in incomingTransactionHander
    <System.Xml.Serialization.XmlIgnore()> <Newtonsoft.Json.JsonIgnoreAttribute> Public Property toCoinCode As String 'used in incomingTransactionHander
    <System.Xml.Serialization.XmlIgnore()> <Newtonsoft.Json.JsonIgnoreAttribute> Public Property toNetwork As String 'used in incomingTransactionHander

    Public Shared Function GetQR(Text As String) As Byte()
        Dim qrGenerator As New QRCoder.QRCodeGenerator()
        Dim qrCodeData As QRCodeData = qrGenerator.CreateQrCode(Text, QRCodeGenerator.ECCLevel.Q)
        Dim QRCode As New QRCode(qrCodeData)
        Dim qr As System.Drawing.Image = QRCode.GetGraphic(5)
        Dim ms As New MemoryStream
        qr.Save(ms, System.Drawing.Imaging.ImageFormat.Png)
        Return ms.ToArray
    End Function
End Class
