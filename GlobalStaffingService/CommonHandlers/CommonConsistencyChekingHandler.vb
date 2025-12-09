Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.extListOfCryptoCoin
Imports Nethereum.Hex.HexConvertors.Extensions


<WorkingPeriod(300, 60)>
Public Class CommonConsistencyChekingHandler
    Inherits CommonHandlerBase

    Private Shadows Logger As New Logger With {.Prefix = "ConsistencyChecking", .CopyToTelegram = False}
    Dim runningTask As Task
    Dim LastCheck As Date = Date.MinValue

    Protected Overrides Async Function RunAsync() As Task
        If LastCheck.AddHours(1) > Now Then Return
        If runningTask Is Nothing OrElse runningTask.IsCanceled OrElse runningTask.IsCompleted OrElse runningTask.IsFaulted Then
            runningTask = Task.Run(Async Sub()
                                       Try
                                           LastCheck = Now
                                           Dim DS = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactionsForConsistencyCheck", New SqlClient.SqlParameter() {New SqlParameter("@fromDt", Today.AddDays(-1))}).ConfigureAwait(False)
                                           DS.Tables(0).TableName = "tx"
                                           DS.Tables(1).TableName = "reserve"
                                           DS.Tables(2).TableName = "inter"
                                           DS.Tables(3).TableName = "interProfile"
                                           DS.Tables(4).TableName = "invest"
                                           DS.Tables(5).TableName = "book"
                                           DS.Tables(6).TableName = "details"
                                           DS.Tables(7).TableName = "fees"
                                           DS.Tables(8).TableName = "feeDetails"
                                           DS.Tables(9).TableName = "spread"

                                           DS.Relations.Add(New DataRelation("Details", DS.Tables("tx").Columns("id"), DS.Tables("details").Columns("transactionID")))

                                           'Dim customerIDs = String.Join(",", DS.Tables(0).Select().Select(Function(x) x("customerID").ToString()))
                                           'If customerIDs.Length = 0 Then Return
                                           'Dim dsCust = Await LoadCustomers(customerIDs).ConfigureAwait(False)
                                           CommonHandlerBase.CachedCustomers = Await Biz.Services.ServiceFactory.GetCustomerService().GetAllAsync().ConfigureAwait(False)
                                           Dim trList = DS.Tables(0).Select().Select(Function(x) New Transaction(CN, x)).ToList()
                                           For Each T In trList
                                               Dim C = CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
                                               Await CheckTransaction(T, trList, C.Apps, DS, C).ConfigureAwait(False)
                                           Next
                                       Catch ex As Exception
                                           Logger.Log("CommonConsistencyChekingHandler.RunAsync", ex)
                                       End Try
                                   End Sub)
        End If
    End Function

    Private Async Function CheckTransaction(T As Transaction, trList As IEnumerable(Of Transaction), appList As List(Of CustomerApp), ds As DataSet, C As Customer) As Task
        Try
            If T.type = eTransactionType.Incoming Then
                Dim App = appList.FirstOrDefault(Function(x) x.bankID.EnsureHexPrefix.ToLower = T.toAddress.EnsureHexPrefix.ToLower AndAlso x.bankName = T.toCoinCode)
                If App Is Nothing Then
                    App = appList.FirstOrDefault(Function(x) x.bankID.EnsureHexPrefix.ToLower = T.toAddress.EnsureHexPrefix.ToLower)
                    If App Is Nothing Then
                        Throw New Exception($"Unable to locate the app with address: {T.toAddress} belonging to customer: {T.CustomerID} within the income transaction.")
                    Else
                        Throw New Exception($"Unable to locate the app with coin code: {T.toCoinCode} for the address: {T.toAddress} belonging to customer: {T.CustomerID} within the income transaction.")
                    End If
                End If
                Await CheckIncoming(T, App, ds).ConfigureAwait(False)
                Return
            End If
            If T.toAddress = "Burn" Then Return
            If T.confirmStatus = eTransactionStatus.Complete AndAlso T.fromAmount = 0 AndAlso T.toAmount = 0 Then Return
            If ds.Tables("inter").Select($"parentTransactionID={T.id}").Count > 1 Then Info(T, $"Transaction consists of several intermediate transactions")
            Dim path = Await HandlerBase.GetTransactionPath(T, C).ConfigureAwait(False)
            Select Case path.Path
                Case eTransactionPath.BBSameBaseCoin
                    Await CheckBBSameBaseCoin(T, path, trList, appList, ds).ConfigureAwait(False)
                Case eTransactionPath.SameCoin
                    Await CheckSameCoin(T, path, trList, appList, ds).ConfigureAwait(False)
                Case eTransactionPath.BBExchangedOnReserve
                    Await CheckBBExchangedOnReserve(T, path, trList, appList, ds).ConfigureAwait(False)
                Case eTransactionPath.ExchangedOnService
                    Await CheckExchangedOnService(T, path, trList, appList, ds).ConfigureAwait(False)
                Case eTransactionPath.Intermediate
                    Await CheckIntermediate(T, path, trList, appList, ds).ConfigureAwait(False)
                Case eTransactionPath.InvestingDeposit
                    Await CheckInvestingDeposit(T, path, trList, appList, ds).ConfigureAwait(False)
                Case eTransactionPath.InvestingWithdrawal
                    Await CheckInvestingWithdrawal(T, path, trList, appList, ds).ConfigureAwait(False)
                Case eTransactionPath.BBBurn
                    Await CheckBBBurn(T, path, trList, appList, ds).ConfigureAwait(False)
            End Select
        Catch ex As Exception
            Logger.Log($"CommonConsistencyChekingHandler.CheckTransaction id:{T.id}", ex)
        End Try
    End Function

    Private Async Function CheckIncoming(T As Transaction, A As CustomerApp, DS As DataSet) As Task
        Dim CoinList = Await GetCoinList().ConfigureAwait(False)
        Dim Customer = CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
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
                Dim Rows = DS.Tables("book").Select($"opCode=1 and parentTransactionID={T.id}")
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

    Private Async Function CheckBBSameBaseCoin(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Await CheckBBExchangedOnReserve(T, path, trList, appList, DS).ConfigureAwait(False)
    End Function

    Private Async Function CheckSameCoin(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim Customer = CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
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

    Private Async Function CheckBBExchangedOnReserve(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim Customer = CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
        If T.confirmStatus = eTransactionStatus.Complete Then
            ' BB lock transaction
            Dim detBB = T.Details.FirstOrDefault(Function(x) x.fromWallet.EnsureHexPrefix.ToLower = T.fromWalletBB.EnsureHexPrefix.ToLower AndAlso x.toWallet.EnsureHexPrefix.ToLower = HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower AndAlso x.Network = "BB" AndAlso x.fromCoinCode.ToLower = path.fromCoin.CoinCode.ToLower AndAlso (x.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals))) = T.fromAmount)
            If detBB Is Nothing Then Throw New Exception("BB lock transaction details not found")
            Dim d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(detBB.txID, path.fromCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            If d Is Nothing Then Throw New Exception("BB lock transaction not found in blockchain: " & detBB.txID)
            Dim burnTaskID = 0
            If String.IsNullOrEmpty(T.toWalletBB) OrElse Not path.isSameReservePool Then
                ' reserve transaction
                If DS.Tables("reserve").Select($"parentTransactionID={T.id}").Count <> 1 Then Throw New Exception("Wrong reserve transactions count: " & DS.Tables("reserve").Select($"parentTransactionID={T.id}").Count.ToString)
                Dim rt = DS.Tables("reserve").Select($"parentTransactionID={T.id}").FirstOrDefault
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
                Dim rows = DS.Tables("book").Select($"parentTransactionID={T.id} and opCode=1")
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
            Dim burnRows = DS.Tables("book").Select($"parentTransactionID={T.id} and opCode=2")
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
            If b("address").ToString.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in burn coin task: " & b("address").ToString)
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
            If burn.To.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong burning address: " & burn.To)
        ElseIf T.confirmStatus = eTransactionStatus.Cancelled Then
            Await CheckRefundsOnCancelled(T, path, trList, appList, DS).ConfigureAwait(False)
        End If
    End Function

    Private Async Function CheckExchangedOnService(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim Customer = CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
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
                            If detBB.toWallet.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in transaction details: " & detBB.toWallet)
                            If d.To.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in blockchain: " & d.To)
                            If detBB.fromCoinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction details: " & detBB.fromCoinCode)
                            If d.coinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction on blockchain: " & d.coinCode)
                            If detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> If({"eth", "btc"}.Contains(path.fromCoin.CoinCode.ToLower), T.fromAmount - detBB.GasUsed, T.fromAmount) Then Info(T, "Wrong amount in transaction details: " & (detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                            If CDec(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> If({"eth", "btc"}.Contains(path.fromCoin.CoinCode.ToLower), T.fromAmount - detBB.GasUsed, T.fromAmount) Then Info(T, "Wrong amount in transaction: " & (CDec(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                        End If
                    End If
                End If
                'reserve transaction
                If DS.Tables("reserve").Select($"parentTransactionID={T.id}").Count <> 1 Then Throw New Exception("Wrong reserve transactions count: " & DS.Tables("reserve").Select($"parentTransactionID={T.id}").Count.ToString)
                Dim rt = DS.Tables("reserve").Select($"parentTransactionID={T.id}").FirstOrDefault()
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
                        Dim interT = DS.Tables("inter").Select($"parentTransactionID={T.id}", "id desc").Take(1).Select(Function(x) New IntermediateTransaction(x)).First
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
                Dim burnRows = DS.Tables("book").Select($"parentTransactionID={T.id} and opCode=2")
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
                    If b("address").ToString.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in burn coin task: " & b("address").ToString)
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
                            If burn.To.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong burning address: " & burn.To)
                        End If
                    End If
                End If
            Else
                If T.fromAddress.StartsWith("accID:") Then
                    If Not String.IsNullOrEmpty(T.toWalletBB) Then
                        Dim rows = DS.Tables("book").Select($"parentTransactionID={T.id} and opCode=1")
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
                    Dim P = Customer.Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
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

    Private Async Function CheckIntermediate(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim Customer = CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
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

            If DS.Tables("inter").Select($"parentTransactionID={T.id}").Count <> 1 Then
                Info(T, "Wrong intermediate transaction count: " & DS.Tables("book").Select($"parentTransactionID={T.id}").Count.ToString)
            Else
                it = DS.Tables("inter").Select($"parentTransactionID={T.id}").FirstOrDefault
            End If
            'intermediate address
            Dim interT = DS.Tables("inter").Select($"parentTransactionID={T.id}", "id desc").Take(1).Select(Function(x) New IntermediateTransaction(x)).FirstOrDefault
            If interT IsNot Nothing AndAlso interT.TransactionType = IntermediateTransaction.eIntermediateTransactionType.DeFi Then
                iAddress = interT.intermediateWallet
            ElseIf interT IsNot Nothing Then
                If DS.Tables("interProfile").Select($"intermediateProfileID={interT.intermediateProfileID}").Count <> 1 Then Throw New Exception("Wrong intermediate profile count: " & DS.Tables("interProfile").Select($"intermediateProfileID={interT.intermediateProfileID}").Count.ToString)
                ip = DS.Tables("interProfile").Select($"intermediateProfileID={interT.intermediateProfileID}").FirstOrDefault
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
                            If detBB.toWallet.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in transaction details: " & detBB.toWallet)
                            If d.To.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in blockchain: " & d.To)
                            If detBB.fromCoinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction details: " & detBB.fromCoinCode)
                            If d.coinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction on blockchain: " & d.coinCode)
                            If detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> T.fromAmount Then Info(T, "Wrong amount in transaction details: " & (detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                            If CDec(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> T.fromAmount Then Info(T, "Wrong amount in transaction: " & (CDec(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                        End If
                    End If
                End If
                'reserve transaction

                If DS.Tables("reserve").Select($"parentTransactionID={T.id}").Count <> 1 Then Throw New Exception("Wrong reserve transactions count: " & DS.Tables("reserve").Select($"parentTransactionID={T.id}").Count.ToString)
                Dim rt = DS.Tables("reserve").Select($"parentTransactionID={T.id}").FirstOrDefault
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
                If DS.Tables("book").Select($"parentTransactionID={T.id}").Count < 1 Then
                    Info(T, "Wrong burn/mint task count: " & DS.Tables("book").Select($"parentTransactionID={T.id}").Count.ToString)
                Else
                    If Convert.IsDBNull(rt("burnTaskID")) Then
                        Info(T, "Burn task ID is empty in reserve transaction")
                    Else
                        Dim rows = DS.Tables("book").Select($"parentTransactionID={T.id} and opCode=2 and taskID={rt("burnTaskID")}")
                        If rows.Count <> 1 Then
                            Info(T, "Burn task not found in the book: " & rt("burnTaskID").ToString)
                        Else
                            Dim b = rows(0)
                            'If CInt(b("opCode")) <> 2 Then Info(T, "Wrong task opcode of burn task: " & b("opCode").ToString())
                            If b("coinCode").ToString.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong BB coin code in burn coin task: " & b("coinCode").ToString)
                            If b("address").ToString.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in burn coin task: " & b("address").ToString)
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
                                    If burn.To.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong burning address: " & burn.To)
                                End If
                            End If
                        End If
                    End If
                End If
            End If
            'intermediate transaction
            If DS.Tables("inter").Select($"parentTransactionID={T.id}").Count <> 1 Then
                Info(T, "Wrong intermediate transaction count: " & DS.Tables("inter").Select($"parentTransactionID={T.id}").Count.ToString)
            Else
                it = DS.Tables("inter").Select($"parentTransactionID={T.id}").FirstOrDefault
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
    Private Async Function CheckInvestingDeposit(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim Customer = CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
        Dim d As BlockchainDetail = Nothing
        If T.confirmStatus = eTransactionStatus.Complete Then
            'invest transaction
            If DS.Tables("invest").Select($"parentTransactionID={T.id}").Count <> 1 Then Throw New Exception("Wrong invest transaction count: " & DS.Tables("invest").Select($"parentTransactionID={T.id}").Count.ToString)
            Dim it = New InvestTransaction(DS.Tables("invest").Select($"parentTransactionID={T.id}").FirstOrDefault)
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
                            If detBB.toWallet.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in transaction details: " & detBB.toWallet)
                            If d.To.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong toWallet in blockchain: " & d.To)
                            If detBB.fromCoinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction details: " & detBB.fromCoinCode)
                            If d.coinCode.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong coin code in transaction on blockchain: " & d.coinCode)
                            If detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> T.fromAmount Then Info(T, "Wrong amount in transaction details: " & (detBB.fromAmount / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                            If path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals)) <> T.fromAmount Then Info(T, "Wrong amount in transaction: " & (path.fromCoin.AmountToDecimal(d.amount) / CDec(Math.Pow(10, path.fromCoin.Decimals))).ToString)
                        End If
                    End If
                End If
                'reserve transaction

                If DS.Tables("reserve").Select($"parentTransactionID={T.id}").Count <> 1 Then Throw New Exception("Wrong reserve transactions count: " & DS.Tables("reserve").Select($"parentTransactionID={T.id}").Count.ToString)
                Dim rt = DS.Tables("reserve").Select($"parentTransactionID={T.id}").FirstOrDefault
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
                If DS.Tables("book").Select($"parentTransactionID={T.id}").Count < 1 Then
                    Info(T, "Wrong burn/mint task count: " & DS.Tables("book").Select($"parentTransactionID={T.id}").Count.ToString)
                Else
                    If Convert.IsDBNull(rt("burnTaskID")) Then
                        Info(T, "Burn task ID is empty in reserve transaction")
                    Else
                        Dim rows = DS.Tables("book").Select($"parentTransactionID={T.id} and opCode=2 and taskID={rt("burnTaskID")}")
                        If rows.Count <> 1 Then
                            Info(T, "Burn task not found in the book: " & rt("burnTaskID").ToString)
                        Else
                            Dim b = rows(0)
                            'If CInt(b("opCode")) <> 2 Then Info(T, "Wrong task opcode of burn task: " & b("opCode").ToString())
                            If b("coinCode").ToString.ToLower <> path.fromCoin.CoinCode.ToLower Then Info(T, "Wrong BB coin code in burn coin task: " & b("coinCode").ToString)
                            If b("address").ToString.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong address in burn coin task: " & b("address").ToString)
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
                                    If burn.To.EnsureHexPrefix.ToLower <> HandlerBase.bbWalletAddress.EnsureHexPrefix.ToLower Then Info(T, "Wrong burning address: " & burn.To)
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

    Private Async Function CheckInvestingWithdrawal(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim Customer = CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
        Dim d As BlockchainDetail = Nothing
        If T.confirmStatus = eTransactionStatus.Complete Then
            'invest transaction
            If DS.Tables("invest").Select($"parentTransactionID={T.id}").Count <> 1 Then Throw New Exception("Wrong invest transaction count: " & DS.Tables("invest").Select($"parentTransactionID={T.id}").Count.ToString)
            Dim it = New InvestTransaction(DS.Tables("invest").Select($"parentTransactionID={T.id}").FirstOrDefault)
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
                If DS.Tables("book").Select($"parentTransactionID={T.id}").Count <> 1 Then
                    Info(T, "Wrong burn/mint task count: " & DS.Tables("book").Select($"parentTransactionID={T.id}").Count.ToString)
                Else
                    Dim rows = DS.Tables("book").Select($"parentTransactionID={T.id} and opCode=1")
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

    Private Async Function CheckBBBurn(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim Customer = CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
        Dim rows = DS.Tables("book").Select($"parentTransactionID={T.id} and opCode=2")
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

    Private Async Function CheckRefundsOnCancelled(T As Transaction, path As TransactionPath, trList As List(Of Transaction), appList As List(Of CustomerApp), DS As DataSet) As Task
        Dim Customer = CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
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

    Private Function CalculateAmountConsiderGas(amount As Decimal, path As TransactionPath, d As BlockchainDetail) As Decimal
        Return amount - If(path.fromCoin.isBtcBlockchain, d.gasUsedBtc, If(path.fromCoin.isEthBlockchain AndAlso path.fromCoin.CoinCode.ToLower = "eth", d.gasUsedEth, 0))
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

    Public Sub Info(T As Transaction, message As String)
        Dim fr As New StackFrame(1, True)
        Logger.Info("Info id: " & T.id.ToString, message & " at " & IO.Path.GetFileName(fr.GetFileName()) & ":" & fr.GetFileLineNumber.ToString)
    End Sub

End Class
