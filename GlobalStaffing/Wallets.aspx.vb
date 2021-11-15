Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient
Imports GlobalStaffingCrypto
Imports System.Globalization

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
            isMobile = myBrowserCaps.IsMobileDevice And Request.UserAgent.ToLower.Contains("ipad") = False And Request.UserAgent.ToLower.Contains("mobile") = True

            Dim html As New StringBuilder
            If Page.IsPostBack = False Then
                html.Append("<div class='row wallets_wrp g-3 g-lg-4 g-xl-5'>")
                html.Append("   <div class='col col-12 col-sm-12 col-md-12 col-lg-7 col-xl-7 col-xxl-7'>")
                Dim total As Decimal
                html.Append("<div class='w100 dt mpr'>")
                html.Append("   <div class='dt w100 wallets_topbar scaleInSlight'>")
                html.Append("       <div class='wallets_twrp fl cl mfn mAlignCenter'>")
                html.Append("           <span class='h5 t-6 fl cl mdn tdn'>My Accounts</span>")
                'html.Append("       <a href='javascript:void(0)' onclick='redirectStorage(""/Accounts"", ""nw"", 1)' id='butAddNew' data-title='Add Account' class='walletsAddBtn btn btn-primary btn-glow round btn-sm'><svg class='icon-plus-1 mme-0'><use xlink:href='/ui/src/content/icons/icons.svg#icon-plus-1'></use></svg><span class='mdn'>Add Account</span></a>")
                html.Append("       </div>")
                For Each W As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                    total += SessionBasket.AvailableFunds(W.Address, W.CoinCode)
                Next
                TotalBalance = FormatCurrency(total)
                html.Append("<div class='walTopTool fr cr'>")
                'html.Append("<a href='javascript:void(0)' onclick='dashAccPinningAcc()' title='Show Only Pinned Accounts' class='dashPin fr cn ss active'><svg class='icon-pin'><use xlink:href='/ui/src/content/icons/icons.svg#icon-pin'></use></svg></a>")
                html.Append("<a href='javascript:void(0)' onclick='dashAccReorder()' title='Dashboard Display Settings' class='dashSort fr cn ss'><svg class='icon-settings svg'><use xlink:href='/ui/src/content/icons/icons.svg#icon-settings'></use></svg></a>")
                html.Append("<div class='gsContextMenu hasTitle dashScrope fr cn ss' title='Filter Accounts' onclick='gsContextMenu(this,event); scopeRecheck()'data-customicon data-keepopen>")
                html.Append("   <svg class='icon-filter'><use xlink:href='/ui/src/content/icons/icons.svg#icon-filter'></use></svg>")
                html.Append("   <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
                html.Append("       <span class='gs_cm_title'>Filter Accounts <a href='javascript:void(0)' onclick='dashFilterAccReset()' class='gs_cm_title_cmnd fr cn small text-default'>Clear all</a></span>")
                html.Append("       <span class='gs_cm_subtitle'>By Type</span>")
                html.Append(Join(SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Select(Function(x) "<span class='gs_cm_item' data-bn='" & x.TypeName.ToString.ToLower.Replace(" ", "") & "' onclick=""dashFilterAcc('" & x.TypeName.ToString.ToLower.Replace(" ", "") & "', this)"">" & x.TypeName & "</span>").Distinct.ToArray, " "))
                html.Append("       <span class='gs_cm_subtitle'>By Currency</span>")
                html.Append(Join(SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Where(Function(x)
                                                                                                Select Case x.Type
                                                                                                    Case eAccountType.IncomeWallet, eAccountType.InterestWalet, eAccountType.StorageWallet
                                                                                                        Return True
                                                                                                    Case Else
                                                                                                        Return False
                                                                                                End Select
                                                                                            End Function).Select(Function(x) "<span class='gs_cm_item' data-bn='" & x.CoinCode.ToLower.Replace(" ", "") & "' onclick=""dashFilterAcc('" & x.CoinCode.ToLower.Replace(" ", "") & "', this)"">" & x.CoinCode & "</span>").Distinct.ToArray, " "))
                html.Append("       <span class='gs_cm_subtitle'>Additional Filters</span>")
                html.Append("       <span class='gs_cm_item' data-bn='empty' onclick=""dashFilterAcc('empty', this)"">Hide Empty Accounts</span>")
                html.Append("   </div>")
                html.Append("</div>") 'end gsContextMenu
                html.Append("<div class='w_totalAccBln fr cn mfl'><span class='fr cb mfl mcb mdb'>" & TotalBalance & "</span><span class='fr cb muted mfl mcb mdb'>Total Accounts Balance</span></div>")
                If isMobile Then
                    'html.Append("<div class='d-grid gap-2'><a href='javascript:void(0)' onclick='goToSlide(2)' class='db btn jc-l btn-lg btn-menubg fl cb m_rtrans_bt' data-ta-arrow='right'></div>")
                    html.Append("<a href='javascript:void(0)' onclick='tempShowRecentTransactions()' class='db btn jc-l btn-lg btn-menubg fl cb m_rtrans_bt w100' data-ta-arrow='right'>")
                    html.Append("   <span class='m_trans_bbl animate bounceIn'>3</span>")
                    html.Append("   <svg class='icon-android-time svg-30'><use xlink:href='/ui/src/content/icons/icons.svg#icon-android-time'></use></svg>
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


                html.Append("   <div class='col col-12 col-sm-12 col-md-12 col-lg-5 col-xl-5 col-xxl-5'>")
                'If isMobile = False Then ' mobile recent view loads with ajax request walletGetRecent
                '    html.Append("<div id='bbaSvelte-Activity'></div>")
                '    html.Append(siteWallets.GetRecentTransactions("html"))
                'End If

                html.Append("<div id='bbaSvelte-Activity'></div>")
                html.Append(siteWallets.GetRecentTransactions("html"))

                Dim balance As Decimal = SessionBasket.AvailableFeeFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Value
                Dim formattedBalance As String
                If balance >= 0 Then
                    formattedBalance = FormatCurrency(balance)
                Else
                    formattedBalance = "<span style='color:red'> -" & FormatCurrency(Math.Abs(balance)) & "</span>"
                    formattedBalance = "<span style='color:red'> -" & FormatCurrency(Math.Abs(balance)) & "</span>"
                End If
                html.Append("<div class='gasStation'>")
                html.Append("   <span class='h6 t-6 mb-3 db mh5 scaleInSlight db cb'>Gas Station</span>")

                html.Append("   <span class='db fs90 t-6 muted'>Blockchain Gas Prices</span>")

                html.Append("   <div class='gas_netlist df w100 flex-sb jc-l'>")
                html.Append("       <a href='javascript:void(0)' data-gasid='ETH' onclick='gasHeat(""ETH"")' class='gas_net_i bg-white b-r shadow_s text-center text-default h-primary'>
                                            <b class='db'>" & FormatCurrency(GasMgr.NetworkFee("USDC", eTransferSpeed.Fast)) & "</b>
                                            <i Class='db'>" & GasMgr.NetworkFeeUnits("USDC", eTransferSpeed.Fast) & " gwei</i>
                                            <span class='db muted'>ERC20 Blockchain</span>
                                        </a>")
                html.Append("       <a href='javascript:void(0)' data-gasid='BTC' onclick='gasHeat(""BTC"")' class='gas_net_i bg-white b-r shadow_s text-center text-default h-primary'>
                                            <b class='db'>" & FormatCurrency(GasMgr.NetworkFee("BTC", eTransferSpeed.Fast)) & "</b>
                                            <i Class='db'>" & GasMgr.NetworkFeeUnits("BTC", eTransferSpeed.Fast) & " sat</i>
                                            <span class='db muted'>Bitcoin Blockchain</span>
                                        </a>")
                html.Append("   </div>") 'end gas_netlist

                html.Append("   <span class='db fs90 t-6 muted mt-3'>Your Gas Account</span>")
                html.Append("   <div class='gas_escrow mt-2 p15 bg-white shadow_s'><span class='fs90'>Your Balance: </span> <b id='w_escrowBalance'>" & formattedBalance & "</b> <a href='/Billing' class='btn btn-xxxs round btn-default fr mmt--1'>Manage</a></div>")
                html.Append("</div>") 'end gasStation

                If SessionBasket.CurrentTheme("").ProfitShareFriendAmount > 0 OrElse SessionBasket.CurrentTheme("").ProfitShareCustomerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID Then
                    Dim stats As DataItem = SessionBasket.ReferralStats
                    html.Append("<div class='referralBox scaleInSlight_3' style='border-top: 2px solid #ededed;padding-top: 30px;'>")
                    html.Append("   <div class='ref_box_hdrdt w100 dt'>")
                    html.Append("       <span class='p-r db fl cl' style='padding-left:38px;'><img src='/ui/src/content/icons/app/gift.svg' class='p-a l-l' width='31' style='top:2px;' /><span class='h6 t-6 db p0 m0'>Referral Payouts</span><span class='db' style='line-height:14px;'>Invite a friend and you'll earn <b>" & SessionBasket.CurrentTheme("").ProfitShareFriendAmount & "%</b> <a class='muted' style='font-size: 11px;' href='javascript:void(0)' onclick='referHelp()'>more info</a></span></span>")
                    html.Append("       <a href='javascript:void(0)' onclick='redirectStorage(""Users"", ""invite"", ""1"")' class='btn btn-primary fr cr mdn mmt--1'>Invite</a>")
                    html.Append("   </div>")
                    html.Append("   <div class='refbox_list df w100 flex-sb jc-l mt-2'>")
                    html.Append("       <div class='bg-white b-r shadow_s text-center'><span class='h5 t-6 db p0 text-warning mb-1'>" & FormatCurrency(stats.Value) & "</span><span class='muted small db'>Pending Payout</span></div>")
                    html.Append("       <div class='bg-white b-r shadow_s text-center'><span class='h5 t-6 db p0 text-success mb-1'>" & FormatCurrency(stats.Value2) & "</span><span class='muted small db'>Lifetime Payouts</span></div>")
                    html.Append("       <div class='bg-white b-r shadow_s text-center'><span class='h5 t-6 db p0 text-primary mb-1'>" & stats.Value3 & "</span><span class='muted small db'>Number of Referrals</span></div>")
                    html.Append("</div>") 'end ref_box_stats
                    html.Append("</div>") 'end referralBox
                    If isMobile Then
                        html.Append("       <a href='javascript:void(0)' onclick='redirectStorage(""Users"", ""invite"", ""1"")' class='btn btn-primary dn mdb mt-3'>Invite a Friend</a>")
                    End If
                End If

                html.Append("   </div>") 'end col-5


                html.Append("</div>") 'end wallets_wrp
                phList.Controls.Add(New LiteralControl(html.ToString))
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

    Private Function WalletBox(W As Account) As String
        Dim U As UserPermission = SessionBasket.CurrentVisitor.ActiveCustomer.Permission
        Dim html As New StringBuilder
        Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin(W.CoinCode, W.Network)

        Dim walletBalance = SessionBasket.AvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID, W.Address, W.CoinCode)
        Dim balance As Decimal = walletBalance.availableFiat
        Dim coinBalance As Decimal = Math.Round(CDec(walletBalance.availableCoin), CryptoCoin.RoundingDigits(W.CoinCode))
        'Dim coin As String = If(W.CoinCode = "USDC", "", " <span class='dsh_coin'>(<img src='/ui/src/content/icons/crypto/" & W.CoinCode.ToString.ToLower & ".svg' />" & W.CoinCode & ")</span>")
        Dim coinText As String
        Dim bbCoinText As String = ""
        Dim keyExposed As String = ""
        Dim bbCoinToolTip As String = ""
        Dim transferLock As String = If(balance > 0, "", " disabled")
        Dim removeLock As String = If(balance < 1, "", " disabled")
        Dim activityURL As String = ""
        Dim blockChainURL As String = ""
        Dim interest As String
        Dim earned As String
        Dim walletIcon As String = "<svg class='icon-wallet-1'><use xlink:href='/ui/src/content/icons/icons.svg#icon-wallet-1'></use></svg>"
        Dim wIconClass As String = "checking"
        Dim display As String = "d-none"
        Dim pin As String = "unpinned"
        Dim showBalanceDetails As Boolean = False

        If W.Favorite OrElse W.Type = eAccountType.InterestWalet OrElse W.Type = eAccountType.IncomeWallet Then
            pin = "pinned"
            display = "dt"
        End If
        If W.Type = eAccountType.InterestWalet Then
            interest = W.InvestAPR & "%"
            earned = "$0"
            walletIcon = "<svg class='icon-trends'><use xlink:href='/ui/src/content/icons/icons.svg#icon-trends'></use></svg>"
            wIconClass = "rewardsaccount"
        ElseIf W.PrivateKeyID = "" Then
            interest = "n/a"

            If W.Type = eAccountType.StorageWallet Then
                walletIcon = "<svg class='icon-saving-coins'><use xlink:href='/ui/src/content/icons/icons.svg#icon-saving-coins'></use></svg>"
                wIconClass = "saving"
            End If
        Else
            interest = "0%"
            earned = "n/a"
            If W.Type = eAccountType.StorageWallet Then
                walletIcon = "<svg class='icon-saving-coins'><use xlink:href='/ui/src/content/icons/icons.svg#icon-saving-coins'></use></svg>"
                wIconClass = "account"
            End If
        End If

        If W.IsBB Then
            Dim bbCoin = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(W.bbCoinCode, "BB")
            'bbCoinText = "<span class='dsh_coin'><img src='/ui/src/content/icons/crypto/" & bbCoin.CoinCode.ToLower & ".svg'/>Powered by Blockchain</span>"
            walletIcon = "<img src='/ui/src/content/icons/crypto/" & bbCoin.CoinCode.ToLower & ".svg'/>"
            wIconClass &= " bbCoin"
            bbCoinToolTip = "data-tooltip='Powered by Blockchain Bank (BB Coins)'"
        End If
        If W.CoinCode <> SessionBasket.CurrentVisitor.ActiveCustomer.coinCode AndAlso walletBalance.availableCoin > 0 Then
            showBalanceDetails = True
            coinText = "<span class='dsh_coin'><img src='/ui/src/content/icons/crypto/" & W.CoinCode.ToString.ToLower & ".svg'/>" & " " & coinBalance.ToString("#,0." & New String("0", CryptoCoin.RoundingDigits(W.CoinCode)), CultureInfo.InvariantCulture) & " " & W.CoinCode & "</span>"
        Else
            If W.PrivateKeyID = "" Then
                showBalanceDetails = True
            End If
            coinText = "<span class='dsh_coin'><img src='/ui/src/content/icons/crypto/" & W.CoinCode.ToString.ToLower & ".svg'/> " & W.CoinCode & "</span>"
        End If
        If W.secretKeyExposed Then
            keyExposed = "<span class='dsh_keywarn' data-tooltip='Private key exposed!'><svg class='icon-exclamation-triangle'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>"
        End If

        If W.Type = eAccountType.Exchange Then
            walletIcon = "<svg class='icon-plug-app'><use xlink:href='/ui/src/content/icons/icons.svg#icon-plug-app'></use></svg>"
            wIconClass = "connector"
            activityURL = ""
        ElseIf W.Type = eAccountType.Bank Then
            walletIcon = "<svg class='icon-bank'><use xlink:href='/ui/src/content/icons/icons.svg#icon-bank'></use></svg>"
            wIconClass = "bank"
            activityURL = "/Transactions?aid=" & W.ID
        ElseIf W.Type = eAccountType.DebitCard Then
            walletIcon = "<svg class='icon-card'><use xlink:href='/ui/src/content/icons/icons.svg#icon-card'></use></svg>"
            activityURL = "/Transactions?aid=" & W.ID
            wIconClass = "debitcard"
        Else
            Dim x As String = W.BlockchainURL(Account.eBlockChain.External)

            If W.PrivateKeyID <> "" Then
                activityURL = "/Transactions?w=" & W.Address
            Else
                activityURL = x & "' target='_blank"
            End If
            blockChainURL = x & "' target='_blank"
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

        Dim coinCode As String = String.Empty
        If W.Type = eAccountType.IncomeWallet OrElse W.Type = eAccountType.InterestWalet OrElse W.Type = eAccountType.StorageWallet Then
            coinCode = W.CoinCode.ToLower
        End If

        html.Append("    <div Class='dashAcc " & display & " " & wIconClass & " " & pin & " " & coinCode & " " & If(balance = 0, "empty", "") & "' data-id='" & W.ID & "'>")
        html.Append("        <div Class='walletBox " & wIconClass & "'>")
        html.Append("            <div Class='title-bar dt w100'>")
        html.Append("                <div class='dtc text-left align-vm walletTitle mw100'>")
        html.Append("                    <div class='w_icon' " & bbCoinToolTip & ">" & walletIcon & "</div>")
        html.Append("                    <div Class='fl cn p-r dash_wal_hdr'>")
        html.Append("                       <div Class='w_currency'>" & If(W.IsBB, "<span class='bbcoin btn round btn-xxxs' onclick='showBBWalletPopup()'><svg class='icon-bolt'><use xlink:href='/ui/src/content/icons/icons.svg#icon-bolt'></use></svg>BB</span>", ""))
        If W.Type = eAccountType.StorageWallet OrElse W.Type = eAccountType.IncomeWallet Then
            html.Append("                        <span>" & mobileWalletIcon & If(W.Type = eAccountType.StorageWallet, "", W.TypeName) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Account") & "</span></div><div class='df flex-aifs'><a class='edit-wallet-name-icon mdn' href='javascript:void(0)' title='" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit Account Name") & "' onClick='renameWallet(""" & aID & """, """ & W.Name & """, this)'><svg class='icon-pencil-square-o'><use xlink:href='/ui/src/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a><a href='javascript:void(0)' onclick=""showAddressQR('" & W.Address & "','" & blockChainURL.Replace("' target='_blank", "") & "', '<small>" & W.TypeName & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Account") & "</small><br><span class=\'acc_type_" & W.TypeName.ToString.ToLower.Replace(" ", "") & "\' >" & W.DisplayName & "</span>')"" class='w_type'>" & W.DisplayName & "<svg class='icon-angle-down r270'><use xlink:href='/ui/src/content/icons/icons.svg#icon-angle-down'></use></svg></a></div></span>")
        Else
            html.Append("                        <span>" & mobileWalletIcon & If(W.Type = eAccountType.InterestWalet, W.TypeName.Replace("Account", ""), W.TypeName) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Account") & "</span></div><div class='df flex-aifs'><a class='edit-wallet-name-icon mdn' href='javascript:void(0)' title='" & LabelMgr.GetText(LabelMgr.eType.Label, "Edit Account Name") & "' onClick='renameWallet(""" & aID & """, """ & W.Name & """, this)'><svg class='icon-pencil-square-o'><use xlink:href='/ui/src/content/icons/icons.svg#icon-pencil-square-o'></use></svg></a><a href='" & activityURL & "' class='w_type'>" & W.DisplayName & "<svg class='icon-angle-down r270'><use xlink:href='/ui/src/content/icons/icons.svg#icon-angle-down'></use></svg></a></div></span>")
        End If
        html.Append("                    </div>")
        If W.Type <> eAccountType.IncomeWallet AndAlso W.Type <> eAccountType.InterestWalet Then
            html.Append("                   <a href='javascript:void(0)' class='dashAccPin' onclick='dashAccPin(" & If(W.Favorite, "false", "true") & ", """ & aID & """, this)' title='" & If(W.Favorite, "Unpin From Dashboard", "Pin to Dashboard") & "'>")
            html.Append("                       <svg class='icon-pin'><use xlink:href='/ui/src/content/icons/icons.svg#icon-pin'></use></svg>")
            html.Append("                   </a>")
        End If
        html.Append("                </div>")
        html.Append("                <div Class='dtc align-vt w_top_right " & If(W.PrivateKeyID = "" AndAlso W.Type <> eAccountType.DebitCard, "shows_ro", "") & "'>")

        html.Append("<div class='gsContextMenu fr cn' onclick='gsContextMenu(this,event)'>")
        html.Append("<div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
        Dim countTopLinks As Integer = 0

        If W.Type = eAccountType.IncomeWallet Then
            If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
                html.Append("    <a href='/Pay/Bill' class='gs_cm_item " & transferLock & "'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pay Bills") & "</a>")
                html.Append("    <a href='javascript:void(0)' onclick='quickDeposit(""" & W.Address.ToString & """)' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Deposit Funds") & "</a>")
                html.Append("    <a href='/Pay/Withdraw' class='gs_cm_item " & transferLock & "'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Withdraw") & "</a>")
                countTopLinks += 1
            End If
            If SessionBasket.CurrentVisitor.User.SuperUser OrElse (U.AllowProfiles AndAlso U.AllowTransfer) Then
                html.Append("    <a href='/GiftCards' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Buy Gift Cards") & "</a>")
                countTopLinks += 1
            End If
        ElseIf W.Type = eAccountType.StorageWallet Then
            html.Append("    <a href='javascript:void(0)' onclick='quickDeposit(""" & W.Address.ToString & """)' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Deposit Funds") & "</a>")
            countTopLinks += 1
        End If

        If (SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer) AndAlso W.IsTransferAllowed Then
            html.Append("    <a href='javascript:void(prepareTransfer(this," & W.ID & "))' class='gs_cm_item" & transferLock & "'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Funds") & "</a>")
            countTopLinks += 1
        ElseIf (SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer) AndAlso W.Type = eAccountType.DebitCard Then
            html.Append("    <a href='javascript:void(prepareFundCard(this," & W.ID & "))' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Fund Card") & "</a>")
            countTopLinks += 1
        End If

        If activityURL <> "" Then
            html.Append("    <a href='" & activityURL & "' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Account Activity") & "</a>")
            countTopLinks += 1
        End If
        If W.Type = eAccountType.IncomeWallet Then
            If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowDepositSchedule Then
                html.Append("    <a href='/DepositSchedule' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Recurring Deposits") & "</a>")
                countTopLinks += 1
            End If
        ElseIf W.Type = eAccountType.Bank Then
            html.Append("    <a href='javascript:void(forceBalanceRefresh(this,""" & W.ID & """))' class='gs_cm_item'><svg class='icon-refresh'><use xlink:href='/ui/src/content/icons/icons.svg#icon-refresh'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Refresh Balance") & "</a>")
            countTopLinks += 1
        End If

        If countTopLinks > 0 Then
            html.Append("    <hr>")
        End If

        If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
            'If W.Type <> eAccountType.IncomeWallet AndAlso W.Type <> eAccountType.InterestWalet Then
            '    If W.Favorite Then
            '        html.Append("    <a href='javascript:void(0)' onclick='dashAccPin(false, """ & aID & """, this)' class='gs_cm_item'><svg class='icon-pin'><use xlink:href='/ui/src/content/icons/icons.svg#icon-pin'></use></svg> Unpin Account</a>")
            '    Else
            '        html.Append("    <a href='javascript:void(0)' onclick='dashAccPin(true, """ & aID & """, this)' class='gs_cm_item'><svg class='icon-pin'><use xlink:href='/ui/src/content/icons/icons.svg#icon-pin'></use></svg> Pin Account</a>")
            '    End If
            'End If

            If W.Type <> eAccountType.Bank AndAlso W.Type <> eAccountType.Exchange AndAlso W.Type <> eAccountType.DebitCard AndAlso blockChainURL <> "" Then
                html.Append("    <a href='" & blockChainURL & "' class='gs_cm_item'><svg class='icon-cube'><use xlink:href='/ui/src/content/icons/icons.svg#icon-cube'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "View Blockchain") & "</a>")
                If W.IsBB Then
                    html.Append("    <a href='" & W.BlockchainURL(Account.eBlockChain.Internal) & "' target='_blank' class='gs_cm_item'><svg class='icon-cube'><use xlink:href='/ui/src/content/icons/icons.svg#icon-cube'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "View Private blockchain") & "</a>")
                End If
            End If


            html.Append("    <a href='javascript:void(0)' onclick='redirectStorage(""/Accounts"", ""editAcc"", """ & aID & """)' class='gs_cm_item'><svg Class='icon-pencil-square-o'><use xlink:href='/ui/src/content/icons/icons.svg#icon-pencil-square-o'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Edit Account") & "</a>")
            If W.Type <> eAccountType.IncomeWallet AndAlso W.Type <> eAccountType.InterestWalet Then
                html.Append("<a class='gs_cm_item text-danger' href=""javascript:void(0)"" data-name='" & W.DisplayName & "' onclick=""walletRemovePre(this, '" & aID & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Remove") & "</a>")
            End If

        End If
        html.Append("</div>")
        html.Append("</div>") 'end gsContextMenu

        If activityURL <> "" Then
            html.Append("                   <a href='" & activityURL & "' class='w_tr_lnk db fr cn'><svg class='icon-table'><use xlink:href='/ui/src/content/icons/icons.svg#icon-table'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Activity") & "</a>")
        End If
        If balance = 0 AndAlso W.Type <> eAccountType.DebitCard Then
            If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
                If W.Type = eAccountType.StorageWallet OrElse W.Type = eAccountType.IncomeWallet Then
                    html.Append("                   <a href='javascript:void(0)' onclick='quickDeposit(""" & W.Address.ToString & """)' class='w_tr_lnk db fr cn'><svg class='icon-plus-1'><use xlink:href='/ui/src/content/icons/icons.svg#icon-plus-1'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Deposit") & "</a>")
                End If
            End If
        Else
            If W.Type = eAccountType.IncomeWallet Then
                If SessionBasket.CurrentVisitor.User.SuperUser OrElse U.AllowTransfer Then
                    html.Append("                   <a href='/Pay/Bill' class='w_tr_lnk db fr cn " & transferLock & "'><svg class='icon-plus-1'><use xlink:href='/ui/src/content/icons/icons.svg#icon-plus-1'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Pay Bills") & "</a>")
                End If
            ElseIf W.Type = eAccountType.DebitCard Then
                html.Append("                   <a href='javascript:void(prepareFundCard(this," & W.ID & "))' class='w_tr_lnk db fr cn'><svg class='icon-plus-1'><use xlink:href='/ui/src/content/icons/icons.svg#icon-plus-1'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Fund Card") & "</a>")
            End If
        End If

        html.Append(If(W.PrivateKeyID = "" AndAlso W.Type <> eAccountType.DebitCard, " <span class='w_rdonly ns' data-tooltip='Read-only Account'><svg class='icon-eye'><use xlink:href='/ui/src/content/icons/icons.svg#icon-eye'></use></svg></span>", ""))


        html.Append("                </div> ")
        html.Append("            </div>")
        html.Append("            <div Class='wallet-content'>")
        Select Case W.Type
            Case eAccountType.IncomeWallet, eAccountType.StorageWallet
                html.Append("<div class='w_c_bl storage'>")
                html.Append("   <div Class='w_cline'><span class='fl cb w_c_curr t-6'>" & If(walletBalance.availableCoin < 0, "n/a", FormatCurrency(balance)) & "</span>" & coinText & "<span class='fl cb w_c_blnc muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Available Balance") & " " & If(showBalanceDetails, LabelMgr.GetText(LabelMgr.eType.Label, "as of") & " " & Common.DateText(walletBalance.Dt, 2), "") & " </span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br storage'>")
                html.Append("                <div Class='w_cline'>     <a href='javascript:void(0)' onclick=""showAddressQR('" & W.Address & "','" & W.BlockchainURL(Account.eBlockChain.External) & "', '<small>" & W.TypeName & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Account") & "</small><br><span class=\'acc_type_" & W.TypeName.ToString.ToLower.Replace(" ", "") & "\' >" & W.DisplayName & "</span>')"" data-wa='" & W.Address & "' data-tooltip='Show Account Address' class='dashShowAddrbtn'><img src='/ui/src/content/icons/app/qr.svg' /></a>   " & keyExposed & "     </div>")
                html.Append("</div>")
            Case eAccountType.Bank, eAccountType.DebitCard
                html.Append("<div class='w_c_bl debit'>")
                html.Append("                <div Class='w_cline'><span class='fl cb w_c_curr t-6' id='bankBalance" & W.ID & "'>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", FormatCurrency(balance)) & "</span> <span class='fl cb w_c_blnc muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Available Balance") & "</span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br debit'>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb ' id='bankDate" & W.ID & "'>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", W.BalanceLastCheckDt.ToShortDateString) & "</span><span class='fl cb muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Check") & "</span>
                                             " & If(W.BalanceLastError = "", "", "<span class='gridErrorSymb' data-tooltip='" & Left(W.BalanceLastError, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>") & "
                                             </div>")
                html.Append("</div>")
            Case eAccountType.Exchange
                html.Append("<div class='w_c_bl exchange'>")
                html.Append("                <div Class='w_cline'><span class='fl cb w_c_curr t-6'>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", FormatCurrency(balance)) & "</span> <span style='padding-left:10px; font-size:14px;' class='muted'>(" & LabelMgr.GetText(LabelMgr.eType.Label, "combined") & ")</span> <span class='fl cb w_c_blnc muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Available Balance") & "</span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br exchange'>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb '>" & If(W.BalanceLastCheckDt = DateTime.MinValue, "--", W.BalanceLastCheckDt.ToShortDateString) & "</span><span class='fl cb muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Check") & "</span>
                                            " & If(W.BalanceLastError = "", "", "<span class='gridErrorSymb' data-tooltip='" & Left(W.BalanceLastError, 200) & "'><svg class='icon-exclamation-triangle'><use xlink:href='/ui/src/content/icons/icons.svg#icon-exclamation-triangle'></use></svg></span>") & "
                                             </div>")
                html.Append("</div>")
            Case eAccountType.InterestWalet
                html.Append("<div class='w_c_bl interest'>")
                html.Append("                <div Class='w_cline fl cb'><span class='fl cb w_c_curr t-6'>" & FormatCurrency(balance) & "</span><span class='fl cb w_c_blnc muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Available Balance") & "</span></div>")
                html.Append("                <div Class='w_cline fl cb'><span class='w_c_blncSml fl cb w_c_curr'>" & FormatCurrency(walletBalance.Total) & "</span><span class='fl cb w_c_blnc muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Invested") & "</span></div>")
                html.Append("</div>")
                html.Append("<div class='w_c_br interest'>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb'>" & W.InvestAPR & "%</span><span class='fl cb muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Interest Rate") & "</span></div>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb'>" & If(walletBalance.waitingTransaction = 0, FormatCurrency(walletBalance.availableFiat - walletBalance.Total), LabelMgr.GetText(LabelMgr.eType.Label, "Pending")) & "</span><span class='fl cb muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Earned Interest") & "</span></div>")
                html.Append("                <div Class='w_cline'><span class='w_c_blncSml fl cb'>" & FormatCurrency(walletBalance.interestFiatPending) & "</span><span class='fl cb muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Unpaid Interest") & "</span></div>")
                html.Append("               <div class='w_cline_wide'><span class='w_c_nextpay'><svg class='icon-cw'><use xlink:href='/ui/src/content/icons/icons.svg#icon-cw'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Next Interest Payout") & ": " & New DateTime(Today.Year, Today.Month, 1).AddMonths(1).ToShortDateString & "</span></div>")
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