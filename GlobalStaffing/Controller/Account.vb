Imports GlobalStaffing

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
                Case eAccountType.IncomeWallet, eAccountType.StorageWallet
                    Return True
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
End Class

