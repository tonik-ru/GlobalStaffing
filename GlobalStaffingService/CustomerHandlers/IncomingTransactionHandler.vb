Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Xml.Serialization
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Biz.Services.Accounting
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto

<WorkingPeriod(60)>
Public Class IncomingTransactionHandler
    Inherits HandlerBase

    Dim ars As AccountingRegisterService = ServiceFactory.GetAccountingRegisterService()
    Dim cs As CoinService = ServiceFactory.GetCoinService()
    Dim aps As AccountingPlanService = ServiceFactory.GetAccountingPlanService()

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try
            If StartDate > Now Then Return
            If Not GasPriceHandler.GasPriceReady Then Return
            Dim ds As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spAllowIncomingTransactions", New SqlParameter() {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            Dim skipWallets As New HashSet(Of String)
            If ds.Tables(0).Rows(0)("flag") = "0" Then
                skipWallets.UnionWith(ds.Tables(1).Rows.Cast(Of DataRow).Select(Function(x) x("toWallet").ToString.ToLower))
            End If

            '*******************************************
            '* Get new transactions from ETH blockchain
            '*******************************************

            Dim sameBlockchainCoins = Coins.Where(Function(x) x.isEthBlockchain).ToList()
            Dim startBlock = LastBlock + 1

            Dim lastBlockRead = (Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(sameBlockchainCoins.FirstOrDefault).ConfigureAwait(False)) - 6
            'we dont need last 6 blocks. they may change! in other words: we need 6 confirmations (~1,5 minutes)
            Dim blockNum = Await LookupNewIncomingTransactions(sameBlockchainCoins, startBlock, lastBlockRead, skipWallets).ConfigureAwait(False)

            '*******************************************
            '* Get new transactions from BTC blockchain
            '*******************************************

            sameBlockchainCoins = Coins.Where(Function(x) x.isBtcBlockchain).ToList()
            If sameBlockchainCoins.Count > 0 Then

                startBlock = LastBlockBTC + 1
                lastBlockRead = (Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(sameBlockchainCoins.FirstOrDefault).ConfigureAwait(False))
                blockNum = Await LookupNewIncomingTransactions(sameBlockchainCoins, Math.Max(1, startBlock - 12), lastBlockRead, skipWallets).ConfigureAwait(False)
            End If

            '*******************************************
            '* Get new transactions from BB blockchain
            '*******************************************

            sameBlockchainCoins = Coins.Where(Function(x) x.isbbEthBlockchain).ToList()
            If sameBlockchainCoins.Count > 0 Then
                startBlock = LastBlockBB + 1

                lastBlockRead = (Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(sameBlockchainCoins.FirstOrDefault).ConfigureAwait(False))
                blockNum = Await LookupNewIncomingTransactions(sameBlockchainCoins, startBlock, lastBlockRead, skipWallets).ConfigureAwait(False)
            End If

        Catch ex As TaskNotReadyException
            Logger.Info("IncomingTransactionHandler.RunAsync - customer ID:" & CustomerID, $"MintTransaction not found: {ex.TxId}")
        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler.RunAsync - customer ID:" & CustomerID, ex)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function LookupNewIncomingTransactions(sameBlockchainCoins As List(Of CryptoCoin), startBlock As Decimal, lastBlockRead As ULong, skipWallets As HashSet(Of String)) As Task(Of ULong)
        If startBlock > lastBlockRead Then Return 0
        Dim endblock As ULong = 0
        Dim coin As CryptoCoin = sameBlockchainCoins.FirstOrDefault()
        Dim bbCoin As CryptoCoin = Nothing
        If coin.isbbEthBlockchain Then
            bbCoin = coin
            coin = Coins.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = bbCoin.CoinCode.ToLower)
        End If
        Dim SelectedWallets As IEnumerable(Of CustomerAccount)
        If bbCoin Is Nothing Then
            SelectedWallets = Wallets.Where(Function(x) sameBlockchainCoins.Exists(Function(y) y.CoinCode.ToLower = x.CoinCode.ToLower AndAlso y.Network.ToLower = x.network.ToLower))
        Else
            SelectedWallets = Wallets.Where(Function(x) sameBlockchainCoins.Exists(Function(y) y.CoinCode.ToLower = x.bbCoinCode.ToLower))
        End If
        Dim groupIDs = New HashSet(Of Integer)(SelectedWallets.Select(Function(y) y.appGroupID))
        Dim AddressList = Apps.Where(Function(x) groupIDs.Contains(x.groupID) AndAlso skipWallets.Contains(x.bankID.ToLower) = False).Select(Function(z) If(bbCoin IsNot Nothing, z.bbWallet, z.bankID)).ToList
        Dim ForwardWalletApps = Apps.Where(Function(x) x.forwardToGroupID > 0 AndAlso groupIDs.Contains(x.groupID) AndAlso skipWallets.Contains(x.bankID.ToLower) = False)

        If Customer.InvoiceForwardWallets IsNot Nothing Then
            AddressList.AddRange(Customer.InvoiceForwardWallets.Select(Function(x) x.walletAddress).ToList)
        End If

        If AddressList.Count = 0 Then Return 0
        Dim ethReplAddr As String = Nothing
        Dim refAddr As String = Nothing

        While endblock < lastBlockRead AndAlso Not ExitRequested AndAlso AddressList.Count > 0

            If lastBlockRead - startBlock > 999 And coin.CoinCode <> "BTC" Then
                endblock = startBlock + 999
            Else
                endblock = lastBlockRead
            End If
            Dim trans As List(Of TransferEvent) = Nothing
            Try
                trans = Await GlobalStaffingCrypto.Crypto.GetAllTransactionsAsync(AddressList, sameBlockchainCoins, StartDate.ToUniversalTime, startBlock, endblock, getOutgoing:=False).ConfigureAwait(False)
            Catch ex As GlobalStaffingCrypto.NodeNotReadyException
                Return 0
            End Try

            For Each T In trans.Where(Function(x) x.To.ToLower = IncomingAddress.ToLower AndAlso x.From.ToLower <> IncomingAddress.ToLower AndAlso x.Coin.CoinCode.ToLower = "eth")
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@from", IncomingAddress))
                pList.Add(New SqlParameter("@fromDt", T.BlockDate.AddDays(-2)))
                Dim dtRes = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spFindOutgoingTransaction", pList.ToArray()).ConfigureAwait(False)
                If dtRes.Rows.Count > 0 AndAlso CInt(dtRes.Rows(0)("alert")) = 1 Then
                    Await Logger.SendEmailNotificationAsync(Nothing, "ALERT! Unlogged Gas replenisment discovered. CustomerID: " & CustomerID.ToString() & " WalletAddress: " & IncomingAddress & " txID: " & T.TxID).ConfigureAwait(False)
                    EmergencyBackup()
                End If
            Next
            For Each T In trans.Where(Function(x) x.From.ToLower = IncomingAddress.ToLower AndAlso x.From.ToLower <> x.To.ToLower)
                Dim pList As New List(Of SqlParameter)
                Dim amount = CDec(T.Amount) / CDec(Math.Pow(10, T.Coin.Decimals))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@txID", T.TxID))
                pList.Add(New SqlParameter("@from", T.From))
                pList.Add(New SqlParameter("@to", T.To))
                pList.Add(New SqlParameter("@coinCode", T.Coin.CoinCode))
                pList.Add(New SqlParameter("@amount", amount))
                pList.Add(New SqlParameter("@fromDt", T.BlockDate.AddDays(-2)))
                Dim dtRes = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spFindOutgoingTransaction", pList.ToArray()).ConfigureAwait(False)
                If dtRes.Rows.Count > 0 AndAlso CInt(dtRes.Rows(0)("alert")) = 1 Then
                    'GlobalStaffing.SessionBasket.SystemState = GlobalStaffing.Customer.eActiveStatus.Locked
                    Await Logger.SendEmailNotificationAsync(Nothing, "ALERT! Unlogged transaction discovered. CustomerID: " & CustomerID.ToString() & " WalletAddress: " & IncomingAddress & " txID: " & T.TxID).ConfigureAwait(False)
                    EmergencyBackup()
                End If
            Next

            Dim trList = trans.Where(Function(x) CULng(x.BlockNumber) <= lastBlockRead).ToList ' filter out transactions which mined after lastblockread
            Dim refreshsubject As New HashSet(Of GlobalStaffing.CustomerAccount)

            If trList IsNot Nothing AndAlso trList.Count > 0 Then
                'Dim list = trList.Where(Function(x) x.From.ToLower <> IncomingAddress.ToLower).ToList
                For Each T In trList
                    If ethReplAddr Is Nothing AndAlso (Not String.IsNullOrEmpty(PendingTransactionHandler.EthReplenishment.PrivateKey)) Then
                        ethReplAddr = GlobalStaffingCrypto.Crypto.GetWalletAddress(PendingTransactionHandler.EthReplenishment.PrivateKey, ReplenishmentHandler.ethcoin).ToLower
                    End If
                    If refAddr Is Nothing AndAlso (Not String.IsNullOrEmpty(RefundWalletPrivateKey)) Then
                        refAddr = GlobalStaffingCrypto.Crypto.GetWalletAddress(RefundWalletPrivateKey, ReplenishmentHandler.ethcoin).ToLower
                    End If

                    Dim pList As New List(Of SqlParameter)
                    If Service1.isPaused(CustomerID) Then Return Nothing
                    If T.Amount = 0 Then
                        Continue For
                    ElseIf T.From.ToLower = T.To.ToLower Then
                        Continue For
                    End If

                    If T.From.ToLower = ethReplAddr AndAlso T.Coin.CoinCode.ToLower = "eth" Then Continue For

                    Dim taskID As Integer = 0

                    Dim CoinAmount As Decimal = CDec(T.Amount) / CDec(Math.Pow(10, T.Coin.Decimals))
                    Dim eCoin As CryptoCoin = T.Coin
                    If bbCoin IsNot Nothing Then
                        eCoin = Coins.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.Coin.CoinCode.ToLower)
                    End If

                    Dim fromAmountFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.Coin.CoinCode, FiatCode, CoinAmount).ConfigureAwait(False)

                    Dim isValidTE = Await IsValidTransferEvent(T, refAddr)
                    Await ProcessIncomingTxForNft(T, CoinAmount)

                    If Not isValidTE Then Continue For


                    'Dim InvoiceForward = Customer.InvoiceForwardWallets.FirstOrDefault(Function(x) x.walletAddress.ToLower = T.To.ToLower)
                    'Dim SourceInvoiceForward = Customer.InvoiceForwardWallets.FirstOrDefault(Function(x) x.walletAddress.ToLower = T.From.ToLower)

                    pList.Clear()
                    pList.Add(New SqlParameter("@id", -1))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@coinCode", If(bbCoin IsNot Nothing, eCoin.CoinCode, T.Coin.CoinCode)))
                    pList.Add(New SqlParameter("@network", If(bbCoin IsNot Nothing, eCoin.Network, T.Coin.Network)))
                    If bbCoin IsNot Nothing Then
                        If T.From <> "0x0000000000000000000000000000000000000000" Then
                            pList.Add(New SqlParameter("@fromWalletBB", T.From))
                        End If
                        pList.Add(New SqlParameter("@toWalletBB", T.To))
                        pList.Add(New SqlParameter("@txIDBB", T.TxID))
                        pList.Add(New SqlParameter("@confirmStatusBB", eTransactionStatus.Complete))
                    Else
                        If eCoin.isBtcBlockchain AndAlso T.From.Contains(","c) Then
                            pList.Add(New SqlParameter("@fromWallet", "Multiple addresses"))
                        Else
                            pList.Add(New SqlParameter("@fromWallet", T.From))
                        End If
                        pList.Add(New SqlParameter("@txID", T.TxID))
                        pList.Add(New SqlParameter("@toWallet", T.To))
                    End If
                    pList.Add(New SqlParameter("@amount", CoinAmount))
                    pList.Add(New SqlParameter("@amountFiat", fromAmountFiat))
                    'pList.Add(New SqlParameter("@type", 1))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                    pList.Add(New SqlParameter("@createDate", T.BlockDate))
                    pList.Add(New SqlParameter("@confirmDate", Now)) 'TODO get latest block date (ask Nick)
                    'pList.Add(New SqlParameter("@createBy", 0))
                    'pList.Add(New SqlParameter("@notes", -1))
                    Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spInsertIncomingTransaction", pList.ToArray()).ConfigureAwait(False)
                    Dim dt As DataTable = DS.Tables(0)
                    Dim newID = GlobalStaffing.Common.ConvertInteger(dt.Rows(0)("id"))
                    Dim oldID = GlobalStaffing.Common.ConvertInteger(dt.Rows(0)("oldID"))
                    Dim bbRow = 0
                    Dim bbCoinCode As String = Nothing

                    'If oldID = newID OrElse newID = 0 Then
                    '    Logger.Log("Incoming", "customerID: " & CustomerID & " / txID:" & T.TxID & " / newID:" & newID & " incoming transaction skipped - " & DB.ConvertToString("spInsertIncomingTransaction", pList.ToArray()))
                    'End If

                    'bb mint
                    Dim toWallet = Wallets.FirstOrDefault(Function(x) If(bbCoin IsNot Nothing, x.bbAddress.ToLower, x.address.ToLower) = T.To.ToLower AndAlso If(bbCoin IsNot Nothing, x.bbCoinCode, x.CoinCode).ToLower = T.Coin.CoinCode.ToLower)
                    If oldID = -1 AndAlso Not String.IsNullOrEmpty(toWallet?.bbAddress) AndAlso bbCoin Is Nothing Then
                        Dim cc As CryptoCoin = Coins.FindCoin(T.Coin.CoinCode, T.Coin.Network)
                        Dim bbC As CryptoCoin = Coins.FindCoin(cc.bbCoinCode, "BB")
                        bbCoinCode = bbC.CoinCode
                        taskID = Await GlobalStaffingCrypto.Crypto.MintCoin(bbC, toWallet.bbAddress, CoinAmount, T.TxID).ConfigureAwait(False)
                        pList.Clear()
                        pList.Add(New SqlParameter("@id", -1L))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@opCode", 1)) 'eBBOpCode.Mint
                        pList.Add(New SqlParameter("@coinCode", bbC.CoinCode))
                        pList.Add(New SqlParameter("@address", toWallet.bbAddress))
                        pList.Add(New SqlParameter("@amount", CoinAmount))
                        pList.Add(New SqlParameter("@taskID", taskID))
                        pList.Add(New SqlParameter("@txID", T.TxID))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing)) 'eTransactionStatus.Processing
                        pList.Add(New SqlParameter("@parentTransactionID", newID))

                        Dim DTmint = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray).ConfigureAwait(False)
                        bbRow = CInt(DTmint(0)("id"))
                    End If

                    If toWallet IsNot Nothing AndAlso toWallet.App IsNot Nothing AndAlso (toWallet.App.lockedType = eAppLockType.NftStorage OrElse toWallet.App.lockedType = eAppLockType.SubApp) Then
                        Throw New Exception("need testing")
                        Await ProcessNFTFees(newID, T.TxID, toWallet, CoinAmount, fromAmountFiat).ConfigureAwait(False)
                    End If

                    If oldID = -1 Then
                        Dim forwardWalletApp = ForwardWalletApps.FirstOrDefault(Function(x) x.bankID.ToLower = T.To.ToLower)
                        If forwardWalletApp IsNot Nothing Then
                            Dim toWalletApp = Apps.FirstOrDefault(Function(x) x.groupID = forwardWalletApp.forwardToGroupID)
                            dt = (Await SessionBasket.ProfilesForCustomerAsync(CustomerID)).Tables(0)
                            Dim rows As DataRow() = dt.Select("incomingTransfer = 1 and locked = 1")
                            Dim Profile = New DestinationProfile(rows(0))

                            Dim params As New List(Of SqlParameter)
                            params.Add(New SqlParameter("@id", -1))
                            params.Add(New SqlParameter("@customerID", Customer.ID))
                            params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Transfer))
                            params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                            params.Add(New SqlParameter("@parentTransactionID", newID))
                            params.Add(New SqlParameter("@fromWallet", T.To.ToLower))
                            If String.IsNullOrEmpty(forwardWalletApp.bbWallet) = False Then
                                params.Add(New SqlParameter("@fromWalletBB", forwardWalletApp.bbWallet))
                            End If
                            params.Add(New SqlParameter("@toWallet", toWalletApp.bankID))
                            If String.IsNullOrEmpty(toWalletApp.bbWallet) = False Then
                                params.Add(New SqlParameter("@toWalletBB", toWalletApp.bbWallet))
                            End If
                            params.Add(New SqlParameter("@fromCoinCode", T.Coin.CoinCode))
                            params.Add(New SqlParameter("@toCoinCode", toWalletApp.bankName))
                            params.Add(New SqlParameter("@fromAmountFiat", fromAmountFiat))
                            params.Add(New SqlParameter("@fromAmount", CoinAmount))
                            params.Add(New SqlParameter("@toAmountFiat", fromAmountFiat))
                            params.Add(New SqlParameter("@toAmount", CoinAmount))
                            params.Add(New SqlParameter("@fromAmountFixed", 1))
                            params.Add(New SqlParameter("@fromNetwork", T.Coin.Network))
                            params.Add(New SqlParameter("@network", toWalletApp.Network))

                            params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                            params.Add(New SqlParameter("@confirmDate", Now))
                            params.Add(New SqlParameter("@createBy", DBNull.Value))
                            params.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Immediate))

                            dt = DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
                            Dim transactionID As Integer = dt.Rows(0).Item("id")
                        End If
                    End If
                    'If InvoiceForward IsNot Nothing AndAlso oldID = -1 Then
                    '    dt = (Await SessionBasket.ProfilesForCustomerAsync(CustomerID)).Tables(0)
                    '    Dim rows As DataRow() = dt.Select("incomingTransfer = 1 and locked = 1")
                    '    Dim Profile = New DestinationProfile(rows(0))

                    '    Dim params As New List(Of SqlParameter)
                    '    params.Add(New SqlParameter("@id", -1))
                    '    params.Add(New SqlParameter("@customerID", Customer.ID))
                    '    params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.ForwardIncoming))
                    '    params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                    '    params.Add(New SqlParameter("@parentTransactionID", newID))
                    '    params.Add(New SqlParameter("@fromWallet", T.To.ToLower))
                    '    params.Add(New SqlParameter("@toWallet", InvoiceForward.toWallet))

                    '    params.Add(New SqlParameter("@fromCoinCode", T.Coin.CoinCode))
                    '    params.Add(New SqlParameter("@toCoinCode", InvoiceForward.toCoinCode))
                    '    params.Add(New SqlParameter("@fromAmountFiat", fromAmountFiat))
                    '    params.Add(New SqlParameter("@fromAmount", CoinAmount))
                    '    params.Add(New SqlParameter("@toAmountFiat", fromAmountFiat))
                    '    params.Add(New SqlParameter("@toAmount", CoinAmount))
                    '    params.Add(New SqlParameter("@fromAmountFixed", 1))
                    '    params.Add(New SqlParameter("@network", InvoiceForward.toNetwork))

                    '    params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                    '    params.Add(New SqlParameter("@confirmDate", Now))
                    '    params.Add(New SqlParameter("@createBy", DBNull.Value))
                    '    params.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Auto))
                    '    params.Add(New SqlParameter("@externalPrivateInvoiceID", InvoiceForward.invoiceID))

                    '    dt = DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
                    '    Dim transactionID As Integer = dt.Rows(0).Item("id")
                    'End If

                    If toWallet Is Nothing Then Continue For

                    Await Accounting(newID, fromAmountFiat, T.Coin.CoinCode, bbCoinCode, CoinAmount, toWallet, bbRow).ConfigureAwait(False)

                    If refreshsubject.Contains(toWallet) = False Then
                        refreshsubject.Add(toWallet)
                    End If

                    If T.To.ToLower = IncomingAddress.ToLower AndAlso Not dt.Rows(0).IsNull("id") Then
                        'If Not T.Coin.isbbEthBlockchain Then
                        If oldID = -1 Then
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
                                    .Item = "Deposit USD to " + T.Coin.CoinCode,
                                    .Description = "",
                                    .Price = fromAmountFiat,
                                    .Qty = 1})

                            Await newInvoice.SaveAsync(CN, CustomerID, 1, newID).ConfigureAwait(False)
                            newInvoice.id = -1
                            newInvoice.items(0).ID = -1
                            Await newInvoice.SaveAsync(CN, CustomerID, 2, newID).ConfigureAwait(False)


                        End If
                        pList.Clear()
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@type", -1))
                        pList.Add(New SqlParameter("@parentTransactionID", newID))
                        dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", pList.ToArray()).ConfigureAwait(False)


                        If bbCoin IsNot Nothing Then
                            T.Coin = eCoin
                        End If
                        If ServiceFee > 0 AndAlso dt.Select("type=2").Length = 0 Then
                            Await CreateServiceFeeTransactionAsync(T, newID).ConfigureAwait(False)
                        End If
                        If TaxFee > 0 AndAlso dt.Select("type=3").Length = 0 Then
                            Await CreateTaxFeeTransactionAsync(T, newID).ConfigureAwait(False)
                        End If
                        'End If

                        If DS.Tables.Count > 1 Then  'notifications needed
                            Dim themeURL As String = DS.Tables(1).Rows(0)("url").ToString()
                            Dim Sender As String = DS.Tables(1).Rows(0)("incomename").ToString
                            If Sender = "" Then Sender = "Unknown"
                            Try
                                GlobalStaffing.Notifications.SendIncomeNotification(themeURL, CustomerID, Sender, FormatCurrency(fromAmountFiat))
                            Catch ex As Exception
                                Logger.Log("IncomingTransactionHandler.runAsync SendIncomeNotification customerID: " & CustomerID, ex)
                            End Try
                        End If
                    End If

                Next
                If trans.Count > 0 Then
                    refreshsubject.ToList.ForEach(Sub(x) GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, x.address, x.CoinCode))
                End If

                'startBlock = CULng(trans.Max(Function(x) x.BlockNumber))
            Else
                'Return 0
            End If

            If skipWallets.Count = 0 Then
                Dim pLst As New List(Of SqlParameter)
                pLst.Add(New SqlParameter("@id", CustomerID))
                pLst.Add(New SqlParameter("@storageLastBlock", CLng(endblock)))
                If sameBlockchainCoins(0).isEthBlockchain Then
                    pLst.Add(New SqlParameter("@blockchain", "ETH"))
                ElseIf sameBlockchainCoins(0).isbbEthBlockchain Then
                    pLst.Add(New SqlParameter("@blockchain", "BBETH"))
                ElseIf sameBlockchainCoins(0).isBtcBlockchain Then
                    pLst.Add(New SqlParameter("@blockchain", "BTC"))
                End If
                Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pLst.ToArray()).ConfigureAwait(False)
            End If
            startBlock = endblock + 1
        End While
        Return endblock
    End Function

    Private Async Function ProcessNFTFees(parentTransactionID As Integer, txID As String, fromWallet As CustomerAccount, amountCoin As Decimal, amountFiat As Decimal) As Task
        If fromWallet Is Nothing Then
            Return
        End If

        Dim Profile As DestinationProfile = Nothing
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@txID", txID))
        Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetNFTFees", pList.ToArray).ConfigureAwait(False)

        If DS.Tables(0).Rows(0)("success") = 1 Then

            DS.Tables(1).TableName = "existing"
            DS.Tables(2).TableName = "nft"
            DS.Tables(3).TableName = "activeUnits"

            Dim serviceFee As Decimal = Val(DS.Tables("nft")(0)("serviceFee"))
            If serviceFee > 0 Then
                If DS.Tables("existing").Select("notes='service'").Count = 0 Then
                    Dim R As DataRow = DS.Tables("nft").Rows(0)
                    Dim coin = Coins.FindCoin(fromWallet.CoinCode, fromWallet.network)

                    Dim feeAmount As Decimal = Math.Round(amountCoin * serviceFee / 100, coin.Decimals)
                    Dim feeAmountFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromWallet.CoinCode, FiatCode, feeAmount).ConfigureAwait(False)

                    Profile = Await GetProfileAsync("Service Fee", fromWallet.CoinCode, fromWallet.network).ConfigureAwait(False)

                    pList.Clear()
                    pList.Add(New SqlParameter("@id", -1))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@fromWallet", fromWallet.address))
                    pList.Add(New SqlParameter("@toWallet", R("serviceWallet")))
                    pList.Add(New SqlParameter("@fromCoinCode", fromWallet.CoinCode))
                    pList.Add(New SqlParameter("@toCoinCode", R("serviceCoinCode")))
                    pList.Add(New SqlParameter("@fromAmount", feeAmount))
                    pList.Add(New SqlParameter("@toAmount", feeAmount))
                    pList.Add(New SqlParameter("@fromAmountFiat", feeAmountFiat))
                    pList.Add(New SqlParameter("@toAmountFiat", feeAmountFiat))
                    pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.VendorForced))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    pList.Add(New SqlParameter("@parentTransactionID", parentTransactionID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Urgent))
                    pList.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                    pList.Add(New SqlParameter("@notes", "service"))
                    pList.Add(New SqlParameter("@fromNetwork", fromWallet.network))
                    pList.Add(New SqlParameter("@network", R("serviceNetwork")))
                    If Not String.IsNullOrEmpty(fromWallet.bbAddress) Then
                        pList.Add(New SqlParameter("@fromWalletBB", fromWallet.bbAddress))
                    End If
                    If Not String.IsNullOrEmpty(R("serviceWalletBB").ToString) Then
                        pList.Add(New SqlParameter("@toWalletBB", R("serviceWalletBB")))
                    End If
                    Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
                    Dim transactionID As Integer = dt.Rows(0)("id")

                    Dim PrivateInvoice = New GlobalStaffing.Invoice With {.items = New List(Of GlobalStaffing.InvoiceItem)}
                    PrivateInvoice.addressID = Profile.addressID
                    Dim newItem As New GlobalStaffing.InvoiceItem
                    newItem.Item = "nft service fee"
                    newItem.Price = feeAmountFiat
                    newItem.Qty = 1
                    newItem.Description = ""
                    PrivateInvoice.items.Add(newItem)
                    PrivateInvoice.Save(CN, 1, transactionID, CustomerID)
                End If
            End If


            If Val(DS.Tables("nft")(0)("vendorAppID")) > 0 Then
                If DS.Tables("existing").Select("notes='vendor'").Count = 0 AndAlso DS.Tables("nft")(0)("vendorFees").ToString <> "" Then

                    Dim serializer As New XmlSerializer(GetType(List(Of NFTFeeDetail)))
                    Dim temp = New IO.StringReader(DS.Tables("nft")(0)("vendorFees"))
                    Dim feesDetails As List(Of NFTFeeDetail) = serializer.Deserialize(temp)

                    If feesDetails.Any(Function(x) x.valueF > 0 OrElse x.valueP > 0) Then
                        If Profile Is Nothing Then
                            Profile = Await GetProfileAsync("Service Fee", fromWallet.CoinCode, fromWallet.network).ConfigureAwait(False)
                        End If
                        Dim coin = Coins.FindCoin(fromWallet.CoinCode, fromWallet.network)

                        Dim R As DataRow = DS.Tables("nft").Rows(0)

                        Dim totalCoin As Decimal
                        Dim totalFiat As Decimal
                        Dim previousDistribution = GlobalStaffing.Common.ConvertDate(R("previousDistribution")) 'start with today if not avaialble ?
                        Dim activeUnits = DS.Tables("activeUnits").Select.Select(Function(x) New LookupItem() With {.ID = x("dt"), .Value = x("count")}).ToList

                        If previousDistribution = DateTime.MinValue Then
                            previousDistribution = activeUnits.Min(Function(x) CDate(x.ID))
                        End If

                        Dim fees As New List(Of NFTFeeDetail)
                        If previousDistribution < Today Then
                            fees.AddRange(feesDetails.Where(Function(x) x.valueP > 0))

                            Dim dayMultiplier = DateDiff(DateInterval.Day, previousDistribution, Today)

                            For count As Integer = 1 To dayMultiplier
                                Dim newdt = previousDistribution.AddDays(count)
                                Dim units = Val(activeUnits.FirstOrDefault(Function(x) x.ID = newdt)?.Value)

                                fees.AddRange(feesDetails.Where(Function(x) x.valueF > 0).Select(Function(x)
                                                                                                     If x.flatHarvestDriven AndAlso units = 0 Then
                                                                                                         Throw New gsException("Active units are not available for calculation of " & newdt.ToShortDateString)
                                                                                                     End If
                                                                                                     Return New NFTFeeDetail With {
                                                                                                        .dt = newdt,
                                                                                                        .Description = x.Description,
                                                                                                        .flatHarvestDriven = x.flatHarvestDriven,
                                                                                                        .units = units,
                                                                                                        .valueF = x.valueF
                                                                                                     }
                                                                                                 End Function).ToList)
                            Next
                        End If

                        For Each f In fees
                            Await f.PopulateAmount(amountCoin, coin, FiatCode).ConfigureAwait(False)
                        Next

                        totalCoin = fees.Sum(Function(x) x.totalCoin)
                        totalFiat = fees.Sum(Function(x) x.totalFiat)

                        pList.Clear()
                        pList.Add(New SqlParameter("@id", -1))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@fromWallet", fromWallet.address))
                        pList.Add(New SqlParameter("@toWallet", R("vendorWallet")))
                        pList.Add(New SqlParameter("@fromCoinCode", fromWallet.CoinCode))
                        pList.Add(New SqlParameter("@toCoinCode", R("vendorCoinCode")))
                        pList.Add(New SqlParameter("@fromAmount", totalCoin))
                        pList.Add(New SqlParameter("@toAmount", totalCoin))
                        pList.Add(New SqlParameter("@fromAmountFiat", totalFiat))
                        pList.Add(New SqlParameter("@toAmountFiat", totalFiat))
                        pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.VendorForced))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        pList.Add(New SqlParameter("@parentTransactionID", parentTransactionID))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Urgent))
                        pList.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                        pList.Add(New SqlParameter("@notes", "vendor"))
                        pList.Add(New SqlParameter("@fromNetwork", fromWallet.network))
                        pList.Add(New SqlParameter("@network", R("vendorNetwork")))
                        If Not String.IsNullOrEmpty(fromWallet.bbAddress) Then
                            pList.Add(New SqlParameter("@fromWalletBB", fromWallet.bbAddress))
                        End If
                        If Not String.IsNullOrEmpty(R("vendorWalletBB").ToString) Then
                            pList.Add(New SqlParameter("@toWalletBB", R("vendorWalletBB")))
                        End If
                        Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
                        Dim transactionID As Integer = dt.Rows(0)("id")

                        Dim PrivateInvoice = New GlobalStaffing.Invoice
                        PrivateInvoice.addressID = Profile.addressID
                        PrivateInvoice.items = fees.Select(Function(x) New InvoiceItem With {
                                            .Item = x.Description,
                                            .Qty = 1,
                                            .Description = "",
                                            .Price = x.totalFiat
                                        }).ToList
                        PrivateInvoice.Save(CN, 1, transactionID, CustomerID)
                    End If
                End If

            End If
        End If
    End Function

    Private Async Function GetProfileAsync(Name As String, coinCode As String, network As String) As Task(Of DestinationProfile)
        Dim DT = (Await SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)).Tables(0)
        Dim rows As DataRow() = DT.Select("name = '" & Name & "'")

        If rows.Count > 0 Then
            Return New DestinationProfile(rows(0))
        Else
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim privateAddressID As Integer = 0
            Dim params As List(Of SqlParameter)

            rows = SessionBasket.Addresses(CustomerID).Select("type=1 and name = '" & Name & "'")
            If rows.Count > 0 Then
                privateAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", CustomerID))
                params.Add(New SqlParameter("@company", Name))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", Name))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 1))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", DBNull.Value))

                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                privateAddressID = DT.Rows(0).Item("id")

                SessionBasket.Addresses(CustomerID) = Nothing
            End If

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", CustomerID))
            params.Add(New SqlParameter("@createBy", DBNull.Value))
            params.Add(New SqlParameter("@name", Name))
            params.Add(New SqlParameter("@description", ""))
            params.Add(New SqlParameter("@AddressID", privateAddressID))
            params.Add(New SqlParameter("@Type", eDestinationProfileType.Wallet))
            params.Add(New SqlParameter("@destinationWallet", ""))
            params.Add(New SqlParameter("@toCoinCode", coinCode))
            params.Add(New SqlParameter("@preferredNetwork", network))
            params.Add(New SqlParameter("@AnonymousType", 0))
            params.Add(New SqlParameter("@versionStamp", DBNull.Value))

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            Dim ID As Integer = DT.Rows(0).Item("id")

            SessionBasket.ResetProfilesForCustomer(CustomerID)
            rows = SessionBasket.Profiles.Select("id=" & ID)
            Return New DestinationProfile(rows(0))
        End If
    End Function

    Private Async Function ProcessIncomingTxForNft(t As TransferEvent, amountCoin As Decimal) As Task
        If t.From <> "0x0000000000000000000000000000000000000000" Then Return

        Dim bbBook = Await FindBBCoinBookByOpTxId(t.TxID)
        If bbBook Is Nothing Then
            Logger.Log("ProcessIncomingTxForNft", $"BBCoinBook not found for tx: {t.TxID}")
            Return
        End If

        Dim tx = Await FindTransactionById(bbBook.ParentTransactionID, CustomerID)
        If tx Is Nothing Then Return

        Dim nft = SessionBasket.NFTMapping(tx.toAddress, Nothing, 0).FirstOrDefault()
        If nft Is Nothing Then Return

        Dim nftService = ServiceFactory.GetNftTokenService()
        Dim existingNftIncome = Await nftService.FindNftIncome(Nothing, tx.id, Nothing)

        If existingNftIncome.Count > 0 Then Return

        Dim ets = ServiceFactory.GetEtherTokenService()
        Dim etherToken = Await ets.ResolveEtherTokenAsync(tx.toCoinCode, tx.Network)

        Dim pl = ParametersList.Create("id", 0) _
            .Add("transactionId", tx.id) _
            .Add("tokenId", nft.nftID) _
            .Add("nftContractTokenId", nft.contractTokenId) _
            .Add("amountFiat", tx.toAmountFiat) _
            .Add("amountCoin", amountCoin) _
            .Add("serviceFeePercent", nft.serviceFee) _
            .Add("serviceAddress", nft.serviceAddress) _
            .Add("serviceCustomerId", nft.serviceCustomerID) _
            .Add("appId", nft.depositAppID) _
            .Add("status", GlobalStaffing.Nft.eNftIncomeStatus.Pending) _
            .Add("etherTokenId", etherToken.Id)

        Dim id = Await DB.ExecuteScalarAsync(Of Integer)(CN, "spSaveNftIncome", pl.ToArray()).ConfigureAwait(False)
        Logger.Info($"ProcessIncomingTxForNft", $"Found Nft Tx: {t.TxID}")
    End Function

    Private Async Function IsValidTransferEvent(t As TransferEvent, refAddr As String) As Task(Of Boolean)
        If Not String.IsNullOrEmpty(refAddr) AndAlso refAddr = t.From.ToLower Then Return False
        If t.From <> "0x0000000000000000000000000000000000000000" Then Return True

        'this is mint
        Dim bbBook = Await FindBBCoinBookByOpTxId(t.TxID)
        If bbBook Is Nothing Then
            bbBook = Await PopulateBBCoinBookDetails(t.TxID)
        End If
        If bbBook Is Nothing Then
            Logger.Info("IncomingTransactionHandler.runAsync", $"bbCoinBook not found. TxId: {t.TxID}, customerID: { CustomerID}")

            'ignore old transactions. something happened with TokensExchange?
            If (DateTime.Now - t.BlockDate).TotalMinutes > 10 Then Return False

            Throw New TaskNotReadyException With {.TxId = t.TxID}
            'Return False
        End If

        'initial mint?
        If bbBook.ParentTransactionID Is Nothing Then Return True

        Dim tx = Await FindTransactionById(bbBook.ParentTransactionID, CustomerID)
        'if we didnt get tx by id, this means that tx belongs to a different customer
        If tx Is Nothing Then Return True
        'this check is redundant, but leave it here
        If tx.CustomerID = CustomerID Then Return False

        Return True
    End Function

    Private Async Function PopulateBBCoinBookDetails(txId As String) As Task(Of BBCoinBook)
        Dim result = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResultByTxId(txId).ConfigureAwait(False)
        If Not result.IsFinished Then Return Nothing

        Dim pl = ParametersList.Create("opCode", eBBOpCode.Mint) _
            .Add("taskId", result.TaskId) _
            .Add("opTxId", result.TxId) _
            .Add("confirmStatus", If(result.IsSuccessful, eTransactionStatus.Complete, eTransactionStatus.Cancelled))

        Dim res = Await DB.ExecuteListAsync(Of BBCoinBook)(CN, "spSaveBBCoinBookStatus", pl.ToArray()).ConfigureAwait(False)
        Return res.FirstOrDefault()
    End Function

    Private Async Function FindBBCoinBookByOpTxId(opTxId As String) As Task(Of BBCoinBook)
        Dim pl = ParametersList.Create("opTxId", opTxId)
        Dim r = Await DB.ExecuteListAsync(Of BBCoinBook)(CN, "spGetBBCoinBook", pl.ToArray())
        Return r.FirstOrDefault()
    End Function

    Private Async Function FindTransactionById(id As Integer, customerId As Integer) As Task(Of Transaction)
        Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactions", ParametersList.Create("id", id).Add("customerID", customerId).Add("type", -1).ToArray()).ConfigureAwait(False)
        Dim tx = ds.Tables(0).Select().Select(Function(x) New Transaction(CN, x)).FirstOrDefault()
        Return tx
    End Function

    Private Async Function CreateServiceFeeTransactionAsync(ev As TransferEvent, parentTx As Integer) As Task
        SubTask.Enter("CreateServiceFeeTransactionAsync")
        Try
            Dim amount As Decimal = CDec(ev.Amount) / CDec(Math.Pow(10, ev.Coin.Decimals))
            Dim fee As Decimal = Math.Ceiling(amount * ServiceFee * 100D / (100D + ServiceFee + TaxFee)) / 100D 'incoming amount already has fee part of and it shouldn't be taxed
            Dim fromFiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ev.Coin.CoinCode, FiatCode, fee).ConfigureAwait(False)

            'Await PendingTransactionHandler.InsertTransactionFeeAsync(CustomerID, parentTx, 0, 0, -fromFiatAmount, GlobalStaffing.eTransactrionFeeType.ServiceFee, "", 0, 0).ConfigureAwait(False)

            'Dim t = Await Crypto.SendAsync(IncomingAddress, PrivateKey, ServiceAddress, ev.Coin, amount)
            'Dim CoinAmount As Decimal = CDec(t.Amount) / CDec(Math.Pow(10, t.Coin.Decimals))
            'Dim toFiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ev.Coin.CoinCode, FiatCode, CoinAmount).ConfigureAwait(False)

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@fromWallet", IncomingAddress))
            pList.Add(New SqlParameter("@toWallet", ServiceWallet))
            pList.Add(New SqlParameter("@fromCoinCode", ev.Coin.CoinCode))
            pList.Add(New SqlParameter("@toCoinCode", ev.Coin.CoinCode))
            pList.Add(New SqlParameter("@fromAmount", fee))
            pList.Add(New SqlParameter("@toAmount", fee))
            pList.Add(New SqlParameter("@fromAmountFiat", fromFiatAmount))
            pList.Add(New SqlParameter("@toAmountFiat", fromFiatAmount))
            'pList.Add(New SqlParameter("@txID", t.TxID))
            pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.ServiceFee))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@parentTransactionID", parentTx))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Urgent))
            pList.Add(New SqlParameter("@fromNetwork", ev.Coin.Network))
            pList.Add(New SqlParameter("@network", ev.Coin.Network))
            If Not String.IsNullOrEmpty(CheckingWallet.bbAddress) Then
                pList.Add(New SqlParameter("@fromWalletBB", CheckingWallet.bbAddress))
            End If
            Dim wal = Await WalletPoolMgr.bbWallet(ServiceWallet).ConfigureAwait(False)
            If wal IsNot Nothing AndAlso Not String.IsNullOrEmpty(wal.BBaddress) Then
                pList.Add(New SqlParameter("@toWalletBB", wal.BBaddress))
            End If
            Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
            Dim txID As Integer = dt.Rows(0)("id")

            'Dim invoice As New GlobalStaffing.Invoice() With {
            '    .ID = -1,
            '    .Items = New List(Of GlobalStaffing.InvoiceItem),
            '    .Discount = 0,
            '    .ExchangeFee = 0,
            '    .NetworkFee = 0,
            '    .Tax = 0,
            '    .Shipping = 0,
            '    .Memo = ""}
            'invoice.Items.Add(New GlobalStaffing.InvoiceItem() With {
            '    .ID = -1,
            '    .Item = "Service fee",
            '    .Description = "",
            '    .Price = fromFiatAmount,
            '    .Qty = 1})
            'invoice.Save(CN, 1, txID)
        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler.CreateServiceFeeTransaction", ex)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function CreateTaxFeeTransactionAsync(ev As TransferEvent, parentTx As Integer) As Task
        SubTask.Enter("CreateTaxFeeTransactionAsync")
        Try
            Dim amount As Decimal = CDec(ev.Amount) / CDec(Math.Pow(10, ev.Coin.Decimals))
            Dim fee As Decimal = Math.Ceiling(amount * TaxFee * 100D / (100D + ServiceFee + TaxFee)) / 100D 'incoming amount already has fee part of and it shouldn't be taxed
            Dim fromFiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ev.Coin.CoinCode, FiatCode, fee).ConfigureAwait(False)
            'Dim t = Await Crypto.SendAsync(IncomingAddress, PrivateKey, ServiceAddress, ev.Coin, amount)

            'Dim CoinAmount As Decimal = CDec(t.Amount) / CDec(Math.Pow(10, t.Coin.Decimals))
            'Dim toFiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ev.Coin.CoinCode, FiatCode, CoinAmount).ConfigureAwait(False)

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@fromWallet", IncomingAddress))
            pList.Add(New SqlParameter("@toWallet", ServiceWallet))
            pList.Add(New SqlParameter("@fromCoinCode", ev.Coin.CoinCode))
            pList.Add(New SqlParameter("@toCoinCode", ev.Coin.CoinCode))
            pList.Add(New SqlParameter("@fromAmount", fee))
            pList.Add(New SqlParameter("@toAmount", fee))
            pList.Add(New SqlParameter("@fromAmountFiat", fromFiatAmount))
            pList.Add(New SqlParameter("@toAmountFiat", fromFiatAmount))
            'pList.Add(New SqlParameter("@txID", t.TxID))
            pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.ServiceTax))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@parentTransactionID", parentTx))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Urgent))
            pList.Add(New SqlParameter("@fromNetwork", ev.Coin.Network))
            pList.Add(New SqlParameter("@network", ev.Coin.Network))
            If Not String.IsNullOrEmpty(CheckingWallet.bbAddress) Then
                pList.Add(New SqlParameter("@fromWalletBB", CheckingWallet.bbAddress))
            End If
            Dim wal = Await WalletPoolMgr.bbWallet(ServiceWallet).ConfigureAwait(False)
            If wal IsNot Nothing AndAlso Not String.IsNullOrEmpty(wal.BBaddress) Then
                pList.Add(New SqlParameter("@toWalletBB", wal.BBaddress))
            End If
            Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
            Dim txID As Integer = dt.Rows(0)("id")

            'Dim invoice As New GlobalStaffing.Invoice() With {
            '    .ID = -1,
            '    .Items = New List(Of GlobalStaffing.InvoiceItem),
            '    .Discount = 0,
            '    .ExchangeFee = 0,
            '    .NetworkFee = 0,
            '    .Tax = 0,
            '    .Shipping = 0,
            '    .Memo = ""}
            'invoice.Items.Add(New GlobalStaffing.InvoiceItem() With {
            '    .ID = -1,
            '    .Item = "Tax fee",
            '    .Description = "",
            '    .Price = fromFiatAmount,
            '    .Qty = 1})
            'invoice.Save(CN, 1, txID)
        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler.CreateTaxFeeTransaction", ex)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Function EmergencyBackup()
        Return Nothing
    End Function

    Protected Async Function Accounting(tID As Integer, AmountFiat As Decimal, CoinCode As String, bbCoinCode As String, amount As Decimal, toWallet As CustomerAccount, bbRow As Integer) As Task
        Try
            Await AccountingImp(tID, AmountFiat, CoinCode, bbCoinCode, amount, toWallet, bbRow)
        Catch ex As Exception
            Logger.Info("Accounting", ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingImp(tID As Integer, AmountFiat As Decimal, CoinCode As String, bbCoinCode As String, amount As Decimal, toWallet As CustomerAccount, bbRow As Integer) As Task
        'ignore read-only wallets
        If String.IsNullOrEmpty(toWallet.PrivateKeyID) Then Return

        Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.Transaction, tID)
        If arMoves.Any(Function(x) x.AccountIdDt = aps.GetByCode("1").Id) Then Return

        Dim docMoves = New List(Of AccountingRegisterItem)()

        Dim ar = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = tID,
            .AccountIdDt = aps.GetByCode("1").Id,
            .AccountIdCt = aps.GetByCode("4").Id,
            .CustomerIdDt = If(String.IsNullOrEmpty(toWallet.bbAddress), CType(CustomerID, Integer?), Nothing),
            .CustomerIdCt = CustomerID,
            .AmountFiat = AmountFiat,
            .CoinIdDt = (Await cs.GetByCodeAsync(CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(CoinCode)).Id,
            .AmountCoinDt = amount,
            .AmountCoinCt = amount,
            .WalletTypeDt = eWalletType.Application,
            .WalletIdDt = toWallet.appID,
            .WalletAddressDt = toWallet.address,
            .WalletTypeCt = Nothing,
            .WalletIdCt = Nothing,
            .WalletAddressCt = Nothing,
            .TransferReason = eTransferReason.Incoming
        }

        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar).ConfigureAwait(False)
        docMoves.Add(ar)

        If bbRow > 0 Then
            Dim ar2 = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.BBCoinBook,
                .RecorderId = bbRow,
                .AccountIdDt = aps.GetByCode("5").Id,
                .AccountIdCt = aps.GetByCode("2").Id,
                .CustomerIdDt = CustomerID,
                .CustomerIdCt = Nothing,
                .AmountFiat = AmountFiat,
                .CoinIdDt = (Await cs.GetByCodeAsync(bbCoinCode)).Id,
                .CoinIdCt = (Await cs.GetByCodeAsync(bbCoinCode)).Id,
                .AmountCoinDt = amount,
                .AmountCoinCt = amount,
                .WalletTypeDt = eWalletType.Application,
                .WalletIdDt = toWallet.appID,
                .WalletAddressDt = toWallet.bbAddress,
                .WalletTypeCt = Nothing,
                .WalletIdCt = Nothing,
                .WalletAddressCt = Nothing,
                .TransferReason = eTransferReason.Incoming
            }

            'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar2).ConfigureAwait(False)
            docMoves.Add(ar2)
        End If
        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(docMoves).ConfigureAwait(False)
    End Function

End Class
