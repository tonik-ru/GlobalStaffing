Imports System.Numerics
Imports Nethereum.Contracts
Imports Nethereum.StandardTokenEIP20.ContractDefinition

Public Class TransferEvent
    Public Sub New(err As Exception)
        LastError = err
        If TypeOf err Is LostTransactionException Then
            Dim lte = DirectCast(err, LostTransactionException)
            Me.Coin = lte.coin
            Me.From = lte.fromAddress
            Me.To = lte.toAddress
            Me.Amount = CDec(lte.amount.Value)
            Me.TxID = lte.txID
        End If
    End Sub
    Public Sub New(coin As CryptoCoin, ev As EventLog(Of TransferEventDTO))
        Me.Coin = coin
        Me.From = ev.Event.From
        Me.To = ev.Event.To
        Me.Amount = CDec(ev.Event.Value)
        Me.BlockNumber = ev.Log.BlockNumber.Value
        Me.TxID = ev.Log.TransactionHash
        Me.BlockDate = Date.MinValue
    End Sub

    Public Sub New(coin As CryptoCoin, ev As EventLog(Of TransferEventDTO), dt As Date)
        Me.Coin = coin
        Me.From = ev.Event.From
        Me.To = ev.Event.To
        Me.Amount = CDec(ev.Event.Value)
        Me.BlockNumber = ev.Log.BlockNumber.Value
        Me.TxID = ev.Log.TransactionHash
        If dt.Kind = DateTimeKind.Utc Then
            Me.BlockDate = TimeZoneInfo.ConvertTime(dt, TimeZoneInfo.Utc, TimeZoneInfo.Local)
        Else
            Me.BlockDate = dt
        End If
    End Sub

    Public Sub New(coin As CryptoCoin, receipt As Nethereum.RPC.Eth.DTOs.TransactionReceipt)
        Me.Coin = coin
        Me.BlockNumber = receipt.BlockNumber.Value
        Me.TxID = receipt.TransactionHash
        Dim list = receipt.DecodeAllEvents(Of TransferEventDTO)()
        If list.Count > 0 Then
            Dim ev = list(0)
            Me.From = ev.Event.From
            Me.To = ev.Event.To
            Me.Amount = CDec(ev.Event.Value)
        End If
    End Sub
    Public Sub New(coin As CryptoCoin, tx As Nethereum.RPC.Eth.DTOs.Transaction)
        Me.Coin = coin
        Me.BlockNumber = tx.BlockNumber?.Value
        Me.TxID = tx.TransactionHash
        Me.From = tx.From
        Me.To = tx.To
        Me.Amount = tx.Value?.Value

    End Sub

    Public Sub New(coin As CryptoCoin, TxID As String)
        Me.Coin = coin
        Me.TxID = TxID
    End Sub

    Public Property Coin As CryptoCoin
    Public Property From As String
    Public Property [To] As String
    Public Property Amount As Decimal
    Public Property BlockNumber As BigInteger
    Public Property BlockDate As Date
    Public Property TxID As String
    Public Property RawTx As String
    Public Property RawBtcTx As NBitcoin.Transaction
    Public Property LastError As Exception

    Public Property GasLimit As BigInteger
    Public Property GasPrice As BigInteger
    Public Property Nonce As BigInteger
End Class
