Public Class ReportItem
    Public Property Text As String
    Public Property Time As Date
    Public Sub New()
        Time = Now
    End Sub
    Public Sub New(text As String)
        Me.Text = text
        Time = Now
    End Sub
End Class
