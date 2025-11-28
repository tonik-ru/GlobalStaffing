Public Class PoolEarningsResult
    Public Property earnings As List(Of earning)

    Public Class earning
        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)
            id = R("id")
            poolTypeID = Common.ConvertInteger(R("poolTypeID"))
            createDate = Common.ConvertDate(R("createDate"))
            coinCode = R("coinCode").ToString
            coinAmount = Common.ConvertDecimal(R("coinAmount"))
            coinPrice = Common.ConvertDecimal(R("coinRate"))
            fiatAmount = coinAmount * coinPrice
            blockTxID = R("blocktxID").ToString
            blockTxURL = restCommon.TxBlockChainURL(coinCode, blocktxID)
        End Sub

        Public Property id As Integer
        Public Property poolTypeID As Models.eNftContractType
        Public Property createDate As DateTime
        Public Property coinCode As String
        Public Property coinPrice As Decimal
        Public Property coinAmount As Decimal
        Public Property fiatAmount As Decimal
        Public Property blockTxID As String
        Public Property blockTxURL As String
    End Class
End Class
