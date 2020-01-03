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

    Public Property User As User
    Public Property ActiveCustomer As Customer

    Public authorizedDevice As Boolean

    Public ReadOnly Property DeviceAuthorized As Boolean
        Get
            If User IsNot Nothing AndAlso User.TwoFactorKeyID = "" Then
                Return False
            ElseIf authorizedDevice Then
                Return True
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

    Public Function Login(CN As SqlConnection, Username As String, Password As String) As String
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@username", Username))
        params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(Password, Common.Key)))
        params.Add(New SqlParameter("@ipAddress", IPAddress))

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
                        C.Accounts.Add(New Account With {
                            .Type = rr("Typeid"),
                            .ID = rr("id"),
                            .Address = rr("Address").ToString,
                            .PrivateKeyID = rr("privateKeyID").ToString,
                            .InvestAPR = Val(rr("investAPR").ToString),
                            .Name = rr("name").ToString,
                            .AutoInvest = Common.ConvertBoolean(rr("autoInvest")),
                            .AppID = Val(rr("appID").ToString),
                            .PlaidID = Val(rr("plaidID").ToString),
                            .Favorite = Common.ConvertBoolean(rr("favorite")),
                            .CheckBalance = Common.ConvertBoolean(rr("checkBalance"))
                                       })
                    Next
                    C.Accounts.Sort()

                    Customers.Add(C)
                Next

                Dim uR As DataRow = DS.Tables("User").Rows(0)
                User = New User() With {
                    .ID = uR.Item("id"),
                    .Username = uR.Item("Username").ToString,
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
