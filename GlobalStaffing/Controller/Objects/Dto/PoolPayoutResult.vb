Public Class PoolPayoutResult
    Public Property payouts As List(Of poolPayout)
    Public Property candles As New List(Of candle)


    Public Class poolPayout
        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)
            id = R("id")
            poolTypeID = Common.ConvertInteger(R("poolTypeID"))
            createDate = Common.ConvertDate(R("createDate"))
            transactionDate = Common.ConvertDate(R("transactionDate"))
            coinCode = R("coinCode").ToString
            coinAmount = Common.ConvertDecimal(R("coinAmount"))
            fiatAmount = Common.ConvertDecimal(R("fiatAmount"))
            fromWallet = R("fromAddress").ToString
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
        Public Property fiatAmount As Decimal
        Public Property fromWallet As String
        Public Property fromWalletURL As String
        Public Property toWallet As String
        Public Property toWalletURL As String
        Public Property txID As String
        Public Property txURL As String
        Public Property confirmations As Integer
    End Class

    Public Class candle
        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)
            coinCode = R("coinCode").ToString
            label = R("label").ToString
            fiatPerG = Common.ConvertDecimal(R("fiatPerG"))
            coinPerG = Common.ConvertDecimal(R("coinPerG"))
            avghashrate = Common.ConvertDecimal(R("avghashrate"))
            kwUsed = Common.ConvertDecimal(R("kwUsed"))
            costPerG = Common.ConvertDecimal(R("costPerG"))

            netPerG = fiatPerG - costPerG
        End Sub

        Public Property coinCode
        Public Property label As String
        Public Property fiatPerG As Decimal
        Public Property coinPerG As Decimal
        Public Property avghashrate As Decimal
        Public Property kwUsed As Decimal
        Public Property costPerG As Decimal
        Public Property netPerG As Decimal
    End Class
End Class

