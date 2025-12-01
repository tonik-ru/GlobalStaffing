Option Strict On
Imports System.Net.Http
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Documents
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Objects.Dto.Mpc
Imports GlobalStaffingCrypto.Core
Imports Soss.Client
Imports Twilio.Rest.Chat.V2.Service.User

Public Class RestMPC
    Inherits RestBase

    Protected Shared _ds As SignerDealerService = ServiceFactory.GetSignerDealerService()

    Public Shared Function StartWalletCreation(request As HttpRequestMessage, req As CreateWalletRequestDto) As HttpResponseMessage
        If req.Network <> CryptoCoin.NetworkBtc AndAlso
                req.Network <> CryptoCoin.NetworkEth Then
            Throw New ApplicationException("Not supported network")
        End If
        Dim uuid = Guid.NewGuid().ToString()
        Dim r = New CreateWalletResponseDto With {.SessionUuid = uuid, .ShareCount = 3, .Threshold = 1}

        'we start this task and do not wait for result
        'use Cache to retrieve result later
        Task.Run(Function() CreateMpcWalletWorker(req.Network, uuid, r.ShareCount, r.Threshold, req.EnableRecovery)).GetAwaiter().GetResult()

        Return OK(request, r)
    End Function

    Public Shared Function GetTransactionSigningDetails(request As HttpRequestMessage, req As GetTransactionSigningDetailsRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr As MpcSignatureData = Nothing
        Try
            sr = mrs.GetTxSigningRequest(req.TransactionId)
        Catch ex As NotSignedYetException
        End Try
        mrs.RegisterClientIsOnline(req.TransactionId)
        Dim r = New TransactionSigningDetailsResponseDto()
        If sr Is Nothing OrElse sr.ClientFinishedSigning Then
            r.IsTxDetailsReady = False
        Else
            Dim ctd = mrs.GetTxSigningRequestChildDetails(req.TransactionId)
            r.SessionUuid = sr.SessionUuid
            r.MessageToSign = sr.MessageToSign
            r.MessagesToSign = sr.MessagesToSign?.Select(Function(x) New MsgToSignDto With {.Uuid = x.Uuid, .Message = x.Message}).ToList()
            r.TxDetails = sr.Details
            r.IsTxDetailsReady = True
            r.TxKey = sr.TxKey
            r.TransactionId = sr.TransactionId
            r.IsFinished = sr.IsFinished
            r.IsSuccess = sr.IsSuccess
            r.LastError = sr.LastError
            If ctd IsNot Nothing Then
                r.ExpectedTransactionsCount = ctd.ExpectedTransactionsCount
                r.Descriptions = ctd.Descriptions
            End If
        End If

        Return OK(request, r)
    End Function

    Public Shared Function TestGetTransactionSigningDetails(request As HttpRequestMessage, req As GetTransactionSigningDetailsRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr As MpcSignatureData = Nothing
        Try
            sr = mrs.GetTxSigningRequest(req.TransactionId, True)
        Catch ex As NotSignedYetException
        End Try

        Dim r = New TransactionSigningDetailsResponseDto()
        If sr Is Nothing Then
            sr = New MpcSignatureData With {.Details = $"Test transaction {req.TransactionId}", .SessionUuid = Guid.NewGuid().ToString, .TransactionId = req.TransactionId, .MessageToSign = "e57b238502acbe74aa8d210196d729dfca9db743d19a5561cbd7a0db1554da6d"}
            Try
                mrs.RegisterTxSigningRequest(sr, True)
            Catch ex As NotSignedYetException
            End Try
        End If

        r.SessionUuid = sr.SessionUuid
        r.MessageToSign = sr.MessageToSign
        r.TxDetails = sr.Details
        r.IsTxDetailsReady = True
        r.TransactionId = req.TransactionId

        Return OK(request, r)
    End Function

    Public Shared Function TestGetTransactionSigningDetailsV2(request As HttpRequestMessage, req As TestGetTransactionSigningDetailsV2RequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()

        Dim rnd = New Random()

        Dim apps = GlobalStaffing.SessionBasket.Apps().Select().Select(Function(x) New CustomerApp(x, "")).ToList()
        Dim a1 = apps.Where(Function(x) x.bankID = req.FromAddress).First()

        Dim coin = SessionBasket.AllCoins().GetAwaiter().GetResult().FindCoin(a1.bankName, a1.Network)
        Dim amount = CDec(Math.Truncate(rnd.NextDouble() * Math.Pow(10, 6)) / Math.Pow(10, 4))


        Dim te = GlobalStaffingCrypto.Crypto.PrepareSendAsync(req.FromAddress, Nothing, Nothing, req.FromAddress, coin, amount * CDec(Math.Pow(10, coin.Decimals)), Nothing, Nothing, Nothing, New Nethereum.Hex.HexTypes.HexBigInteger(75000)).GetAwaiter().GetResult()
        te.IsColdStorage = True
        te.TransactionId = -1
        te.Amount = amount

        Try
            Dim privateKey = a1.SecretKey
            te = GlobalStaffingCrypto.Crypto.SignTransaction(coin, privateKey, te).GetAwaiter().GetResult()
        Catch ex As NotSignedYetException
            If ex.MpcSignatureData IsNot Nothing Then
                ex.MpcSignatureData.FromAddress = req.FromAddress
                te.MpcSignatureData = ex.MpcSignatureData
                mrs.RegisterTxSigningRequest(ex.MpcSignatureData, True)
            End If
        End Try

        Dim sr = te.MpcSignatureData
        Dim r = New TransactionSigningDetailsResponseDto()
        r.SessionUuid = sr.SessionUuid
        r.MessageToSign = sr.MessageToSign
        r.TxDetails = sr.Details
        r.IsTxDetailsReady = True
        r.TransactionId = -1

        Return OK(request, r)
    End Function

    Public Shared Function StartTransactionSigning(request As HttpRequestMessage, req As SignTransactionRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr As MpcSignatureData = Nothing
        Try
            sr = mrs.GetTxSigningRequest(req.TransactionId)
        Catch ex As NotSignedYetException
        End Try

        If sr Is Nothing OrElse sr.SessionUuid <> req.SessionUuid Then
            Throw New ApplicationException("Invalid SessionUuid")
        End If

        mrs.RegisterClientIsOnline(req.TransactionId)
        sr.ClientStartedSigning = True
        sr.ClientSigningStartedAt = DateTime.Now
        mrs.RegisterTxSigningRequest(sr)

        'Task.Run(Async Function()
        '             Dim client = New BlockchainAccess.Signer.SignerService()
        '             'Await client.)
        '         End Function)

        Return OK(request)
    End Function

    Public Shared Function TestStartTransactionSigning(request As HttpRequestMessage, req As SignTransactionRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr As MpcSignatureData = Nothing
        Try
            sr = mrs.GetTxSigningRequest(req.TransactionId, True)
        Catch ex As NotSignedYetException
        End Try

        If sr Is Nothing OrElse sr.SessionUuid <> req.SessionUuid Then
            Throw New ApplicationException("Invalid SessionUuid")
        End If

        sr.ClientStartedSigning = True
        mrs.RegisterTxSigningRequest(sr, True)

        Dim txsSvc = ServiceFactory.GetTransactionsService()
        Dim wSvc = ServiceFactory.GetCustomerAppService()
        Dim tx = txsSvc.GetTransactionById(req.TransactionId, -1).GetAwaiter().GetResult()

        Dim apps = GlobalStaffing.SessionBasket.Apps(req.customerID).Select().Select(Function(x) New CustomerApp(x, "")).ToList()
        Dim a1 = apps.Where(Function(x) x.bankID = tx.fromAddress).First()

        Task.Run(Async Function()
                     Dim client = ApiClientFactory.GetSignerApiClient()
                     Await client.StartSignMessageAsync(New SignerApi.SignMessageRequestDto With {
                                                          .BlockchainType = SignerApi.BlockchainType.Ethereum,
                                                          .SecretKey = a1.SecretKey,
                                                          .WalletType = SignerApi.WalletType.MPC,
                                                          .Message = sr.MessageToSign,
                                                          .Uuid = sr.SessionUuid}).ConfigureAwait(False)
                 End Function)

        Return OK(request)
    End Function

    Public Shared Function TestStartTransactionSigningV2(request As HttpRequestMessage, req As SignTransactionRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr As MpcSignatureData = Nothing
        Try
            sr = mrs.GetTxSigningRequest(req.TransactionId, True)
        Catch ex As NotSignedYetException
        End Try

        If sr Is Nothing OrElse sr.SessionUuid <> req.SessionUuid Then
            Throw New ApplicationException("Invalid SessionUuid")
        End If

        sr.ClientStartedSigning = True
        mrs.RegisterTxSigningRequest(sr, True)

        Dim apps = GlobalStaffing.SessionBasket.Apps(req.customerID).Select().Select(Function(x) New CustomerApp(x, "")).ToList()
        Dim a1 = apps.Where(Function(x) x.bankID = sr.FromAddress).First()

        Task.Run(Async Function()
                     Dim client = ApiClientFactory.GetSignerApiClient()
                     Await client.StartSignMessageAsync(New SignerApi.SignMessageRequestDto With {
                                                          .BlockchainType = SignerApi.BlockchainType.Ethereum,
                                                          .SecretKey = a1.SecretKey,
                                                          .WalletType = SignerApi.WalletType.MPC,
                                                          .Message = sr.MessageToSign,
                                                          .Uuid = sr.SessionUuid}).ConfigureAwait(False)
                 End Function)

        Return OK(request)
    End Function

    Public Shared Function FinishTransactionSigning(request As HttpRequestMessage, req As FinishTransactionSigningRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr As MpcSignatureData = Nothing
        Try
            sr = mrs.GetTxSigningRequest(req.TransactionId)
        Catch ex As NotSignedYetException
        End Try

        If sr Is Nothing OrElse req.SessionUuid <> sr.SessionUuid Then
            Throw New gsException("Invalid SessionUuid")
        End If

        sr.ClientFinishedSigning = True
        sr.ExtSignature = req.ExtSignature
        sr.ErrorMessage = req.ErrorMessage
        sr.ExtSignatures = req.ExtSignatures
        mrs.RegisterTxSigningRequest(sr)

        If req.customerID > 0 Then
            SessionBasket.GetTransactionForSign(req.customerID) = Nothing
        End If

        Return OK(request)
    End Function

    Public Shared Function TestFinishTransactionSigning(request As HttpRequestMessage, req As FinishTransactionSigningRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr As MpcSignatureData = Nothing
        Try
            sr = mrs.GetTxSigningRequest(req.TransactionId, True)
        Catch ex As NotSignedYetException
        End Try

        If sr Is Nothing OrElse req.SessionUuid <> sr.SessionUuid Then
            Throw New gsException("Invalid SessionUuid")
        End If

        sr.ClientFinishedSigning = True
        sr.ExtSignature = req.ExtSignature
        sr.ErrorMessage = req.ErrorMessage
        mrs.RegisterTxSigningRequest(sr, True)
        Return OK(request)
    End Function

    Public Shared Function TestFinishTransactionSigningV2(request As HttpRequestMessage, req As FinishTransactionSigningRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr As MpcSignatureData = Nothing
        Try
            sr = mrs.GetTxSigningRequest(req.TransactionId, True)
        Catch ex As NotSignedYetException
        End Try

        If sr Is Nothing OrElse req.SessionUuid <> sr.SessionUuid Then
            Throw New gsException("Invalid SessionUuid")
        End If

        sr.ClientFinishedSigning = True
        sr.ExtSignature = req.ExtSignature
        sr.ErrorMessage = req.ErrorMessage
        mrs.RemoveTxSigningRequest(req.TransactionId)

        Dim client = ApiClientFactory.GetSignerApiClient()
        Dim sm = client.GetSignedMessageAsync(New SignerApi.GetSignedMessageRequestDto With {.SessionUuid = req.SessionUuid}).GetAwaiter().GetResult()

        If req.ExtSignature <> sm.RawSignature Then
            Throw New gsExceptionEx($"Invalid Signature", "", ObjectMapper.Stringify(New With {.ExpectedSignature = sm.RawSignature, .Received = req.ExtSignature}))
        End If
        Return OK(request)
    End Function

    Public Shared Function KeyValidationGetMessage(request As HttpRequestMessage, req As KeyValidationGetMessageRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim strToSign = $"Key Validation for {req.Address}"
        Dim hashBytes = HashTools.GetHash(Encoding.Default.GetBytes(strToSign))
        Dim mpcSd = New MpcSignatureData With {.FromAddress = req.Address, .MessageToSign = Nethereum.Hex.HexConvertors.Extensions.HexByteConvertorExtensions.ToHex(hashBytes), .Details = strToSign, .SessionUuid = Guid.NewGuid().ToString(), .CreateDate = DateTime.Now}

        Dim apps = SessionBasket.Apps(req.customerId).Select().Select(Function(x) New CustomerApp(x, "")).ToList()
        Dim a1 = apps.Where(Function(x) x.bankID = req.Address).FirstOrDefault()
        If a1 Is Nothing Then
            Throw New ApplicationException($"Wallet not found. {req.Address}")
        End If
        If String.IsNullOrEmpty(a1.ColdStorageID) Then
            Throw New ApplicationException($"Not MPC wallet")
        End If

        mrs.RegisterTxSigningRequestByUuid(mpcSd, True)

        Dim sr = mpcSd
        Dim r = New TransactionSigningDetailsResponseDto()
        r.SessionUuid = sr.SessionUuid
        r.MessageToSign = sr.MessageToSign
        r.TxDetails = sr.Details

        Return OK(request, r)
    End Function

    Public Shared Function KeyValidationStartSigning(request As HttpRequestMessage, req As SignTransactionRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr = mrs.GetTxSigningRequestByUuid(req.SessionUuid)
        If sr Is Nothing Then
            Throw New ApplicationException("Invalid SessionUuid")
        End If

        Dim apps = GlobalStaffing.SessionBasket.Apps(req.customerID).Select().Select(Function(x) New CustomerApp(x, "")).ToList()
        Dim a1 = apps.Where(Function(x) x.bankID = sr.FromAddress).First()
        Dim secretKey = a1.SecretKey

        Task.Run(Async Function()
                     Dim client = ApiClientFactory.GetSignerApiClient()
                     Await client.StartSignMessageAsync(New SignerApi.SignMessageRequestDto With {
                                                          .BlockchainType = SignerApi.BlockchainType.Ethereum,
                                                          .SecretKey = secretKey,
                                                          .WalletType = SignerApi.WalletType.MPC,
                                                          .Message = sr.MessageToSign,
                                                          .Uuid = sr.SessionUuid}).ConfigureAwait(False)
                 End Function)

        Return OK(request)
    End Function

    Public Shared Function KeyValidationFinishSigning(request As HttpRequestMessage, req As FinishTransactionSigningRequestDto) As HttpResponseMessage
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr = mrs.GetTxSigningRequestByUuid(req.SessionUuid)

        If sr Is Nothing Then
            Throw New ApplicationException("Invalid SessionUuid")
        End If

        Dim client = ApiClientFactory.GetSignerApiClient()
        Dim sm = client.GetSignedMessageAsync(New SignerApi.GetSignedMessageRequestDto With {.SessionUuid = req.SessionUuid}).GetAwaiter().GetResult()

        mrs.RemoveTxSigningRequestByUuid(req.SessionUuid)

        If req.ExtSignature <> sm.RawSignature Then
            Throw New gsExceptionEx($"Invalid Signature", "", ObjectMapper.Stringify(New With {.ExpectedSignature = sm.RawSignature, .Received = req.ExtSignature}))
        End If
        Return OK(request)
    End Function



    Private Shared Async Function CreateMpcWalletWorker(network As String, sessionId As String, shareCount As Integer, threshold As Integer, enableRecovery As Boolean) As Task
        Dim ewr = New ExternalWalletResult()
        Try
            Dim client = New BlockchainAccess.Signer.SignerService()
            Await client.StartCreateWallet(sessionId, network, shareCount, threshold, enableRecovery).ConfigureAwait(False)

            'Await Task.Delay(TimeSpan.FromSeconds(5))
            'Dim w = Await client.GetCreatedWallet(sessionId)
            'Dim basket As New WalletBasket With {.CreateDate = Now}
            'basket.Wallet = w
            'w.network = network
            'basket.Network = network
            ''save PrivateKey to vault and cleanup plaintext data
            'Dim key = Await Common.SaveVaultStringAsync(w.privateKey).ConfigureAwait(False)
            'basket.EncodedKey = key.EncodedKey
            'w.privateKey = Nothing

            'ewr.WalletBasket = basket
        Catch ex As Exception
            ewr.ErrorMessage = ex.ToString()
            Dim mrs = ServiceFactory.GetMpcRequestsService()
            mrs.RegisterWallet(sessionId, ewr)
        End Try
    End Function

    'Private Shared Async Function WaitForWallet(sessionUuid As String) As Task
    '    Dim client = New BlockchainAccess.Signer.SignerService()
    '    Dim r = Await client.GetCreatedWallet(sessionUuid)

    '    Dim key = Await Common.SaveVaultStringAsync(r.privateKey).ConfigureAwait(False)


    '    System.IO.File.WriteAllLines($"c:\sce\mpckeys\{sessionUuid}", New String() {key.EncodedKey, r.privateKey})
    '    Debug.WriteLine(r.privateKey)
    'End Function


    Public Shared Function Signup(request As HttpRequestMessage, req As PartySignupRequestDto) As HttpResponseMessage
        Return OK(request, _ds.SignupKeygen(req))
    End Function

    Public Shared Function Broadcast(request As HttpRequestMessage, req As SendBroadcastRequestDto) As HttpResponseMessage
        _ds.Broadcast(req)
        'Throw New ApplicationException("Invalid")
        Return OK(request)
    End Function

    Public Shared Function PollForBroadcasts(request As HttpRequestMessage, req As PollForBroadcastsRequestDto) As HttpResponseMessage
        Dim r = _ds.PollForBroadcasts(req)
        Return OK(request, r)
    End Function

    Public Shared Function SendP2P(request As HttpRequestMessage, req As SendP2PRequestDto) As HttpResponseMessage
        _ds.SendP2P(req)
        Return OK(request)
    End Function

    Public Shared Function PollForP2P(request As HttpRequestMessage, req As PollForP2PRequestDto) As HttpResponseMessage
        Dim r = _ds.PollForP2P(req)
        Return OK(request, r)
    End Function
End Class

Class DebugLocalDealerService
    Private _lds As LocalDealerStorageService = New LocalDealerStorageService()

    Public Function SignupKeygen(req As PartySignupRequestDto) As PartySignupDto
        Return _lds.SignupKeygen(req)
    End Function

    Public Sub Broadcast(req As SendBroadcastRequestDto)
        Dim key = $"{req.PartyFrom}-{req.Round}-{req.SessionUuid}"
        _lds.SetValue(New StoredValueDto With {.Key = key, .Value = req.Data})
        Debug.WriteLine($"Broadcasted {req.PartyFrom}-{req.Round}")
    End Sub

    Public Function PollForBroadcasts(req As PollForBroadcastsRequestDto) As String
        Dim key = $"{req.Party}-{req.Round}-{req.SessionUuid}"
        Return _lds.GetValue(New BroadcastGetRequestDto With {.Key = key}).Value
    End Function


    Public Sub SendP2P(req As SendP2PRequestDto)
        Dim key = $"{req.PartyFrom}-{req.PartyTo}-{req.Round}-{req.SessionUuid}"
        _lds.SetValue(New StoredValueDto With {.Key = key, .Value = req.Data})
    End Sub

    Public Function PollForP2P(req As PollForP2PRequestDto) As String
        Dim key = $"{req.PartyFrom}-{req.PartyTo}-{req.Round}-{req.SessionUuid}"
        Return _lds.GetValue(New BroadcastGetRequestDto With {.Key = key}).Value
    End Function

    Class LocalDealerStorageService
        Private _storage As Dictionary(Of String, Object) = New Dictionary(Of String, Object)()
        Private _waiter As SemaphoreSlim = New SemaphoreSlim(1, 1)


        Public Function SignupKeygen(req As PartySignupRequestDto) As PartySignupDto
            Using _waiter.UseWait()
                Dim sp1 As PartySignupDto
                Dim strSp As Object = Nothing

                If Not _storage.TryGetValue(req.SessionUuid, strSp) Then
                    sp1 = New PartySignupDto With {.SessionUuid = req.SessionUuid, .PartyNum = 1, .PartyUuid = Guid.NewGuid().ToString()}
                    _storage(req.SessionUuid) = ObjectMapper.Stringify(sp1)
                Else
                    sp1 = ObjectMapper.RestoreFromString(Of PartySignupDto)(DirectCast(strSp, String))
                    sp1.PartyNum += 1
                    _storage(req.SessionUuid) = ObjectMapper.Stringify(sp1)
                End If

                Return sp1
            End Using
        End Function

        Public Sub SetValue(req As StoredValueDto)
            Using _waiter.UseWait()
                _storage(req.Key) = req.Value
            End Using
        End Sub

        Public Function GetValue(req As BroadcastGetRequestDto) As PollResultDto
            Using _waiter.UseWait()
                Dim res As Object = Nothing
                _storage.TryGetValue(req.Key, res)
                Return New PollResultDto With {.Value = DirectCast(res, String)}
            End Using
        End Function
    End Class
End Class
