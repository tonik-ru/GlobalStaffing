Imports System.Data.SqlClient
Imports System.Windows
Imports System.Windows.Documents
Imports Fido2NetLib
Imports Microsoft.Ajax.Utilities
Imports Org.BouncyCastle.Crypto.Engines
Imports Org.BouncyCastle.Ocsp
Imports VaultClient

<Serializable()>
Public Class Visitor
    Public Sub New()
        IsDirty = True
    End Sub

    Public Property SessionID As String
    Public Property IsDirty As Boolean

    Public Property Customers As List(Of Customer)
    Public Property CameFrom As String
    Public Property CameTo As String
    Public Property IPAddress As String
    Public Property LocationCountry As String
    Public Property LocationRegion As String
    Public Property LocationPostal As String
    Public Property LocationCity As String
    Public Property LocationLat As Decimal
    Public Property LocationLon As Decimal

    Private _User As User
    Private _ActiveCustomer As Customer

    Public authorizedDevice As Boolean
    Public authorizedDeviceDate As DateTime
    Public deviceInvalidateDate As DateTime
    Public OutsideAuthonticationNeeded As Boolean
    Public OutsideAuthonticationReason As String

    'Public RecentLoginAttempts As Integer
    Public LoginAttempts As Integer
    Public BlockLevel As Integer
    Public NewBlockLevel As Integer
    Public DangerMgr As New DangerScoreMgr

    Public Property User As User
        Get
            Return _User
        End Get
        Set(value As User)
            Dim params As New List(Of SqlParameter)
            If value IsNot Nothing AndAlso (_User Is Nothing OrElse _User.ID <> value.ID) Then
                params.Add(New SqlParameter("@createdBy", value.ID))
                params.Add(New SqlParameter("@typeID", 8))
                params.Add(New SqlParameter("@userID", value.ID))

                Dim C As New Web.HttpCookie("lauc")
                C.HttpOnly = False
                C.Path += ";SameSite=Strict"
                C.Value = Common.Encrypt(value.ID & "~" & 0)
                C.Expires = Now.AddDays(1)
                HttpContext.Current.Response.Cookies.Add(C)

            ElseIf value Is Nothing AndAlso _User IsNot Nothing Then
                params.Add(New SqlParameter("@createdBy", _User.ID))
                params.Add(New SqlParameter("@typeID", 9))
                params.Add(New SqlParameter("@userID", _User.ID))
                If _ActiveCustomer IsNot Nothing Then
                    params.Add(New SqlParameter("@customerID", _ActiveCustomer.ID))
                End If

                Dim C As Web.HttpCookie = HttpContext.Current.Request.Cookies("lauc")
                If C IsNot Nothing Then
                    C = New Web.HttpCookie("lauc")
                    C.HttpOnly = False
                    C.Path += ";SameSite=Strict"
                    C.Expires = Now.AddDays(-1)
                    HttpContext.Current.Response.Cookies.Add(C)
                End If
            End If

            If value Is Nothing Then
                _ActiveCustomer = Nothing
                Customers = Nothing
                DangerMgr = New DangerScoreMgr
            End If

            Dim prevValue = _User
            _User = value

            Try
                If params.Count > 0 Then
                    If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                        params.Add(New SqlParameter("@details", "session expired")) 'will never trigger because visitor is out of cache and we don't know who was it
                    ElseIf Web.HttpContext.Current.Request.QueryString("logoff") = "1" Then
                        params.Add(New SqlParameter("@details", "user requested"))
                    Else
                        params.Add(New SqlParameter("@details", ""))
                    End If

                    If value IsNot Nothing Then
                        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
                    End If

                    Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                    Dim DT As DataTable
                    DT = DB.ExecuteDT(CN, "spSaveEventLog", params.ToArray)
                End If
            Catch ex As Exception
                _User = prevValue

                Throw
            End Try

        End Set
    End Property

    Public ReadOnly Property isActiveCustomerReady As Boolean
        Get
            Return (_ActiveCustomer IsNot Nothing AndAlso _ActiveCustomer.FeeServiceWallet <> "")
        End Get
    End Property

    Public Property ActiveCustomer As Customer
        Get
            Return _ActiveCustomer
        End Get
        Set(value As Customer)
            Dim params As New List(Of SqlParameter)
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            If value IsNot Nothing AndAlso (_ActiveCustomer Is Nothing OrElse _ActiveCustomer.ID <> value.ID) Then
                DB.ExecuteDT(CN, "spSaveUserCustomerVisit", New SqlParameter() {New SqlParameter("@userID", User.ID), New SqlParameter("@customerID", value.ID)})

                params.Add(New SqlParameter("@createdBy", User.ID))
                params.Add(New SqlParameter("@typeID", 8))
                params.Add(New SqlParameter("@customerID", value.ID))
                params.Add(New SqlParameter("@userID", User.ID))
            ElseIf value Is Nothing AndAlso _ActiveCustomer IsNot Nothing Then
                params.Add(New SqlParameter("@createdBy", User.ID))
                params.Add(New SqlParameter("@typeID", 9))
                params.Add(New SqlParameter("@customerID", _ActiveCustomer.ID))
                params.Add(New SqlParameter("@userID", User.ID))
            End If

            If params.Count > 0 Then
                params.Add(New SqlParameter("@details", "switching account"))
                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                Dim DT As DataTable
                DT = DB.ExecuteDT(CN, "spSaveEventLog", params.ToArray)

                If value IsNot Nothing Then
                    Dim C As New Web.HttpCookie("lauc")
                    C.HttpOnly = False
                    C.Path += ";SameSite=Strict"
                    C.Value = Common.Encrypt(User.ID & "~" & value.ID)
                    C.Expires = Now.AddDays(1)
                    HttpContext.Current.Response.Cookies.Add(C)
                Else
                    Dim C As Web.HttpCookie = HttpContext.Current.Request.Cookies("lauc")
                    If C IsNot Nothing Then
                        C = New Web.HttpCookie("lauc")
                        C.HttpOnly = False
                        C.Path += ";SameSite=Strict"
                        C.Expires = Now.AddDays(-1)
                        HttpContext.Current.Response.Cookies.Add(C)
                    End If
                End If
            End If

            _ActiveCustomer = value

            If _ActiveCustomer IsNot Nothing Then
                FillActiveCustomer()
            End If
        End Set
    End Property


    Public Sub RecordLogoff(lauc As String, lld As String)
        If String.IsNullOrWhiteSpace(lauc) = False Then
            Dim text As String = Common.Decrypt(lauc)
            Dim userID As Integer = Val(Split(text, "~")(0))
            Dim customerID As Integer = Val(Split(text, "~")(1))
            Dim dt As DateTime = DateTime.MinValue

            If String.IsNullOrWhiteSpace(lld) = False Then
                Dim parts = Split(Common.Decrypt(lld), "~")
                Dim lastUserId As Integer = parts(1)
                Dim lastLoginDt As DateTime = parts(0)

                If userID = lastUserId AndAlso lastLoginDt.AddMinutes(40) < Now Then
                    dt = lastLoginDt.AddMinutes(40)
                End If
            End If

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@createdBy", userID))
            params.Add(New SqlParameter("@typeID", 9))
            params.Add(New SqlParameter("@userID", userID))
            params.Add(New SqlParameter("@customerID", customerID))
            params.Add(New SqlParameter("@details", "session expired"))
            If dt > DateTime.MinValue Then params.Add(New SqlParameter("@createDate", dt))


            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            DB.ExecuteDT(CN, "spSaveEventLog", params.ToArray)

            Dim C As HttpCookie
            C = New Web.HttpCookie("lauc")
            C.HttpOnly = False
            C.Path += ";SameSite=Strict"
            C.Expires = Now.AddDays(-1)
            HttpContext.Current.Response.Cookies.Add(C)
        End If
    End Sub

    Public ReadOnly Property DeviceAuthorized As Boolean
        Get
            If authorizedDevice Then
                Return True
            ElseIf User IsNot Nothing AndAlso User.TwoFactorKeyID = "" Then
                'dont require 2fa for startup account
                If Customers IsNot Nothing AndAlso Customers.Count > 0 Then
                    Try
                        If Customers.FirstOrDefault(Function(x)
                                                        If x Is Nothing Then
                                                            Throw New Exception("Invalid Customer record detected")
                                                        ElseIf x.Accounts Is Nothing Then
                                                            Throw New Exception("Accounts missing. Customer:" & x.Name)
                                                        ElseIf x.allowReserve AndAlso x.EntryWallet Is Nothing Then
                                                            Throw New Exception("Entry Wallet missing. Customer:" & x.Name)
                                                        ElseIf x.allowReserve AndAlso String.IsNullOrEmpty(x.EntryWallet.CoinCode) Then
                                                            Throw New Exception("Entry Wallet Coin missing. Customer:" & x.Name & " / Wallet: " & x.EntryWallet.ID)
                                                        End If
                                                        Return x.Accounts.Exists(Function(z) SessionBasket.AvailableFunds(x.ID, z.Address, z.CoinCode).availableFiat >= 20)
                                                    End Function) IsNot Nothing Then
                            Return False
                        Else
                            Return True
                        End If
                    Catch ex As Exception
                        LogError("DeviceAuthorized", ex.ToString)
                        Return False
                    End Try
                End If
                Return False
            Else
                Return False
            End If
        End Get
    End Property

    Public ReadOnly Property IsLoggedIn As Boolean
        Get
            Return (ActiveCustomer IsNot Nothing AndAlso User IsNot Nothing)
        End Get
    End Property

    'Public Function Login(Cn As SqlConnection, UserID As Integer, IPAddress As String)
    '    Dim params As New List(Of SqlParameter)
    '    params.Add(New SqlParameter("@userid", UserID))
    '    params.Add(New SqlParameter("@ipAddress", IPAddress))
    '    params.Add(New SqlParameter("@themeID", Web.HttpContext.Current.Items("_themeID")))

    '    Dim DS As DataSet = DB.ExecuteDS(Cn, "spLoginUser", params.ToArray)
    '    DS.Tables(0).TableName = "Status"
    '    DS.Tables(1).TableName = "Customer"
    '    DS.Tables(2).TableName = "Coin"
    '    DS.Tables(3).TableName = "Wallet"
    '    DS.Tables(4).TableName = "User"

    '    Return PopulateUser(DS, Nothing)
    'End Function

    Public Function Login(CN As SqlConnection, Username As String, Password As String, Fingerprint As String, InviteID As Integer, lauc As String, lld As String, lad As String, biometric As AuthenticatorAssertionRawResponse) As DataItem
        If String.IsNullOrEmpty(Fingerprint) Then
            Throw New gsExceptionEx("We couldn’t verify your device. Please try signing in again.", "browserIdentError", "", True)
        End If
        If Len(Password) > 20 Then
            Throw New gsException("Password is not valid")
        End If

        Dim matches As MatchCollection = Regex.Matches(Fingerprint, "(?<name>.+?)\=(?<value>.*?)(\Z|\&)")
        Dim data As New Dictionary(Of String, String)
        Dim params As New List(Of SqlParameter)
        Dim Context As Web.HttpContext = Web.HttpContext.Current

        For Each M As Match In matches
            data(M.Groups("name").Value) = M.Groups("value").Value
        Next

        'collect IP info
        Dim url As String = ""
        Try
            Dim isMobile As String = ""
            data.TryGetValue("mobile", isMobile)

            url = "https://www.ipqualityscore.com/api/json/ip/dsLXoz19ndhZUtu5LXX2L3K1gt6zoU8h/" & IPAddress & "?" &
                    "strictness=0" &
                    "&allow_public_access_points=false" &
                    "&fast=true" &
                    "&lighter_penalties=false" &
                    "&mobile=" & If(Common.ConvertBoolean(isMobile), "true", "false") &
                    "&user_agent=" & Context.Request.ServerVariables("HTTP_USER_AGENT") &
                    "&user_language=" & Context.Request.ServerVariables("HTTP_ACCEPT_LANGUAGE")
            Dim json As String
            Using wc As New Net.WebClient
                json = wc.DownloadString(url)
            End Using

            Dim ser = New System.Web.Script.Serialization.JavaScriptSerializer
            Dim obj = ser.DeserializeObject(json)
            If TypeOf obj Is Dictionary(Of String, Object) Then
                Dim d = CType(obj, Dictionary(Of String, Object))

                data("connection_type") = Left(d("connection_type"), 1) '"Residential", "Corporate", "Education", "Mobile", or "Data Center".
                data("proxy") = Common.ConvertBoolean(d("proxy")) 'true, false
                data("vpn") = Common.ConvertBoolean(d("vpn")) 'true, false
                data("tor") = Common.ConvertBoolean(d("tor")) 'true, false
                data("active_vpn") = Common.ConvertBoolean(d("active_vpn")) 'true, false
                data("active_tor") = Common.ConvertBoolean(d("active_tor")) 'true, false
                data("recent_abuse") = Common.ConvertBoolean(d("recent_abuse")) 'true, false
                data("bot_status") = Common.ConvertBoolean(d("bot_status")) 'true, false
                Select Case d("abuse_velocity")
                    Case "high" : data("abuse_velocity") = 3
                    Case "medium" : data("abuse_velocity") = 2
                    Case "low" : data("abuse_velocity") = 1
                    Case "none" : data("abuse_velocity") = 0
                    Case Else : data("abuse_velocity") = 0 'ex: Premium required.
                End Select
                data("fraud_score") = Val(d("fraud_score"))
            End If
        Catch ex As Exception
            OutsideAuthonticationNeeded = True
            OutsideAuthonticationReason = "Fingerprint not available"

            data("connection_type") = ""
            data("proxy") = ""
            data("vpn") = ""
            data("tor") = ""
            data("active_vpn") = ""
            data("active_tor") = ""
            data("recent_abuse") = ""
            data("bot_status") = ""
            data("abuse_velocity") = ""
            data("fraud_score") = 0
            'LogError("Login - ip quality error for [" & url & "]", ex.ToString)
        End Try


        If String.IsNullOrWhiteSpace(lauc) = False Then
            params.Add(New SqlParameter("@authorizedDevice", 1))
        End If
        If String.IsNullOrWhiteSpace(lld) = False Then
            Dim parts = Split(Common.Decrypt(lld), "~")
            params.Add(New SqlParameter("@lastLoginDt", parts(0)))
            params.Add(New SqlParameter("@lastUserId", parts(1)))
        End If

        Try
            Dim sha1Obj As New Security.Cryptography.SHA1CryptoServiceProvider
            Dim bytesToHash() As Byte = System.Text.Encoding.ASCII.GetBytes(data("canvas"))
            bytesToHash = sha1Obj.ComputeHash(bytesToHash)
            Dim canvasHash As String = ""
            For Each b As Byte In bytesToHash
                canvasHash += b.ToString("x2")
            Next

            params.Add(New SqlParameter("@fpPlugin", data("plugins")))
            params.Add(New SqlParameter("@fpFonts", data("fonts")))
            params.Add(New SqlParameter("@fpOs", data("os")))
            params.Add(New SqlParameter("@fpOsVersion", data("osVersion")))
            params.Add(New SqlParameter("@fpBrowser", data("browser")))
            params.Add(New SqlParameter("@fpBrowserVersion", data("browserVersion")))
            params.Add(New SqlParameter("@fpMobile", CBool(data("mobile"))))
            params.Add(New SqlParameter("@fpCookies", CBool(data("cookies"))))
            params.Add(New SqlParameter("@fpResolutionX", Split(data("resolution"), " x ")(0)))
            params.Add(New SqlParameter("@fpResolutionY", Split(data("resolution"), " x ")(1)))
            params.Add(New SqlParameter("@fpCanvas", data("canvas")))
            params.Add(New SqlParameter("@fpCanvasHash", canvasHash))

            params.Add(New SqlParameter("@fpAccept", Context.Request.ServerVariables("HTTP_ACCEPT")))
            params.Add(New SqlParameter("@fpEncoding", Context.Request.ServerVariables("HTTP_ACCEPT_ENCODING")))
            params.Add(New SqlParameter("@fpLanguage", Context.Request.ServerVariables("HTTP_ACCEPT_LANGUAGE")))

            If data("connection_type") <> "" Then params.Add(New SqlParameter("@ipconnectiontype", data("connection_type")))
            If data("proxy") <> "" Then params.Add(New SqlParameter("@ipproxy", data("proxy")))
            If data("vpn") <> "" Then params.Add(New SqlParameter("@ipvpn", data("vpn")))
            If data("tor") <> "" Then params.Add(New SqlParameter("@iptor", data("tor")))
            If data("active_vpn") <> "" Then params.Add(New SqlParameter("@ipactivevpn", data("active_vpn")))
            If data("active_tor") <> "" Then params.Add(New SqlParameter("@ipActiveTor", data("active_tor")))
            If data("recent_abuse") <> "" Then params.Add(New SqlParameter("@ipRecentAbuse", data("recent_abuse")))
            If data("bot_status") <> "" Then params.Add(New SqlParameter("@ipBot", data("bot_status")))
            If data("abuse_velocity") <> "" Then params.Add(New SqlParameter("@ipabusevelocity", data("abuse_velocity")))
            If data("fraud_score") <> "" Then params.Add(New SqlParameter("@ipfraudscore", data("fraud_score")))

        Catch ex As Exception
            OutsideAuthonticationNeeded = True
            OutsideAuthonticationReason = "Fingerprint not available"

            LogError("Login", ex.ToString)
            Return New DataItem() With {.ID = 1, .Value = "Browser verification is currently unavailable. Please refresh your browser and try again."}
        End Try


        params.Add(New SqlParameter("@themeID", Web.HttpContext.Current.Items("_themeID")))
        params.Add(New SqlParameter("@username", Username))
        params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(Password, Common.Key)))
        params.Add(New SqlParameter("@clearPass", Password))
        If biometric IsNot Nothing Then
            Dim res = Biometrics.MakeAssertion(biometric)
            params.Add(New SqlParameter("@biometricID", Convert.ToBase64String(biometric.Id)))
        End If
        params.Add(New SqlParameter("@ipAddress", IPAddress))
        If InviteID > 0 Then params.Add(New SqlParameter("@inviteID", InviteID))

        params.Add(New SqlParameter("@country", LocationCountry))
        params.Add(New SqlParameter("@region", LocationRegion))
        params.Add(New SqlParameter("@postalCode", LocationPostal))
        params.Add(New SqlParameter("@lat", LocationLat))
        params.Add(New SqlParameter("@lon", LocationLon))


        Dim DS As DataSet
        Dim errors As DataItem
        Try
            If SessionBasket.IsIpBlockedUntil() > DateTime.MinValue Then
                Me.BlockLevel = 1
                errors = New DataItem() With {.ID = 10, .Value = "Invalid Credentials.", .Value2 = "",
                                                .Value3 = "",
                                                .Value4 = ""}
            Else
                DS = DB.ExecuteDS(CN, "spLoginUser", params.ToArray)

                DS.Tables(0).TableName = "Status"
                DS.Tables(1).TableName = "Customer"
                'DS.Tables(2).TableName = "Coin"
                'DS.Tables(3).TableName = "Wallet"
                DS.Tables(2).TableName = "User"
                'DS.Tables(3).TableName = "Notification"
                DS.Tables(3).TableName = "Profiles"

                errors = PopulateUser(DS, data)
            End If
        Catch ex As HackException
            errors = New DataItem() With {.ID = 10, .Value = "Invalid Credentials.", .Value2 = "",
                                                            .Value3 = "",
                                                            .Value4 = ""}

            LoginAttempts = 5  'force trigger ip block
        Catch ex As Exception When ex.ToString.Contains("Execution Timeout Expired")
            errors = New DataItem() With {.ID = 10, .Value = "Server is busy.  Please try again in a minute", .Value2 = "",
                                                            .Value3 = "",
                                                            .Value4 = ""}
        End Try

        If errors.ID = "" Then
            If biometric IsNot Nothing Then
                authorizedDevice = True
                authorizedDeviceDate = Now
            End If

            If String.IsNullOrWhiteSpace(lad) = False Then
                Try
                    Dim text As String = Common.Decrypt(lad)
                    Dim parts As String() = Split(text, "~")
                    Dim created As DateTime = parts(0)
                    Dim ipAddress As String = parts(1)
                    Dim os As String = parts(2)
                    Dim osVersion As String = parts(3)
                    Dim browser As String = parts(4)
                    Dim browserVersion As String = parts(5)
                    Dim resolution As String = parts(6)
                    If created.AddMonths(1) < Now Then
                        Throw New Exception("bad cookie date")
                    End If
                    If User.FingerprintData("os") <> os OrElse User.FingerprintData("osVersion") <> osVersion OrElse User.FingerprintData("browser") <> browser OrElse User.FingerprintData("browserVersion") <> browserVersion OrElse User.FingerprintData("resolution") <> resolution Then
                        Throw New Exception("bad cookie fp")
                    End If

                    authorizedDevice = True
                    authorizedDeviceDate = created
                Catch ex As Exception
                    Try
                        Context.Response.Cookies.Remove("lad")
                    Catch ex2 As Exception
                    End Try
                    Dim C As New Web.HttpCookie("lad")
                    C.Path += ";SameSite=Strict"
                    C.Expires = Now.AddDays(-1)
                    Context.Response.Cookies.Add(C)
                End Try
            End If

            Dim C3 As New Web.HttpCookie("lld")
            C3.HttpOnly = False
            C3.Path += ";SameSite=Strict"
            C3.Value = Common.Encrypt(Now.ToString & "~" & User.ID)
            C3.Expires = Now.AddMonths(6)
            Context.Response.Cookies.Add(C3)
        End If

        IsDirty = True
        SessionBasket.Visitor = Me

        Return errors
    End Function

    Public Sub SetAuthorizeDeviceCookie(Response As HttpResponse)
        Dim C As New Web.HttpCookie("lad")
        C.Path += ";SameSite=Strict"
        C.Value = Common.Encrypt(Now.ToString & "~" & IPAddress & "~" & User.FingerprintData("os") & "~" & User.FingerprintData("osVersion") & "~" & User.FingerprintData("browser") & "~" & User.FingerprintData("browserVersion") & "~" & User.FingerprintData("resolution"))
        C.Expires = Now.AddMonths(1)
        Response.Cookies.Add(C)
    End Sub

    Private Function PopulateUser(DS As DataSet, data As Dictionary(Of String, String)) As DataItem
        Dim errorOut As DataItem
        Dim R As DataRow = DS.Tables("Status").Rows(0)

        Dim status As Integer = R.Item("status")
        Select Case status
            Case 1, 2, 3

                If status = 1 Then
                    errorOut = New DataItem() With {.ID = 1, .Value = "Invalid Credentials."} 'bad username
                ElseIf status = 2 Then
                    errorOut = New DataItem() With {.ID = 2, .Value = "Invalid Credentials."} 'bad password
                ElseIf status = 3 Then
                    errorOut = New DataItem() With {.ID = 3, .Value = "Restricted IP Address."}
                Else
                    errorOut = New DataItem() With {.ID = 1, .Value = "unknown"}
                End If

                Me.LoginAttempts = R.Item("attempts")
                Me.BlockLevel = R.Item("blockLevel")
                Me.NewBlockLevel = R.Item("newBlockLevel")
                'Me.RecentLoginAttempts = 0

                If 5 - Me.LoginAttempts > 0 Then
                    errorOut.Value2 = 5 - Me.LoginAttempts & " attempts remaining."
                End If

            Case Else
                Me.LoginAttempts = 0
                Me.BlockLevel = 0
                Me.NewBlockLevel = 0
                'Me.RecentLoginAttempts = R.Item("recentAttempts")
                errorOut = New DataItem() With {.ID = "", .Value = ""}

                deviceInvalidateDate = Common.ConvertDate(R.Item("invalidateDate"))

                Customers = New List(Of Customer)
                For Each Row As DataRow In DS.Tables("Customer").Select("deleteDate is null")
                    Dim C = New Customer(Row, Nothing, Nothing)
                    Customers.Add(C)
                Next

                Dim uR As DataRow = DS.Tables("User").Rows(0)
                User = New User(R, uR, data, DS.Tables("Profiles").Select().Select(Function(x) CInt(x.Item("profileID"))).ToList)

                If Val(uR.Item("lastCustomerID").ToString) > 0 Then
                    Dim C = Customers.FirstOrDefault(Function(x) x.ID = Val(uR.Item("lastCustomerID")))
                    If C IsNot Nothing AndAlso C.kycBlockLevel < 2 Then
                        ActiveCustomer = C
                    End If
                End If
        End Select

        Return errorOut
    End Function

    Private Function FillActiveCustomer() As Boolean
        Dim activeCustomer = _ActiveCustomer

        If ActiveCustomer.FeeServiceWallet <> "" Then
            Return True
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim DS = DB.ExecuteDS(CN, "spGetActiveCustomer", New SqlParameter() {New SqlParameter("@customerID", ActiveCustomer.ID), New SqlParameter("userid", User.ID)})
        DS.Tables(0).TableName = "User"
        DS.Tables(1).TableName = "Coin"
        DS.Tables(2).TableName = "Wallet"

        Dim R As DataRow = DS.Tables("User").Rows(0)
        With ActiveCustomer
            .FeeServiceWallet = R.Item("feeServiceWallet").ToString
            .AvgPayment = Common.ConvertDecimal(R("avgPayment"))
            .GiftCardCount = Common.ConvertInteger(R("giftCards"))
            .NewProfilesCount = Common.ConvertInteger(R("newProfiles"))
        End With

        Dim coinsRows = DS.Tables("Coin").Select.ToArray
        'Dim allowBB As Boolean = coinsRows.FirstOrDefault(Function(x) x("bbCoinCode").ToString <> "") IsNot Nothing

        activeCustomer.PopulateCoins(coinsRows)

        Dim accountRows = DS.Tables("Wallet").Select.ToArray
        activeCustomer.PopulateAccounts(accountRows)
        activeCustomer.GroupAccounts()

        Return True
    End Function

    Public Function SendSignInNotification(Customer As Customer, AlertType As eNotificationType) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme("")
        Dim U As User = User

        Dim ret As Boolean = False

        If SessionBasket.IsLocalAccess Then
            Return ret
        End If

        Dim accountName As String
        accountName = Theme.Name

        Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(IPAddress)
        Dim masterMobile As String = SessionBasket.SMSNotifications(Customer.ID, AlertType)
        If masterMobile <> "" Then
            Dim text As String = "New sign-in (" & U.Username & ") to your " & accountName & " account (" & Customer.Name & "). Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & IPAddress

            Theme.SendSMS(masterMobile, text)
            ret = True
        End If

        Dim masterEmail As String = SessionBasket.EmailNotifications(Customer.ID, AlertType)
        If masterEmail <> "" Then
            Try
                Dim subject As String = "New sign-in to your " & accountName & " account (" & Customer.Name & ")"
                Dim body As String = "<h4>A new device was used to sign in  (" & User.Username & ") to your " & accountName & " account:</h4>
                            <ul>
                                <li><b>Customer:</b> " & Customer.Name & "</li>
                                <li><b>Account:</b> " & U.Email & "</li>
                                <li><b>Device:</b> " & U.FingerprintData("os") & " " & U.FingerprintData("osVersion") & " " & U.FingerprintData("browser") & " " & U.FingerprintData("browserVersion") & "</li>
                                <li><b>Location:</b> " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated)</li>
                                <li><b>IP address:</b> " & IPAddress & "</li>
                            </ul>
                            <p>If you don't recognize this activity, we recommend that you <a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>change your password</a> immediately to secure your account.</p>
                            <br>
                            <p>
                            </p><center>
                                <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                </center>
                            <p></p>"


                Theme.SendEmail(masterEmail, subject, body, "")
                ret = True
            Catch ex As Exception
                LogError("SendAdminNotification " & U.FingerprintData.ContainsKey("os") & " " & U.FingerprintData.ContainsKey("osVersion") & " " & U.FingerprintData("browser") & " " & U.FingerprintData("browserVersion"), ex.ToString)
            End Try
        End If

        Return ret
    End Function


    Public Function LogError(Location As String, errText As String) As String
        Dim userID As String = "[User --]"
        Dim customerID As String = "[Customer --]"
        If User IsNot Nothing Then
            userID = "[User " & User.ID & " - " & User.Username & "]"
        End If
        If ActiveCustomer IsNot Nothing Then
            customerID = "[Customer " & ActiveCustomer.ID & " - " & ActiveCustomer.Name & "]"
        End If

        Dim txt = $"{Now} {Location}: {userID} {customerID} {vbCrLf} {errText}"
        IO.File.AppendAllText("c:\log\webError.txt", txt & vbCrLf & "--------------------------" & vbCrLf)

        Return txt
    End Function


    Public Function Render2faCode(Reset As Boolean) As twoFA
        Dim output As New twoFA

        If Me.User.TwoFactorKeyID = "" OrElse Reset Then
            output.exists = True

            Dim R As Random = New Random(Now.Millisecond)

            Dim i As Integer
            Dim pharse As String = ""
            Dim LetterCode As Integer = 0

            For i = 1 To 15
                If R.Next(1, 3) = 1 Then
                    LetterCode = Math.Min(R.Next(65, 91), 90)
                Else
                    LetterCode = Math.Min(R.Next(48, 58), 57)
                End If

                If pharse <> "" Then
                    If Asc(Right(pharse, 1)) = LetterCode OrElse Chr(LetterCode) = "O" Then
                        i = i - 1
                    Else
                        pharse &= Chr(LetterCode)
                    End If
                Else
                    pharse = Chr(LetterCode)
                End If
            Next

            Me.User.TwoFactorKey = pharse
            Me.IsDirty = True
            SessionBasket.Visitor = Me

        End If

        Dim authenticator As New Google.Authenticator.TwoFactorAuthenticator
        Dim result As Google.Authenticator.SetupCode = authenticator.GenerateSetupCode(SessionBasket.CurrentTheme("").Name, SessionBasket.CurrentTheme("").Name.Replace(" ", ""), Me.User.TwoFactorKey, False)

        If output.exists Then
            output.url = result.QrCodeSetupImageUrl
            output.entryKey = result.ManualEntryKey
        End If

        Return output
    End Function

    Public Function GetUserInfoFromString(CN As SqlConnection, ParamType As Integer, Param As String) As Dictionary(Of String, String)
        Dim rawData As String()
        Dim R As DataRow
        Try
            rawData = Split(Common.Decrypt(HttpUtility.UrlDecode(Param)), ",")
        Catch ex As Exception
            Throw New gsException("Reset Link is not valid")
        End Try

        Dim expireDate As DateTime
        Dim userID As Integer
        Dim username As String = ""
        Dim pass As String = ""
        Dim email As String = ""

        Select Case ParamType
            Case 1 'tempPasswordString
                expireDate = CDate(rawData(0))
                userID = CInt(rawData(1))
                username = rawData(2)
                pass = rawData(3)
                email = rawData(4)
            Case 2 'resetPassword
                expireDate = CDate(rawData(0))
                userID = CInt(rawData(1))
                username = rawData(2)
                email = rawData(3)
            Case 3
                Throw New Exception("Reset Link is not valid")
        End Select

        If expireDate < Now Then
            Throw New gsException("Reset Link is expired")
        End If

        Try
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@customerID", 0))
            pList.Add(New SqlParameter("@email", email))
            If pass <> "" Then pList.Add(New SqlParameter("@password", Common.Encrypt(pass)))  'make sure user is found, and password can be changed only once


            Dim DT = DB.ExecuteDT(CN, "spGetUser", pList.ToArray)
            R = DT.Rows(0)

            Dim output As New Dictionary(Of String, String)
            output.Add("userid", userID)
            output.Add("username", username)
            output.Add("email", email)
            output.Add("emailSecurityCode", R("emailSecurityCode").ToString)

            Return output
        Catch ex As Exception
            Throw New gsException("Reset Link is not valid")
        End Try

        Return Nothing
    End Function

    Public Function ResetTempPassword(CN As SqlConnection, req As LoginInput) As String
        If String.IsNullOrEmpty(req.tempPass) Then
            Return LabelMgr.GetText(LabelMgr.eType.Err, "loginPass1")
        ElseIf Common.ValidatePassword(req.tempPass) = False Then
            Return LabelMgr.GetText(LabelMgr.eType.Err, "loginPass3")
        End If

        Dim userInfo = GetUserInfoFromString(CN, 1, req.tempData)


        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", userInfo("userid")))
        params.Add(New SqlParameter("@operatorUserID", userInfo("userid")))

        params.Add(New SqlParameter("@customerID", 0))
        params.Add(New SqlParameter("@password", Common.Encrypt(req.tempPass)))
        params.Add(New SqlParameter("@passResetRequired", 0))

        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

        req.userid = userInfo("username")
        req.pass = req.tempPass

        Dim Theme As Theme = SessionBasket.CurrentTheme("")


        Dim subject As String
        Dim body As String
        subject = Theme.Name & " password changed"
        body = "<h4>Your " & Theme.Name & " account password has been changed! </h4>
                                        <p>If you did not initiate this change, please contact our support team immediately.</p>
                                        <br>
                                        <p>
                                        </p><center>
                                            <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                            </center>
                                        <p></p>
                                        " & If(userInfo("emailSecurityCode") <> "", "<p>Email Security Code: " & userInfo("emailSecurityCode") & "</p>", "")


        Theme.SendEmail(userInfo("email"), subject, body, "")

        Return ""
    End Function
    Public Function ResetPassword(CN As SqlConnection, NewPassword As String, req As LoginInput) As String
        If String.IsNullOrEmpty(NewPassword) Then
            Return LabelMgr.GetText(LabelMgr.eType.Err, "loginPass1")
            'ElseIf txtPasswordN.Text <> txtPasswordC.Text Then
            '    errors = LabelMgr.GetText(LabelMgr.eType.Err, "loginPass2")
        ElseIf Common.ValidatePassword(NewPassword) = False Then
            Return LabelMgr.GetText(LabelMgr.eType.Err, "loginPass3")
        End If

        Dim userInfo As Dictionary(Of String, String) = Nothing
        Try
            If req IsNot Nothing AndAlso req.passr <> "" Then
                userInfo = GetUserInfoFromString(CN, 2, req.passr)
            End If
        Catch ex As Exception
            Throw New gsException("Request is not available")
        End Try

        If userInfo Is Nothing AndAlso Me.User Is Nothing Then
            Throw New gsException("User information not available")
        End If

        Dim params As New List(Of SqlParameter)
        If userInfo Is Nothing Then
            'user sets new password
            params.Add(New SqlParameter("@id", Me.User.ID))
            params.Add(New SqlParameter("@operatorUserID", Me.User.ID))
        Else
            'user reset forgot password through secured link
            params.Add(New SqlParameter("@id", userInfo("userid")))
            params.Add(New SqlParameter("@operatorUserID", userInfo("userid")))
        End If

        params.Add(New SqlParameter("@customerID", 0))
        params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(NewPassword, Common.Key)))
        params.Add(New SqlParameter("@passResetRequired", 0))

        params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)


        If userInfo Is Nothing Then
            'user sets new password
            SessionBasket.CurrentVisitor.User.ResetPassRequired = False
            SessionBasket.CurrentVisitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.CurrentVisitor
        Else
            'user reset forgot password through secured link
            req.userid = userInfo("username")
            req.pass = NewPassword

            Dim Theme As Theme = SessionBasket.CurrentTheme("")

            Dim subject As String
            Dim body As String
            subject = Theme.Name & " password changed"
            body = "<h4>Your " & Theme.Name & " account password has been changed! </h4>
                                    <p>If you did not initiate this change, please contact our support team immediately.</p>
                                    <br>
                                    <p>
                                    </p><center>
                                        <b><a rel='nofollow' target='_blank' href='https://" & Theme.URL & "/settings'>Manage your account</a></b>
                                        </center>
                                    <p></p>
                                    " & If(userInfo("emailSecurityCode") <> "", "<p>Email Security Code: " & userInfo("emailSecurityCode") & "</p>", "")


            Theme.SendEmail(userInfo("email"), subject, body, "")
        End If

        Return ""
    End Function

    Public Function AuthonticateBiometric(biometric As AuthenticatorAssertionRawResponse) As String
        Try
            Dim result = Biometrics.MakeAssertion(biometric)

            SessionBasket.IpAddressLoginAttempts(Me.IPAddress) = Nothing

            Me.authorizedDevice = True
            Me.authorizedDeviceDate = Now
            Me.User.DeviceStatus = 2

            Return ""
        Catch ex As Exception

            Dim list = SessionBasket.IpAddressLoginAttempts(Me.IPAddress)
            list.Add(Now)
            SessionBasket.IpAddressLoginAttempts(Me.IPAddress) = list
            Return "Biometric failed. Please use your 2FA authenticator."
        End Try
    End Function
    Public Function Authonticate2FA(CN As SqlConnection, Token As String, Reset As Boolean) As String
        Dim authenticator As New Google.Authenticator.TwoFactorAuthenticator

        Dim IsValid As Boolean = SessionBasket.TwoFA(Token).Count = 0
        If IsValid = False Then
            Dim list = SessionBasket.IpAddressLoginAttempts(Me.IPAddress)
            list.Add(Now)
            SessionBasket.IpAddressLoginAttempts(Me.IPAddress) = list
            Return "Invalid Authentication Code. " & 3 - Me.LoginAttempts & " attempts remain"
        Else
            SessionBasket.IpAddressLoginAttempts(Me.IPAddress) = Nothing

            Me.authorizedDevice = True
            Me.authorizedDeviceDate = Now
            Me.User.DeviceStatus = 2

            If Me.User.TwoFactorKeyID = "" OrElse Reset Then
                Dim vault As New VaultClient.DataManager(Nothing) With {
                  .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                  .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                  .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                If Me.User.TwoFactorKeyID <> "" Then
                    vault.RemoveData(New StorageKey(Me.User.TwoFactorKeyID))
                End If

                Dim temp As VaultClient.IStorageKey = vault.AddString(Me.User.TwoFactorKey)
                Me.User.TwoFactorKeyID = temp.EncodedKey

                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@operatorUserID", Me.User.ID))
                params.Add(New SqlParameter("@customerID", 0))
                params.Add(New SqlParameter("@id", Me.User.ID))
                params.Add(New SqlParameter("@twoFactorKeyID", Me.User.TwoFactorKeyID))

                params.Add(New SqlParameter("@dangerScore", Me.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", Me.DangerMgr.DangerScoreIDs))

                DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
            End If

            If Reset Then
                Notifications.SendUserNotification("2fa")
            End If

            Me.IsDirty = True
            SessionBasket.Visitor = Me

            Return ""
        End If
    End Function

    Public Function SaveQuestionAnswers(CN As SqlConnection, q1 As Integer, a1 As String, q2 As Integer, a2 As String, q3 As Integer, a3 As String) As String
        If q1 <= 0 OrElse String.IsNullOrWhiteSpace(a1) Then
            Return "Security Questions are required"
        End If
        If q2 <= 0 OrElse String.IsNullOrWhiteSpace(a2) Then
            Return "Security Questions are required"
        End If
        If q3 <= 0 OrElse String.IsNullOrWhiteSpace(a3) Then
            Return "Security Questions are required"
        End If

        Dim questions As New List(Of DataItem)
        questions.Add(New DataItem() With {.ID = q1, .Value = a1})
        questions.Add(New DataItem() With {.ID = q2, .Value = a2})
        questions.Add(New DataItem() With {.ID = q3, .Value = a3})
        Me.User.SecretQuestions = questions

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@operatorUserID", Me.User.ID))
        params.Add(New SqlParameter("@id", Me.User.ID))
        'params.Add(New SqlParameter("@username", Me.User.Username))
        params.Add(New SqlParameter("@customerID", 0))
        params.Add(New SqlParameter("@secretQuestionsID", Me.User.SecretQuestionsID))

        params.Add(New SqlParameter("@dangerScore", Me.DangerMgr.DangerScore))
        params.Add(New SqlParameter("@dangerScoreReason", Me.DangerMgr.DangerScoreIDs))

        DB.ExecuteDT(CN, "spSaveUser", params.ToArray)
        Me.IsDirty = True
        SessionBasket.Visitor = Me

        Return ""
    End Function
End Class
