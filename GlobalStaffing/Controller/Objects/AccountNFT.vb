Public Class AccountNFT
    Public Property assets As List(Of AccountNFTAsset)
    Public Property legalAgreementPDF As String
    Public Property name As String
    Public Property nftType As Models.eNftContractType
    Public Property ownershipPercent As Integer
    Public Property id As Integer

    Public Sub New(R As DataRow, Ownership As Integer)
        id = R("id")
        name = R("name").ToString
        nftType = Models.eNftContractType.WattumMiningMachine
        ownershipPercent = Ownership
        legalAgreementPDF = "url"

        assets = R.GetChildRows("details").Select(Function(x) New AccountNFTAsset With {.name = x("name").ToString, .serialNumber = x("serialnumber").ToString, .description = x("description").ToString}).ToList
    End Sub
End Class

Public Class AccountNFTAsset
    Public Property serialNumber As String
    Public Property name As String
    Public Property description As String
End Class
