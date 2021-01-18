Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient
Imports GlobalStaffingCrypto

Public Class Wallets
    Inherits PageBase

    Public TotalBalance As String
    Public securityType As String
    Public isMobile As Boolean = False
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            securityType = SessionBasket.CurrentVisitor.User.SecurityType

            Dim myBrowserCaps As System.Web.HttpBrowserCapabilities = Request.Browser
            isMobile = myBrowserCaps.IsMobileDevice

            Dim html As New StringBuilder
            If Page.IsPostBack = False Then
                html.Append("<div class='row wallets_wrp'>")
                html.Append("   <div class='col col-12 col-sm-12 col-md-12 col-lg-7'>")
                Dim total As Decimal
                html.Append("<div class='w100 dt mpr'>")
                html.Append("   <div class='dt w100 wallets_topbar scaleInSlight'>")
                html.Append("       <div class='wallets_twrp fl cl mfn mAlignCenter mdn'>")
                html.Append("           <span class='h5 t-6 fl cl mmb-0'>My Accounts</span>")
                'html.Append("       <a href='javascript:void(0)' onclick='redirectStorage(""/Accounts"", ""nw"", 1)' id='butAddNew' data-title='Add Account' class='walletsAddBtn btn btn-primary btn-glow round btn-sm'><svg class='icon-plus-1 mmr-0'><use xlink:href='/content/icons/icons.svg#icon-plus-1'></use></svg><span class='mdn'>Add Account</span></a>")
                html.Append("       </div>")
                For Each W As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                    total += SessionBasket.AvailableFunds(W.Address, W.CoinCode)
                Next
                TotalBalance = FormatCurrency(total)
                html.Append("<div class='walTopTool fr cr mfn mdt mAlignCenter mmt-1 mmb-2 mw100'>")
                'html.Append("<a href='javascript:void(0)' onclick='dashAccPinningAcc()' title='Show Only Pinned Accounts' class='dashPin fr cn ss active'><svg class='icon-pin'><use xlink:href='/Content/icons/icons.svg#icon-pin'></use></svg></a>")
                html.Append("<a href='javascript:void(0)' onclick='dashAccReorder()' title='Dashboard Display Settings' class='dashSort fr cn ss'><svg class='icon-settings svg'><use xlink:href='/Content/icons/icons.svg#icon-settings'></use></svg></a>")
                html.Append("<div class='gsContextMenu hasTitle dashScrope fr cn ss' title='Filter Accounts' onclick='gsContextMenu(this,event); scopeRecheck()'data-customicon>")
                html.Append("   <svg class='icon-filter'><use xlink:href='/content/icons/icons.svg#icon-filter'></use></svg>")
                html.Append("   <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
                html.Append("       <span class='gs_cm_title'>Filter Accounts <a href='javascript:void(0)' onclick='dashFilterAccReset()' class='gs_cm_title_cmnd fr cn small text-default'>Clear all</a></span>")
                html.Append(Join(SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Select(Function(x) "<span class='gs_cm_item' data-bn='" & x.TypeName.ToString.ToLower.Replace(" ", "") & "' onclick=""dashFilterAcc('" & x.TypeName.ToString.ToLower.Replace(" ", "") & "', this)"">" & x.TypeName & "</span>").Distinct.ToArray, " "))
                html.Append("   </div>")
                html.Append("</div>") 'end gsContextMenu
                html.Append("<div class='w_totalAccBln fr cn mfl'><span class='fr cb mfl mcb mdb'>" & TotalBalance & "</span><span class='fr cb muted mfl mcb mdb'>Total Accounts Balance</span></div>")
                If isMobile Then
                    html.Append("<a href='javascript:void(0)' onclick='goToSlide(2)' class='db btn jc-l btn-lg btn-menubg fl cb btn-block m_rtrans_bt' data-ta-arrow='right'>")
                    html.Append("   <span class='m_trans_bbl'>3</span>")
                    html.Append("   <svg class='icon-android-time svg-30'><use xlink:href='/Content/icons/icons.svg#icon-android-time'></use></svg>
                                <div class='text-left'>
                                    <span class='db m_rtrans_l1'>Recent Transactions</span>
                                    <span class='db m_rtrans_l2'>3 New (1 pending)</span>
                                </div>")
                    html.Append("</a>")
                End If
                html.Append("</div>") 'end walTopTool
                html.Append("</div>") 'end wallets_topbar

                html.Append("</div>")

                html.Append("<div class='dashAccountsList'>")
                'OrElse x.Favorite
                '.Where(Function(x) x.Type = eAccountType.IncomeWallet _
                'OrElse x.Type = eAccountType.InterestWalet
                For Each W As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                    html.Append(WalletBox(W))
                Next
                html.Append("</div>")

                html.Append("       <div Class='row wallets'>")


                html.Append("       </div>") 'end row wallets
                html.Append("   </div>") 'end col-7


                html.Append("   <div class='col col-12 col-sm-12 col-md-12 col-lg-5'>")
                If isMobile = False Then ' mobile recent view loads with ajax request walletGetRecent
                    html.Append(RecentTransactions)
                End If

                If SessionBasket.CurrentTheme("").ProfitShareFriendAmount > 0 OrElse SessionBasket.CurrentTheme("").ProfitShareCustomerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID Then
                    Dim stats As DataItem = SessionBasket.ReferralStats
                    html.Append("<div class='referralBox shadow-normal borderRadius bg-white scaleInSlight_3'>")
                    html.Append("   <div class='ref_box_hdr p15 dt w100 shadow_s bg-white borderRadius bbl0 bbr0'>")
                    html.Append("       <span class='p-r db fl cl' style='padding-left:38px;'><img src='/Content/icons/app/gift.svg' class='p-a l-l' width='31' style='top:2px;' /><span class='h6 t-6 db p0 m0'>Referral Payouts</span><span class='db' style='line-height:14px;'>Invite a friend and you'll earn <b>" & SessionBasket.CurrentTheme("").ProfitShareFriendAmount & "%</b> <a class='muted' style='font-size: 11px;' href='javascript:void(0)' onclick='referHelp()'>more info</a></span></span>")
                    html.Append("       <a href='javascript:void(0)' class='btn btn-primary fr cr mdn'>Invite</a>")
                    html.Append("   </div>")
                    html.Append("   <div class='ref_box_stats dt w100 tlf'>")
                    html.Append("       <div class='dtc text-center p-1 py-3'><span class='h5 t-6 db p0 text-warning mb-1'>" & FormatCurrency(stats.Value) & "</span><span class='muted small db'>Pending Payout</span></div>")
                    html.Append("       <div class='dtc text-center p-1 py-3 b-1 bt-0 bb-0 b-whitesmoke'><span class='h5 t-6 db p0 text-success mb-1'>" & FormatCurrency(stats.Value2) & "</span><span class='muted small db'>Lifetime Payouts</span></div>")
                    html.Append("       <div class='dtc text-center p-1 py-3'><span class='h5 t-6 db p0 text-primary mb-1'>" & stats.Value3 & "</span><span class='muted small db'>Number of Referrals</span></div>")
                    html.Append("</div>") 'end ref_box_stats
                    html.Append("</div>") 'end referralBox
                    html.Append("       <a href='javascript:void(0)' class='btn btn-primary dn mdb mt-3'>Invite a Friend</a>")
                End If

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
        params.Add(New SqlParameter("@recCount", 30))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)
        Dim marginB As String = ""
        If DT.Rows.Count > 15 Then
            marginB = "mb-3"
        End If
        html.Append("<span class='h6 t-6 mb-3 db mh5 mAlignCenter scaleInSlight'>Recent Transactions</span>")
        html.Append("<div class='grid_regular w_recenttbl scaleInSlight_2 " & marginB & "'>")
        html.Append(
                    "    <Table Class=""cell-valignMiddle shadow-normal"">" &
                    "        <thead>" &
                    "            <th >Date</th>" &
                    "            <th Class=""d-none d-sm-table-cell"">Account</th>" &
                    "            <th >Recipient</th>" &
                    "            <th Class=""text-right"">Amount</th>" &
                    "        </thead>" &
                    "        <tbody data-show-all=""0"">")
        Dim pending As Boolean = False

        If DT.Rows.Count = 0 Then
            html.Append("<tr><td colspan='4' style='text-align:center;'><span>No Recent Transactions</span></td></tr>")
        Else
            For Each R As DataRow In DT.Rows
                If R("Type") = 9 AndAlso Val(R("fromAmountFiat").ToString) = 0 Then
                    'floating wallet archive transaction
                    Continue For
                End If

                Dim W As Account
                Dim amount As String = ""
                If R("type") = 8 Then 'refund
                    W = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet
                    amount = "<span class='text-primary'>" & FormatCurrency(R("fromAmountFiat").ToString) & "</span>"
                Else
                    W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) String.Compare(x.Address, R("fromWallet").ToString, True) = 0)
                    If W IsNot Nothing Then
                        amount = FormatCurrency(Val(R("fromAmountFiat").ToString)).Replace("$", "-$")
                    Else
                        W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FirstOrDefault(Function(x) String.Compare(x.Address, R("toWallet").ToString, True) = 0)
                        If W IsNot Nothing Then
                            amount = "<span class='text-primary'>" & FormatCurrency(R("fromAmountFiat").ToString) & "</span>"
                        End If
                    End If
                End If
                If W Is Nothing Then
                    Continue For
                End If
                Select Case R("confirmStatus")
                    Case 1, 4, 5, 6, 7, 8
                        pending = True
                    Case Else
                        If pending Then
                            pending = False
                            html.Append("<tr>" &
                                "                <td colspan='4' style='background: #f8f8f9; padding:3px;'><hr style='border-top: 3px solid rgba(0, 0, 0, 0.1); margin-top:0px; margin-bottom:0px;'/></td>" &
                                "           </tr>")
                        End If
                End Select
                html.Append("<tr Class=""gridRow"" onclick=""gridToggleRow(this)"">" &
                    "                <td>" & CDate(R("createDate")).ToShortDateString & "</td>" &
                    "                <td Class= ""d-none d-sm-table-cell"">" & W.DisplayName & "</td>" &
                    "                <td><span Class='w_rcnt_ac_n'>" & LabelMgr.GetText(LabelMgr.eType.Label, R("name").ToString, R("name").ToString) & "</span>" & If(R("description").ToString <> "", "<span class='w_rcnt_ac_v muted smaller'>" & R("description").ToString & "</span>", "") & "</td>" &
                    "                <td Class=""nowrap text-right""" & If(pending, "data-tooltip=""" & SessionBasket.ProcessingState(R, True, False) & """", """") & ">")
                If pending Then
                    html.Append("<span class='w_rcnt_pendinglbl " & If(R("confirmStatus").ToString() = "3", "mr-3", "") & "'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pending") & "</span>")
                    If R("confirmStatus").ToString() = "5" Then
                        html.Append(SessionBasket.ProcessingState(R, True, False))
                    End If
                ElseIf R("confirmStatus").ToString() = "3" Then
                    html.Append("<span class='w_rcnt_pendinglbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancelled") & "</span>")
                End If
                html.Append("           <span class='fr cb'>" & amount & "</span>" &
                    "               </td>" &
                    "           </tr>")

            Next
        End If

        html.Append(
                      "        </tbody>" &
                      "    </table>")
        If DT.Rows.Count > 15 Then
            html.Append("<div class=""AlignCenter p10 rcntTrBtn""><a href=""javascript:void(0)"" class=""btn btn-info btn-xxs round t-6"" onclick=""showMoreRecentTransactions(this)"">See more</a></div>")
        End If
        html.Append("</div>") 'end grid_regular

            Return html.ToString
    End Function

    Private Function WalletBox(W As Account) As String
        Dim U As UserPermission = SessionBasket.CurrentVisitor.ActiveCustomer.Permission
        Dim html As New StringBuilder
        Dim coin = New CryptoCoin With {.CoinCode = W.CoinCode}

        Dim walletBalance = SessionBasket.AvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID, W.Address, W.CoinCode)
        Dim balance As Decimal = walletBalance.availableFiat
        Dim coinBalance As Decimal = Math.Round(CDec(If(coin.isStableCoin, walletBalance.availableFiat, walletBalance.availableCoin)), CryptoCoin.RoundingDigits(W.CoinCode))
        'Dim coin As String = If(W.CoinCode = "USDC", "", " <span class='dsh_coin'>(<img src='/Content/icons/crypto/" & W.CoinCode.ToString.ToLower & ".svg' />" & W.CoinCode & ")</span>")
        Dim coinText As String = "<span class='dsh_coin'><img src='/Content/icons/crypto/" & W.CoinCode.ToString.ToLower & ".svg'/>" & If(coin.isStableCoin, "", " " & coinBalance & " ") & W.CoinCode & "</span>"
        Dim transferLock As String = If(balance > 0, "", " disabled")
        Dim removeLock As String = If(balance < 1, "", " disabled")
        Dim activityURL As String = ""
        Dim blockChainURL As String = ""
        Dim interest As String
        Dim earned As String
        Dim walletIcon As String = "<svg class='icon-wallet-1'><use xlink:href='/Content/icons/icons.svg#icon-wallet-1'></use></svg>"
        Dim wIconClass As String = "checking"
        Dim display As String = "d-none"
        Dim pin As String = "unpinned"
        If W.Favorite OrElse W.Type = eAccountType.InterestWalet OrElse W.Type = eAccountType.IncomeWallet Then
            pin = "pinned"
            display = "dt"
        End If
        If W.Type = eAccountType.InterestWalet Then
            interest = W.InvestAPR & "%"
            earned = "$0"
            walletIcon = "<svg class='icon-trends'><use xlink:href='/Content/icons/icons.svg#icon-trends'></use></svg>"
            wIconClass = "rewardsaccount"
        ElseIf W.PrivateKeyID = "" Then
            interest = "n/a"

            If W.Type = eAccountType.StorageWallet Then
                walletIcon = "<svg class='icon-saving-1'><use xlink:href='/Content/icons/icons.svg#icon-saving-1'></use></svg>"
                wIconClass = "saving"
            End If
        Else
            interest = "0%"
            earned = "n/a"
            If W.Type = eAccountType.StorageWallet Then
                walletIcon = "<svg class='icon-saving-1'><use xlink:href='/Content/icons/icons.svg#icon-saving-1'></use></svg>"
                wIconClass = "saving"
            End If
        End If

        If W.Type = eAccountType.Exchange Then
            walletIcon = "<svg class='icon-plug-app'><use xlink:href='/Content/icons/icons.svg#icon-plug-app'></use></svg>"
            wIconClass = "connector"
            activityURL = ""
        ElseIf W.Type = eAccountType.Bank Then
            walletIcon = "<svg class='icon-bank'><use xlink:href='/Content/icons/icons.svg#icon-bank'></use></svg>"
            wIconClass = "bank"
            activityURL = "/Transactions?aid=" & W.ID
        ElseIf W.Type = eAccountType.DebitCard Then
            walletIcon = "<svg class='icon-card'><use xlink:href='/Content/icons/icons.svg#icon-card'></use></svg>"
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

        If W.PrivateKeyID = "" AndAlso W.Type <> eAccountType.DebitCard Then
            wIconClass &= " readonly"
        End If

        Dim aID As String = ""
        Select Case W.Type
            Case eAccountType.IncomeWallet, eAccountType.InterestWalet, eAccountType.StorageWallet
                aID = "accountW" & W.ID
            Case eAccountType.Exchange
                aID = "accountC" & W.ID
            Case eAccountType.DebitCard
                aID = "accountD" & W.ID
            Case eAccountType.Bank
                aID = "accountB" & W.ID
        End Select

        Dim mobileWalletIcon = ""
        If isMobile Then
            mobileWalletIcon = walletIcon
        End If

        html.Append("    <div Class='dashAcc " & display & " " & wIconClass & " " & pin & "' data-id='" & W.ID & "'>")
        html.Append("        <div Class='walletBox " & wIconClass & "'>")
        html.Append("            <div Class='title-bar dt w100'>")
        html.Append("                <div class='dtc text-left align-vm'>")
        html.Append("                    <div class='w_icon'>" & walletIcon & "</div>")
        html.Append("                    <div Class='fl cn p-r dash_wal_hdr'>")
        If W.Type = eAccountType.StorageWallet OrElse W.Type = eAccountType.IncomeWallet Then
            html.Append("                        <span Class='w_currency'>" & mobileWalletIcon & W.TypeName & " Account</span><div class='df flex-aifs'><a class='edit-wallet-name-icon mdn' href='javascript:void(0)' title='Edit Account Name' onClick='renameWallet(""" & aID & """, """ & W.Name & """, this)'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a><a href='javascript:void(0)' onclick=""showAddressQR('" & W.Address & "','" & blockChainURL.Replace("' target='_blank", "") & "', '<small>" & W.TypeName & " Account</small><br><span class=\'acc_type_" & W.TypeName.ToString.ToLower.Replace(" ", "") & "\' >" & W.DisplayName & "</span>')"" class='w_type'>" & W.DisplayName & "<svg class='icon-angle-down r270'><use xlink:href='/content/icons/icons.svg#icon-angle-down'></use></svg></a></div></span>")
        Else
            html.Append("                        <span Class='w_currency'>" & mobileWalletIcon & W.TypeName & " Account</span><div class='df flex-aifs'><a class='edit-wallet-name-icon mdn' href='javascript:void(0)' title='Edit Account Name' onClick='renameWallet(""" & aID & """, """ & W.Name & """, this)'><svg class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a><a href='" & activityURL & "' class='w_type'>" & W.DisplayName & "<svg class='icon-angle-down r270'><use xlink:href='/content/icons/icons.svg#icon-angle-down'></use></svg></a></div></span>")
        End If
        html.Append("                    </div>")
        If W.Type <> eAccountType.IncomeWallet AndAlso W.Type <> eAccountType.InterestWalet Then
            html.Append("                   <a href='javascript:void(0)' class='dashAccPin' onclick='dashAccPin(" & If(W.Favorite, "false", "true") & ", """ & aID & """, this)' title='" & If(W.Favorite, "Unpin From Dashboard", "Pin to Dashboard") & "'>")
            html.Append("                       <svg class='icon-pin'><use xlink:href='/Content/icons/icons.svg#icon-pin'></use></svg>")
            html.Append("                   </a>")
        End If
        html.Append("                </div>")
        html.Append("                <div Class='dtc align-vm w_top_right " & If(W.PrivateKeyID = "" AndAlso W.Type <> eAccountType.DebitCard, "shows_ro", "") & "'>")

        html.Append("<div class='gsContextMenu fr cn' onclick='gsContextMenu(this,event)'>")
        html.Append("<div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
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

        If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
            'If W.Type <> eAccountType.IncomeWallet AndAlso W.Type <> eAccountType.InterestWalet Then
            '    If W.Favorite Then
            '        html.Append("    <a href='javascript:void(0)' onclick='dashAccPin(false, """ & aID & """, this)' class='gs_cm_item'><svg class='icon-pin'><use xlink:href='/Content/icons/icons.svg#icon-pin'></use></svg> Unpin Account</a>")
            '    Else
            '        html.Append("    <a href='javascript:void(0)' onclick='dashAccPin(true, """ & aID & """, this)' class='gs_cm_item'><svg class='icon-pin'><use xlink:href='/Content/icons/icons.svg#icon-pin'></use></svg> Pin Account</a>")
            '    End If
            'End If

            If W.Type <> eAccountType.Bank AndAlso W.Type <> eAccountType.Exchange AndAlso W.Type <> eAccountType.DebitCard Then
                html.Append("    <a href='" & blockChainURL & "' class='gs_cm_item'><svg class='icon-cube'><use xlink:href='/content/icons/icons.svg#icon-cube'></use></svg> View Blockchain</a>")
            End If


            html.Append("    <a href='javascript:void(0)' onclick='redirectStorage(""/Accounts"", ""editAcc"", """ & aID & """)' class='gs_cm_item'><svg Class='icon-pencil-square-o'><use xlink:href='/content/icons/icons.svg#icon-pencil-square-o'></use></svg> Edit Account</a>")
            If W.Type <> eAccountType.IncomeWallet AndAlso W.Type <> eAccountType.InterestWalet Then
                html.Append("<a class='gs_cm_item text-danger' href=""javascript:void(0)"" data-name='" & W.DisplayName & "' onclick=""walletRemovePre(this, '" & aID & "')"">Remove</a>")
            End If

        End If
        html.Append("</div>")
        html.Append("</div>") 'end gsContextMenu

        If activityURL <> "" Then
            html.Append("                   <a href='" & activityURL & "' class='w_tr_lnk db fr cn'><svg class='icon-table'><use xlink:href='/content/icons/icons.svg#icon-table'></use></svg> Activity</a>")
        End If
        If balance = 0 AndAlso W.Type <> eAccountType.DebitCard Then
            If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
                If W.Type = eAccountType.StorageWallet OrElse W.Type = eAccountType.IncomeWallet Then
                    html.Append("                   <a href='javascript:void(0)' onclick='quickDeposit(""" & W.Address.ToString & """)' class='w_tr_lnk db fr cn'><svg class='icon-plus-1'><use xlink:href='/content/icons/icons.svg#icon-plus-1'></use></svg> Deposit</a>")
                End If
            End If
        Else
            If W.Type = eAccountType.IncomeWallet Then
                If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
                    html.Append("                   <a href='/Pay/Bill' class='w_tr_lnk db fr cn " & transferLock & "'><svg class='icon-plus-1'><use xlink:href='/content/icons/icons.svg#icon-plus-1'></use></svg> Pay Bills</a>")
                End If
            ElseIf W.Type = eAccountType.DebitCard Then
                html.Append("                   <a href='javascript:void(prepareFundCard(this," & W.ID & "))' class='w_tr_lnk db fr cn'><svg class='icon-plus-1'><use xlink:href='/content/icons/icons.svg#icon-plus-1'></use></svg> Fund Card</a>")
            End If
        End If

        html.Append(If(W.PrivateKeyID = "" AndAlso W.Type <> eAccountType.DebitCard, " <span class='w_rdonly ns' data-tooltip='Read-only Account'><svg class='icon-eye'><use xlink:href='/Content/icons/icons.svg#icon-eye'></use></svg></span>", ""))


        html.Append("                </div> ")
        html.Append("            </div>")
        html.Append("            <div Class='wallet-content'>")
        Select Case W.Type
            Case eAccountType.IncomeWallet, eAccountType.StorageWallet
                html.Append("<div class='w_c_bl storage'>")
                html.Append("   <div Class='w_cline'><span class='fl cb w_c_curr t-6'>" & If(walletBalance.availableCoin < 0, "n/a", FormatCurrency(balance)) & "</span>" & coinText & "<span class='fl cb w_c_blnc muted'>Available Balance</span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br storage'>")
                html.Append("                <div Class='w_cline'>     <a href='javascript:void(0)' onclick=""showAddressQR('" & W.Address & "','" & blockChainURL.Replace("' target='_blank", "") & "', '<small>" & W.TypeName & " Account</small><br><span class=\'acc_type_" & W.TypeName.ToString.ToLower.Replace(" ", "") & "\' >" & W.DisplayName & "</span>')"" data-wa='" & W.Address & "' data-tooltip='Show Account Address' class='dashShowAddrbtn'><img src='/Content/icons/app/qr.svg' /></a>        </div>")
                html.Append("</div>")
            Case eAccountType.Bank, eAccountType.DebitCard
                html.Append("<div class='w_c_bl debit'>")
                html.Append("                <div Class='w_cline'><span class='fl cb w_c_curr t-6' id='bankBalance" & W.ID & "'>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", FormatCurrency(balance)) & "</span> <span class='fl cb w_c_blnc muted'>Available Balance</span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br debit'>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb ' id='bankDate" & W.ID & "'>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", W.BalanceLastCheckDt.ToShortDateString) & "</span><span class='fl cb muted'>Last Check</span></div>")
                html.Append("</div>")
            Case eAccountType.Exchange
                html.Append("<div class='w_c_bl exchange'>")
                html.Append("                <div Class='w_cline'><span class='fl cb w_c_curr t-6'>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", FormatCurrency(balance)) & "</span> <span style='padding-left:10px; font-size:14px;' class='muted'>(combined)</span> <span class='fl cb w_c_blnc muted'>Available Balance</span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br exchange'>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb '>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", W.BalanceLastCheckDt.ToShortDateString) & "</span><span class='fl cb muted'>Last Check</span>
                                            " & If(W.BalanceLastError = "", "", "<span class='gridErrorSymb' data-tooltip='" & Left(W.BalanceLastError, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>") & "
                                             </div>")
                html.Append("</div>")
            Case eAccountType.InterestWalet
                html.Append("<div class='w_c_bl interest'>")
                html.Append("                <div Class='w_cline fl cb'><span class='fl cb w_c_curr t-6'>" & FormatCurrency(balance) & "</span><span class='fl cb w_c_blnc muted'>Available Balance</span></div>")
                html.Append("                <div Class='w_cline fl cb'><span class='w_c_blncSml fl cb w_c_curr'>" & FormatCurrency(walletBalance.Total) & "</span><span class='fl cb w_c_blnc muted'>Invested</span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br interest'>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb'>" & W.InvestAPR & "%</span><span class='fl cb muted'>Interest Rate</span></div>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb'>" & FormatCurrency(walletBalance.availableFiat - walletBalance.Total) & "</span><span class='fl cb muted'>Earned Interests</span></div>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb'>" & FormatCurrency(walletBalance.waitingTransaction) & "</span><span class='fl cb muted'>Unpaid Interests</span></div>")
                html.Append("               <div class='w_cline_wide'><span class='w_c_nextpay'><svg class='icon-cw'><use xlink:href='/content/icons/icons.svg#icon-cw'></use></svg> Next Interest Payout: " & New DateTime(Today.Year, Today.Month, 1).AddMonths(1).ToShortDateString & "</span></div>")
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

End Class