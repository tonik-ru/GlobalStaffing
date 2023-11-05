Option Strict On
Imports CoinLoanApi.Models
Imports GlobalStaffing
Imports GlobalStaffing.Biz
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.EthDTO
Imports NBitcoin
Imports Org.BouncyCastle.Crypto
Imports System.Data.SqlClient

Public Class MigratePoolMasterWallets
    Private CN As SqlConnection = DbConnectionFactory.CreateConnection()
    Private logMessage As String = ""
    Private rnd As Random = New Random()
    Private minWalletBalanceUsd As Double = 20000
    Private lastTxDt As DateTime

    Class BalanceInfo
        Public Property CoinCode As String
        Public Property Balance As Decimal
    End Class

    Class WalletDistribution
        Public Property FromWallet As ReserveWallet
        Public Property ToWallet As ReserveWallet
        Public Property CoinCode As String
        Public Property Network As String
        Public Property Amount As Decimal
    End Class

    Private Async Sub btnRun_Click(sender As Object, e As EventArgs) Handles btnRun.Click
        Try
            Await ProcessPool()
        Catch ex As Exception
            AppendLog($"Error: {ex.Message}")
        End Try
    End Sub

    Private Async Function ProcessPool() As Task
        Dim fromPoolId = Integer.Parse(txtFromPoolId.Text)
        Dim txSize = Integer.Parse(txtMinTxSize.Text)
        Dim targetWalletsCount = Integer.Parse(txtTargetWalletsCount.Text)
        Dim delayMin = Integer.Parse(txtDelayMin.Text)
        Dim delayMax = Integer.Parse(txtDelayMax.Text)
        Dim tryNotToOverlap = cbTryNotToOverlap.Checked

        Dim amountFiat = Await CoinRates.GetAmountFromCoinAsync("BTC", "USDC", 1)

        Dim consolidationCustomerId = ReservePoolMgr.GetConsolidationCustomerId()
        Dim dstProfileId = ReservePoolMgr.GetConsolidationDestinationProfileID(fromPoolId)

        Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(fromPoolId)
        'Dim fromCoinCode = cbNetwork.SelectedValue.ToString().Split("@"c)(0)
        Dim fromNetwork = cbNetwork.SelectedValue.ToString()

        Dim createdWallets = Await CreatePoolWallets(pool, fromNetwork, targetWalletsCount)
        Dim distributions = Await CreateRandomDistributions(pool, fromNetwork, createdWallets, txSize, tryNotToOverlap)
        AppendLog($"Distributions created for {fromNetwork}")

        For Each d In distributions
            Await CreateTx(d.FromWallet, d.ToWallet, d.Amount, dstProfileId, consolidationCustomerId, delayMin, delayMax)
        Next

        Dim srcWallets = distributions.Select(Function(x) x.FromWallet).Distinct().ToList()
        For Each w In srcWallets
            Await MarkWalletAsPreferred(w, 0)
        Next

        For Each w In createdWallets
            Await MarkWalletAsPreferred(w, 1)
        Next
        MessageBox.Show("Migration Complete", "Migration", MessageBoxButtons.OK)
    End Function

    Private Async Function MarkWalletAsPreferred(w As ReserveWallet, preferred As Integer) As Task
        Dim pl = ParametersList.Create("id", w.ID) _
            .Add("preferred", preferred)

        Dim dt = Await DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pl)
    End Function

    Private Async Function CreateTx(wFrom As ReserveWallet, wTo As ReserveWallet, amount As Decimal, dstProfileId As Integer, customerId As Integer, delayMin As Integer, delayMax As Integer) As Task
        Dim fromAmount = amount
        Dim amountFiat = Await CoinRates.GetAmountFromCoinAsync(wFrom.coinCode, "USDC", amount)
        amountFiat = Math.Max(0, amountFiat)

        Dim txDt = If(lastTxDt > DateTime.MinValue, lastTxDt.AddMinutes(rnd.Next(delayMin, delayMax)), DateTime.Now)
        lastTxDt = txDt

        Dim pl1 = ParametersList.Create("id", 0) _
            .Add("customerID", customerId) _
            .Add("type", eTransactionType.Consolidation) _
            .Add("destinationProfileID", dstProfileId) _
            .Add("fromWallet", wFrom.address) _
            .Add("toWallet", wTo.address) _
            .Add("fromCoinCode", wFrom.coinCode) _
            .Add("toCoinCode", wTo.coinCode) _
            .Add("fromNetwork", wFrom.network) _
            .Add("network", wTo.network) _
            .Add("transactionSpeeed", eTransferSpeed.Immediate) _
            .Add("fromAmount", fromAmount) _
            .Add("fromAmountFiat", amountFiat) _
            .Add("fromAmountFixed", True) _ 'now we always use fromAmountFixed=true, even for -100
            .Add("createBy", DBNull.Value) _
            .Add("createDate", txDt) _
            .Add("confirmStatus", eTransactionStatus.Pending) _
            .Add("notes", $"Reserve migration")

        Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveTransaction", pl1.ToArray())
        Dim txId = dt.Rows(0).Field(Of Integer)("id")
        AppendLog($"Created Tx id: {txId}")
    End Function

    Private Async Sub MigratePool_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Await PopulateCoins()
    End Sub

    Private Async Function PopulateCoins() As Task
        Dim p1 = Await ReservePoolMgr.LoadReservePoolByIdAsync(1)
        Dim allCoins = p1.Wallets.Where(Function(x) Not String.IsNullOrEmpty(x.coinCode)) _
            .Select(Function(x) $"{x.network}") _
            .Distinct() _
            .ToList()

        cbNetwork.DataSource = allCoins
    End Function

    Private Sub AppendLog(msg As String)
        txtLog.Text &= msg & vbCrLf
    End Sub

    Private Async Function CreatePoolWallets(pool As ReservePool, network As String, masterWalletsCount As Integer) As Task(Of List(Of ReserveWallet))
        Dim res = New List(Of ReserveWallet)()

        Dim existingWallets = pool.Wallets.Where(Function(x) x.Preferred = 2 AndAlso x.network = network).ToList()
        If existingWallets.Any() Then
            If existingWallets.Select(Function(x) x.address).Distinct().Count() = masterWalletsCount Then
                AppendLog("Found existing wallets. Reusing.")
                Return existingWallets
            Else
                Dim errMsg = $"Found {existingWallets.Count} wallets (preferred=2) but requested {masterWalletsCount}. Please perform a cleanup"
                AppendLog(errMsg)
                Throw New ApplicationException(errMsg)
            End If
        End If

        'Dim walletsRequired = masterWalletsCount - pool.Wallets.Where(Function(x) x.Preferred = 1).Count()
        Dim walletsRequired = masterWalletsCount
        If walletsRequired <= 0 Then Return res

        Dim allCoins = Await SessionBasket.AllCoins()
        Dim nativeCoin = allCoins.First(Function(x) x.Network = network AndAlso x.IsNative)

        For i = 1 To walletsRequired
            Dim wInfo = Await GlobalStaffingCrypto.Crypto.CreateWallet(nativeCoin)
            Dim key = Await GlobalStaffing.Common.SaveVaultStringAsync(wInfo.privateKey)
            'Dim key = New With {.EncodedKey = wInfo.privateKey}

            Dim netCoins = allCoins.Where(Function(x) x.Network = network).ToList()
            For Each c In netCoins
                'we want walletsRequired only for USDC, for ETH lets create only 2 wallets
                If c.Network = "ETH" AndAlso c.CoinCode <> "USDC" AndAlso i > 2 Then
                    Continue For
                End If

                Dim pl = ParametersList.Create("id", -1) _
                    .Add("reserveID", pool.ID) _
                    .Add("address", wInfo.address) _
                    .Add("privateKeyID", key.EncodedKey) _
                    .Add("coinCode", c.CoinCode) _
                    .Add("network", c.Network) _
                    .Add("preferred", 2)

                Dim dt = Await DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pl)
                Dim w2 = dt.Select().Select(Function(x) New ReserveWallet(x)).FirstOrDefault()
                res.Add(w2)
            Next

            AppendLog($"Created wallet: {wInfo.address}")
        Next
        Return res
    End Function

    Private Async Function CreateRandomDistributions_Old(pool As ReservePool, network As String, targetWallets As List(Of ReserveWallet), minTxSize As Decimal, allowOverlap As Boolean) As Task(Of List(Of WalletDistribution))
        Dim res = New List(Of WalletDistribution)()
        Dim poolPrefWallets = pool.Wallets.Where(Function(x) x.Preferred = 1 AndAlso x.network = network).ToList()
        Dim allCoins = Await SessionBasket.AllCoins()

        AppendLog($"Creating distribution for {network}")

        For Each w In poolPrefWallets
            Dim coin = allCoins.FindCoin(w.coinCode, w.network)
            'Dim balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(w.address, coin)) / CDec(Math.Pow(10, coin.Decimals))
            Dim minTxSizeCoin = Await CoinRates.GetAmountFromFiatAsync(w.coinCode, "USDC", minTxSize)
            Dim balance = w.Balance
            Dim amountLeft = balance
            Dim coinTargetWallets = targetWallets.Where(Function(x) x.coinCode = w.coinCode).ToList()
            Shuffle(coinTargetWallets)

            For Each dstW In coinTargetWallets
                If amountLeft <= 0 Then Exit For

                Dim bp = CDec(rnd.Next(CInt(100.0 / coinTargetWallets.Count / 2.0 * 100), CInt(100.0 / coinTargetWallets.Count * 1.5 * 100.0)) / 100.0)
                Dim amountToUse = Math.Max(balance * bp / 100D, minTxSizeCoin)
                amountToUse = NormalizeAmount(Math.Min(amountToUse, amountLeft), coin.Decimals)

                If dstW Is coinTargetWallets.Last() OrElse coin.IsNative Then
                    amountToUse = amountLeft
                End If

                amountLeft -= amountToUse
                If coin.IsNative AndAlso amountLeft = 0 Then
                    amountToUse = -100
                End If
                res.Add(New WalletDistribution With
                {
                    .FromWallet = w,
                    .ToWallet = dstW,
                    .CoinCode = coin.CoinCode,
                    .Network = coin.Network,
                    .Amount = amountToUse
                })
            Next
        Next
        Return res
    End Function

    Private Async Function CreateRandomDistributions(pool As ReservePool, network As String, targetWallets As List(Of ReserveWallet), minTxSize As Decimal, tryNotToOverlap As Boolean) As Task(Of List(Of WalletDistribution))
        Dim res = New List(Of WalletDistribution)()
        Dim allCoins = Await SessionBasket.AllCoins()
        Dim netCoins = allCoins.Where(Function(x) x.Network = network).ToList()

        For Each coin In netCoins
            Dim r1 = Await CreateRandomDistributionsForCoin(pool, network, coin.CoinCode, targetWallets, minTxSize, tryNotToOverlap)
            res.AddRange(r1)
        Next
        res = res.OrderBy(Function(x) x.CoinCode = network).ToList()
        Return res
    End Function

    Private Async Function CreateRandomDistributionsForCoin(pool As ReservePool, network As String, coinCode As String, targetWallets As List(Of ReserveWallet), minTxSize As Decimal, tryNotToOverlap As Boolean) As Task(Of List(Of WalletDistribution))
        Dim res = New List(Of WalletDistribution)()
        Dim poolPrefWallets = pool.Wallets.Where(Function(x) (x.Preferred = 1 OrElse x.ID = 2591) AndAlso x.network = network AndAlso x.coinCode = coinCode).ToList()

        If Not poolPrefWallets.Any() Then
            Return res
        End If

        Dim allCoins = Await SessionBasket.AllCoins()
        Dim coin = allCoins.FindCoin(coinCode, network)
        Dim coinTargetWallets = targetWallets.Where(Function(x) x.coinCode = coinCode).ToList()
        Dim origCoinTargetWallets = coinTargetWallets.ToList()
        Dim totalBalance = poolPrefWallets.Sum(Function(x) x.Balance)
        Dim avgAmountPerWallet = totalBalance / targetWallets.Count
        Dim minTxSizeCoin = Await CoinRates.GetAmountFromFiatAsync(coinCode, "USDC", minTxSize)

        If coinTargetWallets.Count <= 2 Then
            tryNotToOverlap = False
        End If

        AppendLog($"Creating distribution for {coinCode}@{network}, Balance: {totalBalance}")

        For Each w In poolPrefWallets

            'Dim balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(w.address, coin)) / CDec(Math.Pow(10, coin.Decimals))
            Dim balance = w.Balance
            Dim amountLeft = balance
            'Dim coinTargetWallets = targetWallets.Where(Function(x) x.coinCode = w.coinCode).ToList()
            Dim unusedTargetWallets = coinTargetWallets.ToList()
            If unusedTargetWallets.Count = 0 Then
                'Throw New ApplicationException($"No more free wallets")
                unusedTargetWallets = origCoinTargetWallets
            End If
            Shuffle(unusedTargetWallets)

            For Each dstW In unusedTargetWallets
                If amountLeft <= 0 Then Exit For

                Dim amountToUse = Math.Max((CDec(rnd.NextDouble()) + 0.5D) * avgAmountPerWallet, minTxSizeCoin)
                amountToUse = NormalizeAmount(Math.Min(amountToUse, amountLeft), coin.Decimals)

                If dstW Is unusedTargetWallets.Last() OrElse coin.IsNative OrElse (amountLeft - amountToUse) < minTxSizeCoin Then
                    amountToUse = amountLeft
                End If

                amountLeft -= amountToUse
                If coin.IsNative AndAlso amountLeft = 0 Then
                    amountToUse = -100
                End If
                res.Add(New WalletDistribution With
                {
                    .FromWallet = w,
                    .ToWallet = dstW,
                    .CoinCode = coin.CoinCode,
                    .Network = coin.Network,
                    .Amount = amountToUse
                })

                If tryNotToOverlap Then
                    coinTargetWallets.Remove(dstW)
                End If
            Next
        Next
        Return res
    End Function

    Private Function NormalizeAmount(amount As Decimal, decimals As Integer) As Decimal
        Dim normAmount = Math.Truncate(amount * CDec(Math.Pow(10, decimals))) / CDec(Math.Pow(10, decimals))
        Return normAmount
    End Function

    Public Sub Shuffle(Of T)(list As IList(Of T))
        Dim n As Integer = list.Count

        While n > 1
            n -= 1
            Dim k As Integer = rnd.Next(n + 1)
            Dim value As T = list(k)
            list(k) = list(n)
            list(n) = value
        End While
    End Sub
End Class
