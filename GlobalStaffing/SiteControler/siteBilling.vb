Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization


Public Class siteBilling
    Public Shared Function EditFeeReplenish(Request As HttpRequestMessage) As HttpResponseMessage
        Dim errors As String = ""
        Dim html As New StringBuilder

        html.Append("<h2 Class='mSleek_title'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Manual Fee Replenishment") & "</h2>
            <span class='db mb-3'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Available Replenish Packages") & ":</span>
            <div class='manReplOptions modRadioCards'>
                <input type='radio' id='chkFund1' name='chkFund' value='100'/> <label class='form-label' for='chkFund1'><span class='db'>$100</span><span class='db manReplDscnt'>&nbsp;</span></label>
                <input type='radio' id='chkFund2' name='chkFund' value='500'/> <label class='form-label' for='chkFund2'><span class='db'>$500</span><span class='db manReplDscnt'>+ $10 " & LabelMgr.GetText(LabelMgr.eType.Label, "free") & "</span></label>
                <input type='radio' id='chkFund3' name='chkFund' value='1000'/> <label class='form-label' for='chkFund3'><span class='db'>$1000</span><span class='db manReplDscnt'> + $30 " & LabelMgr.GetText(LabelMgr.eType.Label, "free") & "</span></label>
            </div>
            <br/>" & LabelMgr.GetText(LabelMgr.eType.Help, "billingFeeInfo"))

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
        Return res
    End Function

    'Public Shared Function SaveFeeReplenish(Request As HttpRequestMessage) As HttpResponseMessage
    '    Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
    '    Dim Customer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

    '    Dim errors As New List(Of DataItem)
    '    If Val(ReqParams("chkFund")) <= 0 Then errors.Add(New DataItem With {.ID = "chkFund", .Value = "Amount Missing"})
    '    If SessionBasket.CheckAvailableFunds(Customer, Customer.EntryWallet, Val(ReqParams("chkFund")), 0) < 0 Then
    '        errors.Add(New DataItem With {.ID = "chkFund", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountRequired")})
    '    End If

    '    If errors.Count = 0 Then
    '        Try
    '            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

    '            Dim params As List(Of SqlParameter)
    '            params = New List(Of SqlParameter)

    '            params.Add(New SqlParameter("@id", -1))
    '            params.Add(New SqlParameter("@customerID", Customer.ID))
    '            params.Add(New SqlParameter("@fromWallet", Customer.EntryWallet.Address))
    '            params.Add(New SqlParameter("@toWallet", Customer.FeeServiceWallet))
    '            params.Add(New SqlParameter("@fromCoinCode", Customer.coinCode))
    '            params.Add(New SqlParameter("@toCoinCode", "USDC"))
    '            params.Add(New SqlParameter("@fromAmount", Val(ReqParams("chkFund"))))
    '            params.Add(New SqlParameter("@fromAmountFiat", Val(ReqParams("chkFund"))))
    '            params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.ServiceReplenish))
    '            params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
    '            params.Add(New SqlParameter("@confirmDate", Now))
    '            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
    '            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
    '            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
    '            params.Add(New SqlParameter("@fromNetwork", Customer.Coin.Network))
    '            params.Add(New SqlParameter("@network", "ETH"))
    '            params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
    '            If Customer.EntryWallet.IsBB Then
    '                params.Add(New SqlParameter("@fromWalletBB", Customer.EntryWallet.bbWallet))
    '            End If
    '            Dim bbW = SessionBasket.AppBB(Customer.FeeServiceWallet, "USDC")
    '            If bbW IsNot Nothing Then
    '                params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
    '            End If
    '            Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)

    '            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
    '            Return res
    '        Catch ex As Exception
    '            Dim js As New JavaScriptSerializer()
    '            js.RecursionLimit = 500
    '            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
    '            res.Content = New StringContent(js.Serialize(ex.ToString), Encoding.UTF8, "application/json")
    '            Return res
    '        End Try
    '    Else
    '        Dim js As New Script.Serialization.JavaScriptSerializer()
    '        js.RecursionLimit = 500

    '        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
    '        res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
    '        Return res
    '    End If
    'End Function

    Public Shared Function SaveFeeReplenishAmount(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim Customer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim errors As New List(Of DataItem)

        If errors.Count = 0 Then
            Try
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@feeReplenishAmount", ReqParams("feeReplenishAmount")))
                params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@versionStamp", SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp))
                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

                SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp = DT.Rows(0).Item("timeStamp")
                SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishAmount = ReqParams("feeReplenishAmount")
                SessionBasket.Visitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor

                Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
                Return res
            Catch ex As Exception
                Dim js As New JavaScriptSerializer()
                js.RecursionLimit = 500
                Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
                res.Content = New StringContent(js.Serialize(ex.ToString), Encoding.UTF8, "application/json")
                Return res
            End Try
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Public Shared Function GetFeeDetails(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim Customer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim id As Integer = ReqParams("id")
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@transactionID", id))

        Dim DS As DataSet = DB.ExecuteDS(CN, "spGetTransactionFeeDetails", params.ToArray)
        DS.Tables(0).TableName = "info"
        DS.Tables(1).TableName = "fees"
        DS.Tables(2).TableName = "transactions"



        Dim output As New Dictionary(Of String, Object)
        output.Add("fromAmount", FormatCurrency(DS.Tables("info").Rows(0)("fromAmountFiat")))
        output.Add("toAmount", FormatCurrency(DS.Tables("info").Rows(0)("toAmountFiat")))
        output.Add("fee", FormatCurrency(Math.Abs(DS.Tables("info").Rows(0)("serviceFee"))))
        output.Add("withdrawLoss", FormatCurrency(DS.Tables("info").Rows(0)("withdrawLoss")))

        Dim html As New StringBuilder

        html.Append("<h6 class='t-6 mb-3 mt-3 db fl cb'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transaction Details") & "</h6>")
        html.Append("<table class='styled tlf'>
                <tr>
                    <td>Type</td>
                    <td>Cost</td>
                    <td>From</td>
                    <td>To</td>
                </tr>               
            ")

        If DS.Tables("fees").Rows.Count > 0 AndAlso DS.Tables("info").Rows(0)("serviceFee") <> 0 Then
            html.Append("<tr>" &
                        "   <td>Service Fee</td>" &
                        "   <td>" & FormatCurrency(Math.Abs(DS.Tables("info").Rows(0)("serviceFee"))) & "</td>" &
                        "   <td>--</td>" &
                        "   <td>--</td>" &
                        "</tr>")
        End If

        If DS.Tables("transactions").Rows.Count > 0 Then
            html.Append(
                Join(
                DS.Tables("transactions").Rows.Cast(Of DataRow).Select(Function(x)
                                                                           Dim type As String
                                                                           If x("isGas") Then : type = "Gas"
                                                                           ElseIf Val(x("intermediateID").ToString) > 0 Then : type = "Proxy Transfer"
                                                                           ElseIf x("groupID").ToString <> "" Then : type = "Coin Exchange"
                                                                           Else : type = "Network Transfer"
                                                                           End If

                                                                           Return "<tr>" &
                                                                            "   <td>" & type & "</td>" &
                                                                            "   <td>" & FormatCurrency(Math.Abs(Val(x("gasFiat").ToString))) & "</td>" &
                                                                            "   <td><span data-cb data-fw='" & x("fromWallet").ToString & "'>" & Left(x("fromWallet").ToString, 4) & "..." & Right(x("fromWallet").ToString, 4) & "</span></td>" &
                                                                            "   <td><span data-cb data-fw='" & x("fromWallet").ToString & "'>" & Left(x("toWallet").ToString, 4) & "..." & Right(x("toWallet").ToString, 4) & "</span></td>" &
                                                                            "</tr>"
                                                                       End Function).ToArray, " ")
                )
        End If

        html.Append("</table>")

        output.Add("feeHTML", html.ToString)

        html.Clear()
        If DS.Tables("fees").Rows.Count > 0 Then
            html.Append(
                Join(
                DS.Tables("fees").Rows.Cast(Of DataRow).Where(Function(x) x("typeID") <> 5).Select(Function(x)
                                                                                                       Dim type As String
                                                                                                       Select Case x("typeID")
                                                                                                           Case 1 : type = "Transaction Cost"
                                                                                                           Case 2 : type = "Exchange"
                                                                                                           Case 3 : type = "Withdrawal"
                                                                                                           Case 4 : type = "Replenishment"
                                                                                                           Case 5 : type = If(x("amount") < 0, "Reserve Used", "Refund")
                                                                                                           Case Else : type = "unknown"
                                                                                                       End Select

                                                                                                       Return "<div class='b_feeDet_i fl cn'>" &
                                                                                                                "   <span class='muted db fs90'>" & type & "</span>" &
                                                                                                                "   <span class='db fs120 t-6'>" & FormatCurrency(Math.Abs(Val(x("amount")))) & "</span>" &
                                                                                                                "</div>"
                                                                                                   End Function).ToArray, " ")
                )

        End If
        If DS.Tables("info").Rows(0)("withdrawLoss") > 0 Then
            html.Append("<div class='b_feeDet_i fl cn'>" &
                            "   <span class='muted db fs90'>Withdraw Loss</span>" &
                            "   <span class='db fs120 t-6'>" & FormatCurrency(Math.Abs(DS.Tables("info").Rows(0)("withdrawLoss"))) & "</span>" &
                            "</div>")
        End If
        output.Add("transactionHTML", html.ToString)


        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Private Class FeeDetail
        Public Property Type As String
        Public Property Amount
    End Class
End Class
