Option Strict On
Imports CoinLoanApi.Models
Imports GlobalStaffing
Imports GlobalStaffing.Biz
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.EthDTO
Imports NBitcoin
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

        Dim amountFiat = Await CoinRates.GetAmountFromCoinAsync("BTC", "USDC", 1)

        Dim consolidationCustomerId = ReservePoolMgr.GetConsolidationCustomerId()
        Dim dstProfileId = ReservePoolMgr.GetConsolidationDestinationProfileID(fromPoolId)

        Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(fromPoolId)
        'Dim fromCoinCode = cbNetwork.SelectedValue.ToString().Split("@"c)(0)
        Dim fromNetwork = cbNetwork.SelectedValue.ToString()

        Dim createdWallets = Await CreatePoolWallets(pool, fromNetwork, targetWalletsCount)
        Dim distributions = Await CreateRandomDistributions(pool, fromNetwork, createdWallets, txSize)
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

    Private Async Function CreateRandomDistributions(pool As ReservePool, network As String, targetWallets As List(Of ReserveWallet), minTxSize As Decimal) As Task(Of List(Of WalletDistribution))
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

            For Each dstW In coinTargetWallets
                If amountLeft <= 0 Then Exit For

                Dim bp = CDec(rnd.Next(CInt(100 / coinTargetWallets.Count / 2), CInt(100 / coinTargetWallets.Count * 1.5)))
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

    Private Function NormalizeAmount(amount As Decimal, decimals As Integer) As Decimal
        Dim normAmount = Math.Truncate(amount * CDec(Math.Pow(10, decimals))) / CDec(Math.Pow(10, decimals))
        Return normAmount
    End Function
End Class
