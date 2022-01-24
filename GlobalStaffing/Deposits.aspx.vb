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
    Public wyreAvailable As Boolean = False

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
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
                wyreAvailable = SessionBasket.Apps.Select("exchangeID = " & eExchangeType.SendWyre).Count > 0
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

                                SessionBasket.ResetAvailableFunds(C.ID, C.EntryWallet.Address, "USDC")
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
                                        <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
        html.Append(options2.ToString)
        html.Append("</div></div>")
        html.Append("<select id='switchDepo' class='d-none' onChange='showWallet(this)'>" & options.ToString & "</select>")
        html.Append("</div>")

        phQR.Controls.Add(New LiteralControl(html.ToString))
        phQR.Controls.Add(New LiteralControl(siteDeposits.QRhtml(workingWallet, tempWallet, walletPendingCoin)))

    End Sub

    Private Sub Transactions_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Context.Session.Item("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Dim W As Account
            If Request.Params("wallet") <> "" Then
                W = SessionBasket.CurrentVisitor?.ActiveCustomer?.Accounts.FirstOrDefault(Function(x) x.Address.ToLower = Request.Params("wallet").ToLower)
                If W Is Nothing AndAlso SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet.ToLower = Request.Params("wallet") Then
                    W = New Account With {.Address = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet} ', .CoinCode = "USDC"
                    Dim balances As List(Of DataItem) = SessionBasket.ExchangeBalances
                    Dim item As DataItem = balances?.FirstOrDefault(Function(x) x.ID = "wallet")
                    walletPendingCoin = "Coin Pending: <strong>" & Math.Floor(Val(item?.Value2)) & "</strong>"
                End If
            Else
                If SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
                    W = New Account With {.Address = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet} ', .CoinCode = "USDC"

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

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub
End Class