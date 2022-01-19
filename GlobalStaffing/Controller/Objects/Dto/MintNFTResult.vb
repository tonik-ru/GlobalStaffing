Public Class MintNFTResult
    Public Property nftID As Integer
    Public Property depositAddress As String
    Public Property owners As List(Of NFTOwner2)
End Class

Public Class NFTOwner2
    Public Property storageAddress As String
    Public Property emailAddress As String
    Public Property customerID As Integer
    Public Property ownership As Integer
End Class