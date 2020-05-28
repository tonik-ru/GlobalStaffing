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
    Public Property FingerPrintData As Dictionary(Of String, String)

    Public Property User As User
    Public Property ActiveCustomer As Customer

    Public authorizedDevice As Boolean
    Public authorizedDeviceDate As DateTime
    Public deviceInvalidateDate As DateTime
    Public OutsideAuthonticationNeeded As Boolean
    Public OutsideAuthonticationReason As String

    Public ReadOnly Property DeviceAuthorized As Boolean
        Get
            If authorizedDevice Then
                Return True
            ElseIf User IsNot Nothing AndAlso User.TwoFactorKeyID = "" Then
                'dont require 2fa for startup account
                If Customers IsNot Nothing Then
                    If Customers.FirstOrDefault(Function(x)
                                                    Return SessionBasket.AvailableFunds(x.ID, x.EntryWallet.Address, "USDC").Value >= 20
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
    Public Function Login(Cn As SqlConnection, UserID As Integer, IPAddress As String)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@userid", UserID))
        params.Add(New SqlParameter("@ipAddress", IPAddress))
        params.Add(New SqlParameter("@themeID", Web.HttpContext.Current.Items("_themeID")))

        Dim DS As DataSet = DB.ExecuteDS(Cn, "spLoginUser", params.ToArray)
        DS.Tables(0).TableName = "Status"
        DS.Tables(1).TableName = "Customer"
        DS.Tables(2).TableName = "Coin"
        DS.Tables(3).TableName = "Wallet"
        DS.Tables(4).TableName = "User"

        Return PopulateUser(DS, Nothing)

    End Function

    Public Function Login(CN As SqlConnection, Username As String, Password As String, Fingerprint As String, InviteID As Integer) As String

        Dim matches As MatchCollection = Regex.Matches(Fingerprint, "(?<name>.+?)\=(?<value>.*?)(\Z|\&)")
        Dim data As New Dictionary(Of String, String)
        Dim params As New List(Of SqlParameter)
        Dim Context As Web.HttpContext = Web.HttpContext.Current

        For Each M As Match In matches
            data(M.Groups("name").Value) = M.Groups("value").Value
        Next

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

        Catch ex As Exception
            OutsideAuthonticationNeeded = True
            OutsideAuthonticationReason = "Fingerprint not available"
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

        Dim errors As String = PopulateUser(DS, data)

        If errors = "" Then
            Me.FingerPrintData = data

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
                    If FingerPrintData("os") <> os OrElse FingerPrintData("osVersion") <> osVersion OrElse FingerPrintData("browser") <> browser OrElse FingerPrintData("browserVersion") <> browserVersion OrElse FingerPrintData("resolution") <> resolution Then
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
                    C.Expires = Now.AddDays(-1)
                    Context.Response.Cookies.Add(C)
                End Try
            End If
        End If

        Return errors
    End Function

    Public Sub SetAuthorizeDeviceCookie(Response As HttpResponse)
        Dim C As New Web.HttpCookie("lad")
        C.Value = Common.Encrypt(Now.ToString & "~" & IPAddress & "~" & FingerPrintData("os") & "~" & FingerPrintData("osVersion") & "~" & FingerPrintData("browser") & "~" & FingerPrintData("browserVersion") & "~" & FingerPrintData("resolution"))
        C.Expires = Now.AddMonths(1)
        Response.Cookies.Add(C)
    End Sub

    Private Function PopulateUser(DS As DataSet, data As Dictionary(Of String, String)) As String
        Dim errorOut As String = ""
        Select Case DS.Tables("Status").Rows(0).Item("status")
            Case 1
                errorOut = "Invalid Username"
            Case 2
                errorOut = "Invalid Credentials"

                Dim statusData As Integer = DS.Tables("Status").Rows(0).Item("statusData")
                If statusData > 5 Then
                    Dim Theme As Theme = SessionBasket.CurrentTheme("")
                    Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(IPAddress)
                    If DS.Tables("Status").Rows(0).Item("alertMobile") <> "" Then
                        Dim text As String = statusData & " invalid login attempts detected into " & Theme.Name & " account. Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & IPAddress

                        siteCommon.SendSMS(DS.Tables("Status").Rows(0).Item("alertMobile"), text)
                    End If

                    If DS.Tables("Status").Rows(0).Item("alertEmail") <> "" Then
                        Dim subject As String = "Excessive login attempts detected into your " & Theme.Name & " account"
                        Dim body As String = "<h4>" & statusData & " invalid login attempts detected into " & Theme.Name & " account in past 24 hours :</h4>
                            <ul>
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

                        siteCommon.SendEmail(DS.Tables("Status").Rows(0).Item("alertEmail"), subject, body, "")
                    End If
                End If
            Case 3
                errorOut = "Restricted IP Address"
            Case Else
                deviceInvalidateDate = Common.ConvertDate(DS.Tables("Status").Rows(0).Item("invalidateDate"))

                Customers = New List(Of Customer)
                For Each R As DataRow In DS.Tables("Customer").Rows
                    Dim C = New Customer(R, DS.Tables("Coin").Select("customerID=" & R("ID")), DS.Tables("Wallet").Select("customerID=" & R("ID"), "id"))
                    Customers.Add(C)
                Next

                Dim uR As DataRow = DS.Tables("User").Rows(0)
                User = New User() With {
                    .ID = uR.Item("id"),
                    .Username = uR.Item("Username").ToString,
                    .Password = uR.Item("Password").ToString,
                    .Email = uR.Item("emailAddress").ToString,
                    .Mobile = uR.Item("phoneMobile").ToString,
                    .emailSecurityCode = uR.Item("emailSecurityCode").ToString,
                    .Pin = uR.Item("pin").ToString,
                    .TwoFactorKeyID = uR.Item("twoFactorKeyID").ToString,
                    .Fname = uR.Item("fname").ToString,
                    .Lname = uR.Item("lname").ToString,
                    .ResetPassRequired = Common.ConvertBoolean(uR.Item("passResetRequired")),
                    .SuperUser = Common.ConvertBoolean(uR.Item("SuperUser")),
                    .KYCApproved = Common.ConvertDate(uR("kycApprove")) > DateTime.MinValue,
                    .KYCid = Common.ConvertInteger(uR("kycID"))
                }

                If DS.Tables("Status").Rows(0).Item("deviceStatus") = 1 Then
                    Dim Theme As Theme = SessionBasket.CurrentTheme("")
                    Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(IPAddress)
                    If User.Mobile <> "" Then
                        Dim text As String = "New sign-in to your " & Theme.Name & " account. Location: " & ipLocation.City & ", " & ipLocation.StateName & ", " & ipLocation.CountryName & " (estimated). IP: " & IPAddress

                        siteCommon.SendSMS(User.Mobile, text)
                    End If

                    If User.Email <> "" Then
                        Dim subject As String = "New sign-in to your " & Theme.Name & " account"
                        Dim body As String = "<h4>A new device was used to sign in to your " & Theme.Name & " account:</h4>
                            <ul>
                                <li><b>Account:</b> " & User.Email & "</li>
                                <li><b>Device:</b> " & data("os") & " " & data("osVersion") & " " & data("browser") & " " & data("browserVersion") & "</li>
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

                        siteCommon.SendEmail(User.Email, subject, body, User.emailSecurityCode)
                    End If
                End If
        End Select

        If errorOut = "" Then
            IsDirty = True
            SessionBasket.Visitor = Me
        End If

        Return errorOut
    End Function
End Class
