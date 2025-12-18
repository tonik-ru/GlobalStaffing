Public Class GetNFTStatsResult
    Public Property LatestActiveMiners As Integer
    Public Property LatestHashrate As Decimal
    Public Property LatestTimestamp As DateTime

    Public Property categories As New List(Of String)
    Public Property hashrateData As New List(Of Decimal)
    Public Property hashratePresentation As String
    Public Property workerHashratePresentation As String
    Public Property activeMinerData As New List(Of Decimal)
    Public Property rejectRateData As New List(Of Decimal)
    Public Property kWUsed As New List(Of Integer)

    Public Property poolURLs As List(Of DataItem)

    Public Property workers As New List(Of worker)
    Public Property assetsCount As Integer

    Public Class worker
        Public Property currentHashrate As Decimal
        Public Property avgHashrate As Decimal
        Public Property activeStatus As AccountNFTAsset.eActiveStatus

        Public Property hashrateLabels As New List(Of String)
        Public Property hashrateValues As New List(Of Decimal)

        Public Property images As List(Of AccountNFTAttachment)
        Public Property name As String
        Public Property serialNumber As String
        Public Property power As Decimal
        Public Property tasksCount As Integer
    End Class
End Class

