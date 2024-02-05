Public Class MintNFTResult
    Public Property nftID As Integer
    Public Property nftName As String
    Public Property depositAddresses As List(Of DataItem)
    Public Property owners As List(Of NFTOwner2)
    Public Property miningCoinCodes As List(Of String)
    Public Property watcherLink As String  'for eZil
End Class

Public Class NFTOwner2
    Public Property storageAddress As String
    Public Property emailAddress As String
    Public Property customerID As Integer
    Public Property ownership As Integer
End Class

Public Class MiningCoin
    Public Property coinCode As String
    Public Property network As String
    Public Property depositAppId As Integer
    Public Property depositAddress As String
    Public Property bbWallet As WalletBasket
End Class