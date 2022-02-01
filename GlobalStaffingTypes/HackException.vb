Public Class HackException
    Inherits ApplicationException

    Public Sub New(message As String)
        MyBase.New(message)
    End Sub
    Public Sub New()
        MyBase.New()
    End Sub
End Class
