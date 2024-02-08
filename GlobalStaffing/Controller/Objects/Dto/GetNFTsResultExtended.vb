Public Class GetNFTsResultExtended
    Public Property nfts As List(Of NFTDataItem)
    Public Sub New(originalNfts as List(Of AccountNFT))
        nfts = originalNfts.Select(Function(x) New NFTDataItem(x)).ToList()
    End Sub
End Class
