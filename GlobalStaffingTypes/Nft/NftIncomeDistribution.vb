Namespace Nft
    Public Class NftIncomeDistribution
        Public Property Id As Integer
        Public Property NftIncomeId As Integer
        Public Property Address As String
        Public Property Shares As Integer
        Public Property AmountCoin As Decimal
        Public Property AmountFiat As Decimal
        Public Property Status As eNftIncomeDistributionStatus
        Public Property BbBookId As Integer?
        Public Property CustomerId As Integer
        Public Property TransactionId As Integer?
        Public Property CustomerAppID As Integer?
        Public Property TxConfirmStatus As Integer?
        Public Sub New(r As DataRow)
            Id = r.Field(Of Integer)("id")
            NftIncomeId = r.Field(Of Integer)("nftIncomeId")
            Address = r.Field(Of String)("address")
            Shares = r.Field(Of Integer)("shares")
            AmountCoin = r.Field(Of Decimal)("amountCoin")
            AmountFiat = r.Field(Of Decimal)("amountFiat")
            Status = r.Field(Of eNftIncomeDistributionStatus)("status")
            BbBookId = r.Field(Of Integer?)("bbBookId")
            CustomerId = r.Field(Of Integer)("customerId")
            TransactionId = r.Field(Of Integer?)("transactionId")
            CustomerAppID = r.Field(Of Integer?)("customerAppID")
            TxConfirmStatus = r.Field(Of Integer?)("txConfirmStatus")
        End Sub

        Public Sub New()

        End Sub
    End Class
End Namespace