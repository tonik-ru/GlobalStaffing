Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.extListOfCryptoCoin
Imports Nethereum.Hex.HexConvertors.Extensions


<WorkingPeriod(3600)>
Public Class ConsistencyCheckingHandler
    Inherits HandlerBase

    Private Shared CustomerLocks As New Dictionary(Of Integer, SemaphoreSlim)

    Protected Overrides Async Function RunAsync() As Task
        Return
        SubTask.Enter("RunAsync")
        Try
            Await CheckCustomer(CustomerID, Today.AddDays(-1)).ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("ConsistencyCheckingHandler.RunAsync - customer ID:" & CustomerID, ex)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Shared Async Function CheckCustomer(CustomerID As Integer, Optional fromDt As Date = #1/1/2000#) As Task
        Dim localLock As SemaphoreSlim = Nothing
        SyncLock CustomerLocks
            If Not CustomerLocks.TryGetValue(CustomerID, localLock) OrElse localLock Is Nothing Then
                localLock = New SemaphoreSlim(1, 1)
                CustomerLocks(CustomerID) = localLock
            End If
        End SyncLock
        If localLock Is Nothing Then Return
        Dim connectionStr As String = ConfigurationManager.ConnectionStrings("db").ConnectionString
        Dim CN As New SqlConnection(connectionStr)
        If Await localLock.WaitAsync(2000) Then
            Try
                Dim appList = SessionBasket.Apps(CustomerID).Select.Select(Function(x) New CustomerApp(x, "")).Where(Function(y) String.IsNullOrEmpty(y.bankID) = False AndAlso y.exchangeID = GlobalStaffingCrypto.ExchangeService.Exchange.None AndAlso y.plaidID = 0 AndAlso String.IsNullOrEmpty(y.apiKey)).ToList
                Dim DS = Await DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@fromDt", fromDt), New SqlParameter("@includeRefunds", 1)}).ConfigureAwait(False)
                DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
                Dim trList = DS.Tables(0).Select.Select(Function(x) New Transaction(CN, x)).ToList
                Dim dicDS As New Dictionary(Of Integer, DataSet)
                Dim tsk = trList.Select(Async Function(x)
                                            Dim conn As New SqlConnection(connectionStr)
                                            Dim D = Await DB.ExecuteDSAsync(conn, "spGetSubTransactions", {New SqlParameter("@id", x.id)}).ConfigureAwait(False)
                                            D.Tables(0).TableName = "reserve"
                                            D.Tables(1).TableName = "inter"
                                            D.Tables(2).TableName = "interProfile"
                                            D.Tables(3).TableName = "invest"
                                            D.Tables(4).TableName = "book"
                                            D.Tables(5).TableName = "details"

                                            If x.Details.Count = 0 Then
                                                x.Details = D.Tables("details").Select.Select(Function(y) New TransactionDetail(x.CustomerID, x.transactionSpeed, y)).OrderBy(Function(y) y.id).ToList
                                            End If
                                            dicDS(x.id) = D
                                            Return D
                                        End Function
                              )
                'For Each task In tsk
                '    Await task.ConfigureAwait(False)
                'Next
                Await Task.WhenAll(tsk).ConfigureAwait(False)

                For Each App In appList
                    Dim lst = trList.Where(Function(x) x.confirmDate >= fromDt AndAlso (x.fromAddress.ToLower = App.bankID.ToLower OrElse x.toAddress.ToLower = App.bankID.ToLower)).OrderByDescending(Function(x) x.id).ToList
                    For Each T In lst
                        If (T.type = eTransactionType.Incoming AndAlso T.fromAddress = "n/a" AndAlso T.txID = "n/a" AndAlso T.ParentTxID = 0 AndAlso T.createDate = #2019-01-01#) OrElse (T.type = eTransactionType.Incoming AndAlso T.createDate.AddYears(1) < Now) Then
                            Exit For
                        End If
                        Await CheckTransaction(App, T, trList, appList, dicDS(T.id)).ConfigureAwait(False)
                    Next

                    Dim teListETH = If(App.Network = "ETH", Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({App.bankID}, shCoinList.Where(Function(x) x.Network = "ETH" AndAlso x.CoinCode.ToLower = App.bankName.ToLower).ToList, fromDt).ConfigureAwait(False), Nothing)
                    Dim teListBTC = If(App.Network = "BTC", Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({App.bankID}, shCoinList.Where(Function(x) x.Network = "BTC").ToList, fromDt).ConfigureAwait(False), Nothing)
                    Dim teListBB = If(Not String.IsNullOrEmpty(App.bbWallet), Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({App.bbWallet}, shCoinList.Where(Function(x) x.Network = "BB").ToList, fromDt).ConfigureAwait(False), Nothing)
                    Dim TE As TransferEvent
                    If teListETH IsNot Nothing Then
                        For Each TE In teListETH
                            Dim T = Await FindTransaction(TE, trList).ConfigureAwait(False)
                            If T Is Nothing Then
                                Logger.Log("Customer : " & CustomerID, "ETH Blockchain transaction not found in DB : " & TE.TxID)
                            ElseIf T.Details?.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = TE.TxID.EnsureHexPrefix.ToLower AndAlso x.Status.HasValue AndAlso x.Status = False) IsNot Nothing Then
                                Logger.Log("Customer : " & CustomerID, "Executed ETH blockchain transaction marked as cancelled was found in DB: " & TE.TxID)
                            End If
                        Next
                    End If
                    TE = Nothing
                    If teListBTC IsNot Nothing Then
                        For Each TE In teListBTC
                            Dim T = Await FindTransaction(TE, trList).ConfigureAwait(False)
                            If T Is Nothing Then Logger.Log("Customer : " & CustomerID, "BTC Blockchain transaction not found in DB : " & TE.TxID)
                        Next
                    End If
                    TE = Nothing
                    If teListBB IsNot Nothing Then
                        For Each TE In teListBB
                            Dim T = Await FindTransaction(TE, trList).ConfigureAwait(False)
                            If T Is Nothing Then
                                Logger.Log("Customer : " & CustomerID, "BB Blockchain transaction not found in DB : " & TE.TxID)
                            ElseIf T.Details?.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = TE.TxID.EnsureHexPrefix.ToLower AndAlso x.Status.HasValue AndAlso x.Status = False) IsNot Nothing Then
                                Logger.Log("Customer : " & CustomerID, "Executed BB blockchain transaction marked as cancelled was found in DB: " & TE.TxID)
                            End If
                        Next
                    End If

                Next
            Finally
                localLock.Release()
            End Try
        Else
            Logger.Log("Consistency customerID:" & CustomerID, "Consistency checker is locked")
        End If
    End Function

    Private Shared _CoinList As List(Of CryptoCoin) = Nothing
    Private Shared ReadOnly Property shCoinList() As List(Of CryptoCoin)
        Get
            If _CoinList Is Nothing Then
                _CoinList = CommonHandlerBase.GetCoinList().GetAwaiter().GetResult()
            End If
            Return _CoinList
        End Get
    End Property

    Private Shared Async Function FindTransaction(TE As TransferEvent, trList As List(Of Transaction)) As Task(Of Transaction)
        Try
            Dim T = trList.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = TE.TxID.EnsureHexPrefix.ToLower OrElse x.txIDBB.EnsureHexPrefix.ToLower = TE.TxID.EnsureHexPrefix.ToLower OrElse x.Details.Exists(Function(y) y.txID.EnsureHexPrefix.ToLower = TE.TxID.EnsureHexPrefix.ToLower))
            If T IsNot Nothing Then Return T
        Catch ex As Exception
            ex.ToString()
        End Try
        Return Nothing
    End Function

    Public Shared Async Function CheckTransaction(App As CustomerApp, T As Transaction, trList As List(Of Transaction), appList As List(Of CustomerApp), Optional DS As DataSet = Nothing) As Task
        Try
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            If DS Is Nothing Then
                DS = Await DB.ExecuteDSAsync(CN, "spGetSubTransactions", {New SqlParameter("@id", T.id)}).ConfigureAwait(False)
                DS.Tables(0).TableName = "reserve"
                DS.Tables(1).TableName = "inter"
                DS.Tables(2).TableName = "interProfile"
                DS.Tables(3).TableName = "invest"
                DS.Tables(4).TableName = "book"
                DS.Tables(5).TableName = "details"
            End If

            If T.Details.Count = 0 Then
                T.Details = DS.Tables("details").Select.Select(Function(x) New TransactionDetail(T.CustomerID, T.transactionSpeed, x)).OrderBy(Function(x) x.id).ToList
            End If

            If trList.LongCount(Function(x) x.CustomerID = T.CustomerID AndAlso x.txID.EnsureHexPrefix.ToLower = T.txID.EnsureHexPrefix.ToLower) > 1 Then Throw New Exception($"Transactions duplicated: customerID={T.CustomerID}, txID={T.txID}")


            Dim fromCoin As CryptoCoin
            If T.fromCoinCode.ToLower = "btc" Then
                fromCoin = shCoinList.FindCoin(T.fromCoinCode, "BTC")
            ElseIf T.fromCoinCode.ToLower = "trx" Then
                fromCoin = shCoinList.FindCoin(T.fromCoinCode, "TRX")
            Else
                fromCoin = shCoinList.FindCoin(T.fromCoinCode, App.Network)
            End If
            If fromCoin Is Nothing Then Throw New Exception("From coin not found")
            Dim toCoin As CryptoCoin
            toCoin = shCoinList.FindCoin(T.toCoinCode, T.Network)

            If toCoin Is Nothing Then Throw New Exception("To coin not found")
            Dim bbCoin = shCoinList.FirstOrDefault(Function(x) x.CoinCode.ToLower = fromCoin.bbCoinCode.ToLower AndAlso x.Network = "BB")
            Dim det As BlockchainDetail = Nothing
            If String.IsNullOrEmpty(T.txID) = False AndAlso T.txID <> "n/a" AndAlso (String.IsNullOrEmpty(T.fromWalletBB) OrElse String.IsNullOrEmpty(T.toWalletBB)) Then
                det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txID, fromCoin).ConfigureAwait(False)
                If det Is Nothing Then
                    det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txID, toCoin).ConfigureAwait(False)
                End If
                If det Is Nothing AndAlso T.Details.Count > 0 Then
                    Dim DLast = T.Details.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = T.txID.EnsureHexPrefix.ToLower)
                    If DLast IsNot Nothing Then
                        For Each D In T.Details.Where(Function(x) x.fromWallet.EnsureHexPrefix.ToLower = DLast.fromWallet.EnsureHexPrefix.ToLower AndAlso x.nonce = DLast.nonce).OrderByDescending(Function(x) x.dt)
                            det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(D.txID, toCoin).ConfigureAwait(False)
                            If det IsNot Nothing Then
                                Logger.Log("Check transaction id:" & T.id.ToString, $"WARNING: Adjuster racing condition found. Executed txID: {D.txID} Transaction status: {T.confirmStatus}")
                                Exit For
                            End If
                        Next
                    End If
                End If
                If det Is Nothing Then Throw New Exception("Transaction not found in blockchain txid: " & T.txID)
            End If
            Dim detBB As BlockchainDetail = Nothing
            If String.IsNullOrEmpty(T.txIDBB) = False Then
                If bbCoin Is Nothing Then Throw New Exception("BB coin not found")
                detBB = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txIDBB, bbCoin).ConfigureAwait(False)
                If detBB Is Nothing Then Throw New Exception("BB transaction not found in blockchain txid: " & T.txIDBB)
            End If
            If String.IsNullOrEmpty(T.fromWalletBB) = False Then
                Await CheckBBTransaction(App, T, det, detBB, fromCoin, bbCoin, DS).ConfigureAwait(False)
            ElseIf String.IsNullOrEmpty(T.toWalletBB) = False Then
                If DS.Tables("book").Rows.Count <> 1 Then Throw New Exception("Wrong BB transaction mint actions")
                Dim row As DataRow = DS.Tables("book").Rows(0)
                If CInt(row("opCode")) <> eBBOpCode.Mint Then Throw New Exception("Wrong transaction mint BB opCode : " & row("opCode").ToString)
                If CDec(row("amount")) <> T.toAmount Then Throw New Exception("Wrong transaction mint BB amount : " & row("amount").ToString)
                If row("address").ToString.ToLower <> T.toWalletBB.ToLower Then Throw New Exception("Wrong transaction mint BB address : " & row("address").ToString)
                Dim mintResult = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(CInt(row("taskID"))).ConfigureAwait(False)
                If Not mintResult.IsFinished Then Throw New Exception("BB transaction mint task is not completed yet : " & row("taskID").ToString)
                Dim bbToCoin As CryptoCoin = shCoinList.FirstOrDefault(Function(x) x.CoinCode.ToLower = toCoin.bbCoinCode.ToLower AndAlso x.Network = "BB")
                Dim mintDet = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(mintResult.TxId, bbToCoin)
                If mintDet Is Nothing Then Throw New Exception("Mint transaction details not found : " & row("taskID").ToString & " / " & mintResult.TxId)
                If mintDet.To.ToLower <> T.toWalletBB.ToLower Then Throw New Exception("Wrong BB mint address : " & mintDet.To)
                If (CDec(mintDet.amount) / CDec(Math.Pow(10, bbToCoin.Decimals))) <> T.toAmount Then Throw New Exception("Wrong BB mint amount : " & (CDec(mintDet.amount) / CDec(Math.Pow(10, bbToCoin.Decimals))).ToString)
            End If

            If T.ParentTxID > 0 Then
                Select Case T.type
                    Case eTransactionType.ServiceReplenish
                        Select Case T.confirmStatus
                            Case eTransactionStatus.Complete
                                If String.IsNullOrEmpty(T.txID) AndAlso String.IsNullOrEmpty(T.txIDBB) Then Throw New Exception("txID is absent on completed transaction")

                            Case eTransactionStatus.Cancelled
                            Case eTransactionStatus.Unknown
                                If String.IsNullOrEmpty(T.txID) AndAlso String.IsNullOrEmpty(T.txIDBB) Then Logger.Log("Check transaction id:" & T.id.ToString, "txID is absent on service replenishment")
                            Case Else
                        End Select
                    Case eTransactionType.Refund
                    Case eTransactionType.ServiceFee
                    Case eTransactionType.ServiceTax
                    Case Else
                        Throw New Exception("Unexpected transaction type with parent tx")
                End Select
                '---- parent may be before date limit so skip this for now 
                '---- If trList.FirstOrDefault(Function(x) x.id = T.ParentTxID) Is Nothing Then Throw New Exception("Parent transaction not found : " & T.ParentTxID.ToString)
                '----
            ElseIf String.IsNullOrEmpty(T.fromWalletBB) AndAlso String.IsNullOrEmpty(T.toWalletBB) Then
                If T.confirmStatus = eTransactionStatus.Complete Then
                    If DS.Tables("invest").Rows.Count > 0 Then
                        Await CheckInvestTransaction(T, det, DS, fromCoin, appList).ConfigureAwait(False)
                    Else

                        If T.fromCoinCode.ToLower = T.toCoinCode.ToLower AndAlso T.toAddress.StartsWith("DebitCard:") = False AndAlso String.IsNullOrEmpty(T.toAddress) = False Then

                            If det.txID.ToLower <> T.txID.ToLower Then Throw New Exception("Wrong transaction details : " & T.txID)
                            If det.From.IndexOf(","c) > -1 Then
                                Dim alst = Split(det.From.ToLower, ",")
                                If alst.Contains(T.fromAddress.ToLower) = False Then Throw New Exception("Wrong transaction from wallet : " & T.fromAddress)
                            Else
                                If det.From.ToLower <> T.fromAddress.ToLower Then Throw New Exception("Wrong transaction from wallet : " & T.fromAddress)
                            End If
                            If det.To.IndexOf(","c) > -1 Then
                                Dim alst = Split(det.To.ToLower, ",")
                                If alst.Contains(T.toAddress.ToLower) = False Then Throw New Exception("Wrong transaction to wallet : " & T.toAddress)
                            Else
                                If det.To.ToLower <> T.toAddress.ToLower Then Throw New Exception("Wrong transaction to wallet : " & T.toAddress)
                            End If
                            If det.btcOutputs IsNot Nothing Then
                                Dim toOut = det.btcOutputs.FirstOrDefault(Function(x) x.Address.ToLower = T.toAddress.ToLower)
                                If (CDec(toOut.Amount) / CDec(Math.Pow(10, fromCoin.Decimals))) <> T.toAmount Then Throw New Exception("Wrong transaction amount : " & T.fromAmount.ToString)
                            Else
                                If (CDec(det.amount) / CDec(Math.Pow(10, fromCoin.Decimals))) <> T.fromAmount Then Throw New Exception("Wrong transaction amount : " & T.fromAmount.ToString)
                            End If
                            Dim tLst = trList.Where(Function(x) x.ParentTxID = T.id).ToList
                            If tLst.Count > 0 Then
                                'TODO
                            End If
                        Else
                            If DS.Tables("inter").Rows.Count > 0 Then
                                If DS.Tables("inter").Rows.Count > 1 Then Throw New Exception("To much intermediate transactions")
                                Dim row = DS.Tables("inter").Rows(0)
                                If CInt(row("confirmStatus")) <> eTransactionStatus.Complete Then Throw New Exception("Wrong intermediate transaction status : " & row("confirmStatus").ToString)
                                Dim Prow = DS.Tables("interProfile").Select($"id={row("intermediateProfileID").ToString }").FirstOrDefault
                                Dim idet = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(row("txID").ToString, fromCoin).ConfigureAwait(False)
                                If idet Is Nothing Then Throw New Exception("Intermediate transaction not found txid: " & row("txID").ToString)
                                If idet.From.ToLower <> T.fromAddress.ToLower Then Throw New Exception("Wrong intermediate transaction from address: " & idet.From)
                                If idet.To.ToLower <> Prow(If(fromCoin.isBtcBlockchain, "entryWalletBTC", "entryWallet")).ToString.ToLower Then Throw New Exception("Wrong intermediate transaction to address: " & idet.To)
                                If CDec(idet.amount) / CDec(Math.Pow(10, fromCoin.Decimals)) <> row("amount") Then Throw New Exception("Wrong intermediate transaction amount : " & CDec(idet.amount) / CDec(Math.Pow(10, fromCoin.Decimals)))
                            End If
                            'TODO 
                        End If
                    End If
                ElseIf T.confirmStatus = eTransactionStatus.Cancelled Then
                    Dim refundList = trList.Where(Function(x) x.type = eTransactionType.Refund AndAlso x.ParentTxID = T.id).ToList
                    If refundList.Count <> 1 Then Throw New Exception("Wrong refund records for cancelled transaction cnt: " & refundList.Count.ToString)
                    Dim r = refundList(0)
                    If r.fromAddress.ToLower <> T.toAddress.ToLower Then Throw New Exception("Wrong refund from address : " & r.fromAddress)
                    If r.toAddress.ToLower <> T.fromAddress.ToLower Then Throw New Exception("Wrong refund to address : " & r.toAddress)
                    If r.toAmount <> T.fromAmount Then Throw New Exception("Wrong refund to amount : " & r.toAmount)
                    If r.fromAmount <> T.toAmount Then Throw New Exception("Wrong refund from amount : " & r.fromAmount)
                    If r.toCoinCode.ToLower <> T.fromCoinCode.ToLower Then Throw New Exception("Wrong refund to coin : " & r.toCoinCode)
                    If r.fromCoinCode.ToLower <> T.toCoinCode.ToLower Then Throw New Exception("Wrong refund from coin : " & r.fromCoinCode)
                    If r.txID.ToLower <> "n/a" Then
                        If String.IsNullOrEmpty(r.txID) Then Throw New Exception("Wrong refund record txID : ")
                        Dim rdet = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(r.txID, toCoin).ConfigureAwait(False)
                        If rdet Is Nothing Then Throw New Exception("refund transaction not found txid:" & r.txID)
                        If rdet.To.ToLower <> T.fromAddress.ToLower Then Throw New Exception("Wrong refund transaction to address : " & rdet.To)
                        If CDec(rdet.amount) / CDec(Math.Pow(10, toCoin.Decimals)) <> r.toAmount Then Throw New Exception("Wrong refund transaction amount : " & CDec(rdet.amount) / CDec(Math.Pow(10, toCoin.Decimals)))
                    End If
                End If

            End If


        Catch ex As Exception
            Logger.Log("Check transaction id:" & T.id.ToString, ex)
        End Try
    End Function

    Private Shared Async Function CheckInvestTransaction(T As Transaction, det As BlockchainDetail, DS As DataSet, coin As CryptoCoin, appList As List(Of CustomerApp)) As Task
        If DS.Tables("invest").Rows.Count <> 1 Then Throw New Exception("Wrong invest transactions count: " & DS.Tables("invest").Rows.Count)
        Dim row = DS.Tables("invest").Rows(0)
        Dim app = appList.FirstOrDefault(Function(x) x.bankID.ToLower = If(CInt(row("typeID")) = 1, T.toAddress.ToLower, T.fromAddress.ToLower))
        If app Is Nothing Then Throw New Exception("Invest wallet not found: " & T.toAddress)
        If String.IsNullOrEmpty(app.InvestAccountID) Then Throw New Exception("Invalid application type (not an invest): " & T.toAddress)
        If CInt(Row("typeID")) = 1 Then 'deposit
            Dim depositAddress = Await GlobalStaffingService.InterestWalletHandler.GetDepositAddress(app, coin).ConfigureAwait(False)

            If det.From.IndexOf(","c) > -1 Then
                Dim alst = Split(det.From.ToLower, ",")
                If alst.Contains(T.fromAddress.ToLower) = False Then Throw New Exception("Wrong invest transaction from wallet : " & T.fromAddress)
            Else
                If det.From.ToLower <> T.fromAddress.ToLower Then Throw New Exception("Wrong invest transaction from wallet : " & T.fromAddress)
            End If
            If det.To.IndexOf(","c) > -1 Then
                Dim alst = Split(det.To.ToLower, ",")
                If alst.Contains(depositAddress.ToLower) = False Then Throw New Exception("Wrong invest transaction to wallet : " & depositAddress)
            Else
                If det.To.ToLower <> depositAddress.ToLower Then Throw New Exception("Wrong invest transaction to wallet : " & depositAddress)
            End If
            If det.btcOutputs IsNot Nothing Then
                Dim toOut = det.btcOutputs.FirstOrDefault(Function(x) x.Address.ToLower = depositAddress.ToLower)
                If (CDec(toOut.Amount) / CDec(Math.Pow(10, coin.Decimals))) <> T.fromAmount Then Throw New Exception("Wrong invest transaction amount : " & T.fromAmount.ToString)
            Else
                If (CDec(det.amount) / CDec(Math.Pow(10, coin.Decimals))) <> T.fromAmount Then Throw New Exception("Wrong invest transaction amount : " & T.fromAmount.ToString)
            End If
        Else ' withdraw
            If det.To.IndexOf(","c) > -1 Then
                Dim alst = Split(det.To.ToLower, ",")
                If alst.Contains(T.toAddress.ToLower) = False Then Throw New Exception("Wrong invest transaction to wallet : " & T.toAddress)
            Else
                If det.To.ToLower <> T.toAddress.ToLower Then Throw New Exception("Wrong invest transaction to wallet : " & T.toAddress)
            End If
            If det.btcOutputs IsNot Nothing Then
                Dim toOut = det.btcOutputs.FirstOrDefault(Function(x) x.Address.ToLower = T.toAddress.ToLower)
                If (CDec(toOut.Amount) / CDec(Math.Pow(10, coin.Decimals))) <> T.fromAmount Then Throw New Exception("Wrong invest transaction amount : " & T.fromAmount.ToString)
            Else
                If (CDec(det.amount) / CDec(Math.Pow(10, coin.Decimals))) <> CDec(row("withdrawAmount")) Then Throw New Exception("Wrong invest transaction amount : " & T.fromAmount.ToString)
            End If
        End If
    End Function

    Private Shared Async Function CheckBBTransaction(App As CustomerApp, T As Transaction, det As BlockchainDetail, detBB As BlockchainDetail, coin As CryptoCoin, bbCoin As CryptoCoin, DS As DataSet) As Task
        Dim rtList = DS?.Tables("reserve").Select.Select(Function(x) New ReserveTransaction(x)).ToList
        Select Case T.confirmStatusBB
            Case eTransactionStatus.Pending, eTransactionStatus.Unknown
            Case eTransactionStatus.Processing
            Case eTransactionStatus.Complete
                If detBB Is Nothing Then Throw New Exception("BB transaction not found on blockchain")
                If detBB.txID.ToLower <> T.txIDBB.ToLower Then Throw New Exception("Wrong BB transaction details : " & T.txIDBB)
                If detBB.From.ToLower <> T.fromWalletBB.ToLower Then Throw New Exception("Wrong BB transaction from wallet : " & T.fromWalletBB)
                If detBB.To.ToLower <> T.toWalletBB.ToLower AndAlso detBB.To.ToLower <> bbWalletAddress.ToLower Then Throw New Exception("Wrong BB transaction to wallet : " & T.toWalletBB)
                If (CDec(detBB.amount) / CDec(Math.Pow(10, bbCoin.Decimals))) <> T.fromAmount Then Throw New Exception("Wrong BB transaction amount : " & T.fromAmount.ToString)
                If String.IsNullOrEmpty(T.toWalletBB) OrElse T.fromCoinCode <> T.toCoinCode Then
                    If rtList.Count < 1 Then Throw New Exception("BB transaction have no reserve transaction")
                    If rtList.Count > 1 Then Throw New Exception("BB transaction have too much reserve transactions")
                    Await CheckReserveTransaction(rtList(0), T, det, coin).ConfigureAwait(False)
                    If DS.Tables("book").Rows.Count <> 1 Then Throw New Exception("Wrong BB transaction burn actions")
                    Dim row As DataRow = DS.Tables("book").Rows(0)
                    If rtList(0).burnTaskID <> CInt(row("taskID")) Then Throw New Exception("Wrong BB transaction burn taskID : " & row("taskID").ToString & " / " & rtList(0).burnTaskID.ToString)
                    If CInt(row("opCode")) <> eBBOpCode.Burn Then Throw New Exception("Wrong BB transaction burn opCode : " & row("opCode").ToString)
                    If CDec(row("amount")) <> T.fromAmount Then Throw New Exception("Wrong BB transaction burn amount : " & row("amount").ToString)
                    If row("address").ToString.ToLower <> bbWalletAddress.ToLower Then Throw New Exception("Wrong BB transaction burn address : " & row("address").ToString)
                    Dim burnResult = Await GlobalStaffingCrypto.Crypto.GetBurnTokensTaskResult(CInt(row("taskID"))).ConfigureAwait(False)
                    If Not burnResult.IsFinished Then Throw New Exception("BB transaction burn task is not completed yet : " & row("taskID").ToString)
                    Dim burnDet = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(burnResult.TxId, bbCoin)
                    If burnDet Is Nothing Then Throw New Exception("Burn transaction details not found : " & row("taskID").ToString & " / " & burnResult.TxId)
                    If burnDet.To.ToLower <> bbWalletAddress.ToLower Then Throw New Exception("Wrong BB burn address : " & burnDet.To)
                    If (CDec(burnDet.amount) / CDec(Math.Pow(10, bbCoin.Decimals))) <> T.fromAmount Then Throw New Exception("Wrong BB burn amount : " & (CDec(burnDet.amount) / CDec(Math.Pow(10, bbCoin.Decimals))).ToString)
                End If
            Case eTransactionStatus.Cancelled
        End Select
    End Function

    Private Shared Async Function CheckReserveTransaction(RT As ReserveTransaction, T As Transaction, det As BlockchainDetail, coin As CryptoCoin) As Task
        If RT.confirmStatus <> eTransactionStatus.Complete AndAlso RT.confirmStatus <> eTransactionStatus.Cancelled Then Throw New Exception("Reserve transaction is not completed : " & RT.id)
        If RT.amount <> T.fromAmount Then Throw New Exception("Wrong reserve transaction db amount : " & RT.amount.ToString)
        If T.exchangeTicketID > 0 Then
            det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(RT.txID, coin).ConfigureAwait(False)
        End If
        If det IsNot Nothing Then
            If det.From.ToLower <> RT.fromWallet.ToLower Then Throw New Exception("Wrong reserve transaction from address: " & det.From)
            If CDec(det.amount) / CDec(Math.Pow(10, coin.Decimals)) <> RT.amount Then Throw New Exception("Wrong reserve transaction amount : " & RT.amount.ToString)
            If det.To.ToLower <> T.toAddress.ToLower Then
                Dim flag As Boolean = True
                If T.exchangeTicketID > 0 Then
                    Dim status = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(T.exchangeTicketID).ConfigureAwait(False)
                    If det.To.EnsureHexPrefix.ToLower = status.DepositAddress.EnsureHexPrefix.ToLower Then
                        flag = False
                    End If
                End If
                If flag Then Throw New Exception("Wrong reserve transaction address : " & det.To)
            Else
                If det.txID <> RT.txID Then Throw New Exception("Wrong reserve transaction txID : " & RT.txID)
            End If
            Dim dt = T.Details.FirstOrDefault(Function(x) x.txID.ToLower = RT.txID.ToLower)
            If dt Is Nothing Then Throw New Exception("Reserve transaction details not found: " & RT.txID)
            If dt.fromWallet.ToLower <> det.From.ToLower Then Throw New Exception("Reserve transaction details mismatch from address: " & dt.fromWallet)
            If dt.toWallet.ToLower <> det.To.ToLower Then Throw New Exception("Reserve transaction details mismatch to address: " & dt.fromWallet)
            If dt.fromAmount <> CDec(det.amount) Then Throw New Exception("Reserve transaction details mismatch amount: " & dt.fromAmount.ToString)
            If Not dt.Status Then Throw New Exception("Wrong reserve transaction details status: " & dt.Status.ToString)
            If dt.reserveID <> RT.id Then Throw New Exception("Reserve record id mismatch : " & dt.reserveID.ToString)
        End If
    End Function
End Class
