Imports GlobalStaffing
Imports GlobalStaffing.Core

' We want to run this as frequently as possible so we don't have to wait long for command execution
<WorkingPeriod(10, 60)>
Public Class CommandHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            ' Do get new commands before background part since getting new commands also removes them and we don't want another instance run before we complete this part
            Dim DT = Await DB.ExecuteDTAsyncV2(CN, "spGetCommands").ConfigureAwait(False)
            ' Let it run on background. Don't wait
            Dim unused = Task.Run(Async Function()
                                      Try
                                          Dim tasks = DT?.Select.Select(Async Function(x)
                                                                            Dim cmd = x("command").ToString
                                                                            Dim parts = Split(cmd)
                                                                            Await ParseAndExecuteCommand(parts).ConfigureAwait(False)
                                                                        End Function).ToList()
                                          Await Task.WhenAll(tasks).TimeoutAfter(TimeSpan.FromMinutes(1)).ConfigureAwait(False)
                                      Catch ex As Exception
                                          Logger.Log("CommandHandler.RunAsync", ex)
                                      End Try
                                  End Function)
        Catch ex As Exception
            Logger.Log("CommandHandler.RunAsync", ex)
        End Try

    End Function

    Private Shared Async Function ParseAndExecuteCommand(parts As IEnumerable(Of String)) As Task
        Dim ID As Integer
        If Not parts.Any Then Return
        Select Case parts(0).ToLower
            Case "pause", "p"
                If parts.Count < 2 Then Return
                Select Case parts(1).ToLower
                    Case "service", "s"
                        Await Service1.ServiceSetPause(True).ConfigureAwait(False)
                        'ServicePaused = True
                    Case "customer", "c"
                        If Integer.TryParse(parts(2), ID) Then
                            Service1.CustomerSetPause(ID, True)
                        End If
                    Case "handler", "h"
                        Await SessionBasket.WriteHandlerManagement(parts(2), True).ConfigureAwait(False)
                    Case "transaction", "t"
                        If Integer.TryParse(parts(2), ID) Then
                            CommonPendingTransactionHandler.TransactionSetPause(ID, True)
                        End If
                End Select
            Case "unpause", "u"
                If parts.Count < 2 Then Return
                Select Case parts(1).ToLower
                    Case "service", "s"
                        Await Service1.ServiceSetPause(False).ConfigureAwait(False)
                    Case "customer", "c"
                        If Integer.TryParse(parts(2), ID) Then
                            Service1.CustomerSetPause(ID, False)
                        End If
                    Case "handler", "h"
                        Await SessionBasket.WriteHandlerManagement(parts(2), False).ConfigureAwait(False)
                    Case "transaction", "t"
                        If Integer.TryParse(parts(2), ID) Then
                            CommonPendingTransactionHandler.TransactionSetPause(ID, False)
                        End If
                End Select
            Case "clear", "c"
                If parts.Count < 2 Then Return
                Select Case parts(1).ToLower
                    Case "cache", "c"
                        If parts.Count < 3 Then Return
                        Select Case parts(2).ToLower
                            Case "applications", "apps", "ca"
                                If parts.Count < 4 Then Return
                                SessionBasket.Apps(CInt(parts(3))) = Nothing
                        End Select
                End Select
            Case "refresh", "r"
                If parts.Count < 2 Then Return
                Select Case parts(1).ToLower
                    Case "transaction", "t"
                        If parts.Count < 3 Then Return
                        If Integer.TryParse(parts(2), ID) Then
                            CommonPendingTransactionHandler.NeedRefresh(ID) = True
                        End If
                End Select
            Case "restart"
                Await Service1.RestartService().ConfigureAwait(False)
        End Select
    End Function

End Class
