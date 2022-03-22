Public Class GetNFTStatsResult
    Public Property LatestActiveMiners As Integer
    Public Property LatestHashrate As Decimal
    Public Property LatestTimestamp As DateTime
    Public Property inactiveMiners As List(Of String)


    Public Property categories As List(Of String)
    Public Property hashrateData As List(Of Decimal)
    Public Property activeMinerData As List(Of Decimal)

End Class
