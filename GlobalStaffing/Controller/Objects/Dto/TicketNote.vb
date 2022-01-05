Public Class TicketNote
    Public Property id As Integer
    Public Property createBy As String
    Public Property createDate As DateTime
    Public Property subject As String
    Public Property note As String
    Public Property type As Integer

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        Me.id = R.Item("id")
        If R.Item("createBy") IsNot DBNull.Value Then
            Me.createBy = R.Item("createByName").ToString
        End If
        Me.createDate = Common.ConvertDate(R.Item("createDate"))
        Me.Subject = R.Item("subject").ToString
        Me.Note = R.Item("note").ToString
        Me.type = R.Item("type")
    End Sub
End Class


