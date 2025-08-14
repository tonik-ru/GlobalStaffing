Option Strict On
Imports System.Runtime.Serialization
Imports GlobalStaffingCrypto.BlockchainAccess.Signer
Imports GlobalStaffingCrypto.Models
Imports Nethereum.Model
Imports Nethereum.Signer
Imports Nethereum.Signer.Crypto

Namespace BlockchainAccess.Ethereum
    Public Class EthExternalServiceSigner
        Inherits EthExternalSignerBase

        Private _rawKey As String
        Private _mpcSd As MpcSignatureData
        Private _signerClient As SignerApi.SignerApiClient
        Private _te As TransferEvent

        Public Overrides ReadOnly Property Supported1559 As Boolean
            Get
                Return True
            End Get
        End Property

        Protected _externalSignerTransactionFormat As ExternalSignerTransactionFormat = ExternalSignerTransactionFormat.Hash
        Public Overrides Property ExternalSignerTransactionFormat As ExternalSignerTransactionFormat
            Get
                Return _externalSignerTransactionFormat
            End Get
            Protected Set(value As ExternalSignerTransactionFormat)
                _externalSignerTransactionFormat = value
            End Set
        End Property

        Private _calculatesV As Boolean = False
        Public Overrides Property CalculatesV As Boolean
            Get
                Return _calculatesV
            End Get
            Protected Set(value As Boolean)
                _calculatesV = value
            End Set
        End Property

        Public Sub New(signerClient As SignerApi.SignerApiClient, rawKey As String, transferEvent As TransferEvent)
            _rawKey = rawKey
            _mpcSd = transferEvent.MpcSignatureData
            _te = transferEvent
            _signerClient = signerClient
        End Sub

        Public Overrides Function SignAsync(transaction As LegacyTransactionChainId) As Task
            Return SignHashTransactionAsync(transaction)
        End Function

        Public Overrides Function SignAsync(transaction As LegacyTransaction) As Task
            Return SignHashTransactionAsync(transaction)
        End Function

        Public Overrides Function SignAsync(transaction As Transaction1559) As Task
            Return SignHashTransactionAsync(transaction)
        End Function

        Protected Overrides Function GetPublicKeyAsync() As Task(Of Byte())
            'Dim strRes = Await _signerClient.GetWalletInfoAsync(New SignerApi.GetWalletInfoRequestDto With {.RawSecretKey = _rawKey}).ConfigureAwait(False)
            Dim mpcKey = ObjectMapper.RestoreFromString(Of MpcKeyDataDto)(_rawKey)
            Return Task.FromResult(Nethereum.Hex.HexConvertors.Extensions.HexByteConvertorExtensions.HexToByteArray(mpcKey.PublicKey))
        End Function

        Protected Overrides Async Function SignExternallyAsync(bytes() As Byte) As Task(Of ECDSASignature)
            Dim st = ExecutionTimeLogger.Start()
            'if we are signing some other detail for same tx, we need to cleanup
            If _mpcSd IsNot Nothing AndAlso _mpcSd.MessageToSign <> Nethereum.Hex.HexConvertors.Extensions.HexByteConvertorExtensions.ToHex(bytes) Then
                _mpcSd = Nothing
                Await ExecutionTimeLogger.Stop($"MPC.Sign.ResetSD({_te.ID}), Bytes: {Nethereum.Hex.HexConvertors.Extensions.HexByteConvertorExtensions.ToHex(bytes)}", st).ConfigureAwait(False)
            End If
            If _mpcSd Is Nothing Then
                Dim wdi As WalletDataInfoDto = Nothing
                Dim txKey = $"{_te.Nonce}"
                If _te.Description IsNot Nothing Then
                    Try
                        wdi = ObjectMapper.RestoreFromString(Of WalletDataInfoDto)(_te.Description)
                        If Not String.IsNullOrEmpty(wdi.TxKey) Then
                            txKey = wdi.TxKey
                        End If
                    Catch ex As Exception
                    End Try
                End If
                Dim uuid = Guid.NewGuid().ToString(),
                _mpcSd = New MpcSignatureData With {.TransactionId = _te.TransactionId.Value,
                    .MessageToSign = Nethereum.Hex.HexConvertors.Extensions.HexByteConvertorExtensions.ToHex(bytes),
                    .SessionUuid = uuid,
                    .CreateDate = DateTime.Now,
                    .MessagesToSign = New List(Of MsgToSign) From {New MsgToSign With {.Uuid = uuid, .Message = Nethereum.Hex.HexConvertors.Extensions.HexByteConvertorExtensions.ToHex(bytes)}},
                    .TxKey = txKey,
                    .GroupID = _te.GroupID
                    }
                Dim normAmount = _te.Amount / CDec(Math.Pow(10, _te.Coin.Decimals))
                _mpcSd.Details = ObjectMapper.Stringify(New With {.From = _te.From, .To = _te.To, .Amount = normAmount, .Coin = _te.Coin.CoinCode, .RawTx = _te.RawTx})
                Await ExecutionTimeLogger.Stop($"MPC.Sign.CreateSD({_te.ID}), Data: {ObjectMapper.Stringify(_mpcSd)}", st).ConfigureAwait(False)
                Throw New NotSignedYetException(_mpcSd)
            End If

            If _mpcSd.CreateDate.AddMinutes(3) < DateTime.Now Then
                Throw New SigningAbortedException()
            End If

            If Not _mpcSd.ClientStartedSigning Then
                Await ExecutionTimeLogger.Stop($"MPC.Sign.WaitForClientStart({_te.ID})", st).ConfigureAwait(False)
                Throw New NotSignedYetException("Awaiting client to start signing")
            End If

            If Not _mpcSd.ServerStartedSigning Then
                Await ExecutionTimeLogger.Stop($"MPC.Sign.StartSign.1({_te.ID}), Data: {ObjectMapper.Stringify(_mpcSd)}", st).ConfigureAwait(False)
                Await _signerClient.StartSignMessageAsync(New SignerApi.SignMessageRequestDto With {
                                                          .BlockchainType = SignerApi.BlockchainType.Ethereum,
                                                          .SecretKey = _rawKey,
                                                          .WalletType = SignerApi.WalletType.MPC,
                                                          .Message = Nethereum.Hex.HexConvertors.Extensions.HexByteConvertorExtensions.ToHex(bytes),
                                                          .Uuid = _mpcSd.SessionUuid}).ConfigureAwait(False)

                'Dim s1 = New ECDSASignature(Org.BouncyCastle.Utilities.Encoders.Hex.Decode(r.Signature))
                _mpcSd.ServerStartedSigning = True
                Await ExecutionTimeLogger.Stop($"MPC.Sign.StartSign.2({_te.ID})", st).ConfigureAwait(False)
                Throw New NotSignedYetException(_mpcSd)
            End If

            If Not _mpcSd.ClientFinishedSigning Then
                Await ExecutionTimeLogger.Stop($"MPC.Sign.WaitForClientFinish({_te.ID})", st).ConfigureAwait(False)
                Throw New NotSignedYetException("Waiting for all parties to sign transaction")
            End If

            Dim sm = Await _signerClient.GetSignedMessageAsync(New SignerApi.GetSignedMessageRequestDto With {.SessionUuid = _mpcSd.SessionUuid}).ConfigureAwait(False)
            If sm Is Nothing Then
                Await ExecutionTimeLogger.Stop($"MPC.Sign.WaitForServerFinish({_te.ID})", st).ConfigureAwait(False)
                Throw New NotSignedYetException("Waiting for server to sign transaction")
            End If

            Await ExecutionTimeLogger.Stop($"MPC.Sign.Signed({_te.ID}), Data: {ObjectMapper.Stringify(sm)}", st).ConfigureAwait(False)
            'ExtSignature is for backward compatibility only. now we use ExtSignatures
            'same for sm: use .Results
            Dim extSignature = _mpcSd.ExtSignature
            If _mpcSd.ExtSignatures IsNot Nothing Then
                extSignature = _mpcSd.ExtSignatures(0)
            End If

            Dim smRawSignature = sm.RawSignature
            Dim smSignature = sm.Signature
            If sm.Results IsNot Nothing Then
                smRawSignature = sm.Results(0).RawSignature
                smSignature = sm.Results(0).Signature
            End If

            If smSignature Is Nothing OrElse smRawSignature <> extSignature Then
                Throw New SigningAbortedException(_mpcSd, sm) '"Something went wrong! Signature from server is empty or incorrect"
            End If

            Dim sig = ECDSASignature.FromDER(Nethereum.Hex.HexConvertors.Extensions.HexByteConvertorExtensions.HexToByteArray(smSignature))
            Return sig
        End Function
    End Class

End Namespace