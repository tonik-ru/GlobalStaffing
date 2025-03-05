Public Class AddNFTCoinsInput
    Property nfts As List(Of Integer)
    Property coins As List(Of AddNftCoin)
End Class

Public Class AddNftCoin
    Public Property coinCode As String
    Public Property network As String
End Class
