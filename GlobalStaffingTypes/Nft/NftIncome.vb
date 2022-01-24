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
        Public Property AmountFiat As Decimal
        Public Property ServiceFeePercent As Double
        Public Property ServiceAddress As String
        Public Property ServiceCustomerId As Integer?
        Public Property DistributionBlockNumber As Integer?
        Public Property AppId As Integer
        Public Property NftContractTokenId As Integer
        Public Property EtherTokenId As Integer
        Public Property Distributions As List(Of NftIncomeDistribution)

        Public Sub New(r As DataRow)
            Id = r.Field(Of Integer)("id")
            TransactionId = r.Field(Of Integer)("transactionId")
            TokenId = r.Field(Of Integer)("tokenId")
            CreateDate = r.Field(Of DateTime)("createDate")
            UpdateDate = r.Field(Of DateTime?)("updateDate")
            Status = r.Field(Of eNftIncomeStatus)("status")
            AmountCoin = r.Field(Of Decimal)("amountCoin")
            AmountFiat = r.Field(Of Decimal)("amountFiat")
            ServiceFeePercent = r.Field(Of Double)("serviceFeePercent")
            ServiceAddress = r.Field(Of String)("serviceAddress")
            ServiceCustomerId = r.Field(Of Integer)("serviceCustomerId")
            DistributionBlockNumber = r.Field(Of Integer?)("distributionBlockNumber")
            AppId = r.Field(Of Integer)("appId")
            NftContractTokenId = r.Field(Of Integer)("nftContractTokenId")
            EtherTokenId = r.Field(Of Integer)("etherTokenId")

            Distributions = r.GetChildRows("Distributions").Select(Function(x) New NftIncomeDistribution(x)).ToList()
        End Sub
    End Class
End Namespace