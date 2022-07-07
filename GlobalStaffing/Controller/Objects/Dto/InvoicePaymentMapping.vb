Public Class InvoicePaymentMapping
    Public Property customerID As Integer
    Public Property receipientID As Integer
    Public Property receipientName As String
    Public Property clientAccID As Integer
    Public Property clientAppID As Integer
    Public Property clientWallet As String
    Public Property clientWalletBB As String
    Public Property clientCoin As String
    Public Property clientNetwork As String
    Public Property clientProfileID As Integer

    Public Property clientNote As String

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        customerID = R("customerID")
        receipientID = R("addressID")
        receipientName = R("adressName").ToString
        clientAccID = R("clientAccID")
        clientAppID = R("clientAppID")
        clientWallet = R("clientBankID").ToString
        clientCoin = R("clientBankName").ToString
        clientNetwork = R("network").ToString
        clientWalletBB = R("bbWallet").ToString
        clientProfileID = Common.ConvertInteger(R("clientProfileID"))
    End Sub
End Class
