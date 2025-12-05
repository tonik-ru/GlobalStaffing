Public Class SaveNFTWithdrawAddressInput
    Public Property nftID As Integer
    Public Property poolType As eNFTHarvestDataType
    Public Property addresses As List(Of WithdrawAddress)
End Class

Public Class WithdrawAddress
    Public Property Coin As String
    Public Property Address As String
End Class
