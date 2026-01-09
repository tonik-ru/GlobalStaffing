Public Class NftInvoicesInput
    Public Property typeID As eNFTInvoiceCostType
    Public Property locationID As Integer
    Public Property clientID As Integer
    Public Property nftID As Integer
    Public Property fromDt As DateTime
    Public Property toDt As DateTime
    Public Property approved As eChoice
    Public Property processed As eChoice
End Class
