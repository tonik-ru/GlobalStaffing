Imports System.Data.SqlClient
Imports VaultClient

<Serializable()>
Public Class User
    Private _TwoFactorKey As String
    Private _secretQuestions As String
    Public Property ID As Integer
    Public Property Username As String
    Public Property Password As String
    Public Property Pin As String
    Public Property Fname As String
    Public Property Lname As String
    Public Property Email As String
    Public Property MobileCountryCode As String
    Public Property Mobile As String
    Public Property EmailVerified As Boolean
    Public Property MobileVerified As Boolean
    Public Property TwoFactorKeyID As String
    Public Property ResetPassRequired As Boolean
    Public Property KYCApproved As Boolean
    Public Property KYCid As Integer
    Public Property KYCBlockReason As String
    Public Property KYCBlockLevel As Integer
    Public Property KYCBlockDate As DateTime
    Public Property emailSecurityCode As String
    Public Property ProfileRestrictions As List(Of Integer)
    Public Property SecretQuestionsID As String
    Public Property FingerprintData As Dictionary(Of String, String)

    Public Property DeviceStatus As Integer
    Public Property LocationStatus As Integer
    Public Property TimeStatus As Integer
    Public Property DistanceStatus As Integer
    Public Property VpnStatus As Integer
    Public Property TorStatus As Integer
    Public Property VerificationAttempts As Integer
    Public Property SecurityChanges As Integer
    Public Property NotificationsChanges As Integer
    Public Property biometricCount As Integer

    Public Property SuperUser As Boolean
    Public Property testingLevel As eTestingLevel
    Public Property UniqueID As String

    Public Enum eTestingLevel As Integer
        None = 0
        Alpha = 1
        Beta = 2
    End Enum
    Public Sub New()
    End Sub
    Public Sub New(staturR As DataRow, uR As DataRow, FingerprintData As Dictionary(Of String, String), ProfileRestrictions As List(Of Integer))
        PopulateUser(staturR, uR, FingerprintData, ProfileRestrictions)
    End Sub
    Public Sub New(emailAddess As String, ThemeID As Integer)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@themeID", ThemeID))
        pList.Add(New SqlParameter("@email", emailAddess))
        pList.Add(New SqlParameter("@details", 1))

        Dim DT = DB.ExecuteDT(CN, "spGetUser", pList.ToArray)
        Dim R = DT.Rows(0)

        PopulateUser(Nothing, R, Nothing, Nothing)
    End Sub

    Private Sub PopulateUser(staturR As DataRow, uR As DataRow, FingerprintData As Dictionary(Of String, String), ProfileRestrictions As List(Of Integer))
        With Me
            .UniqueID = Guid.NewGuid.ToString

            .ID = uR.Item("id")
            .Username = uR.Item("Username").ToString
            .Email = uR.Item("emailAddress").ToString
            .Mobile = uR.Item("phoneMobile").ToString
            .MobileCountryCode = uR.Item("phoneMobileCountryCode").ToString
            .EmailVerified = Common.ConvertBoolean(uR.Item("emailAddressVerified"))
            .MobileVerified = Common.ConvertBoolean(uR.Item("phoneMobileVerified"))
            .Fname = uR.Item("fname").ToString
            .Lname = uR.Item("lname").ToString
            .KYCApproved = If(Common.ConvertDate(uR("kycApprove")) > DateTime.MinValue, True, False)
            .KYCid = Common.ConvertInteger(uR("kycID"))
            .emailSecurityCode = uR.Item("emailSecurityCode").ToString
            .biometricCount = Common.ConvertInteger(uR.Item("ct"))

            If uR.Table.Columns.Contains("Password") Then
                .Password = uR.Item("Password").ToString
                .Pin = uR.Item("pin").ToString
                .TwoFactorKeyID = uR.Item("twoFactorKeyID").ToString
                .ResetPassRequired = Common.ConvertBoolean(uR.Item("passResetRequired"))
                .SuperUser = Common.ConvertBoolean(uR.Item("SuperUser"))
                .testingLevel = Common.ConvertInteger(uR.Item("testingLevel"))

                .KYCBlockReason = uR.Item("KYCBlockReason").ToString
                .KYCBlockLevel = Common.ConvertInteger(uR.Item("KYCBlockLevel"))
                .KYCBlockDate = Common.ConvertDate(uR.Item("KYCBlockDate"))
                .SecretQuestionsID = uR("secretQuestionsID").ToString
            End If
            .ProfileRestrictions = New List(Of Integer)
            .FingerprintData = FingerprintData
            If staturR IsNot Nothing Then
                .DeviceStatus = Val(staturR.Item("deviceStatus"))
                .LocationStatus = Val(staturR.Item("LocationStatus"))
                .TimeStatus = Val(staturR.Item("TimeStatus"))
                .DistanceStatus = Val(staturR.Item("DistanceStatus"))
                .VpnStatus = Val(staturR.Item("VpnStatus"))
                .TorStatus = Val(staturR.Item("TorStatus"))
                .VerificationAttempts = Val(staturR.Item("verificationAttempts"))
                .SecurityChanges = Val(staturR.Item("securityChanges"))
                .NotificationsChanges = Val(staturR.Item("notificationsChanges"))
            End If
        End With
        If ProfileRestrictions IsNot Nothing Then
            Me.ProfileRestrictions.AddRange(ProfileRestrictions)
        End If
    End Sub

    Public ReadOnly Property NewDeviceUsed As Boolean
        Get
            Return (DeviceStatus = 2)
        End Get
    End Property

    Public Property TwoFactorKey As String
        Get
            If TwoFactorKeyID <> "" AndAlso _TwoFactorKey = "" Then
                Dim vault As New DataManager(Nothing) With {
                  .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                  .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                  .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                _TwoFactorKey = vault.GetString(0, New VaultClient.StorageKey(TwoFactorKeyID))
            End If
            Return _TwoFactorKey
        End Get
        Set(value As String)
            _TwoFactorKey = value
        End Set
    End Property

    Public Property SecretQuestions As List(Of DataItem)
        Get
            If SecretQuestionsID = "" Then
                Return Nothing
            End If

            If SecretQuestionsID <> "" AndAlso _secretQuestions = "" Then
                Dim vault As New DataManager(Nothing) With {
                 .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                 .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                 .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                _secretQuestions = vault.GetString(0, New VaultClient.StorageKey(SecretQuestionsID))
            End If

            Return Split(_secretQuestions, "~!~").Select(Function(x)
                                                             Dim parts = Split(x, "^^")
                                                             Return New DataItem() With {.ID = parts(0), .Value = parts(1)}
                                                         End Function).ToList
        End Get
        Set(value As List(Of DataItem))
            Dim vault As New DataManager(Nothing) With {
                 .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                 .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                 .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            If SecretQuestionsID <> "" Then
                vault.RemoveData(New StorageKey(SecretQuestionsID))
            End If

            If value Is Nothing Then
                SecretQuestionsID = ""
            Else
                Dim questions As String = Join(value.Select(Function(x) x.ID & "^^" & x.Value).ToArray, "~!~")

                Dim temp As IStorageKey = vault.AddString(questions)
                SecretQuestionsID = temp.EncodedKey
            End If
        End Set
    End Property

    Public ReadOnly Property SecurityType As String
        Get
            If Pin <> "" AndAlso TwoFactorKeyID <> "" Then
                Return "2fa-pin"
            ElseIf TwoFactorKeyID <> "" AndAlso Pin = "" Then
                Return "2fa"
            ElseIf TwoFactorKeyID = "" AndAlso Pin = "" Then
                Return "none"
            ElseIf Pin = "" Then
                Return "pin"
            Else
                Return "none"
            End If
        End Get
    End Property

    Public ReadOnly Property PhoneCountryCode As String
        Get
            Dim countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & MobileCountryCode & "'")(0)
            Return "+" & countryR("countryPhoneCode")
        End Get
    End Property


    Public Class UserView1
        Public Property id As Integer
        Public Property firstName As String
        Public Property lastName As String
        Public Property emailAddress As String
        Public Property emailVerified As Boolean
        Public Property mobile As String
        Public Property mobileCountryCode As String
        Public Property mobileVerified As Boolean

        Public Property twoFAExists As Boolean
        Public Property pinExists As Boolean
        Public Property questionsExists As Boolean
        Public Property emailSecretCodeExists As Boolean
        Public Property testingLevel As User.eTestingLevel

        Public Sub New()
        End Sub

        Public Sub New(U As User)
            Me.id = U.ID
            Me.firstName = U.Fname
            Me.lastName = U.Lname
            Me.emailAddress = U.Email
            Me.mobile = U.Mobile
            Me.mobileCountryCode = U.MobileCountryCode
            Me.mobileVerified = U.MobileVerified

            Me.twoFAExists = (U.TwoFactorKeyID <> "")
            Me.pinExists = (U.Pin <> "")
            Me.questionsExists = (U.SecretQuestionsID <> "")
            Me.emailSecretCodeExists = (U.emailSecurityCode <> "")
            Me.testingLevel = U.testingLevel
        End Sub
    End Class

    Public Class UserViewPermissionsViewFull
        Public Property id As Integer
        Public Property firstName As String
        Public Property lastName As String
        Public Property emailAddress As String
        Public Property username As String
        'Public Property allowTransfer As Boolean
        'Public Property allowProfiles As Boolean
        'Public Property allowRecipient As Boolean
        'Public Property allowInvoices As Boolean
        'Public Property allowUsers As Boolean
        'Public Property allowDepositSchedule As Boolean
        'Public Property allowInternalInvoices As Boolean
        'Public Property allowNftAssets As Boolean
        'Public Property allowNftAssetsEdit As Boolean
        'Public Property allowReportPL As Boolean
        'Public Property allowReportTransactions As Boolean
        'Public Property allowAccounts As Boolean
        'Public Property allowTransferRules As Boolean

        Public Property Permissions As New List(Of Permission)

        'Public Property allowMasterKYC As Boolean
        'Public Property allowMasterUsers As Boolean
        'Public Property allowMasterTransactions As Boolean


        'invitation data -write only
        Public Property inviteExpireMin As Integer
        Public Property inviteID As Integer

        Public Property status As eStatus
        Public Property deleteAll As Boolean

        Public Sub New()
        End Sub
        Public Sub New(FillDefault As Boolean)
            If FillDefault Then
                id = -1
                inviteID = -1
                status = eStatus.NewAdded
            End If
        End Sub
        Public Sub New(R As DataRow)
            id = R("id")
            firstName = R("fname").ToString
            lastName = R("lname").ToString
            username = R("username").ToString
            emailAddress = R("emailAddress").ToString

            Permissions.Add(New Permission With {.id = "allowTransfer", .value = Common.ConvertBoolean(R("allowTransfer")), .label = "Payments"})
            Permissions.Add(New Permission With {.id = "allowProfiles", .value = Common.ConvertBoolean(R("allowProfiles")), .label = "Payees"})
            Permissions.Add(New Permission With {.id = "allowRecipient", .value = Common.ConvertBoolean(R("allowRecipient")), .label = "Address Book"})
            Permissions.Add(New Permission With {.id = "allowInvoices", .value = Common.ConvertBoolean(R("allowInvoices")), .label = "Activity"})
            Permissions.Add(New Permission With {.id = "allowUsers", .value = Common.ConvertBoolean(R("allowUsers")), .label = "Users"})
            Permissions.Add(New Permission With {.id = "allowNftAssets", .value = Common.ConvertBoolean(R("allowNftAssets")), .label = "Mining Assets"})
            Permissions.Add(New Permission With {.id = "allowNftAssetsEdit", .value = Common.ConvertBoolean(R("allowNftAssetsEdit")), .label = "Mining Assets Edit"})
            Permissions.Add(New Permission With {.id = "allowReportPL", .value = Common.ConvertBoolean(R("allowReportPL")), .label = "P&L Reports"})
            Permissions.Add(New Permission With {.id = "allowReportTransactions", .value = Common.ConvertBoolean(R("allowReportTransactions")), .label = "Financial Reports"})
            Permissions.Add(New Permission With {.id = "allowAccounts", .value = Common.ConvertBoolean(R.Item("AllowAccounts")), .label = "Wallet Createtion"})
            Permissions.Add(New Permission With {.id = "allowTransferRules", .value = Common.ConvertBoolean(R.Item("allowTransferRules")), .label = "Transfer Rules"})

            'Permissions.Add(New DataItem With {.ID = "allowInternalInvoices", .Value = Common.ConvertBoolean(R("allowInternalInvoices"))})
            'Permissions.Add(New DataItem With {.ID = "allowDepositSchedule", .Value = Common.ConvertBoolean(R("allowDepositSchedule"))})
            'Permissions.Add(New DataItem With {.ID = "AllowMasterKYC", .Value = Common.ConvertBoolean(R("AllowMasterKYC"))})
            'Permissions.Add(New DataItem With {.ID = "AllowMasterUsers", .Value = Common.ConvertBoolean(R("AllowMasterUsers"))})
            'Permissions.Add(New DataItem With {.ID = "AllowMasterTransactions", .Value = Common.ConvertBoolean(R("AllowMasterTransactions"))})

            status = eStatus.Existing
        End Sub

        Public Function GetPermission(Key As String) As Boolean
            Dim i = Permissions.FirstOrDefault(Function(x) x.id.ToLower = Key.ToLower)
            If i IsNot Nothing Then
                Return i.value
            Else
                Return False
            End If
        End Function

        Public Class Permission
            Public Property id As String
            Public Property value As Boolean
            Public Property label As String
            Public Property toolTip As String

            Public Overrides Function ToString() As String
                Return $"{id}: {value}"
            End Function
        End Class
    End Class

    Public Class UserLookup
        Public Property id As Integer
        Public Property firstName As String
        Public Property lastName As String
        Public Property emailAddress As String

        Public Sub New()
        End Sub

        Public Sub New(R As DataRow)
            Me.id = R("id")
            Me.firstName = R("fname").ToString
            Me.lastName = R("lname").ToString
            Me.emailAddress = R("emailAddress").ToString
        End Sub
    End Class

    Public Class UserViewBackoffice
        Public Property id As Integer
        Public Property username As String
        Public Property fname As String
        Public Property lname As String
        Public Property emailAddress As String
        Public Property phoneNumber As String
        Public Property phoneMobileCountryCode As String
        Public Property emailAddressVerified As Boolean
        Public Property phoneMobileVerified As Boolean
        Public Property kycBlockLevel As Integer
        Public Property blockLevel As Integer
        Public Property blockDate As DateTime
        Public Property createDate As DateTime
        Public Property kycApprove As DateTime
        Public Property kycID As Integer
        Public Property lastLogin As DateTime
        Public Property loginCount As Integer
        Public Property customerList As List(Of UserViewCustomerAccess)

        Public Sub New()
        End Sub

        Public Sub New(R As DataRow, PersonalData As Boolean)
            customerList = New List(Of UserViewCustomerAccess)
            Me.id = R("id")
            Me.username = R("username").ToString
            Me.fname = R("fname").ToString
            If PersonalData Then
                Me.emailAddress = R("emailAddress").ToString
                Me.phoneNumber = R("phoneMobile").ToString
            Else
                Me.emailAddress = Regex.Replace(R("emailAddress").ToString, "(?!^).(?=[^@]+@)", "*")
                If Len(R("phoneMobile").ToString) > 5 Then
                    Me.phoneNumber = Left(R("phoneMobile").ToString, 2) & String.Concat(Enumerable.Repeat("*", Len(R("phoneMobile").ToString) - 4)) & Right(R("phoneMobile").ToString, 2)
                Else
                    Me.phoneNumber = R("phoneMobile").ToString
                End If
            End If
            Me.phoneMobileCountryCode = R("countryPhoneCode").ToString
            Me.emailAddressVerified = Common.ConvertBoolean(R("emailAddressVerified"))
            Me.phoneMobileVerified = Common.ConvertBoolean(R("phoneMobileVerified"))
            Me.kycBlockLevel = Common.ConvertInteger(R("kycBlockLevel"))
            Me.blockLevel = Common.ConvertInteger(R("blockLevel"))
            Me.blockDate = Common.ConvertDate(R("blockDate"))
            Me.createDate = Common.ConvertDate(R("createDate"))
            Me.kycApprove = Common.ConvertDate(R("kycApprove"))
            Me.kycID = Common.ConvertInteger(R("kycID"))
            Me.lastLogin = Common.ConvertDate(R("lastLogin"))
            Me.loginCount = Common.ConvertInteger(R("loginCount"))
            R("customers").ToString.Split(",").ToList.ForEach(Sub(x)
                                                                  Dim parts = Split(x, "~")
                                                                  customerList.Add(New UserViewCustomerAccess() With {
                                                                                   .name = parts(0),
                                                                                   .id = parts(1),
                                                                                   .tierID = parts(2),
                                                                                   .isMaster = (parts(3) = Me.id.ToString),
                                                                                   .createDate = parts(4),
                                                                                   .status = parts(5)
                                                                                   })
                                                              End Sub)
        End Sub
    End Class

    Public Class UserViewCustomerAccess
        Public Property id As Integer
        Public Property name As String
        Public Property createDate As DateTime
        Public Property tierID As Integer
        Public Property isMaster As Boolean
        Public Property status As Customer.eActiveStatus
    End Class
End Class
