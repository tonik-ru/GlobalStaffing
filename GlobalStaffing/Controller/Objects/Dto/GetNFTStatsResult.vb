Public Class GetNFTStatsResult
    Public Property LatestActiveMiners As Integer
    Public Property LatestHashrate As Decimal
    Public Property LatestTimestamp As DateTime

    Public Property categories As New List(Of String)
    Public Property hashrateData As New List(Of Decimal)
    Public Property hashratePresentation As String
    Public Property activeMinerData As New List(Of Decimal)

    Public Property poolURL As String

    Public Property workers As New List(Of worker)
    Public Property assetsCount As Integer

    Public Class worker
        Public Property minHashrate As Decimal
        Public Property hourHashrate As Decimal
        Public Property active As AccountNFTAsset.eActiveStatus

        Public Property hashrateLabels As New List(Of String)
        Public Property hashrateValues As New List(Of Decimal)
    End Class
End Class

