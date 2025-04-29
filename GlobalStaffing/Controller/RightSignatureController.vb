Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Http

Public Class RightSignatureController
    Inherits ApiController

    Public Class RightSignatureCallbackInput
        Public Property CallbackType As String
        Public Property Id As String
        Public Property [Event] As String
        Public Property DocumentState As String
        Public Property Status As String
        Public Property CreatedAt As DateTimeOffset
    End Class

    <HttpPost> <ActionName("ProcessNotification")>
    Public Sub HandlePostback(data As RightSignatureCallbackInput)
        Try
            Dim docID As String = data.Id
            Dim status As String = data.Status  'pending / executed
            Dim action As String = data.Event  'created / viewed / signed / executed

            Select Case action
                Case "executed"
                    Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@docID", docID))

                    Dim DT As DataTable = DB.ExecuteDT(CN, "spGetRightSignatureAPI", params.ToArray)
                    Dim apiKey As String = DT.Rows(0).Item("api")

                    Dim client = New RightSignatureApi.ApiClient(Convert.ToBase64String(System.Text.Encoding.Default.GetBytes(apiKey)))
                    Dim retD = client.GetDocument(docID).GetAwaiter.GetResult

                    Dim customerID As Integer = SessionBasket.AgreementSigned("signed", docID, retD.Document.SignedPdfUrl)
                    'If customerID > 0 Then
                    '    SessionBasket.ResetExchangeBalances(customerID)
                    'End If
            End Select

            '        Debug.Print($"Received Document Id: {data.Id}, Status: {data.Status}, State: {data.DocumentState}")
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\rightSignatureError.txt", Now & vbCrLf & ex.ToString &
               $"Received Document Id: {data.Id}, Status: {data.Status}, State: {data.DocumentState}" &
                vbCrLf & vbCrLf)
        End Try

    End Sub
End Class
