Imports System.Data.SqlClient
Imports System.Net.Http
Imports OfficeOpenXml

Public Class restReports
    Public Shared Function GetReports(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New List(Of Report)

        Dim U = SessionBasket.CurrentVisitor.User
        Dim P = SessionBasket.CurrentVisitor.ActiveCustomer.Permission

        If P.AllowReportTransactions OrElse U.SuperUser Then
            Dim R = New Report With {.id = 1, .name = "Transaction Details"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Type", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = -1, .dataValues = New List(Of LookupItem)})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 1, .Value = "First-In First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 2, .Value = "Last-In First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 3, .Value = "Highest-Price First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 4, .Value = "Lowest-Price First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 5, .Value = "Closest-Cost First-Out"})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Monthly Breakdown", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Download"})
            R.actions.Add(New ReportAction With {.id = 2, .name = "Lock Period"})

            output.Add(R)
        End If

        If P.AllowReportPL OrElse U.SuperUser Then
            Dim R = New Report With {.id = 2, .name = "Profits & Losses"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Wallet", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = 0, .dataValues = New List(Of LookupItem)})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = "0", .Value = "All"})
            For Each A In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Where(Function(x) x.Type = eAccountType.IncomeWallet OrElse x.Type = eAccountType.StorageWallet)
                R.creterias(0).dataValues.Add(New LookupItem() With {.ID = A.ID, .Value = A.DisplayName})
            Next
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Monthly Breakdown", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Download"})

            output.Add(R)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function RunReport(Request As HttpRequestMessage, req As RunReportInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        Dim breakdownList As New List(Of DataRow())
        Dim dateColumn As DataColumn = Nothing

        If req.Report.id = 1 Then
            Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
            Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
            Dim breakdown = CBool(req.Report.creterias.FirstOrDefault(Function(x) x.id = 4).value)
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            Dim dt As DataTable
            dt = DB.ExecuteDT(CN, "spGetReportTransactions", params.ToArray)
            If breakdown = False Then
                breakdownList.Add(dt.Select("createDate >= '" & fromDt & "' and createDate <= '" & toDt & "'"))
            Else
                Dim currentMonth = New DateTime(CDate(fromDt).Year, CDate(fromDt).Month, 1)
                While currentMonth.AddMonths(1) < New DateTime(CDate(toDt).Year, CDate(toDt).Month, 1)
                    breakdownList.Add(dt.Select("createDate >= '" & currentMonth & "' and createDate < '" & currentMonth.AddMonths(1) & "'"))
                    currentMonth = currentMonth.AddMonths(1)
                End While
            End If

            dateColumn = dt.Columns.Item("createDate")
        End If

        Dim output As String
        Select Case req.responseType
            Case RunReportInput.eResponseType.CSV
                output = BuildDelimited(breakdownList, ",")
            Case RunReportInput.eResponseType.Pdf
                output = BuildPDF(breakdownList)
            Case RunReportInput.eResponseType.RawData
                output = ConvertDataset(breakdownList)
            Case RunReportInput.eResponseType.Tab
                output = BuildDelimited(breakdownList, vbTab)
            Case RunReportInput.eResponseType.Excel
                output = BuildExcel(breakdownList, dateColumn)
        End Select


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Friend Shared Function BuildDelimited(breakdownList As List(Of DataRow()), delimiter As String) As String
        If breakdownList.Count = 0 OrElse breakdownList(0).Count = 0 Then
            Return ""
        End If

        Dim quote As String = ""
        If delimiter = "," Then quote = """"

        Dim output As New StringBuilder
        Dim counter = 0
        For Each C As DataColumn In breakdownList(0)(0).Table.Columns
            If counter > 0 Then output.Append(delimiter)
            output.Append(quote & C.ColumnName & quote)
            counter += 1
        Next
        output.Append(vbCrLf)


        For Each list In breakdownList
            For Each R In list
                counter = 0
                For Each C As DataColumn In breakdownList(0)(0).Table.Columns
                    If counter > 0 Then output.Append(delimiter)
                    Select Case C.DataType
                        Case GetType(String), GetType(Char), GetType(Boolean), GetType(DateTime)
                            output.Append(quote & R.Item(C).ToString & quote)
                        Case Else
                            output.Append(R.Item(C).ToString)
                    End Select

                    counter += 1
                Next
                output.Append(vbCrLf)
            Next

            output.Append(vbCrLf & vbCrLf)
        Next

        Return output.ToString
    End Function

    Friend Shared Function BuildPDF(breakdownList As List(Of DataRow())) As String
        If breakdownList.Count = 0 OrElse breakdownList(0).Count = 0 Then
            Return ""
        End If

        Dim output As New StringBuilder
        output.Append("<!doctype html><html><head><meta charset ='utf-8'><title>Export</title></head><body>")
        For Each list In breakdownList
            If breakdownList.Count > 1 Then
                output.Append("<div style='page-break-before: always; page-break-after: always; width: 100%; text-align: center'>")
            End If

            output.Append("<table width='100%' style='width:100%;' cellpadding='0' cellspacing='0' border='0'><thead><tr>")
            For Each C As DataColumn In list(0).Table.Columns
                output.Append("<th align='left' style='font-size: 17px; line-height: 17px; border-bottom: 2px  solid black; padding: 10px;' width='45%'>" & C.ColumnName & "</th>")
            Next
            output.Append("</thead><tbody>")

            For Each R In list
                output.Append("<tr>")
                For Each C As DataColumn In list(0).Table.Columns
                    output.Append("<td align='left' valign='top' style='padding: 5px 10px; border-bottom: 1px solid #ccc;'>" & R.Item(C).ToString & "</td>")
                Next
                output.Append("</tr>")
            Next

            output.Append("</tbody></table>")
            If breakdownList.Count > 1 Then
                output.Append("</div>")
            End If
        Next
        output.Append("</body></html>")

        Dim raw = PDFGenerator.Generate(output.ToString, "", "", False, If(breakdownList(0)(0).Table.Columns.Count > 5, EvoPdf.PdfPageOrientation.Landscape, EvoPdf.PdfPageOrientation.Portrait))
        Return Convert.ToBase64String(raw)
    End Function

    Friend Shared Function BuildExcel(breakdownList As List(Of DataRow()), DateColumn As DataColumn) As String
        If breakdownList.Count = 0 OrElse breakdownList(0).Count = 0 Then
            Return ""
        End If

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial
        Dim output As Byte()

        Using package = New ExcelPackage()
            For Each list In breakdownList
                Dim title As String
                If breakdownList.Count > 0 AndAlso DateColumn IsNot Nothing Then
                    title = New DateTime(CDate(list(0).Item(DateColumn)).Year, CDate(list(0)(DateColumn)).Month, 1).ToShortDateString
                ElseIf breakdownList.Count > 1 Then
                    title = "Sheet" & package.Workbook.Worksheets.Count + 1
                Else
                    title = "Export"
                End If
                Dim sheet = package.Workbook.Worksheets.Add(title)
                Dim row As Integer = 1
                Dim col As Integer = 1

                For Each C As DataColumn In list(0).Table.Columns
                    sheet.Cells(row, col).Value = C.ColumnName
                    col += 1
                Next

                For Each R In list
                    row += 1
                    col = 1
                    For Each C As DataColumn In list(0).Table.Columns
                        sheet.Cells(row, col).Value = R.Item(C).ToString
                        col += 1
                    Next
                Next
            Next
            output = package.GetAsByteArray()
        End Using
        Return Convert.ToBase64String(output)
    End Function

    Friend Shared Function ConvertDataset(breakdownList As List(Of DataRow())) As String
        Dim output As New List(Of ExportSheet)

        If breakdownList.Count = 0 OrElse breakdownList(0).Count = 0 Then
            Return ""
        End If

        For Each list In breakdownList
            Dim s = New ExportSheet With {.Name = "Sheet" & output.Count + 1}
            Dim cols As DataColumn()
            ReDim cols(list(0).Table.Columns.Count - 1)
            list(0).Table.Columns.CopyTo(cols, 0)
            s.Columns = cols.Select(Function(x) New ExportColumn With {.Name = x.ColumnName, .DataType = x.DataType.ToString}).ToList
            s.Items = list.Select(Function(x)
                                      Dim out As New ExportItem With {.Values = New List(Of ExportValue)}
                                      For Each C As DataColumn In x.Table.Columns
                                          out.Values.Add(New ExportValue With {.ColumnName = C.ColumnName, .DataType = C.DataType.ToString, .Value = x(C).ToString})
                                      Next
                                      Return out
                                  End Function).ToList
            output.Add(s)
        Next

        Return Newtonsoft.Json.JsonConvert.SerializeObject(output)
    End Function


    Private Class ExportSheet
        Public Property Name As String
        Public Property Columns As List(Of ExportColumn)
        Public Property Items As List(Of ExportItem)
    End Class
    Private Class ExportColumn
        Public Property Name As String
        Public Property DataType As String
    End Class
    Private Class ExportItem
        Public Property Values As List(Of ExportValue)
    End Class
    Private Class ExportValue
        Public Property ColumnName As String
        Public Property Value As String
        Public Property DataType As String
    End Class
End Class
