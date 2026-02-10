Imports GlobalStaffing
Imports GlobalStaffingCrypto

Public Class CustomerApp
    Public Sub New()
    End Sub

    Public Sub New(R As DataRow, Proxy As String)
        Dim pR As DataRow = R
        If R.Table.TableName = "Archives" Then
            pR = R.Table.DataSet.Tables("Profile").Select($"groupID={R("groupID")}").FirstOrDefault()
        End If
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        customerID = GlobalStaffing.Common.ConvertInteger(pR("customerID"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        exchangeID = GlobalStaffing.Common.ConvertInteger(pR("exchangeID"))
        apiKey = GlobalStaffing.Common.ConvertString(pR("apiKey"))
        secretKeyID = GlobalStaffing.Common.ConvertString(R("secretKeyID"))
        signerKeyID = GlobalStaffing.Common.ConvertString(R("signerKeyID"))
        bankID = GlobalStaffing.Common.ConvertString(R("bankID"))
        bankName = GlobalStaffing.Common.ConvertString(R("bankName"))
        Network = Common.ConvertString(R("network"))
        proxyID = GlobalStaffing.Common.ConvertInteger(pR("proxyID"))
        If String.IsNullOrEmpty(Proxy) Then
            Select Case exchangeID
                Case ExchangeService.Exchange.Binance, ExchangeService.Exchange.GateIo, ExchangeService.Exchange.Mexc, ExchangeService.Exchange.OKX
                    Me.proxy = "45.91.171.52:3128::"  'bba central proxy
                Case else
                    Me.proxy = ""
            End Select
        Else
            Me.proxy = Proxy
        End If

        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        deleteDate = GlobalStaffing.Common.ConvertDate(pR("deleteDate"))
        updateDate = GlobalStaffing.Common.ConvertDate(pR("updateDate"))
        archiveDate = GlobalStaffing.Common.ConvertDate(R("archiveDate"))
        updateBy = GlobalStaffing.Common.ConvertInteger(pR("updateBy"))
        locked = GlobalStaffing.Common.ConvertBoolean(pR("locked"))
        lockedType = Common.ConvertInteger(pR("lockedType"))
        autoReplinish = GlobalStaffing.Common.ConvertBoolean(pR("autoReplinish"))
        autoReplinishMinTrigger = Common.ConvertDecimal(pR("autoReplinishMinTrigger"))
        autoReplinishAmount = Common.ConvertDecimal(pR("autoReplinishAmount"))
        plaidID = GlobalStaffing.Common.ConvertInteger(pR("plaidID"))
        wyreUserID = GlobalStaffing.Common.ConvertString(pR("wyreUserID"))
        cardExternalID = GlobalStaffing.Common.ConvertString(pR("cardExternalID"))
        'wyreUserID = Common.ConvertString(pR("wyreUserID"))
        recreateInterval = GlobalStaffing.Common.ConvertInteger(pR("recreateInterval"))
        recreateCheckDate = Common.ConvertDate(pR("recreateCheckDate"))
        groupID = GlobalStaffing.Common.ConvertInteger(R("groupID"))
        clearGas = Common.ConvertInteger(pR("clearGas"))
        Tag = Common.ConvertString(pR("tag"))
        useIntermediate = Common.ConvertInteger(pR("useIntermediate"))
        isMultisig = GlobalStaffing.Common.ConvertBoolean(pR("multisig"))
        isCredit = GlobalStaffing.Common.ConvertBoolean(pR("isCredit"))

        InvestTypeID = GlobalStaffing.Common.ConvertInteger(pR("investTypeID"))
        InvestAccountID = GlobalStaffing.Common.ConvertString(pR("investAccountID"))
        InvestAccessKey = GlobalStaffing.Common.ConvertString(pR("investAccessKey"))
        InvestSecretKeyID = GlobalStaffing.Common.ConvertString(pR("investSecretKeyID"))
        InvestUsername = GlobalStaffing.Common.ConvertString(pR("investUsername"))
        InvestPassword = GlobalStaffing.Common.ConvertString(pR("investPassword"))

        ColdStorageID = pR("coldStorageID").ToString
        bbWallet = GlobalStaffing.Common.ConvertString(R("bbWallet"))
        bbSecretKeyID = GlobalStaffing.Common.ConvertString(R("bbSecretKeyID"))
        bbCoinCode = GlobalStaffing.Common.ConvertString(R("bbCoinCode"))

        Provider = Common.ConvertInteger(R("providerId"))
        ProviderData = Common.ConvertString(R("providerData"))

        If R.Table.Columns.Contains("gasReplenishAppGroupID") Then ReplenishAppGroupID = Common.ConvertInteger(R("gasReplenishAppGroupID"))
        If R.Table.Columns.Contains("gasReplenishAppID") Then ReplenishAppID = Common.ConvertInteger(R("gasReplenishAppID"))

        If R.Table.Columns.Contains("intermediatePKID") Then IntermediatePKID = Common.ConvertString(R("intermediatePKID"))
        If R.Table.Columns.Contains("intermediateWallet") Then IntermediateWallet = Common.ConvertString(R("intermediateWallet"))

        If R.Table.TableName <> "Archives" Then
            For Each aR As DataRow In R.Table.DataSet.Tables("Archives").Select("groupID = " & Val(R("groupID").ToString), "archiveDate desc")
                Archives.Add(New CustomerApp(aR, Proxy))
                '    With { .ID = aR("id"),
                '    .groupID = Val(aR("groupID").ToString),
                '    .bankID = aR("bankID").ToString,
                '    .bankName = GlobalStaffing.Common.ConvertString(aR("bankName")),
                '    .Network = Network,
                '    .secretKeyID = aR("secretKeyID").ToString,
                '    .signerKeyID = GlobalStaffing.Common.ConvertString(aR("signerKeyID")),
                '    .createDate = CDate(aR("createDate")),
                '    .archiveDate = CDate(aR("archiveDate")),
                '    .archiveScanDate = Common.ConvertDate(aR("archiveScanDate")),
                '    .archiveLastTransferDate = Common.ConvertDate(aR("archiveLastTransferDate")),
                '    .bbWallet = GlobalStaffing.Common.ConvertString(aR("bbWallet")),
                '    .bbSecretKeyID = GlobalStaffing.Common.ConvertString(aR("bbSecretKeyID")),
                '    .bbCoinCode = GlobalStaffing.Common.ConvertString(aR("bbCoinCode")),
                '    .Provider = Common.ConvertInteger(aR("providerId")),
                '    .ProviderData = Common.ConvertString(aR("providerData"))
                '}
            Next
        End If
    End Sub

    Public Property ID As Integer
    Public Property customerID As Integer
    Public Property name As String
    Public Property exchangeID As GlobalStaffingCrypto.ExchangeService.Exchange
    Public Property apiKey As String
    Public Property secretKeyID As String
    Public Property signerKeyID As String
        Get
            Return _SignerKeyID
        End Get
        Set(value As String)
            _SignerKey = Nothing
            _SignerKeyID = value
        End Set
    End Property
    Public Property bankID As String
    Public Property bankName As String
    Public Property Network As String
    Public Property proxyID As Integer
    Public Property proxy As String
    Public Property createDate As DateTime
    Public Property deleteDate As DateTime
    Public Property updateDate As DateTime
    Public Property archiveDate As DateTime
    Public Property archiveScanDate As DateTime
    Public Property archiveLastTransferDate As DateTime
    Public Property updateBy As Integer
    Public Property locked As Boolean
    Public Property lockedType As eAppLockType
    Public Property autoReplinish As Boolean
    Public Property autoReplinishMinTrigger As Decimal
    Public Property autoReplinishAmount As Decimal
    Public Property plaidID As Integer
    Public Property cardExternalID As String
    Public Property wyreUserID As String
    Public Property recreateInterval As Integer
    Public Property recreateCheckDate As DateTime
    Public Property groupID As Integer
    Public Property clearGas As eChoice
    Public Property Tag As String
    Public Property useIntermediate As eChoice

    Public Property InvestTypeID As eInvestAccountType
    Public Property InvestAccountID As String
    Public Property InvestAccessKey As String
    Public Property InvestSecretKeyID As String
    Public Property InvestUsername As String
    Public Property InvestPassword As String
    Public Property Archives As New List(Of CustomerApp)

    Public Property bbWallet As String
    Public Property bbCoinCode As String
    Private _bbSecretKey As String
    Public Property bbSecretKeyID As String

    Public Property isMultisig As Boolean
    Public Property isCredit As Boolean
    Public Property Provider As eNetworkProvider
    Public Property ProviderData As String
    Public Property ColdStorageID As String

    Public Property ReplenishAppID As Integer
    Public Property ReplenishAppGroupID As Integer
    Public Property IntermediatePKID As String
    Public Property IntermediateWallet As String


    Private _SecretKey As String
    Private _SignerKey As String
    Private _SignerKeyID As String
    Private _IntermediatePK As String

    Public Function Clone() As CustomerApp
        Return Clone(Nothing)
    End Function
    Public Function Clone(newW As WalletBasket) As CustomerApp
        Dim A As CustomerApp = DirectCast(MemberwiseClone(), CustomerApp)
        If newW IsNot Nothing Then
            A.bankID = newW.Address
            A._SecretKey = newW.Wallet.privateKey
            A._SignerKey = newW.Wallet.signerKey
            A.secretKeyID = newW.EncodedKey
        End If
        A.ID = -1
        Return A
    End Function

    Private _InvestSecretKey As String
    Public ReadOnly Property InvestSecretKey As String
        Get
            If String.IsNullOrEmpty(_InvestSecretKey) Then
                Try
                    _InvestSecretKey = Common.GetVaultStringAsync(InvestSecretKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in secretKeyID column of interestMarket table for record with ID={ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _InvestSecretKey
        End Get
    End Property

    Public ReadOnly Property IntermediatePK As String
        Get
            If String.IsNullOrEmpty(_IntermediatePK) Then
                Try
                    _IntermediatePK = Common.GetVaultStringAsync(IntermediatePKID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in IntermediatePKID column of customerApp table for record with customerID={customerID.ToString()} and ID= {ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _IntermediatePK
        End Get
    End Property


    Public ReadOnly Property SecretKey As String
        Get
            If String.IsNullOrEmpty(_SecretKey) Then
                Try
                    _SecretKey = Common.GetVaultStringAsync(secretKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in secretKeyID column of customerApp table for record with customerID={customerID.ToString()} and ID= {ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _SecretKey
        End Get
    End Property
    Public ReadOnly Property bbSecretKey As String
        Get
            If String.IsNullOrEmpty(_bbSecretKey) Then
                Try
                    _bbSecretKey = Common.GetVaultStringAsync(bbSecretKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in secretKeyID column of customerApp table for record with customerID={customerID.ToString()} and ID= {ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _bbSecretKey
        End Get
    End Property
    ''' <summary>
    ''' Gets Signer key in case wallet is multisig
    ''' </summary>
    ''' <returns>Signer key or NULL if wallet is not multisig</returns>
    Public ReadOnly Property SignerKey As String
        Get
            If String.IsNullOrEmpty(signerKeyID) OrElse Not isMultisig Then Return Nothing
            If String.IsNullOrEmpty(_SignerKey) Then
                Try
                    _SignerKey = Common.GetVaultStringAsync(signerKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in signerKeyID column of customer table for record with customerID={customerID.ToString()} and ID= {ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _SignerKey
        End Get
    End Property

    ''' <summary>
    ''' Gets Signer key if it exists. It maybe useless if customers switched from multisig (isMultisig is false),
    ''' but Signer key will be saved in case customer wants to switch to multisig again.
    ''' Also, in process switching off multisig we may want to send existing coins from multisig wallet.
    ''' In this case we need signer key to send coins from multisig. The property <see cref="SignerKey"/> will return NULL if wallet switched off multisig already
    ''' </summary>
    ''' <returns>Signer key for the wallet</returns>
    Public Function GetSignerKey() As String
        If String.IsNullOrEmpty(signerKeyID) Then Return Nothing
        If String.IsNullOrEmpty(_SignerKey) Then
            Try
                _SignerKey = Common.GetVaultStringAsync(signerKeyID).GetAwaiter().GetResult()
            Catch ex As Security.Cryptography.CryptographicException
                If ex.Message.IndexOf("Key does not exist") >= 0 Then
                    Throw New Exception($"Wrong data in signerKeyID column of customer table for record with customerID={customerID.ToString()} and ID= {ID.ToString()}")
                End If
                Throw New Exception("Unexpected error.", ex)
            End Try
        End If
        Return _SignerKey
    End Function

    Public Overrides Function ToString() As String
        Return ID & ": " & name
    End Function

    Public ReadOnly Property isViewOnly As Boolean
        Get
            Return String.IsNullOrEmpty(secretKeyID) AndAlso String.IsNullOrEmpty(bbSecretKeyID) AndAlso String.IsNullOrEmpty(ProviderData) AndAlso Provider = eNetworkProvider.Blockchain
        End Get
    End Property
End Class
