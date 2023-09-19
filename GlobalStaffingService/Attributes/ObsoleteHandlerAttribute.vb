<AttributeUsage(AttributeTargets.Class)>
Public Class ObsoleteHandlerAttribute
    Inherits Attribute
    Public Property Message As String

    Public Sub New()
        Message = ""
    End Sub
    Public Sub New(message As String)
        Me.Message = message
    End Sub
End Class
