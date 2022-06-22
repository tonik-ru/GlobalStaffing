Public Class GetNFTAssetResult
    Public Property searchID As String
    Public Property assets As List(Of AccountNFTAsset)
    Public Property nfts As List(Of AccountNFT)
    Public Property searchTags As List(Of AccountNFTAssetTagCategory)

    Public Property currentPage As Integer
    Public Property totalPages As Integer
    Public Property totalItems As Integer

End Class
