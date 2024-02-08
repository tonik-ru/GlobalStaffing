Imports GlobalStaffingCrypto.Models
Public Class NFTDataItem
    Public Sub New(accNft As AccountNFT)
        Me.harvestList = accNft.harvestList
        Me.owners = accNft.owners
        Me.poolURLs = accNft.poolURLs
        Me.pendingBalances = accNft.pendingBalances
        Me.assets = accNft.assets
        Me.assetsCount = accNft.assetsCount
        Me.attachments = accNft.attachments
        Me.coinCode = accNft.coinCode
        Me.HashrateDividePower = accNft.HashrateDividePower
        Me.HashratePresentation = accNft.HashratePresentation
        Me.id = accNft.id
        Me.location = accNft.location
        Me.name = accNft.name
        Me.nftType = accNft.nftType
        Me.poolMinWithdrawAmount = accNft.poolMinWithdrawAmount
    End Sub
    Public Shadows Property harvestList As List(Of NFTHarvestData)
    Public Property owners As List(Of NFTOwner)
    Public Property poolURLs As List(Of DataItem)
    Public Property pendingBalances As List(Of NFTBalance)
    Public Property assets As List(Of AccountNFTAsset)
    Public Property assetsCount As Integer
    Public Property attachments As List(Of AccountNFTAttachment)
    Public Property coinCode As String
    Public Property HashrateDividePower As Integer
    Public Property HashratePresentation As String
    Public Property id As Integer
    Public Property location As AccountNFTLocation.AccountNFTLocationView1
    Public Property name As String
    Public Property nftType As eNftContractType
    Public Property poolMinWithdrawAmount As Decimal
End Class
