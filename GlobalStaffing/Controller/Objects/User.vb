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
    Public Property KYCApproved As DateTime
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

    Public Property SuperUser As Boolean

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

        Public Property pinExists As Boolean
        Public Property questionsExists As Boolean
        Public Property emailSecretCodeExists As Boolean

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

            Me.pinExists = (U.Pin <> "")
            Me.questionsExists = (U.SecretQuestionsID <> "")
            Me.emailSecretCodeExists = (U.emailSecurityCode <> "")
        End Sub
    End Class

    Public Class UserViewPermissions
        Public Property id As Integer
        Public Property firstName As String
        Public Property lastName As String
        Public Property emailAddress As String
        Public Property username As String
        Public Property allowTransfer As Boolean
        Public Property allowProfiles As Boolean
        Public Property allowRecipient As Boolean
        Public Property allowInvoices As Boolean
        Public Property allowUsers As Boolean
        Public Property allowDepositSchedule As Boolean
        Public Property allowInternalInvoices As Boolean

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
            allowTransfer = Common.ConvertBoolean(R("allowTransfer"))
            allowProfiles = Common.ConvertBoolean(R("allowProfiles"))
            allowRecipient = Common.ConvertBoolean(R("allowRecipient"))
            allowInvoices = Common.ConvertBoolean(R("allowInvoices"))
            allowUsers = Common.ConvertBoolean(R("allowUsers"))
            allowDepositSchedule = Common.ConvertBoolean(R("allowDepositSchedule"))
            allowInternalInvoices = Common.ConvertBoolean(R("allowInternalInvoices"))

            status = eStatus.Existing
        End Sub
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
End Class
