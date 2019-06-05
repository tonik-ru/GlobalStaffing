Imports System.Numerics
Imports Nethereum.Contracts
Imports Nethereum.StandardTokenEIP20.ContractDefinition

Public Class TransferEvent
    Public Sub New(coin As CryptoCoin, ev As EventLog(Of TransferEventDTO))
        Me.Coin = coin
        Me.From = ev.Event.From
        Me.To = ev.Event.To
        Me.Amount = ev.Event.Value
        Me.BlockNumber = ev.Log.BlockNumber.Value
        Me.TxID = ev.Log.TransactionHash
    End Sub

    Public Property Coin As CryptoCoin
    Public Property From As String
    Public Property [To] As String
    Public Property Amount As BigInteger
    Public Property BlockNumber As BigInteger
    Public Property TxID As String
End Class
