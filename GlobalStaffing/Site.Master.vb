Imports System.Drawing
Imports QRCoder

Public Class SiteMaster
    Inherits MasterPage

    Public WelcomeText As String
    Public WelcomeTextHam As String
    Public topAnnoncement As String
    Public ThemePath As String
    Public isMobile As Boolean = False

    Public AllowInvoices As Boolean = False
    Public AllowTransfer As Boolean = False
    Public AllowDepositSchedule As Boolean = False
    Public AllowRecipient As Boolean = False
    Public AllowProfiles As Boolean = False
    Public AllowSwitch As Boolean = False
    Public AllowUsers As Boolean = False
    Public AllowCustomerProfile As Boolean = False
    Public AllowNotifications As Boolean = False
    Public IsMaster As Boolean = False
    Public showMobileBar As Boolean = False
    Public allowSlide3 As Boolean = False
    Public IsSuperUser As Boolean = False
    Public version = 1.2
    Public isCompany As Boolean = False

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                If String.IsNullOrEmpty(Web.HttpContext.Current.Items("sessionerror")) Then
                    Throw New Exception("Session Expired")
                Else
                    Throw New Exception(Web.HttpContext.Current.Items("sessionerror"))
                End If
            End If


            'Select Case Request.Params("action")
            '    Case "2fa"
            '        Dim errors As New List(Of DataItem)

            '        Response.Clear()

            '        If Request.Params("type") = "pin" OrElse Request.Params("type") = "2fa-pin" Then
            '            If SessionBasket.CurrentVisitor.User.Pin <> Request.Params("txtPin") Then
            '                errors.Add(New DataItem With {.ID = "critical", .Value = "Pin Validation failed"})
            '            End If
            '        End If

            '        If Request.Params("type") = "2fa" OrElse Request.Params("type") = "2fa-pin" Then
            '            errors.AddRange(SessionBasket.TwoFA(Request.Params("txtCode")))
            '        End If

            '        If errors.Count > 0 AndAlso Request.Params("type") <> "none" Then
            '            Dim js As New Script.Serialization.JavaScriptSerializer()
            '            js.RecursionLimit = 500
            '            Response.Write(js.Serialize(errors))
            '            Response.StatusCode = 300
            '            Response.End()
            '        Else
            '            SessionBasket.LastAuthontication = New DataItem() With {.ID = Request.Params("txtCode"), .Value3 = Request.Params("h"), .Value = Now, .Value2 = Request.Params("type")}
            '        End If

            '        Response.End()
            '        Exit Sub
            'End Select

            Dim U As User = SessionBasket.CurrentVisitor.User

            ThemePath = "/ui/public/contentTheme/" & CType(Web.HttpContext.Current.Items("themes"), Theme).ID & "/"
            lnkFavIcon.Href = ThemePath & "/favicon/favicon.ico"
            hTheme.Value = CType(Web.HttpContext.Current.Items("themes"), Theme).ID

            If Request.Cookies("language") IsNot Nothing AndAlso Request.Cookies("language").Value <> "" Then
                Web.HttpContext.Current.Items("dictlanguage") = Request.Cookies("language").Value.ToString.ToLower
            ElseIf U IsNot Nothing AndAlso SessionBasket.CurrentVisitor.ActiveCustomer IsNot Nothing Then
                Web.HttpContext.Current.Items("dictlanguage") = SessionBasket.CurrentVisitor.ActiveCustomer.DefaultLanguage
            Else
                Web.HttpContext.Current.Items("dictlanguage") = "en"
            End If

            If U IsNot Nothing AndAlso SessionBasket.CurrentVisitor.ActiveCustomer IsNot Nothing Then
                Dim UP As UserPermission = SessionBasket.CurrentVisitor.ActiveCustomer.Permission
                AllowInvoices = U.SuperUser OrElse UP.AllowInvoices
                AllowTransfer = U.SuperUser OrElse UP.AllowTransfer
                AllowDepositSchedule = U.SuperUser OrElse UP.AllowDepositSchedule
                AllowRecipient = U.SuperUser OrElse UP.AllowRecipient
                AllowProfiles = U.SuperUser OrElse UP.AllowProfiles
                AllowUsers = SessionBasket.CurrentVisitor?.ActiveCustomer?.Permission?.AllowUsers OrElse U.SuperUser
                AllowNotifications = SessionBasket.CurrentVisitor.ActiveCustomer?.MasterUserID = U.ID OrElse U.SuperUser
                AllowCustomerProfile = SessionBasket.CurrentVisitor.ActiveCustomer?.MasterUserID = U.ID OrElse U.SuperUser

                IsMaster = SessionBasket.CurrentVisitor.ActiveCustomer.IsMasterCustomer
                IsSuperUser = U.SuperUser
            End If
            If SessionBasket.CurrentVisitor?.Customers IsNot Nothing Then
                AllowSwitch = SessionBasket.CurrentVisitor?.Customers.Count > 1
            End If

            Dim myBrowserCaps As System.Web.HttpBrowserCapabilities = Request.Browser
            isMobile = myBrowserCaps.IsMobileDevice And Request.UserAgent.ToLower.Contains("ipad") = False And Request.UserAgent.ToLower.Contains("mobile") = True

            'Dim hamAdditional As String = ""

            If HttpContext.Current.Request.IsLocal Then
                Dim Rnd = New Random(DateTime.Now.Millisecond)
                Dim ticks As Integer = Rnd.Next(0, 100)
                version = ticks
            End If

            WelcomeText = SessionBasket.CurrentVisitor?.User?.Fname
            Dim showAvFunds As Boolean = False
            Dim showMenu As Boolean = False
            Dim available As Decimal = 0
            If WelcomeText <> "" AndAlso SessionBasket.CurrentVisitor?.ActiveCustomer IsNot Nothing Then
                available = SessionBasket.AvailableFunds
                Dim customersCount = SessionBasket.CurrentVisitor?.Customers.Count

                If SessionBasket.CurrentVisitor?.Customers.Count > 1 Then
                    isCompany = True
                End If
                Dim userPopup As String = If(IsSuperUser, "<div class='userSettingsPopup animated animated-fast fadeIn'>", "") & "" &
                If(IsSuperUser, "<a href='/NewCustomer'>New Customer</a>", "") &
                If(IsSuperUser, "<a href='/Reserves'>Reserves</a>", "") &
                If(IsSuperUser, "<a href='/Exchanges'>Exchanges</a>", "") &
                If(IsSuperUser, "<a href='/Proxies'>Proxies</a>", "") &
                "<a href='/kyc'>Compliance</a>" &
                If(IsSuperUser, "</div>", "")
                Dim userAction As String = "<a href='javascript:void(0)' id='hdrCompanySwitch' class='userHdr_switch dif flex-hc' data-customers-count='" & customersCount & "' data-hover='gsContextMenu' data-disable-click data-open-pos='right' data-hover-search data-url='/api/Site/usersAvailableCompanies' data-width='300' >" &
                                                "<span class='df'><span class='userHdr_icon'><svg class='icon-user-mini svg-15'><use xlink:href='/ui/public/content/icons/icons.svg#icon-user-mini'></use></svg></span>" &
                                                "<span class='companySwitchTitle df flex-vm flex-dc'>" &
                                                    "<span>" & WelcomeText & "</span>" &
                                                    If(customersCount > 1, "<span class='cstmrName'>" & SessionBasket.CurrentVisitor?.ActiveCustomer.Name & "</span>", "") &
                                                "</span></span>" &
                                                "<span class='companySwitchArrow'><svg class='icon-angle-down svg-22'><use xlink:href='/ui/public/content/icons/icons.svg#icon-angle-down'></use></svg></span>" &
                                           "</a>"
                WelcomeTextHam = "<div id='WelcomeName'> <span>" & WelcomeText & "</span>" & If(customersCount > 1, "<span class='cstmrName'>" & SessionBasket.CurrentVisitor?.ActiveCustomer.Name & "</span>", "") & "</div>"
                WelcomeText = "<div id='WelcomeName'>" & userAction & "</div>"
                'phCompany.Controls.Add(New LiteralControl("<span>" & SessionBasket.CurrentVisitor?.ActiveCustomer.Name & "</span>"))
                showAvFunds = True
                showMenu = True

                'If SessionBasket.CurrentVisitor?.ActiveCustomer?.Permission.AllowUsers OrElse IsSuperUser Then
                '    hamAdditional &= "<a href='/Users'>Users</a><a href='/NewCustomer'>New Customer</a>"
                'End If
                'If IsSuperUser Then
                '    hamAdditional &= "<a href='/Exchanges'>Exchanges</a><a href='/Proxies'>Proxies</a>"
                'End If
                'If SessionBasket.CurrentVisitor?.Customers.Count > 1 Then
                '    hamAdditional &= "<a href='/?switchcompany=1' class='logoff'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Switch Account") & "</a>"
                'End If
                'hamAdditional &= "<a href='/?logoff=1' class='logoff'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Logoff") & "</a>"
                'hamAddMenus.Controls.Add(New LiteralControl(hamAdditional.ToString))

                If SessionBasket.CurrentVisitor?.ActiveCustomer?.ActiveStatus <> Customer.eActiveStatus.Active AndAlso Request.Url.AbsolutePath.ToLower <> "/login" Then
                    ShowError(LabelMgr.GetText(LabelMgr.eType.Help, "accountState").Replace("XXX", LabelMgr.GetText(LabelMgr.eType.Label, SessionBasket.CurrentVisitor?.ActiveCustomer.ActiveStatus.ToString)))
                End If

                If SessionBasket.CurrentVisitor.User.MobileVerified = False AndAlso Request.Url.AbsolutePath.ToLower <> "/login" Then
                    topAnnoncement = "<a href='javascript:void(0)' onclick=""redirectStorage('/settings', 'switchTabsClick', 'security:verify')"" class='tn_msg'>
                                    <div class='dt align-vt'>
                                        <div class='dtc align-vt'><p>" & LabelMgr.GetText(LabelMgr.eType.Help, "verifyMobileRequest") & "</p></div>
                                        <div class='dtc align-vt'><span class='btn btn-default btn-xs'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Verify") & "</span></div>
                                    </div>
                                 </a>"
                End If

                hkyc.Value = SessionBasket.CurrentVisitor.User.KYCid
                hLocale.Value = Request.UserLanguages.First
                hCurrency.Value = SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode & "-"
                hCryptoDefault.Value = SessionBasket.CurrentVisitor.ActiveCustomer.coinCode & "-" & If(SessionBasket.CurrentVisitor.ActiveCustomer.coinCode = "BTC", "BTC", "ETH")
                hDecimal.Value = New Globalization.CultureInfo(hLocale.Value).NumberFormat.CurrencyDecimalSeparator
                Select Case hCurrency.Value
                    Case "USD-"
                        hCurrencyFormat.Value = "$x"
                    Case "EUR-"
                        hCurrencyFormat.Value = "x€"
                    Case "GBP-"
                        hCurrencyFormat.Value = "£x"
                End Select

                'pnlExtra.Visible = False

                If Page.Title IsNot Nothing Then
                    contentFrame.Attributes("data-pg") = Page.Title.ToLower
                End If

                If isMobile Then
                    showMobileBar = True
                End If

                If Page.Title.ToLower = "dashboard" Then
                    Body.Attributes("class") &= " dashboard"
                End If

                'If isMobile Then
                '    showMobileBar = True
                '    If Page.Title.ToLower = "dashboard" OrElse Page.Title.ToLower = "settings" OrElse Page.Title.ToLower = "billing" Then
                '        pnlExtra.Visible = True
                '        contentFrame.Attributes("data-pages") = "3"
                '    End If

                '    Dim pnlExtraTitle As String = ""
                '    If Page.Title.ToLower = "dashboard" Then
                '        pnlExtraTitle = "Recent Transactions"
                '    End If

                '    If pnlExtra.Visible = True Then
                '        pnlExtra.InnerHtml = "<header class='main_hdr light dynamic' onclick='goToSlide(1)'>
                '                                    <div class='hdr_dynamic'>
                '                                        <svg class='icon-angle-down hdr_dynamic_back r90'><use xlink:href='/ui/public/content/icons/icons.svg#icon-angle-down'></use></svg>
                '                                        <span>" & pnlExtraTitle & "</span>
                '                                    </div>
                '                                </header>
                '                                <div id='pnlExtraC'></div>"
                '    End If
                'End If

                hLoggedIn.Value = SessionBasket.CurrentVisitor?.User?.Fname
            ElseIf Request.Url.AbsolutePath.ToLower = "/invoice" Then
                WelcomeText = ""
                showMenu = False
                hkyc.Value = ""
            Else
                WelcomeText = "<a Class='hdr_userName login' style='padding-top:10px;' href='/Login'>Login</a>"
                showMenu = False
                hkyc.Value = ""
            End If

            If SessionBasket.CurrentVisitor?.User?.Fname = "" AndAlso Page.Title = "Home Page" Then
                hpLogin.Visible = True
            End If

            'Dim headerHTML As New StringBuilder
            'Dim hdrCls As String = ""
            'If isMobile Then
            '    hdrCls = "light"
            'End If
            'If Page.Title = "Dashboard" OrElse Page.Title = "Home Page" Then
            '    hdrCls = ""
            'End If

            'headerHTML.Append("<header Class='main_hdr " & hdrCls & "'>")
            'headerHTML.Append("     <div Class='container mainCont'>")
            'headerHTML.Append("         <div Class='main_hdrInr'>")
            'If isMobile Then
            '    If Page.Title = "Dashboard" OrElse Page.Title = "Home Page" Then
            '        headerHTML.Append("             <div Class='hdr_logo'><div Class='logowrp'><a href='/'><img src='" & ThemePath & "logo.png' /></a></div></div>")
            '    Else
            '        headerHTML.Append("             <div Class='hdr_title'><span>" & Page.Title & "</span></div>")
            '    End If
            'Else
            '    headerHTML.Append("             <div Class='hdr_logo'><div Class='logowrp'><a href='/'><img src='" & ThemePath & "logo.png' /></a></div></div>")
            'End If
            'headerHTML.Append("             <div Class='hdr_user'>
            '                        <span Class='hdr_userName df flex-vm flex-hc " & If(isCompany, "isCmpny", "") & "'>
            '                            " & WelcomeText & "
            '                        </span>")
            'If showAvFunds Then
            '    headerHTML.Append("                 <span id='divAvailableFunds' Class='divAvailableFunds'><span class='span_hdr_avLbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Available Balance") & ": </span><span class='span_hdr_funds'><a data-amount=""" & available & """ class='hdr_funds' href='/Transactions'>" & FormatCurrency(available) & "</a></span>" &
            '                                        "<a href='/Deposits' class='hdr_depo_icn d-none' title='" & LabelMgr.GetText(LabelMgr.eType.Label, "Deposit") & "'><svg class='icon-plus svg-14'><use xlink:href='/ui/public/content/icons/icons.svg#icon-plus'></use></svg></a></span>")
            'End If
            'headerHTML.Append("             </div>")
            'headerHTML.Append("")
            'headerHTML.Append("         </div>") 'end main_hdrInr
            'headerHTML.Append("     </div>") 'end container
            'headerHTML.Append("     <div Class='main_nav_wrp'>")
            'headerHTML.Append("         <div Class='container'>")
            'If showMenu Then
            '    headerHTML.Append("<nav Class='main_nav' id='menu' >")
            '    headerHTML.Append("     <div Class='nav_item hamNavItm'><a href = 'javascript:void(0)' Class='hamTgl' onclick='ham()'><span></span><span></span></a></div>")

            '    If isMobile = False Then
            '        If AllowInvoices Then
            '            headerHTML.Append("<div Class='nav_item'><a href = '/Wallets'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Dashboard") & "</a></div>")
            '        End If
            '        If AllowTransfer OrElse AllowInvoices Then
            '            headerHTML.Append("<div Class='nav_item'>")
            '            headerHTML.Append("<a href='javascript:void(0)'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pay & Transfer") & " <svg class='icon-caret-down svg-14'><use xlink:href='/ui/public/content/icons/icons.svg#icon-caret-down'></use></svg></a>")
            '            headerHTML.Append("<div Class='nav_itemMega borderRadius animated animated-fast fadeIn'>")
            '            If AllowTransfer Then
            '                headerHTML.Append("    <a Class='dropdown-item' href='/Pay/Bill'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pay Bills") & "</a>")
            '                headerHTML.Append("    <a Class='dropdown-item' href='/Wallets?tb=1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Funds") & "</a>")
            '                headerHTML.Append("    <a Class='dropdown-item' href='/Pay/Withdraw'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Withdraw To Bank") & "</a>")
            '                headerHTML.Append("   <a Class='dropdown-item' href='/Pay/Wire'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Send Wire Transfer") & "</a>")
            '            End If
            '            If AllowInvoices Then
            '                headerHTML.Append("   <a Class='dropdown-item' href='/invoices'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Invoices") & "</a>")
            '            End If
            '            headerHTML.Append("</div>")
            '            headerHTML.Append("</div>")
            '        End If
            '        If AllowTransfer OrElse AllowDepositSchedule Then
            '            headerHTML.Append("<div Class='nav_item'>")
            '            headerHTML.Append("<a href='javascript:void(0)'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Deposit") & " <svg class='icon-caret-down svg-14'><use xlink:href='/ui/public/content/icons/icons.svg#icon-caret-down'></use></svg></a>")
            '            headerHTML.Append("<div Class='nav_itemMega borderRadius animated animated-fast fadeIn'>")
            '            If AllowTransfer Then
            '                headerHTML.Append("<a class= 'dropdown-item' href='/Deposits'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Onetime Deposit") & "</a>")
            '            End If
            '            If AllowDepositSchedule Then
            '                headerHTML.Append("<a class= 'dropdown-item' href='/DepositSchedule'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Recurring Deposits") & "</a>")
            '            End If
            '            headerHTML.Append("</div>")
            '            headerHTML.Append("</div>")
            '        End If
            '        If AllowRecipient Then
            '            headerHTML.Append("<div Class='nav_item'><a href = '/Recipient'> " & LabelMgr.GetText(LabelMgr.eType.Label, "Recipients") & " </a></div>")
            '        End If
            '        If AllowTransfer Then
            '            headerHTML.Append("<div Class='nav_item'><a href='javascript:void(0)' onclick='redirectStorage(""/Accounts"", ""search"", ""1"")'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Accounts") & "</a></div>")
            '        End If
            '        If AllowProfiles AndAlso AllowTransfer Then
            '            headerHTML.Append("<div Class='nav_item'><a href = '/GiftCards'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Gift Cards") & "</a></div>")
            '        End If
            '        If IsMaster Then
            '            headerHTML.Append(" <div Class='nav_item'>")
            '            headerHTML.Append("         <a href='javascript:void(0)'>Backoffice <svg Class='icon-caret-down svg-14'><use xlink:href='/ui/public/content/icons/icons.svg#icon-caret-down'></use></svg></a>")
            '            headerHTML.Append("         <div Class='nav_itemMega borderRadius animated animated-fast fadeIn col-2'>")
            '            headerHTML.Append("             <div Class='dt w100'>")
            '            headerHTML.Append("                 <div Class='fl cl w50'>")
            '            headerHTML.Append("                     <Label class='form-label'>System</label>")
            '            If AllowUsers Then
            '                headerHTML.Append("                 <a class= 'dropdown-item' href='/NewCustomer'>New Customer</a>")
            '            End If
            '            headerHTML.Append("                 <a class= 'dropdown-item' href='/KYC'>Compliance</a>")
            '            If IsSuperUser Then
            '                headerHTML.Append("                 <a class= 'dropdown-item' href='/Reserves'>Reserves</a>")
            '                headerHTML.Append("                 <a class= 'dropdown-item' href='Exchanges'>Exchanges</a>")
            '            End If
            '            headerHTML.Append("                     <a Class='dropdown-item' href='/Proxies'>Proxies</a>")
            '            headerHTML.Append("                     <a Class='dropdown-item' href='/blockedips'>Blocked IPs</a>")
            '            headerHTML.Append("                     <a Class='dropdown-item' href='/ReportAdhoc'>Reports</a>")
            '            headerHTML.Append("                 </div>") 'end fl cl w50
            '            headerHTML.Append("                 <div Class='fl cr w50 form-label'><label>Operation</label><a Class='dropdown-item' href='/Cashflow'>Cashflow</a></div>")
            '            headerHTML.Append("             </div>") 'end dt w100
            '            headerHTML.Append("         </div>") 'end nav_itemMega
            '            headerHTML.Append("     </div>") 'end nav_item
            '        End If
            '    End If
            '    headerHTML.Append("</nav>") 'end nav
            'End If
            'headerHTML.Append("         </div>") 'end container
            'headerHTML.Append("     </div>") 'end main_nav_wrp
            'headerHTML.Append("</header>") 'end header

            Body.Attributes("class") &= " notReady"

            If isMobile Then
                'mobileHeader.Controls.Add(New LiteralControl(headerHTML.ToString))
                Body.Attributes("class") &= " rd-m"
            Else
                'desktopHeader.Controls.Add(New LiteralControl(headerHTML.ToString))
                Body.Attributes("class") &= " rd-d"
                'hamM.Attributes("class") &= " animated slideInLeft animated-fast"

            End If

            'Select Case TypeName(Page).ToLower
            '    Case "login_aspx"
            '        Body.Attributes("class") &= " altStyle"
            '    Case "accountverification_aspx"
            '        Body.Attributes("class") &= " accver"
            'End Select

            Dim Theme As Theme = SessionBasket.CurrentTheme("")
            Dim rndNum As Integer = New Random().Next(1000, 9999)
            Dim cacheVersion = ""
            If SessionBasket.IsLocalAccess Then
                cacheVersion = "?v=" & rndNum
            Else
                cacheVersion = "?v=121158"
            End If

            'top
            'phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ui/public/css/bootstrap.css'/>")) ' only used for ASP.NET, not Svelte

            phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ui/public/build/bba-bundle-top.css" & cacheVersion & "'/>"))
            phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ui/public/build/bba-bundle.css" & cacheVersion & "'/>"))
            phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ui/public/contentTheme/" & Theme.ID & "/webapp-theme.css" & cacheVersion & "'/>"))
            'bottom
            'phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ui/public/css/bootstrap_low.css'/>")) ' only used for ASP.NET, not Svelte
            phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ui/public/css/animate.css'/>")) ' only used for ASP.NET, not Svelte
            phCSSBottom.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ui/public/build/bba-bundle-bottom.css" & cacheVersion & "'/>"))
            phCSSBottom.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ui/public/contentTheme/" & Theme.ID & "/webapp_low-theme.css" & cacheVersion & "'/>"))

            phCSSTop.Controls.Add(New LiteralControl("<script type='module' src='/ui/public/build/main.js" & cacheVersion & "'></script>"))

            If SessionBasket.IsLocalAccess Then
                phCSSTop.Controls.Add(New LiteralControl("<script src='/mergeResource.ashx?type=" & mergeResource.ResourceType.TopJS & "&lang=" & Web.HttpContext.Current.Items("dictlanguage") & cacheVersion.Replace("?", "&") & "'></script>"))

                phCSSBottom.Controls.Add(New LiteralControl("<script src='/Scripts/overlaybox.js" & cacheVersion & "'></script>"))
                phCSSBottom.Controls.Add(New LiteralControl("<script src='/Scripts/webapp.js" & cacheVersion & "'></script>"))
                'If isMobile Then
                '    phCSSBottom.Controls.Add(New LiteralControl("<script src='/Scripts/mFingerControl.js'></script>"))
                'End If
            Else
                phCSSTop.Controls.Add(New LiteralControl("<script src='/mergeResource.ashx?type=" & mergeResource.ResourceType.TopJS & "&lang=" & Web.HttpContext.Current.Items("dictlanguage") & cacheVersion.Replace("?", "&") & "'></script>"))
                phCSSBottom.Controls.Add(New LiteralControl("<script src='/mergeResource.ashx?type=" & mergeResource.ResourceType.BottomJS & cacheVersion.Replace("?", "&") & "'></script>"))
            End If


            'If SessionBasket.IsLocalAccess Then
            '    Dim rndNum As Integer = New Random().Next(1000, 9999)
            '    phCSSTop.Controls.Add(New LiteralControl("<script src='/mergeResource.ashx?type=" & mergeResource.ResourceType.TopJS & "&lang=" & Web.HttpContext.Current.Items("dictlanguage") & "&v=" & rndNum & "'></script>"))
            '    phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/Content/bootstrap.css'/>"))
            '    phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/Content/Site.css'/>"))
            '    phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/Content/webapp.css'/>"))
            '    phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ui/public/contentTheme/" & Theme.ID & "/webapp-theme.css'/>"))

            '    phCSSBottom.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/Content/bootstrap_low.css'/>"))
            '    phCSSBottom.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/Content/webapp_low.css'/>"))
            '    phCSSBottom.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ui/public/contentTheme/" & Theme.ID & "/webapp_low-theme.css'/>"))

            '    phCSSBottom.Controls.Add(New LiteralControl("<script src='/Scripts/overlaybox.js'></script>"))
            '    phCSSBottom.Controls.Add(New LiteralControl("<script src='/Scripts/webapp.js'></script>"))
            '    If isMobile Then
            '        phCSSBottom.Controls.Add(New LiteralControl("<script src='/Scripts/mFingerControl.js'></script>"))
            '        phCSSBottom.Controls.Add(New LiteralControl("<script src='/Scripts/inobounce.js'></script>"))
            '    End If


            '    'phCSSBottom.Controls.Add(New LiteralControl("<script src='http://localhost:35729/livereload.js?snipver=1'></script>"))
            'Else
            '    phCSSTop.Controls.Add(New LiteralControl("<script src='/mergeResource.ashx?type=" & mergeResource.ResourceType.TopJS & "&lang=" & Web.HttpContext.Current.Items("dictlanguage") & cacheVersion &"'></script>"))
            '    phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/mergeResource.ashx?type=" & mergeResource.ResourceType.TopCSS & cacheVersion &"'/>"))

            '    phCSSBottom.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/mergeResource.ashx?type=" & mergeResource.ResourceType.BottomCSS & cacheVersion &"'/>"))
            '    phCSSBottom.Controls.Add(New LiteralControl("<script src='/mergeResource.ashx?type=" & mergeResource.ResourceType.BottomJS & cacheVersion &"'></script>"))
            'End If

            'phCSSBottom.Controls.Add(New LiteralControl(Optimization.Styles.Render("~/ContentTheme/" & Theme.ID & "/webapp_low-theme.css").ToString))
            'phCSSTop.Controls.Add(New LiteralControl(Optimization.Styles.Render("~/ContentTheme/" & Theme.ID & "/webapp-theme.css").ToString))

            phCSSTop.Controls.Add(New LiteralControl(Theme.SettingValue("header")))
            phCSSBottom.Controls.Add(New LiteralControl(Theme.SettingValue("footer")))

            Dim C As New HttpCookie("dictDate")
            C.HttpOnly = False

            C.Path += ";SameSite=Strict"
            C.Value = LabelMgr.DictionaryDate
            C.Expires = Now.AddDays(7)
            Response.Cookies.Add(C)

        Catch ex As Exception
            ShowSystemError(ex)
        End Try

    End Sub

    Public Sub ClearErrors()
        divError.Controls.Clear()
    End Sub
    Public Sub ShowSystemError(ex As Exception)
        Dim text As String
        If TypeOf ex Is gsException Then
            text = ex.Message
        Else
            text = ex.ToString()
        End If


        If text.Contains("ThreadAbortException") Then
            Exit Sub
        End If

        If text.Contains("Session Expired") Then
            text = "Session Expired"
        ElseIf text.Contains("outdated.") Then
            text = ex.Message
        End If

        If Context.Request.Params("action") <> "" Then
            Dim errors As New List(Of DataItem)
            errors.Add(New DataItem With {.ID = "critical", .Value = text})
            Context.Response.Clear()
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500
            Context.Response.Write(js.Serialize(errors))
            Context.Response.StatusCode = 300
            Context.Response.End()
        Else
            divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert' style='word-break: break-all'>" & text & "<button type='button' class='btn-close' data-dismiss='alert' aria-label='" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "'></button></div>"))
        End If
    End Sub
    Public Sub ShowError(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert' style='word-break: break-all'>" & text & "<button type='button' class='btn-close' data-dismiss='alert' aria-label='" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "'></button></div>"))
    End Sub
    Public Sub ShowInfo(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-success alert-dismissible fade show' role='alert'>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "'></button></div>"))
    End Sub
    Public Sub PopError(success As Boolean, title As String, text As String)
        Dim st As String = "danger"
        If success Then
            st = "success"
        End If

        Dim pFn As String = "popIt('message', '" & st & "', 450, '" & title.Replace("'", "\'").Replace(vbCr, "").Replace(vbLf, "") & "', '" & text.Replace("'", "\'").Replace(vbCr, "").Replace(vbLf, "") & "')"
        Dim fn As String = "if (typeof popIt != 'undefined') { " & pFn & " } else { head.ready(['jquery'], function () { " & pFn & " }); }"

        'ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "popIt('message', " & style & ", 450, " & title & ", " & text & ");", True)
        ScriptManager.RegisterClientScriptBlock(Page, Page.GetType, "Script", fn, True)
    End Sub

    Private Sub SiteMaster_PreRender(sender As Object, e As EventArgs) Handles Me.PreRender
        'If Context.Items.Contains("ajaxHTML") Then
        ''Response.Clear()
        'Response.Write(Context.Items("ajaxHTML"))
        'End If
    End Sub
End Class