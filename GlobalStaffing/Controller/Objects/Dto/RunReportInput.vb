Public Class RunReportInput
    Public Property Report As Report
    Public Property responseType As eResponseType
    Public Property action As ReportAction

    Public Property customerID As Integer 'for backoffice use
    Public Property activityFrom As DateTime 'for backoffice use
    Public Property activityTo As DateTime 'for backoffice use

    Public Enum eResponseType
        None = 0
        RawData = 1
        Pdf = 2
        CSV = 3
        Tab = 4
        Excel = 5
    End Enum
End Class
