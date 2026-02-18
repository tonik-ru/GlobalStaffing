Imports System.Data.SqlClient
Imports Microsoft.Ajax.Utilities

<Serializable()>
Public Class Customer
    Public Property ID As Integer
    Public Property Name As String
    Public Property Tag As String
    Public Property ActiveStatus As eActiveStatus
    'Public Property ServiceWallet As String
    Public Property ServiceFee As Decimal
    Public Property TaxFee As Decimal
    Public Property ExchangeFee As Decimal
    Public Property StartDate As DateTime
    Public Property fiatCode As String
    Public Property coinCode As String
    Public Property AccountingCompanyPublic As String
    Public Property AccountingCompanyPrivate As String
    Public Property AccountingTokenPublic As String
    Public Property AccountingTokenPrivate As String
    Public Property AccountingProxyPublicID As Integer
    Public Property AccountingProxyPrivateID As Integer
    Public Property AccountingInvoiceToAccountID As Integer
    'Public Property APIKey As String
    'Public Property SecretKeyID As String
    'Public Property Proxy As String
    Public Property SignerName As String
    Public Property SignerEmail As String
    Public Property company As String
    Public Property address1 As String
    Public Property address2 As String
    Public Property city As String
    Public Property state As String
    Public Property zip As String
    Public Property country As String
    Public Property phone As String
    Public Property TempWallet As String
    Public Property TempWalletPrivateKeyID As String
    Public Property TempWalletAgreementHook As String
    Public Property TempWalletRightSignatureAPI As String
    Public Property RefundWallet As String
    Public Property RefundWalletPrivateKeyID As String
    Public Property GasWallet As String
    Public Property GasWalletPrivateKeyID As String
    Public Property ExchangeProviderAppID As Integer

    Public Property IncomingGasWallet As String
    Public Property IncomingGasWalletPrivateKeyID As String
    'Public Property ExchangeApiKey As String
    'Public Property ExchangeSecretKeyID As String
    'Public Property ExchangeProxy As String
    'Public Property ExchangeApiKeyA As String
    'Public Property ExchangeSecretKeyIDA As String
    'Public Property ExchangeProxyA As String
    Public Property OutgoingAgreements As Boolean
    Public Property MasterUserID As Integer
    Public Property MasterUserBlock As Integer
    Public Property ReserveID As Integer
    Public Property TimeStamp As Int64
    Public Property KYCApproved As Boolean
    Public Property KYCid As Integer
    Public Property KYCMasterUserBlock As Integer
    Public Property TierID As Integer
    Public Property ConfirmPaymentSMS As Boolean
    Public Property SigninAlertSMS As Boolean
    Public Property BackupWalletETH As String
    Public Property BackupWalletBTC As String
    Public Property MaxEthGasPrice As Decimal
    Public Property DefaultLanguage As String
    Public Property BusinessAccountType As Integer


    Public Property Permission As UserPermission
    Public Property PreferedCustomer As Boolean
    Public Property AllCoins As List(Of KeyValuePair(Of String, GlobalStaffingCrypto.CryptoCoin))
    Public Property Accounts As List(Of Account)
    Public Property InvoiceForwardWallets As List(Of InvoicePaymentMethod)
    Public Property HasPublicInvoice As Boolean
    Public Property HistoryDays As Integer

    Public Property FeeServiceWallet As String
    Public Property feeWallet As Decimal
    Public Property feeWalletType As eFeeType
    Public Property feeWalletMin As Decimal
    Public Property feeWalletMax As Decimal
    Public Property feeExchange As Decimal
    Public Property feeExchangeType As eFeeType
    Public Property feeExchangeMin As Decimal
    Public Property feeExchangeMax As Decimal
    Public Property feeAnonymous As Decimal
    Public Property feeAnonymousType As eFeeType
    Public Property feeAnonymousMin As Decimal
    Public Property feeAnonymousMax As Decimal
    Public Property feeCard As Decimal
    Public Property feeCardType As eFeeType
    Public Property feeReplenishMin As Decimal
    Public Property feeReplenishAmount As Decimal
    Public Property feeWithdrawCB As Decimal
    Public Property feeWithdrawCBType As eFeeType
    Public Property feeWithdrawCBMin As Decimal
    Public Property feeWithdrawCBMax As Decimal
    Public Property feeWithdrawSWusdc As Decimal
    Public Property feeWithdrawSWusdcType As eFeeType
    Public Property feeWithdrawSWusdcMin As Decimal
    Public Property feeWithdrawSWusdcMax As Decimal
    Public Property feeWithdrawSWoth As Decimal
    Public Property feeWithdrawSWothType As eFeeType
    Public Property feeWithdrawSWothMin As Decimal
    Public Property feeWithdrawSWothMax As Decimal
    Public Property feeExchangeSpread As Decimal
    Public Property IsMasterCustomer As Boolean
    Public Property NewProfilesCount As Integer
    Public Property AvgPayment As Decimal
    Public Property GiftCardCount As Integer
    Public Property GiftCardTotal As Decimal
    Public Property MerchantApiKey As String
    Public Property MerchantApiSecret As String
    Public Property RunBatch As Boolean
    Public Property themeID As Integer
    Public Property themeURL As String
    Public Property allowSystemExchange As Boolean
    Public Property allowGasReplenish As Boolean
    Public Property allowHotWallet As Boolean
    Public Property allowLevel2 As Boolean
    Public Property notificationChatID As String

    Public Property kycBlockReason As String
    Public Property kycBlockLevel As Integer

    Public Property Plaids As List(Of PlaidAccount)
    Public Property PlaidTokens As List(Of PlaidToken)
    Public Property Profiles As List(Of DestinationProfile)
    Public Property Apps As List(Of CustomerApp)
    Public Property Wallets As List(Of CustomerAccount)

    Public Sub New()
    End Sub
    Public Sub New(ID As Integer)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ds As DataSet
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@getAll", 0))
        params.Add(New SqlParameter("@id", ID))
        ds = GlobalStaffing.DB.ExecuteDS(CN, "spGetCustomers", params.ToArray)
        ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
        ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))

        Dim R As DataRow = ds.Tables(0).Rows(0)

        PopulateCustomer(R, R.GetChildRows("CustomerCoins"), R.GetChildRows("CustomerAccounts"))
    End Sub
    Public Sub New(R As DataRow, coinsRows As DataRow(), accountRows As DataRow())
        PopulateCustomer(R, coinsRows, accountRows)
    End Sub
    Private Sub PopulateCustomer(R As DataRow, coinsRows As DataRow(), accountRows As DataRow())
        With Me
            .ID = R.Item("id")
            .Name = R.Item("name").ToString
            .Tag = R.Item("tag").ToString
            .ActiveStatus = Val(R.Item("ActiveStatus"))
            .themeID = Val(R("themeID").ToString)
            .themeURL = R("themeURL").ToString
            .TempWallet = R.Item("tempWallet").ToString
            .TempWalletPrivateKeyID = R.Item("tempWalletPrivateKeyID").ToString
            .TempWalletAgreementHook = R.Item("tempWalletAgreementHook").ToString
            .TempWalletRightSignatureAPI = R.Item("tempWalletRightSignatureAPI").ToString
            .RefundWallet = R.Item("refundWallet").ToString
            .RefundWalletPrivateKeyID = R.Item("refundWalletPrivateKeyID").ToString
            '.ServiceWallet = R.Item("serviceWallet").ToString

            .ServiceFee = Val(R.Item("serviceFee").ToString)
            .TaxFee = Val(R.Item("taxFee").ToString)
            .ExchangeFee = Val(R.Item("exchangeFee").ToString)
            .feeWallet = Val(R.Item("feeWallet").ToString)
            .feeWalletType = Val(R.Item("feeWalletType").ToString)
            .feeWalletMin = Val(R.Item("feeWalletMin").ToString)
            .feeWalletMax = Val(R.Item("feeWalletMax").ToString)
            .feeExchange = Val(R.Item("feeExchange").ToString)
            .feeExchangeType = Val(R.Item("feeExchangeType").ToString)
            .feeExchangeMin = Val(R.Item("feeExchangeMin").ToString)
            .feeExchangeMax = Val(R.Item("feeExchangeMax").ToString)
            .feeAnonymous = Val(R.Item("feeAnonymous").ToString)
            .feeAnonymousType = Val(R.Item("feeAnonymousType").ToString)
            .feeAnonymousMin = Val(R.Item("feeAnonymousMin").ToString)
            .feeAnonymousMax = Val(R.Item("feeAnonymousMax").ToString)
            .feeCard = Val(R.Item("feeCard").ToString)
            .feeCardType = Val(R.Item("feeCardType").ToString)
            .feeReplenishAmount = Val(R.Item("feeReplenishAmount").ToString)
            .feeReplenishMin = Val(R.Item("feeReplenishMin").ToString)
            .feeWithdrawCB = Val(R.Item("feeWithdrawCB").ToString)
            .feeWithdrawCBType = Val(R.Item("feeWithdrawCBType").ToString)
            .feeWithdrawCBMin = Val(R.Item("feeWithdrawCBMin").ToString)
            .feeWithdrawCBMax = Val(R.Item("feeWithdrawCBMax").ToString)
            .feeWithdrawSWusdc = Val(R.Item("feeWithdrawSWusdc").ToString)
            .feeWithdrawSWusdcType = Val(R.Item("feeWithdrawSWusdcType").ToString)
            .feeWithdrawSWusdcMin = Val(R.Item("feeWithdrawSWusdcMin").ToString)
            .feeWithdrawSWusdcMax = Val(R.Item("feeWithdrawSWusdcMax").ToString)
            .feeWithdrawSWoth = Val(R.Item("feeWithdrawSWoth").ToString)
            .feeWithdrawSWothType = Val(R.Item("feeWithdrawSWothType").ToString)
            .feeWithdrawSWothMin = Val(R.Item("feeWithdrawSWothMin").ToString)
            .feeWithdrawSWothMax = Val(R.Item("feeWithdrawSWothMax").ToString)
            .feeExchangeSpread = Val(R.Item("feeExchangeSpread").ToString)
            .fiatCode = R.Item("fiatCode").ToString
            .coinCode = R.Item("coinCode").ToString
            .StartDate = Common.ConvertDate(R.Item("startDate").ToString)
            .AccountingTokenPublic = R.Item("accountingTokenPublic").ToString
            .AccountingTokenPrivate = R.Item("accountingTokenPrivate").ToString
            .AccountingCompanyPublic = R.Item("accountingCompanyPublic").ToString
            .AccountingCompanyPrivate = R.Item("accountingCompanyPrivate").ToString
            .AccountingProxyPublicID = Val(R.Item("accountingProxyPublicID").ToString)
            .AccountingProxyPrivateID = Val(R.Item("accountingProxyPrivateID").ToString)
            .AccountingInvoiceToAccountID = Val(R.Item("accountingInvoiceToAccountID").ToString)
            '.APIKey = R.Item("apiKey").ToString
            '.SecretKeyID = R.Item("secretKeyID").ToString
            '.Proxy = R.Item("proxy").ToString
            .SignerEmail = R.Item("SignerEmail").ToString
            .SignerName = R.Item("SignerName").ToString
            .company = R("Company").ToString
            .address1 = R("Address1").ToString
            .address2 = R("Address2").ToString
            .city = R("City").ToString
            .state = R("State").ToString
            .zip = R("Zip").ToString
            .country = R("Country").ToString
            .phone = R("Phone").ToString
            '.ExchangeApiKey = R.Item("exchangeApiKey").ToString
            '.ExchangeSecretKeyID = R.Item("exchangeSecretKeyID").ToString
            '.ExchangeProxy = R.Item("exchangeProxy").ToString
            '.ExchangeApiKeyA = R.Item("exchangeApiKeyA").ToString
            '.ExchangeSecretKeyIDA = R.Item("exchangeSecretKeyIDA").ToString
            '.ExchangeProxyA = R.Item("exchangeProxyA").ToString
            .OutgoingAgreements = Common.ConvertBoolean(R("outgoingAgreements"))
            .AllCoins = New List(Of KeyValuePair(Of String, GlobalStaffingCrypto.CryptoCoin))
            .HasPublicInvoice = Common.ConvertBoolean(R("publicInvoice"))
            .MasterUserID = Common.ConvertInteger(R("masterUserID"))
            .MasterUserBlock = Common.ConvertInteger(R("masterUserBlock"))
            .ReserveID = Common.ConvertInteger(R("reserveID"))
            .HistoryDays = Common.ConvertInteger(R("HistoryDays"))
            .KYCApproved = If(Common.ConvertDate(R("kycApprove")) > DateTime.MinValue, True, False)
            .KYCid = Common.ConvertInteger(R("kycID"))
            .kycBlockLevel = Common.ConvertInteger(R("kycBlockLevel"))
            .kycBlockReason = R("kycBlockReason").ToString
            .KYCMasterUserBlock = Common.ConvertInteger(R("KYCMasterUserBlock"))
            .TierID = Common.ConvertInteger(R("tierID"))
            .ConfirmPaymentSMS = Common.ConvertBoolean(R("confirmPaymentSMS"))
            .SigninAlertSMS = Common.ConvertBoolean(R("signinAlertSMS"))
            .BackupWalletETH = R("backupWalletETH").ToString
            .BackupWalletBTC = R("backupWalletBTC").ToString
            .MaxEthGasPrice = Common.ConvertDecimal(R("maxEthGasPrice"))
            .allowSystemExchange = Common.ConvertBoolean(R("allowSystemExchange"))
            .allowGasReplenish = Common.ConvertBoolean(R("allowGasReplenish"))
            .allowHotWallet = Common.ConvertBoolean(R("allowHotWallet"))
            .allowLevel2 = Common.ConvertBoolean(R("allowReserve"))
            .notificationChatID = R("notificationChatID").ToString
            .DefaultLanguage = If(R("language").ToString = "", "en", R("language").ToString)
            .BusinessAccountType = Common.ConvertInteger(R("businessAccountType"))
            .MerchantApiKey = Common.ConvertString(R("MerchantApiKey"))
            .MerchantApiSecret = Common.ConvertString(R("MerchantApiSecret"))
            .RunBatch = Common.ConvertBoolean(R("runBatch"))
            .IncomingGasWallet = R("incomingGasWallet").ToString
            .IncomingGasWalletPrivateKeyID = R("incomingGasWalletPKID").ToString
            .GasWallet = R("gasWallet").ToString
            .GasWalletPrivateKeyID = R("gasWalletPrivateKeyID").ToString
            .ExchangeProviderAppID = Common.ConvertInteger(R("exchangeProviderAppID"))


            If R.Table.Columns.Contains("PreferedCustomer") Then
                .PreferedCustomer = Common.ConvertBoolean(R.Item("PreferedCustomer"))
                .Permission = New UserPermission With {
                    .AllowInvoices = Common.ConvertBoolean(R.Item("AllowInvoices")),
                    .AllowProfiles = Common.ConvertBoolean(R.Item("AllowProfiles")),
                    .AllowRecipient = Common.ConvertBoolean(R.Item("allowRecipient")),
                    .AllowTransfer = Common.ConvertBoolean(R.Item("AllowTransfer")),
                    .AllowInternalInvoices = Common.ConvertBoolean(R.Item("allowInternalInvoices")),
                    .AllowUsers = Common.ConvertBoolean(R.Item("allowUsers")),
                    .AllowDepositSchedule = Common.ConvertBoolean(R.Item("allowDepositSchedule")),
                    .AllowNftAssets = Common.ConvertBoolean(R.Item("allowNftAssets")),
                    .AllowNftAssetsEdit = Common.ConvertBoolean(R.Item("allowNftAssetsEdit")),
                    .AllowReportPL = Common.ConvertBoolean(R.Item("allowReportPL")),
                    .AllowReportTransactions = Common.ConvertBoolean(R.Item("allowReportTransactions")),
                    .AllowMasterKYC = Common.ConvertBoolean(R.Item("AllowMasterKYC")),
                    .AllowMasterUsers = Common.ConvertBoolean(R.Item("AllowMasterUsers")),
                    .AllowMasterTransactions = Common.ConvertBoolean(R.Item("AllowMasterTransactions")),
                    .AllowAccounts = Common.ConvertBoolean(R.Item("AllowAccounts")),
                    .AllowTransferRules = Common.ConvertBoolean(R.Item("allowTransferRules"))
                }
            End If

            If coinsRows IsNot Nothing Then
                PopulateCoins(coinsRows)
            End If

            If accountRows IsNot Nothing Then
                PopulateAccounts(accountRows)
            End If

            'If invoiceWalletRows IsNot Nothing Then
            '    Me.InvoiceForwardWallets = invoiceWalletRows.Select(Function(x)
            '                                                            Return New InvoicePaymentMethod With {
            '                                                                .coinCode = x("coinCode").ToString,
            '                                                                .customerID = x("customerID"),
            '                                                                .invoiceID = x("invoiceID"),
            '                                                                .network = x("network").ToString,
            '                                                                .walletAddress = x("walletAddress").ToString,
            '                                                                .secretKeyID = x("secretKeyID").ToString,
            '                                                                .toAccountID = x("toAccountID"),
            '                                                                .toWallet = x("toWallet").ToString,
            '                                                                .toCoinCode = x("toCoinCode").ToString,
            '                                                                .toNetwork = x("toNetwork").ToString
            '                                                            }
            '                                                        End Function).ToList
            'End If

            .IsMasterCustomer = (Val(R("masterCustomerID").ToString) = .ID)
            '.NewProfilesCount = Common.ConvertInteger(R("newProfiles"))
            .TimeStamp = R.Item("timeStamp").ToString

        End With
    End Sub

    Public Function PopulateCoins(coinsRows As DataRow())
        Dim allowBB As Boolean = coinsRows.FirstOrDefault(Function(x) x("bbCoinCode").ToString <> "") IsNot Nothing

        For Each rr As DataRow In coinsRows
            Me.AllCoins.Add(New KeyValuePair(Of String, GlobalStaffingCrypto.CryptoCoin)(rr("coinCode").ToString & "-" & rr("network").ToString,
            New GlobalStaffingCrypto.CryptoCoin With {
                        .CoinCode = rr("coinCode").ToString.ToUpper,
                        .Decimals = Val(rr("decimals").ToString),
                        .ContractAddress = rr("contractAddress").ToString,
                        .bbCoinCode = If(allowBB, GlobalStaffing.Common.ConvertString(rr("bbCoinCode")), ""),
                        .bbContractAddress = If(allowBB, GlobalStaffing.Common.ConvertString(rr("bbContractAddress")), ""),
                        .isBBNetwork = rr("coinCode").ToString().ToLower().StartsWith("bb"),
                        .Network = rr("network").ToString,
                        .isCredit = GlobalStaffing.Common.ConvertBoolean(rr("isCredit")),
                        .isColdStorage = GlobalStaffing.Common.ConvertBoolean(rr("coldStorage")),
                        .walletSupport = (rr("bbContractAddress").ToString <> "" OrElse .isColdStorage)
            }))
        Next
        Return True
    End Function
    Public Function PopulateAccounts(accountRows As DataRow())
        Me.Accounts = New List(Of Account)
        For Each rr As DataRow In accountRows

            If rr("typeid") = eAccountType.InterestWalet Then
                'hide reward accounts from user
                Continue For
            ElseIf rr("bbWallet").ToString <> "" AndAlso Me.allowLevel2 = False AndAlso Common.ConvertInteger(rr("lockedType")) <> eAppLockType.NftStorage Then
                'hide primary bbWallet if L2 not allowed
                Continue For
            ElseIf Me.allowHotWallet = False AndAlso rr("coldStorageID").ToString = "" Then
                'hide hot wallets if its not allowed
                Continue For
            End If

            Dim address As String
            If rr("Address").ToString = "" AndAlso Val(rr("plaidID").ToString) > 0 Then
                address = "plaid" & Val(rr("plaidID").ToString)
            ElseIf Val(rr("exchangeID").ToString) > 0 Then 'andalso rr("Address").ToString = ""
                address = "exchange" & Val(rr("appID").ToString)
            Else
                address = rr("Address").ToString
            End If
            Dim a = New Account With {
                .Type = rr("Typeid"),
                .ID = rr("id"),
                .Address = address,
                .PrivateKeyID = rr("privateKeyID").ToString,
                .BBSecretKeyID = rr("bbSecretKeyID").ToString,
                .InvestAPR = Val(rr("investAPR").ToString),
                .InvestType = Val(rr("InvestTypeID").ToString),
                .Name = rr("name").ToString,
                .AutoInvest = Common.ConvertBoolean(rr("autoInvest")),
                .AppID = Val(rr("appID").ToString),
                .GroupID = Val(rr("appGroupID").ToString),
                .PlaidID = Val(rr("plaidID").ToString),
                .Favorite = Common.ConvertBoolean(rr("favorite")),
                .CheckBalance = Common.ConvertBoolean(rr("checkBalance")),
                .BalanceLastCheckDt = Common.ConvertDate(rr("balanceLastCheckDt")),
                .BalanceLastError = rr("balanceLastError").ToString,
                .DisplayOrder = Common.ConvertInteger(rr("displayOrder")),
                .bbWallet = rr("bbWallet").ToString,
                .secretKeyExposed = Common.ConvertDate(rr("secretKeyExposedDate")) > #1/1/2000#,
                .lockType = Common.ConvertInteger(rr("lockedType")),
                .nftStorage = (Val(rr("lockedType").ToString) = eAppLockType.NftStorage),
                .subAccount = (Val(rr("lockedType").ToString) = eAppLockType.SubApp),
                .isCreditAccount = Common.ConvertBoolean(rr("isCredit")),
                .isColdStorage = rr("coldStorageID").ToString <> "",
                .Provider = Common.ConvertInteger(rr("providerId")),
                .coinAmount1day = Common.ConvertDecimal(rr("coinAmount1day")),
                .fiatAmount1day = Common.ConvertDecimal(rr("fiatAmount1day")),
                .startAmountFiat1day = Common.ConvertDecimal(rr("startAmountFiat1day")),
                .startAmountCoin1day = Common.ConvertDecimal(rr("startAmountCoin1day")),
                .endAmountFiat1day = Common.ConvertDecimal(rr("endAmountFiat1day")),
                .endAmountCoin1day = Common.ConvertDecimal(rr("endAmountCoin1day")),
                .coinAmount1month = Common.ConvertDecimal(rr("coinAmount1month")),
                .fiatAmount1month = Common.ConvertDecimal(rr("fiatAmount1month")),
                .startAmountFiat1month = Common.ConvertDecimal(rr("startAmountFiat1month")),
                .startAmountCoin1month = Common.ConvertDecimal(rr("startAmountCoin1month")),
                .endAmountFiat1month = Common.ConvertDecimal(rr("endAmountFiat1month")),
                .endAmountCoin1month = Common.ConvertDecimal(rr("endAmountCoin1month")),
                .lastTransactionDate = Common.ConvertDate(rr("lastTransDt"))
             }
            If a.BalanceLastError.StartsWith("Balance out of sync") AndAlso Math.Abs(Val(Split(a.BalanceLastError, "Difference:")(1).Trim)) < 2 Then
                a.BalanceLastError = ""
            End If
            If rr("coinCode").ToString <> "" Then
                Dim code As String
                If rr("coinCode").ToString.ToUpper = "USD" Then
                    code = "USDC" & "-" & rr("network").ToString.ToUpper
                ElseIf Common.ConvertInteger(rr("exchangeID")) = ExchangeService.Exchange.SendWyre AndAlso rr("coinCode").ToString.Length > 6 Then 'wyre mapped to specific bank
                    code = "USDC" & "-" & rr("network").ToString.ToUpper
                Else
                    code = rr("coinCode").ToString.ToUpper & "-" & rr("network").ToString.ToUpper
                End If

                a.Coins = AllCoins.Where(Function(x) x.Key = code).Select(Function(x) New AccountCoin(x.Value)).ToList
            Else
                a.Coins = New List(Of AccountCoin)
            End If

            Me.Accounts.Add(a)
        Next
        Me.Accounts.Sort()

        For Each A In Accounts.Where(Function(x) x.subAccount)
            A.parentAccountID = Val(Accounts.FirstOrDefault(Function(x) x.bbWallet.ToLower = A.bbWallet.ToLower AndAlso x.ID <> A.ID AndAlso x.CoinCode = "")?.ID)
        Next

        'link all nft deposit wallets together. nonBB route will treat deposit wallets as storage wallets
        Dim parent = Accounts.FirstOrDefault(Function(x) x.lockType = eAppLockType.NftStorage)
        If parent IsNot Nothing Then
            parent.bbWallet = ""
            parent.BBSecretKeyID = ""

            Accounts.Where(Function(x) x.lockType = eAppLockType.NftDeposit).ForEach(Sub(x)
                                                                                         x.parentAccountID = parent.ID
                                                                                         x.nftStorage = True
                                                                                         x.subAccount = True
                                                                                     End Sub)
        End If

        Return True
    End Function
    Public Sub GroupAccounts()
        Dim nft = Accounts.FirstOrDefault(Function(x) x.Type = eAccountType.StorageWallet AndAlso x.nftStorage AndAlso (x.subAccounts Is Nothing OrElse x.subAccounts.Count = 0))

        If nft IsNot Nothing Then
            Dim list = Accounts.Where(Function(x) x.subAccount AndAlso x.parentAccountID = nft.ID).ToList
            nft.subAccounts = list
            Accounts.RemoveAll(Function(x) list.Contains(x))
        End If

        'group similar coins
        Dim removeSubjects As New List(Of Account)
        'Dim groups = Accounts.Where(Function(x) If(x.IsBB, x.bbWallet, x.Address) <> "").GroupBy(Function(k) New With {Key .bankID = If(k.IsBB, k.bbWallet, k.Address)})
        Dim groups = Accounts.Where(Function(x) x.bbWallet <> "").GroupBy(Function(k) New With {Key .bankID = k.bbWallet}).ToList

        For Each g In groups.Where(Function(x) x.Count > 1)

            Dim subjects = g.ToArray.OrderBy(Function(x) x.ID).ToList
            Dim source = subjects.First
            Dim newGroupAccount = source.Clone(True)
            newGroupAccount.Coins.Clear()
            newGroupAccount.subAccounts = New List(Of Account)
            newGroupAccount.multiCoin = True
            Accounts.Insert(Accounts.IndexOf(source), newGroupAccount)
            For Each a In subjects
                a.subAccount = True
                newGroupAccount.subAccounts.Add(a)
                newGroupAccount.Coins.AddRange(a.Coins)
                removeSubjects.Add(a)
            Next
        Next
        If removeSubjects.Count > 0 Then
            Accounts.RemoveAll(Function(x) removeSubjects.Contains(x))
        End If
    End Sub

    Public ReadOnly Property IsAgreementNeeded As Boolean
        Get
            Return Not String.IsNullOrEmpty(TempWallet) ' (SignerName <> "" OrElse SignerEmail <> "")
        End Get
    End Property

    Public ReadOnly Property EntryWallet As Account
        Get
            If Me.allowLevel2 = False Then 'entry bbWallet not allowed 
                Return New Account
            Else
                Return Accounts.FirstOrDefault(Function(x) x.Type = 1)
            End If
        End Get
    End Property

    Public ReadOnly Property AccountingProxyPrivate(Optional LoadDefault As Boolean = False) As String
        Get
            Return SessionBasket.GetProxy(Me.ID, AccountingProxyPrivateID, LoadDefault)
        End Get
    End Property
    Public ReadOnly Property AccountingProxyPublic(Optional LoadDefault As Boolean = False) As String
        Get
            Return SessionBasket.GetProxy(Me.ID, AccountingProxyPublicID, LoadDefault)
        End Get
    End Property

    Public ReadOnly Property Coin As CryptoCoin
        Get
            Dim A = Accounts.FirstOrDefault(Function(x) x.Type = eAccountType.IncomeWallet)
            Return AllCoins.Select(Function(x) x.Value).ToList.FindCoin(A.Coins(0).coinCode, A.Coins(0).network)
        End Get
    End Property

    Public ReadOnly Property Coin(CoinCode As String, Network As String) As CryptoCoin
        Get
            Return AllCoins.Select(Function(x) x.Value).ToList.FindCoin(CoinCode, Network)
        End Get
    End Property
    Public ReadOnly Property Coin(CoinCode As String, Network As String, NetworkOptinoal As Boolean) As CryptoCoin
        Get
            If Not NetworkOptinoal Then
                Return Coin(CoinCode, Network)
            Else
                Dim output = Coin(CoinCode, Network)
                If output Is Nothing Then
                    output = AllCoins.Select(Function(x) x.Value).ToList.FindCoin(CoinCode).Clone
                    output.Network = Network
                End If
                Return output
            End If
        End Get
    End Property

    Public ReadOnly Property PublicCoins As List(Of CryptoCoin)
        Get
            Return AllCoins.Where(Function(x) (x.Value.isBBNetwork = False OrElse x.Value.isCredit) AndAlso Not x.Value.isWyreBlockchain()).Select(Function(x) x.Value).ToList
        End Get
    End Property
    Public ReadOnly Property bbCoin(coinCode As String) As CryptoCoin
        Get
            Dim bbCoinCode As String = AllCoins.FirstOrDefault(Function(x) x.Key.ToLower = coinCode.ToLower).Value.bbCoinCode
            Return AllCoins.Select(Function(x) x.Value).ToList.FindCoin(bbCoinCode, "BB")
        End Get
    End Property


    Public Enum eFee As Integer
        None = 0
        Wallet = 1
        Exchange = 2
        Anonymous = 3
        Card = 4
        WithdrawCoinbase = 5
        WithdrawSendWyreUSD = 6
        WithdrawSyndWyreOTH = 7
        WalletBB = 8
    End Enum

    Public Enum eActiveStatus As Integer
        None = 0
        Active = 1
        Locked = 2
        ViewOnly = 3
    End Enum

    Public Function TotalFee(Fee As eFee, OriginalFeeTotalAmount As Decimal, Gloss As Decimal) As FeeAmount
        Dim FeeTotalAmount = Math.Max(0, OriginalFeeTotalAmount)

        Dim output As New FeeAmount
        Dim x As Decimal
        Select Case Fee
            Case eFee.Anonymous
                Select Case feeAnonymousType
                    Case eFeeType.CostBased
                        x = Math.Floor(FeeTotalAmount * feeAnonymous / 100)
                    Case eFeeType.Flat
                        x = feeAnonymous
                    Case eFeeType.GlossBased
                        x = Math.Ceiling(Gloss * feeAnonymous) / 100 - FeeTotalAmount
                    Case eFeeType.Free
                        x = -FeeTotalAmount
                End Select
                If feeAnonymousType > eFeeType.Free AndAlso feeAnonymousMin > x Then x = feeAnonymousMin
                If feeAnonymousType > eFeeType.Free AndAlso feeAnonymousMax > 0 AndAlso feeAnonymousMax < x Then x = feeAnonymousMax
                output.Type = feeAnonymousType
            Case eFee.Exchange
                Select Case feeExchangeType
                    Case eFeeType.CostBased
                        x = Math.Floor(FeeTotalAmount * feeExchange / 100)
                    Case eFeeType.Flat
                        x = feeExchange
                    Case eFeeType.GlossBased
                        x = Math.Ceiling(Gloss * feeExchange) / 100 - FeeTotalAmount
                    Case eFeeType.Free
                        x = -FeeTotalAmount
                End Select
                If feeExchangeType > eFeeType.Free AndAlso feeExchangeMin > x Then x = feeExchangeMin
                If feeExchangeType > eFeeType.Free AndAlso feeExchangeMax > 0 AndAlso feeExchangeMax < x Then x = feeExchangeMax
                output.Type = feeExchangeType
            Case eFee.Wallet, eFee.WalletBB
                Select Case feeWalletType
                    Case eFeeType.CostBased
                        x = Math.Floor(FeeTotalAmount * feeWallet) / 100
                    Case eFeeType.Flat
                        x = feeWallet
                    Case eFeeType.GlossBased
                        x = Math.Ceiling(Gloss * feeWallet) / 100 - FeeTotalAmount
                    Case eFeeType.Free
                        x = -FeeTotalAmount
                End Select
                If feeWalletType > eFeeType.Free AndAlso feeWalletMin > x Then x = feeWalletMin
                If feeWalletType > eFeeType.Free AndAlso feeWalletMax > 0 AndAlso feeWalletMax < x Then x = feeWalletMax
                output.Type = feeWalletType
            Case eFee.Card
                Select Case feeCardType
                    Case eFeeType.CostBased
                        x = Math.Floor(FeeTotalAmount * feeCard / 100)
                    Case eFeeType.Flat
                        x = feeCard
                    Case eFeeType.GlossBased
                        x = Math.Ceiling(Gloss * feeCard) / 100 - FeeTotalAmount
                    Case eFeeType.Free
                        x = -FeeTotalAmount
                End Select
                output.Type = feeCardType
            Case eFee.WithdrawCoinbase
                Select Case feeWithdrawCBType
                    Case eFeeType.CostBased
                        x = Math.Floor(FeeTotalAmount * feeWithdrawCB / 100)
                    Case eFeeType.Flat
                        x = FeeTotalAmount
                    Case eFeeType.GlossBased
                        x = Math.Ceiling(Gloss * feeWithdrawCB) / 100 - FeeTotalAmount
                    Case eFeeType.Free
                        x = -FeeTotalAmount
                End Select
                If feeWithdrawCBType > eFeeType.Free AndAlso feeWithdrawCBMin > x Then x = feeWithdrawCBMin
                If feeWithdrawCBType > eFeeType.Free AndAlso feeWithdrawCBMax > 0 AndAlso feeWithdrawCBMax < x Then x = feeWithdrawCBMax
                output.Type = feeWithdrawCBType
            Case eFee.WithdrawSendWyreUSD
                Select Case feeWithdrawSWusdcType
                    Case eFeeType.CostBased
                        x = Math.Floor(FeeTotalAmount * feeWithdrawSWusdc / 100)
                    Case eFeeType.Flat
                        x = FeeTotalAmount
                    Case eFeeType.GlossBased
                        x = Math.Ceiling(Gloss * feeWithdrawSWusdc) / 100 - FeeTotalAmount
                    Case eFeeType.Free
                        x = -FeeTotalAmount
                End Select
                If feeWithdrawSWusdcType > eFeeType.Free AndAlso feeWithdrawSWusdcMin > x Then x = feeWithdrawSWusdcMin
                If feeWithdrawSWusdcType > eFeeType.Free AndAlso feeWithdrawSWusdcMax > 0 AndAlso feeWithdrawSWusdcMax < x Then x = feeWithdrawSWusdcMax
                output.Type = feeWithdrawSWusdcType
            Case eFee.WithdrawSyndWyreOTH
                Select Case feeWithdrawSWothType
                    Case eFeeType.CostBased
                        x = Math.Floor(FeeTotalAmount * feeWithdrawSWoth / 100)
                    Case eFeeType.Flat
                        x = FeeTotalAmount
                    Case eFeeType.GlossBased
                        x = Math.Ceiling(Gloss * feeWithdrawSWoth) / 100 - FeeTotalAmount
                    Case eFeeType.Free
                        x = -FeeTotalAmount
                End Select
                If feeWithdrawSWothType > eFeeType.Free AndAlso feeWithdrawSWothMin > x Then x = feeWithdrawSWothMin
                If feeWithdrawSWothType > eFeeType.Free AndAlso feeWithdrawSWothMax > 0 AndAlso feeWithdrawSWothMax < x Then x = feeWithdrawSWothMax
                output.Type = feeWithdrawSWothType
        End Select

        output.Amount = OriginalFeeTotalAmount + x

        'If output.Amount > 0 AndAlso output.Type <> eFeeType.GlossBased AndAlso output.Type <> eFeeType.Flat Then
        '    output.Amount = output.Amount * 1.15
        'End If

        output.Amount = Math.Floor(output.Amount * 100) / 100
        Return output
    End Function

    Public Function View1() As CustomerView1
        Return New CustomerView1 With {
                        .id = Me.ID,
                        .name = Me.Name,
                        .tag = Me.Tag,
                        .activeStatus = Me.ActiveStatus,
                        .fiatCode = Me.fiatCode,
                        .coinCode = Me.coinCode,
                        .company = Me.company,
                        .address1 = Me.address1,
                        .address2 = Me.address2,
                        .city = Me.city,
                        .state = Me.state,
                        .zip = Me.zip,
                        .country = Me.country,
                        .phone = Me.phone,
                        .kycBlockReason = Me.kycBlockReason,
                        .kycBlockLevel = Me.kycBlockLevel
        }
    End Function

    Public Class CustomerView1
        Public Property id As Integer
        Public Property name As String
        Public Property tag As String
        Public Property activeStatus As eActiveStatus
        Public Property fiatCode As String
        Public Property coinCode As String
        Public Property company As String
        Public Property address1 As String
        Public Property address2 As String
        Public Property city As String
        Public Property state As String
        Public Property zip As String
        Public Property country As String
        Public Property phone As String

        Public Property kycBlockReason As String
        Public Property kycBlockLevel As Integer

        Public Sub New()
        End Sub

        Public Sub New(R As DataRow)
            With Me
                .id = R.Item("id")
                .name = R.Item("name").ToString
                .tag = R.Item("tag").ToString
                .activeStatus = Val(R.Item("ActiveStatus"))
                .fiatCode = R.Item("fiatCode").ToString
                .coinCode = R.Item("coinCode").ToString
                .company = R("Company").ToString
                .address1 = R("Address1").ToString
                .address2 = R("Address2").ToString
                .city = R("City").ToString
                .state = R("State").ToString
                .zip = R("Zip").ToString
                .country = R("Country").ToString
                .phone = R("Phone").ToString
                .kycBlockLevel = Common.ConvertInteger(R("kycBlockLevel"))
                .kycBlockReason = R("kycBlockReason").ToString
            End With
        End Sub
    End Class

    Public Class CustomerView2
        Public Sub New()
        End Sub

        Public Sub New(C As Customer, UserID As Integer)
            Me.id = C.ID
            Me.name = C.Name
            Me.tag = C.Tag
            Me.allowEditTag = C.MasterUserID = UserID
            Me.link = HttpUtility.UrlEncode(Common.Encrypt(C.ID & "," & Now))
        End Sub

        Public Property id As Integer
        Public Property name As String
        Public Property tag As String
        Public Property allowEditTag As String
        Public Property link As String
    End Class

    Public Class CustomerView3
        Public Property name As String
        Public Property tag As String
        Public Property activeStatus As eActiveStatus
        'Public Property entryWallet As String
        'Public Property entryWalletPrivateKeyExists As Boolean
        Public Property serviceWallet As String
        Public Property serviceFee As Decimal
        Public Property taxFee As Decimal
        Public Property exchangeFee As Decimal
        Public Property accountingCompanyPublic As String
        Public Property accountingCompanyPrivate As String
        Public Property accountingTokenPublic As String
        Public Property accountingTokenPrivate As String
        Public Property accountingProxyPublicID As Integer
        Public Property accountingProxyPrivateID As Integer
        Public Property accountingInvoiceToAccountID As Integer
        Public Property signerName As String
        Public Property signerEmail As String
        Public Property company As String
        Public Property address1 As String
        Public Property address2 As String
        Public Property city As String
        Public Property state As String
        Public Property zip As String
        Public Property country As String
        Public Property phone As String
        Public Property tempWallet As String
        Public Property tempWalletPrivateKeyExists As Boolean
        Public Property tempWalletAgreementHook As String
        Public Property tempWalletRightSignatureAPI As String
        Public Property refundWallet As String
        Public Property refundWalletPrivateKeyExists As Boolean
        Public Property outgoingAgreements As Boolean
        Public Property tierID As Integer
        Public Property confirmPaymentSMS As Boolean
        Public Property signinAlertSMS As Boolean
        Public Property backupWalletETH As String
        Public Property backupWalletBTC As String
        Public Property maxEthGasPrice As Decimal
        Public Property defaultLanguage As String

        Public Property historyDays As Integer

        Public Property feeServiceWallet As String
        Public Property feeWallet As Decimal
        Public Property feeWalletType As eFeeType
        Public Property feeWalletMin As Decimal
        Public Property feeWalletMax As Decimal
        Public Property feeExchange As Decimal
        Public Property feeExchangeType As eFeeType
        Public Property feeExchangeMin As Decimal
        Public Property feeExchangeMax As Decimal
        Public Property feeAnonymous As Decimal
        Public Property feeAnonymousType As eFeeType
        Public Property feeAnonymousMin As Decimal
        Public Property feeAnonymousMax As Decimal
        Public Property feeCard As Decimal
        Public Property feeCardType As eFeeType
        Public Property feeReplenishMin As Decimal
        Public Property feeReplenishAmount As Decimal
        Public Property feeWithdrawCB As Decimal
        Public Property feeWithdrawCBType As eFeeType
        Public Property feeWithdrawCBMin As Decimal
        Public Property feeWithdrawCBMax As Decimal
        Public Property feeWithdrawSWusdc As Decimal
        Public Property feeWithdrawSWusdcType As eFeeType
        Public Property feeWithdrawSWusdcMin As Decimal
        Public Property feeWithdrawSWusdcMax As Decimal
        Public Property feeWithdrawSWoth As Decimal
        Public Property feeWithdrawSWothType As eFeeType
        Public Property feeWithdrawSWothMin As Decimal
        Public Property feeWithdrawSWothMax As Decimal
        Public Property allowSystemExchange As Boolean
        Public Property allowGasReplenish As Boolean
        Public Property allowHotWallet As Boolean
        Public Property allowReserve As Boolean
        Public Property notificationChatID As String
        Public Property exchangeProviderAppID As Integer

        'Public Property tempWalletPrivateKey As String 'writeonly
        'Public Property refundWalletPrivateKey As String 'writeonly
        'Public Property entryWalletPrivateKey As String 'writeonly

        Public Sub New()
        End Sub

        Public Sub New(C As Customer)
            Me.name = C.Name
            Me.tag = C.Tag
            Me.activeStatus = C.ActiveStatus
            'Me.entryWallet = C.EntryWallet.Address
            'Me.entryWalletPrivateKeyExists = (C.EntryWallet.PrivateKeyID <> "")
            'Me.serviceWallet = C.ServiceWallet
            Me.serviceFee = C.ServiceFee
            Me.taxFee = C.TaxFee
            Me.exchangeFee = C.ExchangeFee
            Me.accountingCompanyPublic = C.AccountingCompanyPublic
            Me.accountingCompanyPrivate = C.AccountingCompanyPrivate
            Me.accountingTokenPublic = C.AccountingTokenPublic
            Me.accountingTokenPrivate = C.AccountingTokenPrivate
            Me.accountingProxyPublicID = C.AccountingProxyPublicID
            Me.accountingProxyPrivateID = C.AccountingProxyPrivateID
            Me.accountingInvoiceToAccountID = C.AccountingInvoiceToAccountID
            Me.signerName = C.SignerName
            Me.signerEmail = C.SignerEmail
            Me.company = C.company
            Me.address1 = C.address1
            Me.address2 = C.address2
            Me.city = C.city
            Me.state = C.state
            Me.zip = C.zip
            Me.country = C.country
            Me.phone = C.phone
            Me.tempWallet = C.TempWallet
            Me.tempWalletPrivateKeyExists = (C.TempWalletPrivateKeyID <> "")
            Me.tempWalletAgreementHook = C.TempWalletAgreementHook
            Me.tempWalletRightSignatureAPI = C.TempWalletRightSignatureAPI
            Me.refundWallet = C.RefundWallet
            Me.refundWalletPrivateKeyExists = (C.RefundWalletPrivateKeyID <> "")
            Me.outgoingAgreements = C.OutgoingAgreements
            Me.tierID = C.TierID
            Me.confirmPaymentSMS = C.ConfirmPaymentSMS
            Me.signinAlertSMS = C.SigninAlertSMS
            Me.backupWalletETH = C.BackupWalletETH
            Me.backupWalletBTC = C.BackupWalletBTC
            Me.maxEthGasPrice = C.MaxEthGasPrice
            Me.defaultLanguage = C.DefaultLanguage

            Me.historyDays = C.HistoryDays

            'Me.feeServiceWallet = C.FeeServiceWallet
            Me.feeWallet = C.feeWallet
            Me.feeWalletType = C.feeWalletType
            Me.feeWalletMin = C.feeWalletMin
            Me.feeWalletMax = C.feeWalletMax
            Me.feeExchange = C.feeExchange
            Me.feeExchangeType = C.feeExchangeType
            Me.feeExchangeMin = C.feeExchangeMin
            Me.feeExchangeMax = C.feeExchangeMax
            Me.feeAnonymous = C.feeAnonymous
            Me.feeAnonymousType = C.feeAnonymousType
            Me.feeAnonymousMin = C.feeAnonymousMin
            Me.feeAnonymousMax = C.feeAnonymousMax
            Me.feeCard = C.feeCard
            Me.feeCardType = C.feeCardType
            Me.feeReplenishMin = C.feeReplenishMin
            Me.feeReplenishAmount = C.feeReplenishAmount
            Me.feeWithdrawCB = C.feeWithdrawCB
            Me.feeWithdrawCBType = C.feeWithdrawCBType
            Me.feeWithdrawCBMin = C.feeWithdrawCBMin
            Me.feeWithdrawCBMax = C.feeWithdrawCBMax
            Me.feeWithdrawSWusdc = C.feeWithdrawSWusdc
            Me.feeWithdrawSWusdcType = C.feeWithdrawSWusdcType
            Me.feeWithdrawSWusdcMin = C.feeWithdrawSWusdcMin
            Me.feeWithdrawSWusdcMax = C.feeWithdrawSWusdcMax
            Me.feeWithdrawSWoth = C.feeWithdrawSWoth
            Me.feeWithdrawSWothType = C.feeWithdrawSWothType
            Me.feeWithdrawSWothMin = C.feeWithdrawSWothMin
            Me.feeWithdrawSWothMax = C.feeWithdrawSWothMax
            Me.allowSystemExchange = C.allowSystemExchange
            Me.allowGasReplenish = C.allowGasReplenish
            Me.allowHotWallet = C.allowHotWallet
            Me.allowReserve = C.allowLevel2
            Me.notificationChatID = C.notificationChatID
            Me.exchangeProviderAppID = C.ExchangeProviderAppID
        End Sub
    End Class
End Class
