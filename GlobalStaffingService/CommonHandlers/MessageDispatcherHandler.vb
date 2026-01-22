Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services

<WorkingPeriod(5)>
Public Class MessageDispatcherHandler
    Inherits CommonHandlerBase

    Private _msgService As MessagesService
    Private Const maxSendAttempts As Integer = 10
    Private Shared waitUntillDate As DateTime

    Public Sub New()
        _msgService = ServiceFactory.GetMessagesService()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        If waitUntillDate > DateTime.Now Then Return
        While True
            Dim msg = _msgService.GetPendingMessage()
            If msg Is Nothing Then Exit While

            Try
                Await DispatchMessage(msg).ConfigureAwait(False)
            Catch ex As Exception
                Logger.Info("MessageDispatcherHandler.RunAsync", $"Failed to dispatch message idx: {msg.Idx}, attempt: {msg.SendAttemptsCount}{Environment.NewLine}{vbTab}{ex}")
                If msg.SendAttemptsCount < maxSendAttempts Then
                    _msgService.EnqueueToBeginning(msg)
                Else
                    _msgService.RemoveMessage(msg)
                End If
                waitUntillDate = DateTime.Now.AddSeconds(10)
                Exit While
            End Try
        End While
    End Function

    Private Async Function DispatchMessage(msg As TelegramMessage) As Task
        Logger.Info("MessageDispatcherHandler.RunAsync", $"Dispatching message to {msg.Destination}. Text: {msg.Message}")

        msg.SendAttemptsCount += 1
        Dim botInfo = GetBotInfo(msg.Destination)
        If Not String.IsNullOrEmpty(msg.UserChatID) Then
            botInfo.ChatId = msg.UserChatID
        End If

        Dim Bot = New Telegram.Bot.TelegramBotClient(botInfo.Key)
        Dim parseMode? = If(msg.Destination = eTelegramDestination.MDAlert, Telegram.Bot.Types.Enums.ParseMode.Html, Telegram.Bot.Types.Enums.ParseMode.Markdown)
        Dim strMsg = msg.Message
        If parseMode = Telegram.Bot.Types.Enums.ParseMode.Markdown Then
            strMsg = EscapeMarkdownV1(strMsg)
        End If
        Await Telegram.Bot.TelegramBotClientExtensions.SendTextMessageAsync(Bot, New Telegram.Bot.Types.ChatId(botInfo.ChatId), strMsg, parseMode).ConfigureAwait(False)
        _msgService.RemoveMessage(msg)
    End Function

    Public Function EscapeMarkdownV1(text As String) As String
        If String.IsNullOrEmpty(text) Then Return text

        ' Markdown V1 only recognizes these as special outside of entities
        Return text.Replace("_", "\_") _
               .Replace("*", "\*") _
               .Replace("`", "\`") _
               .Replace("[", "\[")
    End Function

    Private Function GetBotInfo(dst As eTelegramDestination) As BotInfo
        If dst = eTelegramDestination.BbaAlerts Then
            Return New BotInfo With {.Key = "5376639834:AAFcFz1J1P9Xltg-aXt1_d_ETnKCyNVTMJ0", .ChatId = "-722276097"}
        ElseIf dst = eTelegramDestination.BbaAlertsSql Then
            Return New BotInfo With {.Key = "5355323607:AAFY1TBJIyNCfoN2n1UXJ8eB0T2q7Erpvqk", .ChatId = "-708102622"}
        ElseIf dst = eTelegramDestination.BbaMonitor Then
            Return New BotInfo With {.Key = "5554071629:AAFTEWR-jFfFsK9DNazMXZ33i8yWmJK6SpI", .ChatId = "-690081445"}
        ElseIf dst = eTelegramDestination.MDAlert Then
            Return New BotInfo With {.Key = "6834516985:AAFNgnPZzxJFw-O-hRbQWzguB_OSY4IydII", .ChatId = "-4160767253"}
        ElseIf dst = eTelegramDestination.BbaWebAlerts Then
            Return New BotInfo With {.Key = "7721210061:AAHzpvecd14bILMWGu5UxhIb0e3bCIKjw4c", .ChatId = "-4652743130"}
        Else
            Return New BotInfo With {.Key = "5376639834:AAFcFz1J1P9Xltg-aXt1_d_ETnKCyNVTMJ0", .ChatId = "-644722305"}
        End If
    End Function

    Class BotInfo
        Public Property ChatId As String
        Public Property Key As String
    End Class
End Class
