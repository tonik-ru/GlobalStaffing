Imports System.Data.SqlClient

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
    Private _dangerScore As Integer
    Private _dangerScoreReason As List(Of DataItem)

    Public authorizedDevice As Boolean
    Public authorizedDeviceDate As DateTime
    Public deviceInvalidateDate As DateTime
    Public OutsideAuthonticationNeeded As Boolean
    Public OutsideAuthonticationReason As String

    Public RecentLoginAttempts As Integer
    Public LoginAttempts As Integer
    Public BlockLevel As Integer
    Public NewBlockLevel As Integer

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
                    C.Path += ";SameSite=Strict"
                    C.Expires = Now.AddDays(-1)
                    HttpContext.Current.Response.Cookies.Add(C)
                End If
            End If

            If value Is Nothing Then
                _ActiveCustomer = Nothing
                Customers = Nothing
            End If

            If params.Count > 0 Then
                If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                    params.Add(New SqlParameter("@details", "session expired")) 'will never trigger because visitor is out of cache and we don't know who was it
                ElseIf Web.HttpContext.Current.Request.QueryString("logoff") = "1" Then
                    params.Add(New SqlParameter("@details", "user requested"))
                Else
                    params.Add(New SqlParameter("@details", ""))
                End If

                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerScoreIDs))

                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim DT As DataTable
                DT = DB.ExecuteDT(CN, "spSaveEventLog", params.ToArray)
            End If

            _User = value
        End Set
    End Property
    Public Property ActiveCustomer As Customer
        Get
            Return _ActiveCustomer
        End Get
        Set(value As Customer)
            Dim params As New List(Of SqlParameter)
            If value IsNot Nothing AndAlso (_ActiveCustomer Is Nothing OrElse _ActiveCustomer.ID <> value.ID) Then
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

                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim DT As DataTable
                DT = DB.ExecuteDT(CN, "spSaveEventLog", params.ToArray)

                If value IsNot Nothing Then
                    Dim C As New Web.HttpCookie("lauc")
                    C.Path += ";SameSite=Strict"
                    C.Value = Common.Encrypt(User.ID & "~" & value.ID)
                    C.Expires = Now.AddDays(1)
                    HttpContext.Current.Response.Cookies.Add(C)
                Else
                    Dim C As Web.HttpCookie = HttpContext.Current.Request.Cookies("lauc")
                    If C IsNot Nothing Then
                        C = New Web.HttpCookie("lauc")
                        C.Path += ";SameSite=Strict"
                        C.Expires = Now.AddDays(-1)
                        HttpContext.Current.Response.Cookies.Add(C)
                    End If
                End If
            End If

            _ActiveCustomer = value
        End Set
    End Property
    Public Sub RecordLogoff()
        Dim C As Web.HttpCookie = HttpContext.Current.Request.Cookies("lauc")
        If C IsNot Nothing Then
            Dim text As String = Common.Decrypt(C.Value)
            Dim userID As Integer = Val(Split(text, "~")(0))
            Dim customerID As Integer = Val(Split(text, "~")(1))
            Dim dt As DateTime = DateTime.MinValue

            Dim Cu As Web.HttpCookie = HttpContext.Current.Request.Cookies("lld")
            If Cu IsNot Nothing Then
                Dim parts = Split(Common.Decrypt(Cu.Value), "~")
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

            C = New Web.HttpCookie("lauc")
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
                If Customers IsNot Nothing Then
                    If Customers.FirstOrDefault(Function(x)
                                                    Return SessionBasket.AvailableFunds(x.ID, x.EntryWallet.Address, "USDC").availableFiat >= 20
                                                End Function) IsNot Nothing Then
                        Return False
                    Else
                        Return True
                    End If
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

    Public Function Login(CN As SqlConnection, Username As String, Password As String, Fingerprint As String, InviteID As Integer) As DataItem

        Dim matches As MatchCollection = Regex.Matches(Fingerprint, "(?<name>.+?)\=(?<value>.*?)(\Z|\&)")
        Dim data As New Dictionary(Of String, String)
        Dim params As New List(Of SqlParameter)
        Dim Context As Web.HttpContext = Web.HttpContext.Current

        For Each M As Match In matches
            data(M.Groups("name").Value) = M.Groups("value").Value
        Next

        'collect IP info
        Try
            Dim url As String = "https://www.ipqualityscore.com/api/json/ip/dsLXoz19ndhZUtu5LXX2L3K1gt6zoU8h/" & IPAddress & "?" &
                    "strictness=0" &
                    "&allow_public_access_points=false" &
                    "&fast=true" &
                    "&lighter_penalties=false" &
                    "&mobile=" & If(CBool(data("mobile")), "true", "false") &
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
                End Select
                data("fraud_score") = Val(d("fraud_score"))
            End If
        Catch ex As Exception
            OutsideAuthonticationNeeded = True
            OutsideAuthonticationReason = "Fingerprint not available"

            LogError("Login", ex.ToString)
            Return New DataItem() With {.ID = 1, .Value = "Browser verifiation is not avaialble"}

            'data("connection_type") = ""
            'data("proxy") = ""
            'data("vpn") = ""
            'data("tor") = ""
            'data("active_vpn") = ""
            'data("active_tor") = ""
            'data("recent_abuse") = ""
            'data("bot_status") = ""
            'data("abuse_velocity") = ""
            'data("fraud_score") = 0
            'LogError("login", ex.ToString)
        End Try


        Dim C As Web.HttpCookie
        C = HttpContext.Current.Request.Cookies("lauc")
        If C IsNot Nothing Then
            params.Add(New SqlParameter("@authorizedDevice", 1))
        End If
        C = HttpContext.Current.Request.Cookies("lld")
        If C IsNot Nothing Then
            Dim parts = Split(Common.Decrypt(C.Value), "~")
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
            params.Add(New SqlParameter("@themeID", Web.HttpContext.Current.Items("_themeID")))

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
            Return New DataItem() With {.ID = 1, .Value = "Browser verifiation is not avaialble"}
        End Try



        params.Add(New SqlParameter("@username", Username))
        params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(Password, Common.Key)))
        params.Add(New SqlParameter("@clearPass", Password))
        params.Add(New SqlParameter("@ipAddress", IPAddress))
        If InviteID > 0 Then params.Add(New SqlParameter("@inviteID", InviteID))

        params.Add(New SqlParameter("@country", LocationCountry))
        params.Add(New SqlParameter("@region", LocationRegion))
        params.Add(New SqlParameter("@postalCode", LocationPostal))


        Dim DS As DataSet = DB.ExecuteDS(CN, "spLoginUser", params.ToArray)
        DS.Tables(0).TableName = "Status"
        DS.Tables(1).TableName = "Customer"
        DS.Tables(2).TableName = "Coin"
        DS.Tables(3).TableName = "Wallet"
        DS.Tables(4).TableName = "User"
        DS.Tables(5).TableName = "Notification"
        DS.Tables(6).TableName = "Profiles"

        Dim errors As DataItem = PopulateUser(DS, data)

        If errors.ID = "" Then

            Dim C2 As Web.HttpCookie = Context.Request.Cookies("lad") 'authorizedDevice
            If C2 IsNot Nothing Then
                Try
                    Dim text As String = Common.Decrypt(C2.Value)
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
                    C = New Web.HttpCookie("lad")
                    C.Path += ";SameSite=Strict"
                    C.Expires = Now.AddDays(-1)
                    Context.Response.Cookies.Add(C)
                End Try
            End If

            Dim C3 As New Web.HttpCookie("lld")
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

    Public Function DangerScore(Optional Refresh As Boolean = False) As Integer
        If User Is Nothing Then
            Return 0
        ElseIf _dangerScore = 0 OrElse Refresh Then
            _dangerScoreReason = CalculateDangerScore()
            Dim newScore = _dangerScoreReason.Sum(Function(x) CInt(x.Value2))
            If newScore <> _dangerScore Then
                IsDirty = True
                SessionBasket.Visitor = Me
            End If
            _dangerScore = newScore
        End If

        Return _dangerScore
    End Function
    Public Function DangerScoreIDs() As String
        If _dangerScoreReason Is Nothing Then
            Return ""
        Else
            Return Join(_dangerScoreReason.Select(Function(x) x.ID).ToArray, ",")
        End If
    End Function
    Public Function DangerScoreCodes(Optional Codes As String = "") As String()
        If _dangerScoreReason Is Nothing AndAlso Codes = "" Then
            Return New String() {}
        ElseIf Codes <> "" Then
            Dim output As New List(Of String)
            For Each code In Split(Codes, ",")
                Select Case code
                    Case 1 : output.Add("fraud100")
                    Case 2 : output.Add("fraud85")
                    Case 3 : output.Add("fraud75")
                    Case 4 : output.Add("fraud40")
                    Case 5 : output.Add("fraud20")
                    Case 6 : output.Add("fraud1")
                    Case 7 : output.Add("fraud0")
                    Case 8 : output.Add("abuse")
                    Case 9 : output.Add("bot")
                    Case 10 : output.Add("vpn")
                    Case 11 : output.Add("tor")
                    Case 12 : output.Add("velocity0")
                    Case 13 : output.Add("velocity1")
                    Case 14 : output.Add("velocity2")
                    Case 15 : output.Add("velocity3")
                End Select
            Next
            Return output.ToArray
        Else
            Return _dangerScoreReason.Select(Function(x) x.Value).ToArray
        End If
    End Function

    Private Function CalculateDangerScore() As List(Of DataItem)
        Dim output As New List(Of DataItem)

        If User Is Nothing Then
            output.Add(New DataItem() With {.Value = "no user", .Value2 = -1})
            Return output
        End If

        Dim fraud As Integer = User.FingerprintData("fraud_score")
        If fraud >= 100 Then
            output.Add(New DataItem() With {.ID = 1, .Value = "fraud100", .Value2 = -120})
        ElseIf fraud >= 85 Then
            output.Add(New DataItem() With {.ID = 2, .Value = "fraud85", .Value2 = -100})
        ElseIf fraud >= 75 Then
            output.Add(New DataItem() With {.ID = 3, .Value = "fraud75", .Value2 = -75})
        ElseIf fraud >= 40 Then
            output.Add(New DataItem() With {.ID = 4, .Value = "fraud40", .Value2 = -50})
        ElseIf fraud >= 20 Then
            output.Add(New DataItem() With {.ID = 5, .Value = "fraud20", .Value2 = -25})
        ElseIf fraud >= 1 Then
            output.Add(New DataItem() With {.ID = 6, .Value = "fraud1", .Value2 = 0})
        Else
            output.Add(New DataItem() With {.ID = 7, .Value = "fraud0", .Value2 = 50})
        End If

        If Common.ConvertBoolean(User.FingerprintData("recent_abuse")) Then
            output.Add(New DataItem() With {.ID = 8, .Value = "abuse", .Value2 = -50})
        End If

        If Common.ConvertBoolean(User.FingerprintData("bot_status")) Then
            output.Add(New DataItem() With {.ID = 9, .Value = "bot", .Value2 = -25})
        End If

        If Common.ConvertBoolean(User.FingerprintData("vpn")) AndAlso User.VpnStatus > 0 Then
            output.Add(New DataItem() With {.ID = 10, .Value = "vpn", .Value2 = -50})
        End If

        If Common.ConvertBoolean(User.FingerprintData("tor")) AndAlso User.TorStatus > 0 Then
            output.Add(New DataItem() With {.ID = 11, .Value = "tor", .Value2 = -75})
        End If

        Select Case User.FingerprintData("abuse_velocity")
            Case 0
                output.Add(New DataItem() With {.ID = 12, .Value = "velocity0", .Value2 = 50})
            Case 1
                output.Add(New DataItem() With {.ID = 13, .Value = "velocity1", .Value2 = -25})
            Case 2
                output.Add(New DataItem() With {.ID = 14, .Value = "velocity2", .Value2 = -50})
            Case 2
                output.Add(New DataItem() With {.ID = 15, .Value = "velocity3", .Value2 = -100})
        End Select



        Return output
    End Function

    Private Function PopulateUser(DS As DataSet, data As Dictionary(Of String, String)) As DataItem
        Dim errorOut As DataItem
        Dim R As DataRow = DS.Tables("Status").Rows(0)

        Dim status As Integer = R.Item("status")
        Select Case status
            Case 1, 2, 3

                If status = 1 Then
                    errorOut = New DataItem() With {.ID = 1, .Value = "Invalid Credentials."} 'bad username
                ElseIf status = 2 Then
                    errorOut = New DataItem() With {.ID = 2, .Value = "Invalid Credentials.", .Value2 = R.Item("alertMobile").ToString,
                                                            .Value3 = R.Item("alertEmail").ToString,
                                                            .Value4 = R.Item("emailSecurityCode").ToString} 'bad password
                ElseIf status = 3 Then
                    errorOut = New DataItem() With {.ID = 3, .Value = "Restricted IP Address."}
                Else
                    errorOut = New DataItem() With {.ID = 1, .Value = "unknown"}
                End If

                Me.LoginAttempts = R.Item("attempts")
                Me.BlockLevel = R.Item("blockLevel")
                Me.NewBlockLevel = R.Item("newBlockLevel")
                Me.RecentLoginAttempts = 0

                If 5 - Me.LoginAttempts > 0 Then
                    errorOut.Value &= " " & 5 - Me.LoginAttempts & " attemps remain."
                End If

            Case Else
                Me.LoginAttempts = 0
                Me.BlockLevel = 0
                Me.NewBlockLevel = 0
                'Me.RecentLoginAttempts = R.Item("recentAttempts")
                errorOut = New DataItem() With {.ID = "", .Value = ""}

                deviceInvalidateDate = Common.ConvertDate(R.Item("invalidateDate"))

                Customers = New List(Of Customer)
                For Each Row As DataRow In DS.Tables("Customer").Rows
                    Dim C = New Customer(Row, DS.Tables("Coin").Select("customerID=" & Row("ID")), DS.Tables("Wallet").Select("customerID=" & Row("ID"), "id"))
                    Customers.Add(C)
                Next

                Dim uR As DataRow = DS.Tables("User").Rows(0)
                User = New User() With {
                    .ID = uR.Item("id"),
                    .Username = uR.Item("Username").ToString,
                    .Password = uR.Item("Password").ToString,
                    .Email = uR.Item("emailAddress").ToString,
                    .Mobile = uR.Item("phoneMobile").ToString,
                    .MobileCountryCode = uR.Item("phoneMobileCountryCode").ToString,
                    .EmailVerified = Common.ConvertBoolean(uR.Item("emailAddressVerified")),
                    .MobileVerified = Common.ConvertBoolean(uR.Item("phoneMobileVerified")),
                    .emailSecurityCode = uR.Item("emailSecurityCode").ToString,
                    .Pin = uR.Item("pin").ToString,
                    .TwoFactorKeyID = uR.Item("twoFactorKeyID").ToString,
                    .Fname = uR.Item("fname").ToString,
                    .Lname = uR.Item("lname").ToString,
                    .ResetPassRequired = Common.ConvertBoolean(uR.Item("passResetRequired")),
                    .SuperUser = Common.ConvertBoolean(uR.Item("SuperUser")),
                    .KYCApproved = Common.ConvertDate(uR("kycApprove")) > DateTime.MinValue,
                    .KYCid = Common.ConvertInteger(uR("kycID")),
                    .SecretQuestionsID = uR("secretQuestionsID").ToString,
                    .ProfileRestrictions = New List(Of Integer),
                    .FingerprintData = data,
                    .DeviceStatus = Val(R.Item("deviceStatus")),
                    .LocationStatus = Val(R.Item("LocationStatus")),
                    .TimeStatus = Val(R.Item("TimeStatus")),
                    .DistanceStatus = Val(R.Item("DistanceStatus")),
                    .VpnStatus = Val(R.Item("VpnStatus")),
                    .TorStatus = Val(R.Item("TorStatus"))
                   }
                User.ProfileRestrictions.AddRange(DS.Tables("Profiles").Select().Select(Function(x) CInt(x.Item("profileID"))))

        End Select

        Return errorOut
    End Function

    Public Function SendSignInNotification(Customer As Customer, AlertType As eNotificationType) As Boolean
        Dim Theme As Theme = SessionBasket.CurrentTheme("")
        Dim U As User = User

        Dim ret As Boolean = False

        Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(IPAddress)
        Dim masterMobile As String = SessionBasket.SMSNotifications(Customer.ID, AlertType)
        If masterMobile <> "" Then
            Dim text As String = "New sign-in (" & U.Username & ") to your " & Theme.Name & " account (" & Customer.Name & "). Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & IPAddress

            Theme.SendSMS(masterMobile, text)
            ret = True
        End If

        Dim masterEmail As String = SessionBasket.EmailNotifications(Customer.ID, AlertType)
        If masterEmail <> "" Then
            Try
                Dim subject As String = "New sign-in to your " & Theme.Name & " account (" & Customer.Name & ")"
                Dim body As String = "<h4>A new device was used to sign in  (" & User.Username & ") to your " & Theme.Name & " account:</h4>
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


    Public Sub LogError(Location As String, errText As String)
        Dim userID As String = "[User --]"
        Dim customerID As String = "[Customer --]"
        If User IsNot Nothing Then
            userID = "[User " & User.ID & " - " & User.Username & "]"
        End If
        If ActiveCustomer IsNot Nothing Then
            customerID = "[Customer " & ActiveCustomer.ID & " - " & ActiveCustomer.Name & "]"
        End If
        IO.File.AppendAllText("c:\log\webError.txt", Now & " " & Location & ": " & userID & " " & customerID & " -> " & errText & vbCrLf & "--------------------------" & vbCrLf)
    End Sub
End Class
