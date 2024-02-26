Option Strict On
Imports System.Threading

Namespace Model
    Public Class HandlerInfo
        Public Property Type As Type
        Public Property MaxRunTime As TimeSpan
        Public Property StarterTask As Task
        Public Property InstanceStarter As Func(Of HandlerInfo, Task)
        Public Property ReadyToRun As Func(Of HandlerInfo, Task(Of Boolean))
        Public Property DailyStartTime As TimeSpan?
        Public Property Period As Long
        Public Property LastRunDate As DateTime
        Public Property SyncRoot As SemaphoreSlim = New SemaphoreSlim(1, 1)
        Public Property Tasks As List(Of HandlerRunInfo) = New List(Of HandlerRunInfo)()
    End Class
End Namespace