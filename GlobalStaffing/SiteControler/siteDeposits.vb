Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class siteDeposits
    Private Shared Function FindKey(Request As HttpRequest, ID As String) As String
        Return Request.Params.AllKeys.FirstOrDefault(Function(x) x.ToLower.EndsWith(ID.ToLower))
    End Function

    Public Shared Function Search(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim httpReq As HttpRequest = Web.HttpContext.Current.Request
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim html As New StringBuilder
        Dim totalMoney As Decimal
        Dim totalTransactions As Integer


        html.AppendLine("<div class='trans_resultsHead'>")
        html.Append("<div class='trans_resLine left'><span><span class='muted'>Total</span> ~totalMoney~</span></div>")
        html.Append("<div class='trans_resLine left'><span><span class='muted'>Transactions</span> ~totalTransactions~</span></div>")
        html.AppendLine("</div>")

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        If ReqParams(FindKey(httpReq, "txtHistoryFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", ReqParams(FindKey(httpReq, "txtHistoryFromDate"))))
        If ReqParams(FindKey(httpReq, "txtHistoryToDate")) <> "" Then params.Add(New SqlParameter("@toDt", ReqParams(FindKey(httpReq, "txtHistoryToDate"))))
        If ReqParams(FindKey(httpReq, "cboHistoryStatus")) <> "" Then params.Add(New SqlParameter("@status", ReqParams(FindKey(httpReq, "cboHistoryStatus"))))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetAgreements", params.ToArray)

        html.Append(
                    "    <Table Class="" cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class="" d-none d-sm-table-cell"">Date</th>" &
                    "            <th Class="" text-center d-none d-lg-table-cell"">Status</th>" &
                    "            <th Class="" text-center d-none d-lg-table-cell"">Amount</th>" &
                    "            <th Class="" text-center d-none d-lg-table-cell"">Type</th>" &
                    "        </thead>" &
                    "        <tbody>")

        For Each R As DataRow In DT.Select("agreementType in (1,2)", "createDate desc")
            Dim status As String
            Select Case R("status").ToString
                Case 1 : status = "Waiting Signature"
                Case 2 : status = "Waiting Transfer"
                Case 3 : status = "In-Progress"
                Case 4 : status = "Completed"
                Case Else : status = "Pending"
            End Select

            If R("lastError").ToString <> "" Then
                status &= "<span class='gridErrorSymb' data-tooltip='" & Left(R("lastError").ToString, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/ui/public/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
            End If

            html.Append("<tr Class="" gridRow"" onclick="" gridToggleRow(this)"">" &
                    "                <td>" & CDate(R("createDate")).ToShortDateString & " " & CDate(R("createDate")).ToShortTimeString & "</td>" &
                    "                <td Class="" text-center d-none d-lg-table-cell"">" & status & "</td>" &
                    "                <td Class="" text-center d-none d-lg-table-cell nowrap"">" & FormatCurrency(R("amount")) & "</td>" &
                    "                <td Class="" text-center d-none d-lg-table-cell nowrap"">" & If(R("source") = 1 OrElse R("source") = 2, "Coinbase", "Wallet") & "</td>" &
                    "           </tr>")

            totalTransactions += 1
            totalMoney += R("amount")
        Next

        html.Append(
                    "        </tbody>" &
                    "    </table>")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<div Class='grid_regular borderRadius shadow-normal'>" &
                html.ToString.Replace("~totalTransactions~", totalTransactions).Replace("~totalMoney~", FormatCurrency(totalMoney)) &
                "</div>")
        Return res
    End Function

    Public Shared Function Renderhtml(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim workingWallet As Account = Nothing
        Dim tempWallet As String = ""
        Dim walletPendingCoin As String = ""

        Dim W As Account
        If ReqParams("wallet") <> "" Then
            W = SessionBasket.CurrentVisitor?.ActiveCustomer?.Accounts.FirstOrDefault(Function(x) x.Address.ToLower = ReqParams("wallet").ToLower)
            If W Is Nothing AndAlso SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet.ToLower = ReqParams("wallet") Then
                W = New Account With {.Address = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet} ',.CoinCode = "USDC"
                Dim balances As List(Of DataItem) = SessionBasket.ExchangeBalances
                Dim item As DataItem = balances?.FirstOrDefault(Function(x) x.ID = "wallet")
                walletPendingCoin = "Coin Pending: <strong>" & Math.Floor(Val(item?.Value2)) & "</strong>"
            End If
        Else
            If SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
                W = New Account With {.Address = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet} ',.CoinCode = "USDC"

                If SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
                    Dim balances As List(Of DataItem) = SessionBasket.ExchangeBalances
                    Dim item As DataItem = balances?.FirstOrDefault(Function(x) x.ID = "wallet")
                    walletPendingCoin = "Coin Pending: <strong>" & Math.Floor(Val(item?.Value2)) & "</strong>"
                End If
            Else
                W = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet
            End If
        End If
        If W IsNot Nothing AndAlso W.Address <> "" Then
            tempWallet = W.Address.ToLower
            workingWallet = W
        Else
            tempWallet = "< not available >"
        End If


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(QRhtml(workingWallet, tempWallet, walletPendingCoin))
        Return res
    End Function

    Public Shared Function QRhtml(workingWallet As Account, tempWallet As String, walletPendingCoin As String) As String
        Dim output As String =
            "<div Class='depoQRPopup'>" &
            "    <span Class='h6 t-6 mb-1 db'>Deposit " & workingWallet.CoinCode & " only!</span>" &
            "   <span class='qrDepoInst'>To deposit, scan the QR-code or use the payment address.</span>" &
            "    <span Class='qrDepoInst'>Use <a href='javascript:void(0)' class='t-6' onclick='exchangeDeposit()'>Exchange & Deposit</a> to deposit any other currency.</span>" &
            "    <div id ='divQRCode' class='divQRCode'><img id='cQi' src='/api/Site/qrimg' width='205' height='205'/></div>" &
            "    <div class='qrDepoInfo'>" &
            "        <span class='qrDepoAddressTtl'>" &
            "            <b id='pAddLbl' data-text='Wallet Address'>Wallet Address</b>" &
            "            <a href='https://etherscan.io/address/" & tempWallet & "' class='link-icon' target='_blank'><svg class='icon-wallet-money'><use xlink:href='/ui/public/content/icons/icons.svg#icon-wallet-money'></use></svg>View Blockchain</a>" &
            "        </span>" &
            "           <div class='qrinput_clip_wrp'><input id='divAddress' class='qrDepoAddress' value='" & tempWallet & "' onclick='selectAll()' readonly /><a href='javascript:void(0)' onclick=""copyTextToClipboard(this,'" & tempWallet & "')""><svg class='icon-files'><use xlink:href='/ui/public/content/icons/icons.svg#icon-files'></use></svg></a></div>" &
            "    </div>"

        If walletPendingCoin <> "" Then
            output &= "    <div Class='dep_wallet_pending d-block w100'>" &
            "        <span> " & walletPendingCoin & "</span>" &
            "    </div>"
        End If

        output &= "</div>" 'end depoQRPopup

        Return output
    End Function

    Public Shared Function WyreDepositList(Request As HttpRequestMessage) As HttpResponseMessage
        Dim html As New StringBuilder

        Dim rows = SessionBasket.Apps.Select("exchangeID = " & eExchangeType.SendWyre & " and name <> 'Generic Wire'")
        If rows.Count > 0 Then
            Dim vault As New VaultClient.DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            Dim secretKeyText = vault.GetString(0, New VaultClient.StorageKey(rows(0)("secretKeyID").ToString))
            Dim proxy As String = ""
            If rows(0)("proxyID").ToString <> "" Then
                proxy = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, Val(rows(0)("proxyID").ToString), True)
            End If
            Dim ec As New ExchangeService.TokensExchangeServiceClient()
            Dim req As New ExchangeService.ListDepositsRequest With {
                .ExchangeInfo = New ExchangeService.ExchangeAccountAuth With {
                                        .Credentials = New ExchangeService.ExchangeApi With {
                                        .ApiKey = rows(0)("apiKey"),
                                        .ApiSecret = secretKeyText,
                                        .Email = rows(0)("tag").ToString},
                                .Exchange = ExchangeService.Exchange.SendWyre,
                                .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                                .Proxy = If(Not String.IsNullOrEmpty(proxy), New ExchangeService.ProxyAccount With {.RawData = proxy}, Nothing)},
                .StartPos = 0
                }

            Dim r = ec.ListDeposits(req)

            html.Append("<table>
                            <tr>
                                <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Date") & "</th>
                                <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</th>
                                <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Status") & "</th>
                                <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "Source") & "</th>
                                <th>" & LabelMgr.GetText(LabelMgr.eType.Label, "ID") & "</th>
                            </tr>")
            For Each D In r.Data
                If D.CreatedAt.AddMonths(2) < Now Then
                    Exit For
                End If
                html.Append("<tr>
                                <td>" & D.CreatedAt.ToShortDateString & "</td>
                                <td>" & FormatCurrency(D.Amount) & "</td>
                                <td>" & D.Status & "</td>
                                <td>" & D.SourceName & "</td>
                                <td>" & D.Id & "</td>
                            </tr>")
            Next
            html.Append("</table>")
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html.ToString)
        Return res

    End Function

    Public Shared Function BuildWyreDepositBox(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim html As New StringBuilder
        Dim appR As DataRow
        If ReqParams("id") <> "" Then
            appR = SessionBasket.Apps.Select("id=" & ReqParams("id"))(0)
        Else
            appR = SessionBasket.Apps.Select("exchangeID = " & eExchangeType.SendWyre)(0)
        End If


        Dim proxy As String = ""
        If appR("proxyID").ToString <> "" Then
            proxy = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, Val(appR("proxyID").ToString), True)
        End If

        Dim accounts = SessionBasket.ExchangeBankAccounts(ExchangeService.Exchange.SendWyre, appR("apiKey"), appR("secretKeyID"), proxy)


        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Account") & ":</label><div class='col-sm-9'><select id='cboAccount' name='cboAccount' class='form-select req'><option value=''>" & LabelMgr.GetText(LabelMgr.eType.Label, "none") & "</option>")
        For Each a In accounts
            html.Append("<option value='" & a.ID & "'>" & a.Value & "</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "</label><div class='col-sm-9'> <input id='txtAmount' name='txtAmount' class='form-control req' placeholder='' data-format='currency' value='' /> </div></div>")
        html.Append("<div class='fg mb-3 row'><Label Class='col-sm-3 col-form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Message") & "</label><div class='col-sm-9'> <input id='txtMessage' name='txtMessage' class='form-control' placeholder='' value='' /> </div></div>")


        html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("<form name='frmEdit' id='frmEdit' autocomplete='off'>" & html.ToString & "</form>")
        Return res
    End Function

    Public Shared Function SaveWyreDeposit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim rows = SessionBasket.Apps.Select("exchangeID = " & eExchangeType.SendWyre)

        Dim vault As New VaultClient.DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
        Dim secretKeyText = vault.GetString(0, New VaultClient.StorageKey(rows(0)("secretKeyID").ToString))
        Dim proxy As String = ""
        If rows(0)("proxyID").ToString <> "" Then
            proxy = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, Val(rows(0)("proxyID").ToString), True)
        End If
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim req As New ExchangeService.CreateDepositRequest With {
                .ExchangeInfo = New ExchangeService.ExchangeAccountAuth With {
                                        .Credentials = New ExchangeService.ExchangeApi With {
                                        .ApiKey = rows(0)("apiKey"),
                                        .ApiSecret = secretKeyText,
                                        .Email = rows(0)("tag").ToString},
                                .Exchange = ExchangeService.Exchange.SendWyre,
                                .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                                .Proxy = If(Not String.IsNullOrEmpty(proxy), New ExchangeService.ProxyAccount With {.RawData = proxy}, Nothing)},
                .Amount = ReqParams("txtAmount"),
                .Currency = ExchangeService.Asset.USD,
                .Message = ReqParams("txtMessage"),
                .PaymentMethodId = ReqParams("cboAccount")
                }
        Dim r = ec.CreateSendWyreDeposit(req)


        Dim html As New StringBuilder
        html.Append("<div class='text-left'>")
        html.Append("<span class='db'>Instructions: " & r.WireDetails?.Instructions?.Replace(vbLf, "<br/>") & "</span>")
        html.Append("<span class='db mt-3'><span class='t-6'>Amount to Send:</span> " & FormatCurrency(ReqParams("txtAmount")) & "</span>")
        html.Append("<span class='db mt-3'><span class='t-6'>Send From:</span> " & r.SourceName & "</span>")
        html.Append("<span class='db mt-3'><span class='t-6'>Bank:</span> " & r.WireDetails?.BankAddress?.Replace(vbLf, "<br/>") & "</span>")
        html.Append("<span class='db mt-3'><span class='t-6'>Account #</span> " & r.WireDetails?.AccountNumber & "</span>")
        html.Append("<span class='db mt-3'><span class='t-6'>Routing #</span> " & r.WireDetails?.RoutingNumber & "</span>")
        html.Append("<span class='db mt-3'><span class='t-6'>Beneficiary</span> " & r.WireDetails?.Beneficiary & "<br/>" & r.WireDetails?.BeneficiaryAddress?.Replace(vbLf, "<br/>") & "</span>")
        html.Append("</div>")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html.ToString)
        Return res
    End Function
End Class
