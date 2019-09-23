
Imports System.Data.SqlClient
Imports System.Web.Script.Serialization

<DailyStartTime("1 am")>
Public Class DailyAgreementHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try

            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactionsForAgreement", New SqlClient.SqlParameter() {}).ConfigureAwait(False)
            For Each R As DataRow In dt.Rows
                Dim customerID As Integer = GlobalStaffing.Common.ConvertInteger(R("customerID"))
                Dim createDate As Date = GlobalStaffing.Common.ConvertDate(R("createDate"))
                Dim agreementTriggerID As Integer = GlobalStaffing.Common.ConvertInteger(R("triggerID"))
                Dim triggerURL As String = GlobalStaffing.Common.ConvertString(R("url")) 'https://hooks.zapier.com/hooks/catch/12661/obu4qck/
                Dim SignerName As String = GlobalStaffing.Common.ConvertString(R("company"))
                Dim SignerEmail As String = GlobalStaffing.Common.ConvertString(R("emailAddress"))
                Dim amount As Decimal = GlobalStaffing.Common.ConvertDecimal(R("amount"))

                Dim dtUS As String = createDate.ToString("MM.dd.yyyy")
                Dim dtUA As String = createDate.ToString("dd.MM.yyyy")

                Dim pList As New List(Of SqlParameter)
                Dim CoinAmount As Decimal = Math.Floor(amount * 100) / 100
                Dim usd As Decimal = Math.Floor(CoinAmount * GlobalStaffing.Common.ConvertDecimal(R("ratio")) * 100) / 100 '0.011
                pList.Add(New SqlParameter("@amount", CoinAmount))
                pList.Add(New SqlParameter("@source", 1))
                pList.Add(New SqlParameter("@type", 3))
                pList.Add(New SqlParameter("@customerID", customerID))
                pList.Add(New SqlParameter("@agreementTriggerID", agreementTriggerID))
                dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spCreateAgreement", pList.ToArray()).ConfigureAwait(False)

                Dim agreementID = dt.Rows(0).Item("id")
                Dim counterID = dt.Rows(0).Item("counterID")

                Dim url As String = triggerURL & "?name=" & SignerName & "&email=" & SignerEmail & "&number=" & counterID & "&usd=" & usd & "&usdc=" & CoinAmount & "&dt1=" & dtUA & "&dt2=" & dtUS
                Dim wc As New Net.WebClient
                Dim resp = wc.DownloadString(url)
                Dim ser As New JavaScriptSerializer()
                Dim o As Object = ser.DeserializeObject(resp)
                If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                    Dim d = CType(o, Generic.Dictionary(Of String, Object))
                    If d("status") = "success" Then
                        Dim id As String = d("id")

                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", New SqlParameter() {New SqlParameter("@id", agreementID), New SqlParameter("@documentID", id), New SqlParameter("@status", 1)}).ConfigureAwait(False)
                    Else
                        Throw New Exception($"Agreement was not saved successfully ({url})")
                    End If
                Else
                    Throw New Exception($"Agreement was not saved. webhook interrupted ({url})")
                End If
                pList.Clear()
                pList.Add(New SqlParameter("@customerID", customerID))
                pList.Add(New SqlParameter("@agreementID", agreementID))
                pList.Add(New SqlParameter("@triggerID", agreementTriggerID))
                pList.Add(New SqlParameter("@createDate", createDate))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateTransactionsforDailyAgreement", pList.ToArray()).ConfigureAwait(False)
            Next
        Catch ex As Exception
            Logger.Log("DailyAgreementHandler.RunAsync", ex)
        End Try
    End Function
End Class
