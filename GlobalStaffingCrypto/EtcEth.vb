Option Strict On
Imports GlobalStaffingCrypto.Core
Imports Nethereum.Contracts.MessageEncodingServices
Imports Nethereum.Hex.HexTypes
Imports Nethereum.RPC.Eth.DTOs
Imports Nethereum.Web3
Imports Nethereum.Web3.Accounts
Imports System.Net
Imports System.Numerics

Public Class EtcEth
    Inherits EthBase

    Sub New()
        _nativeCoin = New CryptoCoin() With {.CoinCode = "ETC", .Decimals = 18, .Network = "ETC"}

        Dim reader = New System.Configuration.AppSettingsReader()

        Username = reader.GetValue("EtcUsername", "")
        Password = reader.GetValue("EtcPassword", "")
        Url = reader.GetValue("EtcUrl", "")
        _NodeURL = reader.GetValue("EtcNodeUrl", "")
        LongTimeNodeURL = _NodeURL
        AuthenticationHeader = New Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(Text.Encoding.UTF8.GetBytes(Username + ":" + Password)))

        blockRemoveDates = New Dictionary(Of BigInteger, Date)
        blockDates = New Dictionary(Of BigInteger, Date)
        _RecommendedGasPrice("SafeLow") = 1000000000
        defaultGasSpeed = "SafeLow"

        web3 = New Web3(Url, Nothing, AuthenticationHeader)
        network = "ETC"
        _supportsEIP1559 = False

        'https://docs.blockscout.com/devs/apis/rpc/account#get-transactions-by-address
        Try
            _etherscanApiSecret = CStr(reader.GetValue("etcBlockscoutApiSecret", GetType(String)))
        Catch
        End Try
        If String.IsNullOrWhiteSpace(_etherscanApiSecret) Then _etherscanApiSecret = "c0d11176-763b-425d-9519-b0ceaace3cfc"
        _etherscanBaseUrl = "https://etc.blockscout.com"
    End Sub

    Protected Overrides Function GetExplorerURL(walletAddress As String) As String
        Return $"https://etc.blockscout.com/address/{walletAddress}"
    End Function

    'Public Overrides Async Function PrepareSendAsync(fromAddress As String, privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, Optional tryCount As Integer = 3, Optional Nonce As HexBigInteger = Nothing, Optional gasLimit As HexBigInteger = Nothing) As Task(Of TransferEvent)
    '    Dim needRestart = False
    '    Dim throwEx As Exception = Nothing
    '    Await Log("SendAsync").ConfigureAwait(False)
    '    Dim selectedGasPrice As BigInteger = 0
    '    If coin.isBBNetwork = False Then
    '        Dim gasPrices = Await GetGasPrices().ConfigureAwait(False)
    '        If String.IsNullOrEmpty(gasSpeed) OrElse (Not gasPrices.TryGetValue(gasSpeed, selectedGasPrice)) Then
    '            selectedGasPrice = RecommendedGasPrice(gasSpeed)
    '        End If
    '    End If
    '    If gasLimit Is Nothing Then
    '        gasLimit = New HexBigInteger(Await EstimateGasAsync(privateKey, toAddress, coin, amount).ConfigureAwait(False))
    '        If coin.CoinCode.ToLower = _nativeCoin.CoinCode.ToLower() Then
    '            If gasLimit.Value < 21000 Then gasLimit = New HexBigInteger(21000)
    '        Else
    '            If gasLimit.Value < 75000 Then gasLimit = New HexBigInteger(75000)
    '        End If
    '    End If
    '    Await NodeAccessLimit.WaitAsync().ConfigureAwait(False)
    '    Try
    '        If coin.CoinCode.ToLower = "btc" Then Return Nothing
    '        Dim account As New Account(privateKey)
    '        Dim web3 As New Web3(account, Url, Nothing, AuthenticationHeader)
    '        Dim ti As TransactionInput = Nothing
    '        Dim feeSuggestion = Await GetGasPrices1559().ConfigureAwait(False)
    '        Dim gasKey = If(String.IsNullOrEmpty(gasSpeed), "average", gasSpeed)
    '        Dim MaxPriorityFeePerGas As BigInteger
    '        Dim MaxFeePerGas As BigInteger

    '        If _supportsEIP1559 Then
    '            If feeSuggestion.MaxPriorityFeePerGas.ContainsKey(gasKey) Then
    '                MaxPriorityFeePerGas = feeSuggestion.MaxPriorityFeePerGas(gasKey)
    '            Else
    '                MaxPriorityFeePerGas = feeSuggestion.MaxPriorityFeePerGas("average")
    '            End If

    '            MaxFeePerGas = feeSuggestion.MaxFeePerGas
    '        End If

    '        If coin.CoinCode.ToLower = _nativeCoin.CoinCode.ToLower() Then
    '            If coin.isBBNetwork Then
    '                ti = New TransactionInput With {
    '                .From = fromAddress,
    '                .Gas = If(gasLimit, New HexBigInteger(21000)),
    '                .GasPrice = New HexBigInteger(1),
    '                .[To] = toAddress,
    '                .Value = New HexBigInteger(BigInteger.Parse(Math.Floor(amount).ToString()))
    '                }
    '            Else
    '                ti = New TransactionInput With {
    '                .From = fromAddress,
    '                .Gas = If(gasLimit, New HexBigInteger(21000)),
    '                .GasPrice = New HexBigInteger(selectedGasPrice),
    '                .[To] = toAddress,
    '                .Value = New HexBigInteger(BigInteger.Parse(Math.Floor(amount).ToString())),
    '                .MaxFeePerGas = New HexBigInteger(MaxFeePerGas),
    '                .MaxPriorityFeePerGas = New HexBigInteger(MaxPriorityFeePerGas),
    '                .Type = New HexBigInteger(TransactionType.EIP1559)
    '                }
    '            End If

    '            If Nonce IsNot Nothing Then
    '                ti.Nonce = New HexBigInteger(Nonce)
    '            End If
    '        Else
    '            Dim svc As New FunctionMessageEncodingService(Of TransferFunction)
    '            svc.SetContractAddress(coin.ContractAddress)
    '            Dim func As TransferFunction
    '            If coin.isBBNetwork Then
    '                func = New TransferFunction With {
    '                    .[To] = toAddress,
    '                    .Value = New BigInteger(amount),
    '                    .GasPrice = New BigInteger(1),
    '                    .Gas = If(gasLimit, New BigInteger(75000))
    '                }
    '            Else
    '                func = New TransferFunction With {
    '                    .[To] = toAddress,
    '                    .Value = New BigInteger(amount),
    '                    .GasPrice = selectedGasPrice,
    '                    .Gas = If(gasLimit, New BigInteger(75000)),
    '                    .MaxFeePerGas = New HexBigInteger(MaxFeePerGas),
    '                    .MaxPriorityFeePerGas = New HexBigInteger(MaxPriorityFeePerGas),
    '                    .TransactionType = TransactionType.EIP1559
    '                }
    '            End If
    '            If Nonce IsNot Nothing Then func.Nonce = Nonce.Value
    '            ti = svc.CreateTransactionInput(func)
    '            ti.From = fromAddress
    '        End If
    '        If ti IsNot Nothing Then
    '            Dim res = Await SignTransaction(web3, ti, coin).ConfigureAwait(False)
    '            If coin.CoinCode.ToLower <> _nativeCoin.CoinCode.ToLower() Then
    '                res.Amount = amount
    '                res.To = toAddress
    '            End If
    '            Return res
    '        End If
    '    Catch ex As LostTransactionException
    '        ex.fromAddress = fromAddress
    '        ex.toAddress = toAddress
    '        ex.coin = coin
    '        ex.lastBlock = New HexBigInteger(GetLastBlockValue)
    '        throwEx = ex
    '    Catch ex As Exception
    '        If Nonce Is Nothing AndAlso ex.Message.IndexOf("nonce too low") >= 0 AndAlso tryCount > 1 Then
    '            needRestart = True
    '        Else
    '            throwEx = New Exception("Error in SendAsync", ex)
    '        End If
    '    Finally
    '        NodeAccessLimit.Release(1)
    '    End Try
    '    If needRestart Then
    '        Return Await PrepareSendAsync(fromAddress, privateKey, toAddress, coin, amount, gasSpeed, tryCount - 1, Nonce, gasLimit)
    '    End If


    '    If throwEx IsNot Nothing Then Throw throwEx
    '    Return Nothing
    'End Function


End Class
