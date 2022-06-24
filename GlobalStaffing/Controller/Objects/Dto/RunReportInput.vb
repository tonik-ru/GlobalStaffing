Public Class RunReportInput
    Public Property Report As Report
    Public Property responseType As eResponseType
    Public Property action As ReportAction

    Public Enum eResponseType
        None = 0
        RawData = 1
        Pdf = 2
        CSV = 3
        Tab = 4
        Excel = 5
    End Enum
End Class
