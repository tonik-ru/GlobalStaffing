Imports System.Drawing
Imports QRCoder

Public Class SiteMaster
    Inherits MasterPage

    Public WelcomeText As String

    Public isMobile As Boolean = False 'make it work like on sce

    Public AllowInvoices As Boolean = False
    Public AllowTransfer As Boolean = False
    Public AllowDepositSchedule As Boolean = False
    Public AllowRecipient As Boolean = False
    Public AllowProfiles As Boolean = False
    Public AllowSwitch As Boolean = False
    Public AllowUsers As Boolean = False
    Public AllowCustomerProfile As Boolean = False
    Public AllowNotifications As Boolean = False

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        Try
            If Request.Params("action") = "availbalance" Then
                Response.Clear()

                Dim dt As DateTime
                If DateTime.TryParse(Session("hit"), dt) = False Then
                    dt = DateTime.MinValue
                End If

                If dt.AddMinutes(45) < Now OrElse Web.HttpContext.Current.Items("sessionExpire") = 1 OrElse SessionBasket.CurrentVisitor?.ActiveCustomer Is Nothing Then
                    SessionBasket.CurrentVisitor.ActiveCustomer = Nothing
                    SessionBasket.CurrentVisitor.User = Nothing
                    SessionBasket.Visitor.IsDirty = True
                    SessionBasket.Visitor = SessionBasket.Visitor

                    Response.Write("Session Expired")
                    Response.StatusCode = 300
                Else
                    Dim total As Decimal = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Sum(Function(W) SessionBasket.AvailableFunds(W.Address, W.CoinCode))
                    Dim available As Decimal = SessionBasket.AvailableFunds

                    If total <> available Then
                        Response.Write("<a data-amount=""" & available & """ class='hdr_funds' href='/Transactions'>" & FormatCurrency(available) & "</a>&nbsp;&nbsp;<span class='hdr_ttlcsh'>(" & FormatCurrency(total) & ")")
                    Else
                        Response.Write("<a data-amount=""" & available & """ class='hdr_funds' href='/Transactions'>" & FormatCurrency(available) & "</a>")
                    End If
                End If
                Response.End()
                Exit Sub
            End If

            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                If String.IsNullOrEmpty(Web.HttpContext.Current.Items("sessionerror")) Then
                    Throw New Exception("Session Expired")
                Else
                    Throw New Exception(Web.HttpContext.Current.Items("sessionerror"))
                End If
            End If

            If Request.QueryString("logoff") = "1" Then
                SessionBasket.CurrentVisitor.ActiveCustomer = Nothing
                SessionBasket.CurrentVisitor.User = Nothing
                SessionBasket.Visitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor

                Response.Redirect("~/", True)
                Exit Sub
            ElseIf Request.QueryString("switchcompany") = "1" Then
                SessionBasket.CurrentVisitor.ActiveCustomer = Nothing
                SessionBasket.Visitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor
                SessionBasket.WaitingURL = "~/wallets"
                'Try
                '    Dim url As New Uri(Request.Params("HTTP_REFERER"))
                '    SessionBasket.WaitingURL = "~" & url.AbsolutePath
                'Catch
                'End Try

                Response.Redirect("~/login", True)
            End If

            Select Case Request.Params("action")
                Case "qrimg"
                    Response.ContentType = "image/png"
                    Response.Clear()
                    Response.BufferOutput = True

                    Dim wallet As String
                    If Request.Params("wallet") <> "" Then
                        wallet = Request.Params("wallet")
                    ElseIf SessionBasket.CurrentVisitor?.ActiveCustomer?.IsAgreementNeeded Then
                        wallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.TempWallet
                    Else
                        wallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
                    End If

                    If String.IsNullOrEmpty(wallet) Then
                        Dim Img As New Bitmap(205, 120, Imaging.PixelFormat.Format24bppRgb)
                        Dim g As Graphics = Graphics.FromImage(Img)
                        Dim theFont As New Font("Times New Roman", 10, FontStyle.Regular)
                        g.FillRectangle(Brushes.White, New Drawing.RectangleF(0, 0, 205, 205))
                        Img = Common.OverlayTextToImage(Img, "Not Available", theFont, Color.Black, False, False, ContentAlignment.MiddleCenter, 1)

                        Img.Save(Response.OutputStream, System.Drawing.Imaging.ImageFormat.Png)
                        Response.Flush()
                        Img.Dispose()

                    Else

                        Dim qrGenerator As New QRCoder.QRCodeGenerator()
                        Dim qrCodeData As QRCodeData = qrGenerator.CreateQrCode(wallet, QRCodeGenerator.ECCLevel.Q)
                        Dim QRCode As New QRCode(qrCodeData)
                        Dim qr As System.Drawing.Image = QRCode.GetGraphic(5)
                        qr.Save(Response.OutputStream, System.Drawing.Imaging.ImageFormat.Png)
                        Response.Flush()
                        qr.Dispose()
                    End If

                    Response.End()
                    Exit Sub
                Case "2fa"
                    Dim errors As New List(Of DataItem)

                    Response.Clear()

                    If Request.Params("type") = "pin" OrElse Request.Params("type") = "2fa-pin" Then
                        If SessionBasket.CurrentVisitor.User.Pin <> Request.Params("txtPin") Then
                            errors.Add(New DataItem With {.ID = "critical", .Value = "Pin Validation failed"})
                        End If
                    End If

                    If Request.Params("type") = "2fa" OrElse Request.Params("type") = "2fa-pin" Then
                        Dim authenticator As New Google.Authenticator.TwoFactorAuthenticator
                        Dim IsValid As Boolean = authenticator.ValidateTwoFactorPIN(SessionBasket.CurrentVisitor.User.TwoFactorKey, Request.Params("txtCode"), New TimeSpan(0, 0, 60))
                        If Not IsValid Then
                            errors.Add(New DataItem With {.ID = "critical", .Value = "Token Validation failed"})
                        End If
                    End If

                    If errors.Count > 0 AndAlso Request.Params("type") <> "none" Then
                        Dim js As New Script.Serialization.JavaScriptSerializer()
                        js.RecursionLimit = 500
                        Response.Write(js.Serialize(errors))
                        Response.StatusCode = 300
                        Response.End()
                    Else
                        SessionBasket.LastAuthontication = New DataItem() With {.ID = Request.Params("h"), .Value = Now, .Value2 = Request.Params("type")}
                    End If

                    Response.End()
                    Exit Sub
                Case "availableFee"
                    Dim available As Decimal = SessionBasket.AvailableFeeFunds(SessionBasket.CurrentVisitor.ActiveCustomer).Value
                    Dim output As New Dictionary(Of String, String)
                    Dim fees As Decimal = Math.Floor(Val(Request.Params("fees")) * 1.15 * 100) / 100
                    Dim transactionAmount As Decimal = Val(Request.Params("amount"))

                    Dim need As Decimal = 0
                    If available - fees < SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishMin Then
                        If fees >= SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishAmount Then
                            need = fees
                        Else
                            need = SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishAmount
                        End If
                    End If

                    If need = 0 Then
                        output.Add("result", "success")
                    ElseIf need + transactionAmount <= SessionBasket.AvailableFunds() Then
                        output.Add("result", "fail")
                    Else
                        output.Add("result", "confirm")
                    End If
                    output.Add("needed", need)

                    Dim js As New Script.Serialization.JavaScriptSerializer()
                    js.RecursionLimit = 500
                    Response.Write(js.Serialize(output))
                    Response.StatusCode = 300
                    Response.End()
            End Select

            Dim U As User = SessionBasket.CurrentVisitor.User
            If U IsNot Nothing AndAlso SessionBasket.CurrentVisitor.ActiveCustomer IsNot Nothing Then
                Dim UP As UserPermission = SessionBasket.CurrentVisitor.ActiveCustomer.Permission
                AllowInvoices = U.SuperUser OrElse UP.AllowInvoices
                AllowTransfer = U.SuperUser OrElse UP.AllowTransfer
                AllowDepositSchedule = U.SuperUser OrElse UP.AllowDepositSchedule
                AllowRecipient = U.SuperUser OrElse UP.AllowRecipient
                AllowProfiles = U.SuperUser OrElse UP.AllowProfiles
                AllowUsers = SessionBasket.CurrentVisitor?.ActiveCustomer?.Permission?.AllowUsers OrElse SessionBasket.CurrentVisitor?.User?.SuperUser
                AllowNotifications = SessionBasket.CurrentVisitor.ActiveCustomer?.MasterUserID = SessionBasket.CurrentVisitor.User.ID OrElse SessionBasket.CurrentVisitor?.User?.SuperUser
                AllowCustomerProfile = SessionBasket.CurrentVisitor.User?.SuperUser
            End If
            If SessionBasket.CurrentVisitor?.Customers IsNot Nothing Then
                AllowSwitch = SessionBasket.CurrentVisitor?.Customers.Count > 1
            End If

            Dim myBrowserCaps As System.Web.HttpBrowserCapabilities = Request.Browser
            isMobile = myBrowserCaps.IsMobileDevice
            Dim hamAdditional As String = ""

            WelcomeText = SessionBasket.CurrentVisitor?.User?.Fname
            If WelcomeText <> "" AndAlso SessionBasket.CurrentVisitor?.ActiveCustomer IsNot Nothing Then
                'If(SessionBasket.CurrentVisitor?.Customers.Count > 1, "<a href='/?switchcompany=1' class='logoff'>Switch Account</a>", "") &
                '                "<a href='/?logoff=1' class='logoff'>Logoff</a></div>"
                Dim total As Decimal = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Sum(Function(W) SessionBasket.AvailableFunds(W.Address, W.CoinCode))
                Dim available As Decimal = SessionBasket.AvailableFunds
                Dim availText As String
                If total <> available Then
                    availText = "<a data-amount=""" & available & """ class='hdr_funds' href='/Transactions'>" & FormatCurrency(available) & "</a>&nbsp;&nbsp;<span class='hdr_ttlcsh'>(" & FormatCurrency(total) & ")"
                Else
                    availText = "<a data-amount=""" & available & """ class='hdr_funds' href='/Transactions'>" & FormatCurrency(available) & "</a>"
                End If

                Dim userPopup As String = "<div class='userSettingsPopup animated animated-fast fadeIn'>" &
                If(SessionBasket.CurrentVisitor?.ActiveCustomer?.Permission.AllowUsers OrElse SessionBasket.CurrentVisitor?.User?.SuperUser, "<a href='/NewCustomer'>New Customer</a>", "") &
                If(SessionBasket.CurrentVisitor?.User?.SuperUser, "<a href='/Exchanges'>Exchanges</a>", "") &
                If(SessionBasket.CurrentVisitor?.User?.SuperUser, "<a href='/Proxies'>Proxies</a>", "") &
                "</div>"
                Dim userAction As String = If(SessionBasket.CurrentVisitor?.Customers.Count > 1, "<a href='/?switchcompany=1' class='userHdr_switch' data-tooltip='Switch Account'><svg class='icon-refresh'><use xlink:href='/content/icons/icons.svg#icon-refresh'></use></svg></a>", "") & "<a href='/?logoff=1' class='userHdr_logout' data-tooltip='Logoff'><svg class='icon-power-off'><use xlink:href='/content/icons/icons.svg#icon-power-off'></use></svg></a>"
                WelcomeText = "<div id='WelcomeName'><span class='wnusersspn'>Welcome <a href='javascript:void(0)' onclick=""redirectStorage('/settings', 'switchTabsClick', 'personal')"" class='wnuserslnk'>" & WelcomeText & "</a>" & If(SessionBasket.CurrentVisitor?.ActiveCustomer?.Permission.AllowUsers OrElse SessionBasket.CurrentVisitor?.User?.SuperUser, userPopup, "") & "</span></div>" & userAction '<a href='/?logoff=1' class='badge badge-primary' data-tooltip='Logoff' ><svg class='icon-power-off'><use xlink:href='/Content/icons/icons.svg#icon-power-off'></use></svg></a>
                phCompany.Controls.Add(New LiteralControl("<span>" & SessionBasket.CurrentVisitor?.ActiveCustomer.Name & "</span>"))
                divAvailableFunds.InnerHtml = "Available: <span class='span_hdr_funds'>" & availText & "</span>" &
                "<a href='/Deposits' class='hdr_depo_icn' title='Deposit'><svg class='icon-plus svg-14'><use xlink:href='/content/icons/icons.svg#icon-plus'></use></svg></a>"
                divAvailableFundsHam.InnerHtml = "Available: <span class='span_hdr_funds'>" & availText & "</span>" &
                "<a href='/Deposits' class='hdr_depo_icn' title='Deposit'><svg class='icon-plus svg-14'><use xlink:href='/content/icons/icons.svg#icon-plus'></use></svg></a>"
                divAvailableFunds.Visible = True
                divAvailableFundsHam.Visible = True
                menu.Visible = True

                If SessionBasket.CurrentVisitor?.ActiveCustomer?.Permission.AllowUsers OrElse SessionBasket.CurrentVisitor?.User?.SuperUser Then
                    hamAdditional &= "<a href='/Users'>User Permissions</a><a href='/NewCustomer'>New Customer</a>"
                End If
                If SessionBasket.CurrentVisitor?.User?.SuperUser Then
                    hamAdditional &= "<a href='/Exchanges'>Exchanges</a><a href='/Proxies'>Proxies</a>"
                End If
                If SessionBasket.CurrentVisitor?.Customers.Count > 1 Then
                    hamAdditional &= "<a href='/?switchcompany=1' class='logoff'>Switch Account</a>"
                End If
                hamAdditional &= "<a href='/?logoff=1' class='logoff'>Logoff</a>"
                hamAddMenus.Controls.Add(New LiteralControl(hamAdditional.ToString))
            Else
                WelcomeText = "<a Class='hdr_userName login' style='padding-top:10px;' href='/Login'>Login</a>"
                divAvailableFunds.Visible = False
                divAvailableFundsHam.Visible = False
                menu.Visible = False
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

            If Page.Title = "Login" Then
                Body.Attributes("class") &= " altStyle"
            End If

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
            divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Unexpected Error!</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
        End If
    End Sub
    Public Sub ShowError(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-danger alert-dismissible fade show' role='alert'><strong>Error!</strong><br>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
    End Sub
    Public Sub ShowInfo(text As String)
        divError.Controls.Add(New LiteralControl("<div class='alert alert-success alert-dismissible fade show' role='alert'>" & text & "<button type='button' class='close' data-dismiss='alert' aria-label='Close'><span aria-hidden='true'>&times;</span></button></div>"))
    End Sub
    Public Sub PopError(style As Boolean, title As String, text As String)
        Dim st As String = "danger"
        If style Then
            st = "success"
        End If
        'ScriptManager.RegisterStartupScript(Me, Page.GetType, "Script", "popIt('message', " & style & ", 450, " & title & ", " & text & ");", True)
        ScriptManager.RegisterClientScriptBlock(Page, Page.GetType, "Script", "popIt('message', '" & st & "', 450, '" & title & "', '" & text & "');", True)
    End Sub

    Private Sub SiteMaster_PreRender(sender As Object, e As EventArgs) Handles Me.PreRender
        'If Context.Items.Contains("ajaxHTML") Then
        ''Response.Clear()
        'Response.Write(Context.Items("ajaxHTML"))
        'End If
    End Sub
End Class