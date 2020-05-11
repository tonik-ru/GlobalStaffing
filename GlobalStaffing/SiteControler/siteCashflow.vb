Imports System.Data.SqlClient
Imports System.Net.Http

Public Class siteCashflow
    Private Shared Function FindKey(ID As String) As String
        Return Web.HttpContext.Current.Request.Params.AllKeys.FirstOrDefault(Function(x) x.ToLower.EndsWith(ID.ToLower))
    End Function

    Public Shared Function Search(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim html As String = Search()

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html)
        Return res
    End Function


    Private Shared Function Search() As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim html As New StringBuilder

        html.AppendLine("<div class='trans_resultsHead'>")
        html.Append("")
        Select Case ReqParams("type")
            Case 1 'payout 
                html.Append("<div class='trans_resLine left'><span><span class='muted'>Transactions</span> ~totalTransactions~</span></div>
                             <div class='trans_resLine left'><span><span class='muted'>Pending</span> ~totalPending~</span></div>
                             <div class='trans_resLine left'><span><span class='muted'>Paid</span> ~totalPaid~</span></div>")
            Case 2 'earning
                html.Append("<div class='trans_resLine left'><span><span class='muted'>New Money</span> ~totalMoney~</span></div>
                             <div class='trans_resLine left'><span><span class='muted'>Gross</span> ~totalGross~</span></div>
                             <div class='trans_resLine left'><span><span class='muted'>Fees</span> ~totalFees~</span></div>
                             <div class='trans_resLine left'><span><span class='muted'>Reserves</span> ~totalReserve~</span><span></div>
                             <div class='trans_resLine left'><span><span class='muted'>Commisions</span> ~totalCommisions~</span><span></div>
                             <div class='trans_resLine left'><span><span class='muted'>Current Liability</span> ~totalLiability~</span></div>
                             <div class='trans_resLine left'><span><span class='muted'>&nbsp;</span>&nbsp;</span><span></div>
                             <div class='trans_resLine left' style='clear:left;'><span><span class='muted'>NET</span> ~totalEarned~</span></div>
                             <div class='trans_resLine left'><span><span class='muted'>Available</span> ~totalAvailable~</span></div>")
        End Select
        html.Append("<div class='trans_resLine right'><a href=""javascript:void(download('" & ReqParams("type") & "'))"" class='btn btn-secondary btn-sm black wire downloadCSV'>Download</a></div>")
        html.AppendLine("</div>")

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Select Case ReqParams("type")
            Case 1 'payout
                Dim params As New List(Of SqlParameter)
                If ReqParams(FindKey("txtFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", ReqParams(FindKey("txtFromDate"))))
                If ReqParams(FindKey("txtToDate")) <> "" Then params.Add(New SqlParameter("@toDt", ReqParams(FindKey("txtToDate"))))
                If ReqParams(FindKey("hCustomerID")) <> "" Then params.Add(New SqlParameter("@customerID", ReqParams(FindKey("hCustomerID"))))

                Dim DS As DataSet = DB.ExecuteDS(CN, "spGetCommission", params.ToArray)
                DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("customerID")))

                Dim totalTransactions As Integer
                Dim totalPending As Decimal
                Dim totalPaid As Decimal

                If DS.Tables(0).Rows.Count = 0 Then
                    html.Append(
                            "<Table Class=""cell-valignMiddle"">
                                <thead>
                                <tbody>
                                    <th>No records were found</th>
                                </tbody>
                            </table>")
                Else
                    html.Append("<Table id='cashflowEarnings' Class=""cell-valignMiddle tlf modv2 noAction collapsible"">
                                <thead>
                                    <th Class=""d-none d-sm-table-cell"">Customer</th>
                                    <th Class=""text-center d-none d-lg-table-cell"">Transactions</th>
                                    <th Class=""text-center d-none d-lg-table-cell"">Pending</th>
                                    <th Class=""text-center d-none d-lg-table-cell"">Paid</th>
                                    <th Class=""text-center d-none d-lg-table-cell"">Earned</th>
                                </thead>
                                <tbody>")
                    For Each R As DataRow In DS.Tables(0).Rows
                        totalPending += R("pending")
                        totalPaid += R("paid")
                        totalTransactions += R("transactions")

                        html.Append("<tr Class=""gridRow"" onclick=""tableCollapseRow(this,'next')"">
                                        <td>" & R("name").ToString & "</td>
                                        <td Class= ""text-center d-none d-lg-table-cell"">" & R("transactions").ToString & "</td>
                                        <td Class= ""text-center d-none d-lg-table-cell"">" & FormatCurrency(R("pending")) & "</td>
                                        <td Class= ""text-center d-none d-lg-table-cell"">" & FormatCurrency(R("paid")) & "</td>
                                        <td Class= ""text-center d-none d-lg-table-cell"">" & FormatCurrency(R("pending") + R("paid")) & "</td>
                                   </tr>")

                        html.Append("<tr class='animated slideDown animated-fast'>
                                    <td colspan='5'>
                                       <Table Class="" cell-valignMiddle"">
                                           <thead>
                                               <th Class="" d-none d-sm-table-cell"">Date</th>
                                               <th Class="" text-center d-none d-lg-table-cell"">Transaction</th>
                                               <th Class="" text-center d-none d-lg-table-cell"">Customer</th>
                                               <th Class="" text-center d-none d-lg-table-cell"">Earning</th>
                                           </thead>
                                           <tbody>")
                        For Each r2 As DataRow In R.GetChildRows("Details")
                            html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">
                                        <td>" & CDate(r2("createDate")).ToShortDateString & "</td>
                                        <td Class=""text-center d-none d-lg-table-cell"">" & FormatCurrency(r2("transactionAmount")) & "</td>
                                        <td Class=""text-center d-none d-lg-table-cell"">" & r2("name").ToString & "</td>
                                        <td Class=""text-center d-none d-lg-table-cell"">" & r2("amount") & "</td>
                                   </tr>")
                        Next

                        html.Append("      </tbody>
                                       </table>
                                   </td></tr>")
                    Next
                    html.Append(
                      "  </tbody>" &
                      "</table>")
                End If


                Return "<div Class='grid_regular borderRadius shadow-normal'>" &
                html.ToString.Replace("~totalTransactions~", totalTransactions).Replace("~totalPending~", FormatCurrency(totalPending)).Replace("~totalPaid~", FormatCurrency(totalPaid)) &
                "</div>"

            Case 2 'earning
                Dim params As New List(Of SqlParameter)
                If ReqParams(FindKey("txtFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", ReqParams(FindKey("txtFromDate"))))
                If ReqParams(FindKey("txtToDate")) <> "" Then params.Add(New SqlParameter("@toDt", ReqParams(FindKey("txtToDate"))))
                If ReqParams(FindKey("hCustomerID")) <> "" Then params.Add(New SqlParameter("@customerID", ReqParams(FindKey("hCustomerID"))))
                params.Add(New SqlParameter("@type", 1))

                Dim DS As DataSet = DB.ExecuteDS(CN, "spGetTransactionFees", params.ToArray)

                Dim totalEarned As Decimal
                Dim totalReserve As Decimal = Math.Max(0, DS.Tables(1).Rows(0)("reserveSpent"))
                Dim totalMoney As Decimal
                Dim totalGross As Decimal
                Dim totalFees As Decimal
                Dim totalCommisions As Decimal
                Dim totalLiability As Decimal = DS.Tables(1).Rows(0)("amount") + DS.Tables(1).Rows(0)("pendingCommission")
                Dim totalAvailable As Decimal = SessionBasket.AvailableFunds - Math.Max(totalLiability, 0) - totalReserve - 1000

                If DS.Tables(0).Rows.Count = 0 Then
                    html.Append(
                        "    <Table Class=""cell-valignMiddle"">
                                <thead>
                                <tbody>
                                    <th>No records were found</th>
                                </tbody>
                            </table>")
                Else
                    Dim summary As New Dictionary(Of String, DataItem)
                    Dim details As New Dictionary(Of String, StringBuilder)
                    Dim transactions As New Dictionary(Of String, Integer)

                    For Each R As DataRow In DS.Tables(0).Rows
                        If R("spent") > 0 Then
                            'fee account replenishment
                            totalMoney += R("spent")
                            Continue For
                        End If

                        totalGross += R("amount") * -1
                        totalFees += R("fees") * -1
                        totalEarned += (R("amount") * -1) - (R("fees") * -1) - R("commissions")
                        totalCommisions += R("commissions")

                        If summary.ContainsKey(R("Name")) = False Then
                            summary.Add(R("Name"), New DataItem)
                            details.Add(R("Name"), New StringBuilder)
                            transactions.Add(R("Name"), 0)
                        End If
                        transactions(R("name")) += 1
                        summary(R("Name")).Value += CDec((R("amount") - R("spent") - R("reserveSpent")) * -1)
                        summary(R("Name")).Value2 += CDec(R("transactionAmount"))
                        details(R("name")).Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">
                                        <td>" & CDate(R("dt")).ToShortDateString & "</td>
                                        <td Class=""text-center d-none d-lg-table-cell"">" & FormatCurrency(R("amount") * -1) & "</td>
                                        <td Class=""text-center d-none d-lg-table-cell"">" & FormatCurrency(R("spent") + R("reserveSpent") * -1) & "</td>
                                        <td Class=""text-center d-none d-lg-table-cell"">" & FormatCurrency((R("amount") - R("spent") - R("reserveSpent")) * -1) & "</td>
                                   </tr>")
                    Next



                    html.Append("<Table id='cashflowEarnings' Class=""cell-valignMiddle tlf modv2 noAction collapsible"">
                                <thead>
                                    <th Class=""d-none d-sm-table-cell"">Customer</th>
                                    <th Class=""text-center d-none d-lg-table-cell"">Transactions</th>
                                    <th Class=""text-center d-none d-lg-table-cell"">Volume</th>
                                    <th Class=""text-center d-none d-lg-table-cell"">Earning</th>
                                </thead>
                                <tbody>")
                    For Each item In summary.OrderByDescending(Function(x) CDec(x.Value.Value))
                        html.Append("<tr Class=""gridRow"" onclick=""tableCollapseRow(this,'next')"">
                                        <td>" & item.Key & "</td>
                                        <td Class= ""text-center d-none d-lg-table-cell"">" & transactions(item.Key) & "</td>
                                        <td Class= ""text-center d-none d-lg-table-cell"">" & FormatCurrency(item.Value.Value2) & "</td>
                                        <td Class= ""text-center d-none d-lg-table-cell"">" & FormatCurrency(item.Value.Value) & "</td>
                                   </tr>")

                        html.Append("<tr class='animated slideDown animated-fast'>
                                    <td colspan='4'>
                                       <Table Class="" cell-valignMiddle"">
                                           <thead>
                                               <th Class="" d-none d-sm-table-cell"">Date</th>
                                               <th Class="" text-center d-none d-lg-table-cell"">Charged</th>
                                               <th Class="" text-center d-none d-lg-table-cell"">Spent</th>
                                               <th Class="" text-center d-none d-lg-table-cell"">Earning</th>
                                           </thead>
                                           <tbody>
                                            " & details(item.Key).ToString & "
                                           </tbody>
                                       </table>
                                   </td></tr>")
                    Next
                    html.Append(
                          "  </tbody>" &
                          "</table>")


                End If


                Return "<div Class='grid_regular borderRadius shadow-normal'>" &
                html.ToString.Replace("~totalEarned~", FormatCurrency(totalEarned)).
                    Replace("~totalReserve~", FormatCurrency(totalReserve)).
                    Replace("~totalMoney~", FormatCurrency(totalMoney)).
                    Replace("~totalGross~", FormatCurrency(totalGross)).
                    Replace("~totalFees~", FormatCurrency(totalFees)).
                    Replace("~totalCommisions~", FormatCurrency(totalCommisions)).
                    Replace("~totalAvailable~", FormatCurrency(totalAvailable)).
                    Replace("~totalLiability~", FormatCurrency(totalLiability)) &
                "</div>"
            Case Else
                Return ""
        End Select
    End Function

    Public Shared Function SearchSuggest(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@text", ReqParams("text")))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetCustomerSearch", params.ToArray)

        Dim html As New StringBuilder
        If DT.Rows.Count > 0 Then
            html.Append("<div class='gs_searchac'>")
            '("<div class='gs_searchac_hdr'>
            '    <span>Name</span>
            '    <span>Group</span>
            '</div>")

            For Each R As DataRow In DT.Rows
                html.Append("<div class='gs_cm_item cf_usr_src_line' value='" & R("id") & "' data-name='" & R("name") & "'>
                                <span class='cf_usr_src_n'>" & R("name") & "</span>
                                " & If(R("tag").ToString <> "", "<span class='cf_usr_src_t'>" & R("tag").ToString & "</span>", "") & "
                            </div>")
            Next

            html.Append("</div>") 'end gs_searchac
        End If


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html.ToString)
        Return res
    End Function
End Class

