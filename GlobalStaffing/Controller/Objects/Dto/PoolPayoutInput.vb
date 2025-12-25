Public Class PoolPayoutInput
    Public Property nftID As Integer
    Public Property coinCode As String
    Public Property fromDt As DateTime
    Public Property toDt As DateTime

    Public Property watcherInfo As watcherData

    Public Property responseType As RunReportInput.eResponseType  'for export only
End Class
