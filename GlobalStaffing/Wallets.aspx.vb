Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient
Imports GlobalStaffingCrypto

Public Class Wallets
    Inherits PageBase

    Public TotalBalance As String
    Public securityType As String

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            Select Case Request.Params("action")
                Case "edit"
                    Response.Clear()
                    'Response.Write(BuildEditWalletPopup(Request.Params("id")))
                    Response.End()
                Case "saveWallet"
                    Response.Clear()
                    'SaveWallet(Request.Params("id"), Request.Params("txtWalletName"), Request.Params("txtWallet"), Request.Params("txtSecretKey"), Request.Params("chkInvest"))
                    Response.End()
                Case "prepareTransfer"
                    Response.Clear()
                    Response.Write(BuildTransferPopup(Request.Params("id")))
                    Response.End()
                Case "prepareFundCard"
                    Response.Clear()
                    Response.Write(BuildFundCardPopup(Request.Params("id")))
                    Response.End()
                Case "initiateFundCard"
                    Response.Clear()
                    FundCard()
                    Response.End()
                Case "validate"
                    Response.Clear()
                    StartTransferValidate()
                    Response.End()
                Case "initiateTransfer"
                    Response.Clear()
                    StartTransfer()
                    Response.End()
                Case "removeWallet"
                    Response.Clear()
                    RemoveWallet(Request.Params("id"))
                    Response.End()
                Case "calcTransferAmount"
                    Response.Clear()
                    CalcTransferAmount()
                    Response.End()
                Case "forceBalanceRefresh"
                    Response.Clear()
                    ForceBalanceRefresh()
                    Response.End()
                Case "sort"
                    Response.Clear()
                    SortAccounts()
                    Response.End()
                Case "saveFeeReplenish"
                    Response.Clear()
                    SaveFeeReplenish()
                    Response.End()
                Case "editFeeReplenish"
                    Response.Clear()
                    Response.Write(BuildFeeReplenishmentPopup)
                    Response.End()
            End Select
            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

            securityType = SessionBasket.CurrentVisitor.User.SecurityType

            Dim html As New StringBuilder
            If Page.IsPostBack = False Then
                html.Append("<div class='row wallets_wrp'>")
                html.Append("   <div class='col col-12 col-sm-12 col-md-12 col-lg-7'>")
                Dim total As Decimal
                html.Append("<div class='w100 dt mpr mmt--1 mmb-1'>")
                html.Append("   <div class='dt w100 wallets_topbar'>")
                html.Append("   <div class='wallets_twrp fl cl mmt-1'>")
                html.Append("       <span class='h5 t-6 fl cl mmb-0'>My Accounts</span>")
                'html.Append("       <a href='javascript:void(0)' onclick='redirectStorage(""/Accounts"", ""nw"", 1)' id='butAddNew' data-title='Add Account' class='walletsAddBtn btn btn-primary btn-glow round btn-sm'><svg class='icon-plus-1 mmr-0'><use xlink:href='/content/icons/icons.svg#icon-plus-1'></use></svg><span class='mdn'>Add Account</span></a>")
                html.Append("   </div>")
                For Each W As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                    total += SessionBasket.AvailableFunds(W.Address, W.CoinCode)
                Next
                TotalBalance = FormatCurrency(total)
                html.Append("<a href='javascript:void(0)' onclick='dashAccReorder()' title='Reorder Accounts' class='dashSort fr cn ss'><svg class='icon-sort'><use xlink:href='/content/icons/icons.svg#icon-sort'></use></svg></a>")
                html.Append("<div class='gsContextMenu hasTitle dashScrope fr cn ss' title='Filter Accounts' onclick='gsContextMenu(this,event); dashAccReorder(false)'data-customicon>")
                html.Append("   <svg class='icon-filter'><use xlink:href='/content/icons/icons.svg#icon-filter'></use></svg>")
                html.Append("<div class='gs_cmw animated fadeIn animated-fast'>")
                html.Append("<span class='gs_cm_title'>Filter Accounts <a href='javascript:void(0)' onclick='dashFilterAccReset()' class='fr cn small text-default'>Clear all</a></span>")
                html.Append(Join(SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Where(Function(x) x.Type = eAccountType.IncomeWallet OrElse x.Type = eAccountType.InterestWalet OrElse x.Favorite).Select(Function(x) "<span class='gs_cm_item' data-bn='" & x.TypeName.ToString.ToLower.Replace(" ", "") & "' onclick=""dashFilterAcc('" & x.TypeName.ToString.ToLower.Replace(" ", "") & "', this)"">" & x.TypeName & "</span>").Distinct.ToArray, " "))
                html.Append("       </div>")
                html.Append("</div>") 'end gsContextMenu
                html.Append("   <div class='w_totalAccBln fr cn'><span class='fr cb mfr mcb mdb'>" & TotalBalance & "</span><span class='fr cb muted mfr mcb mdb'>Total Accounts Balance</span></div>")
                html.Append("   </div>")
                html.Append("</div>")

                html.Append("<div class='dashAccountsList'>")
                For Each W As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Where(Function(x) x.Type = eAccountType.IncomeWallet _
                                                                                                            OrElse x.Type = eAccountType.InterestWalet _
                                                                                                            OrElse x.Favorite)
                    html.Append(WalletBox(W))
                Next
                html.Append("</div>")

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

    Private Sub SortAccounts()
        Dim changed As Boolean = False
        Dim prevOrder As Integer = 0
        Dim idOrder As String() = Split(Request.Params("ids"), ",")

        Try
            With SessionBasket.CurrentVisitor.ActiveCustomer
                Dim list As List(Of Account) = .Accounts.Where(Function(x) x.Type = eAccountType.IncomeWallet _
                                                                            OrElse x.Type = eAccountType.InterestWalet _
                                                                            OrElse x.Favorite).ToList
                For counter As Integer = 0 To idOrder.Count - 1
                    Dim W As Account = list(counter)
                    If W.ID <> idOrder(counter) Then
                        Dim z As Integer = counter
                        W = .Accounts.FirstOrDefault(Function(x) x.ID = idOrder(z))
                        W.DisplayOrder = prevOrder + 1
                        changed = True

                        Dim params As List(Of SqlParameter)
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", W.ID))
                        params.Add(New SqlParameter("@customerID", .ID))
                        params.Add(New SqlParameter("@displayOrder", W.DisplayOrder))
                        DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)
                    End If
                    prevOrder = W.DisplayOrder
                Next

                If changed Then
                    .Accounts.Sort()
                    SessionBasket.Visitor.IsDirty = True
                    SessionBasket.Visitor = SessionBasket.Visitor
                End If
            End With
        Catch ex As Exception
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(ex.ToString))
            Response.StatusCode = 300
        End Try


    End Sub

    Private Function FundCard() As String
        If SessionBasket.IsAuthenticated(Request, Response) = False Then
            Return False
        End If

        Dim Profile As DataRow = GetProfile()

        Dim DT As DataTable
        Dim params As List(Of SqlParameter)

        Dim PublicInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
        Dim PrivateInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}

        Dim totalAmount As Decimal = Request.Params("txtAmount")
        'Dim allFees As Dictionary(Of String, Decimal) = SessionBasket.GetTransferFee(Profile("id"), 0)
        'Dim fees As Decimal = Math.Max(allFees("NetworkFee"), allFees("MinFee"))


        PrivateInvoice.AddressID = Profile.Item("addressID")
        PrivateInvoice.ExchangeFee = 0
        PrivateInvoice.NetworkFee = 0
        Dim newItem As New InvoiceItem
        newItem.Item = Profile("name")
        newItem.Price = totalAmount
        newItem.Qty = 1
        newItem.Description = ""
        PrivateInvoice.Items.Add(newItem)


        PublicInvoice.AddressID = Profile.Item("publicAddressID")
        PublicInvoice.ExchangeFee = 0 'Request.Params("hExchangeFee")
        PublicInvoice.NetworkFee = 0 'Request.Params("hNetworkFee")
        newItem = New InvoiceItem
        newItem.Item = Profile("name")
        newItem.Price = totalAmount
        newItem.Qty = 1
        newItem.Description = ""
        PublicInvoice.Items.Add(newItem)



        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", 0))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@type", 5))
        params.Add(New SqlParameter("@destinationProfileID", Profile("id")))
        params.Add(New SqlParameter("@fromWallet", SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address))
        params.Add(New SqlParameter("@toWallet", Profile("destinationWallet").ToString))
        params.Add(New SqlParameter("@fromCoinCode", "USDC"))
        params.Add(New SqlParameter("@toCoinCode", Profile("toCoinCode").ToString))
        params.Add(New SqlParameter("@fromAmountFiat", totalAmount))
        params.Add(New SqlParameter("@fromAmount", 0))
        params.Add(New SqlParameter("@confirmStatus", 1))
        params.Add(New SqlParameter("@confirmDate", Now))
        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@transactionSpeeed", 0))
        params.Add(New SqlParameter("@estimateFee", Request.Params("hFee")))



        DT = DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
        Dim transactionID As Integer = DT.Rows(0).Item("id")

        PrivateInvoice.Save(CN, 1, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
        PublicInvoice.Save(CN, 2, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)

        Return True
    End Function
    Private Function GetProfile() As DataRow
        Dim WalletFrom As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params("cboFrom"))
        Dim WalletTo As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params("cboTo"))

        Dim rows As DataRow()
        Dim defaultProfile As String = "BitPay Debit " & WalletTo.DisplayName
        rows = SessionBasket.Profiles.Select("name='" & defaultProfile & "'")

        If rows.Count > 0 Then
            Return rows(0)
        Else
            Dim App As DataRow = SessionBasket.Apps.Select("id = " & WalletTo.AppID)(0)

            Dim privateAddressID As Integer = 0
            Dim publicAddressID As Integer = 0
            Dim params As List(Of SqlParameter)
            Dim DT As DataTable
            Dim addressCreated As Boolean = False

            rows = SessionBasket.Addresses.Select("type=1 and name = 'BitPay Debit'")
            If rows.Count > 0 Then
                privateAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", "BitPay Debit"))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", "BitPay Debit"))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 1))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                privateAddressID = DT.Rows(0).Item("id")
                addressCreated = True
            End If

            rows = SessionBasket.Addresses.Select("type=2 and name = 'BitPay Debit'")
            If rows.Count > 0 Then
                publicAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", "BitPay Debit"))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", "BitPay Debit"))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 2))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                publicAddressID = DT.Rows(0).Item("id")
                addressCreated = True
            End If

            If addressCreated Then
                SessionBasket.Addresses = Nothing
            End If


            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@name", defaultProfile))
            params.Add(New SqlParameter("@description", ""))
            params.Add(New SqlParameter("@AddressID", privateAddressID))
            params.Add(New SqlParameter("@PublicAddressID", publicAddressID))
            params.Add(New SqlParameter("@Type", 4))
            params.Add(New SqlParameter("@destinationWallet", "DebitCard:" & App("cardExternalID") & ":" & App("apiKey")))
            params.Add(New SqlParameter("@toCoinCode", "USDC"))
            params.Add(New SqlParameter("@useIntermediate", 1))
            params.Add(New SqlParameter("@versionStamp", DBNull.Value))

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            ID = DT.Rows(0).Item("id")

            SessionBasket.Profiles = Nothing
            rows = SessionBasket.Profiles.Select("id=" & ID)
            Return rows(0)
        End If
    End Function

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
        Dim pending As Boolean = False

        If DT.Rows.Count = 0 Then
            html.Append("<tr><td colspan='4' style='text-align:center;'><span>No Recent Transactions</span></td></tr>")
        Else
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
                Select Case R("confirmStatus")
                    Case 1, 4, 5
                        pending = True
                    Case Else
                        If pending Then
                            pending = False
                            html.Append("<tr>" &
                                "                <td colspan='4' style='background: #f8f8f9; padding:3px;'><hr style='border-top: 3px solid rgba(0, 0, 0, 0.1); margin-top:0px; margin-bottom:0px;'/></td>" &
                                "           </tr>")
                        End If
                End Select
                count += 1
                html.Append("<tr Class=""gridRow " & If(pending, "pending", "") & """ onclick=""gridToggleRow(this)"">" &
                    "                <td>" & CDate(R("createDate")).ToShortDateString & "</td>" &
                    "                <td Class=""d-none d-sm-table-cell"">" & W.DisplayName & "</td>" &
                    "                <td Class=""d-none d-lg-table-cell"">" & R("name").ToString & If(R("description").ToString <> "", "<br/><span class='muted smaller'>" & R("description").ToString & "</span>", "") & "</td>" &
                    "                <td Class=""d-none d-lg-table-cell nowrap text-right""><span>" & amount & "</span></td>" &
                    "           </tr>")

                If count > 13 Then
                    Exit For
                End If
            Next
        End If

        html.Append(
                      "        </tbody>" &
                      "    </table>")
        html.Append("</div>") 'end grid_regular

        Return html.ToString
    End Function

    Private Function WalletBox(W As Account) As String
        Dim U As UserPermission = SessionBasket.CurrentVisitor.ActiveCustomer.Permission
        Dim html As New StringBuilder

        Dim balance As Decimal = SessionBasket.AvailableFunds(W.Address, W.CoinCode)
        'Dim coin As String = If(W.CoinCode = "USDC", "", " <span class='dsh_coin'>(<img src='/Content/icons/crypto/" & W.CoinCode.ToString.ToLower & ".svg' />" & W.CoinCode & ")</span>")
        Dim coin As String = "<span class='dsh_coin'><img src='/Content/icons/crypto/" & W.CoinCode.ToString.ToLower & ".svg'/>" & W.CoinCode & "</span>"
        Dim transferLock As String = If(balance > 0, "", " disabled")
        Dim removeLock As String = If(balance < 1, "", " disabled")
        Dim activityURL As String = ""
        Dim blockChainURL As String
        Dim interest As String
        Dim earned As String
        Dim walletIcon As String = "<svg class='icon-wallet'><use xlink:href='/content/icons/icons.svg#icon-wallet'></use></svg>"
        Dim wIconClass As String = "checking"
        If W.Type = eAccountType.InterestWalet Then
            interest = W.InvestAPR & "%"
            earned = "$0"
            walletIcon = "<svg class='icon-invest'><use xlink:href='/content/icons/icons.svg#icon-invest'></use></svg>"
            wIconClass = "moneymarket"
        ElseIf W.PrivateKeyID = "" Then
            interest = "n/a"
        Else
            interest = "0%"
            earned = "n/a"
            If W.Type = eAccountType.StorageWallet Then
                walletIcon = "<svg class='icon-saving'><use xlink:href='/content/icons/icons.svg#icon-saving'></use></svg>"
                wIconClass = "saving"
            End If
        End If

        If W.Type = eAccountType.Exchange Then
            wIconClass = "connector"
            activityURL = ""
        ElseIf W.Type = eAccountType.Bank Then
            wIconClass = "bank"
            activityURL = "/Transactions?aid=" & W.ID
        ElseIf W.Type = eAccountType.DebitCard Then
            activityURL = "/Transactions?aid=" & W.ID
            wIconClass = "debitcard"
        ElseIf W.PrivateKeyID <> "" Then
            activityURL = "/Transactions?w=" & W.Address
            If W.CoinCode = "BTC" Then
                blockChainURL = "https://www.blockchain.com/btc/address/" & W.Address & "' target='_blank"
            Else
                blockChainURL = "https://etherscan.io/address/" & W.Address & "' target='_blank"
            End If
        Else
            If W.CoinCode = "BTC" Then
                activityURL = "https://www.blockchain.com/btc/address/" & W.Address & "' target='_blank"
            Else
                activityURL = "https://etherscan.io/address/" & W.Address & "' target='_blank"
            End If
            blockChainURL = activityURL
        End If

        html.Append("    <div Class='dashAcc w100 dt " & wIconClass & "' data-id='" & W.ID & "'>")
        html.Append("        <div Class='walletBox " & wIconClass & "'>")
        html.Append("            <div Class='title-bar dt w100'>")
        html.Append("                <div Class='dtc text-left align-vm'>")
        html.Append("                    <div class='w_icon'>" & walletIcon & "</div>")
        html.Append("                    <div Class='fl cn'>")
        html.Append("                        <span Class='w_currency'>" & W.TypeName & " Account</span><a href='" & activityURL & "' class='w_type'>" & W.DisplayName & "<svg class='icon-angle-down r270'><use xlink:href='/content/icons/icons.svg#icon-angle-down'></use></svg></a></span>")
        html.Append("                    </div>")
        html.Append("                </div>")
        html.Append("                <div Class='dtc align-vm w_top_right'>")

        html.Append("<div class='gsContextMenu fr cn' onclick='gsContextMenu(this,event)'>")
        html.Append("<div class='gs_cmw animated fadeIn animated-fast'>")
        Dim countTopLinks As Integer = 0

        If W.Type = eAccountType.IncomeWallet Then
            If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
                html.Append("    <a href='/Pay/Bill' class='gs_cm_item " & transferLock & "'>Pay Bills</a>")
                html.Append("    <a href='javascript:void(0)' onclick='quickDeposit(""" & W.Address.ToString & """)' class='gs_cm_item'>Deposit Funds</a>")
                html.Append("    <a href='/Pay/Withdraw' class='gs_cm_item " & transferLock & "'>Withdraw</a>")
                countTopLinks += 1
            End If
            If SessionBasket.CurrentVisitor.User.SuperUser OrElse (U.AllowProfiles AndAlso U.AllowTransfer) Then
                html.Append("    <a href='/GiftCards' class='gs_cm_item'>Buy Gift Cards</a>")
                countTopLinks += 1
            End If
        ElseIf W.Type = eAccountType.StorageWallet Then
            html.Append("    <a href='javascript:void(0)' onclick='quickDeposit(""" & W.Address.ToString & """)' class='gs_cm_item'>Deposit Funds</a>")
            countTopLinks += 1
        End If

        If (SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer) AndAlso W.IsTransferAllowed Then
            html.Append("    <a href='javascript:void(prepareTransfer(this," & W.ID & "))' class='gs_cm_item" & transferLock & "'>Transfer Funds</a>")
            countTopLinks += 1
        ElseIf (SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer) AndAlso W.Type = eAccountType.DebitCard Then
            html.Append("    <a href='javascript:void(prepareFundCard(this," & W.ID & "))' class='gs_cm_item'>Fund Card</a>")
            countTopLinks += 1
        End If

        If activityURL <> "" Then
            html.Append("    <a href='" & activityURL & "' class='gs_cm_item'>Account Activity</a>")
            countTopLinks += 1
        End If
        If W.Type = eAccountType.IncomeWallet Then
            If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowDepositSchedule Then
                html.Append("    <a href='/DepositSchedule' class='gs_cm_item'>Recurring Deposits</a>")
                countTopLinks += 1
            End If
        ElseIf W.Type = eAccountType.Bank Then
            html.Append("    <a href='javascript:void(forceBalanceRefresh(this,""" & W.ID & """))' class='gs_cm_item'><svg class='icon-refresh'><use xlink:href='/content/icons/icons.svg#icon-refresh'></use></svg> Refresh Balance</a>")
            countTopLinks += 1
        End If

        If countTopLinks > 0 Then
            html.Append("    <hr>")
        End If

        If W.Type <> eAccountType.Bank AndAlso W.Type <> eAccountType.Exchange AndAlso W.Type <> eAccountType.DebitCard Then
            html.Append("    <a href='" & blockChainURL & "' class='gs_cm_item'><svg class='icon-cube'><use xlink:href='/content/icons/icons.svg#icon-cube'></use></svg> View Blockchain</a>")
        End If
        If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
            html.Append("    <a href='/Accounts' class='gs_cm_item'><svg Class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg> Edit Account</a>")
        End If
        html.Append("</div>")
        html.Append("</div>") 'end gsContextMenu

        If balance = 0 AndAlso W.Type <> eAccountType.DebitCard Then
            If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
                If W.Type = eAccountType.StorageWallet OrElse W.Type = eAccountType.IncomeWallet Then
                    html.Append("                   <a href='javascript:void(0)' onclick='quickDeposit(""" & W.Address.ToString & """)' class='w_tr_lnk db fr cn'><svg class='icon-plus-1'><use xlink:href='/content/icons/icons.svg#icon-plus-1'></use></svg> Deposit</a>")
                End If
            End If
        Else
            If activityURL <> "" Then
                html.Append("                   <a href='" & activityURL & "' class='w_tr_lnk db fr cn'><svg class='icon-table'><use xlink:href='/content/icons/icons.svg#icon-table'></use></svg> Activity</a>")
            End If
            If W.Type = eAccountType.IncomeWallet Then
                If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
                    html.Append("                   <a href='/Pay/Bill' class='w_tr_lnk db fr cn " & transferLock & "'><svg class='icon-plus-1'><use xlink:href='/content/icons/icons.svg#icon-plus-1'></use></svg> Pay Bills</a>")
                End If
            ElseIf W.Type = eAccountType.DebitCard Then
                html.Append("                   <a href='javascript:void(prepareFundCard(this," & W.ID & "))' class='w_tr_lnk db fr cn'><svg class='icon-plus-1'><use xlink:href='/content/icons/icons.svg#icon-plus-1'></use></svg> Fund Card</a>")
            End If
        End If

        html.Append("                </div> ")
        html.Append("            </div>")
        html.Append("            <div Class='wallet-content'>")
        Select Case W.Type
            Case eAccountType.IncomeWallet, eAccountType.StorageWallet
                html.Append("<div class='w_c_bl'>")
                html.Append("   <div Class='w_cline'><span class='fl cb w_c_curr t-6'>" & FormatCurrency(balance) & "</span>" & coin & "<span class='fl cb w_c_blnc muted'>Available Balance</span></div>")
                If W.Type = eAccountType.IncomeWallet Then
                    html.Append("<div Class='w_cline fl cb avFeeFnd'>
                                    <a href='#' onclick='prepareReplenishSettings(this)' class='btn btn-default btn-xxxs'>Fee Account</a>
                                </div>")
                End If
                html.Append("</div>")
                html.Append("<div class='w_c_br'>")
                html.Append("                <div Class='w_cline'>     <a href='javascript:void(0)' onclick=""showAddressQR('" & W.Address & "', '<small>" & W.TypeName & " Account</small><br><span class=\'acc_type_" & W.TypeName.ToString.ToLower.Replace(" ", "") & "\' >" & W.DisplayName & "</span>')"" data-wa='" & W.Address & "' data-tooltip='Show Account Address' class='dashShowAddrbtn'><img src='/Content/icons/app/qr.svg' /></a>        </div>")
                html.Append("</div>")
            Case eAccountType.Bank, eAccountType.DebitCard
                html.Append("<div class='w_c_bl'>")
                html.Append("                <div Class='w_cline'><span class='fl cb w_c_curr t-6' id='bankBalance" & W.ID & "'>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", FormatCurrency(balance)) & "</span> <span class='fl cb w_c_blnc muted'>Available Balance</span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br'>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb ' id='bankDate" & W.ID & "'>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", W.BalanceLastCheckDt.ToShortDateString) & "</span><span class='fl cb muted'>Last Check</span></div>")
                html.Append("</div>")
            Case eAccountType.Exchange
                html.Append("<div class='w_c_bl'>")
                html.Append("                <div Class='w_cline'><span class='fl cb w_c_curr t-6'>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", FormatCurrency(balance)) & "</span> <span style='padding-left:10px; font-size:14px;' class='muted'>(combined)</span> <span class='fl cb w_c_blnc muted'>Available Balance</span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br'>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb '>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", W.BalanceLastCheckDt.ToShortDateString) & "</span><span class='fl cb muted'>Last Check</span></div>")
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

    Private Function BuildFundCardPopup(ID As Integer) As String
        Dim errors As String = ""
        Dim html As New StringBuilder

        If errors = "" Then
            html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        Else
            html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Oops!</strong><br>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>")
        End If

        html.Append("<svg class='icon-giftcards mSleek_appIcon'><use xlink:href='/content/icons/icons.svg#icon-giftcards'></use></svg>")
        html.Append("<h2 class='mSleek_title'>Fund Debit Card</h2>")
        html.Append("<span class='transferFunds_lbl'>From Account</span>")
        html.Append("<div class='transFunds_noddsel'><span class='tf_bn'>Primary Checking</span><span class='tf_ba'>" & FormatCurrency(SessionBasket.AvailableFunds) & "</span></div>")
        html.Append("<input type='hidden' id='cboFrom' name='cboFrom' value='" & SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.ID & "'/>")

        html.Append("<span class='transferFunds_lbl'>To Account</span>")
        html.Append("<div class='gsContextMenu transferFundsDD to' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboTo'>")
        Dim toOpt As String = ""
        Dim toOpt2 As String = ""
        Dim selected As String = "Select account"
        For Each X As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
            If X.Type = eAccountType.DebitCard Then
                toOpt &= "<option value='" & X.ID & "' " & If(ID = X.ID, " selected ", "") & " data-view=''>" & X.DisplayName & "</Option>"
                toOpt2 &= "<span class='gs_cm_item' value='" & X.ID & "'><span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba trans_fund_available'>" & FormatCurrency(SessionBasket.AvailableFunds(X.Address, X.CoinCode)) & "</span></span>"
                If ID = X.ID Then
                    selected = "<span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba'>" & FormatCurrency(SessionBasket.AvailableFunds(X.Address, X.CoinCode)) & "</span>"
                End If
            End If
        Next
        html.Append("<span>" & selected & "</span>")
        html.Append("<div class='gs_cmw animated fadeIn animated-fast'>")
        html.Append(toOpt2)
        html.Append("</div></div>") 'end gs_cmw and gsContextMenu
        html.Append("<select id='cboTo' name='cboTo' class='form-control d-none'><option value disabled>To Account</option>" & toOpt & "</select>")

        html.Append("<span class='transferFunds_lbl'>Amount</span>")
        html.Append("<div class='input_frontSymb'><span>$</span><input type='number' id='txtAmount' name='txtAmount' class='form-control match_context_dd' value='' min='10' step='0.01' onkeydown='calcTransferAmount(this)'/> </div>")
        html.Append("<div id='divAmount'><span class='transferFunds_lbl'>Estimated Total Amount</span><span class='transferFunds_estimate'>$0.00</span></div>")

        html.Append("<input type='hidden' id='cboCurrency' name='cboCurrency' value='USDC'/>")
        html.Append("<input type='hidden' id='hFee' name='hFee' value='0'/>
                    <input type='hidden' name='hTransactionAmount' id='hTransactionAmount' value='0'/>
                     <input type='hidden' id='hFeeReplenish' name='hFeeReplenish' value='0' />")


        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>"
    End Function

    Private Function StartTransferValidate() As Boolean
        Dim errors As New List(Of DataItem)
        Dim amount As Decimal = Val(Request.Params("txtAmount"))
        Dim WalletFrom As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params("cboFrom"))
        Dim WalletTo As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params("cboTo"))

        If WalletFrom.ID = WalletTo.ID Then errors.Add(New DataItem With {.ID = "cboTo", .Value = "Cannot transfer money to itself"})
        If WalletFrom.Type = eAccountType.Exchange AndAlso WalletTo.Type = eAccountType.Exchange Then errors.Add(New DataItem With {.ID = "cboTo", .Value = "Cannot transfer money between Exchanges"})
        If errors.Count = 0 Then
            Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = Request.Params("cboCurrency")).Value
            Dim CoinCurrency = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = coin.ID, .Decimals = Val(coin.Value2), .ContractAddress = coin.Value3}
            Dim usdcAmount As Decimal
            If CoinCurrency.CoinCode = "USDC" Then
                usdcAmount = amount
            Else
                usdcAmount = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, "USDC", amount)).GetAwaiter.GetResult())
            End If

            If SessionBasket.AvailableFunds(WalletFrom.Address, WalletFrom.CoinCode) < amount Then errors.Add(New DataItem With {.ID = "txtAmount", .Value = "Amount is required"})
            If usdcAmount < 11 Then errors.Add(New DataItem With {.ID = "txtAmount", .Value = "Amount must be greater than $10"})
        End If

        If errors.Count = 0 Then
            Return True
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If

    End Function

    Private Function StartTransfer() As Boolean
        If SessionBasket.IsAuthenticated(Request, Response) = False Then
            Return False
        End If

        Dim WalletFrom As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params("cboFrom"))
        Dim WalletTo As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params("cboTo"))

        If StartTransferValidate() Then
            Dim fromAddress As String
            Dim fromCoin As String
            Dim toAddress As String
            Dim toCoin As String

            If WalletFrom.Type = eAccountType.Exchange Then
                fromAddress = "accID:" & WalletFrom.ID
                fromCoin = WalletTo.CoinCode
                toAddress = WalletTo.Address
                toCoin = WalletTo.CoinCode
            ElseIf WalletTo.Type = eAccountType.Exchange Then
                toAddress = "accID:" & WalletTo.ID
                toCoin = WalletFrom.CoinCode
                fromAddress = WalletFrom.Address
                fromCoin = WalletFrom.CoinCode
            Else
                toAddress = WalletTo.Address
                toCoin = WalletTo.CoinCode
                fromAddress = WalletFrom.Address
                fromCoin = WalletFrom.CoinCode
            End If

            Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = Request.Params("cboCurrency")).Value
            Dim CoinCurrency = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = coin.ID, .Decimals = Val(coin.Value2), .ContractAddress = coin.Value3}
            Dim usdcAmount As Decimal
            Dim amount As Decimal = Val(Request.Params("txtAmount"))
            If CoinCurrency.CoinCode = "USDC" Then
                usdcAmount = Val(Request.Params("txtAmount"))
            Else
                usdcAmount = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, "USDC", amount)).GetAwaiter.GetResult())
            End If


            Dim Profile As DataRow = SessionBasket.Profiles.Select("incomingTransfer=1", "id")(0)
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@type", 9))
            params.Add(New SqlParameter("@destinationProfileID", Profile("id")))
            params.Add(New SqlParameter("@fromWallet", fromAddress))
            params.Add(New SqlParameter("@toWallet", toAddress))
            params.Add(New SqlParameter("@fromCoinCode", fromCoin))
            If CoinCurrency.CoinCode = fromCoin Then
                params.Add(New SqlParameter("@fromAmount", amount))
                params.Add(New SqlParameter("@fromAmountFixed", 1))
            ElseIf CoinCurrency.CoinCode = toCoin Then
                params.Add(New SqlParameter("@toAmount", amount))
                params.Add(New SqlParameter("@toAmountFixed", 1))
                params.Add(New SqlParameter("@fromAmount", 0))
            Else
                params.Add(New SqlParameter("@fromAmount", 0))
            End If
            params.Add(New SqlParameter("@fromAmountFiat", usdcAmount))
            params.Add(New SqlParameter("@toCoinCode", toCoin))
            params.Add(New SqlParameter("@confirmStatus", 1))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@transactionSpeeed", 0))


            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim res As DateTime = client.GetEstimatedFinishDate(usdcAmount, 1)
            Dim span As New TimeSpan(res.Ticks)
            span = span.Subtract(New TimeSpan(Now.Ticks))
            params.Add(New SqlParameter("@timeToComplete", span.Ticks))
            params.Add(New SqlParameter("@estimateFee", Val(Request.Params("hFee"))))


            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
            Dim transactionID As Integer = DT.Rows(0).Item("id")

            SessionBasket.ResetAvailableFunds(WalletFrom.Address, WalletFrom.CoinCode)
            Return True
        Else
            Return False
        End If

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

        html.Append("<img src='/Content/icons/app/transfer-icon.svg' alt='Transfer Funds' style='width:45px; height:45px;' class='mSleek_appIcon' />")
        html.Append("<h2 class='mSleek_title'>Transfer Funds</h2>")
        html.Append("<span class='transferFunds_lbl'>From Account</span>")
        html.Append("<div class='gsContextMenu transferFundsDD from' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboFrom'>")
        Dim fromOpt As String = ""
        Dim fromOpt2 As String = ""
        Dim initTitle As String = "Select account"
        Dim fromCurrency As String = ""
        For Each X As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
            If X.IsTransferAllowed Then
                fromOpt &= ("<option value='" & X.ID & "' " & If(X.ID = ID, " selected='selected'", "") & " data-asset='" & X.CoinCode & "' data-av='" & SessionBasket.AvailableFunds(X.Address, X.CoinCode) & "'>" & X.DisplayName & "</Option>")
                fromOpt2 &= ("<span class='gs_cm_item " & If(X.ID = ID, "selected", "") & "' value='" & X.ID & "' ><span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba'>" & FormatCurrency(SessionBasket.AvailableFunds(X.Address, X.CoinCode)) & "</span></span>")
                If X.ID = ID Then
                    fromCurrency = X.CoinCode
                    initTitle = "<span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba'>" & FormatCurrency(SessionBasket.AvailableFunds(X.Address, X.CoinCode)) & "</span>"
                End If
            End If
        Next
        html.Append("<span>" & initTitle & "</span>")
        html.Append("<div Class='gs_cmw animated fadeIn animated-fast'>")
        html.Append(fromOpt2)
        html.Append("</div></div>") 'end gs_cmw and gsContextMenu
        html.Append("<select id='cboFrom' name='cboFrom' class='form-control d-none' onchange='transFundsMaxAmount(); matchOut()'><option value disabled>Select account</option>" & fromOpt & "</select>")

        html.Append("<span class='transferFunds_lbl'>To Account</span>")
        html.Append("<div class='gsContextMenu transferFundsDD to' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboTo'>
            <span>Select account</span>
            <div Class='gs_cmw animated fadeIn animated-fast'>")

        Dim toOpt As String = ""
        For Each X As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
            If X.IsTransferAllowed OrElse X.Type = eAccountType.StorageWallet Then
                If X.IsTransferAllowed Then
                    toOpt &= ("<option value='" & X.ID & "' data-asset='" & X.CoinCode & "' data-view=''>" & X.DisplayName & "</Option>")
                Else
                    toOpt &= ("<option value='" & X.ID & "' data-asset='" & X.CoinCode & "' data-view='view'>" & X.DisplayName & "</Option>")
                End If
                html.Append("<span class='gs_cm_item' value='" & X.ID & "'><span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba trans_fund_available'>" & FormatCurrency(SessionBasket.AvailableFunds(X.Address, X.CoinCode)) & "</span></span>")
            End If
        Next
        html.Append("</div></div>") 'end gs_cmw and gsContextMenu
        html.Append("<select id='cboTo' name='cboTo' class='form-control d-none' onchange='viewOnlyCheck(); matchOut()'><option value disabled>To Account</option>" & toOpt & "</select>")

        html.Append("<span class='viewOnlyWarning d-none'>Transfering to <strong>""view only""</strong> wallet. Funds can't be retrieved.</span>")

        Dim max As String = "<a href='javascript:void(0)' class='btn btn-xxs btn-default transBlncAll' data-tooltip='Transfer all available account funds.' onclick='transBlncAll()'>Max</a>"

        html.Append("<span class='transferFunds_lbl'>Amount</span>")
        'html.Append("<div class='input_frontSymb'><span>$</span><input type='number' id='txtAmount' name='txtAmount' class='form-control match_context_dd' value='' min='10' step='0.01' onkeydown='calcTransferAmount(this)'/> " & max & " </div>")
        Dim dd As String = ""
        For Each Coin As KeyValuePair(Of String, DataItem) In SessionBasket.CurrentVisitor.ActiveCustomer.Coins
            dd &= "<a href='#' class='gs_cm_item' value='" & Coin.Key & "' onclick='setAmountLimits(""" & Coin.Key & """); calcTransferAmount()'>" & Coin.Key & "</a>"
        Next
        dd = "<div class='gsContextMenu transAssetsMenu hasTitle' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboCurrency' data-open-pos='right middle' data-selectclose>
                <span>" & If(fromCurrency <> "", fromCurrency, "USDC") & "</span>
                <div class='gs_cmw animated fadeIn animated-fast transAssetsOpt'>
                    <span class='gs_cm_title'>Select an Asset</span>" & dd & "
                </div>
              </div>"

        html.Append("<div class='mod_input_w_dd AlignCenter fancy match_context_dd'>
                    " & dd & "
                    <input type ='number' name='txtAmount' id='txtAmount' class='form-control text-center req' placeholder='Amount' onkeyup='calcTransferAmount(this)' style='border-left: 1px solid #ced4da;border-radius: 0;background: transparent;'>
                </div>")
        html.Append("<input type='hidden' name='cboCurrency' id='cboCurrency' value='" & fromCurrency & "'/>")
        html.Append("<input type='hidden' name='hFee' id='hFee' value='0'/>
                     <input type='hidden' name='hTransactionAmount' id='hTransactionAmount' value='0'/>
                     <input type='hidden' id='hFeeReplenish' name='hFeeReplenish' value='0' />")
        html.Append("<div id='divAmount'><span class='transferFunds_lbl'>Estimated Total Amount</span><span class='transferFunds_estimate'>$0.00</span></div>")

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>"

    End Function

    Private Function CalcTransferAmount() As Boolean
        Try
            Dim amount As Decimal = Val(Request.Params("txtAmount"))
            Dim WalletFrom As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params("cboFrom"))
            Dim WalletTo As Account = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = Request.Params("cboTo"))



            Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = WalletFrom.CoinCode).Value
            Dim CoinFrom = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = WalletFrom.CoinCode, .Decimals = Val(coin.Value2), .ContractAddress = coin.Value3}

            Dim coinCode As String = If(WalletTo.CoinCode = "USD", "USDC", WalletTo.CoinCode)  'needed for debit Visa card, as its USD
            coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = coinCode).Value
            Dim CoinTo = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = coinCode, .Decimals = Val(coin.Value2), .ContractAddress = coin.Value3}

            coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coins.FirstOrDefault(Function(x) x.Key = Request.Params("cboCurrency")).Value
            Dim CoinCurrency = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = coin.ID, .Decimals = Val(coin.Value2), .ContractAddress = coin.Value3}

            Dim usdcAmount As Decimal
            If CoinCurrency.CoinCode = "USDC" Then
                usdcAmount = Val(Request.Params("txtAmount"))
            Else
                usdcAmount = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, "USDC", Request.Params("txtAmount"))).GetAwaiter.GetResult())
            End If

            Dim profileId As Integer = 0
            If WalletTo.Type = eAccountType.DebitCard Then
                Dim Profile As DataRow = GetProfile()
                profileId = Profile("id")
            End If
            Dim fees As Decimal = SessionBasket.GetTransferFee(
                                        SessionBasket.CurrentVisitor.ActiveCustomer,
                                        WalletFrom,
                                        WalletTo,
                                        profileId,
                                        CoinFrom,
                                        amount,
                                        CoinCurrency,
                                        CoinTo,
                                        usdcAmount,
                                        True)


            Dim output As New Dictionary(Of String, Decimal)

            output.Add("amount", usdcAmount)
            output.Add("fees", fees)
            output.Add("total", usdcAmount + fees)
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(output))

            Return True
        Catch ex As Exception
            Dim errors As New List(Of DataItem)
            errors.Add(New DataItem With {.ID = "txtAmount", .Value = ex.ToString})

            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End Try
    End Function

    Private Function ForceBalanceRefresh() As Boolean
        Try
            Dim ID As Integer = Val(Request.Params("id"))

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", ID))
            params.Add(New SqlParameter("@lastCheckDt", DBNull.Value))
            params.Add(New SqlParameter("@lastError", DBNull.Value))
            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomerAccountBalanceResult", params.ToArray)

            Return True
        Catch ex As Exception
            Master.ShowSystemError(ex)
            Return False
        End Try
    End Function

    Private Function BuildFeeReplenishmentPopup() As String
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

        html.Append("<svg class='icon-credit-card mSleek_appIcon' style='fill:#214ee2;'><use xlink:href='/content/icons/icons.svg#icon-credit-card'></use></svg>
            <h2 Class='mSleek_title'>Fee Replenishment Settings</h2>
            <div>In order to not to delay settlement of transactions, system needs to have available funds in this account, otherwise your transaction may be delayed or rejected.</div>
            <span Class='transferFunds_lbl'>Current Balance: " & formattedBalance & "
            <a href='#' class='btn btn-xxxs btn-default wire round fr cr p-r avFeeFndCrg'>Fund Account</a>
            </span>
            <span Class='transferFunds_lbl'>When Amount drops below</span>
            <div Class='mod_input_w_dd AlignCenter fancy match_context_dd'>
                <input type ='number' name='feeReplenishMin' id='feeReplenishMin' value='" & SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishMin & "' class='form-control text-center req' min='10' step='0.01' style='padding-left:1px; padding-right:60px;' placeholder='Amount'>
            </div>
            <span class='transferFunds_lbl'>Automatically Replinish with</span>
            <div Class='mod_input_w_dd AlignCenter fancy match_context_dd'>
                <input type ='number' name='feeReplenishAmount' id='feeReplenishAmount' value='" & SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishAmount & "' class='form-control text-center req' min='10' step='0.01' style='padding-left:1px; padding-right:60px;' placeholder='Amount' />
            </div>")

        Return "<form name='frmEdit' id='frmEdit'>" & html.ToString & "</form>"
    End Function

    Private Function SaveFeeReplenish() As Boolean
        Response.Clear()
        Dim errors As New List(Of DataItem)
        If Val(Request.Params("feeReplenishMin")) < -5 Then errors.Add(New DataItem With {.ID = "feeReplenishMin", .Value = "Minimum Replenishment cannot be less than -$5"})
        If Val(Request.Params("feeReplenishAmount")) < 10 Then errors.Add(New DataItem With {.ID = "feeReplenishAmount", .Value = "Minimum Replenishment Amount must be at least $10"})

        If errors.Count = 0 Then
            Try
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@feeReplenishMin", Request.Params("feeReplenishMin")))
                params.Add(New SqlParameter("@feeReplenishAmount", Request.Params("feeReplenishAmount")))
                params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@versionStamp", SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp))
                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

                SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp = DT.Rows(0).Item("timeStamp")
                SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishAmount = Request.Params("feeReplenishAmount")
                SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishMin = Request.Params("feeReplenishMin")
                SessionBasket.Visitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor

                Return True
            Catch ex As Exception
                Master.ShowSystemError(ex)
                Return False
            End Try
        Else
            Dim js As New JavaScriptSerializer()
            js.RecursionLimit = 500
            Response.Write(js.Serialize(errors))
            Response.StatusCode = 300
            Return False
        End If

    End Function
End Class