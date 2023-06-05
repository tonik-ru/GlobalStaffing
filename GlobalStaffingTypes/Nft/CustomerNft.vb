Namespace Nft
    Public Class CustomerNft
        Public Property Id As Integer
        Public Property CreateDate As DateTime?
        Public Property ContractTokenID As Integer?
        Public Property ContractAddress As String
        Public Property MintTaskID As Integer?
        Public Property DepositAppIDs As List(Of Integer)
        Public Property Name As String
        'Public Property Details As String
        Public Property ServiceAppID As Integer?
        Public Property ServiceFee As Decimal?
        'Public Property BankID As String
        Public Property TokenId As Integer?
        Public Sub New(r As DataRow)
            Id = r.Field(Of Integer)("id")
            CreateDate = r.Field(Of DateTime?)("createDate")
            ContractTokenID = r.Field(Of Integer?)("contractTokenID")
            ContractAddress = r.Field(Of String)("contractAddress")
            MintTaskID = r.Field(Of Integer?)("mintTaskID")
            DepositAppIDs = r.GetChildRows("deposits").Select(Function(x) x.Field(Of Integer)("depositAppID")).ToList
            Name = r.Field(Of String)("name")
            'Details = r.Field(Of String)("details")
            ServiceAppID = r.Field(Of Integer?)("serviceAppID")
            ServiceFee = r.Field(Of Decimal?)("serviceFee")
            'BankID = r.Field(Of String)("bankID")
            TokenId = r.Field(Of Integer?)("tokenId")
        End Sub
    End Class
End Namespace