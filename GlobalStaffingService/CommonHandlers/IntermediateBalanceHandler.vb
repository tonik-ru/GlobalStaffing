Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<DailyStartTime("2:30 pm")>
Public Class IntermediateBalanceHandler
    Inherits CommonHandlerBase

    Private Shared sync As New SemaphoreSlim(1, 1)
    Public Shared ReservePools As List(Of GlobalStaffing.ReservePool) = Nothing
    'Private Shared _InterEthReplenishment As EthReplenishment


    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim dt = Await DB.ExecuteDTAsync(CN, "spGetIntermediateProfile", New SqlParameter() {New SqlParameter("@id", 0)}).ConfigureAwait(False)
            Parallel.ForEach(dt.Select, New ParallelOptions() With {.MaxDegreeOfParallelism = 10}, Sub(x)
                                                                                                       Dim p = New IntermediateProfile() With {.ID = x("id"),
                                                                                                              .entryWallet = x("entryWallet").ToString,
                                                                                                              .privateKeyID = x("privateKeyID").ToString,
                                                                                                              .entryWalletBTC = x("entryWalletBTC").ToString,
                                                                                                              .privateKeyIDBTC = x("privateKeyIDBTC").ToString,
                                                                                                              .lastTransaction = GlobalStaffing.Common.ConvertDate(x("lastTransaction"))}
                                                                                                       GetBalances(p).GetAwaiter.GetResult()
                                                                                                   End Sub)

        Catch ex As Exception
            Logger.Log("IntermediateBalanceHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function GetBalances(ip As IntermediateProfile) As Task
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        For Each coin In CoinList.Where(Function(x) x.isEthBlockchain OrElse x.isBtcBlockchain).OrderByDescending(Function(x) x.CoinCode)
            Try
                Dim wallet As String
                If coin.CoinCode.ToLower = "btc" Then
                    wallet = ip.entryWalletBTC
                Else
                    wallet = ip.entryWallet
                End If

                If String.IsNullOrEmpty(wallet) Then
                    Continue For
                End If

                Dim bal As Decimal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(wallet, coin).ConfigureAwait(False))
                Dim pList As New List(Of SqlParameter)

                bal = bal / CDec(Math.Pow(10, coin.Decimals))
                pList.Add(New SqlParameter("@profileID", ip.ID))
                pList.Add(New SqlParameter("@coinCode", coin.CoinCode))
                pList.Add(New SqlParameter("@balance", bal))
                'Await sync.WaitAsync()
                Try
                    Await DB.ExecuteDTAsync(CN, "spSaveIntermediateBalance", pList.ToArray()).ConfigureAwait(False)
                Finally
                    'sync.Release()
                End Try

                If coin.CoinCode.ToLower = "eth" Then

                    Dim usdBalance As Decimal = Await CoinRates.GetAmountFromCoinAsync(coin.CoinCode, "USD", bal).ConfigureAwait(False)

                    If coin.CoinCode.ToLower <> "btc" AndAlso usdBalance > 10 AndAlso ip.lastTransaction.AddDays(2) < Now Then
                        Await SendFunds(CN, ip, bal, coin).ConfigureAwait(False)
                    ElseIf coin.CoinCode.ToLower = "btc" AndAlso usdBalance > 20 AndAlso ip.lastTransaction.AddDays(2) < Now Then
                        Await SendFunds(CN, ip, bal, coin).ConfigureAwait(False)
                    End If
                End If
            Catch ex As Exception
                Logger.Log("IntermediateBalanceHandler.GetBalances", New Exception("coin: " & coin.CoinCode & " / walletETH: " & ip.entryWallet & " / wallet BTC:" & ip.entryWalletBTC, ex))
            End Try
        Next
    End Function

    'Public ReadOnly Property IntermediateReplenishment As EthReplenishment
    '    Get
    '        If _InterEthReplenishment Is Nothing Then
    '            _InterEthReplenishment = New EthReplenishment
    '            _InterEthReplenishment.AmountFiat = ConfigurationManager.AppSettings.Item("IntermediateReplenishmentAmount")
    '            _InterEthReplenishment.LowLimit = ConfigurationManager.AppSettings.Item("IntermediateReplenishmentLowLimit")
    '            _InterEthReplenishment.FromAddress = ConfigurationManager.AppSettings.Item("IntermediateReplenishmentFromAddress")
    '            _InterEthReplenishment.PrivateKey = ConfigurationManager.AppSettings.Item("IntermediateReplenishmentPrivateKey")
    '        End If

    '        Return _InterEthReplenishment
    '    End Get
    'End Property
    Public ReadOnly Property IntermediateReplenishment As ReplenishmentConfig = New ReplenishmentConfig With {.ReplenishmentType = eReplenishmentType.Intermediate}

    Private Async Function SendFunds(CN As SqlConnection, P As IntermediateProfile, Amount As Decimal, Coin As CryptoCoin) As Task
        'If ReservePools Is Nothing Then
        '    ReservePools = Await GlobalStaffing.ReservePoolMgr.LoadAsync.ConfigureAwait(False)
        'End If
        'Dim PP = ReservePools.FirstOrDefault(Function(X) X.ID = 1)
        'Dim W As ReserveWallet = PP.Wallets.Where(Function(x) x.coinCode = Coin.CoinCode).OrderByDescending(Function(x) x.WalletBalance).FirstOrDefault()
        'If W IsNot Nothing Then
        Dim repl = ReplenishmentHandler.GetReplenishment(P.themeURL, Coin, eReplenishmentType.Intermediate)
        If repl Is Nothing Then
            Throw New ApplicationException($"{IntermediateReplenishment.ReplenishmentType} is not available for {Coin}")
        End If

        Dim transferCoins As Decimal = Amount
        If Coin.CoinCode = "ETH" Then
            transferCoins -= CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice(Nothing)) * GasMgr.GetGasMultiplier(Coin) / CDec(Math.Pow(10, Coin.Decimals))
        ElseIf Coin.CoinCode.ToLower = "btc" Then
            transferCoins -= Bitcoin.RecommendedFeeRate("fast") * GasMgr.GetGasMultiplier(Coin)
        Else
            Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(P.themeURL, Nothing, 0, 0, 0, HandlerBase.GetReplenishmentConfig(eReplenishmentType.Intermediate, C:=Nothing), P.entryWallet, "USD", New Numerics.BigInteger(0 * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))), Coin, "", True).ConfigureAwait(False)
            If String.IsNullOrEmpty(id) Then
                Return
            End If
        End If
        If transferCoins > 0 Then
            Debug.Print("From: " & If(Coin.isBtcBlockchain, P.entryWalletBTC, P.entryWallet) & " To: " & repl.FromAddress & " Amount:" & transferCoins)
            Dim te = Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, If(Coin.isBtcBlockchain, P.entryWalletBTC, P.entryWallet), If(Coin.isBtcBlockchain, P.privateKeyBTC, P.privateKey), Nothing, If(Coin.isBtcBlockchain, P.privateKeyIDBTC, P.privateKeyID), Nothing, repl.FromAddress, Coin, transferCoins * CDec(Math.Pow(10, Coin.Decimals)), Nothing, Nothing, False, False, "gasBack" & P.ID).ConfigureAwait(False)
            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                Logger.Log("IntermediateBalanceHandler.SendETHFunds", "Error in SendAsync From: " & If(Coin.isBtcBlockchain, P.entryWalletBTC, P.entryWallet) & " To: " & repl.FromAddress & " Amount:" & transferCoins & " " & te?.LastError.ToString())
            End If
        End If
        'Else
        '    Logger.Log("IntermediateBalanceHandler.SendETHFunds", "Reserve wallet for " & Coin.CoinCode & " is not found")
        'End If

    End Function
End Class
