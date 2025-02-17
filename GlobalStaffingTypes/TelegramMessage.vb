Public Class TelegramMessage
    Public Property Id As Guid
    Public Property Idx As Integer
    Public Property Message As String
    Public Property CreateDate As DateTime
    Public Property Destination As eTelegramDestination
    Public Property SendAttemptsCount As Integer
    Public Property UserChatID As String
End Class

Public Enum eTelegramDestination
    Test = 0
    MDAlert = 1
    BbaMonitor = 2
    BbaAlerts = 3
    BbaAlertsSql = 4
    BbaWebAlerts = 5
End Enum