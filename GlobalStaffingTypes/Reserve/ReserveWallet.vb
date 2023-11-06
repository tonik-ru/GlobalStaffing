<Serializable>
Public Class ReserveWallet
    Public Sub New()

    End Sub

    Public Sub New(R As DataRow)
        ID = Common.ConvertInteger(R("id"))
        coinCode = Common.ConvertString(R("coinCode")).Trim
        network = Common.ConvertString(R("network"))
        reserveID = Common.ConvertInteger(R("reserveID"))
        address = Common.ConvertString(R("address"))
        privateKeyID = Common.ConvertString(R("privateKeyID"))
        signerKeyID = Common.ConvertString(R("signerKeyID"))
        WalletBalance = Common.ConvertDecimal(R("balance"))
        PendingBalance = Common.ConvertDecimal(R("pendingBalance"))
        PendingIncome = Common.ConvertDecimal(R("PendingIncome"))
        Preferred = Common.ConvertInteger(R("Preferred"))
        If R.Table.Columns.Contains("replenishProfileID") Then
            ReplenishCustomerID = Common.ConvertInteger(R("ReplenishCustomerID"))
            ReplenishProfileID = Common.ConvertInteger(R("replenishProfileID"))
        End If
        If R.Table.Columns.Contains("WalletData") Then
            WalletData = Common.ConvertString(R("WalletData"))
        End If
        BalanceBlock = Common.ConvertULong(R("balanceBlock"))
        DeFi = Common.ConvertBoolean(R("defi"))
    End Sub

    Public Property ID As Integer
    Public Property coinCode As String
    Public Property network As String
    Public Property address As String
    Public Property privateKeyID As String
    Public Property signerKeyID As String
    Public Property reserveID As Integer
    Public Property WalletBalance As Decimal
    Public Property PendingBalance As Decimal
    Public Property Preferred As Integer

    Property ReplenishCustomerID As Integer
    Property ReplenishProfileID As Integer
    Public Property PendingIncome As Decimal
    Public Property WalletData As String
    Public Property BalanceBlock As ULong
    Public Property DeFi As Boolean


    Public ReadOnly Property Balance As Decimal
        Get
            Return WalletBalance - PendingBalance
        End Get
    End Property

    Private Property _SignerKey As String
    Public ReadOnly Property SignerKey As String
        Get
            If String.IsNullOrEmpty(_SignerKey) Then
                Try
                    _SignerKey = Common.GetVaultStringAsync(signerKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in signerKeyID column of reserve wallet table for record with ID={ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _SignerKey
        End Get
    End Property

    Private Property _PrivateKey As String
    Public ReadOnly Property PrivateKey As String
        Get
            If String.IsNullOrEmpty(_PrivateKey) Then
                Try
                    _PrivateKey = Common.GetVaultStringAsync(privateKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception($"Wrong data in privateKeyID column of reserve wallet table for record with ID={ID.ToString()}")
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _PrivateKey
        End Get
    End Property

    Public Overrides Function ToString() As String
        Return "ID: " & ID & " / Coin: " & coinCode & " / Wallet Balance: " & WalletBalance & " / Pending: " & PendingBalance
    End Function
End Class
