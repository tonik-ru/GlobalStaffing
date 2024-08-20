Imports System.CodeDom
Imports System.Collections.Concurrent
Imports System.Configuration
Imports System.Data.SqlClient
Imports System.IO
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.extListOfCryptoCoin
Imports Nethereum.Hex.HexConvertors.Extensions


<WorkingPeriod(3600)>
Public Class ConsistencyCheckingHandler
    Inherits HandlerBase

    Private Shared CustomerLocks As New Dictionary(Of Integer, SemaphoreSlim)
    Private Shadows Logger As New Logger With {.Prefix = "ConsistencyChecking", .CopyToTelegram = False}

    Public Sub New()
        Logger.clearLogFiles()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        'Return
        SubTask.Enter("RunAsync")
        Try
            Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
            Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList

            Await CheckCustomer(CustomerID, Today.AddDays(-1)).ConfigureAwait(False)
        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("ConsistencyCheckingHandler.RunAsync - customer ID:" & CustomerID, ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Async Function CheckCustomer(CustomerID As Integer, Optional fromDt As Date = #1/1/2000#) As Task
        SubTask.Enter("CheckCustomer " & CustomerID)
        Try
            Debug.WriteLine("CustomerID=" & CustomerID.ToString)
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
                    SubTask.Enter("spGetTransactions")
                    Dim DS As DataSet
                    Try
                        DS = Await DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@fromDt", fromDt), New SqlParameter("@includeRefunds", 1), New SqlParameter("@recCount", 1000000)}).ConfigureAwait(False)
                        DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
                    Finally
                        SubTask.Exit()
                    End Try
                    Dim trList = DS.Tables(0).Select.Select(Function(x) New Transaction(CN, x)).ToList
                    Dim dicDS As New ConcurrentDictionary(Of Integer, DataSet)
                    SubTask.Enter("spGetSubTransactions")
                    Try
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
                    Finally
                        SubTask.Exit()
                    End Try

                    Dim checkedTr = New HashSet(Of Integer)

                        For Each App In appList
                            Dim lst = trList.Where(Function(x) x.confirmDate >= fromDt AndAlso (x.fromAddress.ToLower = App.bankID.ToLower OrElse x.toAddress.ToLower = App.bankID.ToLower)).OrderByDescending(Function(x) x.id).ToList
                            For Each T In lst
                                If (T.type = eTransactionType.Incoming AndAlso T.fromAddress = "n/a" AndAlso T.txID = "n/a" AndAlso T.ParentTxID = 0 AndAlso T.createDate = #2019-01-01#) OrElse (T.type = eTransactionType.Incoming AndAlso T.createDate.AddYears(1) < Now) Then
                                    Exit For
                                End If
                                If dicDS.ContainsKey(T.id) Then
                                    If checkedTr.Contains(T.id) Then Continue For
                                    Await CheckTransaction(T, trList, appList, dicDS(T.id)).ConfigureAwait(False)
                                    checkedTr.Add(T.id)
                                Else
                                    T.id.ToString()
                                End If
                            Next

                            'Dim teListETH = If(App.Network = "ETH", Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({App.bankID}, shCoinList.Where(Function(x) x.Network = "ETH" AndAlso x.CoinCode.ToLower = App.bankName.ToLower).ToList, fromDt).ConfigureAwait(False), Nothing)
                            'Dim teListBTC = If(App.Network = "BTC", Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({App.bankID}, shCoinList.Where(Function(x) x.Network = "BTC").ToList, fromDt).ConfigureAwait(False), Nothing)
                            'Dim teListBB = If(Not String.IsNullOrEmpty(App.bbWallet), Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync({App.bbWallet}, shCoinList.Where(Function(x) x.Network = "BB").ToList, fromDt).ConfigureAwait(False), Nothing)
                            'Dim TE As TransferEvent
                            'If teListETH IsNot Nothing Then
                            '    For Each TE In teListETH
                            '        Dim T = Await FindTransaction(TE, trList).ConfigureAwait(False)
                            '        If T Is Nothing Then
                            '            Logger.Log("Customer : " & CustomerID, "ETH Blockchain transaction not found in DB : " & TE.TxID)
                            '        ElseIf T.Details?.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = TE.TxID.EnsureHexPrefix.ToLower AndAlso x.Status.HasValue AndAlso x.Status = False) IsNot Nothing Then
                            '            Logger.Log("Customer : " & CustomerID, "Executed ETH blockchain transaction marked as cancelled was found in DB: " & TE.TxID)
                            '        End If
                            '    Next
                            'End If
                            'TE = Nothing
                            'If teListBTC IsNot Nothing Then
                            '    For Each TE In teListBTC
                            '        Dim T = Await FindTransaction(TE, trList).ConfigureAwait(False)
                            '        If T Is Nothing Then Logger.Log("Customer : " & CustomerID, "BTC Blockchain transaction not found in DB : " & TE.TxID)
                            '    Next
                            'End If
                            'TE = Nothing
                            'If teListBB IsNot Nothing Then
                            '    For Each TE In teListBB
                            '        Dim T = Await FindTransaction(TE, trList).ConfigureAwait(False)
                            '        If T IsNot Nothing Then
                            '            TE.GasPrice = T.id
                            '        End If
                            '        If T Is Nothing Then
                            '            Logger.Log("Customer : " & CustomerID, "BB Blockchain transaction not found in DB : " & TE.TxID)
                            '        ElseIf T.Details?.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = TE.TxID.EnsureHexPrefix.ToLower AndAlso x.Status.HasValue AndAlso x.Status = False) IsNot Nothing Then
                            '            Logger.Log("Customer : " & CustomerID, "Executed BB blockchain transaction marked as cancelled was found in DB: " & TE.TxID)
                            '        End If
                            '    Next
                            'End If
                            'If teListBB.Count > 0 Then
                            '    Dim strOut = String.Join(vbCrLf, teListBB.OrderByDescending(Function(o) o.BlockDate).Select(Function(x) String.Join(",", {"""" & x.BlockDate.ToString & """", x.BlockNumber.ToString, """" & x.TxID & """", """" & x.From & """", """" & x.To & """", """" & x.Coin.CoinCode & """", x.Amount, x.GasPrice})))
                            '    IO.File.WriteAllText("c:\Log\bbTxList.csv", strOut)
                            'End If
                        Next
                    Finally
                        localLock.Release()
                End Try
            Else
                Logger.Log("Consistency customerID:" & CustomerID, "Consistency checker is locked")
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Shared Async Function CheckTransaction(CustomerID As Integer, transactionID As Integer) As Task
        Dim handler As ConsistencyCheckingHandler = Await CreateHandler(GetType(ConsistencyCheckingHandler), CustomerID).ConfigureAwait(False)
        If handler IsNot Nothing Then
            Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
            handler.Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList

            Await handler.CheckTransaction(transactionID).ConfigureAwait(False)
        End If
    End Function

    Protected Async Function CheckTransaction(transactionID As Integer) As Task
        Dim appList = SessionBasket.Apps(CustomerID).Select.Select(Function(x) New CustomerApp(x, "")).Where(Function(y) String.IsNullOrEmpty(y.bankID) = False AndAlso y.exchangeID = GlobalStaffingCrypto.ExchangeService.Exchange.None AndAlso y.plaidID = 0 AndAlso String.IsNullOrEmpty(y.apiKey)).ToList
        Dim connectionStr As String = ConfigurationManager.ConnectionStrings("db").ConnectionString
        Dim CN As New SqlConnection(connectionStr)
        Dim DS = Await DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@id", transactionID)}).ConfigureAwait(False)
        DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
        Dim T = New Transaction(CN, DS.Tables(0).Rows(0))
        Dim D = Await DB.ExecuteDSAsync(CN, "spGetSubTransactions", {New SqlParameter("@id", transactionID)}).ConfigureAwait(False)
        D.Tables(0).TableName = "reserve"
        D.Tables(1).TableName = "inter"
        D.Tables(2).TableName = "interProfile"
        D.Tables(3).TableName = "invest"
        D.Tables(4).TableName = "book"
        D.Tables(5).TableName = "details"

        If T.Details.Count = 0 Then
            T.Details = D.Tables("details").Select.Select(Function(y) New TransactionDetail(T.CustomerID, T.transactionSpeed, y)).OrderBy(Function(y) y.id).ToList
        End If
        Dim App = appList.FirstOrDefault(Function(x) x.bankID.EnsureHexPrefix.ToLower = T.fromAddress.EnsureHexPrefix.ToLower)
        Dim trList = New List(Of Transaction)
        trList.Add(T)
        Await CheckTransaction(T, trList, appList, D).ConfigureAwait(False)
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

    Private Async Function FindTransaction(TE As TransferEvent, trList As List(Of Transaction)) As Task(Of Transaction)
        Try
            Dim T = trList.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = TE.TxID.EnsureHexPrefix.ToLower OrElse x.txIDBB.EnsureHexPrefix.ToLower = TE.TxID.EnsureHexPrefix.ToLower OrElse x.Details.Exists(Function(y) y.txID.EnsureHexPrefix.ToLower = TE.TxID.EnsureHexPrefix.ToLower))
            If T IsNot Nothing Then Return T
        Catch ex As Exception
            ex.ToString()
        End Try
        Return Nothing
    End Function

    Public Async Function CheckTransaction(T As Transaction, trList As List(Of Transaction), appList As List(Of CustomerApp), Optional DS As DataSet = Nothing) As Task
        SubTask.Enter("CheckTransaction " & T.id.ToString)
        Try
            If T.type = eTransactionType.Incoming Then
                Dim App = appList.FirstOrDefault(Function(x) x.bankID.EnsureHexPrefix.ToLower = T.toAddress.EnsureHexPrefix.ToLower AndAlso x.bankName = T.toCoinCode)
                If App Is Nothing Then
                    App = appList.FirstOrDefault(Function(x) x.bankID.EnsureHexPrefix.ToLower = T.toAddress.EnsureHexPrefix.ToLower)
                    If App Is Nothing Then
                        Throw New Exception($"Unable to locate the app with address: {T.toAddress} belonging to customer: {CustomerID} within the income transaction.")
                    Else
                        Throw New Exception($"Unable to locate the app with coin code: {T.toCoinCode} for the address: {T.toAddress} belonging to customer: {CustomerID} within the income transaction.")
                    End If
                End If
                Await CheckIncoming(T, App, DS).ConfigureAwait(False)
                Return
            End If
            If T.confirmStatus = eTransactionStatus.Complete AndAlso T.fromAmount = 0 AndAlso T.toAmount = 0 Then Return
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
            If Not T.txID.Equals("n/a", StringComparison.InvariantCultureIgnoreCase) _
                    AndAlso Not String.IsNullOrEmpty(T.txID) _
                    AndAlso trList.LongCount(Function(x) x.CustomerID = T.CustomerID _
                    AndAlso x.txID.EnsureHexPrefix.ToLower = T.txID.EnsureHexPrefix.ToLower _
                    AndAlso x.fromCoinCode = T.fromCoinCode _
                    AndAlso x.toCoinCode = T.toCoinCode) > 1 Then
                Info(T, $"Transactions duplicated: customerID={T.CustomerID}, txID={T.txID}")
            End If
            If DS.Tables("inter").Rows.Count > 1 Then Info(T, $"Transaction consists of several intermediate transactions")
            Dim path = Await GetTransactionPath(Me, T).ConfigureAwait(False)
            Select Case path.Path
                Case eTransactionPath.BBSameBaseCoin
                    Await CheckBBSameBaseCoin(T, path, trList, appList, DS).ConfigureAwait(False)
                Case eTransactionPath.SameCoin
                    Await CheckSameCoin(T, path, trList, appList, DS).ConfigureAwait(False)
                Case eTransactionPath.BBExchangedOnReserve
                    Await CheckBBExchangedOnReserve(T, path, trList, appList, DS).ConfigureAwait(False)
                Case eTransactionPath.ExchangedOnService
                    Await CheckExchangedOnService(T, path, trList, appList, DS).ConfigureAwait(False)
                Case eTransactionPath.Intermediate
                    Await CheckIntermediate(T, path, trList, appList, DS).ConfigureAwait(False)
                Case eTransactionPath.InvestingDeposit
                    Await CheckInvestingDeposit(T, path, trList, appList, DS).ConfigureAwait(False)
                Case eTransactionPath.InvestingWithdrawal
                    Await CheckInvestingWithdrawal(T, path, trList, appList, DS).ConfigureAwait(False)
                Case eTransactionPath.BBBurn
                    Await CheckBBBurn(T, path, trList, appList, DS).ConfigureAwait(False)
            End Select

            'Dim fromCoin As CryptoCoin
            'If T.fromCoinCode.ToLower = "btc" Then
            '    fromCoin = shCoinList.FindCoin(T.fromCoinCode, "BTC")
            'ElseIf T.fromCoinCode.ToLower = "trx" Then
            '    fromCoin = shCoinList.FindCoin(T.fromCoinCode, "TRX")
            'Else
            '    fromCoin = shCoinList.FindCoin(T.fromCoinCode, App.Network)
            'End If
            'If fromCoin Is Nothing Then Info(T, "From coin not found")
            'Dim toCoin As CryptoCoin
            'toCoin = shCoinList.FindCoin(T.toCoinCode, T.Network)

            'If toCoin Is Nothing Then Info(T, "To coin not found")
            'Dim bbCoin = shCoinList.FirstOrDefault(Function(x) x.CoinCode.ToLower = fromCoin.bbCoinCode.ToLower AndAlso x.Network = "BB")
            'Dim det As BlockchainDetail = Nothing
            'If String.IsNullOrEmpty(T.txID) = False AndAlso T.txID <> "n/a" AndAlso (String.IsNullOrEmpty(T.fromWalletBB) OrElse String.IsNullOrEmpty(T.toWalletBB)) Then
            '    det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txID, fromCoin).ConfigureAwait(False)
            '    If det Is Nothing Then
            '        det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txID, toCoin).ConfigureAwait(False)
            '    End If
            '    If det Is Nothing AndAlso T.Details.Count > 0 Then
            '        Dim DLast = T.Details.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = T.txID.EnsureHexPrefix.ToLower)
            '        If DLast IsNot Nothing Then
            '            For Each D In T.Details.Where(Function(x) x.fromWallet.EnsureHexPrefix.ToLower = DLast.fromWallet.EnsureHexPrefix.ToLower AndAlso x.nonce = DLast.nonce).OrderByDescending(Function(x) x.dt)
            '                det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(D.txID, toCoin).ConfigureAwait(False)
            '                If det IsNot Nothing Then
            '                    Logger.Log("Check transaction id:" & T.id.ToString, $"WARNING: Adjuster racing condition found. Executed txID: {D.txID} Transaction status: {T.confirmStatus}")
            '                    Exit For
            '                End If
            '            Next
            '        End If
            '    End If
            '    If det Is Nothing Then Info(T, "Transaction not found in blockchain txid: " & T.txID)
            'End If
            'Dim detBB As BlockchainDetail = Nothing
            'If String.IsNullOrEmpty(T.txIDBB) = False Then
            '    If bbCoin Is Nothing Then Info(T, "BB coin not found")
            '    detBB = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txIDBB, bbCoin).ConfigureAwait(False)
            '    If detBB Is Nothing Then Info(T, "BB transaction not found in blockchain txid: " & T.txIDBB)
            'End If
            'If String.IsNullOrEmpty(T.fromWalletBB) = False Then
            '    Await CheckBBTransaction(App, T, det, detBB, fromCoin, bbCoin, DS).ConfigureAwait(False)
            'ElseIf String.IsNullOrEmpty(T.toWalletBB) = False Then
            '    If DS.Tables("book").Rows.Count <> 1 Then Info(T, "Wrong BB transaction mint actions")
            '    Dim row As DataRow = DS.Tables("book").Rows(0)
            '    If CInt(row("opCode")) <> eBBOpCode.Mint Then Info(T, "Wrong transaction mint BB opCode : " & row("opCode").ToString)
            '    If CDec(row("amount")) <> T.toAmount Then Info(T, "Wrong transaction mint BB amount : " & row("amount").ToString)
            '    If row("address").ToString.ToLower <> T.toWalletBB.ToLower Then Info(T, "Wrong transaction mint BB address : " & row("address").ToString)
            '    Dim mintResult = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(CInt(row("taskID"))).ConfigureAwait(False)
            '    If Not mintResult.IsFinished Then Info(T, "BB transaction mint task is not completed yet : " & row("taskID").ToString)
            '    Dim bbToCoin As CryptoCoin = shCoinList.FirstOrDefault(Function(x) x.CoinCode.ToLower = toCoin.bbCoinCode.ToLower AndAlso x.Network = "BB")
            '    Dim mintDet = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(mintResult.TxId, bbToCoin)
            '    If mintDet Is Nothing Then Info(T, "Mint transaction details not found : " & row("taskID").ToString & " / " & mintResult.TxId)
            '    If mintDet.To.ToLower <> T.toWalletBB.ToLower Then Info(T, "Wrong BB mint address : " & mintDet.To)
            '    If (CDec(mintDet.amount) / CDec(Math.Pow(10, bbToCoin.Decimals))) <> T.toAmount Then Info(T, "Wrong BB mint amount : " & (CDec(mintDet.amount) / CDec(Math.Pow(10, bbToCoin.Decimals))).ToString)
            'End If

            'If T.ParentTxID > 0 Then
            '    Select Case T.type
            '        Case eTransactionType.ServiceReplenish
            '            Select Case T.confirmStatus
            '                Case eTransactionStatus.Complete
            '                    If String.IsNullOrEmpty(T.txID) AndAlso String.IsNullOrEmpty(T.txIDBB) Then Info(T, "txID is absent on completed transaction")

            '                Case eTransactionStatus.Cancelled
            '                Case eTransactionStatus.Unknown
            '                    If String.IsNullOrEmpty(T.txID) AndAlso String.IsNullOrEmpty(T.txIDBB) Then Logger.Log("Check transaction id:" & T.id.ToString, "txID is absent on service replenishment")
            '                Case Else
            '            End Select
            '        Case eTransactionType.Refund
            '        Case eTransactionType.ServiceFee
            '        Case eTransactionType.ServiceTax
            '        Case Else
            '            Info(T, "Unexpected transaction type with parent tx")
            '    End Select
            '    '---- parent may be before date limit so skip this for now 
            '    '---- If trList.FirstOrDefault(Function(x) x.id = T.ParentTxID) Is Nothing Then Info(T, "Parent transaction not found : " & T.ParentTxID.ToString)
            '    '----
            'ElseIf String.IsNullOrEmpty(T.fromWalletBB) AndAlso String.IsNullOrEmpty(T.toWalletBB) Then
            '    If T.confirmStatus = eTransactionStatus.Complete Then
            '        If DS.Tables("invest").Rows.Count > 0 Then
            '            Await CheckInvestTransaction(T, det, DS, fromCoin, appList).ConfigureAwait(False)
            '        Else

            '            If T.fromCoinCode.ToLower = T.toCoinCode.ToLower AndAlso T.toAddress.StartsWith("DebitCard:") = False AndAlso String.IsNullOrEmpty(T.toAddress) = False Then

            '                If det.txID.ToLower <> T.txID.ToLower Then Info(T, "Wrong transaction details : " & T.txID)
            '                If det.From.IndexOf(","c) > -1 Then
            '                    Dim alst = Split(det.From.ToLower, ",")
            '                    If alst.Contains(T.fromAddress.ToLower) = False Then Info(T, "Wrong transaction from wallet : " & T.fromAddress)
            '                Else
            '                    If det.From.ToLower <> T.fromAddress.ToLower Then Info(T, "Wrong transaction from wallet : " & T.fromAddress)
            '                End If
            '                If det.To.IndexOf(","c) > -1 Then
            '                    Dim alst = Split(det.To.ToLower, ",")
            '                    If alst.Contains(T.toAddress.ToLower) = False Then Info(T, "Wrong transaction to wallet : " & T.toAddress)
            '                Else
            '                    If det.To.ToLower <> T.toAddress.ToLower Then Info(T, "Wrong transaction to wallet : " & T.toAddress)
            '                End If
            '                If det.btcOutputs IsNot Nothing Then
            '                    Dim toOut = det.btcOutputs.FirstOrDefault(Function(x) x.Address.ToLower = T.toAddress.ToLower)
            '                    If (CDec(toOut.Amount) / CDec(Math.Pow(10, fromCoin.Decimals))) <> T.toAmount Then Info(T, "Wrong transaction amount : " & T.fromAmount.ToString)
            '                Else
            '                    If (CDec(det.amount) / CDec(Math.Pow(10, fromCoin.Decimals))) <> T.fromAmount Then Info(T, "Wrong transaction amount : " & T.fromAmount.ToString)
            '                End If
            '                Dim tLst = trList.Where(Function(x) x.ParentTxID = T.id).ToList
            '                If tLst.Count > 0 Then
            '                    'TODO
            '                End If
            '            Else
            '                If DS.Tables("inter").Rows.Count > 0 Then
            '                    If DS.Tables("inter").Rows.Count > 1 Then Info(T, "To much intermediate transactions")
            '                    Dim row = DS.Tables("inter").Rows(0)
            '                    If CInt(row("confirmStatus")) <> eTransactionStatus.Complete Then Info(T, "Wrong intermediate transaction status : " & row("confirmStatus").ToString)
            '                    Dim Prow = DS.Tables("interProfile").Select($"id={row("intermediateProfileID").ToString }").FirstOrDefault
            '                    Dim idet = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(row("txID").ToString, fromCoin).ConfigureAwait(False)
            '                    If idet Is Nothing Then Info(T, "Intermediate transaction not found txid: " & row("txID").ToString)
            '                    If idet.From.ToLower <> T.fromAddress.ToLower Then Info(T, "Wrong intermediate transaction from address: " & idet.From)
            '                    If idet.To.ToLower <> Prow(If(fromCoin.isBtcBlockchain, "entryWalletBTC", "entryWallet")).ToString.ToLower Then Info(T, "Wrong intermediate transaction to address: " & idet.To)
            '                    If CDec(idet.amount) / CDec(Math.Pow(10, fromCoin.Decimals)) <> row("amount") Then Info(T, "Wrong intermediate transaction amount : " & CDec(idet.amount) / CDec(Math.Pow(10, fromCoin.Decimals)))
            '                End If
            '                'TODO 
            '            End If
            '        End If
            '    ElseIf T.confirmStatus = eTransactionStatus.Cancelled Then
            '        Dim refundList = trList.Where(Function(x) x.type = eTransactionType.Refund AndAlso x.ParentTxID = T.id).ToList
            '        If refundList.Count <> 1 Then Info(T, "Wrong refund records for cancelled transaction cnt: " & refundList.Count.ToString)
            '        Dim r = refundList(0)
            '        If r.fromAddress.ToLower <> T.toAddress.ToLower Then Info(T, "Wrong refund from address : " & r.fromAddress)
            '        If r.toAddress.ToLower <> T.fromAddress.ToLower Then Info(T, "Wrong refund to address : " & r.toAddress)
            '        If r.toAmount <> T.fromAmount Then Info(T, "Wrong refund to amount : " & r.toAmount)
            '        If r.fromAmount <> T.toAmount Then Info(T, "Wrong refund from amount : " & r.fromAmount)
            '        If r.toCoinCode.ToLower <> T.fromCoinCode.ToLower Then Info(T, "Wrong refund to coin : " & r.toCoinCode)
            '        If r.fromCoinCode.ToLower <> T.toCoinCode.ToLower Then Info(T, "Wrong refund from coin : " & r.fromCoinCode)
            '        If r.txID.ToLower <> "n/a" Then
            '            If String.IsNullOrEmpty(r.txID) Then Info(T, "Wrong refund record txID : ")
            '            Dim rdet = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(r.txID, toCoin).ConfigureAwait(False)
            '            If rdet Is Nothing Then Info(T, "refund transaction not found txid:" & r.txID)
            '            If rdet.To.ToLower <> T.fromAddress.ToLower Then Info(T, "Wrong refund transaction to address : " & rdet.To)
            '            If CDec(rdet.amount) / CDec(Math.Pow(10, toCoin.Decimals)) <> r.toAmount Then Info(T, "Wrong refund transaction amount : " & CDec(rdet.amount) / CDec(Math.Pow(10, toCoin.Decimals)))
            '        End If
            '    End If

            'End If


        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("Check transaction id:" & T.id.ToString, ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function CheckBBBurn(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim rows = DS.Tables("book").Select("opCode=2")
        If rows.Length <> 1 Then Throw New Exception("Wrong burn task count: " & rows.Length.ToString)
        Dim b = rows(0)
        If b("coinCode").ToString.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong BB coin code in burn coin task: " & b("coinCode").ToString)
        If b("address").ToString.EnsureHexPrefix.ToLower <> T.fromWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in burn coin task: " & b("address").ToString)
        If b("amount") <> T.toAmount Then Info(T, "Wrong amount in burn coin task: " & b("amount").ToString)
        If b("confirmStatus") <> 2 Then
            Info(T, "Wrong status for burn coin task: " & b("confirmStatus").ToString)
        End If
        If String.IsNullOrEmpty(b("opTxID").ToString) Then Info(T, "TxID for burn task is empty")
        Dim burn = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(b("opTxID").ToString, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
        If burn Is Nothing Then Throw New Exception("Burn transaction not found on blockchain: " & b("opTxID").ToString)
        If burn.coinCode.ToLower <> b("coinCode").ToString.ToLower Then Info(T, "Wrong coin code in burn transaction: " & burn.coinCode)
        If CDec(burn.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> b("amount") Then Info(T, "Wrong amount in burn transaction: " & (CDec(burn.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
        If burn.To.EnsureHexPrefix.ToLower <> T.fromWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong burning address: " & burn.To)

    End Function

    Public Shared Function IsSameAddress(source As String, destination_s As String) As Boolean
        If source = Nothing OrElse destination_s = Nothing Then
            Return False
        End If
        If source <> destination_s Then
            Dim addrs = destination_s.Split({","c}, StringSplitOptions.RemoveEmptyEntries)
            If Not addrs.Contains(source) Then
                'check if KDA address
                If source.ToLower.StartsWith("k:") AndAlso destination_s.ToLower.StartsWith("k:") Then
                    Dim sa = source.ToLower.Split(":")(1)
                    Dim da = destination_s.ToLower.Split(":")(1)
                    Return sa = da
                Else
                    Return False
                End If
            Else
                Return True
            End If
        Else
            Return True
        End If
    End Function

    Public Shared Function SatoshiToCurrency(amount As Decimal, coin As CryptoCoin) As Decimal
        Return amount / CDec(Math.Pow(10, coin.Decimals))
    End Function

    Private Async Function CheckIncoming(T As Transaction, A As CustomerApp, DS As DataSet) As Task
        If String.IsNullOrEmpty(T.txID) AndAlso Not String.IsNullOrEmpty(T.txIDBB) Then
            ' BB path
            Dim coin = CoinList.FindCoin(T.toCoinCode, T.Network)
            Dim bbCoin = CoinList.FindCoin(coin.bbCoinCode, "BB")
            Dim d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txIDBB, bbCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            If bbCoin.CoinCode.ToLower <> d.coinCode.ToLower Then Info(T, "Wrong coin code in incoming transaction: " & T.toCoinCode)
            If T.toWalletBB.ToLower <> d.To.ToLower Then Info(T, "Wrong to address in incoming transaction: " & T.toWalletBB)
            If T.toAmount <> (CDec(d.amount) / CDec(Math.Pow(10, bbCoin.Decimals))) Then Info(T, "Wrong amount in incoming transaction: " & T.toAmount.ToString)
        ElseIf String.IsNullOrEmpty(T.txIDBB) AndAlso Not String.IsNullOrEmpty(T.txID) Then
            ' general blockchain path
            Dim coin = CoinList.FindCoin(T.toCoinCode, T.Network)
            Dim d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txID, coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            If d Is Nothing Then Throw New Exception($"Can't find transaction in blockchain, coin: {coin}, txID: {T.txID}")
            If coin.CoinCode.ToLower <> d.coinCode.ToLower Then Info(T, "Wrong coin code in incoming transaction: " & T.toCoinCode)
            If coin.isBtcBlockchain Then
                Dim output = d.btcOutputs.FirstOrDefault(Function(x) x.Address.ToLower = A.bankID.ToLower)
                d.amount = CDec(output.Amount)
                d.To = A.bankID
            End If
            If Not IsSameAddress(T.toAddress.ToLower, d.To.ToLower) Then Info(T, "Wrong to address in incoming transaction: " & T.toAddress)
            If T.toAmount <> SatoshiToCurrency(coin.AmountToDecimal(d.amount), coin) AndAlso SatoshiToCurrency(d.btcOutputs.Where(Function(x) x.Address.ToLower = T.toAddress.ToLower).Select(Function(x) CDec(x.Amount)).Sum(), coin) <> T.toAmount Then Info(T, "Wrong amount in incoming transaction: " & T.toAmount.ToString)
            If Not String.IsNullOrEmpty(A.bbWallet) Then
                Dim bbCoin = CoinList.FindCoin(coin.bbCoinCode, "BB")
                Dim Rows = DS.Tables("book").Select("opCode=1")
                If Rows.Length = 0 Then Throw New Exception("Mint record not found for incoming transaction: " & T.id.ToString)
                If Rows(0)("coinCode").ToString.ToLower <> bbCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in bb book for incoming transaction: " & Rows(0)("coinCode").ToString)
                If Rows(0)("address").ToString.ToLower <> A.bbWallet.ToLower Then Info(T, "Wrong address in bb book for incoming transaction: " & Rows(0)("address").ToString)
                If GlobalStaffing.Common.ConvertDecimal(Rows(0)("amount")) <> T.toAmount Then Info(T, "Wrong amount in bb book for incoming transaction: " & GlobalStaffing.Common.ConvertDecimal(Rows(0)("amount")))
                If Rows(0)("txID").ToString.ToLower <> T.txID.ToLower Then Info(T, "Wrong tx hash in bb book for incoming transaction: " & Rows(0)("txID").ToString.ToLower)
                If GlobalStaffing.Common.ConvertInteger(Rows(0)("confirmStatus")) <> 2 Then Info(T, "Wrong confirm status in bb book for incoming transaction: " & GlobalStaffing.Common.ConvertInteger(Rows(0)("confirmStatus")).ToString)
                If String.IsNullOrEmpty(Rows(0)("opTxId").ToString) Then
                    Info(T, "Mint transaction hash not found in bb book for incoming transaction: " & Rows(0)("opTxId").ToString)
                Else
                    d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(Rows(0)("opTxId").ToString, bbCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                    If d.coinCode.ToLower <> bbCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in bb mint transaction for incoming transaction: " & d.coinCode)
                    If d.To.ToLower <> A.bbWallet.ToLower Then Info(T, "Wrong address in bb mint transaction for incoming transaction: " & d.To)
                    If (CDec(d.amount) / CDec(Math.Pow(10, bbCoin.Decimals))) <> T.toAmount Then Info(T, "Wrong amount in bb mint transaction for incoming transaction: " & (CDec(d.amount) / CDec(Math.Pow(10, bbCoin.Decimals))).ToString)
                End If
            End If
        Else
            Info(T, "Cannot determine incoming transaction blockchain")
        End If
    End Function

    Private Async Function CheckInvestingWithdrawal(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim d As BlockchainDetail = Nothing
        If T.confirmStatus = eTransactionStatus.Complete Then
            'invest transaction
            If DS.Tables("invest").Rows.Count <> 1 Then Throw New Exception("Wrong invest transaction count: " & DS.Tables("invest").Rows.Count.ToString)
            Dim it = New InvestTransaction(DS.Tables("invest").Rows(0))
            If it.fromWallet.EnsureHexPrefix.ToLower <> T.fromAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong from address in invest transaction: " & it.fromWallet)
            If it.toWallet.EnsureHexPrefix.ToLower <> T.toAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong to address in invest transaction: " & it.toWallet)
            If it.coinCode.ToLower <> T.fromCoinCode.ToLower Then Info(T, "Wrong coin code in invest transaction: " & it.coinCode)
            If it.amount <> T.fromAmount Then Info(T, "Wrong amount in invest transaction: " & it.amount.ToString)
            If it.amountFiat <> T.fromAmountFiat Then Info(T, "Wrong amountFiat in invest transaction: " & it.amount.ToString)
            If it.txID.EnsureHexPrefix.ToLower <> T.txID.EnsureHexPrefix.ToLower Then Info(T, "Wrong transaction hash in invest transaction: " & it.txID)
            If String.IsNullOrEmpty(it.marketTxID) Then Info(T, "Market txID is empty")
            If it.confirmStatus <> eTransactionStatus.Complete Then Info(T, "Wrong transation status in invest transaction: " & it.confirmStatus.ToString)
            If it.typeID <> eInvestTransactionType.Withdrawal Then Info(T, "Wrong invest transaction type: " & it.typeID.ToString)
            If it.withdrawAmount <> T.toAmount Then Info(T, "Wrong withdraw amount in invest transaction: " & it.withdrawAmount.ToString)
            If it.withdrawAmountFiat <> T.toAmountFiat Then Info(T, "Wrong withdraw amountFiat in invest transaction: " & it.withdrawAmountFiat.ToString)
            d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(it.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            If d Is Nothing Then
                Info(T, "Invest transaction not found in blockchain: " & it.txID)
            Else
                If d.To.EnsureHexPrefix.ToLower <> T.toAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in blockchain: " & d.To)
                If d.coinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction on blockchain: " & d.coinCode)
                If path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> T.toAmount Then Info(T, "Wrong amount in transaction: " & (path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
            End If
            If Not String.IsNullOrEmpty(T.toWalletBB) Then
                If DS.Tables("book").Rows.Count <> 1 Then
                    Info(T, "Wrong burn/mint task count: " & DS.Tables("book").Rows.Count.ToString)
                Else
                    Dim rows = DS.Tables("book").Select("opCode=1")
                    If rows.Count <> 1 Then
                        Info(T, "Wrong mint task count in the book: " & rows.Count.ToString)
                    Else
                        If rows(0)("coinCode").ToString.ToLower <> If(path.toCoin.isBBNetwork, path.toCoin.CoinCode.ToLower, path.toCoin.bbCoinCode.ToLower) Then Info(T, "Wrong coin code in mint action: " & rows(0)("coinCode").ToString)
                        If rows(0)("address").ToString.EnsureHexPrefix.ToLower <> T.toWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong mint action address: " & rows(0)("address").ToString)
                        If CDec(rows(0)("amount")) <> T.toAmount Then Info(T, "Wrong amount in mint coin action: " & rows(0)("amount").ToString)
                        If rows(0)("txID").ToString.EnsureHexPrefix.ToLower <> T.txID.EnsureHexPrefix.ToLower Then Info(T, "Wrong txID in mint action: " & rows(0)("txID").ToString)
                        If rows(0)("confirmStatus") <> eTransactionStatus.Complete Then Info(T, "Mint action status is incomlete")
                        If String.IsNullOrEmpty(rows(0)("opTxId").ToString) Then Info(T, "Mint action opTxId is empty")
                    End If
                End If
            End If
        ElseIf T.confirmStatus = eTransactionStatus.Cancelled Then
        End If
    End Function

    Private Async Function CheckInvestingDeposit(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim d As BlockchainDetail = Nothing
        If T.confirmStatus = eTransactionStatus.Complete Then
            'invest transaction
            If DS.Tables("invest").Rows.Count <> 1 Then Throw New Exception("Wrong invest transaction count: " & DS.Tables("invest").Rows.Count.ToString)
            Dim it = New InvestTransaction(DS.Tables("invest").Rows(0))
            If it.fromWallet.EnsureHexPrefix.ToLower <> T.fromAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong from address in invest transaction: " & it.fromWallet)
            If it.toWallet.EnsureHexPrefix.ToLower <> T.toAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong to address in invest transaction: " & it.toWallet)
            If it.coinCode.ToLower <> T.fromCoinCode.ToLower Then Info(T, "Wrong coin code in invest transaction: " & it.coinCode)
            If it.amount <> T.fromAmount Then Info(T, "Wrong amount in invest transaction: " & it.amount.ToString)
            If it.amountFiat <> T.fromAmountFiat Then Info(T, "Wrong amountFiat in invest transaction: " & it.amount.ToString)
            If it.txID.EnsureHexPrefix.ToLower <> T.txID.EnsureHexPrefix.ToLower Then Info(T, "Wrong transaction hash in invest transaction: " & it.txID)
            If String.IsNullOrEmpty(it.marketTxID) Then Info(T, "Market txID is empty")
            If it.confirmStatus <> eTransactionStatus.Complete Then Info(T, "Wrong transation status in invest transaction: " & it.confirmStatus.ToString)
            If it.typeID <> eInvestTransactionType.Deposit Then Info(T, "Wrong invest transaction type: " & it.typeID.ToString)
            d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(it.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            If d Is Nothing Then
                Info(T, "Invest transaction not found in blockchain: " & it.txID)
            Else
                If d.coinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction on blockchain: " & d.coinCode)
                If path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> T.fromAmount Then Info(T, "Wrong amount in transaction: " & (path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
            End If
            If Not String.IsNullOrEmpty(T.fromWalletBB) Then
                Dim rcoin = CoinList.FindCoin(T.fromCoinCode, path.Wfrom.network)
                'bb lock transaction
                If String.IsNullOrEmpty(T.txIDBB) Then
                    Info(T, "BB transaction hash is empty")
                Else

                    Dim detBB = T.Details.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = T.txIDBB.EnsureHexPrefix.ToLower)
                    If detBB Is Nothing Then
                        Info(T, "BB transaction details not found")
                    Else
                        d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(detBB.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                        If d Is Nothing Then
                            Info(T, "BB transaction not found in blockchain: " & detBB.txID)
                        Else
                            If detBB.fromWallet.EnsureHexPrefix.ToLower <> path.Wfrom.bbAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong fromWallet in transaction details: " & detBB.fromWallet)
                            If d.From.EnsureHexPrefix.ToLower <> path.Wfrom.bbAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong fromWallet in blockchain: " & d.From)
                            If detBB.toWallet.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in transaction details: " & detBB.toWallet)
                            If d.To.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in blockchain: " & d.To)
                            If detBB.fromCoinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction details: " & detBB.fromCoinCode)
                            If d.coinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction on blockchain: " & d.coinCode)
                            If detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> T.fromAmount Then Info(T, "Wrong amount in transaction details: " & (detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                            If path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> T.fromAmount Then Info(T, "Wrong amount in transaction: " & (path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                        End If
                    End If
                End If
                'reserve transaction

                If DS.Tables("reserve").Rows.Count <> 1 Then Throw New Exception("Wrong reserve transactions count: " & DS.Tables("reserve").Rows.Count.ToString)
                Dim rt = DS.Tables("reserve").Rows(0)
                d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(rt("txID").ToString, rcoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                If d Is Nothing Then Throw New Exception("Reserve transaction not found in blockchain: " & rt("txID").ToString)
                'If rt("toWallet").ToString.EnsureHexPrefix.ToLower <> toAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toAddress in reserve transaction: " & rt("toWallet").ToString)
                If rt("coinCode").ToString.ToLower <> T.fromCoinCode.ToLower Then Info(T, "Wrong coin code in reserve transaction: " & rt("coinCode").ToString)
                If rt("amount") <> T.fromAmount Then Info(T, "Wrong amount in reserve transaction: " & rt("amount").ToString)
                If rt("confirmStatus") <> 2 Then Info(T, "Wrong confirmStatus in reserve transaction: " & rt("confirmStatus"))
                Dim det = T.Details.FirstOrDefault(Function(x) x.reserveID = CInt(rt("id")) AndAlso x.txID.EnsureHexPrefix.ToLower = rt("txID").ToString.EnsureHexPrefix.ToLower)
                If det Is Nothing Then
                    Info(T, "Reserve transaction details not found")
                Else
                    If Not det.Status.HasValue OrElse det.Status = False Then Info(T, "Reserve transaction does not completed")
                    If det.toWallet.EnsureHexPrefix.ToLower <> rt("toWallet").ToString.EnsureHexPrefix.ToLower Then Info(T, "Wrong reserve transaction toWallet in details: " & det.toWallet)
                    If det.fromCoinCode.ToLower <> rt("coinCode").ToString.ToLower Then Info(T, "Wrong reserve transaction coin code in details: " & det.fromCoinCode)
                    If det.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> rt("amount") Then Info(T, "Wrong reserve transaction amount in details: " & (det.fromAmount / CDec(Math.Pow(10, path.toCoin.Decimals))).ToString)
                End If
                ' BB coin book
                If DS.Tables("book").Rows.Count < 1 Then
                    Info(T, "Wrong burn/mint task count: " & DS.Tables("book").Rows.Count.ToString)
                Else
                    If Convert.IsDBNull(rt("burnTaskID")) Then
                        Info(T, "Burn task ID is empty in reserve transaction")
                    Else
                        Dim rows = DS.Tables("book").Select("opCode=2 and taskID=" & rt("burnTaskID").ToString)
                        If rows.Count <> 1 Then
                            Info(T, "Burn task not found in the book: " & rt("burnTaskID").ToString)
                        Else
                            Dim b = rows(0)
                            'If CInt(b("opCode")) <> 2 Then Info(T, "Wrong task opcode of burn task: " & b("opCode").ToString())
                            If b("coinCode").ToString.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong BB coin code in burn coin task: " & b("coinCode").ToString)
                            If b("address").ToString.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in burn coin task: " & b("address").ToString)
                            If b("amount") <> T.fromAmount Then Info(T, "Wrong amount in burn coin task")
                            If b("txID").ToString().EnsureHexPrefix.ToLower <> rt("txID").ToString.EnsureHexPrefix.ToLower Then Info(T, "Wrong txID in burn coin task: " & b("txID").ToString())
                            If b("confirmStatus") <> 2 Then
                                Info(T, "Wrong status for burn coin task: " & b("confirmStatus").ToString)
                            End If
                            If String.IsNullOrEmpty(b("opTxID").ToString) Then
                                Info(T, "TxID for burn task is empty")
                            Else
                                Dim burn = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(b("opTxID").ToString, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                                If burn Is Nothing Then
                                    Info(T, "Burn transaction not found on blockchain: " & b("opTxID").ToString)
                                Else
                                    If burn.coinCode.ToLower <> b("coinCode").ToString.ToLower Then Info(T, "Wrong coin code in burn transaction: " & burn.coinCode)
                                    If CDec(burn.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> b("amount") Then Info(T, "Wrong amount in burn transaction: " & (CDec(burn.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                                    If burn.To.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong burning address: " & burn.To)
                                End If
                            End If
                        End If
                    End If
                End If
            Else
                Throw New NotImplementedException
            End If
        ElseIf T.confirmStatus = eTransactionStatus.Cancelled Then
        End If
    End Function

    Private Function CalculateAmountConsiderGas(amount As Decimal, path As TransactionPath, d As BlockchainDetail) As Decimal
        Return amount - If(path.fromCoin.isBtcBlockchain, d.gasUsedBtc, If(path.fromCoin.isEthBlockchain AndAlso path.fromCoin.CoinCode.ToLower = "eth", d.gasUsedEth, 0))
    End Function

    Private Async Function CheckIntermediate(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim d As BlockchainDetail = Nothing
        If T.confirmStatus = eTransactionStatus.Complete Then
            Dim rcoin = CoinList.FindCoin(T.fromCoinCode, path.Wfrom.network)
            Dim es As ExchangeTaskResult = Nothing
            If T.exchangeTicketID <= 0 Then
                Info(T, "Wrong exchange task ID: " & T.exchangeTicketID.ToString)
            Else
                es = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(T.exchangeTicketID, True).ConfigureAwait(False)
            End If

            'intermediate transaction
            Dim it As DataRow = Nothing
            Dim ip As DataRow = Nothing
            Dim iAddress As String

            If DS.Tables("inter").Rows.Count <> 1 Then
                Info(T, "Wrong intermediate transaction count: " & DS.Tables("book").Rows.Count.ToString)
            Else
                it = DS.Tables("inter").Rows(0)
            End If
            'intermediate address
            Dim interT = DS.Tables("inter").Select("", "id desc").Select(Function(x) New IntermediateTransaction(x)).FirstOrDefault
            If interT IsNot Nothing AndAlso interT.TransactionType = IntermediateTransaction.eIntermediateTransactionType.DeFi Then
                iAddress = interT.intermediateWallet
            Else
                If DS.Tables("interProfile").Rows.Count <> 1 Then Throw New Exception("Wrong intermediate profile count: " & DS.Tables("interProfile").Rows.Count.ToString)
                ip = DS.Tables("interProfile").Rows(0)
                iAddress = If(path.Wfrom.network.ToLower = "btc", ip("entryWalletBTC"), ip("entryWallet")).ToString
            End If
            If Not String.IsNullOrEmpty(path.Wfrom.bbAddress) AndAlso (Not String.IsNullOrEmpty(T.fromWalletBB) OrElse Not String.IsNullOrEmpty(T.toWalletBB)) Then
                'bb lock transaction
                If String.IsNullOrEmpty(T.txIDBB) Then
                    Info(T, "BB transaction hash is empty")
                Else

                    Dim detBB = T.Details.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = T.txIDBB.EnsureHexPrefix.ToLower)
                    If detBB Is Nothing Then
                        Info(T, "BB transaction details not found")
                    Else
                        d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(detBB.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                        If d Is Nothing Then
                            Info(T, "BB transaction not found in blockchain: " & detBB.txID)
                        Else
                            If detBB.fromWallet.EnsureHexPrefix.ToLower <> path.Wfrom.bbAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong fromWallet in transaction details: " & detBB.fromWallet)
                            If d.From.EnsureHexPrefix.ToLower <> path.Wfrom.bbAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong fromWallet in blockchain: " & d.From)
                            If detBB.toWallet.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in transaction details: " & detBB.toWallet)
                            If d.To.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in blockchain: " & d.To)
                            If detBB.fromCoinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction details: " & detBB.fromCoinCode)
                            If d.coinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction on blockchain: " & d.coinCode)
                            If detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> T.fromAmount Then Info(T, "Wrong amount in transaction details: " & (detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                            If CDec(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> T.fromAmount Then Info(T, "Wrong amount in transaction: " & (CDec(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                        End If
                    End If
                End If
                'reserve transaction

                If DS.Tables("reserve").Rows.Count <> 1 Then Throw New Exception("Wrong reserve transactions count: " & DS.Tables("reserve").Rows.Count.ToString)
                Dim rt = DS.Tables("reserve").Rows(0)
                d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(rt("txID").ToString, rcoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                If d Is Nothing Then Throw New Exception("Reserve transaction not found in blockchain: " & rt("txID").ToString)
                If rt("toWallet").ToString.EnsureHexPrefix.ToLower <> iAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toAddress in reserve transaction: " & rt("toWallet").ToString)
                If rt("coinCode").ToString.ToLower <> T.fromCoinCode.ToLower Then Info(T, "Wrong coin code in reserve transaction: " & rt("coinCode").ToString)
                If rt("amount") <> T.fromAmount Then Info(T, "Wrong amount in reserve transaction: " & rt("amount").ToString)
                If rt("confirmStatus") <> 2 Then Info(T, "Wrong confirmStatus in reserve transaction: " & rt("confirmStatus"))
                Dim det = T.Details.FirstOrDefault(Function(x) x.reserveID = CInt(rt("id")) AndAlso x.txID.EnsureHexPrefix.ToLower = rt("txID").ToString.EnsureHexPrefix.ToLower)
                If det Is Nothing Then
                    Info(T, "Reserve transaction details not found")
                Else
                    If Not det.Status.HasValue OrElse det.Status = False Then Info(T, "Reserve transaction does not completed")
                    If det.toWallet.EnsureHexPrefix.ToLower <> rt("toWallet").ToString.EnsureHexPrefix.ToLower Then Info(T, "Wrong reserve transaction toWallet in details: " & det.toWallet)
                    If det.fromCoinCode.ToLower <> rt("coinCode").ToString.ToLower Then Info(T, "Wrong reserve transaction coin code in details: " & det.fromCoinCode)
                    If det.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> rt("amount") Then Info(T, "Wrong reserve transaction amount in details: " & (det.fromAmount / CDec(Math.Pow(10, path.toCoin.Decimals))).ToString)
                End If
                ' BB coin book
                If DS.Tables("book").Rows.Count < 1 Then
                    Info(T, "Wrong burn/mint task count: " & DS.Tables("book").Rows.Count.ToString)
                Else
                    If Convert.IsDBNull(rt("burnTaskID")) Then
                        Info(T, "Burn task ID is empty in reserve transaction")
                    Else
                        Dim rows = DS.Tables("book").Select("opCode=2 and taskID=" & rt("burnTaskID").ToString)
                        If rows.Count <> 1 Then
                            Info(T, "Burn task not found in the book: " & rt("burnTaskID").ToString)
                        Else
                            Dim b = rows(0)
                            'If CInt(b("opCode")) <> 2 Then Info(T, "Wrong task opcode of burn task: " & b("opCode").ToString())
                            If b("coinCode").ToString.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong BB coin code in burn coin task: " & b("coinCode").ToString)
                            If b("address").ToString.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in burn coin task: " & b("address").ToString)
                            If b("amount") <> T.fromAmount Then Info(T, "Wrong amount in burn coin task")
                            If b("txID").ToString().EnsureHexPrefix.ToLower <> rt("txID").ToString.EnsureHexPrefix.ToLower Then Info(T, "Wrong txID in burn coin task: " & b("txID").ToString())
                            If b("confirmStatus") <> 2 Then
                                Info(T, "Wrong status for burn coin task: " & b("confirmStatus").ToString)
                            End If
                            If String.IsNullOrEmpty(b("opTxID").ToString) Then
                                Info(T, "TxID for burn task is empty")
                            Else
                                Dim burn = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(b("opTxID").ToString, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                                If burn Is Nothing Then
                                    Info(T, "Burn transaction not found on blockchain: " & b("opTxID").ToString)
                                Else
                                    If burn.coinCode.ToLower <> b("coinCode").ToString.ToLower Then Info(T, "Wrong coin code in burn transaction: " & burn.coinCode)
                                    If CDec(burn.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> b("amount") Then Info(T, "Wrong amount in burn transaction: " & (CDec(burn.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                                    If burn.To.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong burning address: " & burn.To)
                                End If
                            End If
                        End If
                    End If
                End If
            End If
            'intermediate transaction
            If DS.Tables("inter").Rows.Count <> 1 Then
                Info(T, "Wrong intermediate transaction count: " & DS.Tables("inter").Rows.Count.ToString)
            Else
                it = DS.Tables("inter").Rows(0)
                If it("confirmStatus").ToString <> "2" Then Info(T, "Wrong status of intermediate transaction: " & it("confirmStatus").ToString)
                Dim det = T.Details.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = it("txID").ToString.EnsureHexPrefix.ToLower)
                If det Is Nothing Then
                    Info(T, "Intermediate transaction details not found")
                Else
                    If Not det.Status.HasValue OrElse det.Status = False Then Info(T, "Intermediate transaction does not completed")
                    If det.toWallet.EnsureHexPrefix.ToLower <> iAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong intermediate transaction toWallet in details: " & det.toWallet)
                    If det.fromCoinCode.ToLower <> rcoin.CoinCode.ToLower Then Info(T, "Wrong intermediate transaction coin code in details: " & det.fromCoinCode)
                    If det.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> it("amount") Then Info(T, "Wrong intermediate transaction amount in details: " & (det.fromAmount / CDec(Math.Pow(10, rcoin.Decimals))).ToString)
                End If
                d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(it("txID").ToString, rcoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                If it("amount") <> CalculateAmountConsiderGas(T.fromAmount, path, d) Then Info(T, "Wrong amount of intermediate transaction: " & it("amount").ToString)

                If d Is Nothing Then Throw New Exception("Intermediate transaction not found in blockchain: " & it("txID").ToString)
                If d.To.EnsureHexPrefix.ToLower <> iAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toAddress of intermediate transaction in blockchain: " & d.To.ToString)
                If d.coinCode.ToLower <> rcoin.CoinCode.ToLower Then Info(T, "Wrong coin code of intermediate transaction in blockchain: " & d.coinCode)
                If -CalculateAmountConsiderGas(-path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, rcoin.Decimals)), path, d) <> T.fromAmount Then Info(T, "Wrong amount of intermediate transaction in blockchain: " & (path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, rcoin.Decimals))).ToString)
                If d.ConfirmStatus <> eTransactionStatus.Complete Then Info(T, "Wrong intermediate transaction status in blockchain: " & d.ConfirmStatus.ToString)
            End If
            'fundbinance
            If T.exchangeTicketID > 0 AndAlso Not String.IsNullOrEmpty(es?.DepositAddress) Then
                Dim det = T.Details.FirstOrDefault(Function(x) x.Status.HasValue AndAlso x.Status.Value AndAlso
                                                       x.fromWallet.EnsureHexPrefix.ToLower = iAddress.EnsureHexPrefix.ToLower AndAlso
                                                       x.toWallet.EnsureHexPrefix.ToLower = es.DepositAddress.EnsureHexPrefix.ToLower AndAlso
                                                       CDec(x.fromAmount) / CDec(Math.Pow(10, rcoin.Decimals)) = T.fromAmount AndAlso
                                                       x.fromCoinCode.ToLower = rcoin.CoinCode.ToLower)
                If det Is Nothing Then
                    Info(T, "Outgoing intermediate transaction details not found")
                Else
                    d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(det.txID, rcoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                    If d Is Nothing Then Throw New Exception("Outgoing intermediate transaction not found in blockchain: " & det.txID.ToString)
                    If d.To.EnsureHexPrefix.ToLower <> det.toWallet.EnsureHexPrefix.ToLower Then Info(T, "Wrong toAddress of outgoing intermediate transaction in blockchain: " & d.To.ToString)
                    If d.coinCode.ToLower <> rcoin.CoinCode.ToLower Then Info(T, "Wrong coin code of outgoing intermediate transaction in blockchain: " & d.coinCode)
                    If rcoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, rcoin.Decimals)) <> T.fromAmount Then Info(T, "Wrong amount of outgoing intermediate transaction in blockchain: " & (rcoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, rcoin.Decimals))).ToString)
                    If d.ConfirmStatus <> eTransactionStatus.Complete Then Info(T, "Wrong outgoing intermediate transaction status in blockchain: " & d.ConfirmStatus.ToString)

                End If
                If es.Withdrawals.Last.TxId.EnsureHexPrefix.ToLower <> T.txID.EnsureHexPrefix.ToLower Then Info(T, "Wrong txID in transaction: " & T.txID)
            End If
            Dim wCoin = CoinList.FindCoin(T.toCoinCode, T.Network)
            d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txID, wCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            If d Is Nothing Then Throw New Exception("Withdrawal transaction not found in blockchain: " & T.txID.ToString)
            If If(wCoin.isBtcBlockchain, Not d.To.ToLower.Split(",").Contains(T.toAddress.ToLower), d.To.EnsureHexPrefix.ToLower <> T.toAddress.EnsureHexPrefix.ToLower) Then Info(T, "Wrong toAddress of withdrawal transaction in blockchain: " & d.To.ToString)
            If d.coinCode.ToLower <> wCoin.CoinCode.ToLower Then Info(T, "Wrong coin code of withdrawal transaction in blockchain: " & d.coinCode)
            If wCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.toCoin.Decimals)) <> T.toAmount Then Info(T, "Wrong amount of withdrawal transaction in blockchain: " & (wCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, rcoin.Decimals))).ToString)
            If d.ConfirmStatus <> eTransactionStatus.Complete Then Info(T, "Wrong withdrawal transaction status in blockchain: " & d.ConfirmStatus.ToString)

        ElseIf T.confirmStatus = eTransactionStatus.Cancelled Then
            'Throw New NotImplementedException()
        End If
    End Function

    Private Async Function CheckExchangedOnService(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        If T.confirmStatus = eTransactionStatus.Complete Then
            Dim es As ExchangeTaskResult = Nothing
            Dim d As BlockchainDetail = Nothing
            If T.exchangeTicketID <= 0 Then
                Info(T, "Wrong exchange task ID: " & T.exchangeTicketID.ToString)
            Else
                es = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(T.exchangeTicketID, True).ConfigureAwait(False)
            End If
            If Not String.IsNullOrEmpty(T.fromWalletBB) OrElse Not String.IsNullOrEmpty(T.txIDBB) Then
                'BB with FinalDestination=false sends to Exchange service and then service withdraw toCoin to destination
                'bb lock transaction
                If String.IsNullOrEmpty(T.txIDBB) Then
                    Info(T, "BB transaction hash is empty")
                Else

                    Dim detBB = T.Details.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = T.txIDBB.EnsureHexPrefix.ToLower)
                    If detBB Is Nothing Then
                        Info(T, "BB transaction details not found")
                    Else

                        d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(detBB.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                        If d Is Nothing Then
                            Info(T, "BB transaction not found in blockchain: " & detBB.txID)
                        Else

                            If detBB.fromWallet.EnsureHexPrefix.ToLower <> T.fromWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong fromWallet in transaction details: " & detBB.fromWallet)
                            If d.From.EnsureHexPrefix.ToLower <> T.fromWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong fromWallet in blockchain: " & d.From)
                            If detBB.toWallet.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in transaction details: " & detBB.toWallet)
                            If d.To.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in blockchain: " & d.To)
                            If detBB.fromCoinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction details: " & detBB.fromCoinCode)
                            If d.coinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction on blockchain: " & d.coinCode)
                            If detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> If({"eth", "btc"}.Contains(path.fromCoin.CoinCode.ToLower), T.fromAmount - detBB.GasUsed, T.fromAmount) Then Info(T, "Wrong amount in transaction details: " & (detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                            If CDec(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> If({"eth", "btc"}.Contains(path.fromCoin.CoinCode.ToLower), T.fromAmount - detBB.GasUsed, T.fromAmount) Then Info(T, "Wrong amount in transaction: " & (CDec(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                        End If
                    End If
                End If
                'reserve transaction
                If DS.Tables("reserve").Rows.Count <> 1 Then Throw New Exception("Wrong reserve transactions count: " & DS.Tables("reserve").Rows.Count.ToString)
                Dim rt = DS.Tables("reserve").Rows(0)
                Dim rcoin = CoinList.FindCoin(T.fromCoinCode, path.Wfrom.network)
                If path.Wfrom.App.Provider = eNetworkProvider.Wyre Then
                    rcoin = rcoin.Clone()
                    rcoin.Network = "WYRE"
                End If
                If T.toAddress.StartsWith("DebitCard:") = False AndAlso Convert.IsDBNull(rt("txID")) Then
                    Info(T, "Reserve transaction hash is empty")
                ElseIf T.toAddress.StartsWith("DebitCard:") = False Then
                    If T.Network.ToLower <> "xrp" Then
                        d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(rt("txID").ToString, rcoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                        If d Is Nothing Then Throw New Exception("Reserve transaction not found in blockchain: " & rt("txID").ToString)
                    End If
                    If T.exchangeProviderType = eExchangeProviderType.Defi Then
                        Dim interT = DS.Tables("inter").Select("", "id desc").Select(Function(x) New IntermediateTransaction(x)).First
                        If interT IsNot Nothing Then
                            Dim resT = New ReserveTransaction(rt)
                            If interT.intermediateWallet.EnsureHexPrefix.ToLower <> resT.toWallet.EnsureHexPrefix.ToLower AndAlso Not resT.toWallet.StartsWith("DebitCard:") Then Info(T, "Wrong intermediateWallet in intermediate transaction: " & interT.intermediateWallet)
                            If interT.amount <> resT.amount Then Info(T, "Wrong amount in intermediate transaction: " & interT.amount)
                            If interT.txID <> resT.txID Then Info(T, "Wrong txID in intermediate transaction: " & interT.txID)
                            If interT.TransactionType <> IntermediateTransaction.eIntermediateTransactionType.DeFi Then Info(T, $"Wrong TransactionType (should be type 3) in intermediate transaction: {interT.TransactionType}")
                            If interT.confirmStatus <> resT.confirmStatus Then Info(T, "Wrong confirmStatus in intermediate transaction: " & interT.confirmStatus)
                        End If
                    Else
                        If es?.DepositAddress IsNot Nothing Then
                            If rt("toWallet").ToString.EnsureHexPrefix.ToLower <> es?.DepositAddress?.EnsureHexPrefix.ToLower AndAlso Not rt("toWallet").ToString.StartsWith("DebitCard:") Then Info(T, "Wrong toAddress in reserve transaction: " & rt("toWallet").ToString)
                        End If
                    End If

                    If rt("coinCode").ToString.ToLower <> T.fromCoinCode.ToLower Then Info(T, "Wrong coin code in reserve transaction: " & rt("coinCode").ToString)
                    Dim rtAmount = CDec(rt("amount"))
                    Dim feeCoinAmount As Decimal = 0D
                    If Customer.feeExchangeSpread > 0 Then
                        feeCoinAmount = Math.Round(T.fromAmount * Customer.feeExchangeSpread / 100D, rcoin.Decimals)
                    End If
                    If (rtAmount + feeCoinAmount) <> T.fromAmount Then Info(T, "Wrong amount in reserve transaction: " & rt("amount").ToString)
                    If rt("confirmStatus") <> 2 Then Info(T, "Wrong confirmStatus in reserve transaction: " & rt("confirmStatus"))
                    If Not rcoin.isWyreBlockchain AndAlso T.Network.ToLower <> "xrp" Then
                        Dim det = T.Details.FirstOrDefault(Function(x) x.reserveID = CInt(rt("id")) AndAlso x.txID.EnsureHexPrefix.ToLower = rt("txID").ToString.EnsureHexPrefix.ToLower)
                        If det Is Nothing Then
                            Info(T, "Reserve transaction details not found")
                        Else
                            If Not det.Status.HasValue OrElse det.Status = False Then Info(T, "Reserve transaction does not completed")
                            If det.toWallet.EnsureHexPrefix.ToLower <> rt("toWallet").ToString.EnsureHexPrefix.ToLower Then Info(T, "Wrong reserve transaction toWallet in details: " & det.toWallet)
                            If det.fromCoinCode.ToLower <> rt("coinCode").ToString.ToLower Then Info(T, "Wrong reserve transaction coin code in details: " & det.fromCoinCode)
                            If det.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> rt("amount") Then Info(T, "Wrong reserve transaction amount in details: " & (det.fromAmount / CDec(Math.Pow(10, path.toCoin.Decimals))).ToString)
                        End If
                    End If
                End If
                ' BB coin book
                Dim burnRows = DS.Tables("book").Select("opCode=2")
                If burnRows.Length <> 1 Then
                    Info(T, "Wrong burn task count: " & burnRows.Length.ToString)
                Else
                    Dim b = burnRows(0)
                    If Convert.IsDBNull(rt("burnTaskID")) Then
                        Info(T, "Burn task ID is empty in reserve transaction")
                    ElseIf CInt(b("taskID")) <> CInt(rt("burnTaskID").ToString) Then
                        Info(T, "Wrong burn task ID: " & b("taskID").ToString)
                    End If
                    If CInt(b("opCode")) <> 2 Then Info(T, "Wrong task opcode of burn task: " & b("opCode").ToString())
                    If b("coinCode").ToString.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong BB coin code in burn coin task: " & b("coinCode").ToString)
                    If b("address").ToString.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in burn coin task: " & b("address").ToString)
                    If b("amount") <> T.fromAmount Then Info(T, "Wrong amount in burn coin task")
                    If Not rcoin.isWyreBlockchain AndAlso T.Network.ToLower <> "xrp" AndAlso T.Details.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = b("txID").ToString().EnsureHexPrefix.ToLower) Is Nothing Then Info(T, "Wrong txID in burn coin task: " & b("txID").ToString())
                    If b("confirmStatus") <> 2 Then
                        Info(T, "Wrong status for burn coin task: " & b("confirmStatus").ToString)
                    End If
                    If String.IsNullOrEmpty(b("opTxID").ToString) Then
                        Info(T, "TxID for burn task is empty")
                    Else
                        Dim burn = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(b("opTxID").ToString, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                        If burn Is Nothing Then
                            Info(T, "Burn transaction not found on blockchain: " & b("opTxID").ToString)
                        Else
                            If burn.coinCode.ToLower <> b("coinCode").ToString.ToLower Then Info(T, "Wrong coin code in burn transaction: " & burn.coinCode)
                            If CDec(burn.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> b("amount") Then Info(T, "Wrong amount in burn transaction: " & (CDec(burn.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                            If burn.To.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong burning address: " & burn.To)
                        End If
                    End If
                End If
            Else
                If T.fromAddress.StartsWith("accID:") Then
                    If Not String.IsNullOrEmpty(T.toWalletBB) Then
                        Dim rows = DS.Tables("book").Select("opCode=1")
                        If rows.Length <> 1 Then
                            Info(T, "Wrong mint task count: " & rows.Length.ToString)
                        Else
                            Dim m = rows(0)
                            If m("coinCode").ToString.ToLower <> path.toCoin.CoinCode.ToLower Then Info(T, "Wrong BB coin code in mint coin task: " & m("coinCode").ToString)
                            If m("address").ToString.EnsureHexPrefix.ToLower <> T.toWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in mint coin task: " & m("address").ToString)
                            If m("amount") <> T.toAmount Then Info(T, "Wrong amount in mint coin task")
                            If m("confirmStatus") <> 2 Then
                                Info(T, "Wrong status for mint coin task: " & m("confirmStatus").ToString)
                            End If
                            If String.IsNullOrEmpty(m("opTxID").ToString) Then
                                Info(T, "TxID for mint task is empty")
                            Else
                                Dim mint = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(m("opTxID").ToString, path.toCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                                If mint Is Nothing Then
                                    Info(T, "Mint transaction not found on blockchain: " & m("opTxID").ToString)
                                Else
                                    If mint.coinCode.ToLower <> m("coinCode").ToString.ToLower Then Info(T, "Wrong coin code in mint transaction: " & mint.coinCode)
                                    If CDec(mint.amount) / CDec(Math.Pow(10, path.toCoin.Decimals)) <> m("amount") Then Info(T, "Wrong amount in burn transaction: " & (CDec(mint.amount) / CDec(Math.Pow(10, path.toCoin.Decimals))).ToString)
                                    If mint.To.EnsureHexPrefix.ToLower <> T.toWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong burning address: " & mint.To)
                                End If
                            End If

                        End If
                    End If
                ElseIf {eDestinationProfileType.SpritzBank, eDestinationProfileType.SpritzBill, eDestinationProfileType.SpritzCard}.Contains(path.P.Type) Then

                ElseIf T.toAddress.StartsWith("DebitCard:") = False Then
                    'send fromCoin to exchange service and then service withdraw toCoin to destination
                    Dim det = T.Details.FirstOrDefault(Function(x) Not x.isGas AndAlso x.Status _
                                                        AndAlso x.fromCoinCode.ToLower = path.fromCoin.CoinCode.ToLower _
                                                        AndAlso x.Network.ToLower = path.fromCoin.Network.ToLower _
                                                        AndAlso (x.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals))) = T.fromAmount - If(path.fromCoin.isBtcBlockchain OrElse path.fromCoin.isEthBlockchain AndAlso path.fromCoin.CoinCode.ToLower = "eth", x.GasUsed, 0) _
                                                        AndAlso x.toWallet.EnsureHexPrefix.ToLower = es.DepositAddress?.EnsureHexPrefix.ToLower)
                    If det Is Nothing Then Throw New Exception("Transaction details not found")
                    d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(det.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                    If d Is Nothing Then Throw New Exception("Transaction not found in blockchain: " & det.txID)
                    If es.DepositAddress.EnsureHexPrefix.ToLower <> d.To.EnsureHexPrefix.ToLower Then Info(T, "Wrong deposit address: " & d.To)
                    'If d.To.EnsureHexPrefix.ToLower <> det.toWallet.EnsureHexPrefix.ToLower Then Info(T, "Wrong deposit address in details: " & det.toWallet)
                    If det.fromCoinCode.ToLower <> T.fromCoinCode.ToLower Then Info(T, "Wrong fromCoinCode in details: " & det.fromCoinCode)
                    If d.coinCode.ToLower <> T.fromCoinCode.ToLower Then Info(T, "Wrong fromCoinCode in blockchain: " & d.coinCode)
                    If path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> CalculateAmountConsiderGas(T.fromAmount, path, d) Then Info(T, "Wrong amount in blockchain: " & (path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                    If d.ConfirmStatus <> eTransactionStatus.Complete Then Info(T, "Wrong transaction status: " & d.ConfirmStatus.ToString)
                    ' check withdrawal
                    Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
                    If P.Type = eDestinationProfileType.Wallet Then
                        If path.toCoin.isbbEthBlockchain Then
                            path.toCoin = CoinList.FindCoin(T.toCoinCode, T.Network)
                        End If
                        If Not T.txID.StartsWith("Internal") Then
                            d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(T.txID, path.toCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                            If d Is Nothing Then Throw New Exception("Withdrawal transaction not found in blockchain: " & T.txID)
                            If d.To.EnsureHexPrefix.ToLower <> T.toAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong withdrawal address: " & d.To)
                            If d.coinCode.ToLower <> path.toCoin.CoinCode.ToLower Then Info(T, "Wrong withdrawal coin code: " & d.coinCode)
                            If path.toCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.toCoin.Decimals)) <> T.toAmount Then Info(T, "Wrong withdrawal amount: " & (path.toCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.toCoin.Decimals))).ToString)
                        End If
                    End If
                Else
                    If String.IsNullOrEmpty(es.txID) Then
                        Info(T, "Bitpay transaction hash is empty")
                    End If
                    'TODO 
                End If
            End If
        ElseIf T.confirmStatus = eTransactionStatus.Cancelled Then
            'Throw New NotImplementedException()
        End If
    End Function

    Private Async Function CheckBBExchangedOnReserve(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        If T.confirmStatus = eTransactionStatus.Complete Then
            ' BB lock transaction
            Dim detBB = T.Details.FirstOrDefault(Function(x) x.fromWallet.EnsureHexPrefix.ToLower = T.fromWalletBB.EnsureHexPrefix.ToLower AndAlso x.toWallet.EnsureHexPrefix.ToLower = bbWalletAddress.EnsureHexPrefix.ToLower AndAlso x.Network = "BB" AndAlso x.fromCoinCode.ToLower = path.fromCoin.CoinCode.ToLower AndAlso (x.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals))) = T.fromAmount)
            If detBB Is Nothing Then Throw New Exception("BB lock transaction details not found")
            Dim d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(detBB.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            If d Is Nothing Then Throw New Exception("BB lock transaction not found in blockchain: " & detBB.txID)
            Dim burnTaskID = 0
            If String.IsNullOrEmpty(T.toWalletBB) OrElse Not path.isSameReservePool Then
                ' reserve transaction
                If DS.Tables("reserve").Rows.Count <> 1 Then Throw New Exception("Wrong reserve transactions count: " & DS.Tables("reserve").Rows.Count.ToString)
                Dim rt = DS.Tables("reserve").Rows(0)
                Dim rcoin = path.toCoin
                If path.Wfrom.App.Provider = eNetworkProvider.Wyre Then
                    rcoin = rcoin.Clone
                    rcoin.Network = "WYRE"
                End If
                If rcoin.isBBNetwork Then
                    rcoin = CoinList.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = rcoin.CoinCode.ToLower AndAlso x.Network.ToLower = T.Network.ToLower)
                End If
                d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(rt("txID").ToString, rcoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                If d Is Nothing Then Throw New Exception("Reserve transaction not found in blockchain: " & rt("txID").ToString)
                If rt("toWallet").ToString.EnsureHexPrefix.ToLower <> T.toAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toAddress in reserve transaction: " & rt("toWallet").ToString)
                If rt("coinCode").ToString.ToLower <> T.toCoinCode.ToLower Then Info(T, "Wrong coin code in reserve transaction: " & rt("coinCode").ToString)
                If rt("txID").ToString.EnsureHexPrefix.ToLower <> T.txID.EnsureHexPrefix.ToLower Then Info(T, "Wrong txID in reserve transaction: " & rt("txID").ToString)
                If rt("confirmStatus") <> 2 Then Info(T, "Wrong confirmStatus in reserve transaction: " & rt("confirmStatus"))
                If path.Wfrom.App.Provider = eNetworkProvider.Wyre Then
                    If rt("amount") <> (path.toCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.toCoin.Decimals))) Then Info(T, "Wrong amount in reserve transaction: " & rt("amount").ToString)
                    If T.toAmount <> (path.toCoin.AmountToDecimal(d.amount - d.gasUsed) / CDec(Math.Pow(10, path.toCoin.Decimals))) Then Info(T, "Wrong to amount in reserve transaction: " & rt("amount").ToString)
                Else
                    If rt("amount") <> T.toAmount Then Info(T, "Wrong amount in reserve transaction: " & rt("amount").ToString)
                    Dim det = T.Details.FirstOrDefault(Function(x) x.reserveID = CInt(rt("id")) AndAlso x.txID.EnsureHexPrefix.ToLower = rt("txID").ToString.EnsureHexPrefix.ToLower)
                    If det Is Nothing Then Throw New Exception("Reserve transaction details not found")
                    If Not det.Status.HasValue OrElse det.Status = False Then Info(T, "Reserve transaction does not completed")
                    If det.toWallet.EnsureHexPrefix.ToLower <> rt("toWallet").ToString.EnsureHexPrefix.ToLower Then Info(T, "Wrong reserve transaction toWallet in details: " & det.toWallet)
                    If det.fromCoinCode.ToLower <> rt("coinCode").ToString.ToLower Then Info(T, "Wrong reserve transaction coin code in details: " & det.fromCoinCode)
                    If det.fromAmount / CDec(Math.Pow(10, path.toCoin.Decimals)) <> rt("amount") Then Info(T, "Wrong reserve transaction amount in details: " & (det.fromAmount / CDec(Math.Pow(10, path.toCoin.Decimals))).ToString)
                End If
                burnTaskID = CInt(rt("burnTaskID"))
            Else
                ' BB coin mint
                Dim rows = DS.Tables("book").Select("opCode=1")
                If rows.Length <> 1 Then Throw New Exception("Wrong mint task count: " & rows.Length.ToString)
                Dim m = rows(0)
                If m("coinCode").ToString.ToLower <> path.toCoin.CoinCode.ToLower Then Info(T, "Wrong BB coin code in mint coin task: " & m("coinCode").ToString)
                If m("address").ToString.EnsureHexPrefix.ToLower <> T.toWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in mint coin task: " & m("address").ToString)
                If m("amount") <> T.toAmount Then Info(T, "Wrong amount in mint coin task: " & m("amount").ToString)
                If m("txID").ToString().EnsureHexPrefix.ToLower <> T.txID.EnsureHexPrefix.ToLower Then Info(T, "Wrong txID in mint coin task: " & m("txID").ToString())
                If m("confirmStatus") <> 2 Then
                    Info(T, "Wrong status for mint coin task: " & m("confirmStatus").ToString)
                End If
                If String.IsNullOrEmpty(m("opTxID").ToString) Then Info(T, "TxID for mint task is empty")
                Dim mint = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(m("opTxID").ToString, path.toCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                If mint Is Nothing Then Throw New Exception("Mint transaction not found on blockchain: " & m("opTxID").ToString)
                If mint.coinCode.ToLower <> m("coinCode").ToString.ToLower Then Info(T, "Wrong coin code in mint transaction: " & mint.coinCode)
                If CDec(mint.amount) / CDec(Math.Pow(10, path.toCoin.Decimals)) <> m("amount") Then Info(T, "Wrong amount in mint transaction: " & (CDec(mint.amount) / CDec(Math.Pow(10, path.toCoin.Decimals))).ToString)
                If mint.To.EnsureHexPrefix.ToLower <> T.toWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong minting address: " & mint.To)
            End If
            ' BB coin burn
            Dim burnRows = DS.Tables("book").Select("opCode=2")
            If burnRows.Length < 1 Then Throw New Exception("Wrong burn task count: " & burnRows.Length.ToString)
            ' added for case like in transaction 87857. Incorrect amount was burned in original burn task and need to burn additional amount to make balance
            If burnRows.Length > 1 Then Info(T, "Burn task count more than 1. Possible corrections")
            Dim b = burnRows(0)
            If String.IsNullOrEmpty(T.toWalletBB) Then
                If burnTaskID = 0 Then
                    Info(T, "Burn task ID is empty in reserve transaction")
                ElseIf CInt(b("taskID")) <> burnTaskID Then
                    Info(T, "Wrong burn task ID: " & b("taskID").ToString)
                End If
            End If
            If CInt(b("opCode")) <> 2 Then Info(T, "Wrong task opcode of burn task: " & b("opCode").ToString())
            If b("coinCode").ToString.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong BB coin code in burn coin task: " & b("coinCode").ToString)
            If b("address").ToString.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in burn coin task: " & b("address").ToString)
            If b("amount") <> T.fromAmount Then Info(T, "Wrong amount in burn coin task")
            If b("txID").ToString().EnsureHexPrefix.ToLower <> T.txID.EnsureHexPrefix.ToLower Then Info(T, "Wrong txID in burn coin task: " & b("txID").ToString())
            If b("confirmStatus") <> 2 Then
                Info(T, "Wrong status for burn coin task: " & b("confirmStatus").ToString)
            End If
            If String.IsNullOrEmpty(b("opTxID").ToString) Then Info(T, "TxID for burn task is empty")
            Dim burn = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(b("opTxID").ToString, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            If burn Is Nothing Then Throw New Exception("Burn transaction not found on blockchain: " & b("opTxID").ToString)
            If burn.coinCode.ToLower <> b("coinCode").ToString.ToLower Then Info(T, "Wrong coin code in burn transaction: " & burn.coinCode)
            If CDec(burn.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> b("amount") Then Info(T, "Wrong amount in burn transaction: " & (CDec(burn.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
            If burn.To.EnsureHexPrefix.ToLower <> bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong burning address: " & burn.To)
        ElseIf T.confirmStatus = eTransactionStatus.Cancelled Then
            Await CheckRefundsOnCancelled(T, path, trList, appList, DS).ConfigureAwait(False)
        End If
    End Function
    Private Async Function CheckRefundsOnCancelled(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        If T.type = eTransactionType.ServiceReplenish Then Return
        Dim lst = trList.Where(Function(x) x.ParentTxID = T.id AndAlso x.type = eTransactionType.Refund).ToList
        Dim rt = lst.FirstOrDefault
        If lst.Count <> 1 Then Info(T, "Wrong refund transactions count: " & lst.Count.ToString)
        If rt Is Nothing Then Return
        If rt.confirmStatus <> eTransactionStatus.Complete Then Info(T, "Wrong status of refund transaction: " & rt.confirmStatus.ToString)
        If rt.fromAddress.EnsureHexPrefix.ToLower <> T.toAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong from address in refund transaction: " & rt.fromAddress)
        If rt.toAddress.EnsureHexPrefix.ToLower <> T.fromAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong to address in refund transaction: " & rt.toAddress)
        If rt.fromCoinCode.ToLower <> T.toCoinCode.ToLower Then Info(T, "Wrong from coin code in refund transaction: " & rt.fromCoinCode)
        If rt.toCoinCode.ToLower <> T.fromCoinCode.ToLower Then Info(T, "Wrong to coin code in refund transaction: " & rt.toCoinCode)
        If String.IsNullOrEmpty(rt.txIDBB) Then
            If rt.fromAmount <> T.toAmount Then Info(T, "Wrong from amount in refund transaction: " & rt.fromAmount.ToString)
        Else
            If rt.fromAmount <> T.fromAmount Then Info(T, "Wrong from amount in refund transaction: " & rt.fromAmount.ToString)
        End If
        If rt.toAmount <> T.fromAmount Then Info(T, "Wrong to amount in refund transaction: " & rt.toAmount.ToString)
        If rt.txID.ToLower <> "n/a" Then
            Dim d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(rt.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            If d Is Nothing Then Info(T, "Refund transaction does not found in blockchain: " & rt.txID)
            'TODO do checking of the transactions under refund 
            'Throw New NotImplementedException
        End If
    End Function

    Private Async Function CheckSameCoin(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        If T.confirmStatus = eTransactionStatus.Complete Then
            If String.IsNullOrEmpty(T.toWalletBB) AndAlso String.IsNullOrEmpty(T.fromWalletBB) Then ' for times before BB: lookup in ETH blockchain
                path.fromCoin = CoinList.FindCoin(T.toCoinCode, T.Network)
                path.toCoin = path.fromCoin
            End If
            Dim det = T.Details.FirstOrDefault(Function(x) x.txID.EnsureHexPrefix.ToLower = T.txID.EnsureHexPrefix.ToLower)
            If det Is Nothing Then Throw New Exception("Transaction detail not found: " & T.txID)
            If Not String.IsNullOrEmpty(T.fromWalletBB) Then
                If T.txID.EnsureHexPrefix.ToLower <> T.txIDBB.EnsureHexPrefix.ToLower AndAlso T.type <> eTransactionType.ServiceReplenish Then Info(T, "TxIDBB differs from txID")
                If det.fromWallet.EnsureHexPrefix.ToLower <> T.fromWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong from address in transaction details: " & det.fromWallet)
                If det.toWallet.EnsureHexPrefix.ToLower <> T.toWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong to address in transaction details: " & det.toWallet)
            Else
                If det.fromWallet.EnsureHexPrefix.ToLower <> T.fromAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong from address in transaction details: " & det.fromWallet)
                If det.toWallet.EnsureHexPrefix.ToLower <> T.toAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong to address in transaction details: " & det.toWallet)
            End If
            If det.fromCoinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction details: " & det.fromCoinCode)
            If det.Network.ToLower <> path.fromCoin.Network.ToLower Then Info(T, "Wrong network in transaction details")
            If det.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) + If(path.fromCoin.CoinCode.ToLower = "eth" OrElse path.fromCoin.CoinCode.ToLower = "btc", det.GasUsed, 0) <> T.fromAmount Then Info(T, "Wrong amount in transaction details: " & (det.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
            If Not det.Status.HasValue OrElse det.Status = False Then Info(T, "Wrong status in transaction details: " & det.Status.ToString)
            Dim d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(det.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            If d Is Nothing Then Throw New Exception("Transaction not found in blockchain: " & det.txID)
            If Not String.IsNullOrEmpty(T.fromWalletBB) Then
                If d.From.EnsureHexPrefix.ToLower <> T.fromWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong from address in transaction: " & d.From)
                If d.To.EnsureHexPrefix.ToLower <> T.toWalletBB.EnsureHexPrefix.ToLower Then Info(T, "Wrong to address in transaction: " & d.To)
            Else
                If d.From.EnsureHexPrefix.ToLower <> T.fromAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong from address in transaction: " & d.From)
                If d.To.EnsureHexPrefix.ToLower <> T.toAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong to address in transaction: " & d.To)
            End If
            If d.coinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction: " & d.coinCode)
            If path.fromCoin.AmountToDecimal(d.amount) <> det.fromAmount Then Info(T, "Wrong amount in transaction: " & (path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
            If d.ConfirmStatus <> eTransactionStatus.Complete Then Info(T, "Wrong status in transaction: " & d.ConfirmStatus.ToString)
        ElseIf T.confirmStatus = eTransactionStatus.Cancelled Then
            Dim dList = T.Details.Where(Function(x) Not x.isGas).ToList
            'SameCoin means single transaction model. So any non-gas transaction details must be checked for execution
            For Each d As TransactionDetail In dList
                Dim det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(d.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                If det IsNot Nothing AndAlso det.ConfirmStatus <> 3 Then Info(T, "Non cancelled transaction found in transaction details: " & d.txID)
            Next
            If T.type <> eTransactionType.ServiceReplenish Then
                Await CheckRefundsOnCancelled(T, path, trList, appList, DS).ConfigureAwait(False)
            End If
        End If
    End Function

    Private Async Function CheckBBSameBaseCoin(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Await CheckBBExchangedOnReserve(T, path, trList, appList, DS).ConfigureAwait(False)
    End Function

    Private Async Function CheckInvestTransaction(T As Transaction, det As BlockchainDetail, DS As DataSet, coin As CryptoCoin, appList As List(Of CustomerApp)) As Task
        If DS.Tables("invest").Rows.Count <> 1 Then Info(T, "Wrong invest transactions count: " & DS.Tables("invest").Rows.Count)
        Dim row = DS.Tables("invest").Rows(0)
        Dim app = appList.FirstOrDefault(Function(x) x.bankID.ToLower = If(CInt(row("typeID")) = 1, T.toAddress.ToLower, T.fromAddress.ToLower))
        If app Is Nothing Then Info(T, "Invest wallet not found: " & T.toAddress)
        If String.IsNullOrEmpty(app.InvestAccountID) Then Info(T, "Invalid application type (not an invest): " & T.toAddress)
        If CInt(row("typeID")) = 1 Then 'deposit
            Dim depositAddress = Await GlobalStaffingService.InterestWalletHandler.GetDepositAddress(app, coin).ConfigureAwait(False)

            If det.From.IndexOf(","c) > -1 Then
                Dim alst = Split(det.From.ToLower, ",")
                If alst.Contains(T.fromAddress.ToLower) = False Then Info(T, "Wrong invest transaction from wallet : " & T.fromAddress)
            Else
                If det.From.ToLower <> T.fromAddress.ToLower Then Info(T, "Wrong invest transaction from wallet : " & T.fromAddress)
            End If
            If det.To.IndexOf(","c) > -1 Then
                Dim alst = Split(det.To.ToLower, ",")
                If alst.Contains(depositAddress.ToLower) = False Then Info(T, "Wrong invest transaction to wallet : " & depositAddress)
            Else
                If det.To.ToLower <> depositAddress.ToLower Then Info(T, "Wrong invest transaction to wallet : " & depositAddress)
            End If
            If det.btcOutputs IsNot Nothing Then
                Dim toOut = det.btcOutputs.FirstOrDefault(Function(x) x.Address.ToLower = depositAddress.ToLower)
                If (CDec(toOut.Amount) / CDec(Math.Pow(10, coin.Decimals))) <> T.fromAmount Then Info(T, "Wrong invest transaction amount : " & T.fromAmount.ToString)
            Else
                If (coin.AmountToDecimal(det.amount) / CDec(Math.Pow(10, coin.Decimals))) <> T.fromAmount Then Info(T, "Wrong invest transaction amount : " & T.fromAmount.ToString)
            End If
        Else ' withdraw
            If det.To.IndexOf(","c) > -1 Then
                Dim alst = Split(det.To.ToLower, ",")
                If alst.Contains(T.toAddress.ToLower) = False Then Info(T, "Wrong invest transaction to wallet : " & T.toAddress)
            Else
                If det.To.ToLower <> T.toAddress.ToLower Then Info(T, "Wrong invest transaction to wallet : " & T.toAddress)
            End If
            If det.btcOutputs IsNot Nothing Then
                Dim toOut = det.btcOutputs.FirstOrDefault(Function(x) x.Address.ToLower = T.toAddress.ToLower)
                If (CDec(toOut.Amount) / CDec(Math.Pow(10, coin.Decimals))) <> T.fromAmount Then Info(T, "Wrong invest transaction amount : " & T.fromAmount.ToString)
            Else
                If (coin.AmountToDecimal(det.amount) / CDec(Math.Pow(10, coin.Decimals))) <> CDec(row("withdrawAmount")) Then Info(T, "Wrong invest transaction amount : " & T.fromAmount.ToString)
            End If
        End If
    End Function

    Private Async Function CheckBBTransaction(App As CustomerApp, T As Transaction, det As BlockchainDetail, detBB As BlockchainDetail, coin As CryptoCoin, bbCoin As CryptoCoin, DS As DataSet) As Task
        Dim rtList = DS?.Tables("reserve").Select.Select(Function(x) New ReserveTransaction(x)).ToList
        Select Case T.confirmStatusBB
            Case eTransactionStatus.Pending, eTransactionStatus.Unknown
            Case eTransactionStatus.Processing
            Case eTransactionStatus.Complete
                If detBB Is Nothing Then Info(T, "BB transaction not found on blockchain")
                If detBB.txID.ToLower <> T.txIDBB.ToLower Then Info(T, "Wrong BB transaction details : " & T.txIDBB)
                If detBB.From.ToLower <> T.fromWalletBB.ToLower Then Info(T, "Wrong BB transaction from wallet : " & T.fromWalletBB)
                If detBB.To.ToLower <> T.toWalletBB.ToLower AndAlso detBB.To.ToLower <> bbWalletAddress.ToLower Then Info(T, "Wrong BB transaction to wallet : " & T.toWalletBB)
                If (CDec(detBB.amount) / CDec(Math.Pow(10, bbCoin.Decimals))) <> T.fromAmount Then Info(T, "Wrong BB transaction amount : " & T.fromAmount.ToString)
                If String.IsNullOrEmpty(T.toWalletBB) OrElse T.fromCoinCode <> T.toCoinCode Then
                    If rtList.Count < 1 Then Info(T, "BB transaction have no reserve transaction")
                    If rtList.Count > 1 Then Info(T, "BB transaction have too much reserve transactions")
                    Await CheckReserveTransaction(rtList(0), T, det, coin).ConfigureAwait(False)
                    If DS.Tables("book").Rows.Count <> 1 Then Info(T, "Wrong BB transaction burn actions")
                    Dim row As DataRow = DS.Tables("book").Rows(0)
                    If rtList(0).burnTaskID <> CInt(row("taskID")) Then Info(T, "Wrong BB transaction burn taskID : " & row("taskID").ToString & " / " & rtList(0).burnTaskID.ToString)
                    If CInt(row("opCode")) <> eBBOpCode.Burn Then Info(T, "Wrong BB transaction burn opCode : " & row("opCode").ToString)
                    If CDec(row("amount")) <> T.fromAmount Then Info(T, "Wrong BB transaction burn amount : " & row("amount").ToString)
                    If row("address").ToString.ToLower <> bbWalletAddress.ToLower Then Info(T, "Wrong BB transaction burn address : " & row("address").ToString)
                    If Not BBCoinProcessor.IsFinished(row) Then Info(T, "BB transaction burn task is not completed yet : " & row("taskID").ToString)
                    'Dim burnDet = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(burnResult.TxId, bbCoin, CryptoExtDataHelper.CreateExtData(Customer))
                    'If burnDet Is Nothing Then Info(T, "Burn transaction details not found : " & row("taskID").ToString & " / " & burnResult.TxId)
                    Dim burnDet = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(row("opTxId"), bbCoin, CryptoExtDataHelper.CreateExtData(Customer))
                    If burnDet Is Nothing Then Info(T, "Burn transaction details not found : " & row("taskID").ToString & " / " & row("opTxId"))
                    If burnDet.To.ToLower <> bbWalletAddress.ToLower Then Info(T, "Wrong BB burn address : " & burnDet.To)
                    If (CDec(burnDet.amount) / CDec(Math.Pow(10, bbCoin.Decimals))) <> T.fromAmount Then Info(T, "Wrong BB burn amount : " & (CDec(burnDet.amount) / CDec(Math.Pow(10, bbCoin.Decimals))).ToString)
                End If
            Case eTransactionStatus.Cancelled
        End Select
    End Function

    Private Async Function CheckReserveTransaction(RT As ReserveTransaction, T As Transaction, det As BlockchainDetail, coin As CryptoCoin) As Task
        If RT.confirmStatus <> eTransactionStatus.Complete AndAlso RT.confirmStatus <> eTransactionStatus.Cancelled Then Info(T, "Reserve transaction is not completed : " & RT.id)
        If RT.amount <> T.fromAmount Then Info(T, "Wrong reserve transaction db amount : " & RT.amount.ToString)
        If T.exchangeTicketID > 0 Then
            det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(RT.txID, coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
        End If
        If det IsNot Nothing Then
            If det.From.ToLower <> RT.fromWallet.ToLower Then Info(T, "Wrong reserve transaction from address: " & det.From)
            If coin.AmountToDecimal(det.amount) / CDec(Math.Pow(10, coin.Decimals)) <> RT.amount Then Info(T, "Wrong reserve transaction amount : " & RT.amount.ToString)
            If det.To.ToLower <> T.toAddress.ToLower Then
                Dim flag As Boolean = True
                If T.exchangeTicketID > 0 Then
                    Dim status = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(T.exchangeTicketID, True).ConfigureAwait(False)
                    If det.To.EnsureHexPrefix.ToLower = status.DepositAddress.EnsureHexPrefix.ToLower Then
                        flag = False
                    End If
                End If
                If flag Then Info(T, "Wrong reserve transaction address : " & det.To)
            Else
                If det.txID <> RT.txID Then Info(T, "Wrong reserve transaction txID : " & RT.txID)
            End If
            Dim dt = T.Details.FirstOrDefault(Function(x) x.txID.ToLower = RT.txID.ToLower)
            If dt Is Nothing Then Info(T, "Reserve transaction details not found: " & RT.txID)
            If dt.fromWallet.ToLower <> det.From.ToLower Then Info(T, "Reserve transaction details mismatch from address: " & dt.fromWallet)
            If dt.toWallet.ToLower <> det.To.ToLower Then Info(T, "Reserve transaction details mismatch to address: " & dt.fromWallet)
            If dt.fromAmount <> coin.AmountToDecimal(det.amount) Then Info(T, "Reserve transaction details mismatch amount: " & dt.fromAmount.ToString)
            If Not dt.Status Then Info(T, "Wrong reserve transaction details status: " & dt.Status.ToString)
            If dt.reserveID <> RT.id Then Info(T, "Reserve record id mismatch : " & dt.reserveID.ToString)
        End If
    End Function

    Public Sub Info(T As Transaction, message As String)
        Dim fr As New StackFrame(1, True)
        Logger.Info("Info id: " & T.id.ToString, message & " at " & IO.Path.GetFileName(fr.GetFileName()) & ":" & fr.GetFileLineNumber.ToString)
    End Sub
End Class
