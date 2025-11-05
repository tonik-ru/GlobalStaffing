Public Class PoolPayoutResult
    Public payouts As List(Of poolPayout)

    Public Class poolPayout
        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)
            id = R("id")
            poolTypeID = R("poolTypeID")
            createDate = R("createDate")
            transactionDate = R("transactionDate")
            coinCode = R("coinCode")
            coinAmount = R("coinAmount")
            fromWallet = R("fromAddress")
            fromWalletURL = restCommon.WalletBlockChainURL(coinCode, fromWallet)
            toWallet = R("toAddress")
            toWalletURL = restCommon.WalletBlockChainURL(coinCode, toWallet)
            txID = R("txID").ToString
            txURL = restCommon.TxBlockChainURL(coinCode, txID)
            confirmations = Common.ConvertInteger(R("confirmations"))
        End Sub

        Public Property id As Integer
        Public Property poolTypeID As Models.eNftContractType
        Public Property createDate As DateTime
        Public Property transactionDate As DateTime
        Public Property coinCode As String
        Public Property coinAmount As Decimal
        Public Property fromWallet As String
        Public Property fromWalletURL As String
        Public Property toWallet As String
        Public Property toWalletURL As String
        Public Property txID As String
        Public Property txURL As String
        Public Property confirmations As Integer
    End Class
End Class

