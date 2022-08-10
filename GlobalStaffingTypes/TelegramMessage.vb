Public Class TelegramMessage
    Public Property Id As Guid
    Public Property Message As String
    Public Property CreateDate As DateTime
    Public Property Destination As eTelegramDestination
    Public Property SendAttemptsCount As Integer
End Class

Public Enum eTelegramDestination
    Test = 0
    WattumAlerts = 1
    BbaMonitor = 2
    BbaAlerts = 3
    BbaAlertsSql = 4
End Enum