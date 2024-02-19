Imports System.Data.SqlClient
Imports System.Net
Imports System.Web.Script.Serialization
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingService

<ObsoleteHandler("CommonRefundWalletHandler is calling instead")>
<WorkingPeriod(60)>
Public Class RefundWalletHandler
    Inherits HandlerBase

    Private Property Profiles As List(Of DestinationProfile)

    Friend Async Function Run2Async(DS As DataSet, DS2 As DataSet) As Task
        SubTask.Enter("Run2Async")
        Try

            Dim currentTransaction As Transaction = Nothing
            Dim lastException As Exception = Nothing
            If Not GasPriceHandler.GasPriceReady Then Return
            Try
                If StartDate > Now Then Return
                If String.IsNullOrEmpty(RefundWallet) Then Return

                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
                Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList

                Dim Rows = DS.Tables(0).Select("customerID=" & CustomerID.ToString() & " and confirmStatus=9", "id")
                If Rows.Length > 0 Then
                    Dim txList = Rows.Select(Function(x) New Transaction(CN, x))
                    For Each tx In txList
                        If Service1.isPaused(CustomerID) Then Return
                        currentTransaction = tx
                        If Await LockTransaction(currentTransaction).ConfigureAwait(False) Then
                            Try
                                Await RefundStep2BB(tx).ConfigureAwait(False)
                            Finally
                                ReleaseTransaction(currentTransaction).GetAwaiter.GetResult()
                            End Try
                        End If
                    Next
                End If

                Rows = DS.Tables(0).Select("customerID=" & CustomerID.ToString() & " and confirmStatus=4", "id")
                If Rows.Length > 0 Then
                    Dim txList = Rows.Select(Function(x) New Transaction(CN, x))
                    For Each tx In txList
                        If Service1.isPaused(CustomerID) Then Return
                        currentTransaction = tx
                        If Await LockTransaction(currentTransaction).ConfigureAwait(False) Then
                            Try
                                Await RefundStep2(tx).ConfigureAwait(False)
                            Finally
                                ReleaseTransaction(currentTransaction).GetAwaiter.GetResult()
                            End Try
                        End If
                    Next
                End If
                Rows = DS.Tables(0).Select("customerID=" & CustomerID.ToString() & " and confirmStatus=1", "id")
                If Rows.Length > 0 Then
                    Dim txList = Rows.Select(Function(x) New Transaction(CN, x))
                    For Each tx In txList
                        If Service1.isPaused(CustomerID) Then Return
                        currentTransaction = tx
                        If Await LockTransaction(currentTransaction).ConfigureAwait(False) Then
                            Try
                                Await RefundStep1(tx).ConfigureAwait(False)
                            Finally
                                ReleaseTransaction(currentTransaction).GetAwaiter.GetResult()
                            End Try
                        End If
                    Next
                End If

                Rows = DS2.Tables(0).Select("customerID=" & CustomerID.ToString(), "id")
                If Rows.Length > 0 Then

                    Dim txList = Rows.Select(Function(x) New Transaction(CN, x)).ToList
                    Dim lastBlockRead = (Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(Coins.Where(Function(x) x.isEthBlockchain).First).ConfigureAwait(False))
                    Dim trans = Await GlobalStaffingCrypto.Crypto.GetNewTransactionsAsync(RefundWallet, Coins.Where(Function(x) x.isEthBlockchain).ToList, StartDate.ToUniversalTime, RefundWalletLastBlock + 1).ConfigureAwait(False)
                    Dim trList = trans.Where(Function(x) CULng(x.BlockNumber) <= lastBlockRead).ToList
                    If trList IsNot Nothing AndAlso trList.Count > 0 Then
                        Dim pList As New List(Of SqlParameter)
                        Dim balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(RefundWallet, Coins.Where(Function(x) x.CoinCode.ToLower = CheckingWallet.CoinCode.ToLower AndAlso x.Network.ToLower = CheckingWallet.network.ToLower).First).ConfigureAwait(False))
                        For Each T In trList
                            If Service1.isPaused(CustomerID) Then Return
                            Dim refRepl = ReplenishmentHandler.GetReplenishment(Me.Customer.themeURL, T.Coin, eReplenishmentType.Refund)
                            Dim ethReplAddr = GlobalStaffingCrypto.Crypto.GetWalletAddress(refRepl.PrivateKey, T.Coin).ToLower

                            If T.From.ToLower = ethReplAddr AndAlso T.Coin.CoinCode.ToLower = "eth" Then Continue For
                            If balance < T.Amount Then
                                Logger.Log("RefundWalletHandler.RunAsync", New Exception("Not enough funds to issue refund. refund wallet:" & RefundWallet & " txID: " & T.TxID & " amount: " & T.Amount))
                                If balance = 0 Then
                                    Continue For
                                End If
                                T.Amount = balance
                            End If

                            Dim CoinAmount As Decimal = CDec(T.Amount) / CDec(Math.Pow(10, T.Coin.Decimals))
                            Dim tx = txList.FirstOrDefault(Function(x) (Not String.IsNullOrEmpty(x.txID) AndAlso x.txID = T.TxID) _
                                                       OrElse (String.IsNullOrEmpty(x.txID) _
                                                        AndAlso String.Equals(x.fromAddress, T.From, StringComparison.InvariantCultureIgnoreCase) _
                                                        AndAlso String.Equals(x.toAddress, T.To, StringComparison.InvariantCultureIgnoreCase) _
                                                        AndAlso x.fromAmount = CoinAmount _
                                                        AndAlso x.confirmStatus = eTransactionStatus.Unknown))
                            pList.Clear()
                            If tx IsNot Nothing Then
                                If tx.confirmStatus = eTransactionStatus.Unknown Then
                                    currentTransaction = tx
                                    tx.txID = T.TxID
                                    pList.Add(New SqlParameter("@id", tx.id))
                                    pList.Add(New SqlParameter("@txID", tx.txID))
                                    pList.Add(New SqlParameter("@customerID", CustomerID))
                                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending)) ' Got new transaction, next step is to start to refund to incomingAddress
                                    pList.Add(New SqlParameter("@confirmDate", Now))
                                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                                    balance -= T.Amount
                                    Dim reserve As Decimal = 0
                                    If T.Coin.CoinCode.ToLower = "eth" Then
                                        reserve = CoinAmount
                                    End If
                                End If
                            Else
                                Dim ticketID = Await GlobalStaffingCrypto.Crypto.FindTicketIDByTxID(T.TxID).ConfigureAwait(False)
                                Dim parentID As Integer = 0
                                Dim profileID As Integer = 0
                                If ticketID > 0 Then
                                    Dim dtFind = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@exchangeTicketID", ticketID)}).ConfigureAwait(False)
                                    If dtFind.Rows.Count > 0 Then
                                        parentID = dtFind.Rows(0)("id")
                                        profileID = dtFind.Rows(0)("destinationProfileID")
                                    End If
                                End If
                                Dim AmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.Coin.CoinCode, FiatCode, CoinAmount).ConfigureAwait(False)
                                pList.Add(New SqlParameter("@id", -1))
                                pList.Add(New SqlParameter("@customerID", CustomerID))
                                pList.Add(New SqlParameter("@fromWallet", T.From))
                                pList.Add(New SqlParameter("@toWallet", T.To))
                                pList.Add(New SqlParameter("@fromCoinCode", T.Coin.CoinCode))
                                pList.Add(New SqlParameter("@toCoinCode", T.Coin.CoinCode))
                                pList.Add(New SqlParameter("@fromAmount", CoinAmount))
                                pList.Add(New SqlParameter("@toAmount", CoinAmount))
                                pList.Add(New SqlParameter("@fromNetwork", T.Coin.Network))
                                pList.Add(New SqlParameter("@network", T.Coin.Network))
                                pList.Add(New SqlParameter("@fromAmountFiat", AmountFiat))
                                pList.Add(New SqlParameter("@toAmountFiat", AmountFiat))
                                pList.Add(New SqlParameter("@txID", T.TxID))
                                pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Refund))
                                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                                pList.Add(New SqlParameter("@confirmDate", Now))
                                pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                                If parentID > 0 Then pList.Add(New SqlParameter("@parentTransactionID", parentID))
                                If profileID > 0 Then pList.Add(New SqlParameter("@destinationProfileID", profileID))
                                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                Dim dtSave As DataTable = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                                balance -= T.Amount
                            End If
                        Next

                        LastBlock = CULng(trList.Max(Function(x) x.BlockNumber))
                        pList.Clear()
                        pList.Add(New SqlParameter("@id", CustomerID))
                        pList.Add(New SqlParameter("@blockchain", "ETH"))
                        pList.Add(New SqlParameter("@refundWalletlastBlock", CLng(LastBlock)))
                        Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pList.ToArray()).ConfigureAwait(False)

                        GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, IncomingAddress, "USDC")
                    Else
                        Dim pList As New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@id", CustomerID))
                        pList.Add(New SqlParameter("@blockchain", "ETH"))
                        pList.Add(New SqlParameter("@refundWalletlastBlock", CLng(lastBlockRead)))
                        Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pList.ToArray()).ConfigureAwait(False)
                    End If
                End If
            Catch ex As Exception
                If Not isDisposed Then
                    Logger.Log("RefundWalletHandler.RunAsync. CustomerID:" & CustomerID, ex)
                End If
                lastException = ex
            End Try
            If lastException IsNot Nothing AndAlso currentTransaction IsNot Nothing Then
                Try
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", currentTransaction.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@lastError", "Unexpected error: " & lastException.Message))
                    Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                Catch ex As Exception
                    If Not isDisposed Then
                        Logger.Log("RefundWalletHandler.RunAsync.ExceptionHandler. CustomerID:" & CustomerID, ex)
                    End If
                End Try
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try

            Dim currentTransaction As Transaction = Nothing
            Dim lastException As Exception = Nothing
            If Not GasPriceHandler.GasPriceReady Then Return
            Try
                If StartDate > Now Then Return
                If String.IsNullOrEmpty(RefundWallet) Then Return

                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
                Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList

                Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", 8), New SqlParameter("@status", 9)}).ConfigureAwait(False)
                DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
                Dim txList = DS.Tables(0).Select().Select(Function(x) New Transaction(CN, x))
                For Each tx In txList
                    If Service1.isPaused(CustomerID) Then Return
                    currentTransaction = tx
                    If Await LockTransaction(currentTransaction).ConfigureAwait(False) Then
                        Try
                            Await RefundStep2BB(tx).ConfigureAwait(False)
                        Finally
                            ReleaseTransaction(currentTransaction).GetAwaiter.GetResult()
                        End Try
                    End If
                Next

                DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", 8), New SqlParameter("@status", 4)}).ConfigureAwait(False)
                DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
                txList = DS.Tables(0).Select().Select(Function(x) New Transaction(CN, x))
                For Each tx In txList
                    If Service1.isPaused(CustomerID) Then Return
                    currentTransaction = tx
                    If Await LockTransaction(currentTransaction).ConfigureAwait(False) Then
                        Try
                            Await RefundStep2(tx).ConfigureAwait(False)
                        Finally
                            ReleaseTransaction(currentTransaction).GetAwaiter.GetResult()
                        End Try
                    End If
                Next

                DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", 8), New SqlParameter("@status", 1)}).ConfigureAwait(False)
                DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
                txList = DS.Tables(0).Select().Select(Function(x) New Transaction(CN, x))
                For Each tx In txList
                    If Service1.isPaused(CustomerID) Then Return
                    currentTransaction = tx
                    If Await LockTransaction(currentTransaction).ConfigureAwait(False) Then
                        Try
                            Await RefundStep1(tx).ConfigureAwait(False)
                        Finally
                            ReleaseTransaction(currentTransaction).GetAwaiter.GetResult()
                        End Try
                    End If
                Next


                DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", 8), New SqlParameter("@fromDt", Today.AddDays(-2))}).ConfigureAwait(False)
                DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))

                txList = DS.Tables(0).Select().Select(Function(x) New Transaction(CN, x)).ToList
                Dim lastBlockRead = (Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(Coins.Where(Function(x) x.isEthBlockchain).First).ConfigureAwait(False))
                Dim trans = Await GlobalStaffingCrypto.Crypto.GetNewTransactionsAsync(RefundWallet, Coins.Where(Function(x) x.isEthBlockchain).ToList, StartDate.ToUniversalTime, RefundWalletLastBlock + 1).ConfigureAwait(False)
                Dim trList = trans.Where(Function(x) CULng(x.BlockNumber) <= lastBlockRead).ToList
                If trList IsNot Nothing AndAlso trList.Count > 0 Then
                    Dim pList As New List(Of SqlParameter)
                    Dim balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(RefundWallet, Coins.Where(Function(x) x.CoinCode.ToLower = CheckingWallet.CoinCode.ToLower AndAlso x.Network.ToLower = CheckingWallet.network.ToLower).First).ConfigureAwait(False))
                    For Each T In trList
                        If Service1.isPaused(CustomerID) Then Return
                        Dim refRepl = ReplenishmentHandler.GetReplenishment(Me.Customer.themeURL, T.Coin, eReplenishmentType.Refund)
                        Dim ethReplAddr = GlobalStaffingCrypto.Crypto.GetWalletAddress(refRepl.PrivateKey, T.Coin).ToLower

                        If T.From.ToLower = ethReplAddr AndAlso T.Coin.CoinCode.ToLower = "eth" Then Continue For
                        If balance < T.Amount Then
                            Logger.Log("RefundWalletHandler.RunAsync", New Exception("Not enough funds to issue refund. refund wallet:" & RefundWallet & " txID: " & T.TxID & " amount: " & T.Amount))
                            If balance = 0 Then
                                Continue For
                            End If
                            T.Amount = balance
                        End If

                        Dim CoinAmount As Decimal = CDec(T.Amount) / CDec(Math.Pow(10, T.Coin.Decimals))
                        Dim tx = txList.FirstOrDefault(Function(x) (Not String.IsNullOrEmpty(x.txID) AndAlso x.txID = T.TxID) _
                                                       OrElse (String.IsNullOrEmpty(x.txID) _
                                                        AndAlso String.Equals(x.fromAddress, T.From, StringComparison.InvariantCultureIgnoreCase) _
                                                        AndAlso String.Equals(x.toAddress, T.To, StringComparison.InvariantCultureIgnoreCase) _
                                                        AndAlso x.fromAmount = CoinAmount _
                                                        AndAlso x.confirmStatus = eTransactionStatus.Unknown))
                        pList.Clear()
                        If tx IsNot Nothing Then
                            If tx.confirmStatus = eTransactionStatus.Unknown Then
                                currentTransaction = tx
                                tx.txID = T.TxID
                                pList.Add(New SqlParameter("@id", tx.id))
                                pList.Add(New SqlParameter("@txID", tx.txID))
                                pList.Add(New SqlParameter("@customerID", CustomerID))
                                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending)) ' Got new transaction, next step is to start to refund to incomingAddress
                                pList.Add(New SqlParameter("@confirmDate", Now))
                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                                balance -= T.Amount
                                Dim reserve As Decimal = 0
                                If T.Coin.CoinCode.ToLower = "eth" Then
                                    reserve = CoinAmount
                                End If
                            End If
                        Else
                            Dim ticketID = Await GlobalStaffingCrypto.Crypto.FindTicketIDByTxID(T.TxID).ConfigureAwait(False)
                            Dim parentID As Integer = 0
                            Dim profileID As Integer = 0
                            If ticketID > 0 Then
                                Dim dtFind = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@exchangeTicketID", ticketID)}).ConfigureAwait(False)
                                If dtFind.Rows.Count > 0 Then
                                    parentID = dtFind.Rows(0)("id")
                                    profileID = dtFind.Rows(0)("destinationProfileID")
                                End If
                            End If
                            Dim AmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.Coin.CoinCode, FiatCode, CoinAmount).ConfigureAwait(False)
                            pList.Add(New SqlParameter("@id", -1))
                            pList.Add(New SqlParameter("@customerID", CustomerID))
                            pList.Add(New SqlParameter("@fromWallet", T.From))
                            pList.Add(New SqlParameter("@toWallet", T.To))
                            pList.Add(New SqlParameter("@fromCoinCode", T.Coin.CoinCode))
                            pList.Add(New SqlParameter("@toCoinCode", T.Coin.CoinCode))
                            pList.Add(New SqlParameter("@fromAmount", CoinAmount))
                            pList.Add(New SqlParameter("@toAmount", CoinAmount))
                            pList.Add(New SqlParameter("@fromNetwork", T.Coin.Network))
                            pList.Add(New SqlParameter("@network", T.Coin.Network))
                            pList.Add(New SqlParameter("@fromAmountFiat", AmountFiat))
                            pList.Add(New SqlParameter("@toAmountFiat", AmountFiat))
                            pList.Add(New SqlParameter("@txID", T.TxID))
                            pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Refund))
                            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                            pList.Add(New SqlParameter("@confirmDate", Now))
                            pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                            If parentID > 0 Then pList.Add(New SqlParameter("@parentTransactionID", parentID))
                            If profileID > 0 Then pList.Add(New SqlParameter("@destinationProfileID", profileID))
                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                            Dim dtSave As DataTable = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                            balance -= T.Amount
                        End If
                    Next

                    LastBlock = CULng(trList.Max(Function(x) x.BlockNumber))
                    pList.Clear()
                    pList.Add(New SqlParameter("@id", CustomerID))
                    pList.Add(New SqlParameter("@blockchain", "ETH"))
                    pList.Add(New SqlParameter("@refundWalletlastBlock", CLng(LastBlock)))
                    Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pList.ToArray()).ConfigureAwait(False)

                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, IncomingAddress, "USDC")
                Else
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", CustomerID))
                    pList.Add(New SqlParameter("@blockchain", "ETH"))
                    pList.Add(New SqlParameter("@refundWalletlastBlock", CLng(lastBlockRead)))
                    Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pList.ToArray()).ConfigureAwait(False)
                End If

            Catch ex As Exception
                If Not isDisposed Then
                    Logger.Log("RefundWalletHandler.RunAsync. CustomerID:" & CustomerID, ex)
                End If
                lastException = ex
            End Try
            If lastException IsNot Nothing AndAlso currentTransaction IsNot Nothing Then
                Try
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", currentTransaction.id))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@lastError", "Unexpected error: " & lastException.Message))
                    Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                Catch ex As Exception
                    If Not isDisposed Then
                        Logger.Log("RefundWalletHandler.RunAsync.ExceptionHandler. CustomerID:" & CustomerID, ex)
                    End If
                End Try
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function RefundStep1(tx As Transaction) As Task
        SubTask.Enter("RefundStep1")
        Try

            Dim Coin = Coins.FindCoin(tx.fromCoinCode, tx.fromNetwork)
            If ReplenishmentHandler.IsReplenishmentAvailable(Me.Customer.themeURL, Coin) Then
                'If Not Coin.isBtcBlockchain AndAlso PendingTransactionHandler.IsEthReplenishmentAvailable Then
                Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Me.Customer.themeURL, tx, 0, 0, 0, PendingTransactionHandler.RefundReplenishment, RefundWallet, FiatCode, 0, Coin, "").ConfigureAwait(False)
                If String.IsNullOrEmpty(id) Then
                    Return
                End If
                'End If
            End If

            Dim te = Await PendingTransactionHandler.SendAsync(CN, tx, 0, 0, 0, RefundWallet, RefundWalletPrivateKey, Nothing, refundWalletPrivateKeyID, Nothing, IncomingAddress, Coin, tx.fromAmount * CDec(Math.Pow(10, Coin.Decimals)), Nothing, Nothing, False).ConfigureAwait(False)
            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on Refund Step 1 in SendAsync", te?.LastError)
            If Not String.IsNullOrEmpty(te.TxID) Then
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", tx.id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@refundTxID", te.TxID))
                pList.Add(New SqlParameter("@sendTxDate", Now))
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function RefundStep2(tx As Transaction) As Task
        SubTask.Enter("RefundStep2")
        Try
            Dim Coin = Coins.FindCoin(tx.toCoinCode, tx.Network)
            Dim txID = If(String.IsNullOrEmpty(tx.refundTxID), tx.txID, tx.refundTxID)
            Dim status As eTransactionStatus = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(Coin, txID), Nothing, Coin, 2).ConfigureAwait(False)
            If status <> eTransactionStatus.Processing Then
                If status = eTransactionStatus.Complete Then
                    Dim detail = tx.Details.LastOrDefault(Function(x) String.Compare(x.txID, txID, True) = 0)
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, If(status = eTransactionStatus.Cancelled, eTransactionStatus.Pending, eTransactionStatus.Complete), detail).ConfigureAwait(False)

                    'Dim repl = ReplenishmentHandler.GetReplenishment(Me.Customer.themeURL, Coin, eReplenishmentType.Refund)
                    'Await PendingTransactionHandler.SendGasToReserve(repl, RefundWallet, RefundWalletPrivateKey, Nothing, refundWalletPrivateKeyID, Nothing, Coin.CoinCode, CustomerID, CN).ConfigureAwait(False)
                    Dim newInvoice As New GlobalStaffing.Invoice() With {
                    .id = -1,
                    .items = New List(Of GlobalStaffing.InvoiceItem),
                    .discount = 0,
                    .exchangeFee = 0,
                    .networkFee = 0,
                    .tax = 0,
                    .shipping = 0,
                    .memo = ""}
                    newInvoice.items.Add(New GlobalStaffing.InvoiceItem() With {
                                     .ID = -1,
                                     .Item = "Refund USD to " + Coin.CoinCode,
                                     .Description = "",
                                     .Price = tx.fromAmountFiat,
                                     .Qty = 1})
                    Await newInvoice.SaveAsync(CN, CustomerID, 1, tx.id).ConfigureAwait(False)
                    newInvoice.id = -1
                    newInvoice.items(0).ID = -1
                    Await newInvoice.SaveAsync(CN, CustomerID, 2, tx.id).ConfigureAwait(False)
                    Dim P = Profiles.FirstOrDefault(Function(x) x.ID = tx.profileID)
                    If Not String.IsNullOrEmpty(P?.accountingCompanySale) Then
                        newInvoice.id = -1
                        newInvoice.items(0).ID = -1
                        Await newInvoice.SaveAsync(CN, CustomerID, 3, tx.id).ConfigureAwait(False)
                    End If
                End If
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", tx.id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", status))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@toWallet", tx.toAddress))
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function RefundStep2BB(tx As Transaction) As Task
        SubTask.Enter("RefundStep2")
        Try
            Dim Coin = Coins.FindCoin(tx.toCoinCode, tx.Network)
            Coin = Coins.FindCoin(Coin.bbCoinCode, "BB")
            Dim status As eTransactionStatus = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(New TransferEvent(Coin, tx.txIDBB), Nothing, Coin, 2).ConfigureAwait(False)
            If status <> eTransactionStatus.Processing Then
                If status = eTransactionStatus.Complete Then
                    Dim detail = tx.Details.LastOrDefault(Function(x) String.Compare(x.txID, tx.txIDBB, True) = 0)
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, If(status = eTransactionStatus.Cancelled, eTransactionStatus.Pending, eTransactionStatus.Complete), detail).ConfigureAwait(False)

                    Dim newInvoice As New GlobalStaffing.Invoice() With {
                    .id = -1,
                    .items = New List(Of GlobalStaffing.InvoiceItem),
                    .discount = 0,
                    .exchangeFee = 0,
                    .networkFee = 0,
                    .tax = 0,
                    .shipping = 0,
                    .memo = ""}
                    newInvoice.items.Add(New GlobalStaffing.InvoiceItem() With {
                                     .ID = -1,
                                     .Item = "Refund USD to " + Coin.CoinCode,
                                     .Description = "",
                                     .Price = tx.fromAmountFiat,
                                     .Qty = 1})
                    Await newInvoice.SaveAsync(CN, CustomerID, 1, tx.id).ConfigureAwait(False)
                    newInvoice.id = -1
                    newInvoice.items(0).ID = -1
                    Await newInvoice.SaveAsync(CN, CustomerID, 2, tx.id).ConfigureAwait(False)
                    Dim P = Profiles.FirstOrDefault(Function(x) x.ID = tx.profileID)
                    If Not String.IsNullOrEmpty(P?.accountingCompanySale) Then
                        newInvoice.id = -1
                        newInvoice.items(0).ID = -1
                        Await newInvoice.SaveAsync(CN, CustomerID, 3, tx.id).ConfigureAwait(False)
                    End If
                End If
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", tx.id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", status))
                pList.Add(New SqlParameter("@confirmStatusBB", status))
                pList.Add(New SqlParameter("@confirmDate", Now))
                'pList.Add(New SqlParameter("@toWallet", IncomingAddress))
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function
End Class
