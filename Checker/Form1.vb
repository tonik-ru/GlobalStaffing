Imports System.ComponentModel
Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Numerics
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto
Imports Nethereum.Hex.HexConvertors.Extensions
Imports Nethereum.Hex.HexTypes


Public Class Form1
    Property CN As SqlConnection
    Private dateFormatter As IFormatProvider = System.Globalization.CultureInfo.CurrentUICulture
    Private IntProfiles As List(Of IntermediateProfile)

    Private bw As System.ComponentModel.BackgroundWorker

    Private Sub btnCheckLedger_Click(sender As Object, e As EventArgs) Handles btnCheckLedger.Click
        If bw_CheckLedger.IsBusy = False Then
            txtLog.Text = ""
            bw_CheckLedger.RunWorkerAsync()
        End If
    End Sub

    Private Sub Report(item As ReportItem)
        bw.ReportProgress(0, item)
    End Sub

    Private Sub Report(text As String)
        If bw IsNot Nothing Then
            Dim item As New ReportItem(text)
            bw.ReportProgress(0, item)
        Else
            Dim line = Now.ToString(dateFormatter) & ": " & text & vbCrLf
            If txtLog.InvokeRequired Then
                txtLog.Invoke(Sub() txtLog.AppendText(line))
            Else
                txtLog.AppendText(line)
            End If
        End If
    End Sub


    Private Async Function CheckLedger() As Task
        Report("Check Ledger started")
        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Await GetIntermediateProfiles(CN).ConfigureAwait(False)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", 85))
        params.Add(New SqlParameter("@includeBalances", 1))
        Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", params.ToArray).ConfigureAwait(False)
        DS.Relations.Add(New DataRelation("CustomerCoins", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("customerID")))
        DS.Relations.Add(New DataRelation("CustomerAccounts", DS.Tables(0).Columns("id"), DS.Tables(2).Columns("customerID")))
        DS.Relations.Add(New DataRelation("LastBlocks", DS.Tables(0).Columns("id"), DS.Tables(4).Columns("customerID")))
        For Each R As DataRow In DS.Tables(0).Rows
            Await CheckLedger(New Customer(R, R.GetChildRows("CustomerCoins"), R.GetChildRows("CustomerAccounts")), R).ConfigureAwait(False)
        Next
        Report("Check Ledger ended")
    End Function

    Private Async Function GetIntermediateProfiles(CN As SqlConnection) As Task
        Report("Get intermediate profiles")
        Dim dt = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, "select id, entryWallet, entryWalletBTC, privateKeyID, privateKeyIDBTC, intermediateSegmentID from intermediateProfile where entryWallet is not null or entryWalletBTC is not null", Nothing, False).ConfigureAwait(False)
        IntProfiles = dt.Select().Select(Function(x) New IntermediateProfile() With {
            .ID = GlobalStaffing.Common.ConvertInteger(x("id")),
            .entryWallet = GlobalStaffing.Common.ConvertString(x("entryWallet")),
            .entryWalletBTC = GlobalStaffing.Common.ConvertString(x("entryWalletBTC")),
            .privateKeyID = GlobalStaffing.Common.ConvertString(x("privateKeyID")),
            .privateKeyIDBTC = GlobalStaffing.Common.ConvertString(x("privateKeyIDBTC"))
                                         }).ToList
    End Function

    Private Async Function CheckLedger(C As Customer, R As DataRow) As Task
        Report("Customer " & C.Name & " ID: " & C.ID)
        Dim ds = GlobalStaffing.SessionBasket.Plaids(C.ID)
        Dim Plaids = ds.Tables(1).Select.Select(Function(x) New PlaidAccount(x)).ToList()
        Dim PlaidTokens = ds.Tables(0).Select.Select(Function(x) New PlaidToken(x, Plaids)).ToList()
        Dim Apps = GlobalStaffing.SessionBasket.Apps(C.ID).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
        Dim Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb"), .Network = Row("network").ToString, .isCredit = Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = Common.ConvertInteger(Row("creditCustomerID"))}).ToList()
        Dim Wallets = R.GetChildRows("CustomerAccounts").Select(Function(Row) New CustomerAccount(Row, Apps, Plaids)).Where(Function(x) x.typeID = eAccountType.IncomeWallet OrElse x.typeID = eAccountType.StorageWallet).ToList()

        Report(Wallets.Count & " wallets found")

        For Each W In Wallets
            Await CheckLedger(C, Coins, W)
        Next
    End Function

    Private Async Function CheckLedger(C As Customer, Coins As List(Of CryptoCoin), W As CustomerAccount) As Task
        Report("Checking wallet " & W.address)
        Dim coin = Coins.FindCoin(W.CoinCode, W.network)
        Dim trList = Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({W.address}, {coin}.ToList, #1/1/2019#).ConfigureAwait(False)
        Report(vbTab & "got " & trList.Count & " transactions from blockchain")
        Dim IncomeList = trList.Where(Function(x) x.To.ToLower <> x.From.ToLower AndAlso x.To.ToLower = W.address.ToLower).ToList
        Dim SpentList = trList.Where(Function(x) x.To.ToLower <> x.From.ToLower AndAlso x.From.ToLower = W.address.ToLower).ToList
        Report(vbTab & IncomeList.Count & " income transactions and " & SpentList.Count & " spending transactions")

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", C.ID))
        params.Add(New SqlParameter("@address", W.address))

        Dim dtTrans = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, "select * from transactions where customerID=@customerID and (fromWallet=@address or toWallet=@address)", params.ToArray, False).ConfigureAwait(False)
        Dim Trans = dtTrans.Select.Select(Function(x) New Transaction(CN, x)).ToList
        Report(vbTab & "got " & Trans.Count & " transactions from database")

        Dim dtInt = Await DB.ExecuteTextDTAsync(CN, "select * from intermediateTransaction where customerid=@customerID", {New SqlParameter("@customerID", C.ID)}, False).ConfigureAwait(False)
        Dim IntTrans = dtInt.Select.Select(Function(x) New IntermediateTransaction(x)).ToList
        Report(vbTab & "got " & IntTrans.Count & " intermediate transactions from database")

        For Each TE In IncomeList
            Dim txID = TE.TxID.EnsureHexPrefix.ToLower
            Dim T = Trans.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = txID)
            If T Is Nothing Then
                Report(vbTab & "Income transaction not found in database " & txID)
            Else
                Dim amount = TE.Amount / CDec(Math.Pow(10, coin.Decimals))
                If T.toAmount <> amount Then
                    Report(vbTab & "Income transaction has different amount in database " & txID & " database: " & T.toAmount & " blockchain: " & amount)
                End If
                If (coin.CoinCode.ToLower = "usdc" OrElse coin.CoinCode.ToLower = "usdt") AndAlso T.toAmountFiat <> amount Then
                    Report(vbTab & "Income transaction has different FIAT amount in database " & txID & " database: " & T.toAmountFiat & " blockchain: " & amount)
                End If
            End If
        Next
        Dim dbIncList = Trans.Where(Function(x) x.toAddress.EnsureHexPrefix.ToLower = W.address.EnsureHexPrefix.ToLower AndAlso Not String.IsNullOrEmpty(x.txID) AndAlso x.txID.ToLower <> "n/a").ToList
        For Each T In dbIncList
            If IncomeList.FirstOrDefault(Function(x) x.TxID.ToLower = T.txID.ToLower) Is Nothing Then
                Report(vbTab & "Income transaction not found on blockchain " & T.txID)
            End If
        Next
        Dim TotalIncomeBlockchain = IncomeList.Sum(Function(x) x.Amount) / CDec(Math.Pow(10, coin.Decimals))
        Dim TotalIncomeDatabase = Trans.Where(Function(x) Not String.IsNullOrEmpty(x.txID) AndAlso x.txID.ToLower <> "n/a" AndAlso x.toAddress.EnsureHexPrefix.ToLower = W.address.EnsureHexPrefix.ToLower AndAlso (x.confirmStatus = eTransactionStatus.Complete OrElse x.confirmStatus = eTransactionStatus.Cancelled OrElse x.confirmStatus = eTransactionStatus.SentToDestination)).Sum(Function(x) x.toAmount)
        Dim TotalIncomeFakeRefund = Trans.Where(Function(x) x.type = eTransactionType.Refund AndAlso x.txID.ToLower = "n/a" AndAlso x.toAddress.EnsureHexPrefix.ToLower = W.address.EnsureHexPrefix.ToLower AndAlso (x.confirmStatus = eTransactionStatus.Complete OrElse x.confirmStatus = eTransactionStatus.Cancelled OrElse x.confirmStatus = eTransactionStatus.SentToDestination)).Sum(Function(x) x.toAmount)
        If TotalIncomeBlockchain <> TotalIncomeDatabase Then
            Report(vbTab & "Total income in blockchain: " & TotalIncomeBlockchain)
            Report(vbTab & "Total income in database:   " & TotalIncomeDatabase & " + income in fake refunds: " & TotalIncomeFakeRefund)
        End If

        For Each TE In SpentList
            Dim txID = TE.TxID.EnsureHexPrefix.ToLower
            Dim T = Trans.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = txID)
            Dim IT As IntermediateTransaction = Nothing
            If T Is Nothing Then
                IT = IntTrans.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = txID)
                If IT IsNot Nothing Then
                    T = Trans.FirstOrDefault(Function(x) x.id = IT.parentTransactionID)
                    If T Is Nothing Then
                        Report(vbTab & "Parent transaction not found for intermediate transaction " & IT.ID & " txID: " ^ txID)
                    End If
                End If
            End If
            If T Is Nothing AndAlso IT Is Nothing Then
                Report(vbTab & "Spending transaction not found in database " & txID)
            Else
                Dim amount = TE.Amount / CDec(Math.Pow(10, coin.Decimals))
                If IT IsNot Nothing Then
                    If IT.amount <> amount Then
                        Report(vbTab & "Spending transaction has different amount in database " & txID & " database(IT): " & IT.amount & " blockchain: " & amount)
                    End If
                Else
                    If T.fromAmount <> amount Then
                        Report(vbTab & "Spending transaction has different amount in database " & txID & " database: " & T.fromAmount & " blockchain: " & amount)
                    End If
                End If
                If T IsNot Nothing Then
                    If (coin.CoinCode.ToLower = "usdc" OrElse coin.CoinCode.ToLower = "usdt") AndAlso T.fromAmountFiat <> amount Then
                        Report(vbTab & "Spending transaction has different FIAT amount in database " & txID & " database: " & T.fromAmountFiat & " blockchain: " & amount)
                    End If
                End If
            End If
        Next
        Dim dbSpentList = Trans.Where(Function(x) x.fromAddress.ToLower = W.address.ToLower AndAlso Not String.IsNullOrEmpty(x.txID) AndAlso x.txID.ToLower <> "n/a").ToList
        For Each T In dbSpentList
            If SpentList.FirstOrDefault(Function(x) x.TxID.ToLower = T.txID.ToLower) Is Nothing Then
                Dim iT = IntTrans.FirstOrDefault(Function(x) x.parentTransactionID = T.id)
                If iT Is Nothing OrElse SpentList.FirstOrDefault(Function(x) x.TxID.ToLower = iT.txID.ToLower) Is Nothing Then
                    Report(vbTab & "Spending transaction not found on blockchain " & T.txID)
                End If
            End If
        Next
        Dim TotalSpentBlockchain = SpentList.Sum(Function(x) x.Amount) / CDec(Math.Pow(10, coin.Decimals))
        Dim TotalSpentDatabase = Trans.Where(Function(x) Not String.IsNullOrEmpty(x.txID) AndAlso x.txID.ToLower <> "n/a" AndAlso x.fromAddress.EnsureHexPrefix.ToLower = W.address.EnsureHexPrefix.ToLower AndAlso (x.confirmStatus = eTransactionStatus.Complete OrElse x.confirmStatus = eTransactionStatus.Cancelled OrElse x.confirmStatus = eTransactionStatus.SentToDestination)).Sum(Function(x) x.fromAmount)
        Dim TotalSpentCancelled = Trans.Where(Function(x) (x.txID.ToLower = "n/a" OrElse String.IsNullOrEmpty(x.txID)) AndAlso x.fromAddress.EnsureHexPrefix.ToLower = W.address.EnsureHexPrefix.ToLower AndAlso (x.confirmStatus = eTransactionStatus.Complete OrElse x.confirmStatus = eTransactionStatus.Cancelled OrElse x.confirmStatus = eTransactionStatus.SentToDestination)).Sum(Function(x) x.fromAmount)
        If TotalSpentBlockchain <> TotalSpentDatabase Then
            Report(vbTab & "Total spent in blockchain: " & TotalSpentBlockchain)
            Report(vbTab & "Total spent in database:   " & TotalSpentDatabase & " + spent w/o txID: " & TotalSpentCancelled)
        End If
        Dim TotalBlockchain = TotalIncomeBlockchain - TotalSpentBlockchain
        Dim TotalDatabase = TotalIncomeDatabase + TotalIncomeFakeRefund - TotalSpentDatabase - TotalSpentCancelled
        If TotalBlockchain <> TotalDatabase Then
            Report(vbTab & "Total blockchain: " & TotalBlockchain)
            Report(vbTab & "Total database  : " & TotalDatabase)
        End If

    End Function

    Private Sub bw_CheckLedger_DoWork(sender As Object, e As System.ComponentModel.DoWorkEventArgs) Handles bw_CheckLedger.DoWork
        bw = sender
        Dim tsk = Task.Run(AddressOf CheckLedger)
        tsk.GetAwaiter().GetResult()
    End Sub

    Private Sub bw_CheckLedger_ProgressChanged(sender As Object, e As System.ComponentModel.ProgressChangedEventArgs) Handles bw_CheckLedger.ProgressChanged
        Dim item As ReportItem = e.UserState
        Dim line = item.Time.ToString(dateFormatter) & ": " & item.Text & vbCrLf
        txtLog.AppendText(line)
    End Sub

    Private Sub bw_CheckLedger_RunWorkerCompleted(sender As Object, e As System.ComponentModel.RunWorkerCompletedEventArgs) Handles bw_CheckLedger.RunWorkerCompleted
        If e.Error IsNot Nothing Then
            txtLog.AppendText(e.Error.ToString & vbCrLf)
        End If
    End Sub

    Dim checkOnly As Boolean
    Private Sub btnAdjustLedger_Click(sender As Object, e As EventArgs) Handles btnAdjustLedger.Click
        If bw_AdjustLedger.IsBusy = False Then
            checkOnly = chkAdjust.Checked
            txtLog.Text = ""
            bw_AdjustLedger.RunWorkerAsync()
        End If
    End Sub

    Private Sub bw_AdjustLedger_DoWork(sender As Object, e As System.ComponentModel.DoWorkEventArgs) Handles bw_AdjustLedger.DoWork
        bw = sender
        Dim tsk = Task.Run(AddressOf AdjustLedger)
        tsk.GetAwaiter().GetResult()
    End Sub

    Private Sub bw_AdjustLedger_ProgressChanged(sender As Object, e As System.ComponentModel.ProgressChangedEventArgs) Handles bw_AdjustLedger.ProgressChanged
        Dim item As ReportItem = e.UserState
        Dim line = item.Time.ToString(dateFormatter) & ": " & item.Text & vbCrLf
        txtLog.AppendText(line)
    End Sub

    Private Sub bw_AdjustLedger_RunWorkerCompleted(sender As Object, e As System.ComponentModel.RunWorkerCompletedEventArgs) Handles bw_AdjustLedger.RunWorkerCompleted
        If e.Error IsNot Nothing Then
            txtLog.AppendText(e.Error.ToString & vbCrLf)
        End If
    End Sub

    Private Async Function AdjustLedger() As Task
        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ds As DataSet
        Dim CustomerID As Integer = 59

        If CustomerID > 0 Then
            ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0), New SqlParameter("@id", CustomerID)}).ConfigureAwait(False)
        Else
            ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0)}).ConfigureAwait(False)
        End If

        ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
        ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
        ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))

        For Each R As DataRow In ds.Tables(0).Select().OrderBy(Function(x) x("id"))
            'customer loop
            CustomerID = GlobalStaffing.Common.ConvertInteger(R("id"))

            If CustomerID = 168 Then 'skip batch customer
                Continue For
            End If

            Dim Apps = GlobalStaffing.SessionBasket.Apps(CustomerID).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
            Dim Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb"), .Network = Row("network").ToString, .isCredit = Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = Common.ConvertInteger(Row("creditCustomerID"))}).ToList()
            Dim Wallets = R.GetChildRows("CustomerAccounts").Select(Function(Row) New CustomerAccount(Row, Apps, New List(Of PlaidAccount))).ToList()
            Dim wList = Wallets.Where(Function(x) x.typeID = eAccountType.IncomeWallet OrElse (x.typeID = eAccountType.InternalUse AndAlso x.PrivateKeyID <> "")).ToList
            Report(CustomerID & ": " & GlobalStaffing.Common.ConvertString(R("name")))
            Dim profileID As Integer = 0
            For Each W In wList
                If W.address = "" Then
                    Continue For
                End If
                'wallets loop
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@cid", CustomerID))
                pList.Add(New SqlParameter("@a", W.address))
                pList.Add(New SqlParameter("@u", 0))
                pList.Add(New SqlParameter("@c", W.CoinCode))
                Dim DT = Await DB.ExecuteTextDTAsync(CN, "SELECT * FROM ftAvailableBalanace (@cid,@a,@u,@c,1)", pList.ToArray, False).ConfigureAwait(False)
                Dim dbAmount As Decimal = GlobalStaffing.Common.ConvertDecimal(DT.Rows(0)("amountCoin"))
                Dim dbPending As Decimal = GlobalStaffing.Common.ConvertDecimal(DT.Rows(0)("amountCoinPending"))
                Dim dbToPending As Decimal = GlobalStaffing.Common.ConvertDecimal(DT.Rows(0)("toAmountCoinPending"))

                Dim address As String = W.address
                Dim coinCode As String = W.CoinCode
                Dim network As String = W.network
                If Not String.IsNullOrEmpty(W.bbAddress) Then
                    address = W.bbAddress
                    coinCode = W.bbCoinCode
                    network = "BB"
                End If
                Dim coin = Coins.FindCoin(coinCode, network)
                Dim bcAmount As Decimal
                If coin IsNot Nothing Then

                    For i = 1 To 5
                        Try
                            bcAmount = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                            Exit For
                        Catch ex As Exception
                            If i = 5 Then
                                Throw
                            Else
                                Threading.Thread.Sleep(500)
                            End If
                        End Try
                    Next

                    'If coin.isUSDCoin Then
                    '    bcAmount = Math.Round(bcAmount, 2)
                    'End If
                    If dbAmount <> bcAmount AndAlso
                        (dbAmount + dbPending) <> bcAmount AndAlso
                        (dbAmount + dbToPending) <> bcAmount AndAlso
                        (dbAmount + dbToPending + dbPending) <> bcAmount Then
                        If profileID = 0 Then
                            DT = Await DB.ExecuteTextDTAsync(CN, "select top 1 id from destinationProfile where customerID=@cid and profileType =1 and incomingTransfer =1", {New SqlParameter("@cid", CustomerID)}, False)
                            If DT.Rows.Count > 0 Then
                                profileID = GlobalStaffing.Common.ConvertInteger(DT.Rows(0)("id"))
                            End If
                        End If
                        Dim amount As Decimal = bcAmount - (dbAmount + dbToPending + dbPending)
                        Dim amountFiat As Decimal = 0 'Await GlobalStaffing.CoinRates.ConvertAmountAsync(coin.CoinCode, GlobalStaffing.Common.ConvertString(R("fiatCode")), amount).ConfigureAwait(False)
                        Report("   " & W.address & " " & W.CoinCode & "(" & W.network & ") DB: " & (dbAmount + dbToPending + dbPending) & " BC: " & bcAmount & " Diff: " & (dbAmount + dbToPending + dbPending) - bcAmount)

                        If Not checkOnly Then
                            pList.Clear()
                            pList.Add(New SqlParameter("@id", -1))
                            pList.Add(New SqlParameter("@customerID", CustomerID))
                            pList.Add(New SqlParameter("@fromWallet", "n/a"))
                            pList.Add(New SqlParameter("@toWallet", W.address))
                            pList.Add(New SqlParameter("@fromCoinCode", W.CoinCode))
                            pList.Add(New SqlParameter("@toCoinCode", W.CoinCode))
                            pList.Add(New SqlParameter("@fromAmount", amount))
                            pList.Add(New SqlParameter("@toAmount", amount))
                            pList.Add(New SqlParameter("@fromAmountFiat", amountFiat))
                            pList.Add(New SqlParameter("@toAmountFiat", amountFiat))
                            pList.Add(New SqlParameter("@type", eTransactionType.Incoming))
                            pList.Add(New SqlParameter("@confirmStatus", 2))
                            pList.Add(New SqlParameter("@confirmDate", Now))
                            pList.Add(New SqlParameter("@txID", "n/a"))
                            pList.Add(New SqlParameter("@destinationProfileID", profileID))
                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                            pList.Add(New SqlParameter("@createDate", #1/1/2019#))
                            pList.Add(New SqlParameter("@notes", "auto ledger adjustment " & Today.ToShortDateString))
                            Dim dtSave As DataTable = Await ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                        End If
                    End If
                Else
                    Report("   " & W.address & " Error: Coin " & coinCode & " in network: " & network & " is not found")
                End If
            Next

        Next
        Report("completed.")
    End Function

    Private transferLooseTo As String
    Private transferInterLooseTo As String
    Private Sub btnLooseBalance_Click(sender As Object, e As EventArgs) Handles btnLooseBalance.Click
        If bw_LooseBalance.IsBusy = False Then
            txtLog.Text = ""

            If cboLoose.SelectedIndex > 0 Then
                transferLooseTo = cboLoose.SelectedItem
            Else
                transferLooseTo = ""
            End If

            If cboLooseInter.SelectedIndex > 0 Then
                transferInterLooseTo = cboLooseInter.SelectedItem
            Else
                transferInterLooseTo = ""
            End If

            bw_LooseBalance.RunWorkerAsync()
        End If
    End Sub
    Private Sub bw_LooseBalance_DoWork(sender As Object, e As System.ComponentModel.DoWorkEventArgs) Handles bw_LooseBalance.DoWork
        bw = sender
        Dim tsk = Task.Run(AddressOf LooseBalance)
        tsk.GetAwaiter().GetResult()
    End Sub

    Private Sub bw_LooseBalance_ProgressChanged(sender As Object, e As System.ComponentModel.ProgressChangedEventArgs) Handles bw_LooseBalance.ProgressChanged
        Dim item As ReportItem = e.UserState
        Dim line = item.Time.ToString(dateFormatter) & ": " & item.Text & vbCrLf
        txtLog.AppendText(line)
    End Sub

    Private Sub bw_LooseBalance_RunWorkerCompleted(sender As Object, e As System.ComponentModel.RunWorkerCompletedEventArgs) Handles bw_LooseBalance.RunWorkerCompleted
        If e.Error IsNot Nothing Then
            txtLog.AppendText(e.Error.ToString & vbCrLf)
        End If
    End Sub

    Private Async Function LooseBalance() As Task
        Report("Check Ledger started")
        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim DT = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, "Select cc.*, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress  
    From dbo.customerCoinCode cc
    inner Join etherToken et on cc.coinCode = et.coinCode and cc.network=et.network", Nothing, False).ConfigureAwait(False)
        Dim Coins = DT.Rows.Cast(Of DataRow).ToList.Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb"), .Network = Row("network").ToString, .isCredit = Common.ConvertBoolean(Row("isCredit"))}).ToList()


        DT = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, "
Select c.fiatCode, app.id, c.id, c.name 'customer' ,app.name,app.bankID,app.secretKeyID, isnull(app.bankName,'USDC') 'bankName', max(t.createDate) 'dt' 
	,case when app.archiveDate is not null or app.deleteDate is not null then 0 else 1 end 'active'
from customerApp app inner join customer c on c.id = app.customerID 
    Left Join transactions t on (t.fromGroupID = app.groupID Or t.toGroupID = app.groupID)
where exchangeID Is null And bankID Is Not null And cardExternalID Is null and groupID is not null and secretKeyID is not null 
group by fiatcode,app.id, c.id, c.name, app.name, app.bankID,app.secretKeyID, app.bankName,app.archiveDate,app.deleteDate", Nothing, False).ConfigureAwait(False)

        Dim ethCoin = Coins.FindCoin("ETH", "ETH")

        If transferLooseTo <> "" OrElse transferInterLooseTo <> "" Then
            Await GlobalStaffing.GasMgr.RefreshGasPriceAsync().ConfigureAwait(False)
        End If

        For Each R As DataRow In DT.Rows
            Try
                Dim coin = Coins.FindCoin(R("bankName").ToString, R("network").ToString)
                If R("active") = 0 Then
                    Dim bcAmount = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(R("bankID"), coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    If bcAmount > 0 Then
                        Dim amountFiat As Decimal = Await GlobalStaffing.CoinRates.ConvertAmountAsync(coin.CoinCode, GlobalStaffing.Common.ConvertString(R("fiatCode")), bcAmount).ConfigureAwait(False)
                        Report(vbTab & "1" & vbTab & R("id").ToString & vbTab & R("customer").ToString & vbTab & R("name").ToString & vbTab & R("bankID").ToString & vbTab & coin.CoinCode & vbTab & amountFiat.ToString & vbTab & R("dt").ToString)
                    End If
                End If

                If coin.CoinCode.ToUpper <> "BTC" AndAlso coin.CoinCode.ToUpper <> "ETH" AndAlso DT.Select("bankID = '" & R("bankID") & "' and bankName = 'ETH'").Count = 0 Then
                    Dim bcAmount = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(R("bankID"), ethCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, ethCoin.Decimals))
                    If bcAmount > 0 Then
                        Dim amountFiat As Decimal = Await GlobalStaffing.CoinRates.ConvertAmountAsync(ethCoin.CoinCode, GlobalStaffing.Common.ConvertString(R("fiatCode")), bcAmount).ConfigureAwait(False)
                        Report(vbTab & "1" & vbTab & R("id").ToString & vbTab & R("customer").ToString & vbTab & R("name").ToString & vbTab & R("bankID").ToString & vbTab & "ETH" & vbTab & amountFiat.ToString & vbTab & R("dt").ToString & vbTab)

                        If amountFiat > 20 AndAlso transferLooseTo <> "" AndAlso (R("dt") Is DBNull.Value OrElse CDate(R("dt")).AddDays(21) < Today) Then
                            Dim maxGasSpeed As String = "fast"
                            Dim toAddress As String = transferLooseTo
                            Dim pk = Await GlobalStaffing.Common.GetVaultStringAsync(R("secretKeyID")).ConfigureAwait(False)

                            Dim gas = CDec(Await GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(pk, toAddress, ethCoin, bcAmount * CDec(Math.Pow(10, ethCoin.Decimals)), maxGasSpeed).ConfigureAwait(False))

                            Dim gasPrice = CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice(maxGasSpeed)) * 1.1D 'extra padding
                            bcAmount -= gas * gasPrice / CDec(Math.Pow(10, ethCoin.Decimals))
                            Dim gasSpeed = "Special"
                            GlobalStaffingCrypto.Crypto.RecommendedGasPrice(gasSpeed) = gasPrice

                            Dim gasAmount As BigInteger = Nothing
                            gasAmount = gas

                            Dim amount = Math.Ceiling(bcAmount * CDec(Math.Pow(10, ethCoin.Decimals)))
                            Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(R("bankID"), pk, Nothing, toAddress, ethCoin, amount, gasSpeed, Nothing, gasLimit:=If(gas > 0, New Nethereum.Hex.HexTypes.HexBigInteger(gasAmount), Nothing)).ConfigureAwait(False)
                            If te.LastError IsNot Nothing Then
                                Report(te.LastError.ToString)
                            Else
                                Await GlobalStaffingCrypto.Crypto.SendTransaction(ethCoin, pk, te).ConfigureAwait(False)
                            End If
                        End If
                    End If
                End If
            Catch ex As Exception
                Debug.Print(ex.ToString)
            End Try
        Next

        DT = Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, "
Select p.id, Case When p.entryWalletBTC Is Not null Then 'BTC' else '' end 'coin', isnull(p.entryWallet,p.entryWalletBTC) 'wallet', p.privateKeyID, max(t.dt) 'dt'  from intermediateProfile p 
inner Join intermediateTransaction t on t.intermediateProfileID = p.id 
where entryWallet Is Not null Or entryWalletBTC Is Not null
group by p.id, p.entryWallet, p.entryWalletBTC,p.privateKeyID", Nothing, False).ConfigureAwait(False)

        Report("Check Intermediate Ledger started")

        For Each R As DataRow In DT.Rows
            Try
                If R("coin").ToString = "BTC" Then
                    Dim coin = Coins.FindCoin("BTC", "BTC")
                    Dim bcAmount = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(R("wallet"), coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    If bcAmount > 0 Then
                        Dim amountFiat As Decimal = Await GlobalStaffing.CoinRates.ConvertAmountAsync(coin.CoinCode, GlobalStaffing.Common.ConvertString(R("fiatCode")), bcAmount).ConfigureAwait(False)
                        Report(vbTab & "2" & vbTab & R("id").ToString & vbTab & vbTab & vbTab & R("wallet").ToString & vbTab & coin.CoinCode & vbTab & amountFiat & vbTab & R("dt").ToString & vbTab)
                    End If
                Else
                    Dim coin = Coins.FindCoin("USDC", "ETH")
                    Dim bcAmount = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(R("wallet"), coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    If bcAmount > 0 Then
                        Dim amountFiat As Decimal = Await GlobalStaffing.CoinRates.ConvertAmountAsync(coin.CoinCode, "USD", bcAmount).ConfigureAwait(False)
                        Report(vbTab & "2" & vbTab & R("id").ToString & vbTab & vbTab & vbTab & R("wallet").ToString & vbTab & coin.CoinCode & vbTab & amountFiat.ToString & vbTab & R("dt").ToString & vbTab)
                    End If
                    bcAmount = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(R("wallet"), ethCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, ethCoin.Decimals))
                    If bcAmount > 0 Then
                        Dim amountFiat As Decimal = Await GlobalStaffing.CoinRates.ConvertAmountAsync(ethCoin.CoinCode, "USD", bcAmount).ConfigureAwait(False)
                        Report(vbTab & "2" & vbTab & R("id").ToString & vbTab & vbTab & vbTab & R("wallet").ToString & vbTab & ethCoin.CoinCode & vbTab & amountFiat.ToString & vbTab & R("dt").ToString & vbTab)

                        If amountFiat > 20 AndAlso transferInterLooseTo <> "" AndAlso (R("dt") Is DBNull.Value OrElse CDate(R("dt")).AddDays(21) < Today) Then
                            Dim maxGasSpeed As String = "fast"
                            Dim toAddress As String = transferInterLooseTo
                            Dim pk = Await GlobalStaffing.Common.GetVaultStringAsync(R("privateKeyID")).ConfigureAwait(False)
                            Dim gas = CDec(Await GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(pk, toAddress, ethCoin, bcAmount * CDec(Math.Pow(10, ethCoin.Decimals)), maxGasSpeed).ConfigureAwait(False))

                            Dim gasPrice = CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice(maxGasSpeed)) * 1.1D 'extra padding
                            bcAmount -= gas * gasPrice / CDec(Math.Pow(10, ethCoin.Decimals))
                            Dim gasSpeed = "Special"
                            GlobalStaffingCrypto.Crypto.RecommendedGasPrice(gasSpeed) = gasPrice

                            Dim gasAmount As BigInteger = Nothing
                            gasAmount = gas

                            Dim amount = Math.Ceiling(bcAmount * CDec(Math.Pow(10, ethCoin.Decimals)))
                            Dim te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(R("wallet"), pk, Nothing, toAddress, ethCoin, amount, gasSpeed, Nothing, gasLimit:=If(gas > 0, New Nethereum.Hex.HexTypes.HexBigInteger(gasAmount), Nothing)).ConfigureAwait(False)
                            If te.LastError IsNot Nothing Then
                                Report(te.LastError.ToString)
                            Else
                                Await GlobalStaffingCrypto.Crypto.SendTransaction(ethCoin, pk, te).ConfigureAwait(False)
                            End If

                        End If
                    End If
                End If
            Catch ex As Exception
                Debug.Print(ex.ToString)
            End Try
        Next


        Report("Check Ledger ended")
    End Function

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles Me.Load
        Net.ServicePointManager.SecurityProtocol = Net.SecurityProtocolType.Tls12
        System.Net.ServicePointManager.ServerCertificateValidationCallback = Function(s As Object, certificate As System.Security.Cryptography.X509Certificates.X509Certificate, chain As System.Security.Cryptography.X509Certificates.X509Chain, sslPolicyErrors As System.Net.Security.SslPolicyErrors)
                                                                                 If certificate.Issuer = "CN=TokensExchange.Service" Then Return True
                                                                                 If sslPolicyErrors = Net.Security.SslPolicyErrors.None Then Return True
                                                                                 Return False

                                                                             End Function

        cboLoose.Items.Add("---")
        cboLoose.Items.Add("0xc4B43133D0C8C2d068e0002C16AfFBa0bf4CC301")


        cboLooseInter.Items.Add("---")
        cboLooseInter.Items.Add("0xD62897AbcBC39d0d90c8CD400396365D67166004")
        GlobalStaffingCrypto.Services.ServiceFactory.RegisterSingletonService(Of GlobalStaffingCrypto.Services.IWyreWalletService)(Function() GlobalStaffing.Biz.Services.ServiceFactory.GetWyreCustomerWalletService())
        GlobalStaffingCrypto.Services.ServiceFactory.RegisterSingletonService(Of GlobalStaffingCrypto.Services.IWyreApiKeyService)(Function() GlobalStaffing.Biz.Services.ServiceFactory.GetWyreApiKeyService())
        GlobalStaffing.Biz.Services.ServiceFactory.RegisterSingletonService(Of GlobalStaffing.ILogger)(Function() New GlobalStaffingService.Logger())
    End Sub

    Private Sub SplitContainer1_Panel1_Paint(sender As Object, e As PaintEventArgs) Handles SplitContainer1.Panel1.Paint

    End Sub

    Private Sub btnInitialMint_Click(sender As Object, e As EventArgs) Handles btnInitialMint.Click
        If bw_InitialMint.IsBusy = False Then
            txtLog.Text = ""
            bw_InitialMint.RunWorkerAsync()
        End If
    End Sub

    Private Sub bw_InitialMint_DoWork(sender As Object, e As System.ComponentModel.DoWorkEventArgs) Handles bw_InitialMint.DoWork
        bw = sender
        Dim tsk = Task.Run(AddressOf InitialMint)
        tsk.GetAwaiter().GetResult()
    End Sub

    Private Sub bw_InitialMint_ProgressChanged(sender As Object, e As System.ComponentModel.ProgressChangedEventArgs) Handles bw_InitialMint.ProgressChanged
        Dim item As ReportItem = e.UserState
        Dim line = item.Time.ToString(dateFormatter) & ": " & item.Text & vbCrLf
        txtLog.AppendText(line)
    End Sub

    Private Sub bw_InitialMint_RunWorkerCompleted(sender As Object, e As System.ComponentModel.RunWorkerCompletedEventArgs) Handles bw_InitialMint.RunWorkerCompleted
        If e.Error IsNot Nothing Then
            txtLog.AppendText(e.Error.ToString & vbCrLf)
        End If
    End Sub

    Private Async Function InitialMint() As Task
        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ds As DataSet
        Dim CustomerID As Integer = 0

        If CustomerID > 0 Then
            ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0), New SqlParameter("@id", CustomerID)}).ConfigureAwait(False)
        Else
            ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0)}).ConfigureAwait(False)
        End If

        ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
        ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
        ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))

        For Each R As DataRow In ds.Tables(0).Rows
            'customer loop
            CustomerID = GlobalStaffing.Common.ConvertInteger(R("id"))
            Dim Apps = GlobalStaffing.SessionBasket.Apps(CustomerID).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
            Dim Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb"), .Network = Row("network").ToString, .isCredit = Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = Common.ConvertInteger(Row("creditCustomerID"))}).ToList()
            Dim Wallets = R.GetChildRows("CustomerAccounts").Select(Function(Row) New CustomerAccount(Row, Apps, New List(Of PlaidAccount))).ToList()
            Dim wList = Wallets.Where(Function(x) x.typeID = eAccountType.IncomeWallet OrElse x.typeID = eAccountType.StorageWallet).ToList
            Report(CustomerID & ": " & GlobalStaffing.Common.ConvertString(R("name")))
            Dim profileID As Integer = 0
            Dim W As CustomerAccount = Wallets.FirstOrDefault(Function(x) x.typeID = eAccountType.IncomeWallet)
            If Not String.IsNullOrEmpty(W.App.bbWallet) Then
                Dim coin = Coins.FindCoin(W.CoinCode, W.network)
                Dim bbCoin = Coins.FindCoin(coin.bbCoinCode, "BB")
                Dim bbBalance = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.App.bbWallet, bbCoin).ConfigureAwait(False)
                If bbBalance = 0 Then
                    Dim balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    If balance > 0 Then
                        Dim taskID = Await GlobalStaffingCrypto.Crypto.MintCoin(bbCoin, W.App.bbWallet, balance, "InitialMint-" & W.App.bbWallet).ConfigureAwait(False)
                        Dim pList As New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@id", -1L))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@opCode", 1)) 'eBBOpCode.Mint
                        pList.Add(New SqlParameter("@coinCode", bbCoin.CoinCode))
                        pList.Add(New SqlParameter("@address", W.bbAddress))
                        pList.Add(New SqlParameter("@amount", balance))
                        pList.Add(New SqlParameter("@taskID", taskID))
                        pList.Add(New SqlParameter("@txID", "Initial mint"))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                        'pList.Add(New SqlParameter("@parentTransactionID", newID))
                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                        Report("Task created (" & taskID & ") for mint on BB address " & W.bbAddress & ": " & balance)
                    End If
                End If
            End If
        Next
        Report("completed.")
    End Function

    Private Sub btnEtherscan_Click(sender As Object, e As EventArgs) Handles btnEtherscan.Click
        Threading.Thread.CurrentThread.CurrentCulture = Globalization.CultureInfo.GetCultureInfo("en-US")
        Threading.Thread.CurrentThread.CurrentUICulture = Globalization.CultureInfo.GetCultureInfo("en-US")

        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim filepath As String = "d:\etherscan.csv"
        Dim wallet As String = "0xE0a4C097a3c82baB66e90aad29559245F84FD36E"
        If Not IO.File.Exists(filepath) Then Return
        Dim customerID As Integer = 33
        Dim dt1 As New DataTable
        Dim errList As New List(Of String)
        Using reader = IO.File.OpenText(filepath)
            Dim csv As New CsvHelper.CsvDataReader(New CsvHelper.CsvReader(New CsvHelper.CsvParser(reader, Globalization.CultureInfo.GetCultureInfo("en-US"))))
            dt1.Load(csv)
            dt1.TableName = "etherscan"
        End Using
        Dim dt2 = GlobalStaffing.DB.ExecuteTextDTAsync(CN, "select * from transactionDetails where fromWallet=@w or toWallet =@w", New SqlParameter() {New SqlParameter("@w", wallet)}).GetAwaiter.GetResult
        Dim dt3 = GlobalStaffing.DB.ExecuteTextDTAsync(CN, "select * from transactions where customerID=@c and (fromWallet=@w or toWallet =@w)", New SqlParameter() {New SqlParameter("@w", wallet), New SqlParameter("@c", customerID)}).GetAwaiter.GetResult
        For Each R In dt1.Rows
            Dim txID As String = R("Txhash").ToString.ToLower
            Dim fromWallet As String = R("From").ToString.ToLower
            Dim toWallet As String = R("To").ToString.ToLower
            Dim Amount As Decimal = CDec(R("Value")) * 1000000
            If Amount > 0 Then

                If fromWallet.ToLower = wallet.ToLower Then
                    Dim rows = dt2.Select("txID='" & txID & "'")
                    If rows.Length = 0 Then
                        errList.Add("Outgoing tx not found: " & txID)
                    ElseIf CDec(rows(0)("fromAmount")) <> Amount Then
                        errList.Add("Outgoing tx wrong amount: " & txID)
                    ElseIf rows(0)("status").ToString <> "2" Then
                        errList.Add("Outgoing tx wrong status: " & txID)
                    End If
                ElseIf toWallet = wallet.ToLower Then
                    Dim rows = dt3.Select("txID='" & txID & "'")
                    If rows.Length = 0 Then
                        errList.Add("incoming tx not found: " & txID)
                    ElseIf CDec(rows(0)("toAmount")) * 1000000 <> Amount Then
                        errList.Add("Incoming tx wrong amount: " & txID)
                    End If
                End If
            End If
        Next
        Dim result = String.Join(vbCrLf, errList)
        result.ToString()
    End Sub

    Private Async Sub btnAddGasWallet_Click(sender As Object, e As EventArgs) Handles btnAddGasWallet.Click
        Await AddGasWallets()
    End Sub

    Private Async Function AddGasWallets() As Task
        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ds As DataSet
        Dim CustomerID As Integer = 0

        If CustomerID > 0 Then
            ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0), New SqlParameter("@id", CustomerID)}).ConfigureAwait(False)
        Else
            ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0)}).ConfigureAwait(False)
        End If

        ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
        ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
        ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))

        Dim usdcCoin = New CryptoCoin With {.CoinCode = "USDC", .ContractAddress = "0xA0b86991c6218b36c1d19D4a2e9Eb0cE3606eB48", .Decimals = 6, .isBBNetwork = False, .Network = "ETH"}

        For Each R As DataRow In ds.Tables(0).Rows
            CustomerID = GlobalStaffing.Common.ConvertInteger(R("id"))
            Dim pkID As String = GlobalStaffing.Common.ConvertString(R("gasWalletPrivateKeyID"))

            If String.IsNullOrEmpty(pkID) Then
                Dim W = (Await GlobalStaffingCrypto.Crypto.CreateWallets(usdcCoin).ConfigureAwait(False)).FirstOrDefault

                Dim sk = Await Common.SaveVaultStringAsync(W.privateKey).ConfigureAwait(False)
                pkID = sk.EncodedKey
                Await GlobalStaffing.DB.ExecuteTextDTAsync(CN, $"update customer set gasWallet='{W.address}', gasWalletPrivateKeyID='{pkID}' where id={CustomerID}", {}, True, $"Checker.AddGasWallet cID: {CustomerID}")
                Report($"cID: {CustomerID} Gas wallet added")
            Else
                Report($"cID: {CustomerID} Gas wallet exists")
            End If
            Application.DoEvents()
        Next
        Report("completed.")
    End Function


End Class
