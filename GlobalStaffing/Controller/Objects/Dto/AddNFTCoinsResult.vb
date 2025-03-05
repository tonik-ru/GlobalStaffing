Public Class AddNFTCoinsResult
    Property nfts As List(Of AddNftCoinsItem)

End Class

Public Class AddNftCoinsItem
    Property nftId As Integer
    Property coins As List(Of MiningCoin)
End Class