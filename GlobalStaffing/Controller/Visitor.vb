Imports System.Data.SqlClient

<Serializable()>
Public Class Visitor
    Public Sub New()
        IsDirty = True
    End Sub

    Public Property SessionID As String
    Public Property IsDirty As Boolean

    Public Property Customer As Customer
    Public Property CameFrom As String
    Public Property CameTo As String
    Public Property IPAddress As String
    Public Property DeviceAuthorized As Boolean

    Public ReadOnly Property IsLoggedIn As Boolean
        Get
            Return (Customer IsNot Nothing)
        End Get
    End Property
    Public Function Login(Cn As SqlConnection, UserID As Integer)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@userid", UserID))

        Dim DS As DataSet = DB.ExecuteDS(Cn, "spLoginUser", params.ToArray)

        Return PopulateUser(DS)

    End Function

    Public Function Login(CN As SqlConnection, Username As String, Password As String) As String
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@username", Username))
        params.Add(New SqlParameter("@password", Encryptor.EncryptString128Bit(Password, Common.Key)))
        params.Add(New SqlParameter("@ipAddress", IPAddress))

        Dim DS As DataSet = DB.ExecuteDS(CN, "spLoginUser", params.ToArray)


        Return PopulateUser(DS)
    End Function

    Private Function PopulateUser(DS As DataSet) As String
        Dim errorOut As String = ""
        Select Case DS.Tables(0).Rows(0).Item("status")
            Case 1
                errorOut = "Invalid Username"
            Case 2
                errorOut = "Invalid Credentials"
            Case 3
                errorOut = "Restricted IP Address"
            Case Else
                Customer = New Customer() With {
                        .ID = DS.Tables(1).Rows(0).Item("id"),
                        .Name = DS.Tables(1).Rows(0).Item("name").ToString,
                        .EntryWallet = DS.Tables(1).Rows(0).Item("entryWallet").ToString,
                        .WalletKeyID = DS.Tables(1).Rows(0).Item("privateKeyID").ToString,
                        .TempWallet = DS.Tables(1).Rows(0).Item("tempWallet").ToString,
                        .TempWalletPrivateKeyID = DS.Tables(1).Rows(0).Item("tempWalletPrivateKeyID").ToString,
                        .ServiceWallet = DS.Tables(1).Rows(0).Item("serviceWallet").ToString,
                        .ServiceFee = Val(DS.Tables(1).Rows(0).Item("serviceFee").ToString),
                        .TaxFee = Val(DS.Tables(1).Rows(0).Item("taxFee").ToString),
                        .ExchangeFee = Val(DS.Tables(1).Rows(0).Item("exchangeFee").ToString),
                        .fiatCode = DS.Tables(1).Rows(0).Item("fiatCode").ToString,
                        .StartDate = Common.ConvertDate(DS.Tables(1).Rows(0).Item("startDate").ToString),
                        .AccountingTokenPublic = DS.Tables(1).Rows(0).Item("accountingTokenPublic").ToString,
                        .AccountingTokenPrivate = DS.Tables(1).Rows(0).Item("accountingTokenPrivate").ToString,
                        .AccountingCompanyPublic = DS.Tables(1).Rows(0).Item("accountingCompanyPublic").ToString,
                        .AccountingCompanyPrivate = DS.Tables(1).Rows(0).Item("accountingCompanyPrivate").ToString,
                        .AccountingProxyPublic = DS.Tables(1).Rows(0).Item("accountingProxyPublic").ToString,
                        .AccountingProxyPrivate = DS.Tables(1).Rows(0).Item("accountingProxyPrivate").ToString,
                        .APIKey = DS.Tables(1).Rows(0).Item("apiKey").ToString,
                        .SecretKeyID = DS.Tables(1).Rows(0).Item("secretKeyID").ToString,
                        .Proxy = DS.Tables(1).Rows(0).Item("proxy").ToString,
                        .SignerEmail = DS.Tables(1).Rows(0).Item("SignerEmail").ToString,
                        .SignerName = DS.Tables(1).Rows(0).Item("SignerName").ToString,
                .Coins = New List(Of KeyValuePair(Of String, String))
                }

                For Each R As DataRow In DS.Tables(2).Rows
                    Customer.Coins.Add(New KeyValuePair(Of String, String)(R("coinCode").ToString, R("coinName").ToString))
                Next

                Customer.User = New User() With {
                    .ID = DS.Tables(3).Rows(0).Item("id"),
                    .Username = DS.Tables(3).Rows(0).Item("Username").ToString,
                    .TwoFactorKeyID = DS.Tables(3).Rows(0).Item("twoFactorKeyID").ToString,
                    .Fname = DS.Tables(3).Rows(0).Item("fname").ToString,
                    .Lname = DS.Tables(3).Rows(0).Item("lname").ToString,
                    .ResetPassRequired = Common.ConvertBoolean(DS.Tables(3).Rows(0).Item("passResetRequired")),
                    .AllowInvoices = Common.ConvertBoolean(DS.Tables(3).Rows(0).Item("AllowInvoices")),
                    .AllowProfiles = Common.ConvertBoolean(DS.Tables(3).Rows(0).Item("AllowProfiles")),
                    .AllowTransfer = Common.ConvertBoolean(DS.Tables(3).Rows(0).Item("AllowTransfer")),
                    .AllowInternalInvoices = Common.ConvertBoolean(DS.Tables(3).Rows(0).Item("allowInternalInvoices")),
                    .AllowUsers = Common.ConvertBoolean(DS.Tables(3).Rows(0).Item("allowUsers")),
                    .SuperUser = Common.ConvertBoolean(DS.Tables(3).Rows(0).Item("SuperUser"))
                }
        End Select

        If errorOut = "" Then
            IsDirty = True
            SessionBasket.Visitor = Me
        End If

        Return errorOut
    End Function
End Class
