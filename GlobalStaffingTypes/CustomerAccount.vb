Imports GlobalStaffing

Public Class CustomerAccount
    Public Sub New()

    End Sub

    Public Sub New(R As DataRow, AppList As List(Of CustomerApp), PlaidList As List(Of PlaidAccount))
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        typeID = GlobalStaffing.Common.ConvertInteger(R("typeID"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        lastBlock = GlobalStaffing.Common.ConvertLong(R("lastBlock"))
        investAPR = GlobalStaffing.Common.ConvertDecimal(R("investAPR"))
        autoInvest = GlobalStaffing.Common.ConvertBoolean(R("autoInvest"))
        autoInvestStartDate = GlobalStaffing.Common.ConvertDate(R("autoInvestStartDate"))
        favorite = GlobalStaffing.Common.ConvertBoolean(R("favorite"))
        appID = GlobalStaffing.Common.ConvertInteger(R("appID"))
        appGroupID = GlobalStaffing.Common.ConvertInteger(R("appGroupID"))
        plaidID = GlobalStaffing.Common.ConvertInteger(R("plaidID"))
        CoinCode = GlobalStaffing.Common.ConvertString(R("coinCode"))
        checkBalance = GlobalStaffing.Common.ConvertBoolean(R("checkBalance"))
        balanceLastCheckDt = GlobalStaffing.Common.ConvertDate(R("balanceLastCheckDt"))
        balanceLastError = GlobalStaffing.Common.ConvertString(R("balanceLastError"))
        Select Case typeID
            Case eAccountType.IncomeWallet, eAccountType.InterestWalet, eAccountType.StorageWallet
                If String.IsNullOrEmpty(CoinCode) Then
                    Throw New Exception("CoinCode is not defined for AccID:" & ID)
                End If
        End Select

        Plaid = PlaidList.FirstOrDefault(Function(x) x.ID = plaidID)
        App = AppList.FirstOrDefault(Function(x) x.ID = appID)
        If App Is Nothing Then
            App = AppList.FirstOrDefault(Function(x) x.groupID = appGroupID)
        End If
        Provider = GlobalStaffing.Common.ConvertInteger(R("providerId"))
    End Sub

    Public Property ID As Integer
    Public Property customerID As Integer
    Public Property typeID As GlobalStaffing.eAccountType
    Public Property name As String


    Public Property investAPR As Decimal
    Public Property autoInvest As Boolean
    Public Property autoInvestStartDate As DateTime
    Public Property lastBlock As ULong
    Public Property favorite As Boolean
    Public Property appID As Integer
    Public Property appGroupID As Integer
    Public Property plaidID As Integer
    Public Property CoinCode As String
    Public Property checkBalance As Boolean
    Public Property balanceLastCheckDt As DateTime
    Public Property balanceLastError As String
    Public Property Provider As eNetworkProvider

    Public Property App As CustomerApp
    Public Property Plaid As PlaidAccount

    Public ReadOnly Property network As String
        Get
            Return App?.Network
        End Get
    End Property

    Public ReadOnly Property address As String
        Get
            Return App?.bankID?.ToString()
        End Get
    End Property

    Public ReadOnly Property bbAddress As String
        Get
            Return App?.bbWallet?.ToString()
        End Get
    End Property

    Public ReadOnly Property bbCoinCode As String
        Get
            Return App?.bbCoinCode
        End Get
    End Property

    Public ReadOnly Property PrivateKey As String
        Get
            Return App?.SecretKey
        End Get
    End Property
    Public ReadOnly Property PrivateKeyBB As String
        Get
            Return App?.bbSecretKey
        End Get
    End Property

    Public ReadOnly Property SignerKey As String
        Get
            Return App?.SignerKey
        End Get
    End Property

    Public ReadOnly Property PrivateKeyID As String
        Get
            Return App?.secretKeyID
        End Get
    End Property
    Public ReadOnly Property bbPrivateKeyID As String
        Get
            Return App?.bbSecretKeyID
        End Get
    End Property

    Public ReadOnly Property SignerKeyID As String
        Get
            Return App?.signerKeyID
        End Get
    End Property

    Public Overrides Function ToString() As String
        Return ID & ": " & name
    End Function

    Public ReadOnly Property IsWalletSource As Boolean
        Get
            If typeID = eAccountType.IncomeWallet OrElse typeID = eAccountType.StorageWallet OrElse typeID = eAccountType.InternalUse Then
                Return True
            ElseIf typeID = eAccountType.InterestWalet AndAlso App.InvestTypeID = eInvestAccountType.CoinLoan Then
                Return True
            Else
                Return False
            End If
        End Get
    End Property

    Public ReadOnly Property isCredit As Boolean
        Get
            Return App?.isCredit
        End Get
    End Property

    Public ReadOnly Property isViewOnly As Boolean
        Get
            Return App?.isViewOnly
        End Get
    End Property

    Public Function Clone(A As CustomerApp) As CustomerAccount
        Dim W As CustomerAccount = MemberwiseClone()
        W.appID = A.ID
        W.App = A
        Return W
    End Function
End Class
