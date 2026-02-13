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
        Me.BlockHash = ev.Log.BlockHash
        Me.TxID = ev.Log.TransactionHash
        Me.BlockDate = Date.MinValue
        Me.SignStatus = eSignTransactionStatus.FullSigned
    End Sub

    Public Sub New(coin As CryptoCoin, ev As EventLog(Of TransferEventDTO), dt As Date)
        Me.Coin = coin
        Me.From = ev.Event.From
        Me.To = ev.Event.To
        Me.Amount = CDec(ev.Event.Value)
        Me.BlockNumber = ev.Log.BlockNumber.Value
        Me.BlockHash = ev.Log.BlockHash
        Me.TxID = ev.Log.TransactionHash
        Me.BlockDate = dt
        Me.SignStatus = eSignTransactionStatus.FullSigned
    End Sub

    Public Sub New(coin As CryptoCoin, receipt As Nethereum.RPC.Eth.DTOs.TransactionReceipt)
        Me.Coin = coin
        Me.BlockNumber = receipt.BlockNumber.Value
        Me.BlockHash = receipt.BlockHash
        Me.TxID = receipt.TransactionHash
        Dim list = receipt.DecodeAllEvents(Of TransferEventDTO)()
        If list.Count > 0 Then
            Dim ev = list(0)
            Me.From = ev.Event.From
            Me.To = ev.Event.To
            Me.Amount = CDec(ev.Event.Value)
        End If
        Me.SignStatus = eSignTransactionStatus.FullSigned
    End Sub
    Public Sub New(coin As CryptoCoin, tx As Nethereum.RPC.Eth.DTOs.Transaction)
        Me.Coin = coin
        If tx.BlockNumber IsNot Nothing AndAlso tx.BlockNumber.Value > 0 Then
            Me.BlockNumber = tx.BlockNumber.Value
        Else
            Me.BlockNumber = 0
        End If
        Me.BlockHash = tx.BlockHash
        Me.TxID = tx.TransactionHash
        Me.From = tx.From
        Me.To = tx.To
        Me.Amount = tx.Value?.Value
        Me.GasPrice = tx.GasPrice
        Me.Nonce = tx.Nonce
        Me.SignStatus = eSignTransactionStatus.FullSigned
    End Sub
    Public Sub New(coin As CryptoCoin, bd As BlockchainDetail)
        Me.Coin = coin
        Me.BlockNumber = bd.blockNum
        Me.Amount = bd.amount
        Me.From = bd.From
        Me.GasLimit = bd.gasLimit
        Me.GasPrice = bd.gasPrice
        Me.To = bd.To
        Me.TxID = bd.txID
        Me.Nonce = bd.Nonce
        Me.LogIndex = bd.LogIndex
        Me.SignStatus = eSignTransactionStatus.FullSigned
    End Sub

    Public Sub New(coin As CryptoCoin, TxID As String)
        Me.Coin = coin
        Me.TxID = TxID
    End Sub

    Public Sub New()

    End Sub
    Public Property ID As Long

    Public Property Coin As CryptoCoin
    Public Property From As String
    Public Property [To] As String
    Public Property Amount As Decimal
    Public Property BlockNumber As BigInteger
    Public Property BlockDate As Date
    Public Property BlockHash As String
    Public Property TxID As String
    Public Property RawTx As String
    Public Property RawBtcTx As NBitcoin.Transaction
    Public Property LastError As Exception
    Public Property LogIndex As Integer

    Public Property GasLimit As BigInteger
    Public Property GasPrice As BigInteger
    Public Property Nonce As BigInteger
    Public Property Direction As eTransferEventDirection
    Public Property BlockchainTxId As String
    Public Property SignStatus As eSignTransactionStatus
    Public Property IsColdStorage As Boolean
    Public Property TransactionId As Integer?
    Public Property MpcSignatureData As MpcSignatureData
    Public Property ChildDetails As ChildTxDetails
    Public Property CustomerID As Integer
    Public Property Description As String
    Public Property GroupID As String
End Class

Public Class MpcSignatureData
    Public Property TransactionId As Integer
    Public Property SessionUuid As String
    Public Property MessageToSign As String
    'Public Property MessagesToSign As List(Of String)
    Public Property MessagesToSign As List(Of MsgToSign)
    Public Property Details As String
    Public Property ClientStartedSigning As Boolean
    Public Property ServerStartedSigning As Boolean
    Public Property ClientFinishedSigning As Boolean
    Public Property ExtSignature As String
    Public Property ExtSignatures As List(Of String)
    Public Property ErrorMessage As String
    Public Property FromAddress As String
    Public Property CreateDate As DateTime
    Public Property TxKey As String
    Public Property IsFinished As Boolean
    Public Property IsSuccess As Boolean
    Public Property LastError As String
    Public Property ClientSigningStartedAt As DateTime
    Public Property GroupID As String
End Class

Public Class ChildTxDetails
    Public Property ExpectedTransactionsCount As Integer
    Public Property Descriptions As List(Of SignTxInfo)
End Class

Public Class SignTxInfo
    Public Property Key As String
    Public Property Description As String
End Class

Public Class MsgToSign
    Public Property Uuid As String
    Public Property Message As String
End Class

Public Class WalletDataInfoDto
    Public Property TxKey As String
End Class

Public Class ClientOnlineInfo
    Public Property LastOnline As DateTime
    Public Property TransactionId As Integer
End Class

Public Enum eTransferEventDirection
    Unknown = 0
    Incoming = 1
    Outgoing = 2
End Enum

Public Enum eSignTransactionStatus As Byte
    Unknown = 0
    NotSigned = 1
    UserSigned = 2
    FullSigned = 10
End Enum