Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient

Public Class Wallets
    Inherits PageBase

    Public TotalBalance As String

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Select Case Request.Params("action")
                Case "edit"
                    Response.Clear()
                    Response.Write(BuildEditWalletPopup(Request.Params("id")))
                    Response.End()
                Case "saveWallet"
                    Response.Clear()
                    SaveWallet(Request.Params("id"), Request.Params("txtWalletName"), Request.Params("txtWallet"), Request.Params("txtSecretKey"), Request.Params("chkInvest"))
                    Response.End()
                Case "prepareTransfer"
                    Response.Clear()
                    Response.Write(BuildTransferPopup(Request.Params("id")))
                    Response.End()
                Case "initiateTransfer"
                    Response.Clear()
                    StartTransfer()
                    Response.End()
                Case "removeWallet"
                    Response.Clear()
                    RemoveWallet(Request.Params("id"))
                    Response.End()
            End Select
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If


            Dim html As New StringBuilder
            If Page.IsPostBack = False Then
                html.Append("<div class='row wallets_wrp'>")
                html.Append("   <div class='col col-12 col-sm-12 col-md-12 col-lg-7'>")
                Dim total As Decimal
                html.Append("<div class='col col-12'>")
                html.Append("   <div class='dt w100 wallets_topbar'>")
                html.Append("   <span class='h6 t-6 fl cl'>My Accounts</span>")
                html.Append("   <a href='javascript: Void(0)' id='butAddNew' onclick='walletEdit(this,-1);' data-title='Add Account' class='walletsAddBtn btn btn-primary btn-glow round btn-sm'><svg class='icon-plus-1'><use xlink:href='/content/icons/icons.svg#icon-plus-1'></use></svg>Add Account</a>")
                For Each W As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                    total += SessionBasket.AvailableFunds(W.Address)
                Next
                TotalBalance = FormatCurrency(total)
                html.Append("   <div class='w_totalAccBln fr cr'><span class='fr cb'>" & TotalBalance & "</span><span class='fr cb muted'>Total Accounts Balance</span></div>")
                html.Append("   </div>")
                html.Append("</div>")
                For Each W As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                    html.Append(WalletBox(W))
                Next


                html.Append("       <div Class='row wallets'>")


                html.Append("       </div>") 'end row wallets
                html.Append("   </div>") 'end col-7


                html.Append("   <div class='col col-12 col-sm-12 col-md-12 col-lg-5'>")
                html.Append(RecentTransactions)
                html.Append("   </div>") 'end col-5


                html.Append("</div>") 'end wallets_wrp
                phList.Controls.Add(New LiteralControl(html.ToString))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Function RecentTransactions() As String
        Dim html As New StringBuilder
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@fromDt", Today.AddMonths(-1)))
        params.Add(New SqlParameter("@type", -1))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)
        html.Append("<span class='h6 t-6 mb-3 db'>Recent Transactions</span>")
        html.Append("<div class='grid_regular w_recenttbl shadow-normal'>")
        html.Append(
                    "    <Table Class=""cell-valignMiddle"">" &
                    "        <thead>" &
                    "            <th Class=""d-none d-sm-table-cell"">Date</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Account</th>" &
                    "            <th Class=""d-none d-lg-table-cell"">Recipient</th>" &
                    "            <th Class=""d-none d-lg-table-cell text-right"">Amount</th>" &
                    "        </thead>" &
                    "        <tbody>")
        Dim count As Integer = 0
        For Each R As DataRow In DT.Rows
            Dim W As Account
            Dim amount As String = ""
            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) String.Compare(x.Address, R("fromWallet").ToString, True) = 0)
            If W IsNot Nothing Then
                amount = FormatCurrency(R("fromAmountFiat")).Replace("$", "-$")
            Else
                W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) String.Compare(x.Address, R("toWallet").ToString, True) = 0)
                If W IsNot Nothing Then
                    amount = "<span class='text-primary'>" & FormatCurrency(R("fromAmountFiat")) & "</span>"
                End If
            End If
            If W Is Nothing Then
                Continue For
            End If

            count += 1
            html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                    "                <td>" & CDate(R("createDate")).ToShortDateString & "</td>" &
                    "                <td Class=""d-none d-sm-table-cell"">" & W.DisplayName & "</td>" &
                    "                <td Class=""d-none d-lg-table-cell"">" & R("name").ToString & If(R("description").ToString <> "", "<br/><span class='muted smaller'>" & R("description").ToString & "</span>", "") & "</td>" &
                    "                <td Class=""d-none d-lg-table-cell nowrap text-right"">" & amount & "</td>" &
                    "           </tr>")

            If count > 13 Then
                Exit For
            End If
        Next
        html.Append(
                      "        </tbody>" &
                      "    </table>")
        html.Append("</div>") 'end grid_regular

        Return html.ToString
    End Function

    Private Function WalletBox(W As Account) As String
        Dim html As New StringBuilder

        Dim balance As Decimal = SessionBasket.AvailableFunds(W.Address)
        Dim transferLock As String = If(balance > 0, "", " disabled")
        Dim removeLock As String = If(balance < 1, "", " disabled")
        Dim interest As String
        Dim earned As String
        Dim walletIcon As String = "<svg class='icon-wallet'><use xlink:href='/content/icons/icons.svg#icon-wallet'></use></svg>"
        Dim wIconClass As String = "checking"
        If W.Type = eAccountType.InterestWalet Then
            interest = W.InvestAPR & "%"
            earned = "$0"
            walletIcon = "<svg class='icon-invest'><use xlink:href='/content/icons/icons.svg#icon-invest'></use></svg>"
            wIconClass = "invest"
        Else
            interest = "0%"
            earned = "n/a"
            If W.Type = eAccountType.StorageWallet Then
                walletIcon = "<svg class='icon-saving'><use xlink:href='/content/icons/icons.svg#icon-saving'></use></svg>"
                wIconClass = "saving"
            End If
        End If


        html.Append("    <div Class='col col-12'>")
        html.Append("        <div Class='walletBox " & wIconClass & "'>")
        html.Append("            <div Class='title-bar dt w100'>")
        html.Append("                <div Class='dtc text-left align-vm'>")
        html.Append("                    <div class='w_icon'>" & walletIcon & "</div>")
        html.Append("                    <div Class='fl cn'>")
        html.Append("                        <span Class='w_currency'>" & W.TypeName & " Account</span><a href='/Transactions?w=" & W.Address & "' class='w_type'>" & W.DisplayName & "<svg class='icon-angle-down r270'><use xlink:href='/content/icons/icons.svg#icon-angle-down'></use></svg></a></span>")
        html.Append("                    </div>")
        html.Append("                </div>")
        html.Append("                <div Class='dtc align-vm w_top_right'>")

        html.Append("<div class='gsContextMenu fr cn' onclick='gsContextMenu(this,event)'>")
        html.Append("<div class='gs_cmw animated fadeIn animated-fast'>")
        If W.Type = eAccountType.IncomeWallet Then
            html.Append("    <a href='/Transfer' class='gs_cm_item " & transferLock & "'>Pay Bills</a>")
            html.Append("    <a href='/Deposits' class='gs_cm_item'>Deposit Funds</a>")
            html.Append("    <a href='/GiftCards' class='gs_cm_item'>Buy Gift Cards</a>")
        End If
        html.Append("    <a href='javascript:void(prepareTransfer(this," & W.ID & "))' class='gs_cm_item" & transferLock & "'>Transfer Balance</a>")
        html.Append("    <a href='/Transactions?w=" & W.Address & "' class='gs_cm_item'>Account Activity</a>")
        If W.Type = eAccountType.IncomeWallet Then
            ' html.Append("    <a href='#' class='gs_cm_item disabled'>Lend & Earn Interest</a>")
            html.Append("    <a href='/DepositSchedule' class='gs_cm_item'>Recurring Bank Deposits</a>")
        End If
        html.Append("    <hr>")
        html.Append("    <a href='https://etherscan.io/address/" & W.Address & "' class='gs_cm_item' target='_blank'><svg class='icon-cube'><use xlink:href='/content/icons/icons.svg#icon-cube'></use></svg> View Blockchain</a>")
        html.Append("    <a href='javascript:void(0)' onclick='walletEdit(this, " & W.ID & ")' class='gs_cm_item'><svg Class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg> Edit Account</a>")
        If W.Type = eAccountType.StorageWallet Then
            html.Append("    <a href='javascript:void(0)'  onclick='walletRemovePre(this, " & W.ID & ")' class='gs_cm_item text-danger" & removeLock & "'><svg Class='icon-trash-o text-danger'><use xlink:href='/content/icons/icons.svg#icon-trash-o'></use></svg> Remove Account</a>")
        End If
        html.Append("</div>")
        html.Append("</div>") 'end gsContextMenu

        html.Append("                   <a href='/Transactions?w=" & W.Address & "' class='w_tr_lnk db fr cn'><svg class='icon-table'><use xlink:href='/content/icons/icons.svg#icon-table'></use></svg> Activity</a>")
        If W.Type = eAccountType.IncomeWallet Then
            html.Append("                   <a href='/Transfer' class='w_tr_lnk db fr cn " & transferLock & "'><svg class='icon-plus-1'><use xlink:href='/content/icons/icons.svg#icon-plus-1'></use></svg> Pay Bills</a>")
        End If

        html.Append("                </div> ")
        html.Append("            </div>")
        html.Append("            <div Class='wallet-content'>")
        Select Case W.Type
            Case eAccountType.IncomeWallet, eAccountType.StorageWallet
                html.Append("<div class='w_c_bl'>")
                html.Append("                <div Class='w_cline'><span class='fl cb w_c_curr t-6'>" & FormatCurrency(balance) & "</span><span class='fl cb w_c_blnc muted'>Available Balance</span></div>")
                html.Append("</div>")
                'html.Append("                <div Class='w_cline dt w100'><span class='fl cn muted'>Balance</span><span class='fr cn t-6'>" & FormatCurrency(balance) & "</span></div>")
                'html.Append("                <div Class='w_cline dt w100'><span class='fl cn muted'>Pending Balance</span><span class='fr cn t-6'>$0</span></div>")
                html.Append("<div class='w_c_br'>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb '>" & interest & "</span><span class='fl cb muted'>Interest Rate</span></div>")
                html.Append("</div>")
            Case eAccountType.InterestWalet
                html.Append("<div class='w_c_bl'>")
                html.Append("                <div Class='w_cline fl cb'><span class='fl cb w_c_curr t-6'>" & FormatCurrency(balance) & "</span><span class='fl cb w_c_blnc muted'>Available Balance</span></div>")
                html.Append("                <div Class='w_cline fl cb'><span class='w_c_blncSml fl cb w_c_curr'>$0</span><span class='fl cb w_c_blnc muted'>Invested</span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br'>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb'>" & W.InvestAPR & "%</span><span class='fl cb muted'>Interest Rate</span></div>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb'>$0</span><span class='fl cb muted'>Earned Interests</span></div>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb'>$0</span><span class='fl cb muted'>Unpaid Interests</span></div>")
                html.Append("               <div class='w_cline_wide'><span class='w_c_nextpay'><svg class='icon-cw'><use xlink:href='/content/icons/icons.svg#icon-cw'></use></svg> Next Interest Payout: n/a</span></div>")
                html.Append("</div>")
        End Select
        html.Append("            </div>")

        'html.Append("            <div Class='wallet-action dt w100'>")
        'html.Append("                <a href = 'javascript:void(prepareTransfer(this," & W.ID & "))' Class='btn btn-primary AlignCenter btn-glow-soft wire round btn-wider black'>Transfer</a>")
        'html.Append("            </div>")
        html.Append("        </div>")
        html.Append("    </div>")

        Return html.ToString
    End Function

    Private Function RemoveWallet(ID As Integer) As Boolean
        Dim W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = ID)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", W.ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@typeID", 0))
        params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
        DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)
        SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Remove(W)

        Dim vault As New DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

        If String.IsNullOrEmpty(W.PrivateKeyID) = False Then
            vault.RemoveData(New StorageKey(W.PrivateKeyID))
        End If

        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Return True
    End Function

    Private Function StartTransfer() As Boolean
        Dim errors As New List(Of DataItem)
        Dim amount As Decimal = Request.Params("txtAmount")
        Dim WalletFrom As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params("cboFrom"))
        Dim WalletTo As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params("cboTo"))

        If WalletFrom.ID = WalletTo.ID Then errors.Add(New DataItem With {.ID = "cboTo", .Value = "Cannot transfer money to itself"})
        If errors.Count = 0 Then
            If SessionBasket.AvailableFunds(WalletFrom.Address) < amount Then errors.Add(New DataItem With {.ID = "txtAmount", .Value = "Not Enough Funds"})
        End If

        If errors.Count = 0 Then
            Dim Profile As DataRow = SessionBasket.Profiles.Select("incomingTransfer=1", "id")(0)
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@type", 9))
            params.Add(New SqlParameter("@destinationProfileID", Profile("id")))
            params.Add(New SqlParameter("@fromWallet", WalletFrom.Address))
            params.Add(New SqlParameter("@toWallet", WalletTo.Address))
            params.Add(New SqlParameter("@fromCoinCode", "USDC"))
            params.Add(New SqlParameter("@toCoinCode", "USDC"))
            params.Add(New SqlParameter("@fromAmountFiat", amount))
            params.Add(New SqlParameter("@fromAmount", 0)) 'TODO: coin conversion
            params.Add(New SqlParameter("@confirmStatus", 1))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@transactionSpeeed", 0))


            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim res As DateTime = client.GetEstimatedFinishDate(amount, 1)
            Dim span As New TimeSpan(res.Ticks)
            span = span.Subtract(New TimeSpan(Now.Ticks))
            params.Add(New SqlParameter("@timeToComplete", span.Ticks))


            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
            Dim transactionID As Integer = DT.Rows(0).Item("id")

            SessionBasket.ResetAvailableFunds(WalletFrom.Address)
            Return False
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If

    End Function

    Private Function SaveWallet(ID As Integer, Name As String, Wallet As String, SecretKey As String, AutoInvest As String) As Boolean
        Dim errors As New List(Of DataItem)

        Dim DT As DataTable
        Dim W As Account
        Dim newRecord As Boolean = False
        Dim syncWallet As Boolean = False

        If ID > 0 Then
            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = ID)
        Else
            W = New Account
            W.ID = -1
            W.Type = eAccountType.StorageWallet
            newRecord = True
        End If

        If newRecord AndAlso Wallet.Trim = "" Then errors.Add(New DataItem With {.ID = "txtWallet", .Value = "Wallet Address is required"})
        If newRecord AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.Address = Wallet) IsNot Nothing Then errors.Add(New DataItem With {.ID = "txtWallet", .Value = "This wallet already linked"})
        If newRecord AndAlso SecretKey.Trim = "" Then errors.Add(New DataItem With {.ID = "txtSecretKey", .Value = "Secret Key is required"})

        If errors.Count = 0 Then
            If String.IsNullOrEmpty(SecretKey) = False AndAlso SecretKey <> "< NEW >" Then
                Dim vault As New DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                If ID > 0 Then
                    If String.IsNullOrEmpty(W.PrivateKeyID) = False Then
                        vault.RemoveData(New StorageKey(W.PrivateKeyID))
                    End If
                End If

                Dim temp As IStorageKey = vault.AddString(SecretKey)
                SecretKey = temp.EncodedKey
            End If


            If String.IsNullOrEmpty(Wallet) Then
                Wallet = ""
            ElseIf Wallet.Contains("...") Then
                Wallet = ""
            ElseIf Wallet = "< NEW >" Then
                Dim vault As New DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                Dim newWallet As GlobalStaffingCrypto.NewWallet = GlobalStaffingCrypto.Crypto.CreateWallet
                Dim entryWalletKey As IStorageKey = vault.AddString(newWallet.privateKey)

                Wallet = newWallet.address
                SecretKey = entryWalletKey.EncodedKey
            ElseIf Wallet.Length > 10 AndAlso newRecord = True Then
                syncWallet = True
                Wallet = Wallet.Trim
            End If


            Dim params As List(Of SqlParameter)
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@typeID", W.Type))
            params.Add(New SqlParameter("@name", Name))
            params.Add(New SqlParameter("@investAPR", W.InvestAPR))
            params.Add(New SqlParameter("@autoInvest", AutoInvest))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            If Wallet <> "" Then params.Add(New SqlParameter("@address", Wallet))
            If String.IsNullOrEmpty(SecretKey) = False Then params.Add(New SqlParameter("@privateKeyID", SecretKey))

            DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)
            ID = DT.Rows(0).Item("id") 'refresh if new record

            W.ID = ID
            W.Name = Name
            W.AutoInvest = If(AutoInvest = 1, True, False)
            If Wallet <> "" Then W.Address = Wallet
            If String.IsNullOrEmpty(SecretKey) = False Then
                W.PrivateKeyID = SecretKey
            End If

            If newRecord Then
                SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Add(W)

                If syncWallet Then
                    SessionBasket.ResetExchangeBalances()
                    Dim Z As DataItem = SessionBasket.ExchangeBalances.FirstOrDefault(Function(x) x.ID = "usdcWallet" & W.Address)
                    If Z IsNot Nothing Then
                        Dim plist = New List(Of SqlParameter)
                        plist.Add(New SqlParameter("@id", -1))
                        plist.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                        plist.Add(New SqlParameter("@fromWallet", ""))
                        plist.Add(New SqlParameter("@toWallet", W.Address))
                        plist.Add(New SqlParameter("@fromCoinCode", "USDC"))
                        plist.Add(New SqlParameter("@toCoinCode", "USDC"))
                        plist.Add(New SqlParameter("@fromAmount", Z.Value))
                        plist.Add(New SqlParameter("@toAmount", Z.Value))
                        plist.Add(New SqlParameter("@fromAmountFiat", Z.Value))
                        plist.Add(New SqlParameter("@toAmountFiat", Z.Value))
                        plist.Add(New SqlParameter("@txID", "n/a"))
                        plist.Add(New SqlParameter("@type", 1))
                        plist.Add(New SqlParameter("@confirmStatus", 2))
                        plist.Add(New SqlParameter("@confirmDate", Now))
                        'plist.Add(New SqlParameter("@destinationProfileID", Request.Params(key)))
                        plist.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                        DB.ExecuteDT(CN, "spSaveTransaction", plist.ToArray())

                        SessionBasket.ResetAvailableFunds(W.Address)
                    End If
                End If
            End If

            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor

            Response.Write(WalletBox(W))

            Return True
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If

    End Function

    Private Function BuildEditWalletPopup(ID As String)
        Dim W As Account
        Dim readOnlyMark As String = ""

        If ID <> "-1" AndAlso ID <> "" Then
            W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = ID)
        Else
            W = New Account
            W.ID = -1
            W.Type = eAccountType.StorageWallet
        End If

        If W.Type <> eAccountType.StorageWallet Then
            readOnlyMark = " readonly disabled "
        End If

        Dim wallet As String = ""
        Dim walletButton As String = ""
        If Len(W.Address) > 10 Then
            wallet = Left(W.Address, 5) & " ... " & Right(W.Address, 5)
            walletButton = "<button id='butPrivateToken' data-tooltip='Copy' type='button' onclick='copyTextToClipboard(this,""" & W.Address & """)' class='btn btn-default'><svg class='icon-files'><use xlink:href='/content/icons/icons.svg#icon-files'></use></svg></button>"
        ElseIf W.Address = "" Then
            walletButton = "<button id='butPrivateToken' data-tooltip='Create' type='button' onclick='markNewWallet(this)' class='btn btn-primary ml-1'>NEW</button>"
        End If

        Dim errors As String = ""
        Dim html As New StringBuilder

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Type:</label><div class='col-sm-9'> <input id='txtType' name='txtType' class='form-control' placeholder='Wallet Type' value='" & W.TypeName & "' disabled readonly /> </div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Name:</label><div class='col-sm-9'> <input id='txtWalletName' name='txtWalletName' class='form-control' placeholder='Wallet Name' value='" & W.Name & "' /> </div></div>")
        If W.Type = eAccountType.StorageWallet Then
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Wallet:</label><div class='col-sm-9'> <div class='d-flex'><div class='input_extrabtn'>" & If(wallet.Contains("..."), "<a href='https://etherscan.io/address/" & W.Address & "' target='_blank'><svg class='icon-eye'><use xlink:href='/content/icons/icons.svg#icon-eye'></use></svg>View</a>", "") & "<input type='text' id='txtWallet' name='txtWallet' placeholder='Wallet Address...' class='form-control" & If(wallet.Contains("..."), " mr-1", "") & "' value='" & wallet & "' " & If(wallet.Contains("...") OrElse readOnlyMark <> "", " readonly='readonly' ", "") & "/></div>" & walletButton & "</div> </div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Secret Key:</label><div class='col-sm-9'><input type='text' id='txtSecretKey' name='txtSecretKey' class='form-control' value='' " & readOnlyMark & If(W.PrivateKeyID <> "", "placeholder='< hidden >'", "") & " /></div></div>")
            html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Earn Intrest:</label>")
            html.Append("<div class='col-sm-9'>")
            html.Append("   <div class='modCheckBox mt-1 fl cn'><input type='checkbox' id='chkInvest' onChange='walletAutoEarn()' name='chkInvest' value='0'/><label for='chkInvest'></label></div>")
            html.Append("   <span class='w_editAutoInvest infoEditRowTxt fl cn'>* In Accordance With <a href='javascript:void(0)' onclick='walletAutoEarn(true)'>Terms Of Contract</a></span>")
            'html.Append("<div class='form-group row'><div class='col-sm-12 modCheckBoxesWrp' style='padding-top:0;'>")
            html.Append("</div></div>")
        End If

        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"
    End Function

    Private Function BuildTransferPopup(ID As Integer) As String
        'Dim W As Wallet = SessionBasket.CurrentVisitor.ActiveCustomer.Wallets.FirstOrDefault(Function(x) x.ID = ID)
        Dim errors As String = ""
        Dim html As New StringBuilder

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If
        html.Append("<div class='row gEditPopMainRow'>")
        html.Append("<div class='col-lg-12 col-sm-12'>")

        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>From Account:</label><div class='col-sm-9'><select id='cboFrom' name='cboFrom' class='form-control'><option value=''>Select One</option>")
        For Each X As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
            html.Append("<option value='" & X.ID & "' " & If(X.ID = ID, " selected='selected'", "") & ">" & X.DisplayName & "&nbsp;&nbsp;&nbsp;&nbsp;{ " & FormatCurrency(SessionBasket.AvailableFunds(X.Address)) & " }</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>To Account:</label><div class='col-sm-9'><select id='cboTo' name='cboTo' class='form-control'><option value=''>Select One</option>")
        For Each X As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
            html.Append("<option value='" & X.ID & "'>" & X.DisplayName & "&nbsp;&nbsp;&nbsp;&nbsp;{ " & FormatCurrency(SessionBasket.AvailableFunds(X.Address)) & " }</Option>")
        Next
        html.Append("</select></div></div>")
        html.Append("<div class='form-group row'><Label Class='col-sm-3 col-form-label'>Amount:</label><div class='col-sm-9'>")
        html.Append("<div class='input-group mb-2'><div class='input-group-prepend'><div class='input-group-text'>$</div></div><input type='text' id='txtAmount' name='txtAmount' class='form-control' value='' min='10' step='1'/></div>")
        html.Append("</div></div></div>")


        html.Append("</div>") 'end col-lg-6 col-sm-12
        'html.Append("<div class='col-lg-6 col-sm-12'>")
        'html.Append("</div>") 'end col-lg-6 col-sm-12
        html.Append("</div>") 'end gEditPopMainRow

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "<div class='profileBankAccWrp'></div></form>"

    End Function
End Class