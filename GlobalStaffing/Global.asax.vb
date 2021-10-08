Imports System.Data.SqlClient
Imports System.Net.Security
Imports System.Web.Optimization
Imports System.Web.Http

Public Class Global_asax
    Inherits HttpApplication

    Sub Application_Start(sender As Object, e As EventArgs)

        WebApiConfig.RegisterApiConfig(GlobalConfiguration.Configuration)

        ' Fires when the application is started
        RouteConfig.RegisterRoutes(RouteTable.Routes)
        BundleConfig.RegisterBundles(BundleTable.Bundles)

        Dim f = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors) As Boolean
                    Return True
                End Function

        Net.ServicePointManager.ServerCertificateValidationCallback = f

        WalletPoolMgr.Load()

        LabelMgr.MonitorFiles()
    End Sub

    Sub Application_End(ByVal sender As Object, ByVal e As EventArgs)
        ' log APPLICATION_END event

        Dim shutdownDetail As String = ""
        Try
            Dim shutdownReason As System.Web.ApplicationShutdownReason = System.Web.Hosting.HostingEnvironment.ShutdownReason
            Select Case shutdownReason
                Case ApplicationShutdownReason.BinDirChangeOrDirectoryRename
                    shutdownDetail = "The AppDomain shut down because of a change to the Bin folder or files contained in it."
                Case ApplicationShutdownReason.BrowsersDirChangeOrDirectoryRename
                    shutdownDetail = "The AppDomain shut down because of a change to the App_Browsers folder or files contained in it."
                Case ApplicationShutdownReason.ChangeInGlobalAsax
                    shutdownDetail = "The AppDomain shut down because of a change to Global.asax."
                Case ApplicationShutdownReason.ChangeInSecurityPolicyFile
                    shutdownDetail = "The AppDomain shut down because of a change in the code access security policy file."
                Case ApplicationShutdownReason.CodeDirChangeOrDirectoryRename
                    shutdownDetail = "The AppDomain shut down because of a change to the App_Code folder or files contained in it."
                Case ApplicationShutdownReason.ConfigurationChange
                    shutdownDetail = "The AppDomain shut down because of a change to the application level configuration."
                Case ApplicationShutdownReason.HostingEnvironment
                    shutdownDetail = "The AppDomain shut down because of the hosting environment."
                Case ApplicationShutdownReason.HttpRuntimeClose
                    shutdownDetail = "The AppDomain shut down because of a call to Close."
                Case ApplicationShutdownReason.IdleTimeout
                    shutdownDetail = "The AppDomain shut down because of the maximum allowed idle time limit."
                Case ApplicationShutdownReason.InitializationError
                    shutdownDetail = "The AppDomain shut down because of an AppDomain initialization error."
                Case ApplicationShutdownReason.MaxRecompilationsReached
                    shutdownDetail = "The AppDomain shut down because of the maximum number of dynamic recompiles of resources limit."
                Case ApplicationShutdownReason.PhysicalApplicationPathChanged
                    shutdownDetail = "The AppDomain shut down because of a change to the physical path for the application."
                Case ApplicationShutdownReason.ResourcesDirChangeOrDirectoryRename
                    shutdownDetail = "The AppDomain shut down because of a change to the App_GlobalResources folder or files contained in it."
                Case ApplicationShutdownReason.UnloadAppDomainCalled
                    shutdownDetail = "The AppDomain shut down because of a call to UnloadAppDomain."
                Case Else
                    shutdownDetail = "No shutdown reason provided."
            End Select

            IO.File.AppendAllText("c:\log\poolShutdown.txt", Now & " - " & shutdownReason & vbCrLf)
        Catch exc As Exception
        End Try
    End Sub

    Private Sub Global_asax_BeginRequest(sender As Object, e As EventArgs) Handles Me.BeginRequest
        If Request.IsSecureConnection = False Then
            Response.Redirect(Request.Url.ToString.Replace("http:/", "https:/"), True)
        End If
        Threading.Thread.CurrentThread.CurrentUICulture = New Globalization.CultureInfo("en-US")
    End Sub

    Private Sub Global_asax_AcquireRequestState(sender As Object, e As EventArgs) Handles Me.AcquireRequestState
        Try

            Dim Context As Web.HttpContext = Web.HttpContext.Current
            If Context.Session IsNot Nothing Then

                Dim dt As DateTime
                If DateTime.TryParse(Session("hit"), dt) = False Then
                    dt = DateTime.MinValue
                End If

                If dt.AddMinutes(25) < Now AndAlso SessionBasket.CurrentVisitor.User IsNot Nothing Then
                    SessionBasket.CurrentVisitor.User = Nothing
                    SessionBasket.Visitor.IsDirty = True
                    SessionBasket.Visitor = SessionBasket.Visitor

                    Web.HttpContext.Current.Items("sessionExpire") = 1
                    SessionBasket.Visitor.RecordLogoff()
                ElseIf Request.Url.AbsolutePath.ToLower.StartsWith("/api/site/") = False AndAlso
                        Request.Url.AbsolutePath.ToLower.StartsWith("/api/sumsub/") = False AndAlso
                    Request.Params("action") = "" Then
                    Context.Session.Item("hit") = Now

                    If SessionBasket.CurrentVisitor.User Is Nothing Then
                        SessionBasket.Visitor.RecordLogoff()
                    End If
                End If

                If Request.Url.AbsolutePath.StartsWith("/api/Site/") OrElse Request.Url.AbsolutePath.StartsWith("/api/SumSub/") OrElse Request.Params("action") <> "" Then
                    'REST API called
                    Select Case Request.Url.AbsolutePath
                        Case "/api/Site/transactionsGetInvoices"
                            'open API, let it go
                        Case "/api/Site/usersChangeGroup", "/api/Site/usersPinCustomer", "/api/Site/kycCountryStates"
                            'this API only need USER.  Customer not set yet
                            If SessionBasket.CurrentVisitor.User Is Nothing Then
                                Web.HttpContext.Current.Items("sessionExpire") = 1
                            End If
                        Case Else
                            If SessionBasket.CurrentVisitor.IsLoggedIn = False Then
                                Web.HttpContext.Current.Items("sessionExpire") = 1
                                SessionBasket.Visitor.RecordLogoff()
                            End If
                    End Select
                    Exit Sub
                ElseIf Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                    Response.Redirect("~/Login", True)
                    Exit Sub
                End If


                If Request.Url.AbsolutePath.ToLower <> "/login" AndAlso SessionBasket.IsIpBlockedUntil() > DateTime.MinValue Then
                    Response.Redirect("~/Login", True)
                    Exit Sub
                ElseIf Request.Url.AbsolutePath.ToLower = "/default.aspx" Then
                    If SessionBasket.CurrentVisitor.User IsNot Nothing Then
                        If Request.QueryString("logoff") = "1" Then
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
                            Response.Redirect("~/login", True)
                        Else
                            Response.Redirect("~/wallets", True)
                            Exit Sub
                        End If

                    Else
                        Response.Redirect("~/Login", True)
                        Exit Sub
                    End If
                End If


                Select Case Request.Url.AbsolutePath.ToLower
                    Case "/transfer", "/pay/bill", "/pay/withdraw", "/pay/wire", "/profiles", "/profile/vendor", "/profile/income", "/profile/bank", "/profile/wire", "/recipient", "/schedule", "/transactions", "/users", "/deposits", "/settings", "/exchanges", "/reserves", "/proxies", "/blockedips", "/reportadhoc", "/depositschedule", "/giftcards", "/wallets", "/accounts", "/billing", "/accountverification", "/verify/personal", "/verify/business", "/kyc", "/invoices"

                        Dim V As Visitor
                        Try
                            V = SessionBasket.CurrentVisitor
                        Catch ex As Exception
                            Web.HttpContext.Current.Items("sessionExpire") = 1
                            Web.HttpContext.Current.Items("sessionerror") = ex.Message
                            Exit Sub
                        End Try

                        If SessionBasket.CurrentVisitor.IsLoggedIn = False Then
                            If Request.Params("action") <> "" Then
                                Web.HttpContext.Current.Items("sessionExpire") = 1
                            Else
                                SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                Response.Redirect("~/Login", True)
                            End If
                            Exit Sub
                        ElseIf SessionBasket.CurrentVisitor.User.ResetPassRequired Then
                            If Request.Params("action") <> "" Then
                                Web.HttpContext.Current.Items("sessionExpire") = 1
                            Else
                                SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                Response.Redirect("~/Login?passreset=1", True)
                            End If
                            Exit Sub
                        ElseIf SessionBasket.CurrentVisitor.DeviceAuthorized = False Then
                            SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                            Response.Redirect("~/Login?authenticate=1", True)
                            Exit Sub
                        End If

                        Dim U As User = SessionBasket.CurrentVisitor.User
                        If Request.QueryString("switchC") <> "" Then
                            Dim switchData = Split(Common.Decrypt(Request.QueryString("switchC")), ",")
                            Dim c As Integer = switchData(0),
                                d As DateTime = switchData(1)
                            If SessionBasket.CurrentVisitor.ActiveCustomer.ID <> c Then
                                Dim Cust As Customer = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = c)
                                If Cust IsNot Nothing Then
                                    If U.KYCBlockLevel = 2 OrElse (Cust IsNot Nothing AndAlso (Cust.kycBlockLevel = 2 OrElse Cust.MasterUserBlock = 2)) Then
                                        V.ActiveCustomer = Nothing
                                    ElseIf Cust IsNot Nothing AndAlso Cust.MasterUserBlock = 1 Then
                                        V.ActiveCustomer = Nothing
                                    ElseIf Cust IsNot Nothing AndAlso Cust.MasterUserID <> U.ID AndAlso (Cust.KYCMasterUserBlock = 1 OrElse Cust.kycBlockLevel = 1) Then
                                        V.ActiveCustomer = Nothing
                                    Else
                                        V.ActiveCustomer = Cust
                                    End If
                                    V.IsDirty = True
                                    SessionBasket.Visitor = V

                                    If V.ActiveCustomer IsNot Nothing Then
                                        If V.SendSignInNotification(Cust, eNotificationType.MasterUserAlert) = False Then
                                            If V.User.NewDeviceUsed Then
                                                V.SendSignInNotification(Cust, eNotificationType.MasterUserCriticalAlert)
                                            End If
                                        End If
                                        Response.Redirect("~/wallets", True)
                                    Else
                                        Response.Redirect("~/login", True)
                                    End If
                                    Exit Select
                                End If
                            End If
                        End If

                        Dim UP As UserPermission = SessionBasket.CurrentVisitor.ActiveCustomer.Permission

                        If U.SuperUser = False AndAlso UP.AllowProfiles = False Then
                            Select Case Request.Url.AbsolutePath.ToLower
                                Case "/profiles", "/profile/vendor", "/profile/income", "/profile/bank", "/profile/wire"
                                    If Request.Params("action") <> "" Then
                                        Web.HttpContext.Current.Items("sessionExpire") = 1
                                    Else
                                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                        Response.Redirect("~/Login?permission=0", True)
                                    End If
                                    Exit Sub
                            End Select
                        End If

                        If U.SuperUser = False AndAlso UP.AllowRecipient = False Then
                            Select Case Request.Url.AbsolutePath.ToLower
                                Case "/recipient"
                                    If Request.Params("action") <> "" Then
                                        Web.HttpContext.Current.Items("sessionExpire") = 1
                                    Else
                                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                        Response.Redirect("~/Login?permission=0", True)
                                    End If
                                    Exit Sub
                            End Select
                        End If

                        If U.SuperUser = False AndAlso UP.AllowTransfer = False Then
                            Select Case Request.Url.AbsolutePath.ToLower
                                Case "/transfer", "/pay/bill", "/pay/withdraw", "/pay/wire", "/schedule", "/deposits", "/accounts", "/billing"
                                    If Request.Params("action") <> "" Then
                                        Web.HttpContext.Current.Items("sessionExpire") = 1
                                    Else
                                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                        Response.Redirect("~/Login?permission=0", True)
                                    End If
                                    Exit Sub
                            End Select
                        End If

                        If U.SuperUser = False AndAlso UP.AllowDepositSchedule = False Then
                            Select Case Request.Url.AbsolutePath.ToLower
                                Case "/depositschedule"
                                    If Request.Params("action") <> "" Then
                                        Web.HttpContext.Current.Items("sessionExpire") = 1
                                    Else
                                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                        Response.Redirect("~/Login?permission=0", True)
                                    End If
                                    Exit Sub
                            End Select
                        End If

                        If U.SuperUser = False AndAlso UP.AllowUsers = False Then
                            Select Case Request.Url.AbsolutePath.ToLower
                                Case "/users", "/verify/personal", "/verify/business", "/accountverification"
                                    If Request.Params("action") <> "" Then
                                        Web.HttpContext.Current.Items("sessionExpire") = 1
                                    Else
                                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                        Response.Redirect("~/Login?permission=0", True)
                                    End If
                                    Exit Sub
                            End Select
                        End If

                        If U.SuperUser = False AndAlso UP.AllowInvoices = False AndAlso UP.AllowInternalInvoices = False Then
                            Select Case Request.Url.AbsolutePath.ToLower
                                Case "/transactions", "/wallets", "/invoices"
                                    If Request.Params("action") <> "" Then
                                        Web.HttpContext.Current.Items("sessionExpire") = 1
                                    Else
                                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                        Response.Redirect("~/Login?permission=0", True)
                                    End If
                                    Exit Sub
                            End Select
                        End If

                        If U.SuperUser = False AndAlso (UP.AllowProfiles = False OrElse UP.AllowTransfer = False) Then
                            Select Case Request.Url.AbsolutePath.ToLower
                                Case "/giftcards"
                                    If Request.Params("action") <> "" Then
                                        Web.HttpContext.Current.Items("sessionExpire") = 1
                                    Else
                                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                        Response.Redirect("~/Login?permission=0", True)
                                    End If
                                    Exit Sub
                            End Select
                        End If

                        If SessionBasket.CurrentVisitor.ActiveCustomer.IsMaster = False AndAlso U.SuperUser = False Then
                            Select Case Request.Url.AbsolutePath.ToLower
                                Case "/exchanges", "/proxies", "/reserves", "/kyc", "/blockedips", "/reportadhoc"
                                    If Request.Params("action") <> "" Then
                                        Web.HttpContext.Current.Items("sessionExpire") = 1
                                    Else
                                        SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                                        Response.Redirect("~/Login?permission=0", True)
                                    End If
                                    Exit Sub
                            End Select
                        End If

                        If U.KYCBlockLevel > 0 Then
                            Web.HttpContext.Current.Items("sessionExpire") = 1
                            Web.HttpContext.Current.Items("sessionerror") = U.KYCBlockReason
                            Response.Redirect("~/Login", True)
                            Exit Sub
                        End If

                        SessionBasket.WaitingURL = ""
                    Case "/newcustomer"
                        If SessionBasket.CurrentVisitor.IsLoggedIn = False OrElse SessionBasket.CurrentVisitor.User.SuperUser = False Then
                            SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                            Response.Redirect("~/Login?permission=0", True)
                            Exit Sub
                        End If
                    Case "/cashflow"
                        If SessionBasket.CurrentVisitor.IsLoggedIn = False OrElse SessionBasket.CurrentVisitor.ActiveCustomer.IsMaster = False Then
                            SessionBasket.WaitingURL = "~" & Request.Url.AbsolutePath
                            Response.Redirect("~/Login?permission=0", True)
                            Exit Sub
                        End If
                    Case "/invoice"
                        'do nothing.  open page
                    Case Else
                        If Request.Url.AbsolutePath.ToLower <> "/login" Then
                            SessionBasket.WaitingURL = ""
                        End If
                End Select

                Dim Theme As Theme = SessionBasket.CurrentTheme(Request.Url.Host)

                Web.HttpContext.Current.Items("_themeID") = Theme.ID
            End If
        Catch ex As Threading.ThreadAbortException
            'do nothing
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\globalError.txt", Now & " - " & ex.ToString & vbCrLf & "----------------" & vbCrLf)
        End Try
    End Sub

    Private Sub Global_asax_EndRequest(sender As Object, e As EventArgs) Handles Me.EndRequest

    End Sub
End Class