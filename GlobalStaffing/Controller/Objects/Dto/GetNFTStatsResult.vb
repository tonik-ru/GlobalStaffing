Public Class GetNFTStatsResult
    Public Property LatestActiveMiners As Integer
    Public Property LatestHashrate As Decimal
    Public Property LatestTimestamp As DateTime

    Public Property categories As List(Of String)
    Public Property hashrateData As List(Of Decimal)
    Public Property activeMinerData As List(Of Decimal)

    Public Property poolURL As String

    Public Property workers As List(Of worker)

    Public Class worker
        Public Property minHashrate As Decimal
        Public Property hourHashrate As Decimal
        Public Property active As Boolean

        Public Property hashrates As List(Of hashrate)
    End Class

    Public Class hashrate
        Public Property dt As DateTime
        Public Property hashare As Decimal
    End Class
End Class

