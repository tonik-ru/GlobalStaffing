Imports System.Drawing
Imports QRCoder

Public Class SiteMaster
    Inherits MasterPage

    Public WelcomeText As String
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

            ThemePath = "/ContentTheme/" & CType(Web.HttpContext.Current.Items("themes"), Theme).ID & "/"
            lnkFavIcon.Href = ThemePath & "/favicon/favicon.ico"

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

                IsMaster = SessionBasket.CurrentVisitor.ActiveCustomer.IsMaster
                IsSuperUser = U.SuperUser
            End If
            If SessionBasket.CurrentVisitor?.Customers IsNot Nothing Then
                AllowSwitch = SessionBasket.CurrentVisitor?.Customers.Count > 1
            End If

            Dim myBrowserCaps As System.Web.HttpBrowserCapabilities = Request.Browser
            isMobile = myBrowserCaps.IsMobileDevice
            Dim hamAdditional As String = ""

            If HttpContext.Current.Request.IsLocal Then
                Dim Rnd = New Random(DateTime.Now.Millisecond)
                Dim ticks As Integer = Rnd.Next(0, 100)
                version = ticks
            End If

            WelcomeText = SessionBasket.CurrentVisitor?.User?.Fname
            If WelcomeText <> "" AndAlso SessionBasket.CurrentVisitor?.ActiveCustomer IsNot Nothing Then
                'If(SessionBasket.CurrentVisitor?.Customers.Count > 1, "<a href='/?switchcompany=1' class='logoff'>Switch Account</a>", "") &
                '                "<a href='/?logoff=1' class='logoff'>Logoff</a></div>"
                'Dim total As Decimal = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Sum(Function(W) SessionBasket.AvailableFunds(W.Address, W.CoinCode))
                Dim available As Decimal = SessionBasket.AvailableFunds
                Dim availText As String
                Dim customersCount = SessionBasket.CurrentVisitor?.Customers.Count
                'If total <> available Then
                'availText = "<a data-amount=""" & available & """ class='hdr_funds' href='/Transactions'>" & FormatCurrency(available) & "</a>&nbsp;&nbsp;<span class='hdr_ttlcsh'>(" & FormatCurrency(total) & ")"
                'Else
                availText = "<a data-amount=""" & available & """ class='hdr_funds' href='/Transactions'>" & FormatCurrency(available) & "</a>"
                'End If

                If SessionBasket.CurrentVisitor?.Customers.Count > 1 Then
                    isCompany = True
                End If
                Dim userPopup As String = If(IsSuperUser, "<div class='userSettingsPopup animated animated-fast fadeIn'>", "") & "" &
                If(IsSuperUser, "<a href='/NewCustomer'>New Customer</a>", "") &
                If(IsSuperUser, "<a href='/Reserves'>Reserves</a>", "") &
                If(IsSuperUser, "<a href='/Exchanges'>Exchanges</a>", "") &
                If(IsSuperUser, "<a href='/Proxies'>Proxies</a>", "") &
                If(IsSuperUser, "<a href='/kyc'>KYCs</a>", "") &
                If(IsSuperUser, "</div>", "")
                Dim userAction As String = "<a href='javascript:void(0)' id='hdrCompanySwitch' class='userHdr_switch dif flex-hc' data-customers-count='" & customersCount & "' data-hover='gsContextMenu' data-disable-click data-open-pos='right' data-hover-search data-url='/api/Site/usersAvailableCompanies' data-width='300' >" &
                                                "<span class='df'><span class='userHdr_icon'><svg class='icon-user-mini svg-15'><use xlink:href='/content/icons/icons.svg#icon-user-mini'></use></svg></span>" &
                                                "<span class='companySwitchTitle df flex-vm flex-dc'>" &
                                                    "<span>" & WelcomeText & "</span>" &
                                                    If(customersCount > 1, "<span class='cstmrName'>" & SessionBasket.CurrentVisitor?.ActiveCustomer.Name & "</span>", "") &
                                                "</span></span>" &
                                                "<span class='companySwitchArrow'><svg class='icon-angle-down svg-22'><use xlink:href='/content/icons/icons.svg#icon-angle-down'></use></svg></span>" &
                                           "</a>"
                WelcomeText = "<div id='WelcomeName'>" & userAction & "</div>"
                'phCompany.Controls.Add(New LiteralControl("<span>" & SessionBasket.CurrentVisitor?.ActiveCustomer.Name & "</span>"))
                divAvailableFunds.InnerHtml = "<span class='span_hdr_avLbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Available Balance") & ": </span><span class='span_hdr_funds'>" & availText & "</span>" &
                "<a href='/Deposits' class='hdr_depo_icn d-none' title='" & LabelMgr.GetText(LabelMgr.eType.Label, "Deposit") & "'><svg class='icon-plus svg-14'><use xlink:href='/content/icons/icons.svg#icon-plus'></use></svg></a>"
                divAvailableFundsHam.InnerHtml = "" & LabelMgr.GetText(LabelMgr.eType.Label, "Available") & ": <span class='span_hdr_funds'>" & availText & "</span>" &
                "<a href='/Deposits' class='hdr_depo_icn d-none' title='" & LabelMgr.GetText(LabelMgr.eType.Label, "Deposit") & "'><svg class='icon-plus svg-14'><use xlink:href='/content/icons/icons.svg#icon-plus'></use></svg></a>"
                divAvailableFunds.Visible = True
                divAvailableFundsHam.Visible = True
                menu.Visible = True

                If SessionBasket.CurrentVisitor?.ActiveCustomer?.Permission.AllowUsers OrElse IsSuperUser Then
                    hamAdditional &= "<a href='/Users'>Users</a><a href='/NewCustomer'>New Customer</a>"
                End If
                If IsSuperUser Then
                    hamAdditional &= "<a href='/Exchanges'>Exchanges</a><a href='/Proxies'>Proxies</a>"
                End If
                If SessionBasket.CurrentVisitor?.Customers.Count > 1 Then
                    hamAdditional &= "<a href='/?switchcompany=1' class='logoff'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Switch Account") & "</a>"
                End If
                hamAdditional &= "<a href='/?logoff=1' class='logoff'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Logoff") & "</a>"
                hamAddMenus.Controls.Add(New LiteralControl(hamAdditional.ToString))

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
                hCurrency.Value = SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode
                hCryptoDefault.Value = SessionBasket.CurrentVisitor.ActiveCustomer.coinCode
                hDecimal.Value = New Globalization.CultureInfo(hLocale.Value).NumberFormat.CurrencyDecimalSeparator
                Select Case hCurrency.Value
                    Case "USD"
                        hCurrencyFormat.Value = "$x"
                    Case "EUR"
                        hCurrencyFormat.Value = "x€"
                    Case "GBP"
                        hCurrencyFormat.Value = "£x"
                End Select

                If isMobile Then
                    showMobileBar = True
                End If

            Else
                WelcomeText = "<a Class='hdr_userName login' style='padding-top:10px;' href='/Login'>Login</a>"
                divAvailableFunds.Visible = False
                divAvailableFundsHam.Visible = False
                menu.Visible = False
                hkyc.Value = ""
            End If

            If SessionBasket.CurrentVisitor?.User?.Fname = "" AndAlso Page.Title = "Home Page" Then
                hpLogin.Visible = True
            End If

            Body.Attributes("class") &= " notReady"

            If isMobile Then
                Body.Attributes("class") &= " rd-m"
            Else
                Body.Attributes("class") &= " rd-d"
            End If

            Select Case TypeName(Page).ToLower
                Case "login_aspx"
                    Body.Attributes("class") &= " altStyle"
                    'Body.Attributes("style") = "background-image:url('" & ThemePath & "/altStyle-1.jpg" & "');"
                    altStyleBG.Attributes("style") = "background-image:url('" & ThemePath & "/altStyle-1.jpg" & "');"
                Case "accountverification_aspx"
                    Body.Attributes("class") &= " accver"
            End Select

            Dim Theme As Theme = SessionBasket.CurrentTheme("")
            If 1 = 0 AndAlso SessionBasket.IsLocalAccess Then
                Dim rndNum As Integer = New Random().Next(1000, 9999)
                phCSSTop.Controls.Add(New LiteralControl("<script src='/mergeResource.ashx?type=" & mergeResource.ResourceType.TopJS & "&lang=" & Web.HttpContext.Current.Items("dictlanguage") & "&v=" & rndNum & "'></script>"))
                phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/Content/bootstrap.css'/>"))
                phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/Content/Site.css'/>"))
                phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/Content/webapp.css'/>"))
                phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ContentTheme/" & Theme.ID & "/webapp-theme.css'/>"))

                phCSSBottom.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/Content/bootstrap_low.css'/>"))
                phCSSBottom.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/Content/webapp_low.css'/>"))
                phCSSBottom.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/ContentTheme/" & Theme.ID & "/webapp_low-theme.css'/>"))

                phCSSBottom.Controls.Add(New LiteralControl("<script src='/Scripts/overlaybox.js'></script>"))
                phCSSBottom.Controls.Add(New LiteralControl("<script src='/Scripts/webapp.js'></script>"))
                If isMobile Then
                    phCSSBottom.Controls.Add(New LiteralControl("<script src='/Scripts/mFingerControl.js'></script>"))
                End If
            Else
                phCSSTop.Controls.Add(New LiteralControl("<script src='/mergeResource.ashx?type=" & mergeResource.ResourceType.TopJS & "&lang=" & Web.HttpContext.Current.Items("dictlanguage") & "&v=1.353'></script>"))
                phCSSTop.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/mergeResource.ashx?type=" & mergeResource.ResourceType.TopCSS & "&v=1.353'/>"))

                phCSSBottom.Controls.Add(New LiteralControl("<link rel='stylesheet' type='text/css' href='/mergeResource.ashx?type=" & mergeResource.ResourceType.BottomCSS & "&v=1.353'/>"))
                phCSSBottom.Controls.Add(New LiteralControl("<script src='/mergeResource.ashx?type=" & mergeResource.ResourceType.BottomJS & "&v=1.353'></script>"))
            End If

            'phCSSBottom.Controls.Add(New LiteralControl(Optimization.Styles.Render("~/ContentTheme/" & Theme.ID & "/webapp_low-theme.css").ToString))
            'phCSSTop.Controls.Add(New LiteralControl(Optimization.Styles.Render("~/ContentTheme/" & Theme.ID & "/webapp-theme.css").ToString))

            phCSSTop.Controls.Add(New LiteralControl(Theme.SettingValue("header")))
            phCSSBottom.Controls.Add(New LiteralControl(Theme.SettingValue("footer")))
        Catch ex As Exception
            ShowSystemError(ex)
        End Try

    End Sub

    Public Sub ClearErrors()
        divError.Controls.Clear()
    End Sub
    Public Sub ShowSystemError(ex As Exception)
        Dim text As String = ex.ToString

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
            divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert' style='word-break: break-all'><strong>" & LabelMgr.GetText(LabelMgr.eType.Label, "Unexpected Error") & "</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "'><span aria-hidden='true'>&times;</span></button></div>"))
        End If
    End Sub
    Public Sub ShowError(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert' style='word-break: break-all'><strong>" & LabelMgr.GetText(LabelMgr.eType.Label, "Error") & "</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "'><span aria-hidden='true'>&times;</span></button></div>"))
    End Sub
    Public Sub ShowInfo(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-success alert-dismissible fade show' role='alert'>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='" & LabelMgr.GetText(LabelMgr.eType.Label, "Close") & "'><span aria-hidden='true'>&times;</span></button></div>"))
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