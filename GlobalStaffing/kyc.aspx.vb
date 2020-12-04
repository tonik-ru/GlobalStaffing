Imports System.Data.SqlClient

Public Class kyc1
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If
            If Context.Items("ajaxProcessed") = 1 Then
                Exit Sub
            End If
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub kyc1_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If Request.Params("action") <> "" Then
                'ajax logic

                Select Case Request.Params("action")
                    Case "download"
                        DownloadDoc()
                End Select

                Context.Items("ajaxProcessed") = 1
                Exit Sub
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub DownloadDoc()
        Dim filename As String = ""
        Dim KYC As KYC = SessionBasket.KYC(Request.Params("kID"))
        Dim doc As KYCdoc = KYC.Documents.FirstOrDefault(Function(x) x.ID = Request.Params("dID"))
        Dim img As Byte() = doc.GetImage
        filename = doc.Filename

        Response.Clear()
        Response.ClearContent()
        Response.ClearHeaders()
        Response.BufferOutput = True

        Response.AddHeader("Content-Disposition", "inline; filename=" & filename)
        Response.AddHeader("Content-Length", img.Length)
        Response.ContentType = doc.ContentType
        Response.OutputStream.Write(img, 0, img.Length)
        Response.Flush()

        Context.Items("ajaxProcessed") = 1
    End Sub
End Class