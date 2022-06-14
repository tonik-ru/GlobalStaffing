Imports System.Data.SqlClient

Public Class ReportAdhoc
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

    End Sub

    Private Sub cboReport_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboReport.SelectedIndexChanged
        Try
            mvReport.ActiveViewIndex = cboReport.SelectedValue

            Dim DS As DataSet = Nothing
            Dim params As New List(Of SqlParameter)
            Select Case Val(cboReport.SelectedValue)
                Case 1 'ledger vs blockchain
                    params.Add(New SqlParameter("@type", 1))
                Case 2 'gas station balances
                    params.Add(New SqlParameter("@type", 2))
                Case 3 'NFT Distribution
                    params.Add(New SqlParameter("@type", 3))
                Case 4 'running totals
                    params.Add(New SqlParameter("@type", 4))
            End Select

            If params.Count = 0 Then
                Exit Sub
            End If

            DS = DB.ExecuteDS(CN, "spGetReport", params.ToArray)

            Dim html As New StringBuilder

            For Each Tbl As DataTable In DS.Tables
                html.Append("<Table Class=""cell-valignMiddle tlf modv2 noAction"">
                                <thead>")
                For Each C As DataColumn In Tbl.Columns
                    html.Append("<th Class=""text-center d-none d-lg-table-cell"">" & C.ColumnName & "</th>")
                Next
                html.Append("   </thead>
                                <tbody>")

                For Each R As DataRow In Tbl.Rows
                    html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">")
                    For Each C As DataColumn In Tbl.Columns
                        Select Case C.DataType.Name
                            Case "Byte", "SByte", "Boolean"
                                html.Append("<td Class=""text-center d-none d-lg-table-cell"">" & R(C).ToString & "</td>")
                            Case "Decimal", "Double", "Int16", "Int32", "Int64", "decimal", "UInt16", "UInt32", "UInt64"
                                If C.ColumnName.EndsWith("-EUR") Then
                                    Dim dt As DateTime = DateTime.MinValue
                                    Dim dtCol = Tbl.Columns.OfType(Of DataColumn).FirstOrDefault(Function(x) x.ColumnName.ToLower.StartsWith("weekEnd"))
                                    If dtCol IsNot Nothing Then dt = R(dtCol)
                                    html.Append("<td Class=""text-center d-none d-lg-table-cell"">" & ConvertToEUR(R(C).ToString, dt) & "</td>")
                                Else
                                    html.Append("<td Class=""text-center d-none d-lg-table-cell"">" & R(C).ToString & "</td>")
                                End If
                            Case "DateTime"
                                html.Append("<td Class=""text-center d-none d-lg-table-cell"">" & R(C).ToString & "</td>")
                            Case Else 'Char,String,TimeSpan
                                html.Append("<td Class=""d-none d-lg-table-cell"">" & R(C).ToString & "</td>")
                        End Select
                    Next
                    html.Append("</tr>")
                Next
                html.Append("   </tbody>
                            </table></br>")
            Next

            phResult.Controls.Add(New LiteralControl(html.ToString))

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private allRates As New Dictionary(Of DateTime, LookupRates)
    Public Function ConvertToEUR(amountUSD As Decimal, dt As DateTime) As Decimal
        Dim rates As LookupRates = Nothing
        If dt = DateTime.MinValue Then dt = Today
        If allRates.TryGetValue(dt, rates) = False Then
            Using client = New Net.WebClient()
                Dim url = $"https://api.exchangerate.host/{dt:yyyy-MM-dd}"
                Dim res = client.DownloadString(url)
                Dim resObj As lookupRoot
                Try
                    resObj = Newtonsoft.Json.JsonConvert.DeserializeObject(Of lookupRoot)(res)
                Catch ex As Exception
                    Throw New Exception("Error parsing " & url & ".  payload: " & res)
                End Try

                If resObj.success = False Then
                    Throw New Exception("failed to retrieve rates")
                End If

                rates = resObj.rates
                allRates.Add(dt, rates)
            End Using
        End If

        Return Math.Round(amountUSD / rates.USD, 4)
    End Function




    Public Class lookupRoot
        Public Property motd As Motd
        Public Property success As Boolean
        Public Property historical As Boolean
        Public Property base As String
        Public Property _date As String
        Public Property rates As LookupRates
    End Class

    Public Class Motd
        Public Property msg As String
        Public Property url As String
    End Class

    Public Class LookupRates
        Public Property USD As Decimal
        Public Property JPY As Decimal
        Public Property BGN As Decimal
        Public Property CZK As Decimal
        Public Property DKK As Decimal
        Public Property GBP As Decimal
        Public Property HUF As Decimal
        Public Property PLN As Decimal
        Public Property RON As Decimal
        Public Property SEK As Decimal
        Public Property CHF As Decimal
        Public Property ISK As Decimal
        Public Property NOK As Decimal
        Public Property HRK As Decimal
        Public Property RUB As Decimal
        Public Property _TRY As Decimal
        Public Property AUD As Decimal
        Public Property BRL As Decimal
        Public Property CAD As Decimal
        Public Property CNY As Decimal
        Public Property HKD As Decimal
        Public Property IDR As Decimal
        Public Property ILS As Decimal
        Public Property INR As Decimal
        Public Property KRW As Decimal
        Public Property MXN As Decimal
        Public Property MYR As Decimal
        Public Property NZD As Decimal
        Public Property PHP As Decimal
        Public Property SGD As Decimal
        Public Property THB As Decimal
        Public Property ZAR As Decimal
        Public Property EUR As Decimal
        Public Property AED As Decimal
        Public Property AFN As Decimal
        Public Property ALL As Decimal
        Public Property ARS As Decimal
        Public Property BAM As Decimal
        Public Property BBD As Decimal
        Public Property BDT As Decimal
        Public Property BHD As Decimal
        Public Property BIF As Decimal
        Public Property BMD As Decimal
        Public Property BND As Decimal
        Public Property BOB As Decimal
        Public Property BSD As Decimal
        Public Property BWP As Decimal
        Public Property BZD As Decimal
        Public Property CLP As Decimal
        Public Property COP As Decimal
        Public Property CRC As Decimal
        Public Property CUP As Decimal
        Public Property CVE As Decimal
        Public Property DJF As Decimal
        Public Property DOP As Decimal
        Public Property DZD As Decimal
        Public Property EGP As Decimal
        Public Property ETB As Decimal
        Public Property FJD As Decimal
        Public Property GHS As Decimal
        Public Property GNF As Decimal
        Public Property GTQ As Decimal
        Public Property HNL As Decimal
        Public Property HTG As Decimal
        Public Property IQD As Decimal
        Public Property JMD As Decimal
        Public Property JOD As Decimal
        Public Property KES As Decimal
        Public Property KHR As Decimal
        Public Property KWD As Decimal
        Public Property KYD As Decimal
        Public Property KZT As Decimal
        Public Property LAK As Decimal
        Public Property LBP As Decimal
        Public Property LKR As Decimal
        Public Property LSL As Decimal
        Public Property LYD As Decimal
        Public Property MAD As Decimal
        Public Property MDL As Decimal
        Public Property MGA As Decimal
        Public Property MKD As Decimal
        Public Property MMK As Decimal
        Public Property MOP As Decimal
        Public Property MUR As Decimal
        Public Property MVR As Decimal
        Public Property MWK As Decimal
        Public Property NAD As Decimal
        Public Property NGN As Decimal
        Public Property NIO As Decimal
        Public Property NPR As Decimal
        Public Property OMR As Decimal
        Public Property PAB As Decimal
        Public Property PEN As Decimal
        Public Property PGK As Decimal
        Public Property PKR As Decimal
        Public Property PYG As Decimal
        Public Property QAR As Decimal
        Public Property RSD As Decimal
        Public Property RWF As Decimal
        Public Property SAR As Decimal
        Public Property SCR As Decimal
        Public Property SOS As Decimal
        Public Property SVC As Decimal
        Public Property SZL As Decimal
        Public Property TND As Decimal
        Public Property TTD As Decimal
        Public Property TWD As Decimal
        Public Property TZS As Decimal
        Public Property UAH As Decimal
        Public Property UGX As Decimal
        Public Property UYU As Decimal
        Public Property UZS As Decimal
        Public Property VND As Decimal
        Public Property XAF As Decimal
        Public Property XOF As Decimal
        Public Property XPF As Decimal
        Public Property ZMW As Decimal
    End Class

End Class
