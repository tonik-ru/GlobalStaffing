Option Strict On
Imports GlobalStaffing
Imports GlobalStaffing.Biz
Imports GlobalStaffing.DbAccess
Imports System.Data.SqlClient

Public Class MigratePoolForm

    Private CN As SqlConnection = DbConnectionFactory.CreateConnection()

    Private logMessage As String = ""

    Private Async Sub btnRun_Click(sender As Object, e As EventArgs) Handles btnRun.Click
        Dim fromPoolId = Integer.Parse(txtFromPoolId.Text)
        Dim toPoolId = Integer.Parse(txtToPoolId.Text)
        Dim amount24 = Integer.Parse(txtMaxVolume24h.Text)
        Dim txSize = Integer.Parse(txtMaxTxSize.Text)
        Dim minTxSize = 100D
        Dim dstProfileId = Integer.Parse(txtDestProfileId.Text)

        Dim fromDate = DateTime.Now.AddDays(-1)
        Dim MasterCustomerId As Integer = 344

        Dim fromPool = Await ReservePoolMgr.LoadReservePoolByIdAsync(fromPoolId)
        Dim toPool = Await ReservePoolMgr.LoadReservePoolByIdAsync(toPoolId)

        Dim fromCoinCode = cbCoin.SelectedValue.ToString().Split("@"c)(0)
        Dim fromNetwork = cbCoin.SelectedValue.ToString().Split("@"c)(1)

        Dim wTo = toPool.Wallets.FirstOrDefault(Function(x) x.Preferred = 1 AndAlso x.coinCode = fromCoinCode AndAlso x.network = fromNetwork)
        If wTo Is Nothing Then
            MessageBox.Show($"Reserve wallet not found. PoolId: {toPoolId} {fromCoinCode}@{fromNetwork}")
            Return
        End If

        Dim dstProfiles = Await SessionBasket.ProfilesForCustomerAsync(MasterCustomerId)
        Dim dstProfile = dstProfiles.Tables(0).Select().Select(Function(x) New DestinationProfile(x)) _
            .FirstOrDefault(Function(x) x.ID = dstProfileId)

        If dstProfile Is Nothing Then
            Dim msg = $"Destination profile {dstProfileId} not found"
            AppendLog(msg)
            MessageBox.Show(msg)
            Return
        End If

        If cbAnonymous.SelectedItem.ToString() <> dstProfile.Anonymous.ToString() Then
            Dim msg = $"Destination profile Anonymous type is incorrect. Selected: {cbAnonymous.SelectedItem}, in Profile: {dstProfile.Anonymous}"
            AppendLog(msg)
            MessageBox.Show(msg)
            Return
        End If

        Dim pl = ParametersList.Create("customerId", MasterCustomerId) _
            .Add("type", 11) _
            .Add("fromDt", fromDate)
        Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactions", pl)
        Dim trList = ds.Tables(0).Select().Select(Function(x) New Transaction(Nothing, x)).ToList()

        Dim amountDone = trList.Where(Function(x) x.confirmStatus <> eTransactionStatus.Cancelled AndAlso x.type = eTransactionType.Consolidation AndAlso x.notes = "Reserve migration") _
            .Select(Function(x) x.fromAmountFiat) _
            .DefaultIfEmpty() _
            .Sum()

        If amountDone >= amount24 Then
            Dim msg = "24 hrs volume reached"
            AppendLog(msg)
            MessageBox.Show(msg, "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Return
        End If

        Dim amountLeftFiat = Math.Min(amount24 - amountDone, txSize)
        Dim fromWallets = fromPool.Wallets _
            .Where(Function(x) x.coinCode = fromCoinCode AndAlso x.network = fromNetwork) _
            .OrderByDescending(Function(x) x.Preferred) _
            .ToList()

        Dim txsCount = 0
        For Each w In fromWallets
            Dim balanceUsd = Await CoinRates.GetAmountFromCoinAsync(w.coinCode, "USDC", w.Balance)
            If balanceUsd < minTxSize Then Continue For

            Dim amountToUseFiat = Math.Min(balanceUsd, amountLeftFiat)
            Dim amountToUse = 0D
            If balanceUsd - amountLeftFiat < minTxSize Then
                amountToUse = w.Balance
            Else
                amountToUse = Await CoinRates.GetAmountFromFiatAsync(w.coinCode, "USDC", amountToUseFiat)
            End If

            amountLeftFiat -= Await CoinRates.GetAmountFromCoinAsync(w.coinCode, "USDC", amountToUse)
            txsCount += 1

            Await CreateTx(w, wTo, amountToUse, dstProfile, MasterCustomerId)

            If amountLeftFiat <= minTxSize Then Exit For
        Next
    End Sub

    Private Async Function CreateTx(wFrom As ReserveWallet, wTo As ReserveWallet, amount As Decimal, dstProfile As DestinationProfile, customerId As Integer) As Task
        Dim fromAmount = If(wFrom.Balance = amount, -100, amount)
        Dim amountFiat = Await CoinRates.GetAmountFromCoinAsync(wFrom.coinCode, "USDC", amount)

        Dim pl1 = ParametersList.Create("id", 0) _
            .Add("customerID", customerId) _
            .Add("type", eTransactionType.Consolidation) _
            .Add("destinationProfileID", dstProfile.ID) _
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
            .Select(Function(x) $"{x.coinCode}@{x.network}") _
            .Distinct() _
            .ToList()

        cbCoin.DataSource = allCoins

        txtDestProfileId.Text = ReservePoolMgr.GetConsolidationDestinationProfileID(1).ToString()
    End Function

    Private Sub AppendLog(msg As String)
        txtLog.Text &= msg & vbCrLf
    End Sub

End Class