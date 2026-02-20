Imports System.Net.Http
Imports System.Numerics
Imports System.Text
Imports System.Threading.Tasks
Imports GlobalStaffingCrypto.BlockchainAccess
Imports GlobalStaffingCrypto.BlockchainAccess.Ethereum
Imports Nethereum.ABI.EIP712
Imports Nethereum.ABI.FunctionEncoding.Attributes
Imports Nethereum.Contracts
Imports Nethereum.Contracts.Standards.ERC721.ContractDefinition
Imports Nethereum.Hex.HexConvertors.Extensions
Imports Nethereum.Model
Imports Nethereum.Signer
Imports Nethereum.Signer.EIP712
Imports Nethereum.Util
Imports Nethereum.Web3
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Serialization
Imports stellar_dotnet_sdk

Namespace CowSwapService
    Public Class CowSwapService
        Private ReadOnly _web3 As Web3
        Private ReadOnly _slippageBips As BigInteger
        Private ReadOnly API_BASE_URL As String = "https://api.cow.fi/mainnet/api/v1"

        ' ADDRESSES
        Const USDC_ADDRESS As String = "0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48"
        Const ETH_ADDRESS As String = "0xEeeeeEeeeEeEeeEeEeEeeEEEeeeeEeeeeeeeEEeE"

        Private Const CHAIN_ID As Integer = 1

        ' Spender for Permit
        Const COW_VAULT_RELAYER As String = "0xC92E8bdf79f0507f65a392B0ab4667716BFE0110"
        ' VerifyingContract for Order
        Const COW_SETTLEMENT As String = "0x9008D19f58AAbD9eD0D60971565AA8510560ab41"

        Private ReadOnly _httpClient As HttpClient
        Private ReadOnly _validForSeconds As Integer = 1800 ' 30 min


        Sub New(web3 As Web3, Optional slippageBips As Integer = 50)
            _slippageBips = New BigInteger(slippageBips) ' 0.5%
            _httpClient = New HttpClient()
            _web3 = web3
        End Sub

        Public Async Function GetEstimateUsdcToEthRate(usdcAmount As BigInteger) As Task(Of QuoteResponseDto)
            Dim innerRes = Await GetQuote(usdcAmount)
            Return New QuoteResponseDto With {
                    .BuyAmount = innerRes.BuyAmount,
                    .BuyToken = innerRes.BuyToken
            }
            '.SellAmount = innerRes.SellAmount,
            '.SellToken = innerRes.SellToken
            '}
        End Function

        Public Async Function GetCowTxStatus(uId As String) As Task(Of String)
            Dim statusResponse = Await _httpClient.GetAsync($"{API_BASE_URL}/orders/{uId}/status")
            Dim statusRespString = Await statusResponse.Content.ReadAsStringAsync()
            Dim statusRespObj = Newtonsoft.Json.JsonConvert.DeserializeObject(Of StatusResponse)(statusRespString)
            Return statusRespObj.type
        End Function

        Protected Async Function GetQuote(usdcAmount As BigInteger, Optional walletAddress As String = "0xD711bD26Bf5B153001a7C0ACcb289782b6f775e9", Optional permitCallData As String = Nothing) As Task(Of QuoteResponseInnerDto) ' walletAddress has random defaul address
            Dim metaData As Object

            If Not String.IsNullOrEmpty(permitCallData) Then
                metaData = New With {
                    .hooks = New With {
                        .pre = {
                            New With {
                                .callData = permitCallData,
                                .dappId = "cow-swap://libs/hook-dapp-lib/permit",
                                .gasLimit = "80000",
                                .target = USDC_ADDRESS
                            }
                        }
                    },
                    .orderClass = New With {.orderClass = "market"},
                    .quote = New With {.slippageBips = _slippageBips, .smartSlippage = True}
                }
            Else
                metaData = New With {
                    .orderClass = New With {.orderClass = "market"},
                    .quote = New With {.slippageBips = _slippageBips, .smartSlippage = True}
                }
            End If

            Dim appDataObject = New With {
                .appCode = "CoW Swap",
                .environment = "production",
                .metadata = metaData,
                .version = "1.14.0"
            }

            Dim appDataJsonString = JsonConvert.SerializeObject(appDataObject)
            Dim appDataHashBytes = New Sha3Keccack().CalculateHash(Encoding.UTF8.GetBytes(appDataJsonString))
            Dim appDataHashHex = appDataHashBytes.ToHex(True)

            Dim quoteReq = New With {
                .sellToken = USDC_ADDRESS,
                .buyToken = ETH_ADDRESS,
                .from = walletAddress,
                .receiver = walletAddress,
                .appData = appDataJsonString,
                .appDataHash = appDataHashHex,
                .sellAmountBeforeFee = usdcAmount.ToString(),
                .kind = "sell",
                .validFor = _validForSeconds,
                .priceQuality = "optimal",
                .signingScheme = "eip712"
            }

            Dim quoteContent = New StringContent(JsonConvert.SerializeObject(quoteReq), Encoding.UTF8, "application/json")
            Dim quoteResponse = Await _httpClient.PostAsync($"{API_BASE_URL}/quote", quoteContent)
            Dim quoteRespString = Await quoteResponse.Content.ReadAsStringAsync()

            If Not quoteResponse.IsSuccessStatusCode Then
                Throw New Exception($"Quote Error: {quoteRespString}")
            End If

            Dim quoteObj = JsonConvert.DeserializeObject(Of QuoteResponse)(quoteRespString)
            Dim q = quoteObj.quote

            Dim buyAmount As BigInteger = BigInteger.Parse(q.buyAmount)
            Dim sellAmount As BigInteger = BigInteger.Parse(q.sellAmount)

            Return New QuoteResponseInnerDto With {
                    .BuyAmount = buyAmount,
                    .SellAmount = sellAmount,
                    .QuoteId = quoteObj.id,
                    .AppDataHashBytes = appDataHashBytes,
                    .AppDataJsonString = appDataJsonString,
                    .AppDataHashHex = appDataHashHex,
                    .BuyToken = q.buyToken,
                    .SellToken = q.sellToken,
                    .ValidTo = q.validTo
                }
        End Function

        Private Async Function GetNonce(walletAddress As String) As Task(Of BigInteger)
            Dim nonceHandler = _web3.Eth.GetContractQueryHandler(Of NoncesFunction)()
            Return Await nonceHandler.QueryAsync(Of BigInteger)(USDC_ADDRESS, New NoncesFunction With {.Owner = walletAddress})
        End Function

        Public Async Function ProcessSwapUsdcToEth(te As TransferEvent) As Task(Of String)
            Dim cowDto = Newtonsoft.Json.JsonConvert.DeserializeObject(Of CowRawTxDto)(te.RawTx)

            Dim signature = cowDto.OrderSignature
            Dim signatureHex As String = ConcatenateSignature(signature)

            Dim finalOrderPayload = New With {
                .sellToken = cowDto.OrderData.SellToken,
                .buyToken = cowDto.OrderData.BuyToken,
                .sellAmount = te.Amount.ToString(),
                .buyAmount = cowDto.OrderData.BuyAmount,
                .validTo = cowDto.OrderData.ValidTo,
                .kind = "sell",
                .partiallyFillable = False,
                .appData = cowDto.OrderData.AppDataJsonString,
                .receiver = cowDto.OrderData.Receiver,
                .feeAmount = cowDto.OrderData.FeeAmount,
                .sellTokenBalance = "erc20",
                .buyTokenBalance = "erc20",
                .from = te.From,
                .signature = signatureHex,
                .signingScheme = "eip712",
                .quoteId = cowDto.OrderData.QuoteId,
                .appDataHash = cowDto.OrderData.AppDataHashHex
            }

            Dim settings = New JsonSerializerSettings With {.ContractResolver = New CamelCasePropertyNamesContractResolver()}
            Dim orderJson = JsonConvert.SerializeObject(finalOrderPayload, settings)

            Dim orderContent = New StringContent(orderJson, Encoding.UTF8, "application/json")
            Dim orderResponse = Await _httpClient.PostAsync($"{API_BASE_URL}/orders", orderContent)
            Dim orderRespString = Await orderResponse.Content.ReadAsStringAsync()
            Return orderRespString
        End Function

        Private Function GetEip712Hash(Of T)(message As T, verifyingContract As String, domainName As String, domainVersion As String) As Byte()
            Dim typedData = New TypedData(Of Eip712Domain) With {
                .Domain = New Eip712Domain With {
                    .Name = domainName,
                    .Version = domainVersion,
                    .ChainId = CHAIN_ID,
                    .VerifyingContract = verifyingContract
                },
                .Types = MemberDescriptionFactory.GetTypesMemberDescription(GetType(Eip712Domain), GetType(T)),
                .PrimaryType = If(GetType(T).GetCustomAttributes(GetType(StructAttribute), True).Length > 0,
                                  CType(GetType(T).GetCustomAttributes(GetType(StructAttribute), True)(0), StructAttribute).Name,
                                  GetType(T).Name)
            }

            Dim encodedData = Eip712TypedDataEncoder.Current.EncodeTypedData(message, typedData)
            Return encodedData
            'Return Sha3Keccack.Current.CalculateHash(encodedData)
        End Function

        Public Function ParseEcdsaSignature(ecSignature As EthECDSASignature) As SignatureResult
            Dim vValue As Integer = 0
            If ecSignature.V IsNot Nothing AndAlso ecSignature.V.Length > 0 Then
                vValue = CInt(New BigInteger(ecSignature.V))
            End If
            Dim result As New SignatureResult With {
                .R = ecSignature.R,
                .S = ecSignature.S,
                .V = vValue
            }
            If result.V < 27 Then result.V += 27

            Return result
        End Function

        Private Function ConcatenateSignature(sig As SignatureResult) As String
            Dim result(64) As Byte
            Array.Copy(sig.R, 0, result, 0, 32)
            Array.Copy(sig.S, 0, result, 32, 32)
            result(64) = CByte(sig.V)
            Return result.ToHex(True)
        End Function

        Public Async Function PrepareSendAsync(walletAddress As String, privateKey As String, coin As CryptoCoin, sellAmount As BigInteger, nonce As BigInteger?) As Task(Of TransferEvent)
            Dim allowanceHandler = _web3.Eth.GetContractQueryHandler(Of AllowanceFunction)()
            Dim currentAllowance = Await allowanceHandler.QueryAsync(Of BigInteger)(USDC_ADDRESS,
                New AllowanceFunction With {.Owner = walletAddress, .Spender = COW_VAULT_RELAYER})

            Dim permitIsGranted As Boolean = currentAllowance >= sellAmount

            If nonce Is Nothing Then
                nonce = Await GetNonce(walletAddress)
            End If

            Dim cowRawTxDto As New CowRawTxDto With {.ItIsCowSwap = True, .PermitPrepearedOrGranted = permitIsGranted}

            Dim res As New TransferEvent(coin, "") With {
                    .RawTx = Newtonsoft.Json.JsonConvert.SerializeObject(cowRawTxDto),
                    .Nonce = nonce,
                    .From = walletAddress,
                    .[To] = walletAddress,
                    .Amount = sellAmount,
                    .SignStatus = eSignTransactionStatus.NotSigned,
                    .IsColdStorage = True
                    }

            Return res
        End Function

        Public Async Function GetPermissionMessage(te As TransferEvent) As Task(Of CowMesageDto)
            Dim nonce = If(te.Nonce = 0, Await GetNonce(te.From), te.Nonce)
            Dim permitDeadline As BigInteger = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + _validForSeconds
            'Dim maxInt As BigInteger = BigInteger.Parse("115792089237316195423570985008687907853269984665640564039457584007913129639935") ' max value

            Dim permitMsg As New UsdcPermitMessage With {
                .Owner = te.From,
                .Spender = COW_VAULT_RELAYER,
                .Value = New BigInteger(te.Amount),
                .Nonce = nonce,
                .Deadline = permitDeadline
            }

            ' 2. Calculate Hash (EIP-712)
            Dim permitHash = GetEip712Hash(permitMsg, USDC_ADDRESS, "USD Coin", "2")
            Return New CowMesageDto With {.MessageHash = permitHash, .MessageDeadLine = permitDeadline}
        End Function

        Public Async Function GetOrderMessage(te As TransferEvent) As Task(Of CowMesageDto)
            Dim cowDto = Newtonsoft.Json.JsonConvert.DeserializeObject(Of CowRawTxDto)(te.RawTx)
            Dim permitCallData As String = Nothing

            If cowDto.PermitSignature IsNot Nothing Then
                permitCallData = New PermitFunction With {
                    .Owner = te.From,
                    .Spender = COW_VAULT_RELAYER,
                    .Value = te.Amount,
                    .Deadline = cowDto.PermitDeadLine,
                    .V = cowDto.PermitSignature.V,
                    .R = cowDto.PermitSignature.R,
                    .S = cowDto.PermitSignature.S
                }.GetCallData().ToHex(True)
            End If

            Dim sellAmount = New BigInteger(te.Amount)
            Dim quoteRes = Await GetQuote(sellAmount, te.From, permitCallData)

            Dim bpsLimit As BigInteger = 10000
            Dim buyAmountWithSlippage = (quoteRes.BuyAmount * (bpsLimit - _slippageBips)) / bpsLimit

            Dim orderMsg As New CowSwapOrder With {
                .SellToken = USDC_ADDRESS,
                .BuyToken = ETH_ADDRESS,
                .Receiver = te.From,
                .SellAmount = sellAmount,
                .BuyAmount = buyAmountWithSlippage,
                .ValidTo = quoteRes.ValidTo,
                .AppData = quoteRes.AppDataHashBytes,
                .FeeAmount = 0,
                .Kind = "sell",
                .PartiallyFillable = False,
                .SellTokenBalance = "erc20",
                .BuyTokenBalance = "erc20"
            }

            Dim orderHash = GetEip712Hash(orderMsg, COW_SETTLEMENT, "Gnosis Protocol", "v2")
            Return New CowMesageDto With {.MessageHash = orderHash, .MessageDeadLine = quoteRes.ValidTo, .OrderMsg = New CowMsgDto With {
                .SellToken = orderMsg.SellToken,
                .BuyToken = orderMsg.BuyToken,
                .BuyAmount = orderMsg.BuyAmount.ToString(),
                .ValidTo = orderMsg.ValidTo,
                .Receiver = orderMsg.Receiver,
                .FeeAmount = orderMsg.FeeAmount.ToString(),
                .AppDataJsonString = quoteRes.AppDataJsonString,
                .QuoteId = quoteRes.QuoteId,
                .AppDataHashHex = quoteRes.AppDataHashHex
            }}
        End Function
    End Class

    Public Class QuoteResponseInnerDto
        Public Property QuoteId As Integer
        Public Property SellAmount As BigInteger
        Public Property BuyAmount As BigInteger
        Public Property SellToken As String
        Public Property BuyToken As String
        Public Property AppDataJsonString As String
        Public Property AppDataHashHex As String
        Public Property AppDataHashBytes As Byte()
        Public Property ValidTo As Integer
    End Class

    ' ==========================================
    ' DATA STRUCTURES
    ' ==========================================

    <Struct("EIP712Domain")>
    Public Class Eip712Domain
        <Parameter("string", "name", 1)> Public Property Name As String
        <Parameter("string", "version", 2)> Public Property Version As String
        <Parameter("uint256", "chainId", 3)> Public Property ChainId As BigInteger?
        <Parameter("address", "verifyingContract", 4)> Public Property VerifyingContract As String
    End Class

    <Struct("Permit")>
    Public Class UsdcPermitMessage
        <Parameter("address", "owner", 1)> Public Property Owner As String
        <Parameter("address", "spender", 2)> Public Property Spender As String
        <Parameter("uint256", "value", 3)> Public Property Value As BigInteger
        <Parameter("uint256", "nonce", 4)> Public Property Nonce As BigInteger
        <Parameter("uint256", "deadline", 5)> Public Property Deadline As BigInteger
    End Class

    <Struct("Order")>
    Public Class CowSwapOrder
        <Parameter("address", "sellToken", 1)> Public Property SellToken As String
        <Parameter("address", "buyToken", 2)> Public Property BuyToken As String
        <Parameter("address", "receiver", 3)> Public Property Receiver As String
        <Parameter("uint256", "sellAmount", 4)> Public Property SellAmount As BigInteger
        <Parameter("uint256", "buyAmount", 5)> Public Property BuyAmount As BigInteger
        <Parameter("uint32", "validTo", 6)> Public Property ValidTo As BigInteger
        <Parameter("bytes32", "appData", 7)> Public Property AppData As Byte()
        <Parameter("uint256", "feeAmount", 8)> Public Property FeeAmount As BigInteger
        <Parameter("string", "kind", 9)> Public Property Kind As String
        <Parameter("bool", "partiallyFillable", 10)> Public Property PartiallyFillable As Boolean
        <Parameter("string", "sellTokenBalance", 11)> Public Property SellTokenBalance As String
        <Parameter("string", "buyTokenBalance", 12)> Public Property BuyTokenBalance As String
    End Class

    <Nethereum.ABI.FunctionEncoding.Attributes.Function("permit")>
    Public Class PermitFunction
        Inherits FunctionMessage
        <Parameter("address", "owner", 1)> Public Property Owner As String
        <Parameter("address", "spender", 2)> Public Property Spender As String
        <Parameter("uint256", "value", 3)> Public Property Value As BigInteger
        <Parameter("uint256", "deadline", 4)> Public Property Deadline As BigInteger
        <Parameter("uint8", "v", 5)> Public Property V As Integer
        <Parameter("bytes32", "r", 6)> Public Property R As Byte()
        <Parameter("bytes32", "s", 7)> Public Property S As Byte()
    End Class

    <Nethereum.ABI.FunctionEncoding.Attributes.Function("nonces", "uint256")>
    Public Class NoncesFunction
        Inherits FunctionMessage
        <Parameter("address", "owner", 1)> Public Property Owner As String
    End Class

    <Nethereum.ABI.FunctionEncoding.Attributes.Function("allowance", "uint256")>
    Public Class AllowanceFunction
        Inherits FunctionMessage
        <Parameter("address", "owner", 1)> Public Property Owner As String
        <Parameter("address", "spender", 2)> Public Property Spender As String
    End Class

    Public Class QuoteResponse
        Public Property quote As QuoteData
        Public Property id As Integer
    End Class

    Public Class QuoteData
        Public Property sellToken As String
        Public Property buyToken As String
        Public Property sellAmount As String
        Public Property buyAmount As String
        Public Property validTo As Integer
        Public Property feeAmount As String
    End Class

    Public Class SignatureResult
        Public Property R As Byte()
        Public Property S As Byte()
        Public Property V As Integer
    End Class


    Public Class StatusResponse
        Public Property type As String
        Public Property value() As Value
    End Class

    Public Class Value
        Public Property solver As String
        Public Property executedAmounts As Executedamounts
    End Class

    Public Class Executedamounts
        Public Property sell As String
        Public Property buy As String
    End Class

End Namespace