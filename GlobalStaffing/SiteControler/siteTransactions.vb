Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class siteTransactions
    Private Shared Function FindKey(ID As String) As String
        Return Web.HttpContext.Current.Request.Params.AllKeys.FirstOrDefault(Function(x) x.ToLower.EndsWith(ID.ToLower))
    End Function

    Public Shared Function Search(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim html As String = ""
        If ReqParams(FindKey("hAccount")) <> "" Then
            Dim account As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = ReqParams(FindKey("hAccount")))
            If account.Type = eAccountType.DebitCard Then
                html = DebitCardTransaction(account)
            ElseIf account.Type = eAccountType.Bank Then
                Try
                    html = BankTransaction(account)
                Catch ex As Exception
                    If ex.ToString.Contains("PRODUCT_NOT_READY") Then
                        Throw New Exception("Connection with your bank being prepared.  Please try again in few min")
                    Else
                        Throw
                    End If
                End Try
            End If
        ElseIf ReqParams("type") = 4 Then
            html = PandLcontent
        Else
            html = Search()
        End If


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html)
        Return res
    End Function


    Private Shared Function reportCurrencyFormat(Value As Decimal) As String
        If Value <= 0 Then
            Return ""
        Else
            Return FormatCurrency(Value)
        End If
    End Function
    Private Shared Function PandLcontent() As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim dtFrom As DateTime
        Dim dtTo As DateTime
        If ReqParams(FindKey("txtfFromDate")) <> "" Then
            dtFrom = ReqParams(FindKey("txtfFromDate"))
        Else
            dtFrom = "1/1/" & Year(Now)
        End If
        If ReqParams(FindKey("txtfToDate")) <> "" Then
            dtTo = ReqParams(FindKey("txtfToDate"))
        Else
            dtTo = Today
        End If

        Dim entryWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
        Dim targetWalletAddress As String = ReqParams("w")
        If targetWalletAddress = "" AndAlso ReqParams(FindKey("hWallet")) <> "" Then
            targetWalletAddress = ReqParams(FindKey("hWallet"))
        End If
        If targetWalletAddress = "" Then targetWalletAddress = entryWallet

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@walletAddress", targetWalletAddress))
        params.Add(New SqlParameter("@fromDt", dtFrom))
        params.Add(New SqlParameter("@toDt", dtTo))
        If ReqParams(FindKey("chkMonthly")) <> "" Then
            params.Add(New SqlParameter("@breakdown", 1))
        End If

        Dim DS As DataSet = DB.ExecuteDS(CN, "spGetPandL", params.ToArray)
        DS.Tables(0).TableName = "Income"
        DS.Tables(1).TableName = "Expense"
        DS.Tables(2).TableName = "Breakdown"

        Dim html As New StringBuilder

        If ReqParams(FindKey("chkMonthly")) <> "" Then
            Dim columns As New List(Of String)
            Dim totalsI As New Dictionary(Of String, Decimal)
            Dim totalsE As New Dictionary(Of String, Decimal)
            Dim totalCat As Dictionary(Of String, Decimal)
            Dim categories As List(Of String) = DS.Tables(0).Select("").Select(Function(x) x("cat").ToString).Distinct.ToList
            Dim vendors As List(Of String) = DS.Tables(1).Select("").Select(Function(x) x("cat").ToString).Distinct.ToList
            Dim catRows As Dictionary(Of String, List(Of DataRow))
            Dim rowCounter As Integer = 1

            Dim dt As DateTime = dtFrom
            Dim counter As Integer = 0
            Dim cCount As Integer = 0
            Do While dt < dtTo
                columns.Add(Year(dt) & "-" & Month(dt))
                dt = DateAdd(DateInterval.Month, 1, dt)
            Loop
            columns.Add("Total")


            html.Append("<div class='grid_regular db-i fl cb w100 borderRadius shadow-normal mb-5'>")
            html.Append("<div class='stickytable_wrp fl cb'>")

            html.Append("<table class='trans_fin styled modv3 nostrip collapsible no-h noAction'>")

            html.Append("<thead>")
            html.Append("<tr><th>&nbsp;</th>")
            For Each c In columns
                html.Append("<th>" & c & "</th>")
            Next
            html.Append("</tr>")
            html.Append("</thead>")

            counter = categories.Count
            cCount = columns.Count
            html.Append("<tbody>")
            html.Append("<tr class='no-h'><th class='t-6 pt30 bb-0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Incomes") & "</th><td class='bb-0' colspan='" & cCount & "'></td></tr>")


            For Each cat In categories
                totalCat = New Dictionary(Of String, Decimal)
                catRows = New Dictionary(Of String, List(Of DataRow))
                html.Append("<tr data-id='" & rowCounter & "'  onclick=""tableCollapseRow(this,'" & rowCounter & "')""><th>" & cat & "</th>")
                For Each c In columns
                    If c <> "Total" Then
                        Dim rows = DS.Tables(0).Select("cat = '" & cat.Replace("'", "''") & "' and y = " & Split(c, "-")(0) & " and m = " & Split(c, "-")(1))
                        Dim value As Decimal = 0
                        If rows.Count > 0 Then
                            value = rows(0)("amount")
                        End If
                        html.Append("<td>" & reportCurrencyFormat(value) & "</td>")
                        If totalsI.ContainsKey(c) Then
                            totalsI(c) += value
                        Else
                            totalsI(c) = value
                        End If
                        If totalCat.ContainsKey(c & cat) Then
                            totalCat(c & cat) += value
                        Else
                            totalCat(c & cat) = value
                        End If

                        catRows.Add(c, DS.Tables("Breakdown").Select("(catId=-1 or cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "') and y = " & Split(c, "-")(0) & " and m = " & Split(c, "-")(1)).ToList)
                    Else
                        html.Append("<td class='t-6'>" & reportCurrencyFormat(totalsI.Values.ToList.Sum) & "</td>")
                    End If
                Next
                html.Append("</tr>")

                'expand inner categories
                Dim tempLists As New List(Of DataRow)
                For Each item In catRows.Values
                    tempLists.AddRange(item)
                Next
                Dim vendorList = tempLists.Select(Function(x) x("pid").ToString & "||" & x("pname").ToString & "||" & x("aid").ToString & "||" & x("aname").ToString).Distinct.ToList
                vendorList.Sort()

                For Each vRaw In vendorList
                    Dim parts = Split(vRaw, "||")
                    Dim pID = parts(0)
                    Dim pName = parts(1)
                    Dim aID = parts(2)
                    Dim aName = parts(3)

                    html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th><a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-pid='" & pID & "' class='trans_fin_colgname t-4'>" & pName & "</a><a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgsubname t-4' data-aid='" & aID & "'>" & aName & "</a></th>")
                    For Each c In columns
                        If c <> "Total" Then
                            Dim rowsB = catRows(c).Where(Function(x) x("pid") = pID AndAlso x("aid") = aID)
                            If rowsB.Count > 0 Then
                                html.Append("<td>" & reportCurrencyFormat(rowsB(0)("amount")) & "</td>")
                            Else
                                html.Append("<td>" & reportCurrencyFormat(0) & "</td>")
                            End If
                        Else
                            Dim amount = DS.Tables("Breakdown").Select("(catId=-1 or cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "') and pid = " & pID & " and aid = " & aID).Sum(Function(x) Val(x("amount").ToString))
                            html.Append("<td class='t-6'>" & reportCurrencyFormat(amount) & "</td>")
                        End If
                    Next
                    html.Append("</tr>")
                Next

                html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th class='t-6 bb-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & cat & "</th>")
                For Each c In columns
                    If c <> "Total" Then
                        html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalCat(c & cat)) & "</td>")
                    Else
                        html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalCat.Values.ToList.Sum) & "</td>")
                    End If
                Next
                html.Append("</tr>")

                rowCounter += 1
            Next

            html.Append("<tr><th class='bb-1 t-6'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & "</th>")
            For Each c In columns
                If c <> "Total" Then
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalsI(c)) & "</td>")
                Else
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalsI.Values.ToList.Sum) & "</td>")
                End If
            Next
            html.Append("</tr>")


            'EXPENSE
            html.Append("<tr class='no-h'><th class='pt30 t-6 bb-0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Expenses") & "</th><td class='bb-0' colspan='" & cCount & "'></td></tr>")
            For Each cat In vendors
                Dim R = DS.Tables(1).Select("cat = '" & cat.Replace("'", "''") & "'")(0)

                Dim catText As String
                Dim dataID As String = ""
                If R("pid") > 0 AndAlso R("aid") > 0 Then
                    catText = "<a data-aid='" & R("aid") & "' data-pid='" & R("pid") & "'>" & cat & "</a>"
                ElseIf R("aid") > 0 Then
                    catText = "<a data-aid='" & R("aid") & "'>" & cat & "</a>"
                ElseIf R("pid") > 0 Then
                    catText = "<a data-pid='" & R("pid") & "'>" & cat & "</a>"
                Else
                    catText = R("cat")
                    dataID = "data-id='" & rowCounter & "' onclick=""tableCollapseRow(this,'" & rowCounter & "')"""
                End If

                totalCat = New Dictionary(Of String, Decimal)
                catRows = New Dictionary(Of String, List(Of DataRow))
                html.Append("<tr " & dataID & "><th>" & catText & "</th>")
                For Each c In columns
                    If c <> "Total" Then
                        Dim rows = DS.Tables(1).Select("cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "' and y = " & Split(c, "-")(0) & " and m = " & Split(c, "-")(1))
                        Dim value As Decimal = 0
                        If rows.Count > 0 Then
                            value = rows(0)("amount")
                        End If

                        If R("pid") > 0 AndAlso R("aid") > 0 Then
                            catText = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "' data-pid='" & R("pid") & "' data-from='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1) & "' data-to='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1).AddMonths(1).AddDays(-1) & "'>" & reportCurrencyFormat(value) & "</a>"
                        ElseIf R("aid") > 0 Then
                            catText = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "' data-from='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1) & "' data-to='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1).AddMonths(1).AddDays(-1) & "'>" & reportCurrencyFormat(value) & "</a>"
                        ElseIf R("pid") > 0 Then
                            catText = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-pid='" & R("pid") & "' data-from='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1) & "' data-to='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1).AddMonths(1).AddDays(-1) & "'>" & reportCurrencyFormat(value) & "</a>"
                        Else
                            catText = reportCurrencyFormat(value)
                        End If

                        html.Append("<td>" & catText & "</a></td>")
                        If totalsE.ContainsKey(c) Then
                            totalsE(c) += value
                        Else
                            totalsE(c) = value
                        End If
                        If totalCat.ContainsKey(c & cat) Then
                            totalCat(c & cat) += value
                        Else
                            totalCat(c & cat) = value
                        End If

                        If cat = "uncategorized" Then
                            catRows.Add(c, DS.Tables("Breakdown").Select("catId = -2 and y = " & Split(c, "-")(0) & " and m = " & Split(c, "-")(1)).ToList)
                        Else
                            catRows.Add(c, DS.Tables("Breakdown").Select("cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "' and y = " & Split(c, "-")(0) & " and m = " & Split(c, "-")(1)).ToList)
                        End If
                    Else
                        html.Append("<td class='t-6'>" & reportCurrencyFormat(totalCat.Values.ToList.Sum) & "</td>")
                    End If
                Next
                html.Append("</tr>")

                'expand inner categories
                Dim tempLists As New List(Of DataRow)
                For Each item In catRows.Values
                    tempLists.AddRange(item)
                Next
                Dim vendorList = tempLists.Select(Function(x) x("pid").ToString & "||" & x("pname").ToString & "||" & x("aid").ToString & "||" & x("aname").ToString).Distinct.ToList
                vendorList.Sort()

                For Each vRaw In vendorList
                    Dim parts = Split(vRaw, "||")
                    Dim pID = parts(0)
                    Dim pName = parts(1)
                    Dim aID = parts(2)
                    Dim aName = parts(3)

                    html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th><a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgname t-4' data-pid='" & pID & "'>" & pName & "</a> <a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgsubname t-4' data-aid='" & aID & "'>" & aName & "</a></th>")
                    For Each c In columns
                        If c <> "Total" Then
                            Dim rowsB = catRows(c).Where(Function(x) x("pid") = pID AndAlso x("aid") = aID)

                            If rowsB.Count > 0 Then
                                html.Append("<td>" & reportCurrencyFormat(rowsB(0)("amount")) & "</td>")
                            Else
                                html.Append("<td>" & reportCurrencyFormat(0) & "</td>")
                            End If
                        Else
                            Dim amount = DS.Tables("Breakdown").Select("(catId=-1 or cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "') and pid = " & pID & " and aid = " & aID).Sum(Function(x) Val(x("amount").ToString))
                            html.Append("<td>" & reportCurrencyFormat(amount) & "</td>")
                        End If
                    Next
                    html.Append("</tr>")
                Next

                html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th class='t-6 bb-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & cat & "</th>")
                For Each c In columns
                    If c <> "Total" Then
                        html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalCat(c & cat)) & "</td>")
                    Else
                        html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalCat.Values.ToList.Sum) & "</td>")
                    End If
                Next
                html.Append("</tr>")

                rowCounter += 1

            Next

            html.Append("<tr><th class='bb-1'>Total Expense</th>")
            For Each c In columns
                If c <> "Total" Then
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalsE(c)) & "</td>")
                Else
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalsE.Values.ToList.Sum) & "</td>")
                End If
            Next
            html.Append("</tr>")


            html.Append("<tr><th class='bb-1'>NET</th>")
            For Each c In columns
                If c <> "Total" Then
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalsI(c) - totalsE(c)) & "</td>")
                Else
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalsI.Values.ToList.Sum - totalsE.Values.ToList.Sum) & "</td>")
                End If
            Next
            html.Append("</tr>")

            html.Append("</tbody>")
            html.Append("</table>")
        Else
            Dim totalCat As New Dictionary(Of String, Decimal)
            Dim rowCounter As Integer = 1
            html.Append("<div class='grid_regular db-i fl cb w100 borderRadius shadow-normal mb-5'>")

            html.Append("<table class='trans_fin styled modv3 nostrip collapsible no-h noAction tlf'>")

            html.Append("<tr class='no-h'><th class='t-6 bb-0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Incomes") & "</th></tr>")

            For Each R As DataRow In DS.Tables(0).Rows
                Dim dataID As String = ""
                Dim rowsB = DS.Tables("Breakdown").Select("catID=" & R("catID"))

                If rowsB.Count > 0 Then
                    dataID = "data-id='" & rowCounter & "' onclick=""tableCollapseRow(this,'" & rowCounter & "')"""
                End If

                html.Append("<tr " & dataID & "><th>" & R("cat") & "</th><td class='text-left'>" & reportCurrencyFormat(R("amount")) & "</tr>")

                If totalCat.ContainsKey(R("cat")) Then
                    totalCat(R("cat")) += R("amount")
                Else
                    totalCat(R("cat")) = R("amount")
                End If

                If rowsB.Count > 0 Then
                    For Each r2 In rowsB
                        html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th><a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgname t-4' data-pid='" & r2("pid") & "'>" & r2("pname") & "</a> <a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgsubname t-4' data-aid='" & r2("aid") & "'>" & r2("aname") & "</a></th><td class='text-left'>" & reportCurrencyFormat(r2("amount")) & "</tr>")
                    Next

                    html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th class='t-6 bb-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & R("cat") & "</th>")
                    html.Append("<td class='t-6 text-left bb-1'>" & reportCurrencyFormat(totalCat(R("cat"))) & "</td>")
                    html.Append("</tr>")
                End If
                rowCounter += 1
            Next
            Dim totalIncome As Decimal = totalCat.Values.Sum()

            html.Append("<tr><th class='bb-1 t-6'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total Income") & "</th><td class='bb-1 text-left'>" & reportCurrencyFormat(totalIncome) & "</td></tr>")

            html.Append("<tr class='no-h'><th class='pt30 t-6 bb-0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Expenses") & "</th></tr>")
            totalCat = New Dictionary(Of String, Decimal)
            For Each R As DataRow In DS.Tables(1).Rows
                Dim rowsB As DataRow() = Nothing
                Dim cat As String = ""
                Dim amount As String = ""
                Dim dataID As String = ""

                If R("pid") > 0 AndAlso R("aid") > 0 Then
                    cat = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "' data-pid='" & R("pid") & "'>" & R("cat") & "</a>"
                    amount = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "' data-pid='" & R("pid") & "'>" & reportCurrencyFormat(R("amount")) & "</a>"
                ElseIf R("aid") > 0 Then
                    cat = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "'>" & R("cat") & "</a>"
                    amount = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "'>" & reportCurrencyFormat(R("amount")) & "</a>"
                ElseIf R("pid") > 0 Then
                    cat = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-pid='" & R("pid") & "'>" & R("cat") & "</a>"
                    amount = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-pid='" & R("pid") & "'>" & reportCurrencyFormat(R("amount")) & "</a>"
                Else
                    cat = R("cat")
                    rowsB = DS.Tables("Breakdown").Select("catID=" & R("catID"))
                    amount = reportCurrencyFormat(R("amount"))
                    dataID = "data-id='" & rowCounter & "' onclick=""tableCollapseRow(this,'" & rowCounter & "')"""
                End If

                If totalCat.ContainsKey(R("cat")) Then
                    totalCat(R("cat")) += R("amount")
                Else
                    totalCat(R("cat")) = R("amount")
                End If

                html.Append("<tr " & dataID & "><th>" & cat & "</th><td class='text-left'>" & amount & "</td></tr>")

                If rowsB IsNot Nothing AndAlso rowsB.Count > 0 Then
                    For Each r2 In rowsB
                        html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th><a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgname t-4' data-pid='" & R("pid") & "'>" & r2("pname") & "</a> <a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgsubname t-4' data-aid='" & R("aid") & "'>" & r2("aname") & "</a></th><td class='text-left'><a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-pid='" & R("pid") & "'>" & reportCurrencyFormat(r2("amount")) & "</a></td></tr>")
                    Next

                    html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th class='t-6 bb-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & R("cat") & "</th>")
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalCat(R("cat"))) & "</td>")
                    html.Append("</tr>")
                End If

                rowCounter += 1
            Next
            Dim totalExpense As Decimal = totalCat.Values.Sum

            html.Append("<tr><th class='bb-1 t-6'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total Expense") & "</th><td class='bb-1 text-left'>" & reportCurrencyFormat(totalExpense) & "</td></tr>")

            html.Append("<tr><th class='bb-1 t-6'>" & LabelMgr.GetText(LabelMgr.eType.Label, "NET Profit") & "</th><td class='bb-1 text-left'>" & reportCurrencyFormat(totalIncome - totalExpense) & "</td></tr>")
            html.Append("</table>")
            html.Append("</div>") 'end stickytable_wrp
            html.Append("</div>") 'end grid_regular
        End If


        Return html.ToString
    End Function

    Private Shared Function Search() As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim html As New StringBuilder
        Dim totalMoney As Decimal
        Dim totalMoney2 As Decimal
        Dim totalTransactions As Integer
        Dim pendingRefund As Decimal

        Try
            pendingRefund = SessionBasket.PendingRefunds.FirstOrDefault(Function(x) x.Key = SessionBasket.CurrentVisitor.ActiveCustomer.RefundWallet).Value
        Catch
        End Try


        Select Case ReqParams("type")
            Case 3
                html.AppendLine("<div class='trans_db_floatHdr borderRadius d-none'>
                    <span id='dbCkhCntr' class='fl cl fs120 mt-2'></span>
                    <a href='javascript:void(0)' onclick='dbListApprove(""list"",1)' class='dbApproveList btn btn-primary wire round white t-6 fr cr'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Approve Selected") & "</a>
                    <a href='javascript:void(0)' onclick='dbListApprove(""list"",2)' class='dbApproveList btn btn-primary wire round white t-6 fr cr'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Skip Selected") & "</a>
                </div>")
        End Select
        html.AppendLine("<div class='trans_resultsHead'>")
        html.Append("<div class='trans_resLine left'><span><span class='muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transactions") & "</span><span class='trans_res_value'>~totalTransactions~</span></span></div>")
        Select Case ReqParams("type")
            Case 1 'schedule 
                html.Append("<div class='trans_resLine left'><span><span class='muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & "</span><span class='trans_res_value'>~totalMoney~</span></span></div>")
            Case 2 'transactions
                html.Append("<div class='trans_resLine left'><span><span class='muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Credits") & "</span><span class='trans_res_value'>~totalCredits~</span></span></div><div class='trans_resLine left'><span><span class='muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Debits") & "</span><span class='trans_res_value'>~totalDebits~</span></span><span></div>")
                html.Append("<div class='trans_resLine left'><span><span class='muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pending Refund") & "</span><span class='trans_res_value'>" & FormatCurrency(pendingRefund) & "</span></span></div>")
        End Select
        html.Append("<div class='trans_resLine right'><a href=""javascript:void(download('" & ReqParams("type") & "'))"" class='btn btn-default downloadCSV'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Download") & "</a></div>")
        html.AppendLine("</div>")

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Select Case ReqParams("type")
            Case 1 'schedule
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                If ReqParams(FindKey("txtScheduleFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", ReqParams(FindKey("txtScheduleFromDate"))))
                If ReqParams(FindKey("txtScheduleToDate")) <> "" Then params.Add(New SqlParameter("@toDt", ReqParams(FindKey("txtScheduleToDate"))))
                If ReqParams(FindKey("choScheduleProfile")) <> "" Then params.Add(New SqlParameter("@profileID", ReqParams(FindKey("choScheduleProfile"))))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetSchedules", params.ToArray)

                html.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Receipient") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Next Payment") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Coin") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Payment") & "</th>" &
                    "            <th Class=""action""></th>" &
                    "        </thead>" &
                    "        <tbody>")


                For Each R As DataRow In DT.Rows
                    Dim Profile As DataRow = SessionBasket.Profiles.Select("id=" & R("destinationProfileID").ToString)(0)
                    Dim receipient As String
                    If Profile("description").ToString <> "" Then
                        receipient = Profile("name") & "<br/><span class='muted smaller'>" & Left(Profile("description").ToString & "</span>", 20)
                    Else
                        receipient = Profile("name")
                    End If
                    html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                    "                <td>" & receipient & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = R("Type").ToString).Value & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & R("nextTransaction") & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell nowrap"">" & R("amount") & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & R("coinCode") & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & R("lastTransaction") & "</td>" &
                    "                <td Class=""action"">" &
                    "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                            <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                                <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                                <a href=""javascript:void(0)"" class='gs_cm_item text-danger' data-name='" & Profile("name") & "' onclick=""gridRowRemove(this, " & R("id") & ")"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>
                                            </div>
                                         </div>" &
                    "                </td>" &
                    "           </tr>")

                    totalTransactions += 1
                    totalMoney += R("amount")
                Next

                html.Append(
                    "        </tbody>" &
                    "    </table>")

                Return "<div Class='grid_regular borderRadius shadow-normal'>" &
                html.ToString.Replace("~totalTransactions~", totalTransactions).Replace("~totalMoney~", FormatCurrency(totalMoney)) &
                "</div>"

            Case 2 'transactions
                Dim entryWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
                Dim targetWalletAddress As String = ReqParams("w")
                If targetWalletAddress = "" AndAlso ReqParams(FindKey("hWallet")) <> "" Then
                    targetWalletAddress = ReqParams(FindKey("hWallet"))
                End If
                If targetWalletAddress = "" Then targetWalletAddress = entryWallet
                Dim targetWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.Accounts.FirstOrDefault(Function(x) String.Compare(x.Address, targetWalletAddress) = 0)
                Dim appGroupID = SessionBasket.Apps.Select("id = " & targetWallet.AppID)(0)("groupID")

                Dim U As UserPermission = SessionBasket.CurrentVisitor.ActiveCustomer.Permission
                Dim transactionID As String = ReqParams(FindKey("txtID"))

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@type", If(ReqParams(FindKey("cboType")) <> "", ReqParams(FindKey("cboType")), -1)))
                params.Add(New SqlParameter("@walletAddress", targetWalletAddress))
                If ReqParams(FindKey("txtFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", ReqParams(FindKey("txtFromDate"))))
                If ReqParams(FindKey("txtToDate")) <> "" Then params.Add(New SqlParameter("@toDt", ReqParams(FindKey("txtToDate"))))
                If ReqParams(FindKey("cboProfile")) <> "" Then params.Add(New SqlParameter("@profileID", ReqParams(FindKey("cboProfile"))))
                If ReqParams(FindKey("cboStatus")) <> "" Then params.Add(New SqlParameter("@status", ReqParams(FindKey("cboStatus"))))
                If ReqParams(FindKey("cboInvoice")) <> "" Then params.Add(New SqlParameter("@invoice", ReqParams(FindKey("cboInvoice"))))
                If ReqParams(FindKey("txtID")) <> "" Then params.Add(New SqlParameter("@id", transactionID))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)

                If DT.Rows.Count = 0 Then
                    html.Append(
                        "    <Table Class=""cell-valignMiddle"">
                                <thead>
                                <tbody>
                                    <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "No records were found") & "</th>
                                </tbody>
                            </table>")
                Else
                    '"            <th Class=""text-center d-none d-lg-table-cell"">Fees</th>" &
                    html.Append(
                        "    <Table id='transactionsView' Class=""cell-valignMiddle"">" &
                        "        <thead>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Date") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Invoice") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "PO") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Status") & "</th>" &
                        "            <th Class=""text-center"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Sent") & "</th>" &
                        "            <th Class=""text-center"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Received") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Coin") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Balance") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Note") & "</th>" &
                        "            <th Class=""action""></th>" &
                        "        </thead>" &
                        "        <tbody>")


                    For Each R As DataRow In DT.Rows
                        Dim status As String

                        Dim confirmStatus As eTransactionStatus = Common.ConvertInteger(R("confirmStatus"))
                        Dim type As eTransactionType = R("type")
                        Dim typeName As String = type.ToString

                        If type = 9 AndAlso transactionID = "" AndAlso Val(R("fromAmountFiat").ToString) = 0 Then
                            'floating wallet archive transaction
                            Continue For
                        End If

                        Dim inputNeeded As Boolean = False
                        Dim inputResetNeeded As Boolean = False
                        Dim cancelAllowed As Boolean = False


                        If confirmStatus <> eTransactionStatus.Cancelled Then 'not cancelled
                            inputNeeded = R("profileType") = 4 AndAlso Val(R("exchangePauseReason").ToString) <> 0 AndAlso R("withdrawInvoiceID").ToString = ""
                            inputResetNeeded = R("profileType") = 4 AndAlso Val(R("exchangePauseReason").ToString) <> 0 AndAlso R("withdrawInvoiceID").ToString <> "" AndAlso R("lastError").ToString <> ""
                        End If
                        Select Case confirmStatus
                            Case eTransactionStatus.Complete, eTransactionStatus.Cancelled
                                cancelAllowed = False
                            Case Else
                                cancelAllowed = Common.ConvertInteger(R("cancelBy")) = 0 AndAlso SessionBasket.publicTransactionTypeIDs.Contains(Val(R("Type"))) AndAlso Common.ConvertInteger(R("reserveCount")) = 0
                        End Select

                        If CDate(R("createDate")) > Now Then
                            inputNeeded = False
                        ElseIf confirmStatus = eTransactionStatus.AdminConfirmation Then
                            inputNeeded = False
                        End If

                        status = SessionBasket.ProcessingState(R, True, cancelAllowed AndAlso Not inputNeeded AndAlso Not inputResetNeeded)

                        If inputNeeded OrElse inputResetNeeded Then
                            status &= "<div><a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & "," & Common.ConvertInteger(R("exchangeTicketID")) & ")'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Invoice") & " <svg class='icon-files'><use xlink:href='/ui/src/content/icons/icons.svg#icon-cross-mark'></use></svg></a></div>"
                        End If
                        If inputResetNeeded Then
                            status &= "<div><a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusReset(" & R("id") & ")'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Reset Invoice") & " <svg class='icon-files'><use xlink:href='/ui/src/content/icons/icons.svg#icon-ccw'></use></svg></a></div>"
                        End If
                        If R("lastError").ToString <> "" Then
                            status &= "<span class='gridErrorSymb' data-tooltip='" & Left(R("lastError").ToString, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
                        ElseIf R("detailError").ToString <> "" Then
                            status &= "<span class='gridErrorSymb' data-tooltip='" & Left(R("detailError").ToString, 200) & "'><svg class='icon-exclamation-triangle text-warning'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
                        End If


                        If confirmStatus = eTransactionStatus.Complete Then 'complete
                            If R("publicInvoiceStatus").ToString = "error" OrElse R("salesInvoiceStatus").ToString = "error" OrElse R("privateInvoiceStatus").ToString = "error" Then
                                status &= "<span class='gridErrorSymb' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Label, "QBO Sync Error") & "'><svg class='icon-exclamation-triangle'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
                            ElseIf R("withdrawBankName").ToString <> "" AndAlso R("type") <> 8 Then
                                status &= "<span class='btn btn-default btn-xxxs round' data-tooltip='" & R("withdrawBankName").ToString & "'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Details") & " <span class='icon-exclamation-triangle' style='height: 13px;width: 13px;top: 1px;position: relative;'><svg class='icon-exclamation-triangle' style='height:13px;width: 13px;' ><use xlink:href='/ui/src/content/icons/icons.svg#icon-checkmark-round'></use></svg></span> </span>"
                            ElseIf R("profileType") = 4 Then 'wallet / bitpay
                                If R("exchangeData").ToString <> "" Then
                                    status &= "<a href='javascript:void(0)' class='copyClipSmall mb-1 btn btn-default btn-xxxs round' style='display: inline-block;' onclick='copyTextToClipboard(this,""" & R("exchangeData").ToString & """)'><svg class='icon-files'><use xlink:href='/ui/src/content/icons/icons.svg#icon-files'></use></svg>" & LabelMgr.GetText(LabelMgr.eType.Label, "Card To Clipoard") & "</a>"
                                End If
                            End If
                        End If

                        Dim ExchangeID As ExchangeService.Exchange = Common.ConvertInteger(R("withdrawExchangeID"))
                        Dim openSendWyre As String = ""

                        If inputNeeded = False AndAlso Val(R("timeToComplete").ToString) > 0 Then
                            Select Case confirmStatus
                                Case eTransactionStatus.Complete, eTransactionStatus.Cancelled
                                Case Else
                                    Dim cancelling As Boolean = Common.ConvertInteger(R("cancelBy")) > 0

                                    If Val(R("exchangeState").ToString) = GlobalStaffingCrypto.ExchangeTaskState.WithdrawalToBankCreated Then
                                        Dim span As New TimeSpan(Now.Ticks)
                                        span = span.Subtract(New TimeSpan(CDate(R("createDate")).Ticks))
                                        If span.TotalDays >= 1 Then
                                            status &= "<br/>" & LabelMgr.GetText(LabelMgr.eType.Label, "Started") & ":" & Math.Floor(span.TotalDays) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "days") & " " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "hr") & " " & LabelMgr.GetText(LabelMgr.eType.Label, "ago")
                                        ElseIf span.TotalHours >= 1 Then
                                            status &= "<br/>" & LabelMgr.GetText(LabelMgr.eType.Label, "Started") & ":" & Math.Floor(span.TotalHours) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "hr") & " " & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "min") & " " & LabelMgr.GetText(LabelMgr.eType.Label, "ago")
                                        ElseIf span.TotalMinutes >= 0 Then
                                            status &= "<br/>" & LabelMgr.GetText(LabelMgr.eType.Label, "Started") & ":" & Math.Floor(span.TotalMinutes) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "min")
                                        Else
                                            status &= "<br/>" & LabelMgr.GetText(LabelMgr.eType.Label, "Just started")
                                        End If
                                    ElseIf Not cancelling Then
                                        Dim span As New TimeSpan(CLng(R("timeToComplete").ToString))
                                        Dim d As DateTime = CDate(R("createDate")).Add(span)
                                        span = d.Subtract(Now)
                                        If span.TotalDays >= 1 Then
                                            status &= "<span Class='t_status_eta muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "ETA") & ":" & Math.Floor(span.TotalDays) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "days") & " " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "hr") & "</span>"
                                        ElseIf span.TotalHours >= 1 Then
                                            status &= "<span class='t_status_eta muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "ETA") & ":" & Math.Floor(span.TotalHours) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "hr") & " " & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "min") & "</span>"
                                        ElseIf span.TotalMinutes >= 0 Then
                                            status &= "<span class='t_status_eta muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "ETA") & ":" & Math.Floor(span.TotalMinutes) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "min") & "</span>"
                                        Else
                                            status &= "<span class='t_status_eta muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "ETA") & ": " & LabelMgr.GetText(LabelMgr.eType.Label, "EXPIRED") & "</span>"
                                        End If
                                    End If

                                    If (ExchangeID = ExchangeService.Exchange.SendWyre) Then
                                        openSendWyre = R("exchangeTicketID").ToString
                                    End If
                            End Select
                        End If

                        If type <> eTransactionType.Transfer AndAlso R("toWallet").ToString <> "" AndAlso R("toWallet").ToString.StartsWith("card:") = False AndAlso R("toWallet").ToString.StartsWith("DebitCard:") = False Then
                            typeName &= "<br/>( " & Right(R("toWallet"), 4) & " )"
                        End If

                        Dim agreement As String = ""
                        If R("agreement").ToString <> "" Then
                            agreement = "<br/><span class='muted smaller'>" & R("agreement").ToString & "</span>"
                        End If

                        '"                <td Class=""d-none d-lg-table-cell nowrap"">T: " & FormatCurrency(Val(R("networkFee").ToString)) & "<br/>E: " & FormatCurrency(Math.Floor(Val(R("exchangeFee").ToString) / 100 * Val(R("subTotal").ToString) * 100) / 100) & "</td>" &
                        Dim transactionDetails As String = ""
                        If R("txID").ToString <> "" Then
                            If R("txID").ToString.StartsWith("Internal transfer") Then
                                transactionDetails = "javascript:void(alert('Internal Reserve Transaction. No details available'))"
                            Else
                                transactionDetails = If(R("toCoinCode").ToString = "BTC", "https://www.blockchain.com/btc/tx/", "https://etherscan.io/tx/") & R("txID").ToString & """ target=""_blank"
                            End If
                        End If

                        Dim HasPublicInvoice As Boolean = SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice
                        Dim dataID As String = If(confirmStatus <> eTransactionStatus.Complete AndAlso confirmStatus <> eTransactionStatus.Cancelled, "data-id='" & R("id") & "'", "")
                        html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"" " & dataID & ">" &
                        "                <td>" & CDate(R("createDate")).ToShortDateString & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & typeName & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & R("invoice").ToString & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & R("PO").ToString & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & R("name").ToString & If(R("description").ToString <> "", "<br/><span class='muted smaller'>" & R("description").ToString & "</span>", "") & agreement & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell t_status"">" & status & "</td>" &
                        "                <td Class=""text-center nowrap"">" & FormatCurrency(Val(R("fromAmountFiat").ToString)) & "</td>" &
                        "                <td Class=""text-center nowrap"">" & FormatCurrency(Val(R("subTotal").ToString)) & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell nowrap"">" & Math.Floor(Val(R("toAmount").ToString) * 10000) / 10000 & " " & R("toCoinCode").ToString & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell tdTransBalance"">" & FormatCurrency(Val(R("runningBalance").ToString)) & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell tdTransNote"">" & R("notes").ToString & "</td>" &
                        "                <td Class=""action"">" &
                        "                    <div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)'>
                                            <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                                <span class='gs_cm_title'>ID: " & R("id") & "</span>
                                                <a href = ""javascript:void(0)"" class='gs_cm_item' onclick='editNote(""" & R("notes").ToString.Replace("'", "\'").Replace("""", "\""") & """, " & R("ID") & ", this)'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit Note") & "</a>" &
                        If(U.AllowInvoices, "<hr/><a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""showInvoice(1," & Val(R("externalPrivateInvoiceID").ToString) & "," & R("fromAmountFiat") & ", " & R("ID") & ", this)"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Receipt") & If(HasPublicInvoice, " (" & LabelMgr.GetText(LabelMgr.eType.Label, "private") & ")", "") & "</a>", "") &
                        If(U.AllowInvoices AndAlso HasPublicInvoice, "<a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""showInvoice(2," & Val(R("externalPublicInvoiceID").ToString) & "," & R("fromAmountFiat") & ", " & R("ID") & ", this)"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Receipt") & If(HasPublicInvoice, " (" & LabelMgr.GetText(LabelMgr.eType.Label, "public") & ")", "") & "</a>", "") &
                        If(U.AllowInvoices AndAlso HasPublicInvoice, "<a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""showInvoice(3," & Val(R("externalSalesInvoiceID").ToString) & "," & R("fromAmountFiat") & ", " & R("ID") & ", this)"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Sales Invoice") & "</a>", "") &
                        If(U.AllowInternalInvoices, "<a href = ""javascript:void(0)"" class='gs_cm_item' onclick=""showInvoice(4," & Val(R("internalInvoiceID").ToString) & "," & R("fromAmountFiat") & ", " & R("ID") & ", this)"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Internal Invoice") & "</a>", "") &
                        "                            <hr/>" &
                        "<a class='gs_cm_item' href = """ & transactionDetails & """>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transaction Details") & "</a>" &
                        "                            <a class='gs_cm_item' href = '" & If(R("fromCoinCode").ToString = "BTC", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & R("fromWallet") & "' target='_blank'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Source Wallet") & "</a>" &
                        If((R("toCoinCode").ToString = "BTC" OrElse R("toCoinCode").ToString = "ETH") AndAlso R("toWallet").ToString.StartsWith("card:") = False AndAlso R("toWallet").ToString.StartsWith("DebitCard:") = False AndAlso R("toWallet").ToString.StartsWith("accID:") = False, " <a class='gs_cm_item' href = '" & If(R("toCoinCode").ToString.ToLower = "btc", "https://www.blockchain.com/btc/address/", "https://etherscan.io/address/") & R("toWallet") & "' target='_blank'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Destination Wallet") & "</a>", "") &
                        If(openSendWyre <> "", "     <a class='gs_cm_item' href = ""javascript:void(0)"" onclick='transferStatus(""" & openSendWyre & """, " & R("ID") & ", this)'>SendWyre " & LabelMgr.GetText(LabelMgr.eType.Label, "Status") & "</a>", "") &
                        "                            <hr/>" &
                        If(R("exchangeTicketID").ToString <> "", "<a class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Exchange ID") & ": " & R("exchangeTicketID") & "</a>", "") &
                        If(R("createByName").ToString <> "", "<a class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Created by") & ": " & R("createByName").ToString & "</a>", "") &
                        "                       </div>
                                         </div>" &
                        "                </td>" &
                        "           </tr>")

                        If R("confirmStatus") = eTransactionStatus.Complete Then
                            totalTransactions += 1
                            If Val(R("toGroupID").ToString) = appGroupID Then
                                totalMoney += If(R.IsNull("toAmountFiat"), 0D, R("toAmountFiat"))
                            Else
                                totalMoney2 += If(R.IsNull("fromAmountFiat"), 0D, R("fromAmountFiat"))
                            End If
                        End If
                    Next

                    html.Append(
                          "        </tbody>" &
                          "    </table>")
                End If



                Return "<div Class='grid_regular borderRadius shadow-normal'>" &
                html.ToString.Replace("~totalTransactions~", totalTransactions).Replace("~totalCredits~", FormatCurrency(totalMoney)).Replace("~totalDebits~", FormatCurrency(totalMoney2)) &
                "</div>"

            Case 3
                Dim params As New List(Of SqlParameter)
                Dim status As InvoiceBase.eApproveStatus = ReqParams(FindKey("cboQBStatus"))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@approveStatus", status))

                Dim DS As DataSet = InvoiceBase.LoadData(CN, SessionBasket.CurrentVisitor.ActiveCustomer.ID, 0, status).GetAwaiter.GetResult
                totalTransactions = 0

                If DS Is Nothing Then
                    html.Append(
                        "    <Table Class=""cell-valignMiddle"">
                                <thead>
                                <tbody>
                                    <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "No records were found") & "</th>
                                </tbody>
                            </table>")
                Else
                    html.Append(
                        "    <Table id='transactionsView' Class=""cell-valignMiddle"">" &
                        "        <thead>" &
                        If(status = InvoiceBase.eApproveStatus.Pending, "<th></th>", "") &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Date") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Description") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & "</th>" &
                        "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Vendor") & "</th>" &
                        "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Category") & "</th>" &
                        "            <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Synced") & "</th>" &
                        "            <th Class=""text-center"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</th>" &
                        If(status = InvoiceBase.eApproveStatus.Pending, "<th Class=""action""></th>", "") &
                        "        </thead>" &
                        "        <tbody>")

                    Dim vendors As New Dictionary(Of Integer, List(Of DataItem))
                    Dim categories As New Dictionary(Of Integer, List(Of DataItem))

                    For Each R As DataRow In DS.Tables("Order").Select("", "id desc")
                        Dim rows As DataRow() = R.GetChildRows("Items")
                        Dim addressR As DataRow = R.GetParentRow("Addresses")
                        Dim description As String = Join(rows.Select(Function(x) x("description").ToString).ToArray, ", ")

                        Dim vendor As String
                        Dim category As String

                        Try
                            Dim qbVendor As List(Of DataItem) = Nothing
                            If vendors.ContainsKey(addressR("type")) = False Then
                                qbVendor = SessionBasket.QBvendors(addressR("type"))
                                vendors.Add(addressR("type"), qbVendor)
                            Else
                                qbVendor = vendors(addressR("type"))
                            End If
                            vendor = qbVendor.FirstOrDefault(Function(x) x.ID = addressR("accountingVendor"))?.Value
                            If vendor Is Nothing Then vendor = "missing"
                        Catch ex As Exception
                            vendor = "missing"
                            If vendors.ContainsKey(addressR("type")) = False Then
                                vendors.Add(addressR("type"), Nothing)
                            End If
                        End Try
                        Try
                            Dim qbCategory As List(Of DataItem) = Nothing
                            If categories.ContainsKey(addressR("type")) = False Then
                                qbCategory = SessionBasket.QBcategories(addressR("type"))
                                categories.Add(addressR("type"), qbCategory)
                            Else
                                qbCategory = categories(addressR("type"))
                            End If
                            category = qbCategory.FirstOrDefault(Function(x) x.ID = addressR("accountingCategory"))?.Value
                            If category Is Nothing Then category = "missing"
                        Catch ex As Exception
                            category = "missing"
                            If categories.ContainsKey(addressR("type")) = False Then
                                categories.Add(addressR("type"), Nothing)
                            End If
                        End Try

                        Dim total As Decimal = R.GetChildRows("Items").Sum(Function(x) CDec(x("amount")))
                        total += R("Tax") + R("Shipping") - R("Discount")
                        total += Math.Floor((R("ExchangeFee") / 100D * total) * 100D) / 100D + R("NetworkFee")


                        html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                        If(status = InvoiceBase.eApproveStatus.Pending, "<td class='tdchkbx'><input type='checkbox' class='trans_db_check' onclick='trackDBCheckbox(this)' name='qbCheck' id='qbCheck' value='" & R("id") & "'/></td>", "") &
                        "                <td>" & CDate(R("invoiceDate")).ToShortDateString & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & CType(R("transactionType"), eTransactionType).ToString & "</td>" &
                        "                <td Class=""d-none d-lg-table-cell"">" & description & "</td>" &
                        "                <td Class=""d-none d-lg-table-cell nowrap""><a href='javascript:void(editRecipient(" & addressR("id") & "))'>" & addressR("name") & "</a></td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & vendor & "</td>" &
                        "                <td Class=""d-none d-lg-table-cell"">" & category & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & If(R("accountingSyncDate").ToString <> "", CDate(R("accountingSyncDate")).ToShortDateString, "") & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & FormatCurrency(total) & "</td>" &
                        If(status = InvoiceBase.eApproveStatus.Pending, "<td Class=""action""><a href='javascript:void(approveSync(" & R("id") & ")' class='btn btn-xs btn-primary'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Approve") & "</a></td>", "") &
                        "           </tr>")
                    Next
                    html.Append(
                            "        </tbody>" &
                            "    </table>")

                    totalTransactions = DS.Tables("Order").Rows.Count
                End If

                Return "<div Class='grid_regular borderRadius shadow-normal p-r'>" &
                    html.ToString.Replace("~totalTransactions~", totalTransactions) &
                    "</div>"

            Case Else
                Return ""
        End Select
    End Function
    Private Shared Function DebitCardTransaction(account As Account) As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim fromDate As DateTime
        Dim toDate As DateTime
        If DateTime.TryParse(ReqParams(FindKey("txtFromDate")), fromDate) = False Then
            fromDate = Today.AddMonths(-1)
        End If
        If DateTime.TryParse(ReqParams(FindKey("txtToDate")), toDate) = False Then
            toDate = Today
        End If

        Dim app As CustomerApp = SessionBasket.Apps.Select("id = " & account.AppID).Select(Function(x) New CustomerApp(x, SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, Val(x("proxyID").ToString), True)))(0)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim res As ExchangeService.GetTransactionHistoryResponse = ec.GetBitPayCardTransactionHistory(New ExchangeService.GetBitPayCardTransactionHistoryRequest _
                                                                With {.Id = app.cardExternalID,
                                                                        .RawData = app.apiKey,
                                                                        .StartDate = fromDate,
                                                                        .EndDate = toDate})

        Dim html As New StringBuilder

        If res.Data.TransactionList.Count = 0 Then
            html.Append(
                        "    <Table Class=""cell-valignMiddle shadow-normal"">
                                <thead>
                                <tbody>
                                    <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "No records were found") & "</th>
                                </tbody>
                            </table>")
        Else
            html.Append(
                    "    <Table Class=""cell-valignMiddle shadow-normal"">" &
                    "        <thead>" &
                    "            <th Class="""">Date</th>" &
                    "            <th Class=""text-center"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Status") & "</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Description") & "</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Marchant") & "</th>" &
                    "            <th Class="""">" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</th>" &
                    "        </thead>" &
                    "        <tbody>")

            Dim ignoreList As New List(Of ExchangeService.TransactionInfo1)

            For Each x As ExchangeService.TransactionInfo1 In res.Data.TransactionList
                If ignoreList.Contains(x) Then
                    Continue For
                ElseIf x.Type = "SE" Then
                    'ignore authorization void
                    ignoreList.AddRange(res.Data.TransactionList.Where(Function(z) z.Type = "BO" AndAlso x.Time = z.Time AndAlso x.Amount * -1 = z.Amount))
                    'ignore authoriaztion
                    ignoreList.AddRange(res.Data.TransactionList.Where(Function(z) z.Type = "AU" AndAlso x.Timestamp = z.Timestamp AndAlso x.Amount = z.Amount AndAlso x.Merchant.Name = z.Merchant.Name))
                End If

                Dim dt As DateTime
                If x.Timestamp < #1/1/2000# Then
                    If DateTime.TryParse(x.Time, dt) Then
                        dt = dt.AddHours(3)
                    End If
                Else
                    dt = x.Timestamp.DateTime.AddHours(3)
                End If

                Dim type As String = If(Val(x.Amount) < 0, LabelMgr.GetText(LabelMgr.eType.Label, "Debit"), LabelMgr.GetText(LabelMgr.eType.Label, "Credit"))
                Dim amount As String = FormatCurrency(Math.Abs(Val(x.Amount)))
                Dim status As String = x.Status
                If x.Amount > 0 Then
                    amount = "<span class='text-primary'>" & amount & "</span>"
                End If
                If status = "PENDING" Then
                    status = "<span class='muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pending") & "</span>"
                End If
                Dim desciption As String = x.Description(0)
                If x.Type = "DA" Then
                    desciption = LabelMgr.GetText(LabelMgr.eType.Label, "Decline")
                ElseIf x.Type = "SE" Then
                    desciption = LabelMgr.GetText(LabelMgr.eType.Label, "Settlement")
                End If
                html.Append("<tr Class=""gridRow " & If(x.Status = "PENDING", "pending", "") & """ onclick=""gridToggleRow(this)"">" &
                    "                <td>" & dt.ToShortDateString & "<span class='mdn'><br/>" & dt.ToShortTimeString & "</span></td>" &
                    "                <td Class=""text-center"">" & type & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & status & "</td>" &
                    "                <td Class=""d-none d-lg-table-cell"">" & desciption & "</td>" &
                    "                <td Class=""d-none d-lg-table-cell"">" & x.Merchant.Name & "<br/><span class='muted'>" & x.Merchant.City & " " & x.Merchant.State & "</span></td>" &
                    "                <td Class=""text-center nowrap"" style='font-weight:600'>" & amount & "</td>" &
                    "           </tr>")
            Next
            html.Append(
             "        </tbody>" &
             "    </table>")
        End If

        Return "<div Class='grid_regular w_recenttbl borderRadius'>" &
            html.ToString &
            "</div>"
    End Function
    Private Shared Function BankTransaction(account As Account) As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim fromDate As DateTime
        Dim toDate As DateTime
        If DateTime.TryParse(ReqParams(FindKey("txtFromDate")), fromDate) = False Then
            fromDate = Today.AddMonths(-1)
        End If
        If DateTime.TryParse(ReqParams(FindKey("txtToDate")), toDate) = False Then
            toDate = Today
        End If

        Dim app As CustomerApp = SessionBasket.Apps.Select("id = " & account.AppID).Select(Function(x) New CustomerApp(x, ""))(0)
        Dim Plaid As PlaidToken = SessionBasket.Plaids.Tables(0).Select("id = " & app.plaidID).Select(Function(x) New PlaidToken(x, Nothing))(0)

        Dim client As New PlaidApiClient.ApiClient(GlobalStaffing.PlaidTokenController.PlaidEnv, GlobalStaffing.PlaidTokenController.client_id, GlobalStaffing.PlaidTokenController.Secret, GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY)
        Dim res As PlaidApiClient.Models.ListTransactionsResponse = client.ListTransactions(Plaid.accessToken, fromDate, toDate)

        Dim html As New StringBuilder
        If res.Transactions.Count = 0 Then
            html.Append(
                        "    <Table Class=""cell-valignMiddle"">
                                <thead>
                                <tbody>
                                    <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "No records were found") & "</th>
                                </tbody>
                            </table>")
        Else
            html.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Date") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Type") & "</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Description") & "</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</th>" &
                    "        </thead>" &
                    "        <tbody>")

            For Each x As PlaidApiClient.Models.Transaction In res.Transactions
                Dim dt As DateTime = x.Date
                Dim type As String = If(Val(x.Amount) > 0, "Debit", "Credit")
                Dim amount As String = FormatCurrency(Math.Abs(Val(x.Amount)))
                If x.Amount < 0 Then
                    amount = "<span class='text-primary'>" & amount & "</span>"
                End If
                html.Append("<tr Class=""gridRow"">" &
                    "                <td>" & dt.ToShortDateString & "</td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell"">" & type & "</td>" &
                    "                <td Class=""d-none d-lg-table-cell"">" & x.Name & "<br/><span class='muted'>" & Join(x.Category.ToArray, " / ") & "</span></td>" &
                    "                <td Class=""text-center d-none d-lg-table-cell nowrap"">" & amount & "</td>" &
                    "           </tr>")
            Next

            html.Append(
         "        </tbody>" &
         "    </table>")
        End If

        Return "<div Class='grid_regular borderRadius shadow-normal'>" &
            html.ToString &
            "</div>"
    End Function

    Public Shared Function RenderInvoice(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim DS As DataSet = Invoice.LoadData(CN, SessionBasket.CurrentVisitor?.ActiveCustomer?.ID, ReqParams("id"), InvoiceBase.eApproveStatus.None).GetAwaiter().GetResult()

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        If DS IsNot Nothing Then
            Dim inv As New Invoice
            res.Content = New StringContent(inv.RenderPDF(DS.Tables(0).Rows(0), Web.HttpContext.Current.Request.PhysicalApplicationPath, False))
        Else
            res.Content = New StringContent("Invoice was not found.  ID: " & ReqParams("id"))
        End If
        Return res
    End Function

    Public Shared Function SaveNote(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ReqParams(FindKey("hTransactionID"))))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@notes", ReqParams(FindKey("hActionValue"))))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveInvoice(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim invoice As New Invoice
        Dim errors As New List(Of DataItem)

        Dim startTotal As Decimal = Val(ReqParams("hAmount"))
        Dim type As eInvoiceType = Val(ReqParams("hType"))
        Dim transactionID As Integer = Val(ReqParams("hTransaction"))

        Dim ID As Integer = type

        invoice.ID = ReqParams(FindKey("hInvoiceID" & ID))
        invoice.Memo = ReqParams(FindKey("txtMemo" & ID))
        invoice.ExchangeFee = ReqParams(FindKey("txtExchange" & ID))
        invoice.NetworkFee = ReqParams(FindKey("txtNetword" & ID))
        invoice.Discount = ReqParams(FindKey("txtDiscount" & ID))
        invoice.Shipping = ReqParams(FindKey("txtShipping" & ID))
        invoice.Tax = ReqParams(FindKey("txtTax" & ID))

        invoice.Items = New List(Of InvoiceItem)
        For i As Integer = 1 To ReqParams(FindKey("hrows" & ID))
            Dim newItem As New InvoiceItem
            newItem.Item = ReqParams(FindKey("txtItemName" & ID & "." & i))

            If newItem.Item = "" Then
                Continue For
            End If

            newItem.Price = ReqParams(FindKey("txtItemPrice" & ID & "." & i))
            newItem.Qty = ReqParams(FindKey("txtItemQty" & ID & "." & i))
            newItem.Description = ReqParams(FindKey("txtItemNote" & ID & "." & i))

            invoice.Items.Add(newItem)
        Next


        If startTotal = invoice.Total Then
            invoice.Save(CN, type, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return res
        Else
            errors.Add(New DataItem With {.ID = "txtItemPrice1.1", .Value = "Invoice Amount should equal Transfer Amount (" & FormatCurrency(startTotal) & ")"})

            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Public Shared Function InvoiceID(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        GlobalStaffingCrypto.Crypto.ResumeExchange(ReqParams("ticketID"), ReqParams("inputID")).GetAwaiter().GetResult()

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ReqParams("tID")))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@withdrawInvoiceID", ReqParams("inputID")))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@exchangePauseReason", 0))
        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function ResetInvoiceID(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ReqParams("tID")))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@withdrawInvoiceID", ""))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function CancelInvoiceID(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim ticketID As Integer = Val(ReqParams("ticketID"))
        Dim ID As Integer = Val(ReqParams("ID"))
        Dim params As New List(Of SqlParameter)
        Dim DT As DataTable

        If ticketID > 0 Then
            Try
                Dim ec As New ExchangeService.TokensExchangeServiceClient()
                ec.CancelTask(ticketID)

                params.Clear()
                params.Add(New SqlParameter("@id", ID))
                params.Add(New SqlParameter("@ticketID", ticketID))
                params.Add(New SqlParameter("@cancelBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveTransactionCancelBy", params.ToArray)
            Catch ex As Exception
                Throw New gsException("Transaction cannot be cancelled at this time")
            End Try
        ElseIf ticketID = -1 Then 'future payment schedule
            DB.ExecuteDT(CN, "spDeleteTransaction", New SqlParameter() {New SqlParameter("id", ID)})
            SessionBasket.Schedules = Nothing
        Else
            SessionBasket.TransactionCancelPending(ID) = True

            params.Clear()
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@ticketID", ticketID))
            params.Add(New SqlParameter("@cancelBy", SessionBasket.CurrentVisitor.User.ID))

            DT = DB.ExecuteDT(CN, "spSaveTransactionCancelBy", params.ToArray)
            If DT.Rows(0).Item("result") = 0 Then
                ticketID = DT.Rows(0).Item("exchangeTicketID")

                Try
                    Dim ec As New ExchangeService.TokensExchangeServiceClient()
                    ec.CancelTask(ticketID)

                    params.Clear()
                    params.Add(New SqlParameter("@id", ID))
                    params.Add(New SqlParameter("@ticketID", ticketID))
                    params.Add(New SqlParameter("@cancelBy", SessionBasket.CurrentVisitor.User.ID))

                    DT = DB.ExecuteDT(CN, "spSaveTransactionCancelBy", params.ToArray)
                Catch ex As Exception
                    Throw New gsException("Transaction cannot be cancelled at this time")
                End Try
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function MissingTransactions(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim entryWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
        Dim targetWalletAddress As String = ReqParams("w")
        If targetWalletAddress = "" AndAlso ReqParams(FindKey("hWallet")) <> "" Then
            targetWalletAddress = ReqParams(FindKey("hWallet"))
        End If
        If targetWalletAddress = "" Then targetWalletAddress = entryWallet


        Dim fromDt As DateTime = Now.AddMonths(-1)
        Dim toDt As DateTime = Now
        Dim html As New StringBuilder

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@fromDt", fromDt))
        params.Add(New SqlParameter("@toDt", toDt))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactionsForAudit", params.ToArray)

        Dim coins As New List(Of GlobalStaffingCrypto.CryptoCoin)
        coins.Add(SessionBasket.CurrentVisitor.ActiveCustomer.Coin)

        Dim Events As List(Of GlobalStaffingCrypto.TransferEvent) = Nothing
        Events = GlobalStaffingCrypto.Crypto.GetTransactionHistoryAsync(targetWalletAddress, coins, fromDt.Date, toDt.AddDays(1).Date).GetAwaiter().GetResult()


        html.Append(
                    "    <Table Class=""cell-valignMiddle dTable"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Date</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">Amount</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">To</th>" &
                    "            <th Class=""text-center d-none d-lg-table-cell"">TxID</th>" &
                    "            <th Class=""action"">Profile</th>" &
                    "        </thead>" &
                    "        <tbody>")

        Dim profiles As String = "<option value=''>Choose Profile To Import</option>" &
            Join(SessionBasket.Profiles.Select("active=1").Select(Function(x)
                                                                      Dim desc As String = Left(x("description").ToString, 25)
                                                                      If desc = "" Then
                                                                          desc = SessionBasket.ProfileTypes.FirstOrDefault(Function(z) z.Key = x("type")).Value
                                                                      End If

                                                                      Return "<option value='" & x("id") & "'>" & x("name") & " (" & desc & ")</option>"
                                                                  End Function).ToArray, " ")
        Dim counter As Integer = 0
        For Each ev In Events
            If ev.From.Equals(targetWalletAddress, StringComparison.OrdinalIgnoreCase) Then
                Dim rows As DataRow() = DT.Select("txID = '" & ev.TxID & "'")
                If rows.Count = 0 Then
                    rows = DT.Select("networkTxId = '" & ev.TxID & "'")

                    If rows.Count = 0 Then
                        counter += 1
                        Dim amount As Decimal = ev.Amount / CDec(Math.Pow(10, coins(0).Decimals))
                        html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                        "                <td>" & ev.BlockDate & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell"">" & amount & " " & ev.Coin.CoinCode & "</td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell nowrap""><a target='_blank' href='https://etherscan.io/address/" & ev.To & "'>" & Left(ev.To, 4) & "..." & Right(ev.To, 4) & "</a></td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell nowrap""><a target='_blank' href='https://etherscan.io/tx/" & ev.TxID & "'>" & Left(ev.TxID, 4) & "..." & Right(ev.TxID, 4) & "</a></td>" &
                        "                <td Class=""text-center d-none d-lg-table-cell nowrap""><input type='hidden' name='hMapping" & counter & "' id='hMapping" & counter & "' value='" & ev.TxID & "~" & amount & "~" & ev.From & "~" & ev.BlockDate & "'/><select name='cboMapping" & counter & "' id='cboMapping" & counter & "' class='form-select'>" & profiles & "</select></td>" &
                        "           </tr>")
                    End If
                End If
            End If
        Next

        html.Append(
                      "        </tbody>" &
                      "    </table>")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html.ToString)
        Return res
    End Function

    Public Shared Function MapMissingTransactions(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim entryWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
        Dim targetWalletAddress As String = ReqParams("w")
        If targetWalletAddress = "" AndAlso ReqParams(FindKey("hWallet")) <> "" Then
            targetWalletAddress = ReqParams(FindKey("hWallet"))
        End If
        If targetWalletAddress = "" Then targetWalletAddress = entryWallet

        Dim keys As String() = ReqParams.AllKeys.Where(Function(x) x.StartsWith("cboMapping")).ToArray
        For Each key As String In keys
            If ReqParams(key) <> "" Then
                Dim parts As String() = Split(ReqParams(key.Replace("cbo", "h")), "~")

                Dim plist = New List(Of SqlParameter)
                plist.Add(New SqlParameter("@id", -1))
                plist.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                plist.Add(New SqlParameter("@fromWallet", targetWalletAddress))
                plist.Add(New SqlParameter("@toWallet", parts(2)))
                plist.Add(New SqlParameter("@fromCoinCode", "USDC"))
                plist.Add(New SqlParameter("@toCoinCode", "USDC"))
                plist.Add(New SqlParameter("@fromAmount", parts(1)))
                plist.Add(New SqlParameter("@toAmount", parts(1)))
                plist.Add(New SqlParameter("@fromAmountFiat", parts(1)))
                plist.Add(New SqlParameter("@toAmountFiat", parts(1)))
                plist.Add(New SqlParameter("@txID", parts(0)))
                plist.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor))
                plist.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                plist.Add(New SqlParameter("@confirmDate", Now))
                plist.Add(New SqlParameter("@destinationProfileID", ReqParams(key)))
                plist.Add(New SqlParameter("@createBy", DBNull.Value))
                plist.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                plist.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
                DB.ExecuteDT(CN, "spSaveTransaction", plist.ToArray())
            End If
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function TransferStatus(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim errors As New List(Of DataItem)
        Dim res As HttpResponseMessage

        If String.IsNullOrEmpty(ReqParams("transferID")) Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "ID is required"})
        End If

        If errors.Count = 0 Then
            Dim ec As New ExchangeService.TokensExchangeServiceClient()
            Dim status = ec.GetExchangeTaskStatus(ReqParams("transferID"))

            Dim ID As String = ""
            If status.WithdrawalToBank IsNot Nothing Then
                ID = status.WithdrawalToBank.ExchangeWithdrawId
            Else
                Dim wi = status.Withdrawals?.FirstOrDefault(Function(x) x.Exchange = ExchangeService.Exchange.SendWyre)
                If wi IsNot Nothing Then
                    ID = wi.ExchangeWithdrawId
                Else
                    errors.Add(New DataItem With {.ID = "critical", .Value = "Withdraw Information not available at this time"})
                End If
            End If

            If errors.Count = 0 Then
                If String.IsNullOrEmpty(ID) Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = "ID was not available"})
                End If

                If errors.Count = 0 Then
                    res = Request.CreateResponse(Net.HttpStatusCode.OK)
                    res.Content = New StringContent("https://dash.sendwyre.com/track/" & ID)
                    Return res
                End If
            End If
        End If


        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        res = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
        res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
        Return res

    End Function

    Public Shared Function TransactionState(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@type", -1))
        params.Add(New SqlParameter("@ids", ReqParams("ids")))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)
        Dim output As New List(Of DataItem)
        For Each R As DataRow In DT.Rows
            output.Add(SessionBasket.ProcessingState(R, False, True))
        Next

        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveQBStatus(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim status As String = ReqParams("status")
        For Each id As String In Split(ReqParams("ids"), ",")
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@approveBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@approveStatus", status))
            params.Add(New SqlParameter("@approveDate", Now))
            If status = 2 Then
                params.Add(New SqlParameter("@accountingSyncDate", "1/1/2020"))
                params.Add(New SqlParameter("@accountingID", "0"))
            End If

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GetInvoices(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim id As Integer = Val(ReqParams("id"))
        Dim details As Boolean = Val(ReqParams("details"))

        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim output As New Dictionary(Of String, Object)
        Dim invoices As New List(Of InvoiceV2)

        If id = -1 Then
            invoices.Add(New InvoiceV2(True))
        Else
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            If id > 0 Then params.Add(New SqlParameter("@id", id))

            Dim DS As DataSet = DB.ExecuteDS(CN, "spGetInvoiceForPayment", params.ToArray)
            DS.Tables(0).TableName = "Invoice"
            DS.Tables(1).TableName = "Item"
            DS.Tables(2).TableName = "Method"
            DS.Tables(3).TableName = "Payment"
            DS.Relations.Add(New DataRelation("Items", DS.Tables("Invoice").Columns("id"), DS.Tables("Item").Columns("invoiceID")))
            DS.Relations.Add(New DataRelation("Methods", DS.Tables("Invoice").Columns("id"), DS.Tables("Method").Columns("invoiceID")))
            DS.Relations.Add(New DataRelation("Payments", DS.Tables("Invoice").Columns("id"), DS.Tables("Payment").Columns("externalPrivateInvoiceID")))

            For Each R As DataRow In DS.Tables("Invoice").Rows
                Dim x As New InvoiceV2(R, ActiveCustomer)
                x.PaymentMethods.ForEach(Sub(z)
                                             z.SecretKeyID = "" 'don't send it to the client
                                         End Sub)

                x.paymentMethods.AddRange(ActiveCustomer.AllCoins.Where(Function(z)
                                                                            Return x.paymentMethods.Exists(Function(y) y.coinCode = z.Value.CoinCode AndAlso y.network = z.Value.Network) = False
                                                                        End Function).Select(Function(z)
                                                                                                 Return New InvoicePaymentMethod With {.coinCode = z.Value.CoinCode, .network = z.Value.Network, .id = 0, .status = eStatus.Invalid}
                                                                                             End Function).ToList)
                invoices.Add(x)
            Next
        End If

        If details Then
            output.Add("accounts", ActiveCustomer.Accounts.Where(Function(x) x.IsDepositAllowed).Select(Function(x) New Account.AccountView1(x, ActiveCustomer)).ToList)
            Dim Profiles = SessionBasket.Profiles.Select("(isnull(incomingTransfer,0) <> 0 or isnull(incomingWallet,'') <> '') and isnull(withdrawExchangeID,0) = 0", "active desc,  name").Select(Function(x) New DestinationProfile(x)).ToList
            Dim list As New List(Of Address.AddressView1)
            If Profiles.Count > 0 Then
                Dim rows = SessionBasket.Addresses.Select
                For Each P In Profiles
                    Dim row = rows.Where(Function(x) x("id") = P.addressID)(0)
                    list.Add(New Address.AddressView1(P, row))
                Next
            End If
            output.Add("recipient", list)
        Else
            output.Add("accounts", Nothing)
            output.Add("recipient", Nothing)
        End If
        output.Add("invoices", invoices)

        'Dim js As New Script.Serialization.JavaScriptSerializer()
        'js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveInvoice(Request As HttpRequestMessage, Invoice As InvoiceV2) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim params As New List(Of SqlParameter)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If Invoice.status = eStatus.NewAdded Then
            Invoice.id = -1
        End If

        If Invoice.status = eStatus.Deleted Then
            params.Add(New SqlParameter("@id", Invoice.id))
            params.Add(New SqlParameter("@customerID", -1))
            Dim DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
        ElseIf Invoice.status <> eStatus.Invalid AndAlso Invoice.status <> eStatus.Existing Then
            params.Add(New SqlParameter("@id", Invoice.id))
            params.Add(New SqlParameter("@exchangeFee", Invoice.exchangeFee))
            params.Add(New SqlParameter("@networkFee", Invoice.networkFee))
            params.Add(New SqlParameter("@discount", Invoice.discount))
            params.Add(New SqlParameter("@shipping", Invoice.shipping))
            params.Add(New SqlParameter("@tax", Invoice.tax))
            params.Add(New SqlParameter("@memo", Invoice.memo))
            params.Add(New SqlParameter("@InvoiceType", 1))
            params.Add(New SqlParameter("@dueDate", Invoice.dueDate))
            params.Add(New SqlParameter("@invoiceDate", Invoice.invoiceDate))
            params.Add(New SqlParameter("@expirationDate", Invoice.expirationDate))
            params.Add(New SqlParameter("@toAccountID", Invoice.toAccountID))
            params.Add(New SqlParameter("@customerID", Invoice.toCustomerID))
            If Invoice.fromCustomerID > 0 Then params.Add(New SqlParameter("@fromCustomerID", Invoice.fromCustomerID))
            If Invoice.fromProfileID > 0 Then params.Add(New SqlParameter("@fromProfileID", Invoice.fromProfileID))

            Dim DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
            Invoice.id = DT.Rows(0).Item("id")
            Invoice.status = eStatus.Existing
        End If

        If Invoice.status <> eStatus.Deleted AndAlso Invoice.items IsNot Nothing AndAlso Invoice.items.Count > 0 Then
            For Each item As InvoiceV2Item In Invoice.items.ToArray
                If item.status = eStatus.NewAdded Then
                    item.id = -1
                End If

                If item.status = eStatus.Deleted Then
                    params = New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", item.id))
                    params.Add(New SqlParameter("@invoiceID", -1))
                    DB.ExecuteDT(CN, "spSaveInvoiceLine", params.ToArray)

                    Invoice.items.Remove(item)
                ElseIf item.status <> eStatus.Invalid AndAlso item.status <> eStatus.Existing Then
                    item.price = siteCommon.ConvertStringToNumber(Web.HttpContext.Current.Request, item.price, True)
                    params = New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", item.id))
                    params.Add(New SqlParameter("@invoiceID", Invoice.id))
                    params.Add(New SqlParameter("@description", item.item))
                    params.Add(New SqlParameter("@qty", item.qty))
                    params.Add(New SqlParameter("@note", item.description))
                    params.Add(New SqlParameter("@amountFiat", Val(item.price) * item.qty))

                    Dim DT = DB.ExecuteDT(CN, "spSaveInvoiceLine", params.ToArray)
                    item.id = DT.Rows(0).Item("id")
                    item.status = eStatus.Existing
                End If
            Next
        End If

        If Invoice.status <> eStatus.Deleted AndAlso Invoice.paymentMethods IsNot Nothing AndAlso Invoice.paymentMethods.Count > 0 Then
            For Each item As InvoicePaymentMethod In Invoice.paymentMethods.ToArray
                If item.status = eStatus.NewAdded Then
                    item.id = -1
                End If

                If item.status = eStatus.Deleted Then
                    params = New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", item.id))
                    params.Add(New SqlParameter("@invoiceID", -1))
                    DB.ExecuteDT(CN, "spSaveInvoicePaymentMethod", params.ToArray)
                    Invoice.paymentMethods.Remove(item)
                ElseIf item.status <> eStatus.Invalid AndAlso item.status <> eStatus.Existing Then
                    If item.status = eStatus.NewAdded AndAlso item.secretKeyID = "" Then
                        Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.CoinCode.ToLower = item.coinCode.ToLower AndAlso ((String.IsNullOrEmpty(item.network) AndAlso x.Value.Network = "ETH") OrElse x.Value.Network = item.network)).Value
                        Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult

                        item.walletAddress = newWallet.Address
                        item.secretKeyID = newWallet.EncodedKey

                        params.Add(New SqlParameter("@walletAddress", item.walletAddress))
                        params.Add(New SqlParameter("@secretKeyID", item.secretKeyID))


                        item.secretKeyID = "" 'dont send it back to the client
                    End If

                    params = New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", item.id))
                    params.Add(New SqlParameter("@invoiceID", Invoice.id))
                    params.Add(New SqlParameter("@coinCode", item.coinCode))
                    params.Add(New SqlParameter("@network", item.network))

                    Dim DT = DB.ExecuteDT(CN, "spSaveInvoicePaymentMethod", params.ToArray)
                    item.id = DT.Rows(0).Item("id")
                    item.status = eStatus.Existing
                End If
            Next
        End If


        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        If Invoice.status <> eStatus.Deleted Then
            res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(Invoice), Encoding.UTF8, "application/json")
        End If
        Return res
    End Function
End Class
