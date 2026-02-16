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

Namespace CowSwapService
    Public Class CowSwapService
        Private ReadOnly _eth As ExtEthPubic
        Private ReadOnly _slippageBips As BigInteger
        Private ReadOnly API_BASE_URL As String = "https://api.cow.fi/mainnet/api/v1"

        ' ADDRESSES
        Const USDC_ADDRESS As String = "0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48"
        Const ETH_ADDRESS As String = "0xEeeeeEeeeEeEeeEeEeEeeEEEeeeeEeeeeeeeEEeE"

        Private Const CHAIN_ID As Integer = 11155111

        ' Spender for Permit
        Const COW_VAULT_RELAYER As String = "0xC92E8bdf79f0507f65a392B0ab4667716BFE0110"
        ' VerifyingContract for Order
        Const COW_SETTLEMENT As String = "0x9008D19f58AAbD9eD0D60971565AA8510560ab41"

        Sub New()
            _eth = New ExtEthPubic()
            _slippageBips = 50 ' 0.5%
        End Sub

        Public Async Function SwapUsdcToEth(walletAddress As String, sellAmount As BigInteger, privateKey As String, Optional mpcSigData As MpcSignatureData = Nothing) As Task(Of String)
            Dim httpClient As New HttpClient()
            Dim validForSeconds As Integer = 1800 ' 30 min

            Dim allowanceHandler = _eth.GetWeb3.Eth.GetContractQueryHandler(Of AllowanceFunction)()
            Dim currentAllowance = Await allowanceHandler.QueryAsync(Of BigInteger)(USDC_ADDRESS,
                New AllowanceFunction With {.Owner = walletAddress, .Spender = COW_VAULT_RELAYER})

            Dim needPermit As Boolean = currentAllowance < sellAmount
            Dim permitCallData As String = Nothing

            Dim signature As SignatureResult

            If needPermit Then
                ' ---------------------------------------------------------
                ' STEP 1: PERMIT
                ' ---------------------------------------------------------
                Dim nonceHandler = _eth.GetWeb3.Eth.GetContractQueryHandler(Of NoncesFunction)()
                Dim nonce = Await nonceHandler.QueryAsync(Of BigInteger)(USDC_ADDRESS, New NoncesFunction With {.Owner = walletAddress})

                Dim permitDeadline As BigInteger = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + validForSeconds
                Dim maxInt As BigInteger = BigInteger.Parse("115792089237316195423570985008687907853269984665640564039457584007913129639935") ' max value

                Dim permitMsg As New UsdcPermitMessage With {
                    .Owner = walletAddress,
                    .Spender = COW_VAULT_RELAYER,
                    .Value = maxInt,
                    .Nonce = nonce,
                    .Deadline = permitDeadline
                }

                ' 2. Calculate Hash (EIP-712)
                Dim permitHash = GetEip712Hash(permitMsg, USDC_ADDRESS, "USD Coin", "2")

                ' 3. Sign Hash via MPC (Polling loop)
                signature = Await SignHashWithMpcLoopAsync(permitHash, privateKey, mpcSigData)

                ' 4. Create CallData
                permitCallData = New PermitFunction With {
                    .Owner = walletAddress,
                    .Spender = COW_VAULT_RELAYER,
                    .Value = maxInt,
                    .Deadline = permitDeadline,
                    .V = signature.V,
                    .R = signature.R,
                    .S = signature.S
                }.GetCallData().ToHex(True)
            End If

            ' ---------------------------------------------------------
            ' STEP 2: APPDATA
            ' ---------------------------------------------------------
            Dim metaData As Object

            If needPermit AndAlso Not String.IsNullOrEmpty(permitCallData) Then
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

            ' ---------------------------------------------------------
            ' STEP 3: QUOTE
            ' ---------------------------------------------------------

            Dim quoteReq = New With {
                .sellToken = USDC_ADDRESS,
                .buyToken = ETH_ADDRESS,
                .from = walletAddress,
                .receiver = walletAddress,
                .appData = appDataJsonString,
                .appDataHash = appDataHashHex,
                .sellAmountBeforeFee = sellAmount.ToString(),
                .kind = "sell",
                .validFor = validForSeconds,
                .priceQuality = "optimal",
                .signingScheme = "eip712"
            }

            Dim quoteContent = New StringContent(JsonConvert.SerializeObject(quoteReq), Encoding.UTF8, "application/json")
            Dim quoteResponse = Await httpClient.PostAsync($"{API_BASE_URL}/quote", quoteContent)
            Dim quoteRespString = Await quoteResponse.Content.ReadAsStringAsync()

            If Not quoteResponse.IsSuccessStatusCode Then
                Throw New Exception($"Quote Error: {quoteRespString}")
            End If

            Dim quoteObj = JsonConvert.DeserializeObject(Of QuoteResponse)(quoteRespString)
            Dim q = quoteObj.quote

            Dim buyAmount As BigInteger = BigInteger.Parse(q.buyAmount)
            Dim bpsLimit As BigInteger = 10000
            Dim buyAmountWithSlippage = (buyAmount * (bpsLimit - _slippageBips)) / bpsLimit

            ' ---------------------------------------------------------
            ' STEP 4: SIGN ORDER (MPC)
            ' ---------------------------------------------------------
            Dim orderMsg As New CowSwapOrder With {
                .SellToken = USDC_ADDRESS,
                .BuyToken = ETH_ADDRESS,
                .Receiver = walletAddress,
                .SellAmount = sellAmount,
                .BuyAmount = buyAmountWithSlippage,
                .ValidTo = q.validTo,
                .AppData = appDataHashBytes,
                .FeeAmount = 0,
                .Kind = "sell",
                .PartiallyFillable = False,
                .SellTokenBalance = "erc20",
                .BuyTokenBalance = "erc20"
            }

            Dim orderHash = GetEip712Hash(orderMsg, COW_SETTLEMENT, "Gnosis Protocol", "v2")
            signature = Await SignHashWithMpcLoopAsync(orderHash, privateKey, mpcSigData)
            Dim signatureHex As String = ConcatenateSignature(signature)

            ' ---------------------------------------------------------
            ' STEP 5: SEND ORDER
            ' ---------------------------------------------------------

            Dim finalOrderPayload = New With {
                .sellToken = orderMsg.SellToken,
                .buyToken = orderMsg.BuyToken,
                .sellAmount = sellAmount.ToString(),
                .buyAmount = orderMsg.BuyAmount.ToString(),
                .validTo = orderMsg.ValidTo,
                .kind = "sell",
                .partiallyFillable = False,
                .appData = appDataJsonString,
                .receiver = orderMsg.Receiver,
                .feeAmount = orderMsg.FeeAmount.ToString(),
                .sellTokenBalance = "erc20",
                .buyTokenBalance = "erc20",
                .from = walletAddress,
                .signature = signatureHex,
                .signingScheme = "eip712",
                .quoteId = quoteObj.id,
                .appDataHash = appDataHashHex
            }

            Dim settings = New JsonSerializerSettings With {.ContractResolver = New CamelCasePropertyNamesContractResolver()}
            Dim orderJson = JsonConvert.SerializeObject(finalOrderPayload, settings)

            Dim orderContent = New StringContent(orderJson, Encoding.UTF8, "application/json")
            Dim orderResponse = Await httpClient.PostAsync($"{API_BASE_URL}/orders", orderContent)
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

        Private Async Function SignHashWithMpcLoopAsync(signingHash As Byte(), privateKey As String, Optional mpcSigData As MpcSignatureData = Nothing) As Task(Of SignatureResult)
            Dim retryCount As Integer = 0
            Do
                If retryCount > 0 Then
                    Await Task.Delay(3000)
                End If
                retryCount += 1
                Try
                    Dim ecSignature = Await _eth.SignMessage(privateKey, signingHash, mpcSigData)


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
                Catch nsyex As NotSignedYetException
                    mpcSigData = If(mpcSigData, nsyex.MpcSignatureData)
                    Continue Do
                Catch ex As Exception
                    If ex.GetType().Name.Contains("NotSignedYet") OrElse ex.Message.Contains("NotSignedYet") Then

                        Continue Do
                    End If

                    If ex.GetType().Name.Contains("SigningAborted") Then
                        Throw New Exception("MPC Signing Aborted")
                    End If

                    Throw
                End Try
            Loop
        End Function

        Private Function ConcatenateSignature(sig As SignatureResult) As String
            Dim result(64) As Byte
            Array.Copy(sig.R, 0, result, 0, 32)
            Array.Copy(sig.S, 0, result, 32, 32)
            result(64) = CByte(sig.V)
            Return result.ToHex(True)
        End Function

        ''''''''''''''''''''''
        'Public Shared Function SignTypedData(Of T)(message As T, key As EthECKey, verifyingContract As String, domainName As String, domainVersion As String) As SignatureResult
        '    Dim signer = New Eip712TypedDataSigner()

        '    Dim typedData = New TypedData(Of Eip712Domain) With {
        '        .Domain = New Eip712Domain With {
        '            .Name = domainName,
        '            .Version = domainVersion,
        '            .ChainId = CHAIN_ID,
        '            .VerifyingContract = verifyingContract
        '        },
        '        .Types = MemberDescriptionFactory.GetTypesMemberDescription(GetType(Eip712Domain), GetType(T)),
        '        .PrimaryType = If(GetType(T).GetCustomAttributes(GetType(StructAttribute), True).Length > 0,
        '                          CType(GetType(T).GetCustomAttributes(GetType(StructAttribute), True)(0), StructAttribute).Name,
        '                          GetType(T).Name)
        '    }

        '    Return ParseSignature(signer.SignTypedDataV4(message, typedData, key))
        'End Function

        'Private Shared Function ParseSignature(signatureHex As String) As SignatureResult
        '    If signatureHex.StartsWith("0x") Then
        '        signatureHex = signatureHex.Substring(2)
        '    End If

        '    Dim signatureBytes = signatureHex.HexToByteArray()
        '    Dim r(31) As Byte
        '    Dim s(31) As Byte

        '    Array.Copy(signatureBytes, 0, r, 0, 32)
        '    Array.Copy(signatureBytes, 32, s, 0, 32)

        '    Dim v As Integer = signatureBytes(64)
        '    If v < 27 Then v += 27

        '    Return New SignatureResult With {
        '        .R = r,
        '        .S = s,
        '        .V = v
        '    }
        'End Function
    End Class

    Class ExtEthPubic
        Inherits EthBase
        'Sub New()
        '    Url = "https://ethereum-sepolia-rpc.publicnode.com"
        '    web3 = New Web3(Url)
        'End Sub
        Public ReadOnly Property GetWeb3 As Web3
            Get
                Return web3
            End Get
        End Property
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
End Namespace