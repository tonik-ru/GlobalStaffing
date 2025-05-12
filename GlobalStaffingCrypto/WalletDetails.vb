Option Strict On
Imports System.Numerics
Imports System.Text.Json.Serialization
<Serializable>
Public Class WalletDetails
    Public Property isContract As Boolean
    Public Property firstTxDate As Date
    Public Property coins As List(Of WalletCoinDetails)
    Public Property incomingTransactionCount As Integer
    Public Property outcomingTransactionCount As Integer
    Public Property errorMessage As String
    Public Property isSuccess As Boolean
    Public Property explorerURL As String
    Public Property knownAccountName As String

    Sub New(errorMsg As String)
        ErrorMessage = errorMsg
    End Sub

    Sub New(coins As IEnumerable(Of CryptoCoin), explorerUrl As String)
        Me.Coins = coins?.Select(Function(x) New WalletCoinDetails() With {.Coin = x}).ToList()
        Me.ExplorerURL = explorerUrl
        IsSuccess = True
    End Sub

    Sub New(coins As List(Of WalletCoinDetails), explorerUrl As String)
        Me.Coins = coins
        Me.ExplorerURL = explorerUrl
        IsSuccess = True
    End Sub

    Sub New(addressInfosDto As IEnumerable(Of AddressInfoDto), publicExplorerUrs As String)
        Coins = New List(Of WalletCoinDetails)
        ExplorerURL = publicExplorerUrs
        Dim firstDate = Date.MaxValue

        For Each trsData In addressInfosDto
            Dim coin = trsData.coin

            Dim lstti = New TransactionInfo()
            Dim lasttxDto As TxDataDto = Nothing
            If If(trsData.lastTxIn?.date, Date.MinValue) > If(trsData.lastTxOut?.date, Date.MinValue) Then
                lasttxDto = trsData.lastTxIn
                lstti.IsIncoming = True
            Else
                lasttxDto = trsData.lastTxOut
                lstti.IsIncoming = False
            End If
            If firstDate > If(trsData.firstTxIn?.date, Date.MaxValue) Then
                firstDate = trsData.firstTxIn.date
            End If
            If firstDate > If(trsData.firstTxOut?.date, Date.MaxValue) Then
                firstDate = trsData.firstTxOut.date
            End If
            If lasttxDto IsNot Nothing Then
                lstti.Date = lasttxDto.date
                lstti.Amount = lasttxDto.amount.ToDecimalWithPrecision(coin.Decimals)
            End If

            IncomingTransactionCount += trsData.txsInCount
            OutcomingTransactionCount += trsData.txsOutCount
            coins.Add(New WalletCoinDetails With {.Balance = trsData.balance.balance.ToDecimalWithPrecision(coin.Decimals), .Coin = coin, .LastTransactionInfo = lstti})
        Next
        If firstDate < Date.MaxValue Then FirstTxDate = firstDate
        IsSuccess = True
    End Sub
End Class

<Serializable>
Public Class WalletCoinDetails
    Property Coin As CryptoCoin
    Property Balance As Decimal
    Property LastTransactionInfo As TransactionInfo
End Class

<Serializable>
Public Class TransactionInfo
    Property Amount As Decimal
    Property [Date] As Date
    Property IsIncoming As Boolean
End Class

Public Class AddressInfoDto
    <JsonIgnore>
    Public Property coin As CryptoCoin
    Public Property transactionsCount As Integer
    Public Property firstTxIn As TxDataDto
    Public Property firstTxOut As TxDataDto
    Public Property lastTxIn As TxDataDto
    Public Property lastTxOut As TxDataDto
    Public Property txsInCount As Integer
    Public Property txsOutCount As Integer
    Public Property balance As Balance
End Class

Public Class TxDataDto
    Public Property [date] As Date
    Public Property txid As String
    Public Property blockHeight As ULong
    Public Property amount As BigInteger
End Class

Public Class Balance
    Public Property confirmed As BigInteger
    Public Property unconfirmed As BigInteger
    Public Property balance As BigInteger
End Class
