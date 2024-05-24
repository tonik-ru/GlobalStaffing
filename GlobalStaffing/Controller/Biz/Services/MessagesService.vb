Option Strict On
Imports System.Data.SqlClient
Imports System.Threading
Imports Soss.Client
Imports GlobalStaffing.Core.CacheManager
Imports System.Threading.Tasks
Imports GlobalStaffingCrypto.Core

Namespace Biz.Services
    Public Class MessagesService
        Inherits BaseService

        Private _queue As LinkedList(Of TelegramMessage) = New LinkedList(Of TelegramMessage)()
        Private _lockObj As SemaphoreSlim = New SemaphoreSlim(1)

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()
        End Sub

        Private Sub EnqueueToEndMessage(msg As TelegramMessage)
            'Dim key = BuildMsgKey(msg)
            'cache.Insert(key, msg, New CreatePolicy(60 * 4, True), True, False)
            'Dim metadata = New ObjectMetadata()
            'metadata.IndexCollection(0) = New IndexValue($"TG_message")
            'cache.SetMetadata(key, metadata, True)

            Using _lockObj.UseWait()
                _queue.AddLast(msg)
            End Using
        End Sub

        Public Sub EnqueueToBeginning(msg As TelegramMessage)
            Using _lockObj.UseWait()
                _queue.AddFirst(msg)
            End Using
        End Sub

        Public Sub EnqueueMessage(dst As eTelegramDestination, message As String)
            Dim msg = New TelegramMessage With
            {
                .Destination = dst,
                .Message = message,
                .CreateDate = DateTime.Now,
                .Id = Guid.NewGuid()
            }
            EnqueueToEndMessage(msg)
        End Sub
        Public Sub EnqueueMessage(UserChatID As String, message As String)
            Dim msg = New TelegramMessage With
            {
                .Destination = eTelegramDestination.BbaAlerts,
                .Message = message,
                .CreateDate = DateTime.Now,
                .Id = Guid.NewGuid(),
                .UserChatID = UserChatID
            }
            EnqueueToEndMessage(msg)
        End Sub
        'Public Function GetPendingMessages() As List(Of TelegramMessage)
        '    Dim querySpec = New FilterCollection()
        '    querySpec(0) = New IndexValue("TG_message")
        '    querySpec.MatchOptions = MatchOptions.MatchAll

        '    Dim result = cache.Query(querySpec)
        '    Dim res = New List(Of TelegramMessage)
        '    For Each key As CachedObjectId In result
        '        Dim m = cache.Get(Of TelegramMessage)(key)
        '        res.Add(m)
        '        If res.Count >= maxCount Then Exit For
        '    Next
        '    Return res
        'End Function

        Public Function GetPendingMessage() As TelegramMessage
            Using _lockObj.UseWait()
                If _queue.Count = 0 Then Return Nothing

                Dim msg = _queue.First
                _queue.RemoveFirst()
                Return msg.Value
            End Using
        End Function

        Public Sub RemoveMessage(msg As TelegramMessage)
            'cache.Remove(BuildMsgKey(msg))
        End Sub

        Private Function BuildMsgKey(msg As TelegramMessage) As String
            Return $"TG_message_{msg.Id}"
        End Function
    End Class
End Namespace