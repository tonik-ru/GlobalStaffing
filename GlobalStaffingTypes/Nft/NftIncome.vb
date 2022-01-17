Option Strict On

Namespace Nft
    Public Class NftIncome
        Public Property Id As Integer
        Public Property TransactionId As Integer
        Public Property TokenId As Integer
        Public Property CreateDate As DateTime
        Public Property UpdateDate As DateTime?
        Public Property Status As eNftIncomeStatus
        Public Property AmountCoin As Decimal
        Public Property AmountFiat As Double
        Public Property TokenOwnerPercent As Double
        Public Property TokenOwnerAddress As String
        Public Property DistributionBlockNumber As Integer
        Public Property AppId As Integer
        Public Property NftContractTokenId As Integer

        Public Property Distributions As List(Of NftIncomeDistribution)

        Public Sub New(r As DataRow)
            Id = r.Field(Of Integer)("id")
            TransactionId = r.Field(Of Integer)("transactionId")
            TokenId = r.Field(Of Integer)("tokenId")
            CreateDate = r.Field(Of DateTime)("createDate")
            UpdateDate = r.Field(Of DateTime?)("updateDate")
            Status = r.Field(Of eNftIncomeStatus)("status")
            AmountCoin = r.Field(Of Decimal)("amountCoin")
            AmountFiat = r.Field(Of Double)("amountFiat")
            TokenOwnerPercent = r.Field(Of Double)("tokenOwnerPercent")
            TokenOwnerAddress = r.Field(Of String)("tokenOwnerAddress")
            DistributionBlockNumber = r.Field(Of Integer)("distributionBlockNumber")
            AppId = r.Field(Of Integer)("appId")
            NftContractTokenId = r.Field(Of Integer)("nftContractTokenId")

            Distributions.AddRange(r.GetChildRows("Distributions").Select(Function(x) New NftIncomeDistribution(x)))
        End Sub
    End Class
End Namespace