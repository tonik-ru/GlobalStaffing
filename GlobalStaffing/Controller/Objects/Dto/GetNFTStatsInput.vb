Public Class GetNFTStatsInput
    Public Property nftID As Integer
    Public Property appID As Integer
    Public Property type As eGetNFTStatsType
    Public Property includeAssets As Boolean
End Class
Public Enum eGetNFTStatsType
    None = 0
    Hourly = 1
    Daily = 2
End Enum
