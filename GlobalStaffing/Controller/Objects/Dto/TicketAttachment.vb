Public Class TicketAttachment
    Public Property id As Integer
    Public Property filename As String
    Public Property createDate As DateTimeOffset

    Public Property name As String
    Public Property notes As String

    Public data As String  'base64 encoded

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        Me.name = R("name").ToString
        Me.notes = R("notes").ToString
        Me.filename = R("filename").ToString
        Me.createDate = Common.ConvertDate(R("createDate"))
        Me.id = R("attachID")
    End Sub
End Class
