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
                <li><input type='radio' id='chkFund' name='chkFund' value='1000'/> $1000 + $30 free</li>
            </ul>
            ")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>")
        Return res
    End Function

    Public Shared Function SaveFeeReplenish(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim Customer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim errors As New List(Of DataItem)
        If Val(ReqParams("chkFund")) <= 0 Then errors.Add(New DataItem With {.ID = "chkFund", .Value = "Amount Missing"})
        If SessionBasket.CheckAvailableFunds(Customer, Customer.EntryWallet, Val(ReqParams("chkFund")), 0) = False Then
            errors.Add(New DataItem With {.ID = "chkFund", .Value = "Not enough funds"})
        End If

        If errors.Count = 0 Then
            Try
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

                Dim params As List(Of SqlParameter)
                params = New List(Of SqlParameter)

                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", Customer.ID))
                params.Add(New SqlParameter("@fromWallet", Customer.EntryWallet.Address))
                params.Add(New SqlParameter("@toWallet", Customer.ServiceWallet))
                params.Add(New SqlParameter("@fromCoinCode", "USDC"))
                params.Add(New SqlParameter("@toCoinCode", "USDC"))
                params.Add(New SqlParameter("@fromAmount", Val(ReqParams("chkFund"))))
                params.Add(New SqlParameter("@fromAmountFiat", Val(ReqParams("chkFund"))))
                params.Add(New SqlParameter("@type", 2))
                params.Add(New SqlParameter("@confirmStatus", 1))
                params.Add(New SqlParameter("@confirmDate", Now))
                params.Add(New SqlParameter("@createBy", DBNull.Value))
                DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)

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
