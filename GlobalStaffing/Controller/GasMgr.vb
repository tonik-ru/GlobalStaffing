Imports System.Net
Imports System.Numerics
Imports System.Threading.Tasks
Imports Soss.Client

Public Class GasMgr
    Friend Shared sharedLock As New Object

    Public Shared ReadOnly Property GasMultipier(CoinCode As String) As Integer
        Get
            Select Case CoinCode.ToLower
                Case "usdc", "usdt", "dai"
                    Return 75000
                Case "eth"
                    Return 21000
                Case "btc"
                    Return 400
                Case Else
                    Return 0
            End Select
        End Get
    End Property

    Public Shared Function NetworkFeeUnits(CoinCode As String, Speed As eTransferSpeed) As Decimal
        Select Case CoinCode.ToLower
            Case "usdc", "usdt", "dai", "eth", "btc"
                Dim list = Task.Run(Async Function() Await GasPriceAsync()).GetAwaiter.GetResult

                Dim key As String = ""
                Select Case Speed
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
                If CoinCode.ToLower = "btc" Then
                    key &= "BTC"
                End If

                'Dim cents As Decimal = list(key) * GasMultipier(CoinCode)
                Dim units As Decimal
                If CoinCode.ToLower = "btc" Then
                    units = CDec(list(key))
                Else
                    units = CDec(list(key)) / 1000000000
                End If
                Return Math.Ceiling(units * 10) / 10
            Case Else
                Return 0
        End Select
    End Function

    Public Shared Function NetworkFee(CoinCode As String, Speed As eTransferSpeed) As Decimal
        Select Case CoinCode.ToLower
            Case "usdc", "usdt", "dai", "eth", "btc"
                Dim list = Task.Run(Async Function() Await GasPriceAsync()).GetAwaiter.GetResult

                Dim key As String = ""
                Select Case Speed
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
                If CoinCode.ToLower = "btc" Then
                    key &= "BTCUSDC"
                Else
                    key &= "ETHUSDC"
                End If

                Dim cents As Decimal = list(key) * GasMultipier(CoinCode)
                If CoinCode.ToLower = "btc" Then
                    cents = cents / CDec(100000000)
                Else
                    cents = cents / CDec(Math.Pow(10, 18))
                End If
                Return Math.Ceiling(cents * 100) / 100
            Case Else
                Return 0
        End Select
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

    Public Shared Async Function RefreshGasPriceAsync() As Task(Of Dictionary(Of String, BigInteger))
        Dim t1 = RecommendedGasPriceAsync()
        Dim t2 = RecommendedFeeRateAsync()
        Dim delay = Task.Delay(30000)

        If (Await Task.WhenAny(delay, Task.WhenAll(t1, t2)).ConfigureAwait(False)) Is delay Then
            Throw New System.TimeoutException("Cannot get Gas Price")
        End If


        Dim output As New Dictionary(Of String, BigInteger)

        For Each pair In t1.Result
            If pair.Key.EndsWith("USDC") = False Then
                GlobalStaffingCrypto.Crypto.RecommendedGasPrice(pair.Key) = pair.Value
            End If
            output.Add(pair.Key, pair.Value)
        Next
        Dim feeRate = t2.Result
        For Each pair In feeRate
            If pair.Key.EndsWith("USDC") = False Then
                GlobalStaffingCrypto.Bitcoin.RecommendedFeeRate(pair.Key) = pair.Value
            End If
            output.Add(pair.Key, pair.Value)
        Next

        Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
        Dim key As String = "Gas"

        Try
            cache.Insert("lock-" & key, sharedLock, New CreatePolicy(1), False, False)

            Try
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
            Throw New Exception("Error getting RefreshGasPriceAsync", ex)
        End Try

        Return output
    End Function



    Private Shared Async Function RecommendedGasPriceAsync() As Task(Of Dictionary(Of String, BigInteger))
        Try
            Dim prices = Await Crypto.GetGasPrices().ConfigureAwait(False)

            Dim defaultSpeed As String = ""
            Try
                defaultSpeed = ConfigurationManager.AppSettings.Item("EthSelectGasPrice")
            Catch
            End Try
            If String.IsNullOrEmpty(defaultSpeed) OrElse prices.ContainsKey(defaultSpeed) = False Then defaultSpeed = "average"

            Dim output As New Dictionary(Of String, BigInteger)
            For Each pair In prices
                output.Add(pair.Key, pair.Value)

                Dim Amount As Decimal = CDec(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("ETH", "USDC", CDec(pair.Value)).ConfigureAwait(False))

                output.Add(pair.Key & "ETHUSDC", Amount)

                If pair.Key = defaultSpeed Then
                    output.Add("recommendedETHUSDC", Amount)
                End If
            Next

            Return output
        Catch ex As Exception
            If ex.ToString.Contains("No connection could be made because the target machine actively refused it 144.168.49.233:3000") Then
                Throw New gsException("ETH Node is not accessible. - " & ex.Message)
            Else
                Throw
            End If
        End Try

    End Function

    Public Shared Async Function RecommendedFeeRateAsync() As Task(Of Dictionary(Of String, BigInteger))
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

        Return output

    End Function
End Class
