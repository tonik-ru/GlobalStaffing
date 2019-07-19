Public Class rightSignature
    Inherits System.Web.UI.Page

    Private Sub rightSignature_Load(sender As Object, e As EventArgs) Handles Me.Load
        Try
            Dim status = Request.QueryString("status")
            Dim guid = Request.QueryString("guid")
            Dim filename = Request.QueryString("signedpdf")
            If Not String.IsNullOrEmpty(status) AndAlso status.ToLower = "signed" AndAlso Not String.IsNullOrEmpty(guid) AndAlso Not String.IsNullOrEmpty(filename) Then
                SessionBasket.AgreementSigned(status, guid, filename)
                SessionBasket.ResetExchangeBalances()
            End If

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