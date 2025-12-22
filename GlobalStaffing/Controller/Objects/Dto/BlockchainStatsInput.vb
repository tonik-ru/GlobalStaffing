Public Class BlockchainStatsInput
    Public Property coinCodes As List(Of String)
    Public Property fromDt As DateTime
    Public Property toDt As DateTime

    Public Property responseType As RunReportInput.eResponseType  'for export only
End Class
