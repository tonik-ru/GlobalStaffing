Imports System.IO
Imports System.Security.Policy
Imports System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.EthDTO
Imports Microsoft
Imports NBitcoin
Imports Nethereum.RPC
Imports Nethereum.Uniswap.Contracts.UniswapV2Factory
Imports Nethereum.Uniswap.Contracts.UniswapV2Router02
Imports Nethereum.Uniswap.Contracts.UniswapV3Factory
Imports Nethereum.Uniswap.Contracts.UniswapV3Pool
Imports Nethereum.Web3
Imports Nethereum.Web3.Accounts
Imports V3PeripheryMain.Contracts.QuoterV2
Imports V3PeripheryMain.Contracts.SwapRouter

Public Class UniswapTransferForm
    Private Function GetWeb3(privateKey As String) As Web3
        Dim reader = New System.Configuration.AppSettingsReader
        'Dim username = reader.GetValue("EthUsername", GetType(String)) ' ""
        'Dim password = reader.GetValue("EthPassword", GetType(String)) ' "7a046bee5fb4460b98f9c1f15f518eb7"
        Dim url = CStr(reader.GetValue("EthUrl", GetType(String))) ' "https://mainnet.infura.io/v3/b1510d0b17e545b59c3aa96db190a3c0"

        If String.IsNullOrEmpty(privateKey) Then
            Return New Web3(url)
        Else
            Return New Web3(New Account(privateKey), url)
        End If

    End Function

    Private Function DecodePrice(sqrtPriceX96 As Numerics.BigInteger, decimalsToken0 As Integer) As Numerics.BigInteger
        Dim num1 = Numerics.BigInteger.Pow(sqrtPriceX96, 2)
        Dim num2 = Numerics.BigInteger.Pow(10, decimalsToken0)
        Dim res1 = Numerics.BigInteger.Multiply(num1, num2)
        Dim res = Numerics.BigInteger.Divide(res1, Numerics.BigInteger.Pow(2, 192))

        Return res
    End Function

    Public Async Function Uniswap(fromAddress As String, privateKey As String, toAddress As String, fromCoin As CryptoCoin, amount As Decimal, toCoin As CryptoCoin) As Task(Of TransferEvent)



        Dim usdc = "0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48"
        Dim web3 = GetWeb3(privateKey)
        Dim factoryAddress = "0x5C69bEe701ef814a2B6a3EDD4B1652CB9cc5aA6f"
        Dim factoryService = New UniswapV2FactoryService(web3, factoryAddress)
        Dim weth = "0xc02aaa39b223fe8d0a0e5c4f27ead9083c756cc2"
        Dim dai = "0x6b175474e89094c44da98b954eedeac495271d0f"
        Dim pair = Await factoryService.GetPairQueryAsync(usdc, weth)

        Dim factoryV3Address = "0x1F98431c8aD98523631AE4a59f267346ea31F984"
        Dim factory3Service = New UniswapV3FactoryService(web3, factoryV3Address)
        Dim pv3 = Await factory3Service.GetPoolQueryAsync(usdc, weth, 3000)

        Dim v3PoolService = New UniswapV3PoolService(web3, pv3)
        Dim poolInfo = Await v3PoolService.Slot0QueryAsync()
        Dim rate = DecodePrice(poolInfo.SqrtPriceX96, 6)

        Dim routerV2Address = "0x7a250d5630B4cF539739dF2C5dAcb4c659F2488D"
        Dim routerV3Address = "0xe592427a0aece92de3edee1f18e0157c05861564"

        Dim uniswapV2Router02Service = New UniswapV2Router02Service(web3, routerV2Address)
        Dim path = New List(Of String) From {usdc, weth}

        Dim amountToConvert = New Numerics.BigInteger(1600D * Math.Pow(10, 6))

        Dim uniswapV3Router = New SwapRouterService(web3, routerV3Address)
        Dim quoterV2Service = New QuoterV2Service(web3, "0x61fFE014bA17989E743c5F6cB21bF9697530B21e")
        Dim quote = Await quoterV2Service.QuoteExactInputSingleRequestAsync(New V3PeripheryMain.Contracts.QuoterV2.ContractDefinition.QuoteExactInputSingleParams With
                                                                            {
                                                                            .TokenIn = usdc,
                                                                            .TokenOut = weth,
                                                                            .AmountIn = amountToConvert,
                                                                            .Fee = 3000,
                                                                            .SqrtPriceLimitX96 = Numerics.BigInteger.Zero
                                                                            })

        Dim swapResult = Await uniswapV3Router.ExactInputSingleRequestAsync(New V3PeripheryMain.Contracts.SwapRouter.ContractDefinition.ExactInputSingleParams With
                                                     {
                                                     .AmountIn = amountToConvert,
                                                     .TokenIn = usdc,
                                                     .TokenOut = weth,
                                                     .Fee = 3000
                                                     })


        'Dim amountEth = web3.Web3.Convert.ToWei(100)
        Dim amounts = Await uniswapV2Router02Service.GetAmountsOutQueryAsync(10000 * Math.Pow(10, 6), path)
        Dim minAmount = amounts(1) ' New Numerics.BigInteger(CDec(amounts(1)) * 0.9)
        Dim deadline = DateTimeOffset.Now.AddMinutes(5).ToUnixTimeSeconds()

        Dim r2 = Await uniswapV2Router02Service.SwapExactTokensForETHRequestAndWaitForReceiptAsync(amounts(0), minAmount, path, "", deadline)

        'Dim v3Factory = New UniswapV3FactoryService(web3, factoryAddress)
        'Dim pair = v3Factory.

        'Dim uniswapV3RouterService = New Nethereum.Uniswap.Contracts.UniswapV3Pool(web3, routerV2Address);

    End Function

    Private Async Function Button1_Click(sender As Object, e As EventArgs) As Task Handles Button1.Click
        Await Uniswap(Nothing, Nothing, Nothing, Nothing, 0, Nothing)


        'Dim web3 = GetWeb3(privateKey)
        'Dim factoryAddress = "0x5C69bEe701ef814a2B6a3EDD4B1652CB9cc5aA6f"
        'Dim factoryService = New UniswapV2FactoryService(web3, factoryAddress)
        'Dim weth = "0xc02aaa39b223fe8d0a0e5c4f27ead9083c756cc2"
        'Dim dai = "0x6b175474e89094c44da98b954eedeac495271d0f"
        'Dim pair = Await factoryService.GetPairQueryAsync(weth, dai)
    End Function
End Class