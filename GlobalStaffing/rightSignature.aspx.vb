Public Class rightSignature
    Inherits System.Web.UI.Page

    Private Sub rightSignature_Load(sender As Object, e As EventArgs) Handles Me.Load
        Try
            Dim output As New StringBuilder
            output.Append("<p>Params</p>")
            For Each x In Request.Params
                output.Append("<b>" & x & "</b> - " & Request.Params(x) & "<br>")
            Next

            IO.File.AppendAllText("c:\log\rightSignature.txt", Now & vbCrLf & output.ToString)
            Response.Write(output.ToString)
        Catch ex As Exception
            Response.Clear()
            Response.Write(ex.ToString)
        End Try
    End Sub
End Class