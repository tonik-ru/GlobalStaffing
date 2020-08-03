Imports Nethereum.Hex.HexTypes
Imports Nethereum.RPC.Eth.DTOs

Public Class LostTransactionException
    Inherits Exception

    Private msg As String
    Public txID As String
    Public fromAddress As String
    Public toAddress As String
    Public coin As CryptoCoin
    Public amount As HexBigInteger
    Public lastBlock As HexBigInteger
    Public tx As TransactionInput

    Public Sub New(message As String, txID As String, fromAddress As String, toAddress As String, coin As CryptoCoin, amount As HexBigInteger, lastBlock As HexBigInteger, tx As TransactionInput)
        Me.msg = message
        Me.txID = txID
        Me.fromAddress = fromAddress
        Me.toAddress = toAddress
        Me.coin = coin
        Me.amount = amount
        Me.lastBlock = lastBlock
        Me.tx = tx

    End Sub

    Public Overrides ReadOnly Property Message As String
        Get
            Return "Possible lost transaction detected. TxID: " & txID & " Errror message: " & msg
        End Get
    End Property
End Class
