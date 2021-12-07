<Serializable()>
Public Class Account
    Implements IComparable(Of Account)

    Public Property ID As Integer
    Public Property Name As String
    Public Property Address As String
    Public Property PrivateKeyID As String
    Public Property CoinCode As String
    Public Property Network As String
    Public Property Type As eAccountType
    Public Property InvestType As eInvestAccountType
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
    Public Property bbCoinCode As String
    Public Property secretKeyExposed As Boolean

    Public ReadOnly Property TypeName As String
        Get
            Select Case Type
                Case 1 : Return "Checking"
                Case 2 : Return "Account"
                Case 3 : Return "Rewards Account"
                Case 4 : Return "Bank"
                Case 5 : Return "Connector"
                Case 6 : Return "Debit Card"
                Case Else : Return "Unknown"
            End Select
        End Get
    End Property
    Public ReadOnly Property DisplayName As String
        Get
            If Type = eAccountType.InterestWalet Then
                Return If(Name <> "", Name & " - ", "") & TypeName
            ElseIf Type = eAccountType.Bank OrElse Type = eAccountType.Exchange Then
                If Name <> "" Then
                    Return Name
                Else
                    Return TypeName
                End If
            Else
                If Name <> "" Then
                    Return Name & " (" & Right(Address, 4) & ")"
                Else
                    Return TypeName & " (" & Right(Address, 4) & ")"
                End If
            End If
        End Get
    End Property
    Public ReadOnly Property DisplayNameShort As String
        Get
            Dim WalletName As String = DisplayName

            If WalletName.Length > 35 Then
                Dim WalletNum = Regex.Match(DisplayName, "(\([^)]*\))[^(]*$")
                WalletName = DisplayName.Substring(0, 31 - WalletNum.Length) & "... " & WalletNum.Value
            End If

            Return WalletName
        End Get
    End Property

    Public ReadOnly Property BlockchainURL(Type As eBlockChain) As String
        Get
            If Me.Type <> eAccountType.InterestWalet AndAlso Me.InvestType <> eInvestAccountType.SendWyre Then
                If Me.CoinCode = "BTC" Then
                    If Type = eBlockChain.External OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode = "") Then
                        Return "https://www.blockchain.com/btc/address/" & Me.Address
                    ElseIf Type = eBlockChain.Internal OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode <> "") Then
                        Return "http://144.168.49.239:4000/address/" & Me.bbWallet & "/token-transfers"
                    End If
                Else
                    If Type = eBlockChain.External OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode = "") Then
                        Return "https://etherscan.io/address/" & Me.Address
                    ElseIf Type = eBlockChain.Internal OrElse (Type = eBlockChain.Auto AndAlso bbCoinCode <> "") Then
                        Return "http://144.168.49.239:4000/address/" & Me.bbWallet & "/token-transfers"
                    End If
                End If
            End If

            Return ""
        End Get
    End Property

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
                    Return (PrivateKeyID <> "")
                Case Else
                    Return False
            End Select
        End Get
    End Property
    Public ReadOnly Property IsPaymentAllowed As Boolean
        Get
            If Type = eAccountType.InterestWalet Then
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
                    Return (PrivateKeyID <> "")
                Case Else
                    Return False
            End Select
        End Get
    End Property

    Public ReadOnly Property IsBB As Boolean
        Get
            Return Not String.IsNullOrEmpty(bbWallet)
        End Get
    End Property

    Public Function PrivateKey() As String
        If PrivateKeyID = "5Kb8kLf9zgWQnogidDA76MzPL6TsZZY36hWXMssSzNydYXYB9KF" Then Return PrivateKeyID
        Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

        Return vault.GetString(0, New VaultClient.StorageKey(PrivateKeyID))
    End Function

    Public Enum eBlockChain
        Auto = 0
        External = 1
        Internal = 2
    End Enum

    Public Class AccountView1
        Public Property id As Integer
        Public Property name As String
        Public Property address As String
        Public Property coinCode As String
        Public Property network As String
        Public Property type As eAccountType

        Public Sub New()
        End Sub
        Public Sub New(Source As Account)
            id = Source.ID
            name = Source.DisplayNameShort
            address = Source.Address
            coinCode = Source.CoinCode
            network = Source.Network
            type = Source.Type
        End Sub
    End Class
    Public Class AccountView2
        Inherits AccountView1

        Public Property balanceCoin As Decimal
        Public Property balanceFiat As Decimal
        Public Property isDefault As Boolean
        Public Property displayOrder As Integer

        Public Property investedFiat As Decimal
        Public Property investedEarnedFiat As Decimal
        Public Property investedUnpaidFiat As Decimal
        Public Property investedPaydate As DateTime

        Public Sub New()
        End Sub
        Public Sub New(Source As Account, ActiveCustomer As Customer)
            MyBase.New(Source)

            isDefault = (Source.Type = eAccountType.IncomeWallet)
            displayOrder = Source.DisplayOrder

            If ActiveCustomer IsNot Nothing Then
                Dim coin As CryptoCoin
                If ActiveCustomer.AllCoins.Exists(Function(z) String.Compare(z.Key, Me.coinCode & "-" & Me.network, True) = 0) Then
                    coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin(Me.coinCode, Me.network)
                Else
                    coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin("USDC", "ETH") 'might contain bank name for exchanges
                End If

                Dim walletBalance = SessionBasket.AvailableFunds(ActiveCustomer.ID, Me.address, coin.CoinCode)
                balanceFiat = walletBalance.availableFiat
                balanceCoin = Math.Round(CDec(walletBalance.availableCoin), coin.RoundingDigits)

                If type = eAccountType.InterestWalet Then
                    investedFiat = walletBalance.Total
                    investedEarnedFiat = If(walletBalance.waitingTransaction = 0, walletBalance.availableFiat - walletBalance.Total, -1)
                    investedUnpaidFiat = walletBalance.interestFiatPending
                    investedPaydate = New DateTime(Today.Year, Today.Month, 1).AddMonths(1).ToShortDateString
                End If
            End If
        End Sub
    End Class

    Public Class AccountView3
        Inherits AccountView2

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
        Public Property bbCoinCode As String
        Public Property secretKeyExposed As Boolean
        Public Property isPrivateKeyExists As Boolean

        Public Property typeName As String
        Public Property displayName As String
        Public Property displayNameShort As String
        Public Property blockchainExternalURL As String
        Public Property blockchainInternalURL As String
        Public Property isTransferAllowed As Boolean
        Public Property isPaymentAllowed As Boolean
        Public Property isDepositAllowed As Boolean
        Public Property isBB As Boolean
        Public Property status As eStatus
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
            favorite = Source.Favorite
            checkBalance = Source.CheckBalance
            balanceLastCheckDt = Source.BalanceLastCheckDt
            balanceLastError = Source.BalanceLastError
            bbWallet = Source.bbWallet
            bbCoinCode = Source.bbCoinCode
            secretKeyExposed = Source.secretKeyExposed
            isPrivateKeyExists = Not String.IsNullOrEmpty(Source.PrivateKeyID)

            typeName = Source.TypeName
            displayName = Source.DisplayName
            displayNameShort = Source.DisplayNameShort
            blockchainExternalURL = Source.BlockchainURL(eBlockChain.External)
            blockchainInternalURL = Source.BlockchainURL(eBlockChain.Internal)
            isTransferAllowed = Source.IsTransferAllowed
            isPaymentAllowed = Source.IsPaymentAllowed
            isDepositAllowed = Source.IsDepositAllowed
            isBB = Source.IsBB
        End Sub
    End Class

End Class

