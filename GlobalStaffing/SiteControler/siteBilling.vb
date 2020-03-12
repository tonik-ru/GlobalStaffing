Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization


Public Class siteBilling
    Public Shared Function EditFeeReplenish(Request As HttpRequestMessage) As HttpResponseMessage
        Dim errors As String = ""
        Dim html As New StringBuilder

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If

        Dim balance As Decimal = SessionBasket.AvailableFeeFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Value
        Dim formattedBalance As String
        If balance >= 0 Then
            formattedBalance = FormatCurrency(balance)
        Else
            formattedBalance = "<span style='color:red'> -" & FormatCurrency(Math.Abs(balance)) & "</span>"
        End If

        html.Append("<h2 Class='mSleek_title'>Fee Replenishment Settings</h2>
            <div class='feeRep_blcbox ss'>            
                <span Class='h5 text-center dt AlignCenter'>Current Balance: " & formattedBalance & "</span>
            </div>
            <ul>
                <li><input type='radio' id='chkFund' name='chkFund' value='100'/> $100</li>
                <li><input type='radio' id='chkFund' name='chkFund' value='500'/> $500 + $10 free</li>
                <li><input type='radio' id='chkFund' name='chkFund' value='1000'/> $500 + $30 free</li>
            </ul>
            ")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>")
        Return res
    End Function

    Public Shared Function SaveFeeReplenish(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim errors As New List(Of DataItem)
        If Val(ReqParams("feeReplenishMin")) < -5 Then errors.Add(New DataItem With {.ID = "feeReplenishMin", .Value = "Minimum Replenishment cannot be less than -$5"})
        If Val(ReqParams("feeReplenishAmount")) < 10 Then errors.Add(New DataItem With {.ID = "feeReplenishAmount", .Value = "Minimum Replenishment Amount must be at least $10"})

        If errors.Count = 0 Then
            Try
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@feeReplenishMin", ReqParams("feeReplenishMin")))
                params.Add(New SqlParameter("@feeReplenishAmount", ReqParams("feeReplenishAmount")))
                params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@versionStamp", SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp))
                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

                SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp = DT.Rows(0).Item("timeStamp")
                SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishAmount = ReqParams("feeReplenishAmount")
                SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishMin = ReqParams("feeReplenishMin")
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


End Class
