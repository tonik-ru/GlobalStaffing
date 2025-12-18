Imports System.Runtime.CompilerServices
Imports GlobalStaffing.App

<Serializable()>
Public Class Account
    Implements IComparable(Of Account)
    Implements ICloneable

    Public Sub New()
        Coins = New List(Of AccountCoin)
    End Sub

    Public Property ID As Integer
    Public Property Name As String
    Public Property Address As String
    Public Property PrivateKeyID As String
    Public Property BBSecretKeyID As String
    Public Property Coins As List(Of AccountCoin)
    'Public Property CoinCode As String
    'Public Property Network As String
    Public Property Type As eAccountType
    Public Property InvestType As eInvestAccountType
    Public Property lockType As eAppLockType
    Public Property InvestAPR As Decimal
    Public Property AutoInvest As Boolean
    Public Property AppID As Integer
    Public Property GroupID As Integer
    Public Property PlaidID As Integer
    Public Property Favorite As Boolean
    Public Property CheckBalance As Boolean
    Public Property BalanceLastCheckDt As DateTime
    Public Property BalanceLastError As String
    Public Property DisplayOrder As Integer
    Public Property bbWallet As String
    'Public Property bbCoinCode As String
    Public Property secretKeyExposed As Boolean

    Public Property nftStorage As Boolean
    Public Property subAccount As Boolean
    Public Property parentAccountID As Integer
    Public Property multiCoin As Boolean
    Public Property subAccounts As New List(Of Account)
    Public Property isCreditAccount As Boolean
    Public Property isColdStorage As Boolean
    Public Property Provider As eNetworkProvider
    Public Property coinAmount1day As Decimal
    Public Property coinAmount1month As Decimal
    Public Property fiatAmount1day As Decimal
    Public Property fiatAmount1month As Decimal
    Public Property startAmountFiat1day As Decimal
    Public Property startAmountFiat1month As Decimal
    Public Property startAmountCoin1day As Decimal
    Public Property startAmountCoin1month As Decimal
    Public Property endAmountFiat1day As Decimal
    Public Property endAmountFiat1month As Decimal
    Public Property endAmountCoin1day As Decimal
    Public Property endAmountCoin1month As Decimal
    Public Property lastTransactionDate As DateTime


    Public Function CoinCodeDisplayname() As String
        If Type = eAccountType.Exchange Then
            Return ""
        ElseIf Coins.Count > 0 Then
            Return Coins(0).displayName
        ElseIf subAccounts?.Count > 0 Then
            Return subAccounts(0).Coins(0).displayName
        Else
            Return ""
        End If
    End Function
    Public Function CoinCode() As String
        If Type = eAccountType.Exchange Then
            Return ""
        ElseIf Coins.Count > 0 Then
            Return Coins(0).coinCode
        ElseIf subAccounts?.Count > 0 Then
            Return subAccounts(0).Coins(0).coinCode
        Else
            Return ""
        End If
    End Function
    Public Function Network() As String
        If Type = eAccountType.Exchange Then
            Return ""
        ElseIf Coins.Count > 0 Then
            Return Coins(0).network
        ElseIf subAccounts?.Count > 0 Then
            Return subAccounts(0).Coins(0).network
        Else
            Return ""
        End If
    End Function
    Public Function bbCoinCode() As String
        If Type = eAccountType.Exchange Then
            Return ""
        ElseIf Coins.Count > 0 Then
            Return Coins(0).bbCoinCode
        ElseIf subAccounts?.Count > 0 Then
            Return subAccounts(0).Coins(0).bbCoinCode
        Else
            Return ""
        End If
    End Function

    Public ReadOnly Property TypeName As String
        Get
            Select Case Type
                Case 1 : Return "Primary Wallet"
                Case 2 : Return "Wallet"
                Case 3 : Return "Rewards Wallet"
                Case 4 : Return "Bank Connector"
                Case 5 : Return "API Connector"
                Case 6 : Return "Debit Card"
                Case Else : Return "Unknown"
            End Select
        End Get
    End Property
    Public ReadOnly Property DisplayAddress
        Get
            If Coins.Exists(Function(x) x.coinCode = "KDA") AndAlso InStr(10, Address, ":") > 0 Then
                Return Left(Address, InStr(10, Address, ":") - 1)
            Else
                Return Address
            End If
        End Get
    End Property

    Public ReadOnly Property DisplayName As String
        Get
            If Type = eAccountType.InterestWalet OrElse lockType = eAppLockType.NftStorage Then
                Return Name
            ElseIf Type = eAccountType.Bank OrElse Type = eAccountType.Exchange OrElse Address = "" Then
                If Name <> "" Then
                    Return Name
                Else
                    Return TypeName
                End If
            Else
                If Name <> "" Then
                    'If subAccount Then
                    '    Return Name & " " & CoinCodeDisplayname() & " (" & Right(Address, 4) & ")"
                    'Else
                    Return Name & " (" & Right(DisplayAddress, 4) & ")"
                    'End If
                Else
                    'If subAccount Then
                    '    Return TypeName & " " & CoinCodeDisplayname() & " (" & Right(Address, 4) & ")"
                    'Else
                    Return TypeName & " (" & Right(DisplayAddress, 4) & ")"
                    'End If
                End If
            End If
        End Get
    End Property
    Public ReadOnly Property DisplayNameShort As String
        Get
            If lockType = eAppLockType.NftStorage Then
                Return Name
            End If

            Dim WalletName As String
            Dim detail = " " & CoinCodeDisplayname() & " (" & Right(DisplayAddress, 4) & ")"

            If Type = eAccountType.InterestWalet Then
                WalletName = Name
            ElseIf Type = eAccountType.Bank OrElse Type = eAccountType.Exchange OrElse Address = "" Then
                If Name <> "" Then
                    WalletName = Name
                Else
                    WalletName = TypeName
                End If
            Else
                If Name <> "" Then
                    WalletName = Name
                Else
                    WalletName = TypeName
                End If
            End If

            Dim allowedLength = 40 - Len(detail)

            If WalletName.Length > allowedLength Then
                Dim WalletNum = Regex.Match(DisplayName, "(\([^)]*\))[^(]*$")
                WalletName = DisplayName.Substring(0, allowedLength - 4 - WalletNum.Length) & "... " & WalletNum.Value

                Return WalletName
            Else
                Return WalletName & detail
            End If
        End Get
    End Property
    Public ReadOnly Property DisplayNameDashboard As String
        Get
            If lockType = eAppLockType.NftStorage Then
                Return Name
            ElseIf subAccount AndAlso parentAccountID > 0 AndAlso bbWallet <> "" Then 'nft bb route
                Return Coins(0).coinCodeDisplayName
            ElseIf subAccount AndAlso parentAccountID > 0 Then 'nft nonBB route
                Return DisplayNameShort
            ElseIf subAccount AndAlso Not isCreditAccount Then 'multi-coin
                Return Coins(0).coinCodeDisplayName & " (" & Right(DisplayAddress, 4) & ")"
            ElseIf isCreditAccount Then
                Return Coins(0).displayName
            Else
                Return DisplayName
            End If
        End Get
    End Property

    'Public ReadOnly Property BlockchainURL(Type As eBlockChain, Balance As Decimal) As String
    '    Get
    '        If Me.Type <> eAccountType.InterestWalet AndAlso Me.InvestType <> eInvestAccountType.SendWyre Then
    '            If Me.CoinCode.StartsWith("BB") Then
    '                If Type = eBlockChain.Internal OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode() <> "") Then
    '                    Return "http://144.168.49.239:4000/address/" & Me.Address & If(Balance > 0, "/token-transfers", "/transactions")
    '                End If
    '            ElseIf Me.CoinCode = "BTC" Then
    '                If (Type = eBlockChain.External AndAlso Me.Address <> Me.bbWallet) OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode() = "") Then
    '                    Return "https://www.blockchain.com/btc/address/" & Me.Address
    '                ElseIf Type = eBlockChain.Internal OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode() <> "") Then
    '                    Return "http://144.168.49.239:4000/address/" & Me.bbWallet & If(Balance > 0, "/token-transfers", "/transactions")
    '                End If
    '            ElseIf Me.Network = "TRX" Then
    '                If (Type = eBlockChain.External AndAlso Me.Address <> Me.bbWallet) OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode() = "") Then
    '                    Return "https://tronscan.org/#/address/" & Me.Address
    '                ElseIf Type = eBlockChain.Internal OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode() <> "") Then
    '                    Return "http://144.168.49.239:4000/address/" & Me.bbWallet & If(Balance > 0, "/token-transfers", "/transactions")
    '                End If
    '            Else
    '                If Type = eBlockChain.External OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode() = "") Then
    '                    Return "https://etherscan.io/address/" & Me.Address
    '                ElseIf Type = eBlockChain.Internal OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode() <> "") Then
    '                    Return "http://144.168.49.239:4000/address/" & Me.bbWallet & If(Balance > 0, "/token-transfers", "/transactions")
    '                End If
    '            End If
    '        End If

    '        Return ""
    '    End Get
    'End Property

    Public Overrides Function ToString() As String
        Return Address
    End Function

    Public Function CompareTo(other As Account) As Integer Implements IComparable(Of Account).CompareTo
        If Me.DisplayOrder > 0 AndAlso Me.DisplayOrder < other.DisplayOrder Then
            Return -1
        ElseIf other.DisplayOrder > 0 AndAlso Me.DisplayOrder > other.DisplayOrder Then
            Return 1
        ElseIf Me.Type = eAccountType.IncomeWallet AndAlso other.Type <> eAccountType.IncomeWallet Then
            Return -1
        ElseIf Me.Type <> eAccountType.IncomeWallet AndAlso other.Type = eAccountType.IncomeWallet Then
            Return 1
        ElseIf Me.Type = eAccountType.InterestWalet AndAlso other.Type <> eAccountType.InterestWalet Then
            Return -1
        ElseIf Me.Type <> eAccountType.InterestWalet AndAlso other.Type = eAccountType.InterestWalet Then
            Return 1
        Else
            Return String.Compare(Me.DisplayName, other.DisplayName)
        End If
    End Function

    Public ReadOnly Property IsTransferAllowed As Boolean
        Get
            Select Case Type
                Case eAccountType.Exchange
                    Return (AppID > 0)
                Case eAccountType.IncomeWallet, eAccountType.InterestWalet
                    Return True
                Case eAccountType.StorageWallet
                    Return (PrivateKeyID <> "" OrElse BBSecretKeyID <> "" OrElse Provider = eNetworkProvider.Wyre) AndAlso Not isCreditAccount
                Case Else
                    Return False
            End Select
        End Get
    End Property
    Public ReadOnly Property IsPaymentAllowed As Boolean
        Get
            If Type = eAccountType.InterestWalet Then
                Return False
            ElseIf CoinCode() = "" Then
                Return False
            Else
                Return IsTransferAllowed
            End If
        End Get
    End Property

    Public ReadOnly Property IsBalanceAllowed As Boolean
        Get
            Select Case Type
                Case eAccountType.Bank
                    Return (PlaidID > 0)
                Case Else
                    Return True
            End Select
        End Get
    End Property

    Public ReadOnly Property IsDepositAllowed As Boolean
        Get
            Select Case Type
                Case eAccountType.IncomeWallet
                    Return True
                Case eAccountType.StorageWallet
                    Return ((PrivateKeyID <> "" OrElse Provider = eNetworkProvider.Wyre) AndAlso parentAccountID = 0 AndAlso nftStorage = False AndAlso isCreditAccount = False)
                Case Else
                    Return False
            End Select
        End Get
    End Property

    Public ReadOnly Property IsBB As Boolean
        Get
            Return Not String.IsNullOrEmpty(bbWallet) OrElse multiCoin = True
        End Get
    End Property

    Public Function PrivateKey() As String
        Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

        Return vault.GetString(0, New VaultClient.StorageKey(PrivateKeyID))
    End Function

    Public Function Clone(SkipWalletinfo As Boolean) As Account
        Dim output = CType(Me.Clone, Account)
        If SkipWalletinfo Then
            output.Address = ""
            output.PrivateKeyID = ""
            output.BBSecretKeyID = ""
            output.bbWallet = ""
        End If
        Return output
    End Function
    Public Function Clone() As Object Implements ICloneable.Clone
        Dim output As Account = Me.MemberwiseClone
        output.Coins = Me.Coins.ToList
        If Me.subAccounts IsNot Nothing Then
            output.subAccounts = Me.subAccounts.ToList
        End If
        Return output
    End Function

    Public Enum eBlockChain
        Auto = 0
        External = 1
        Internal = 2
    End Enum

    Public Class AccountCoinView
        Public Property coinCode As String
        Public Property network As String
        Public Property bbCoinCode As String

        Public Property balanceCoin As Decimal
        Public Property balanceFiat As Decimal

        Public Property investedFiat As Decimal
        Public Property investedEarnedFiat As Decimal
        Public Property investedUnpaidFiat As Decimal

        Public Property displayName As String
        Public Property coinCodeDisplay As String
    End Class
    Public Class AccountView1
        Public Property id As Integer
        Public Property name As String
        Public Property address As String
        Public Property coins As List(Of AccountCoinView)
        Public Property balanceFiat As Decimal
        Public Property type As eAccountType
        Public Property nftStore As Boolean
        Public Property subAccount As Boolean
        Public Property parentAccountID As Integer
        Public Property multiCoin As Boolean

        Public Sub New()
        End Sub
        Public Sub New(Source As Account)
            id = Source.ID
            name = Source.Name
            address = Source.Address
            coins = Source.Coins.
                        Where(Function(x) x.coinCode.ToLower.StartsWith("bb") = False OrElse x.isCredit).
                        Select(Function(x) New AccountCoinView With {.bbCoinCode = x.bbCoinCode,
                                                                    .coinCode = x.coinCode,
                                                                    .network = x.network,
                                                                    .displayName = x.displayName,
                                                                    .coinCodeDisplay = x.coinCodeDisplayName}).ToList

            type = Source.Type
            nftStore = Source.nftStorage
            subAccount = Source.subAccount
            parentAccountID = Source.parentAccountID
            multiCoin = Source.multiCoin
        End Sub
    End Class
    Public Class AccountView2
        Inherits AccountView1

        Public Property isDefault As Boolean
        Public Property displayOrder As Integer

        Public Property investedPaydate As DateTime

        Public Property nfts As List(Of AccountNFT)

        Public Sub New()
        End Sub
        Public Sub New(Source As Account, ActiveCustomer As Customer)
            MyBase.New(Source)

            isDefault = (Source.Type = eAccountType.IncomeWallet)
            displayOrder = Source.DisplayOrder

            If ActiveCustomer IsNot Nothing Then
                For Each C In coins
                    Dim coin As CryptoCoin
                    If ActiveCustomer.AllCoins.Exists(Function(z) String.Compare(z.Key, C.coinCode & "-" & C.network, True) = 0) Then
                        coin = ActiveCustomer.AllCoins.Select(Function(x) x.Value).ToList.FindCoin(C.coinCode, C.network)
                    Else
                        coin = ActiveCustomer.AllCoins.Select(Function(x) x.Value).ToList.FindCoin("USDC", "ETH") 'might contain bank name for exchanges
                    End If

                    Dim walletBalance = SessionBasket.AvailableFunds(ActiveCustomer.ID, Me.address, coin.CoinCode)
                    If walletBalance Is Nothing Then
                        Throw New Exception($"Error getting balance for {Me.address} [{coin.CoinCode}]")
                    End If
                    C.balanceFiat = walletBalance.availableFiat
                    C.balanceCoin = Math.Round(CDec(walletBalance.availableCoin), coin.RoundingDigits)

                    If type = eAccountType.InterestWalet Then
                        C.investedFiat = walletBalance.Total - walletBalance.Earned
                        C.investedEarnedFiat = If(walletBalance.waitingTransaction = 0, walletBalance.Earned, -1)
                        C.investedUnpaidFiat = walletBalance.interestFiatPending
                        investedPaydate = New DateTime(Today.Year, Today.Month, 1).AddMonths(1).ToShortDateString
                    End If
                Next

                balanceFiat = coins.Sum(Function(x) x.balanceFiat)

                If nftStore Then
                    nfts = SessionBasket.NFTs(False, 0)
                End If
            End If
        End Sub
    End Class

    Public Class AccountView3
        Inherits AccountView2
        Implements ICloneable

        Public Property investType As eInvestAccountType
        Public Property investAPR As Decimal
        Public Property autoInvest As Boolean
        Public Property appID As Integer
        Public Property GroupID As Integer
        Public Property plaidID As Integer
        Public Property favorite As Boolean
        Public Property checkBalance As Boolean
        Public Property balanceLastCheckDt As DateTime
        Public Property balanceLastError As String
        Public Property bbWallet As String
        Public Property secretKeyExposed As Boolean
        Public Property isPrivateKeyExists As Boolean

        Public Property typeName As String
        Public Property displayName As String
        Public Property displayNameShort As String
        Public Property displayNameDashboard As String
        Public Property blockchainExternalURL As String
        Public Property blockchainInternalURL As String
        Public Property isTransferAllowed As Boolean
        Public Property isPaymentAllowed As Boolean
        Public Property isTransferToAllowed As Boolean
        Public Property isDepositAllowed As Boolean
        Public Property isCreditAccount As Boolean
        Public Property isBB As Boolean
        Public Property isRemoveAllowed As Boolean
        Public Property coldStorageID As String
        Public Property coldStorageApproveBy As Integer
        Public Property recoveryAvailable As Boolean
        Public Property transferRules As List(Of appTransferRule)
        Public Property autoReplenish As Boolean
        Public Property isPassThrough As Boolean
        Public Property status As eStatus

        Public Property avgCoinAmount1day As Decimal
        Public Property avgCoinAmount1month As Decimal
        Public Property avgFiatAmount1day As Decimal
        Public Property avgFiatAmount1month As Decimal
        Public Property startAmountFiat1day As Decimal
        Public Property startAmountFiat1month As Decimal
        Public Property startAmountCoin1day As Decimal
        Public Property startAmountCoin1month As Decimal
        Public Property endAmountFiat1day As Decimal
        Public Property endAmountFiat1month As Decimal
        Public Property endAmountCoin1day As Decimal
        Public Property endAmountCoin1month As Decimal
        Public Property lastTransactionDate As DateTime
        Public Property approveDate As DateTime
        Public Property gasReplenishAppID As Integer
        Public Property gasReplenishPossible As Boolean
        Public Property investBalance As Decimal

        Public Property subAccounts As New List(Of AccountView3)

        Public Sub New()
        End Sub

        Public Sub New(Source As Account, ActiveCustomer As Customer)
            MyBase.New(Source, ActiveCustomer)

            investType = Source.InvestType
            investAPR = Source.InvestAPR
            autoInvest = Source.AutoInvest
            appID = Source.AppID
            GroupID = Source.GroupID
            plaidID = Source.PlaidID
            favorite = IIf((Source.Type = eAccountType.IncomeWallet OrElse Source.InvestType > 0), True, Source.Favorite)
            checkBalance = Source.CheckBalance
            balanceLastCheckDt = Source.BalanceLastCheckDt
            balanceLastError = Source.BalanceLastError
            bbWallet = Source.bbWallet

            secretKeyExposed = Source.secretKeyExposed
            isPrivateKeyExists = (Not String.IsNullOrEmpty(Source.PrivateKeyID)) OrElse (Not String.IsNullOrEmpty(Source.BBSecretKeyID)) OrElse Source.Provider = eNetworkProvider.Wyre

            typeName = Source.TypeName
            displayName = Source.DisplayName
            displayNameShort = Source.DisplayNameShort
            displayNameDashboard = Source.DisplayNameDashboard
            blockchainExternalURL = IIf(Source.multiCoin, "", restCommon.BlockchainURL(Source, eBlockChain.External, Me.balanceFiat))
            blockchainInternalURL = IIf(Source.multiCoin, "", restCommon.BlockchainURL(Source, eBlockChain.Internal, Me.balanceFiat))
            isTransferAllowed = Source.IsTransferAllowed
            isPaymentAllowed = Source.IsPaymentAllowed
            isDepositAllowed = Source.IsDepositAllowed
            isBB = Source.IsBB
            isCreditAccount = Source.isCreditAccount

            avgCoinAmount1day = Source.coinAmount1day
            avgCoinAmount1month = Source.coinAmount1month
            avgFiatAmount1day = Source.fiatAmount1day
            avgFiatAmount1month = Source.fiatAmount1month
            startAmountFiat1day = Source.startAmountFiat1day
            startAmountFiat1month = Source.startAmountFiat1month
            startAmountCoin1day = Source.startAmountCoin1day
            startAmountCoin1month = Source.startAmountCoin1month
            endAmountFiat1day = Source.endAmountFiat1day
            endAmountFiat1month = Source.endAmountFiat1month
            endAmountCoin1day = Source.endAmountCoin1day
            endAmountCoin1month = Source.endAmountCoin1month
            lastTransactionDate = Source.lastTransactionDate

            If type = eAccountType.IncomeWallet OrElse type = eAccountType.StorageWallet Then
                Dim appR As DataRow = Nothing
                Try
                    appR = SessionBasket.Apps.Select("id = " & appID)(0)
                Catch ex As Exception
                    Me.status = eStatus.Deleted
                End Try

                If Me.status <> eStatus.Deleted Then
                    Dim App = New App(appR)
                    Dim rows = appR.GetChildRows("TransferRule")
                    If rows IsNot Nothing Then
                        transferRules = SessionBasket.TransferRules.Where(Function(x) x.appID = appID).ToList
                        isPassThrough = transferRules.Any(Function(x) x.typeID = appTransferRule.eRuleType.AutoForwardDust OrElse x.typeID = appTransferRule.eRuleType.AutoForwardSplit)
                    End If
                    autoReplenish = App.autoReplenish
                    coldStorageID = App.coldStorageID
                    approveDate = App.approveDate
                    coldStorageApproveBy = App.coldStorageApproveBy
                    If App.mpcRecovery IsNot Nothing Then
                        recoveryAvailable = App.mpcRecovery.available
                    End If

                    If ActiveCustomer IsNot Nothing AndAlso
                        isBB = False AndAlso isCreditAccount = False AndAlso multiCoin = False AndAlso type = eAccountType.StorageWallet AndAlso
                        App.network = "ETH" AndAlso App.bankName <> "ETH" Then

                        gasReplenishAppID = App.gasReplenishAppID
                        gasReplenishPossible = True
                    Else
                        gasReplenishPossible = False
                    End If

                    If App IsNot Nothing AndAlso ActiveCustomer IsNot Nothing Then
                        Dim DT = SessionBasket.GetInvest(ActiveCustomer.ID).Tables("invest")
                        investBalance = DT.Select($"appID = {App.id.ToString}").Sum(Function(x) Common.ConvertDecimal(x("todayDepositFiat")) + Common.ConvertDecimal(x("todayWithdrawFiat")))
                    End If
                End If
            End If

            If type = eAccountType.IncomeWallet OrElse isCreditAccount OrElse nftStore OrElse type = eAccountType.InterestWalet Then
                isRemoveAllowed = False
            Else
                isRemoveAllowed = True
            End If

            If Source.subAccounts?.Count > 0 Then
                subAccounts = Source.subAccounts.Select(Function(x) New AccountView3(x, ActiveCustomer)).ToList
                balanceFiat = subAccounts.Sum(Function(x) x.coins.Sum(Function(z) z.balanceFiat))

                avgFiatAmount1day = subAccounts.Sum(Function(x) x.avgFiatAmount1day)
                avgFiatAmount1month = subAccounts.Sum(Function(x) x.avgFiatAmount1month)
                startAmountFiat1day = subAccounts.Sum(Function(x) x.startAmountFiat1day)
                startAmountFiat1month = subAccounts.Sum(Function(x) x.startAmountFiat1month)
                endAmountFiat1day = subAccounts.Sum(Function(x) x.endAmountFiat1day)
                endAmountFiat1month = subAccounts.Sum(Function(x) x.endAmountFiat1month)

                Me.coins.ForEach(Sub(x)
                                     x.balanceFiat = 0
                                     x.balanceCoin = 0
                                 End Sub)
                subAccounts.ForEach(Sub(x)
                                        x.isTransferToAllowed = (nftStore = False)
                                        For Each coin In Me.coins
                                            Dim subjects = subAccounts.Where(Function(z) z.coins(0).coinCode = coin.coinCode).Select(Function(z) z.coins(0))
                                            coin.balanceCoin = subjects.Sum(Function(z) z.balanceCoin)
                                            coin.balanceFiat = subjects.Sum(Function(z) z.balanceFiat)
                                        Next
                                    End Sub)
            End If

            isTransferToAllowed = nftStore = False AndAlso subAccounts.Count = 0 AndAlso isCreditAccount = False AndAlso type <> eAccountType.InterestWalet
        End Sub

        Public Function Clone() As Object Implements ICloneable.Clone
            Return Me.MemberwiseClone
        End Function

        Public Overrides Function ToString() As String
            Return displayName
        End Function
    End Class

End Class

Public Module extListOfAccount
    <Extension()>
    Public Function FindAccount(L As List(Of Account), ID As Integer) As Account
        Dim A = L.FirstOrDefault(Function(x) x.ID = ID OrElse (x.subAccounts IsNot Nothing AndAlso x.subAccounts.Any(Function(z) z.ID = ID)))
        If A IsNot Nothing AndAlso A.subAccounts?.Count > 0 Then
            Dim temp = A.subAccounts.FirstOrDefault(Function(x) x.ID = ID)
            If temp IsNot Nothing Then
                Return temp 'mining assets shell account
            Else
                Return A 'auto created sub account by service when new coin was detected
            End If
        Else
            Return A
        End If
    End Function

    <Extension()>
    Public Function FindAccount(L As List(Of Account), address As String, coinCode As String) As Account
        If String.IsNullOrEmpty(coinCode) Then
            Dim A = L.FirstOrDefault(Function(x) x.Address.ToLower = address.ToLower OrElse (x.subAccounts IsNot Nothing AndAlso x.subAccounts.Any(Function(z) z.Address.ToLower = address.ToLower)))
            If A IsNot Nothing AndAlso A.Address.ToLower <> address.ToLower AndAlso A.subAccounts?.Count > 0 Then
                Return A.subAccounts.FirstOrDefault(Function(x) x.Address.ToLower = address.ToLower)
            Else
                Return A
            End If

        Else
            Dim A = L.FirstOrDefault(Function(x) (x.Address.ToLower = address.ToLower AndAlso x.CoinCode.ToLower = coinCode.ToLower) OrElse (x.subAccounts IsNot Nothing AndAlso x.subAccounts.Any(Function(z) z.Address.ToLower = address.ToLower AndAlso z.CoinCode.ToLower = coinCode.ToLower)))
            If A IsNot Nothing AndAlso A.Address.ToLower <> address.ToLower AndAlso A.CoinCode.ToLower <> coinCode.ToLower AndAlso A.subAccounts?.Count > 0 Then
                Return A.subAccounts.FirstOrDefault(Function(x) x.Address.ToLower = address.ToLower)
            Else
                If A Is Nothing Then
                    Return L.FirstOrDefault(Function(x) x.Address.ToLower = address.ToLower) 'try without coincode
                Else
                    Return A
                End If
            End If
        End If

    End Function

    <Extension()>
    Public Function FindAccount(L As List(Of Account), coinCode As String) As List(Of Account)
        Dim output As New List(Of Account)
        output.AddRange(L.Where(Function(x) x.subAccounts Is Nothing AndAlso x.Coins.Any(Function(z) String.Compare(z.coinCode, coinCode, True) = 0)))

        Dim subs = L.Where(Function(x) x.subAccounts IsNot Nothing).SelectMany(Function(x) x.subAccounts).Where(Function(x) String.Compare(x.CoinCode, coinCode, True) = 0).ToList

        output.AddRange(subs)

        Return output
    End Function

    <Extension()>
    Public Function FindParentAccount(L As List(Of Account), ID As Integer) As Account
        Dim A = L.FirstOrDefault(Function(x) x.ID = ID OrElse (x.subAccounts IsNot Nothing AndAlso x.subAccounts.Any(Function(z) z.ID = ID)))
        Return A
    End Function

    <Extension()>
    Public Function FindtAccountByApppGroupID(L As List(Of Account), ID As Integer) As Account
        Dim appID As Integer = SessionBasket.Apps.Select($"groupID{ID.ToString }", "")(0).Item("id")

        Dim A = L.FirstOrDefault(Function(x) (x.AppID = appID) OrElse (x.subAccounts IsNot Nothing AndAlso x.subAccounts.Any(Function(z) z.AppID = appID)))
        If A IsNot Nothing AndAlso A.AppID <> appID AndAlso A.subAccounts?.Count > 0 Then
            Return A.subAccounts.FirstOrDefault(Function(x) x.AppID = appID)
        Else
            Return A
        End If
    End Function

    <Extension()>
    Public Function FindtAccountByAppID(L As List(Of Account), appID As Integer) As Account
        Dim A = L.FirstOrDefault(Function(x) (x.AppID = appID) OrElse (x.subAccounts IsNot Nothing AndAlso x.subAccounts.Any(Function(z) z.AppID = appID)))
        If A IsNot Nothing AndAlso A.AppID <> appID AndAlso A.subAccounts?.Count > 0 Then
            Return A.subAccounts.FirstOrDefault(Function(x) x.AppID = appID)
        Else
            Return A
        End If
    End Function
End Module