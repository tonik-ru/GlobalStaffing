Imports System.Net
Imports System.Numerics
Imports System.Threading
Imports System.Threading.Tasks
Imports GlobalStaffing.Core
Imports GlobalStaffingCrypto.Core
Imports Soss.Client

Public Class GasInfo
    Public Property Network As String
    Public Property LoadDate As DateTime
    Public Property IsLoaded As Boolean
End Class

Public Class GasMgr
    Friend Shared sharedLock As New Object
    Private Shared waiter As SemaphoreSlim = New SemaphoreSlim(1, 1)

    Private Shared loadedGas As Dictionary(Of String, Boolean) = New Dictionary(Of String, Boolean)()
    Private Shared gasLoadState As Dictionary(Of String, GasInfo) = New Dictionary(Of String, GasInfo)()

    Public Shared Function GetGasMultiplier(coinCode As String, network As String) As Integer
        Return GlobalStaffingCrypto.Crypto.GetGasMultiplier(coinCode, network)
    End Function

    Public Shared Function GetGasMultiplier(coin As CryptoCoin) As Integer
        Return GetGasMultiplier(coin.CoinCode, coin.Network)
    End Function

    'Public Shared ReadOnly Property GasMultipier(CoinCode As String) As Integer
    '    Get
    '        Return GetGasMultiplier(CoinCode, Nothing)

    '        'Select Case CoinCode.ToLower
    '        '    Case "usdc", "usdt", "dai"
    '        '        Return 75000
    '        '    Case "eth"
    '        '        Return 21000
    '        '    Case "btc"
    '        '        Return 400
    '        '    Case Else
    '        '        Return 0
    '        'End Select
    '    End Get
    'End Property

    Public Shared Function ConvertTransferSpeedToKey(speed As eTransferSpeed) As String
        Dim key As String = ""

        Select Case speed
            Case eTransferSpeed.Auto
                key = "recommended"
            Case eTransferSpeed.Safe
                key = "safeLow"
            Case eTransferSpeed.Normal
                key = "average"
            Case eTransferSpeed.Fast
                key = "fast"
            Case eTransferSpeed.Urgent, eTransferSpeed.Immediate
                key = "fastest"
        End Select
        Return key
    End Function


    Public Shared Function NetworkFeeUnits(CoinCode As String, Speed As eTransferSpeed) As Decimal
        Select Case CoinCode.ToLower
            Case "usdc", "usdt", "dai", "eth", "btc"
                Dim list = Task.Run(Async Function() Await GasPriceAsync()).GetAwaiter.GetResult

                Dim key = ConvertTransferSpeedToKey(Speed)

                If CoinCode.ToLower = "btc" Then
                    key &= "BTC"
                End If

                'Dim cents As Decimal = list(key) * GasMultipier(CoinCode)
                Dim units As Decimal
                If CoinCode.ToLower = "btc" Then
                    units = CDec(list(key))
                Else
                    ' this is in Gwei
                    units = CDec(list(key)) / 1000000000
                End If
                Return Math.Ceiling(units * 10) / 10
            Case Else
                Return 0
        End Select
    End Function

    'Public Shared Function NetworkFee(CoinCode As String, Speed As eTransferSpeed) As Decimal
    '    Select Case CoinCode.ToLower
    '        Case "usdc", "usdt", "dai", "eth", "btc"
    '            Dim list = Task.Run(Async Function() Await GasPriceAsync()).GetAwaiter.GetResult

    '            Dim key = ConvertTransferSpeedToKey(Speed)

    '            If CoinCode.ToLower = "btc" Then
    '                key &= "BTCUSDC"
    '            Else
    '                key &= "ETHUSDC"
    '            End If

    '            Dim cents As Decimal = list(key) * GasMultipier(CoinCode)
    '            If CoinCode.ToLower = "btc" Then
    '                cents = cents / CDec(100000000)
    '            Else
    '                cents = cents / CDec(Math.Pow(10, 18))
    '            End If
    '            Return Math.Ceiling(cents * 100) / 100
    '        Case Else
    '            Return 0
    '    End Select
    'End Function

    Public Shared Function NetworkFeeV2(coinCode As String, network As String, speed As eTransferSpeed) As Decimal
        Dim coin = CryptoCoinService.Instance.ResolveCoin(coinCode, network)
        Return NetworkFeeV2(coin, speed)
    End Function

    'this returns transfer fee in USDC
    Public Shared Function NetworkFeeV2(coin As CryptoCoin, speed As eTransferSpeed) As Decimal
        Dim coinCode = coin.CoinCode
        Dim list = Task.Run(Async Function() Await GasPriceAsync()).GetAwaiter.GetResult

        Dim key = ConvertTransferSpeedToKey(speed)

        key = $"{key}{coin.Network}USDC"
        Dim gasFee As BigInteger = 0
        If Not list.TryGetValue(key, gasFee) Then
            Return 0
        End If

        Dim nativeCoin = CryptoCoinService.Instance.GetNativeCoin(coin)

        Dim cents As Decimal = gasFee * GetGasMultiplier(coin)
        cents = cents / CDec(Math.Pow(10, nativeCoin.Decimals))
        Return Math.Ceiling(cents * 100) / 100
    End Function

    'for ex this returns 25 000 000 000 (if gas price is 25 gwei)
    'and price in satoshies for BTC
    'so this will match spSaveNetworkGas params
    Public Shared Async Function GetGasPriceForNetwork(coin As CryptoCoin, speed As eTransferSpeed) As Task(Of Decimal)
        Dim coinCode = coin.CoinCode
        Dim list = Await GasPriceAsync().ConfigureAwait(False)

        Dim key = ConvertTransferSpeedToKey(speed)

        key = $"{key}{coin.Network}"
        Dim gasFee As BigInteger = 0
        If Not list.TryGetValue(key, gasFee) Then
            Return 0
        End If
        'Dim multiplier As Decimal = 1
        'If coin.Network = "ETH" Then multiplier = 1000000000

        'Return CDec(gasFee) / multiplier
        Return CDec(gasFee)
    End Function

    Public Shared Async Function GasPriceAsync(Optional ForceRefresh As Boolean = False) As Task(Of Dictionary(Of String, BigInteger))
        Dim key As String = "Gas"

        Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
        Dim output As Dictionary(Of String, BigInteger) = Nothing

        If Web.HttpContext.Current IsNot Nothing Then
            output = CType(Web.HttpContext.Current.Items(key), Dictionary(Of String, BigInteger))
        End If

        If output IsNot Nothing Then
            Return output
        End If

        If ForceRefresh = False Then
            output = CType(cache.Retrieve(key, False), Dictionary(Of String, BigInteger))
        End If

        If output Is Nothing Then
            output = Await RefreshGasPriceAsync.ConfigureAwait(False)
        End If

        If Web.HttpContext.Current IsNot Nothing Then
            Web.HttpContext.Current.Items(key) = output
        End If

        Return output
    End Function

    Private Shared Sub PopulateGasPrices(coin As CryptoCoin, output As Dictionary(Of String, BigInteger), feeRatesStorage As Dictionary(Of String, Decimal), loadedPrices As Dictionary(Of String, BigInteger))
        For Each pair In loadedPrices
            If pair.Key.EndsWith("USDC") = False Then
                feeRatesStorage(pair.Key) = pair.Value
                If pair.Key.EndsWith(coin.Network) Then
                    Dim key2 = pair.Key.Replace(coin.Network, "")
                    feeRatesStorage(key2) = pair.Value
                End If
            End If
            output(pair.Key) = pair.Value
        Next
    End Sub

    Public Shared Async Function RefreshGasPriceAsync() As Task(Of Dictionary(Of String, BigInteger))
        waiter.ExecuteLocked(Sub() loadedGas.Keys.ToList().ForEach(Function(x) loadedGas(x) = False))

        Dim delayMs = 30000
        Dim delay = Task.Delay(delayMs)

        Dim t1 = RecommendedGasPriceAsync().TimeoutAfter(delayMs)
        Dim t2 = RecommendedFeeRateAsync().TimeoutAfter(delayMs)
        Dim allTasks = New List(Of Task) From {t1, t2}
        Dim genericNetworks = (Await SessionBasket.AllCoins().ConfigureAwait(False)) _
            .Where(Function(x) x.IsNative AndAlso GlobalStaffingCrypto.Crypto.AccessorExists(x, Nothing)) _
            .Select(Function(x) x.Network) _
            .Distinct() _
            .ToList()

        Dim genericTasks = genericNetworks.Select(Function(x) GetRecommendedFeeRate(x).TimeoutAfter(delayMs)).ToList()
        allTasks.AddRange(genericTasks)

        If (Await Task.WhenAny(delay, Task.WhenAll(allTasks)).ConfigureAwait(False)) Is delay Then
            'Dim loadedCoinsStr = String.Join(" ", loadedGas.Select(Function(x) $"{x.Key}:{x.Value}"))
            'Throw New gsException($"Cannot get Gas Price. {loadedCoinsStr}")
        End If

        Dim output As New Dictionary(Of String, BigInteger)

        'ETH
        Try
            Dim r1 = Await t1.ConfigureAwait(False)
            For Each pair In r1
                If pair.Key.EndsWith("USDC") = False Then
                    GlobalStaffingCrypto.Crypto.RecommendedGasPrice(pair.Key) = pair.Value
                End If
                output.Add(pair.Key, pair.Value)
            Next
        Catch ex As Exception

        End Try

        'BTC
        Try
            Dim feeRate = Await t2.ConfigureAwait(False)
            Dim btc = CryptoCoinService.Instance.ResolveCoin("BTC", "BTC")
            PopulateGasPrices(btc, output, GlobalStaffingCrypto.Bitcoin.RecommendedFeeRate, feeRate)
        Catch ex As Exception

        End Try

        'all other coins
        For Each gr In genericTasks
            Try
                Dim grRes = Await gr.ConfigureAwait(False)
                If grRes Is Nothing Then Continue For
                PopulateGasPrices(grRes.Coin, output, GlobalStaffingCrypto.Crypto.GetRecommendedFeeRates(grRes.Coin), grRes.FeeRates)
                waiter.ExecuteLocked(Sub() loadedGas(grRes.Coin.Network) = True)
            Catch ex As Exception

            End Try
        Next

        Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
        Dim key As String = "Gas"

        Try
            cache.Insert("lock-" & key, sharedLock, New CreatePolicy(1), False, False)

            Try
                cache.Remove(key)
                cache.Insert(key, output, New CreatePolicy(2, True), True, False)

                Dim CN As New SqlClient.SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim params As New List(Of SqlClient.SqlParameter)
                params.Add(New SqlClient.SqlParameter("@coinCode", "ETH"))
                params.Add(New SqlClient.SqlParameter("@slow", CDec(output("safeLow")) / 1000000000.0))
                params.Add(New SqlClient.SqlParameter("@average", CDec(output("average")) / 1000000000.0))
                params.Add(New SqlClient.SqlParameter("@fast", CDec(output("fast")) / 1000000000.0))
                params.Add(New SqlClient.SqlParameter("@veryfast", CDec(output("fastest")) / 1000000000.0))
                Await DB.ExecuteDTAsync(CN, "spSaveNetworkGas", params.ToArray).ConfigureAwait(False)

                params.Clear()
                params.Add(New SqlClient.SqlParameter("@coinCode", "BTC"))
                params.Add(New SqlClient.SqlParameter("@slow", CDec(output("safeLowBTC"))))
                params.Add(New SqlClient.SqlParameter("@average", CDec(output("averageBTC"))))
                params.Add(New SqlClient.SqlParameter("@fast", CDec(output("fastBTC"))))
                params.Add(New SqlClient.SqlParameter("@veryfast", CDec(output("fastestBTC"))))
                Await DB.ExecuteDTAsync(CN, "spSaveNetworkGas", params.ToArray).ConfigureAwait(False)
            Catch ex As Exception
                Throw New Exception("Populate Cache Error", ex)
            Finally
                cache.Remove("lock-" & key)
            End Try
        Catch ex As Soss.Client.ObjectExistsException
            output = CType(SessionBasket.PollForCachedObj(key), Dictionary(Of String, BigInteger))
        Catch ex As Exception
            Throw New gsException($"Error getting RefreshGasPriceAsync. Err: {ex}")
        End Try

        Using waiter.UseWait()
            For Each kvp In loadedGas
                Dim gi As GasInfo = Nothing
                If Not gasLoadState.TryGetValue(kvp.Key, gi) Then
                    gi = New GasInfo With {.Network = kvp.Key}
                    gasLoadState(gi.Network) = gi
                End If

                'reset to false only if gas was loaded 5+ minutes ago
                If kvp.Value = False AndAlso gi.LoadDate.AddMinutes(5) < DateTime.Now Then
                    gi.IsLoaded = False
                ElseIf kvp.Value = True Then
                    gi.IsLoaded = True
                    gi.LoadDate = DateTime.Now
                End If
            Next

            If loadedGas.Any(Function(x) x.Value = False) Then
                Dim loadedCoinsStr = String.Join(" ", loadedGas.Select(Function(x) $"{x.Key}:{x.Value}"))
                'Throw New gsException($"Cannot get Gas Price. {loadedCoinsStr}")
            End If
        End Using

        Return output
    End Function


    Private Shared Async Function RecommendedGasPriceAsync() As Task(Of Dictionary(Of String, BigInteger))
        waiter.ExecuteLocked(Sub() loadedGas("ETH") = False)
        Try
            Dim prices = Await GlobalStaffingCrypto.Crypto.GetGasPrices().ConfigureAwait(False)

            Dim defaultSpeed As String = ""
            Try
                defaultSpeed = ConfigurationManager.AppSettings.Item("EthSelectGasPrice")
            Catch
            End Try
            If String.IsNullOrEmpty(defaultSpeed) OrElse prices.ContainsKey(defaultSpeed) = False Then defaultSpeed = "average"

            Dim output As New Dictionary(Of String, BigInteger)
            For Each pair In prices
                output.Add(pair.Key, pair.Value)
                'add this line to match other networks format: fastETH, fastBTC, fastTRX
                output.Add($"{pair.Key}ETH", pair.Value)


                Dim Amount As Decimal = CDec(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("ETH", "USDC", CDec(pair.Value)).ConfigureAwait(False))

                output.Add(pair.Key & "ETHUSDC", Amount)

                If pair.Key = defaultSpeed Then
                    output.Add("recommendedETHUSDC", Amount)
                End If
            Next

            waiter.ExecuteLocked(Sub() loadedGas("ETH") = True)

            Return output
        Catch ex As Exception
            If ex.ToString.Contains("No connection could be made because the target machine actively refused it") Then
                Throw New gsException("ETH Node is not accessible. - " & ex.Message)
            Else
                Throw
            End If
        End Try

    End Function

    Private Shared Async Function RecommendedFeeRateAsync() As Task(Of Dictionary(Of String, BigInteger))
        waiter.ExecuteLocked(Sub() loadedGas("BTC") = False)
        Dim prices = Await Bitcoin.GetFeeRates.ConfigureAwait(False)
        Dim defaultSpeed As String = ""
        Try
            defaultSpeed = ConfigurationManager.AppSettings.Item("BtcSelectFeeRate")
        Catch
        End Try
        If String.IsNullOrEmpty(defaultSpeed) Then defaultSpeed = "average"

        Dim output As New Dictionary(Of String, BigInteger)
        For Each pair In prices
            output.Add(pair.Key, pair.Value)

            Dim Amount As Decimal = CDec(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("BTC", "USDC", CDec(pair.Value)).ConfigureAwait(False))

            output.Add(pair.Key & "USDC", Amount)

            If pair.Key = defaultSpeed Then
                output.Add("recommendedBTCUSDC", Amount)
            End If
        Next

        waiter.ExecuteLocked(Sub() loadedGas("BTC") = True)

        Return output

    End Function

    Private Shared Function GetRecommendedFeeRate(network As String) As Task(Of CoinFeeRate)
        Dim coin = CryptoCoinService.Instance.GetNativeCoinForNetwork(network)
        If coin Is Nothing Then
            Return Task.FromResult(Of CoinFeeRate)(Nothing)
        End If

        If Not GlobalStaffingCrypto.Crypto.AccessorExists(coin, Nothing) Then
            Return Task.FromResult(Of CoinFeeRate)(Nothing)
        End If

        Return RecommendedFeeRateForCoinAsync(coin)
    End Function

    Private Shared Async Function RecommendedFeeRateForCoinAsync(coin As CryptoCoin) As Task(Of CoinFeeRate)
        waiter.ExecuteLocked(Sub() loadedGas(coin.Network) = False)
        'If coin.isBtcBlockchain() Then Await Task.Delay(35000)

        Dim prices = Await GlobalStaffingCrypto.Crypto.GetFeeRates(coin).ConfigureAwait(False)

        Dim defaultSpeed = "average"

        Dim output = New Dictionary(Of String, BigInteger)()
        For Each pair In prices
            'here we return "fastestBTC", but for backward compatibility we need both "fastest" and "fastestBTC" in storage
            'without btc we will add in PopulateGasPrices
            Dim feeRateKey = pair.Key
            If Not feeRateKey.EndsWith(coin.Network) Then
                feeRateKey = $"{feeRateKey}{coin.Network}"
            End If
            output.Add(feeRateKey, pair.Value)

            Dim amount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.NativeCoinCode, "USDC", CDec(pair.Value)).ConfigureAwait(False)

            output.Add(feeRateKey & "USDC", amount)

            If pair.Key = defaultSpeed Then
                output($"recommended{coin.Network}USDC") = amount
            End If
        Next

        'loadedGas(coin.CoinCode) = True
        Return New CoinFeeRate With {.Coin = coin, .FeeRates = output}
    End Function

    Public Shared Function IsGasPriceReady(network As String) As Boolean
        Dim gi As GasInfo = Nothing
        gasLoadState.TryGetValue(network.ToUpper(), gi)
        Return gi IsNot Nothing AndAlso gi.IsLoaded
    End Function
End Class
