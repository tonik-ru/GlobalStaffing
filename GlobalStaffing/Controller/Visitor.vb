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

    Public Property User As User
    Public Property ActiveCustomer As Customer

    Public authorizedDevice As Boolean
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
                                                    Return SessionBasket.AvailableFunds(x.ID, x.EntryWallet.Address, "USDC") >= 5000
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
    Public Function Login(Cn As SqlConnection, UserID As Integer)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@userid", UserID))

        Dim DS As DataSet = DB.ExecuteDS(Cn, "spLoginUser", params.ToArray)
        DS.Tables(0).TableName = "Status"
        DS.Tables(1).TableName = "Customer"
        DS.Tables(2).TableName = "Coin"
        DS.Tables(3).TableName = "Wallet"
        DS.Tables(4).TableName = "User"

        Return PopulateUser(DS)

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

        Return PopulateUser(DS)
    End Function

    Private Function PopulateUser(DS As DataSet) As String
        Dim errorOut As String = ""
        Select Case DS.Tables("Status").Rows(0).Item("status")
            Case 1
                errorOut = "Invalid Username"
            Case 2
                errorOut = "Invalid Credentials"
            Case 3
                errorOut = "Restricted IP Address"
            Case Else
                Customers = New List(Of Customer)
                For Each R As DataRow In DS.Tables("Customer").Rows
                    Dim C = New Customer() With {
                        .ID = R.Item("id"),
                        .Name = R.Item("name").ToString,
                        .TempWallet = R.Item("tempWallet").ToString,
                        .TempWalletPrivateKeyID = R.Item("tempWalletPrivateKeyID").ToString,
                        .RefundWallet = R.Item("refundWallet").ToString,
                        .RefundWalletPrivateKeyID = R.Item("refundWalletPrivateKeyID").ToString,
                        .ServiceWallet = R.Item("serviceWallet").ToString,
                        .ServiceFee = Val(R.Item("serviceFee").ToString),
                        .TaxFee = Val(R.Item("taxFee").ToString),
                        .ExchangeFee = Val(R.Item("exchangeFee").ToString),
                        .feeWallet = Val(R.Item("feeWallet").ToString),
                        .feeWalletType = Val(R.Item("feeWalletType").ToString),
                        .feeWalletMin = Val(R.Item("feeWalletMin").ToString),
                        .feeWalletMax = Val(R.Item("feeWalletMax").ToString),
                        .feeExchange = Val(R.Item("feeExchange").ToString),
                        .feeExchangeType = Val(R.Item("feeExchangeType").ToString),
                        .feeExchangeMin = Val(R.Item("feeExchangeMin").ToString),
                        .feeExchangeMax = Val(R.Item("feeExchangeMax").ToString),
                        .feeAnonymous = Val(R.Item("feeAnonymous").ToString),
                        .feeAnonymousType = Val(R.Item("feeAnonymousType").ToString),
                        .feeAnonymousMin = Val(R.Item("feeAnonymousMin").ToString),
                        .feeAnonymousMax = Val(R.Item("feeAnonymousMax").ToString),
                        .feeCard = Val(R.Item("feeCard").ToString),
                        .feeCardType = Val(R.Item("feeCardType").ToString),
                        .feeReplenishAmount = Val(R.Item("feeReplenishAmount").ToString),
                        .feeReplenishMin = Val(R.Item("feeReplenishMin").ToString),
                        .fiatCode = R.Item("fiatCode").ToString,
                        .StartDate = Common.ConvertDate(R.Item("startDate").ToString),
                        .AccountingTokenPublic = R.Item("accountingTokenPublic").ToString,
                        .AccountingTokenPrivate = R.Item("accountingTokenPrivate").ToString,
                        .AccountingCompanyPublic = R.Item("accountingCompanyPublic").ToString,
                        .AccountingCompanyPrivate = R.Item("accountingCompanyPrivate").ToString,
                        .AccountingProxyPublic = R.Item("accountingProxyPublic").ToString,
                        .AccountingProxyPrivate = R.Item("accountingProxyPrivate").ToString,
                        .APIKey = R.Item("apiKey").ToString,
                        .SecretKeyID = R.Item("secretKeyID").ToString,
                        .Proxy = R.Item("proxy").ToString,
                        .SignerEmail = R.Item("SignerEmail").ToString,
                        .SignerName = R.Item("SignerName").ToString,
                        .BillToHTML = R.Item("billToHTML").ToString,
                        .ExchangeApiKey = R.Item("exchangeApiKey").ToString,
                        .ExchangeSecretKeyID = R.Item("exchangeSecretKeyID").ToString,
                        .ExchangeProxy = R.Item("exchangeProxy").ToString,
                        .OutgoingAgreements = Common.ConvertBoolean(R("outgoingAgreements")),
                        .PreferedCustomer = Common.ConvertBoolean(R.Item("PreferedCustomer")),
                        .Coins = New List(Of KeyValuePair(Of String, DataItem)),
                        .HasPublicInvoice = Common.ConvertBoolean(R("publicInvoice")),
                        .MasterUserID = Common.ConvertInteger(R("masterUserID")),
                        .Permission = New UserPermission With {
                            .AllowInvoices = Common.ConvertBoolean(R.Item("AllowInvoices")),
                            .AllowProfiles = Common.ConvertBoolean(R.Item("AllowProfiles")),
                            .AllowRecipient = Common.ConvertBoolean(R.Item("allowRecipient")),
                            .AllowTransfer = Common.ConvertBoolean(R.Item("AllowTransfer")),
                            .AllowInternalInvoices = Common.ConvertBoolean(R.Item("allowInternalInvoices")),
                            .AllowUsers = Common.ConvertBoolean(R.Item("allowUsers")),
                            .AllowDepositSchedule = Common.ConvertBoolean(R.Item("allowDepositSchedule"))
                        },
                        .TimeStamp = R.Item("timeStamp").ToString
                    }

                    For Each rr As DataRow In DS.Tables("Coin").Select("customerID=" & C.ID)
                        C.Coins.Add(New KeyValuePair(Of String, DataItem)(rr("coinCode").ToString, New DataItem With {.ID = rr("coinCode").ToString, .Value = rr("coinName").ToString, .Value2 = rr("decimals").ToString, .Value3 = rr("contractAddress").ToString}))
                    Next

                    C.Accounts = New List(Of Account)
                    For Each rr As DataRow In DS.Tables("Wallet").Select("customerID=" & C.ID, "id")
                        Dim address As String
                        If rr("Address").ToString = "" AndAlso Val(rr("plaidID").ToString) > 0 Then
                            address = "plaid" & Val(rr("plaidID").ToString)
                        ElseIf rr("Address").ToString = "" AndAlso Val(rr("exchangeID").ToString) > 0 Then
                            address = "exchange" & Val(rr("appID").ToString)
                        Else
                            address = rr("Address").ToString
                        End If
                        C.Accounts.Add(New Account With {
                            .Type = rr("Typeid"),
                            .ID = rr("id"),
                            .Address = address,
                            .PrivateKeyID = rr("privateKeyID").ToString,
                            .CoinCode = rr("coinCode").ToString.ToUpper,
                            .InvestAPR = Val(rr("investAPR").ToString),
                            .Name = rr("name").ToString,
                            .AutoInvest = Common.ConvertBoolean(rr("autoInvest")),
                            .AppID = Val(rr("appID").ToString),
                            .PlaidID = Val(rr("plaidID").ToString),
                            .Favorite = Common.ConvertBoolean(rr("favorite")),
                            .CheckBalance = Common.ConvertBoolean(rr("checkBalance")),
                            .BalanceLastCheckDt = Common.ConvertDate(rr("balanceLastCheckDt")),
                            .DisplayOrder = Common.ConvertInteger(rr("displayOrder"))
                         })
                    Next
                    C.Accounts.Sort()

                    Customers.Add(C)
                Next

                Dim uR As DataRow = DS.Tables("User").Rows(0)
                User = New User() With {
                    .ID = uR.Item("id"),
                    .Username = uR.Item("Username").ToString,
                    .Password = uR.Item("Password").ToString,
                    .Email = uR.Item("emailAddress").ToString,
                    .Mobile = uR.Item("phoneMobile").ToString,
                    .Pin = uR.Item("pin").ToString,
                    .TwoFactorKeyID = uR.Item("twoFactorKeyID").ToString,
                    .Fname = uR.Item("fname").ToString,
                    .Lname = uR.Item("lname").ToString,
                    .ResetPassRequired = Common.ConvertBoolean(uR.Item("passResetRequired")),
                    .SuperUser = Common.ConvertBoolean(uR.Item("SuperUser"))
                }

        End Select

        If errorOut = "" Then
            IsDirty = True
            SessionBasket.Visitor = Me
        End If

        Return errorOut
    End Function
End Class
