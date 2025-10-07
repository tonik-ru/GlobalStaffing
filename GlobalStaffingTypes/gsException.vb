Public Class gsException
    Inherits Exception

    Public Sub New(Message As String)
        MyBase.New(Message)
    End Sub
End Class

Public Class gsExceptionEx
    Inherits Exception

    Public Property Data1 As String
    Public Property Data2 As String
    Public Property info As Boolean
    Public Sub New(Message As String, Data1 As String)
        MyBase.New(Message)
        Me.Data1 = Data1
        Me.Data2 = Data2
    End Sub
    Public Sub New(Message As String, Data1 As String, Data2 As String)
        MyBase.New(Message)
        Me.Data1 = Data1
        Me.Data2 = Data2
    End Sub
    Public Sub New(Message As String, Data1 As String, Data2 As String, info As Boolean)
        MyBase.New(Message)
        Me.Data1 = Data1
        Me.Data2 = Data2
        Me.info = info
    End Sub
End Class