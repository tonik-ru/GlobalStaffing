Public Class GetNFTStatsResult
    Public Property LatestActiveMiners As Integer
    Public Property LatestHashrate As Decimal
    Public Property LatestTimestamp As DateTime

    Public Property categories As List(Of String)
    Public Property hashrateData As List(Of Decimal)
    Public Property hashratePresentation As String
    Public Property activeMinerData As List(Of Decimal)

    Public Property poolURL As String

    Public Property workers As List(Of worker)

    Public Class worker
        Public Property minHashrate As Decimal
        Public Property hourHashrate As Decimal
        Public Property active As AccountNFTAsset.eActiveStatus

        Public Property hashrateLabels As List(Of String)
        Public Property hashrateValues As List(Of Decimal)
    End Class
End Class

