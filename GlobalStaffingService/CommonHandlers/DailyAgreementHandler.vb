
Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports GlobalStaffing

<WorkingPeriod(3600)>
Public Class DailyAgreementHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactionsForAgreement", New SqlClient.SqlParameter() {}).ConfigureAwait(False)
            ds.Tables(0).TableName = "Transactions"
            ds.Tables(1).TableName = "Agreements"
            ds.Tables(2).TableName = "NeedRetry"

            Dim Transactions = Enumerable.Repeat(New With {.T = New Transaction, .customerID = 0, .dt = Now, .agreementTriggerID = 0, .url = "", .rightSignatureAPI = "", .signerName = "", .SignerEmail = "", .agreementAmount = 0D, .Ratio = 0D}, 0).ToList()
            Dim Agreements = Enumerable.Repeat(New With {.triggerID = 0, .agreementID = 0, .Sum = 0D, .Amount = 0D}, 0).ToList()
            For Each R As DataRow In ds.Tables("Transactions").Rows
                Transactions.Add(New With {.T = New Transaction(CN, R),
                                 .customerID = GlobalStaffing.Common.ConvertInteger(R("customerID")),
                                 .dt = GlobalStaffing.Common.ConvertDate(R("createDate")),
                                 .agreementTriggerID = GlobalStaffing.Common.ConvertInteger(R("triggerID")),
                                 .url = GlobalStaffing.Common.ConvertString(R("url")),
                                 .rightSignatureAPI = GlobalStaffing.Common.ConvertString(R("rightSignatureAPI")),
                                 .signerName = GlobalStaffing.Common.ConvertString(R("signerName")),
                                 .SignerEmail = GlobalStaffing.Common.ConvertString(R("emailAddress")),
                                 .agreementAmount = GlobalStaffing.Common.ConvertDecimal(R("agreementAmount")),
                                 .Ratio = GlobalStaffing.Common.ConvertDecimal(R("ratio"))})
            Next
            For Each R As DataRow In ds.Tables("Agreements").Rows
                Agreements.Add(New With {.triggerID = GlobalStaffing.Common.ConvertInteger(R("triggerID")),
                            .agreementID = GlobalStaffing.Common.ConvertInteger(R("agreementID")),
                            .Sum = GlobalStaffing.Common.ConvertDecimal(R("s")),
                            .Amount = GlobalStaffing.Common.ConvertDecimal(R("a"))})
            Next

            For Each Transaction In Transactions
                Dim unassignedAmount As Decimal = Transaction.T.fromAmountFiat - Transaction.agreementAmount
                If unassignedAmount > 0 Then
                    For Each A In Agreements.Where(Function(x) x.triggerID = Transaction.agreementTriggerID)
                        Dim availableAmount As Decimal = A.Amount - A.Sum
                        If availableAmount > 0 Then
                            If unassignedAmount <= availableAmount Then 'whole transaction fits into signed agreement
                                Dim pList As New List(Of SqlParameter)
                                pList.Add(New SqlParameter("@transactionID", Transaction.T.id))
                                pList.Add(New SqlParameter("@agreementID", A.agreementID))
                                pList.Add(New SqlParameter("@amount", unassignedAmount))
                                Await GlobalStaffing.DB.ExecuteAsync(CN, "spUpdateTransactionAgreement", pList.ToArray()).ConfigureAwait(False)
                                Transaction.agreementAmount += unassignedAmount
                                A.Sum += unassignedAmount
                                unassignedAmount = 0
                                Exit For
                            Else
                                Dim pList As New List(Of SqlParameter)
                                pList.Add(New SqlParameter("@transactionID", Transaction.T.id))
                                pList.Add(New SqlParameter("@agreementID", A.agreementID))
                                pList.Add(New SqlParameter("@amount", availableAmount))
                                Await GlobalStaffing.DB.ExecuteAsync(CN, "spUpdateTransactionAgreement", pList.ToArray()).ConfigureAwait(False)
                                Transaction.agreementAmount += availableAmount
                                A.Sum += availableAmount
                                unassignedAmount -= availableAmount
                            End If
                        End If
                    Next

                End If
            Next

            Dim groupped = Transactions.Where(Function(x) x.T.fromAmountFiat > x.agreementAmount).GroupBy(Function(x) New With {Key .createDate = x.T.createDate.Date, Key .triggerID = x.agreementTriggerID, Key .url = x.url, Key .rightSignatureAPI = x.rightSignatureAPI, Key .signerName = x.signerName, Key .SignerEmail = x.SignerEmail})
            For Each g In groupped
                Dim amount = g.Sum(Function(x) x.T.fromAmountFiat - x.agreementAmount)
                If amount > 0 Then

                    Dim pList As New List(Of SqlParameter)
                    Dim CoinAmount As Decimal = Math.Floor(amount * 100) / 100

                    pList.Add(New SqlParameter("@amount", CoinAmount))
                    pList.Add(New SqlParameter("@source", 1))
                    pList.Add(New SqlParameter("@type", 3))
                    pList.Add(New SqlParameter("@customerID", DBNull.Value))
                    pList.Add(New SqlParameter("@agreementTriggerID", g.Key.triggerID))
                    Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spCreateAgreement", pList.ToArray()).ConfigureAwait(False)
                    Dim agreementID = dt.Rows(0).Item("id")
                    Dim counterID = dt.Rows(0).Item("counterID")

                    Try
                        Await SubmitToRightSignature(g.Key.createDate, CoinAmount, g.First.Ratio, agreementID, counterID, g.Key.rightSignatureAPI, g.Key.url, g.Key.signerName, g.Key.SignerEmail).ConfigureAwait(False)
                    Catch ex As Exception
                        Throw New Exception("agreement error id:" & agreementID & " url:" & g.Key.url, ex)
                    End Try

                    For Each T In g
                        pList.Clear()
                        pList.Add(New SqlParameter("@transactionID", T.T.id))
                        pList.Add(New SqlParameter("@agreementID", agreementID))
                        pList.Add(New SqlParameter("@amount", T.T.fromAmountFiat - T.agreementAmount))
                        Await GlobalStaffing.DB.ExecuteAsync(CN, "spUpdateTransactionAgreement", pList.ToArray()).ConfigureAwait(False)
                    Next
                End If
            Next

            For Each R In ds.Tables("NeedRetry").Rows
                If Await SubmitToRightSignature(R("dt"), R("amount"), R("ratio"), R("id"), R("counterID"), R("rightSignatureAPI"), R("url"), R("signerName"), R("email")).ConfigureAwait(False) = False Then
                    Exit For 'retry again later
                End If
            Next

            'For Each R As DataRow In ds.Tables(0).Rows
            '    Dim customerID As Integer = GlobalStaffing.Common.ConvertInteger(R("customerID"))
            '    Dim createDate As Date = GlobalStaffing.Common.ConvertDate(R("createDate"))
            '    Dim agreementTriggerID As Integer = GlobalStaffing.Common.ConvertInteger(R("triggerID"))
            '    Dim triggerURL As String = GlobalStaffing.Common.ConvertString(R("url")) 'https://hooks.zapier.com/hooks/catch/12661/obu4qck/
            '    Dim SignerName As String = GlobalStaffing.Common.ConvertString(R("company"))
            '    Dim SignerEmail As String = GlobalStaffing.Common.ConvertString(R("emailAddress"))
            '    Dim amount As Decimal = GlobalStaffing.Common.ConvertDecimal(R("amount"))
            '    'Dim iLst = Refunds.Take(0).ToList
            '    'If Refunds.Count > 0 Then
            '    '    For i As Integer = 0 To Refunds.Count - 1
            '    '        If Refunds(i).customerID = customerID AndAlso amount > Refunds(i).amount Then
            '    '            iLst.Add(Refunds(i))
            '    '            amount -= Refunds(i).amount
            '    '        End If
            '    '    Next
            '    '    For Each item In iLst
            '    '        Refunds.Remove(item)
            '    '    Next
            '    'End If

            '    Dim dtUS As String = createDate.ToString("MM.dd.yyyy")
            '    Dim dtUA As String = createDate.ToString("dd.MM.yyyy")

            '    Dim pList As New List(Of SqlParameter)
            '    Dim CoinAmount As Decimal = amount
            '    Dim usd As Decimal = CoinAmount * GlobalStaffing.Common.ConvertDecimal(R("ratio")) '0.011
            '    pList.Add(New SqlParameter("@amount", CoinAmount))
            '    pList.Add(New SqlParameter("@source", 1))
            '    pList.Add(New SqlParameter("@type", 3))
            '    pList.Add(New SqlParameter("@customerID", customerID))
            '    pList.Add(New SqlParameter("@agreementTriggerID", agreementTriggerID))
            '    Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spCreateAgreement", pList.ToArray()).ConfigureAwait(False)

            '    Dim agreementID = dt.Rows(0).Item("id")
            '    Dim counterID = dt.Rows(0).Item("counterID")

            '    Dim url As String = triggerURL & "?name=" & SignerName & "&email=" & SignerEmail & "&number=" & counterID & "&usd=" & usd & "&usdc=" & CoinAmount & "&dt1=" & dtUA & "&dt2=" & dtUS
            '    Dim wc As New Net.WebClient
            '    Dim resp = wc.DownloadString(url)
            '    Dim ser As New JavaScriptSerializer()
            '    Dim o As Object = ser.DeserializeObject(resp)
            '    If TypeOf o Is Generic.Dictionary(Of String, Object) Then
            '        Dim d = CType(o, Generic.Dictionary(Of String, Object))
            '        If d("status") = "success" Then
            '            Dim id As String = d("id")

            '            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", New SqlParameter() {New SqlParameter("@id", agreementID), New SqlParameter("@documentID", id), New SqlParameter("@status", 1)}).ConfigureAwait(False)
            '        Else
            '            Throw New Exception($"Agreement was not saved successfully ({url})")
            '        End If
            '    Else
            '        Throw New Exception($"Agreement was not saved. webhook interrupted ({url})")
            '    End If
            '    pList.Clear()
            '    pList.Add(New SqlParameter("@customerID", customerID))
            '    pList.Add(New SqlParameter("@agreementID", agreementID))
            '    pList.Add(New SqlParameter("@triggerID", agreementTriggerID))
            '    pList.Add(New SqlParameter("@createDate", createDate))
            '    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateTransactionsforDailyAgreement", pList.ToArray()).ConfigureAwait(False)
            '    'If iLst.Count > 0 Then
            '    '    pList.Clear()
            '    '    pList.Add(New SqlParameter("@customerID", customerID))
            '    '    pList.Add(New SqlParameter("@agreementID", agreementID))
            '    '    pList.Add(New SqlParameter("@IDs", String.Join(",", iLst.Select(Function(x) x.id.ToString))))
            '    '    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateRefundsforDailyAgreement", pList.ToArray()).ConfigureAwait(False)
            '    'End If
            'Next
        Catch ex As Exception
            Logger.Log("DailyAgreementHandler.RunAsync", ex)
        End Try
    End Function

    Private ReusableTemplates As New Dictionary(Of String, RightSignatureApi.Model.GetReusableTemplatesResponse)
    Private templates As New Dictionary(Of String, RightSignatureApi.Model.GetReusableTemplateResponse)

    Private Async Function SubmitToRightSignature(CreateDate As DateTime, CoinAmount As Decimal, Ratio As Decimal, AgreementID As Integer, counterID As Integer, rightSignatureAPI As String, URL As String, signerName As String, signerEmail As String) As Task(Of Boolean)

        Dim dtUS As String = CreateDate.ToString("MM.dd.yyyy")
        Dim dtUA As String = CreateDate.ToString("dd.MM.yyyy")
        Dim usd As Decimal = Math.Floor(CoinAmount * Ratio * 100) / 100

        Dim pList As New List(Of SqlParameter)


        Dim client = New RightSignatureApi.ApiClient(Convert.ToBase64String(System.Text.Encoding.Default.GetBytes(rightSignatureAPI)))

        Dim r3 As RightSignatureApi.Model.GetReusableTemplatesResponse
        If ReusableTemplates.ContainsKey(rightSignatureAPI) Then
            r3 = ReusableTemplates(rightSignatureAPI)
        Else
            r3 = Await client.GetReusableTemplates().ConfigureAwait(False)
            ReusableTemplates.Add(rightSignatureAPI, r3)
        End If

        Dim tempTemplate As RightSignatureApi.Model.ReusableTemplate
        Try
            tempTemplate = r3.ReusableTemplates.Where(Function(x) x.Name.Trim = URL).First()
        Catch ex As Exception
            Throw New Exception("Error retriving template " & URL, ex)
        End Try

        Dim r4 As RightSignatureApi.Model.GetReusableTemplateResponse
        If templates.ContainsKey(tempTemplate.Id) Then
            r4 = templates(tempTemplate.Id)
        Else
            r4 = Await client.GetReusableTemplate(tempTemplate.Id).ConfigureAwait(False)
            templates.Add(tempTemplate.Id, r4)
        End If

        Dim Template = r4.ReusableTemplate

        Dim doc = New RightSignatureApi.Model.SendDocumentRequest With {
                                .Name = URL,
                                .ExpiresIn = 30,
                                .Message = "Signature required",
                                .CallbackUrl = "https://portal.globalstaffing.io/api/RightSignature/ProcessNotification" '"http://ca01dc9fad09.ngrok.io/api/Rightsignature/ProcessNotification"
                        }

        Dim docBuilder = New RightSignatureApi.SendDocumentBuilder(doc, Template)
        docBuilder.AddRole("Signer", signerName, signerEmail)


        docBuilder.AddFieldByName("number", counterID)
        docBuilder.AddFieldByName("usd", usd)
        docBuilder.AddFieldByName("usdc", CoinAmount)
        Try
            docBuilder.AddFieldByName("dt1", dtUA)
        Catch
        End Try
        Try
            docBuilder.AddFieldByName("dt2", dtUS)
        Catch
        End Try

        Dim exc As Exception = Nothing
        Try
            Dim r5 = Await client.SendDocument(Template.Id, docBuilder.Build()).ConfigureAwait(False)
            Dim id = r5.Document.Id

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", New SqlParameter() {New SqlParameter("@id", AgreementID), New SqlParameter("@documentID", id), New SqlParameter("@status", 1)}).ConfigureAwait(False)
            Await Task.Delay(10000).ConfigureAwait(False)
        Catch ex As Exception
            exc = ex
            If ex.ToString.ToLower.Contains(" limit") = False Then
                Logger.Log("DailyAgreementHandler.RunAsync", "error making agreement " + ex.ToString)
            End If
        End Try

        If exc IsNot Nothing Then
            Dim mes As String
            If exc.ToString.ToLower.Contains(" limit") = False Then
                mes = "making agreement: " & exc.Message
            Else
                mes = "retry - " & exc.Message
            End If
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAgreement", New SqlParameter() {New SqlParameter("@id", AgreementID), New SqlParameter("@lastError", mes)}).ConfigureAwait(False)
        End If

        Return (exc Is Nothing)
    End Function
End Class
