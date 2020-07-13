Imports System.Data.SqlClient

Public Class rightSignature
    Inherits PageBase

    Private Sub rightSignature_Load(sender As Object, e As EventArgs) Handles Me.Load
        Try
            'If Request.QueryString("code") <> "" Then
            '    If Request.Params("HTTP_REFERER").ToLower.Contains("api.rightsignature.com") Then

            '    End If
            'Else
            Dim status = Request.QueryString("status")
                Dim sendLog = Request.QueryString("sendlog")
                Dim guid = Request.QueryString("guid")
                Dim filename = Request.QueryString("signedpdf")
                If Not String.IsNullOrEmpty(status) AndAlso status.ToLower = "signed" AndAlso Not String.IsNullOrEmpty(guid) AndAlso Not String.IsNullOrEmpty(filename) Then
                    Dim customerID As Integer = SessionBasket.AgreementSigned(status, guid, filename)
                    If customerID > 0 Then
                        SessionBasket.ResetExchangeBalances(customerID)
                        '*** entry wallet not avaialble
                        'Dim C As Customer = SessionBasket.CurrentVisitor?.ActiveCustomer
                        'SessionBasket.ResetAvailableFunds(C?.ID, C?.EntryWallet.Address, C?.EntryWallet.CoinCode)
                    End If
                ElseIf String.IsNullOrEmpty(sendLog) = False Then
                    Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
                    Dim o As Object = ser.DeserializeObject(sendLog)
                    If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                        Dim doc As Generic.Dictionary(Of String, Object) = CType(o, Generic.Dictionary(Of String, Object))("document")
                        Dim id As String = doc("guid").ToString
                        Dim email As String = Request.Headers("email").ToString
                        Dim num As String = Request.Headers("number").ToString

                        DB.ExecuteDT(CN, "spSaveAgreement", New SqlParameter() {New SqlParameter("@email", email), New SqlParameter("@number", num), New SqlParameter("@documentID", id), New SqlParameter("@status", 1)})

                    End If
                End If
            'End If


            Dim output As New StringBuilder
            output.Append(vbCrLf & "-----" & vbCrLf & "<p>Params</p>")
            For Each x In Request.Params
                output.Append("<b>" & x & "</b> - " & Request.Params(x) & "<br>")
            Next

            IO.File.AppendAllText("c:\log\rightSignature.txt", Now & vbCrLf & output.ToString)
            Response.Write(output.ToString)
        Catch ex As Exception
            Response.Clear()
            Response.Write(ex.ToString)
            IO.File.AppendAllText("c:\log\rightSignatureError.txt", Now & vbCrLf & ex.ToString &
                "status = " & Request.QueryString("status") & vbCrLf &
                "sendLog = " & Request.QueryString("sendlog") & vbCrLf &
                "guid = " & Request.QueryString("guid") & vbCrLf &
                "filename = " & Request.QueryString("signedpdf") & vbCrLf &
                vbCrLf & vbCrLf)
        End Try
    End Sub
End Class