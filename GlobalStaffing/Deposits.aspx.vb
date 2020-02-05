Imports System.Data.SqlClient

Public Class Deposits
    Inherits PageBase


    Public availDollar As String
    Public availCoin As String
    Public avDollar As String
    Public avCoin As String
    Public pendingDollar As String
    Public pendingCoin As String
    Public maxDollar As Decimal
    Public maxCoin As Decimal
    Public walletPendingCoin As String
    Public tempWallet As String
    Public workingWallet As Account
    Public coinbaseAPI As String = ""

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If Context.Items("ajaxProcessed") = 1 Then
                Exit Sub
            End If

            Master.ClearErrors()

            PopulateVariables()

            If Page.IsPostBack = False Then
                cboHistoryStatus.Items.Add(New ListItem("<any>", ""))
                cboHistoryStatus.Items.Add(New ListItem("Waiting Signature", "1"))
                cboHistoryStatus.Items.Add(New ListItem("Signed", "2"))
                cboHistoryStatus.Items.Add(New ListItem("In-Progress", "3"))
                cboHistoryStatus.Items.Add(New ListItem("Completed", "4"))

                If SessionBasket.CurrentVisitor()?.ActiveCustomer?.APIKey <> "" Then
                    hTabActive.Value = "DepositC"

                    coinbaseAPI = SessionBasket.CurrentVisitor()?.ActiveCustomer?.APIKey

                    If Not SessionBasket.ExchangeBalances()?.FirstOrDefault(Function(x) x.ID = "USD" OrElse x.ID = "USDC")?.Value <> "" Then
                        Master.ShowError("Could not connect to Coinbase")
                    End If
                Else
                    hTabActive.Value = "DepositW"
                    coinbaseAPI = ""
                End If

                txtHistoryFromDate.Text = Now.AddMonths(-1).ToShortDateString
                hChangelly.Value = "<script src=""https://widget.changelly.com/affiliate.js""></script> <iframe src=""https://widget.changelly.com?currencies=gusd,usdt,tusd,dash,bch,bcd,usdt20,xrp,eos,etc,dai,bnb,usdc,btc,eth&from=eth&to=usdc&amount=1&address=" & tempWallet & "&fiat=true&fixedTo=true&theme=deep-purple&merchant_id=yhi3rluo2x2lfdyy&payment_id="" width=""100%"" height=""600"" class=""changelly"" scrolling=""no"" onLoad=""function ce(e){var t=e.target,n=t.parentNode,r=t.contentWindow,o=function(){return r.postMessage({width:n.offsetWidth},V.url)};window.addEventListener(""""resize"""",o),o()};ce.apply(this, arguments);"" style=""min-width: 100%; width: 100px; overflow-y: hidden; border: none"">Cannot load widget</iframe>"
            Else
                If Request("__EVENTTARGET") = "saveDeposit" Then
                    Dim usdc As Integer = Request("__EVENTARGUMENT")
                    Dim type As String = If(optCoinbaseC.Checked, "usdc", "usd")
                    Dim usd As Decimal = usdc * 0.01
                    Dim dtUS As String = Today.ToString("MM.dd.yyyy")
                    Dim dtUA As String = Today.ToString("dd.MM.yyyy")
                    Dim source As Integer = If(type = "usdc", 1, 2)
                    Dim C As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

                    If type = "usd" AndAlso (usdc = 0 OrElse usdc > maxDollar) Then
                        Master.ShowError("Insufficient funds")
                        Exit Sub
                    ElseIf type = "usdc" AndAlso (usdc = 0 OrElse usdc > maxCoin) Then
                        Master.ShowError("Insufficient funds")
                        Exit Sub
                    End If



                    Dim DT As DataTable = DB.ExecuteDT(CN, "spCreateAgreement", New SqlParameter() {New SqlParameter("@customerID", C.ID), New SqlParameter("@amount", usdc), New SqlParameter("@source", source), New SqlParameter("@type", 1)})
                    Dim counter As Integer = DT.Rows(0).Item("counterID")
                    Dim agreementID As Integer = DT.Rows(0).Item("id")

                    Dim url As String = "https://hooks.zapier.com/hooks/catch/12661/ood2vws/?name=" & C.SignerName & "&email=" & C.SignerEmail & "&number=" & counter & "&usd=" & usd & "&usdc=" & usdc & "&dt1=" & dtUA & "&dt2=" & dtUS
                    Dim req As Net.HttpWebRequest = Net.WebRequest.Create(url)
                    req.Method = "GET"
                    Dim res As Net.HttpWebResponse = req.GetResponse()
                    Dim html As String = ""
                    If (req.HaveResponse AndAlso res IsNot Nothing) Then
                        Dim reader As IO.StreamReader = New IO.StreamReader(res.GetResponseStream())
                        Dim sbSource As Text.StringBuilder = New Text.StringBuilder(reader.ReadToEnd())

                        Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
                        Dim o As Object = ser.DeserializeObject(sbSource.ToString)
                        If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                            If CType(o, Generic.Dictionary(Of String, Object))("status") = "success" Then
                                Dim id As String = CType(o, Generic.Dictionary(Of String, Object))("id")

                                DB.ExecuteDT(CN, "spSaveAgreement", New SqlParameter() {New SqlParameter("@id", agreementID), New SqlParameter("@documentID", id), New SqlParameter("@status", 1)})

                                SessionBasket.ResetExchangeBalances()
                                SessionBasket.ResetAvailableFunds(SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address, "USDC")
                                PopulateVariables()

                                Master.ShowInfo("Deposit was initiated successfully")
                            Else
                                Master.ShowError("Signature request failed. Agreement ID" & agreementID)
                            End If
                        Else
                            Master.ShowError("Signature request failed. Agreement ID" & agreementID)
                        End If
                    End If
                    req = Nothing
                    res.Close()
                    res = Nothing
                End If
            End If

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Sub PopulateVariables()
        Dim item As DataItem
        Dim balances As List(Of DataItem) = SessionBasket.ExchangeBalances

        item = balances?.FirstOrDefault(Function(x) x.ID = "USD")
        maxDollar = Val(item?.Value) - Val(item?.Value2)

        If String.IsNullOrEmpty(item?.Value2) = False Then
            availDollar = "Available: " & FormatCurrency(item?.Value) & " / Pending: " & FormatCurrency(item?.Value2)
            avDollar = FormatCurrency(item?.Value)
            pendingDollar = FormatCurrency(item?.Value2)
        Else
            availDollar = "Available: " & FormatCurrency(Val(item?.Value))
            avDollar = FormatCurrency(Val(item?.Value))
            pendingDollar = FormatCurrency(0)
        End If

        item = balances?.FirstOrDefault(Function(x) x.ID = "USDC")
        maxCoin = Math.Floor(Val(item?.Value) - Val(item?.Value2))
        If String.IsNullOrEmpty(item?.Value2) = False Then
            availCoin = "Available: " & Math.Floor(Val(item?.Value)) & " / Pending: " & Math.Floor(Val(item.Value2))
            avCoin = Math.Floor(Val(item?.Value))
            pendingCoin = Math.Floor(Val(item?.Value2))
        Else
            availCoin = "Available: " & Math.Floor(Val(item?.Value))
            avCoin = Math.Floor(Val(item?.Value))
            pendingCoin = 0
        End If

        phQR.Controls.Clear()

        Dim html As New StringBuilder
        Dim options As New StringBuilder
        Dim options2 As New StringBuilder
        Dim current As String = "Select Account"
        Dim entryWallet As String = workingWallet.Address.ToLower
        For Each W As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
            Select Case W.Type
                Case eAccountType.IncomeWallet
                    Dim temp As String
                    If SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
                        temp = SessionBasket.CurrentVisitor?.ActiveCustomer.TempWallet.ToLower
                    Else
                        temp = SessionBasket.CurrentVisitor?.ActiveCustomer.EntryWallet.Address.ToLower
                    End If
                    options2.Append("<span class='gs_cm_item' value='" & temp & "' " & If(temp = entryWallet, " selected ", "") & ">" & W.DisplayName & "</span>")
                    options.Append("<option value='" & temp & "' " & If(temp = entryWallet, " selected ", "") & ">" & W.DisplayName & "</option>")
                    If entryWallet = temp Then
                        current = W.DisplayName
                    End If
                Case eAccountType.StorageWallet
                    options2.Append("<span class='gs_cm_item' value='" & W.Address & "' " & If(W.Address.ToLower = tempWallet, " selected ", "") & ">" & W.DisplayName & "</span>")
                    options.Append("<option value='" & W.Address & "' " & If(W.Address.ToLower = tempWallet, " selected ", "") & ">" & W.DisplayName & "</option>")
                    If W.Address.ToLower = tempWallet Then
                        current = W.DisplayName
                    End If
            End Select
        Next

        html.Append("<div class='boxHeader_wPointer'>")
        html.Append("<span class='db text-center t-6 depoSw_lbl'>Select Account</span>")
        html.Append("<div class='gsContextMenu depositSwitch' onclick='gsContextMenu(this,event)' data-dropdown data-update='switchDepo'>
                                        <span>" & current & "</span>
                                        <div Class='gs_cmw animated fadeIn animated-fast'>")
        html.Append(options2.ToString)
        html.Append("</div></div>")
        html.Append("<select id='switchDepo' class='d-none' onChange='showWallet(this)'>" & options.ToString & "</select>")
        html.Append("</div>")

        phQR.Controls.Add(New LiteralControl(html.ToString))
        phQR.Controls.Add(New LiteralControl(QRhtml))
    End Sub

    Private Function QRhtml() As String
        Dim html As String =
        "<div Class='depoQRPopup'>" &
        "    <span Class='h6 t-6 mb-1 db'>Deposit " & workingWallet.CoinCode & " only!</span>" &
        "   <span class='qrDepoInst'>To deposit, scan the QR-code or use the payment address.</span>" &
        "    <span Class='qrDepoInst'>Use <a href='javascript:void(0)' class='t-6' onclick='exchangeDeposit()'>Exchange & Depost</a> to deposit any other currency.</span>" &
        "    <div id ='divQRCode' class='divQRCode'><img id='cQi' src='/?action=qrimg' width='205' height='205'/></div>" &
        "    <div class='qrDepoInfo'>" &
        "        <span class='qrDepoAddressTtl'>" &
        "            <b id='pAddLbl' data-text='Payment Address'>Payment Address</b>" &
        "            <a href='https://etherscan.io/address/" & tempWallet & "' class='link-icon' target='_blank'><svg class='icon-wallet-money'><use xlink:href='/content/icons/icons.svg#icon-wallet-money'></use></svg>Open Wallet</a>" &
        "        </span>" &
        "           <div class='qrinput_clip_wrp'><input id='divAddress' class='qrDepoAddress' value='" & tempWallet & "' onclick='selectAll()' readonly /><a href='javascript:void(0)' onclick=""copyTextToClipboard(this,'" & tempWallet & "')""><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></a></div>" &
        "    </div>" &
        "    <div Class='dep_wallet_pending d-block w100'>" &
        "        <span> " & walletPendingCoin & "</span>" &
        "    </div>" &
        "</div>"

        Return html
    End Function

    Private Sub Transactions_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Context.Session.Item("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim W As Account
            If Request.Params("wallet") <> "" Then
                W = SessionBasket.CurrentVisitor?.ActiveCustomer?.Accounts.FirstOrDefault(Function(x) x.Address.ToLower = Request.Params("wallet").ToLower)
                If W Is Nothing AndAlso SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet.ToLower = Request.Params("wallet") Then
                    W = New Account With {.Address = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet, .CoinCode = "USDC"}
                    Dim balances As List(Of DataItem) = SessionBasket.ExchangeBalances
                    Dim item As DataItem = balances?.FirstOrDefault(Function(x) x.ID = "wallet")
                    walletPendingCoin = "Coin Pending: <strong>" & Math.Floor(Val(item?.Value2)) & "</strong>"
                End If
            Else
                If SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
                    W = New Account With {.Address = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet, .CoinCode = "USDC"}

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



            If Request.Params("action") <> "" Then
                'ajax logic

                Select Case Request.Params("action")
                    Case "search"
                        Dim html As String = Search()
                        Controls.Clear()
                        Response.Clear()
                        Response.Write(html)
                    Case "renderhtml"
                        Controls.Clear()
                        Response.Clear()
                        Response.Write(QRhtml)
                        Response.End()
                End Select

                Context.Items("ajaxProcessed") = 1
                Exit Sub
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Function Search() As String
        Dim html As New StringBuilder
        Dim totalMoney As Decimal
        Dim totalTransactions As Integer


        html.AppendLine("<div class='trans_resultsHead'>")
        html.Append("<div class='trans_resLine left'><span><span class='muted'>Total</span> ~totalMoney~</span></div>")
        html.Append("<div class='trans_resLine left'><span><span class='muted'>Transactions</span> ~totalTransactions~</span></div>")
        html.AppendLine("</div>")

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        If Request.Params(FindKey("txtHistoryFromDate")) <> "" Then params.Add(New SqlParameter("@fromDt", Request.Params(FindKey("txtHistoryFromDate"))))
        If Request.Params(FindKey("txtHistoryToDate")) <> "" Then params.Add(New SqlParameter("@toDt", Request.Params(FindKey("txtHistoryToDate"))))
        If Request.Params(FindKey("cboHistoryStatus")) <> "" Then params.Add(New SqlParameter("@status", Request.Params(FindKey("cboHistoryStatus"))))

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
                status &= "<span class='gridErrorSymb' data-tooltip='" & Left(R("lastError").ToString, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
            End If

            html.Append("<tr Class="" gridRow"" onclick="" gridToggleRow(this)"">" &
                    "                <td>" & CDate(R("createDate")).ToShortDateString & " " & CDate(R("createDate")).ToShortTimeString & "</td>" &
                    "                <td Class="" text-center d-none d-lg-table-cell"">" & status & "</td>" &
                    "                <td Class="" text-center d-none d-lg-table-cell"">" & FormatCurrency(R("amount")) & "</td>" &
                    "                <td Class="" text-center d-none d-lg-table-cell nowrap"">" & If(R("source") = 1 OrElse R("source") = 2, "Coinbase", "Wallet") & "</td>" &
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

    End Function
End Class