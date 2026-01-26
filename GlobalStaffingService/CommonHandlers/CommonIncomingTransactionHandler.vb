Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Biz.Services.Accounting
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto

<WorkingPeriod(15, 180)>
Public Class CommonIncomingTransactionHandler
    Inherits CommonHandlerBase

    Private ars As AccountingRegisterService = ServiceFactory.GetAccountingRegisterService()
    Private cs As CoinService = ServiceFactory.GetCoinService()
    Private aps As AccountingPlanService = ServiceFactory.GetAccountingPlanService()


    Private Shared Events As List(Of TransferEvent)
    Private workingEvents As List(Of TransferEvent)
    Private Shared EventsSync As New SemaphoreSlim(1, 1)
    Friend Shared SavedEvents As New HashSet(Of String)

    Private wyreMasterAcc As String = Nothing

    Protected Overrides Async Function RunAsync() As Task
        Try
            Await LoadEvents().ConfigureAwait(False)
            If Events.Count = 0 Then Return
            Dim customerIDs = String.Join(",", workingEvents.Select(Function(x) x.CustomerID).Distinct)
            Dim pList As New List(Of SqlParameter) From {
            New SqlParameter("@getAll", 0),
            New SqlParameter("@ids", customerIDs)
        }
            Dim dsCust = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", pList.ToArray).ConfigureAwait(False)
            dsCust.Relations.Add(New DataRelation("CustomerCoins", dsCust.Tables(0).Columns("id"), dsCust.Tables(1).Columns("customerID")))
            dsCust.Relations.Add(New DataRelation("CustomerAccounts", dsCust.Tables(0).Columns("id"), dsCust.Tables(2).Columns("customerID")))
            dsCust.Relations.Add(New DataRelation("LastBlocks", dsCust.Tables(0).Columns("id"), dsCust.Tables(4).Columns("customerID")))

            Dim Customers = dsCust.Tables(0).Select().Select(Function(x)
                                                                 Dim h = New CustomerHandler
                                                                 h.Init(x)
                                                                 Return h
                                                             End Function).ToList
            For Each C In Customers
                If Service1.isPaused(C.CustomerID) Then Continue For
                Dim trList = workingEvents.Where(Function(x) x.CustomerID = C.CustomerID).ToList
                If trList.Count = 0 Then Continue For
                For Each T In trList
                    Try
                        Await ProcessEvent(T, C).ConfigureAwait(False)
                    Catch ex As Exception
                        Logger.Log("CommonIncomingTransactionHandler.ProcessEvent", ex)
                    End Try
                Next
            Next
        Catch ex As Exception
            Logger.Log("CommonIncomingTransactionHandler.RunAsync", ex)
        End Try
    End Function
    Public Shared Async Function ClearEvents() As Task
        Await EventsSync.WaitAsync().ConfigureAwait(False)
        Try
            Events = Nothing
        Finally
            EventsSync.Release()
        End Try
    End Function

    Private Async Function ProcessEvent(T As TransferEvent, C As CustomerHandler) As Task
        Dim ReplAddr As String = Nothing
        Dim ReplAddr2 As String = Nothing
        Dim ReplAddr3 As String = Nothing
        Dim refAddr As String = Nothing
        Dim bbCoin As CryptoCoin = Nothing
        If T.Coin.isBBNetwork Then bbCoin = T.Coin

        Dim repl = ReplenishmentHandler.GetReplenishmentForNetwork(C.Customer.themeURL, T.Coin.Network, eReplenishmentType.Regular)
        If ReplAddr Is Nothing AndAlso (Not String.IsNullOrEmpty(repl?.PrivateKey)) Then
            ReplAddr = GlobalStaffingCrypto.Crypto.GetWalletAddress(repl.PrivateKey, T.Coin).ToLower
        End If
        repl = ReplenishmentHandler.GetReplenishmentForNetwork(C.Customer.themeURL, T.Coin.Network, eReplenishmentType.Intermediate)
        If ReplAddr2 Is Nothing AndAlso (Not String.IsNullOrEmpty(repl?.PrivateKey)) Then
            ReplAddr2 = GlobalStaffingCrypto.Crypto.GetWalletAddress(repl.PrivateKey, T.Coin).ToLower
        End If
        repl = ReplenishmentHandler.GetReplenishmentForNetwork(C.Customer.themeURL, T.Coin.Network, eReplenishmentType.Reserve)
        If ReplAddr3 Is Nothing AndAlso (Not String.IsNullOrEmpty(repl?.PrivateKey)) Then
            ReplAddr3 = GlobalStaffingCrypto.Crypto.GetWalletAddress(repl.PrivateKey, T.Coin).ToLower
        End If
        If bbCoin IsNot Nothing AndAlso refAddr Is Nothing Then
            refAddr = HandlerBase.bbWalletAddress.ToLower
        End If
        If refAddr Is Nothing AndAlso (Not String.IsNullOrEmpty(C.RefundWalletPrivateKey)) Then
            refAddr = GlobalStaffingCrypto.Crypto.GetWalletAddress(C.RefundWalletPrivateKey, ReplenishmentHandler.ethcoin).ToLower
        End If

        Dim pList As New List(Of SqlParameter)
        If T.Amount = 0 Then
            Await RemoveEvent(T).ConfigureAwait(False)
            Return
        ElseIf T.From.ToLower = T.To.ToLower Then
            Await RemoveEvent(T).ConfigureAwait(False)
            Return
        End If

        Dim dt As DataTable = (Await SessionBasket.ProfilesForCustomerAsync(C.CustomerID)).Tables(0)
        Dim rows As DataRow() = dt.Select("incomingTransfer = 1 and locked = 1")
        Dim IncomingProfile = New DestinationProfile(rows(0))

        Dim repList As New List(Of String) From {"0xc4b43133d0c8c2d068e0002c16affba0bf4cc301", "0xd62897abcbc39d0d90c8cd400396365d67166004"} 'old gas wallets
        If Not String.IsNullOrEmpty(ReplAddr) Then repList.Add(ReplAddr)
        If Not String.IsNullOrEmpty(ReplAddr2) Then repList.Add(ReplAddr2)
        If Not String.IsNullOrEmpty(ReplAddr3) Then repList.Add(ReplAddr3)
        If Not String.IsNullOrEmpty(C.GasWallet) Then repList.Add(C.GasWallet.ToLower)

        If repList.Contains(T.From.ToLower) AndAlso T.Coin.IsNative Then
            Await RemoveEvent(T).ConfigureAwait(False)
            Return
        End If

        Dim CoinAmount As Decimal = T.Amount / CDec(Math.Pow(10, T.Coin.Decimals))

        If T.To.ToLower = C.IncomingGasWallet.ToLower Then
            Dim txList = Await ServiceFactory.GetTransactionsService().FindCustomerPendingTransactions(C.CustomerID, eTransactionType.ServiceReplenish).ConfigureAwait(False)
            If txList.Where(Function(x) x.fromAddress.ToLower = C.IncomingGasWallet.ToLower).Count = 0 Then
                Dim coin As CryptoCoin = CoinList.FindCoin(C.CheckingWallet.CoinCode, C.CheckingWallet.network)
                pList.Add(New SqlParameter("@id", -1))
                pList.Add(New SqlParameter("@customerID", C.CustomerID))
                pList.Add(New SqlParameter("@type", eTransactionType.ServiceReplenish))
                pList.Add(New SqlParameter("@destinationProfileID", IncomingProfile.ID))
                pList.Add(New SqlParameter("@fromWallet", C.IncomingGasWallet))
                pList.Add(New SqlParameter("@toWallet", C.FeeServiceWallet))
                pList.Add(New SqlParameter("@fromCoinCode", T.Coin.CoinCode))
                pList.Add(New SqlParameter("@fromNetwork", T.Coin.Network))
                pList.Add(New SqlParameter("@toCoinCode", coin.CoinCode))
                pList.Add(New SqlParameter("@network", coin.Network))
                pList.Add(New SqlParameter("@fromAmount", CoinAmount))
                pList.Add(New SqlParameter("@fromAmountFixed", 1))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                pList.Add(New SqlParameter("@confirmDate", Now))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray)
                Await RemoveEvent(T).ConfigureAwait(False)
                Return
            End If
        End If


        Dim eCoin As CryptoCoin = T.Coin
        If bbCoin IsNot Nothing AndAlso Not T.Coin.isCredit Then
            Dim wl = C.Wallets.Where(Function(x) x.bbAddress.ToLower = T.To.ToLower)
            Dim w = wl.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.Coin.CoinCode.ToLower)
            If w Is Nothing Then
                eCoin = CoinList.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.Coin.CoinCode.ToLower AndAlso wl.First.network.ToLower = x.Network.ToLower)
                If eCoin Is Nothing Then eCoin = CoinList.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.Coin.CoinCode.ToLower)
            Else
                eCoin = CoinList.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.Coin.CoinCode.ToLower AndAlso w.network.ToLower = x.Network.ToLower)
            End If
        End If

        Dim fromAmountFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(If(bbCoin IsNot Nothing, eCoin.CoinCode, T.Coin.CoinCode), C.FiatCode, CoinAmount).ConfigureAwait(False)

        Dim isValidTE As Boolean
        Try
            isValidTE = Await IsValidTransferEvent(T, refAddr)
        Catch ex As TaskNotReadyException
            Return
        End Try

        Try
            Await ProcessIncomingTxForNft(T, CoinAmount)
        Catch ex As TaskNotReadyException
            Return
        End Try

        If Not isValidTE Then
            Await RemoveEvent(T).ConfigureAwait(False)
            Return
        End If
        Dim toAddress As String, toCoin As String = If(bbCoin IsNot Nothing, eCoin.CoinCode, T.Coin.CoinCode)
        pList.Clear()
        pList.Add(New SqlParameter("@id", -1))
        pList.Add(New SqlParameter("@customerID", C.CustomerID))
        pList.Add(New SqlParameter("@coinCode", If(bbCoin IsNot Nothing, eCoin.CoinCode, T.Coin.CoinCode)))
        pList.Add(New SqlParameter("@network", If(bbCoin IsNot Nothing, eCoin.Network, T.Coin.Network)))
        If T.LogIndex > 0 Then
            pList.Add(New SqlParameter("@logIndex", T.LogIndex))
        End If
        If bbCoin IsNot Nothing Then
            If T.From <> "0x0000000000000000000000000000000000000000" Then
                If T.Coin.isCredit AndAlso T.Coin.creditCustomerID = C.CustomerID Then
                    If Await ExecuteBurnSteps(T).ConfigureAwait(False) Then
                        ' Burn executed. do not ignore this transaction. add burn transaction to maintain wallet balance
                    Else
                        Return ' Waiting burn execution
                    End If
                End If
                pList.Add(New SqlParameter("@fromWalletBB", T.From))
            Else
                Dim origTx = Await FindOriginalTransactionByMintTxId(T.TxID).ConfigureAwait(False)
                If origTx IsNot Nothing Then
                    pList.Add(New SqlParameter("@fromWalletBB", origTx.fromWalletBB))
                    pList.Add(New SqlParameter("@fromWallet", origTx.fromAddress))
                End If
            End If
            pList.Add(New SqlParameter("@toWalletBB", T.To))
            pList.Add(New SqlParameter("@txIDBB", T.TxID))
            pList.Add(New SqlParameter("@confirmStatusBB", eTransactionStatus.Complete))
            Dim w = C.Wallets.FirstOrDefault(Function(x) If(String.IsNullOrEmpty(x.bbAddress), x.address.ToLower, x.bbAddress.ToLower) = T.To.ToLower AndAlso x.CoinCode.ToLower = eCoin.CoinCode.ToLower AndAlso x.network.ToLower = eCoin.Network.ToLower)
            If w IsNot Nothing Then
                pList.Add(New SqlParameter("@toWallet", w.address))
                toAddress = w.address
            Else
                Dim newWallet = Await CreateWalletForCoin(C, eCoin, T.To, Nothing).ConfigureAwait(False)
                pList.Add(New SqlParameter("@toWallet", newWallet))
                toAddress = newWallet
            End If
        Else
            If T.From.Contains(","c) Then
                pList.Add(New SqlParameter("@fromWallet", "Multiple addresses"))
            Else
                pList.Add(New SqlParameter("@fromWallet", T.From))
            End If
            pList.Add(New SqlParameter("@txID", T.TxID))
            Dim w = C.Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.To.ToLower AndAlso x.CoinCode.ToLower = T.Coin.CoinCode.ToLower AndAlso (x.network.ToLower = T.Coin.Network.ToLower OrElse (x.Provider = eNetworkProvider.Wyre AndAlso T.Coin.isWyreBlockchain())))
            If w Is Nothing AndAlso T.Coin.isKdaBlockchain() Then
                w = Await GetOrCreateKdaWallet(T, C)
            End If
            If T.Coin.isKdaBlockchain() Then
                T.To = w.address
            End If
            If w IsNot Nothing Then
                pList.Add(New SqlParameter("@toWallet", T.To))
                toAddress = T.To
            Else
                If C.Apps.
                        Where(Function(z) z.bankName.ToLower = T.Coin.CoinCode.ToLower AndAlso z.Network.ToLower = T.Coin.Network.ToLower).
                        SelectMany(Function(x) x.Archives.Select(Function(y) y.bankID.ToLower())).Contains(T.To.ToLower()) Then
                    pList.Add(New SqlParameter("@toWallet", T.To))
                    toAddress = T.To
                Else
                    pList.Clear()
                    Return
                End If
            End If
        End If
        pList.Add(New SqlParameter("@amount", CoinAmount))
        pList.Add(New SqlParameter("@amountFiat", fromAmountFiat))
        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
        pList.Add(New SqlParameter("@createDate", T.BlockDate))
        pList.Add(New SqlParameter("@confirmDate", Now)) 'TODO get latest block date (ask Nick)
        If fromAmountFiat < 1 Then
            pList.Add(New SqlParameter("@notVisible", 1))
        End If
        Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spInsertIncomingTransaction", pList.ToArray()).ConfigureAwait(False)
        dt = DS.Tables(0)
        Dim newID = GlobalStaffing.Common.ConvertInteger(dt.Rows(0)("id"))
        Dim oldID = GlobalStaffing.Common.ConvertInteger(dt.Rows(0)("oldID"))
        Dim bbRow = 0
        Dim bbCoinCode As String = Nothing

        'bb mint
        Dim toWallet = C.Wallets.FirstOrDefault(Function(x) If(bbCoin IsNot Nothing AndAlso Not String.IsNullOrEmpty(x.bbAddress), x.bbAddress.ToLower, x.address.ToLower) = T.To.ToLower AndAlso If(bbCoin IsNot Nothing AndAlso Not String.IsNullOrEmpty(x.bbCoinCode), x.bbCoinCode, x.CoinCode).ToLower = T.Coin.CoinCode.ToLower)
        If toWallet Is Nothing Then
            toWallet = C.Wallets.FirstOrDefault(Function(x) x.App.Archives.Exists(Function(y) y.bankID.ToLower = T.To.ToLower AndAlso y.bankName.ToLower = T.Coin.CoinCode.ToLower AndAlso y.Network.ToLower = T.Coin.Network.ToLower))
        End If
        If Not String.IsNullOrEmpty(toWallet?.bbAddress) AndAlso bbCoin Is Nothing Then
            pList.Clear()
            pList.Add(New SqlParameter("@parentTransactionID", newID))
            dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pList.ToArray).ConfigureAwait(False)
            If dt.Rows.Count = 0 Then
                dt = Nothing
            End If

            Dim requestID = (T.TxID & ":" & T.To & "[" & T.LogIndex.ToString & "]").ToLower

            If dt Is Nothing OrElse dt.Select($"opCode=1 and requestID='{requestID}'").Length = 0 Then
                Dim cc As CryptoCoin = CoinList.FindCoin(T.Coin.CoinCode, T.Coin.Network)
                Dim bbC As CryptoCoin = CoinList.FindCoin(cc.bbCoinCode, "BB")
                bbCoinCode = bbC.CoinCode
                Try
                    bbRow = Await BBCoinProcessor.RequestMintCoin(requestID, C.CustomerID, bbC.CoinCode, toWallet.bbAddress, CoinAmount, T.TxID, newID)
                Catch ex As Exception
                    Logger.Log("IncomingTransactionHandler.RequestMintCoin", ex)
                    Return
                End Try
            End If
        End If

        If T.Coin.isCredit AndAlso T.Coin.creditCustomerID = C.CustomerID AndAlso T.From <> "0x0000000000000000000000000000000000000000" Then
            Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByRequestID(eBBOpCode.Burn, GetRequestID(T))
            Dim lastError As String = Nothing
            If Not BBCoinProcessor.IsFinished(existingBBCoinBook) Then
                Return
            ElseIf Not BBCoinProcessor.IsSuccessful(existingBBCoinBook) Then
                lastError = $"Warning! Burn coin is unsuccessful, bbCoinBook id: {existingBBCoinBook.Id}"
            End If
            Dim burnTxID As String = existingBBCoinBook.opTxID

            pList.Clear()
            pList.Add(New SqlParameter("@customerID", C.CustomerID))
            pList.Add(New SqlParameter("@type", eTransactionType.VendorAutoPay))
            pList.Add(New SqlParameter("@parentTransactionID", newID))
            pList.Add(New SqlParameter("@toWallet", "Burn"))
            Dim dsT = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray()).ConfigureAwait(False)
            If dsT.Tables(0).Rows.Count = 0 Then
                pList.Clear()
                pList.Add(New SqlParameter("@id", -1))
                pList.Add(New SqlParameter("@lastError", lastError))
                pList.Add(New SqlParameter("@customerID", C.CustomerID))
                pList.Add(New SqlParameter("@fromWallet", T.To))
                pList.Add(New SqlParameter("@toWallet", "Burn"))
                pList.Add(New SqlParameter("@fromCoinCode", T.Coin.CoinCode))
                pList.Add(New SqlParameter("@toCoinCode", T.Coin.CoinCode))
                pList.Add(New SqlParameter("@fromAmount", CoinAmount))
                pList.Add(New SqlParameter("@toAmount", CoinAmount))
                pList.Add(New SqlParameter("@fromAmountFiat", fromAmountFiat))
                pList.Add(New SqlParameter("@toAmountFiat", fromAmountFiat))
                pList.Add(New SqlParameter("@network", T.Coin.Network))
                pList.Add(New SqlParameter("@fromNetwork", T.Coin.Network))
                pList.Add(New SqlParameter("@txID", burnTxID))
                pList.Add(New SqlParameter("@type", eTransactionType.VendorAutoPay))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@parentTransactionID", newID))
                pList.Add(New SqlParameter("@destinationProfileID", IncomingProfile.ID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                pList.Add(New SqlParameter("@fromWalletBB", T.To))
                pList.Add(New SqlParameter("@toWalletBB", "0x0000000000000000000000000000000000000000"))
                Try
                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                Catch ex As Exception
                    Return
                End Try
            End If
        End If
        Await SaveTransactionDetails(T, newID).ConfigureAwait(False)

        Await ProcessIncomingTxForNftWithoutBb(T, newID, toWallet, CoinAmount, fromAmountFiat).ConfigureAwait(False)

        If toWallet Is Nothing Then Return

        Await Accounting(C.CustomerID, newID, fromAmountFiat, T.Coin.CoinCode, bbCoinCode, CoinAmount, toWallet, bbRow).ConfigureAwait(False)

        'If refreshsubject.Contains(toWallet) = False Then
        '    refreshsubject.Add(toWallet)
        'End If

        If T.To.ToLower = C.IncomingAddress.ToLower AndAlso newID > 0 Then
            'If Not T.Coin.isbbEthBlockchain Then
            'Dim need1 As Boolean = False, need2 As Boolean = False
            'If oldID <> -1 Then
            '    pList.Clear()
            '    pList.Add(New SqlParameter("@customerID", C.CustomerID))
            '    pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Incoming))
            '    pList.Add(New SqlParameter("@id", newID))
            '    Dim dsT = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray()).ConfigureAwait(False)
            '    If dsT.Tables(0).Rows.Count > 0 Then
            '        If GlobalStaffing.Common.ConvertInteger(dsT.Tables(0).Rows(0)("type")) = eTransactionType.Incoming Then
            '            If Convert.IsDBNull(dsT.Tables(0).Rows(0)("externalPrivateInvoiceID")) Then need1 = True
            '            If Convert.IsDBNull(dsT.Tables(0).Rows(0)("externalPublicInvoiceID")) Then need2 = True
            '        End If
            '    End If
            'End If
            'Dim newInvoice As GlobalStaffing.Invoice
            'If oldID = -1 OrElse need1 Then
            '    newInvoice = New GlobalStaffing.Invoice() With {
            '                    .id = -1,
            '                    .items = New List(Of GlobalStaffing.InvoiceItem),
            '                    .discount = 0,
            '                    .exchangeFee = 0,
            '                    .networkFee = 0,
            '                    .tax = 0,
            '                    .shipping = 0,
            '                    .memo = ""}
            '    newInvoice.items.Add(New GlobalStaffing.InvoiceItem() With {
            '                    .ID = -1,
            '                    .Item = "Deposit USD to " + T.Coin.CoinCode,
            '                    .Description = "",
            '                    .Price = fromAmountFiat,
            '                    .Qty = 1})

            '    Await newInvoice.SaveAsync(CN, C.CustomerID, 1, newID).ConfigureAwait(False)
            'End If
            'If oldID = -1 OrElse need2 Then
            '    newInvoice = New GlobalStaffing.Invoice() With {
            '                    .id = -1,
            '                    .items = New List(Of GlobalStaffing.InvoiceItem),
            '                    .discount = 0,
            '                    .exchangeFee = 0,
            '                    .networkFee = 0,
            '                    .tax = 0,
            '                    .shipping = 0,
            '                    .memo = ""}
            '    newInvoice.items.Add(New GlobalStaffing.InvoiceItem() With {
            '                    .ID = -1,
            '                    .Item = "Deposit USD to " + T.Coin.CoinCode,
            '                    .Description = "",
            '                    .Price = fromAmountFiat,
            '                    .Qty = 1})
            '    Await newInvoice.SaveAsync(CN, C.CustomerID, 2, newID).ConfigureAwait(False)
            'End If
            pList.Clear()
            pList.Add(New SqlParameter("@customerID", C.CustomerID))
            pList.Add(New SqlParameter("@type", -1))
            pList.Add(New SqlParameter("@parentTransactionID", newID))
            dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", pList.ToArray()).ConfigureAwait(False)


            If bbCoin IsNot Nothing Then
                T.Coin = eCoin
            End If
            If C.ServiceFee > 0 AndAlso dt.Select("type=2").Length = 0 Then
                Await CreateServiceFeeTransactionAsync(C, T, newID).ConfigureAwait(False)
            End If
            If C.TaxFee > 0 AndAlso dt.Select("type=3").Length = 0 Then
                Await CreateTaxFeeTransactionAsync(C, T, newID).ConfigureAwait(False)
            End If
            'End If

            If DS.Tables.Count > 1 Then  'notifications needed
                Dim themeURL As String = DS.Tables(1).Rows(0)("url").ToString()
                Dim Sender As String = DS.Tables(1).Rows(0)("incomename").ToString
                If Sender = "" Then Sender = "Unknown"
                Try
                    GlobalStaffing.Notifications.SendIncomeNotification(themeURL, C.CustomerID, Sender, FormatCurrency(fromAmountFiat))
                Catch ex As Exception
                    Logger.Log("IncomingTransactionHandler.runAsync SendIncomeNotification customerID: " & C.CustomerID, ex)
                End Try
            End If
        End If

        If T.Coin.isWyreBlockchain() Then Await CreateWyreConsolidation(C, T, newID)
        Dim isTransferToBBWallet = Not String.IsNullOrEmpty(toWallet?.bbAddress) AndAlso bbCoin Is Nothing

        If T.Coin.isKdaBlockchain() Then Await CreateKdaConsolidation(C, T, newID, isTransferToBBWallet)
        If newID > 0 Then
            Await RemoveEvent(T).ConfigureAwait(False)
        End If

        SessionBasket.ResetAvailableFunds(C.CustomerID, toAddress, toCoin)

    End Function

    Private Async Function IsValidTransferEvent(t As TransferEvent, refAddr As String) As Task(Of Boolean)
        If Not String.IsNullOrEmpty(refAddr) AndAlso refAddr = t.From.ToLower Then Return False
        If t.From <> "0x0000000000000000000000000000000000000000" OrElse Not t.Coin.isbbEthBlockchain Then Return True

        'this is mint
        Dim bbBook = Await FindBBCoinBookByOpTxId(t.TxID)
        If bbBook Is Nothing Then
            bbBook = Await PopulateBBCoinBookDetails(t.TxID)
        End If
        If bbBook Is Nothing Then
            Logger.Info("IncomingTransactionHandler.runAsync", $"bbCoinBook not found. TxId: {t.TxID}, customerID: { t.CustomerID}")

            'ignore old transactions. something happened with TokensExchange?
            If (DateTime.Now - t.BlockDate).TotalDays > 3 Then Return False

            Throw New TaskNotReadyException With {.TxId = t.TxID}
            'Return False
        End If

        'initial mint?
        If bbBook.ParentTransactionID Is Nothing Then Return True

        Dim tx = Await FindTransactionById(bbBook.ParentTransactionID, t.CustomerID)
        'if we didnt get tx by id, this means that tx belongs to a different customer
        If tx Is Nothing Then Return True
        'this check is redundant, but leave it here
        If tx.CustomerID = t.CustomerID Then Return False

        Return True
    End Function

    Private Async Function FindTransactionById(id As Integer, customerId As Integer) As Task(Of Transaction)
        Dim ds = Await GlobalStaffing.DB.ExecuteDSAsyncV2(CN, "spGetTransactions", ParametersList.Create("id", id).Add("customerID", customerId).Add("type", -1).ToArray()).ConfigureAwait(False)
        Dim tx = ds.Tables(0).Select().Select(Function(x) New Transaction(CN, x)).FirstOrDefault()
        Return tx
    End Function


    Private Async Function FindBBCoinBookByOpTxId(opTxId As String) As Task(Of BBCoinBook)
        Dim pl = ParametersList.Create("opTxId", opTxId)
        Dim r = Await GlobalStaffing.DB.ExecuteListAsync(Of BBCoinBook)(CN, "spGetBBCoinBook", pl.ToArray()).ConfigureAwait(False)
        Return r.FirstOrDefault()
    End Function

    Private Async Function PopulateBBCoinBookDetails(txId As String) As Task(Of BBCoinBook)
        Dim result = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResultByTxId(txId).ConfigureAwait(False)
        If Not result.IsFinished Then Return Nothing

        Dim pl = ParametersList.Create("opCode", eBBOpCode.Mint) _
            .Add("taskId", result.TaskId) _
            .Add("opTxId", result.TxId) _
            .Add("confirmStatus", If(result.IsSuccessful, eTransactionStatus.Complete, eTransactionStatus.Cancelled))

        Dim res = Await GlobalStaffing.DB.ExecuteListAsync(Of BBCoinBook)(CN, "spSaveBBCoinBookStatus", pl.ToArray()).ConfigureAwait(False)
        Return res.FirstOrDefault()
    End Function

    Private Async Function ProcessIncomingTxForNft(t As TransferEvent, amountCoin As Decimal) As Task
        If t.From <> "0x0000000000000000000000000000000000000000" OrElse Not t.Coin.isbbEthBlockchain Then Return

        Dim bbBook = Await FindBBCoinBookByOpTxId(t.TxID)
        If bbBook Is Nothing Then
            Logger.Log("ProcessIncomingTxForNft", $"BBCoinBook not found for tx: {t.TxID}")
            Throw New TaskNotReadyException With {.TxId = t.TxID}
        End If

        If bbBook.ParentTransactionID.HasValue = False Then
            'can happen with Credit coins WCR WCP
            Return
        End If

        Dim tx = Await FindTransactionById(bbBook.ParentTransactionID, t.CustomerID)
        If tx Is Nothing Then Return

        Dim nft = SessionBasket.NFTMapping(tx.toAddress, Nothing, 0).FirstOrDefault()
        If nft Is Nothing OrElse nft.deposits Is Nothing Then Return

        Dim nftDeposit = nft.deposits.FirstOrDefault(Function(x) String.Compare(x.depositAddress, tx.toAddress, True) = 0)
        If nftDeposit Is Nothing Then
            Logger.Log("ProcessIncomingTxForNft", $"DepositAddress not found: {tx.toAddress}")
            Throw New TaskNotReadyException With {.TxId = t.TxID}
        End If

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
            .Add("serviceCustomerId", nft.hostCustomerID) _
            .Add("appId", nftDeposit.depositAppID) _
            .Add("status", GlobalStaffing.Nft.eNftIncomeStatus.Pending) _
            .Add("etherTokenId", etherToken.Id)

        Dim id = Await GlobalStaffing.DB.ExecuteScalarAsync(Of Integer)(CN, "spSaveNftIncome", pl.ToArray()).ConfigureAwait(False)
        Logger.Info($"ProcessIncomingTxForNft", $"Found Nft Tx: {t.TxID}")
    End Function

    Friend Async Function ProcessIncomingTxForNftWithoutBb(t As TransferEvent, transactionId As Integer, toWallet As CustomerAccount, amountCoin As Decimal, amountFiat As Decimal) As Task
        If t.Coin.isbbEthBlockchain() Then Return
        If toWallet Is Nothing Then Return
        If Not String.IsNullOrEmpty(toWallet.bbCoinCode) Then Return

        Dim nft = SessionBasket.NFTMapping(t.To, Nothing, 0).FirstOrDefault()
        If nft Is Nothing OrElse nft.deposits Is Nothing Then Return

        Dim nftDeposit = nft.deposits.FirstOrDefault(Function(x) String.Compare(x.depositAddress, t.To, True) = 0)
        If nftDeposit Is Nothing Then
            Logger.Log("ProcessIncomingTxForNft", $"DepositAddress not found: {t.To}")
            Throw New TaskNotReadyException With {.TxId = t.TxID}
        End If

        Dim nftService = ServiceFactory.GetNftTokenService()
        Dim existingNftIncome = Await nftService.FindNftIncome(Nothing, transactionId, Nothing)

        If existingNftIncome.Count > 0 Then Return

        Dim ets = ServiceFactory.GetEtherTokenService()
        Dim etherToken = Await ets.ResolveEtherTokenAsync(t.Coin.CoinCode, t.Coin.Network)

        Dim pl = ParametersList.Create("id", 0) _
            .Add("transactionId", transactionId) _
            .Add("tokenId", nft.nftID) _
            .Add("nftContractTokenId", nft.contractTokenId) _
            .Add("amountFiat", amountFiat) _
            .Add("amountCoin", amountCoin) _
            .Add("serviceFeePercent", nft.serviceFee) _
            .Add("serviceAddress", nft.serviceAddress) _
            .Add("serviceCustomerId", nft.serviceCustomerID) _
            .Add("appId", nftDeposit.depositAppID) _
            .Add("status", GlobalStaffing.Nft.eNftIncomeStatus.Pending) _
            .Add("etherTokenId", etherToken.Id)

        Dim id = Await GlobalStaffing.DB.ExecuteScalarAsync(Of Integer)(CN, "spSaveNftIncome", pl.ToArray()).ConfigureAwait(False)
        Logger.Info($"ProcessIncomingTxForNft", $"Found Nft Tx: {t.TxID}")
    End Function

    Private Async Function ExecuteBurnSteps(T As TransferEvent) As Task(Of Boolean)
        Dim amount = T.Amount / CDec(Math.Pow(10, T.Coin.Decimals))
        Dim requestID = GetRequestID(T)
        Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByRequestID(eBBOpCode.Burn, requestID)
        If existingBBCoinBook Is Nothing Then
            ' Burn record not found. Initiate burn
            Await BBCoinProcessor.RequestBurnCoin(requestID, T.CustomerID, T.Coin.CoinCode, T.To, amount, T.TxID)
            Return False
        End If
        ' record found. Check if burn is completed 
        Return BBCoinProcessor.IsFinished(existingBBCoinBook)
    End Function
    Private Function GetRequestID(t As TransferEvent) As String
        Return "CrB-" & t.TxID
    End Function

    Private Async Function FindOriginalTransactionByMintTxId(opTxId As String) As Task(Of Transaction)
        Dim pl = ParametersList.Create("opTxId", opTxId) _
            .Add("resolveBurnByMint", True)
        Dim r = Await GlobalStaffing.DB.ExecuteListAsync(Of BBCoinBook)(CN, "spGetBBCoinBook", pl).ConfigureAwait(False)
        Dim bbBurn = r.FirstOrDefault()
        If bbBurn Is Nothing Then Return Nothing

        Dim tx = Await FindTransactionById(bbBurn.ParentTransactionID, bbBurn.CustomerID).ConfigureAwait(False)
        Return tx
    End Function

    Private Async Function CreateWalletForCoin(C As CustomerHandler, coin As CryptoCoin, toWalletBB As String, toWallet As String, Optional realToWallet As String = Nothing) As Task(Of String)
        'for KDA we are trying to find an EXISTING toWallet, but realToWallet will be a wallet in a different chain
        realToWallet = If(realToWallet, toWallet)
        If Not String.IsNullOrEmpty(toWalletBB) Then
            'for KDA we do not want wallet with the same bbAddress only
            Dim W = C.Wallets.FirstOrDefault(Function(x) x.bbAddress.ToLower = toWalletBB.ToLower AndAlso x.network.ToLower = coin.Network.ToLower AndAlso x.CoinCode.ToLower = coin.CoinCode.ToLower AndAlso Not coin.isKdaBlockchain())
            If W IsNot Nothing Then Return W.address
            W = C.Wallets.FirstOrDefault(Function(x) x.bbAddress.ToLower = toWalletBB.ToLower AndAlso x.network.ToLower = coin.Network.ToLower AndAlso (String.IsNullOrEmpty(toWallet) OrElse x.address.ToLower = toWallet.ToLower))
            If W IsNot Nothing Then
                ' Wallet exists but different coin on the same network -> Create same data but new coin
                Dim A = W.App.Clone()
                A.bankID = realToWallet
                If coin.isKdaBlockchain() Then
                    Dim ac = GlobalStaffingCrypto.Crypto.ParseKadenaAddressChain(realToWallet)
                    A.name = $"{A.name} Chain: {ac.Chain}"
                Else
                    A.name = "Storage Wallet " & coin.CoinCode & " (auto)"
                End If

                A.bankName = coin.CoinCode

                Await SaveWallet(C, A, W).ConfigureAwait(False)
                Return A.bankID
            Else
                ' Wallet doesn't exists on target network. Create new wallet on target network
                Dim basket As WalletBasket
                If coin.isbbEthBlockchain OrElse coin.isBtcBlockchain OrElse coin.isEthBlockchain Then
                    basket = Await WalletPoolMgr.GetWalletsAsync(coin).ConfigureAwait(False)
                Else
                    Dim vault As New VaultClient.DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
                    basket = New WalletBasket With {.CreateDate = Now}
                    basket.Wallet = Await GlobalStaffingCrypto.Crypto.CreateWallet(coin, Nothing, CryptoExtDataHelper.CreateExtData(C.Customer)).ConfigureAwait(False)
                    Dim key1 As VaultClient.IStorageKey = vault.AddString(basket.Wallet.privateKey)
                    basket.EncodedKey = key1.EncodedKey
                End If
                W = C.Wallets.FirstOrDefault(Function(x) x.bbAddress.ToLower = toWalletBB.ToLower AndAlso x.App.lockedType = eAppLockType.SubApp)

                If W IsNot Nothing Then
                    Dim A = W.App.Clone()
                    A.bankID = W.App.bankID
                    A.name = "Mining Assets " & coin.CoinCode & " (auto)"
                    A.bankName = coin.CoinCode
                    A.Network = coin.Network
                    A.lockedType = eAppLockType.SubApp
                    A.Tag = "asset"
                    Await SaveWallet(C, A, W).ConfigureAwait(False)
                    Return A.bankID
                End If
                W = C.Wallets.FirstOrDefault(Function(x) x.bbAddress.ToLower = toWalletBB.ToLower)
                If W IsNot Nothing Then
                    Dim A = W.App.Clone(basket)
                    A.name = "Storage Wallet " & coin.CoinCode & " (auto)"
                    A.bankName = coin.CoinCode
                    A.Network = coin.Network
                    Await SaveWallet(C, A, W).ConfigureAwait(False)
                    Return A.bankID
                End If
                Return Nothing
            End If
        ElseIf Not String.IsNullOrEmpty(toWallet) Then
            Dim W = C.Wallets.FirstOrDefault(Function(x) x.address.ToLower = toWallet.ToLower AndAlso x.network.ToLower = coin.Network.ToLower AndAlso x.CoinCode.ToLower = coin.CoinCode.ToLower)
            If W IsNot Nothing Then Return W.address
            W = C.Wallets.FirstOrDefault(Function(x) x.address.ToLower = toWallet.ToLower AndAlso x.network.ToLower = coin.Network.ToLower)
            If W IsNot Nothing Then
                ' Wallet exists but different coin on the same network -> Create same data but new coin
                Dim A = W.App.Clone()
                A.name = "Storage Wallet " & coin.CoinCode & " (auto)"
                A.bankName = coin.CoinCode
                Await SaveWallet(C, A, W).ConfigureAwait(False)
                Return A.bankID
            Else
                ' This is impossible. If we have transaction with the coin and address then we have at least one wallet with the address
                Return Nothing
            End If
        Else
            Return Nothing
        End If
    End Function

    Friend Async Function GetOrCreateKdaWallet(t As TransferEvent, c As CustomerHandler) As Task(Of CustomerAccount)
        Dim ac = GlobalStaffingCrypto.Crypto.ParseKadenaAddressChain(t.To)
        Dim w = c.Wallets.OrderBy(Function(x) x.ID).FirstOrDefault(Function(x) String.Compare(x.network, t.Coin.Network, True) = 0 AndAlso x.address.StartsWith(ac.Address, StringComparison.CurrentCultureIgnoreCase))
        If w Is Nothing Then Return Nothing

        If Not String.IsNullOrEmpty(w.bbAddress) Then
            Dim rwService = ServiceFactory.GetReserveWalletService()
            Dim crw = Await rwService.Find(t.To, t.Coin.CoinCode, t.Coin.Network)
            If crw Is Nothing Then
                crw = Await rwService.CreateWallet(New ReserveWalletInfo With {.ReserveId = c.reserveID, .Address = t.To, .PrivateKeyId = w.PrivateKeyID, .CoinCode = t.Coin.CoinCode, .Network = t.Coin.Network})
            End If

            'Dim newWallet = Await CreateWalletForCoin(t.Coin, w.bbAddress, w.address, t.To).ConfigureAwait(False)
            'we return w.address here, because we want default address (:2), not real, that is in t.To
            'but t.To should be stored in customerReserveWallet (just in case)
            Return New CustomerAccount With {.App = New CustomerApp With {.bankID = w.address}}
        End If

        Dim createdW = Await CreateWalletForCoin(c, t.Coin, w.bbAddress, w.address, t.To)
        Return New CustomerAccount With {.App = New CustomerApp With {.bankID = createdW}}
    End Function
    Private Async Function SaveTransactionDetails(t As TransferEvent, transactionId As Integer) As Task
        Dim coin = t.Coin

        If coin.isWyreBlockchain() OrElse coin.isbbEthBlockchain() Then Return

        Dim pl = ParametersList.Create("transactionID", transactionId) _
            .Add("@txID", t.TxID) _
            .Add("rawTx", "n/a") _
            .Add("toWallet", t.To) _
            .Add("fromCoinCode", coin.CoinCode) _
            .Add("fromAmount", t.Amount) _
            .Add("network", coin.Network) _
            .Add("isGas", 0) _
            .Add("status", eTransactionStatus.Complete) _
            .Add("blockNumber", CLng(t.BlockNumber)) _
            .Add("gasLimit", CLng(t.GasLimit)) _
            .Add("gasPrice", CLng(t.GasPrice)) _
            .Add("nonce", CLng(t.Nonce))


        If t.From.Contains(","c) Then
            pl.Add("fromWallet", "Multiple addresses")
        Else
            pl.Add("fromWallet", t.From)
        End If

        Dim dt = Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spSaveTransactionDetail", pl).ConfigureAwait(False)
    End Function

    Friend Async Function Accounting(CustomerID As Integer, tID As Integer, AmountFiat As Decimal, CoinCode As String, bbCoinCode As String, amount As Decimal, toWallet As CustomerAccount, bbRow As Integer) As Task
        Try
            Await AccountingImp(CustomerID, tID, AmountFiat, CoinCode, bbCoinCode, amount, toWallet, bbRow)
        Catch ex As Exception
            Logger.Info("Accounting", ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingImp(CustomerID As Integer, tID As Integer, AmountFiat As Decimal, CoinCode As String, bbCoinCode As String, amount As Decimal, toWallet As CustomerAccount, bbRow As Integer) As Task
        'ignore read-only wallets
        If String.IsNullOrEmpty(toWallet.PrivateKeyID) AndAlso toWallet.Provider = eNetworkProvider.Blockchain Then Return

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

    Private Async Function CreateServiceFeeTransactionAsync(c As CustomerHandler, ev As TransferEvent, parentTx As Integer) As Task
        SubTask.Enter("CreateServiceFeeTransactionAsync")
        Try
            Dim amount As Decimal = CDec(ev.Amount) / CDec(Math.Pow(10, ev.Coin.Decimals))
            Dim fee As Decimal = Math.Ceiling(amount * c.ServiceFee * 100D / (100D + c.ServiceFee + c.TaxFee)) / 100D 'incoming amount already has fee part of and it shouldn't be taxed
            Dim fromFiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ev.Coin.CoinCode, c.FiatCode, fee).ConfigureAwait(False)

            'Await PendingTransactionHandler.InsertTransactionFeeAsync(CustomerID, parentTx, 0, 0, -fromFiatAmount, GlobalStaffing.eTransactrionFeeType.ServiceFee, "", 0, 0).ConfigureAwait(False)

            'Dim t = Await Crypto.SendAsync(IncomingAddress, PrivateKey, ServiceAddress, ev.Coin, amount)
            'Dim CoinAmount As Decimal = CDec(t.Amount) / CDec(Math.Pow(10, t.Coin.Decimals))
            'Dim toFiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ev.Coin.CoinCode, FiatCode, CoinAmount).ConfigureAwait(False)

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", c.CustomerID))
            pList.Add(New SqlParameter("@fromWallet", c.IncomingAddress))
            pList.Add(New SqlParameter("@toWallet", c.ServiceWallet))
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
            If Not String.IsNullOrEmpty(c.CheckingWallet.bbAddress) Then
                pList.Add(New SqlParameter("@fromWalletBB", c.CheckingWallet.bbAddress))
            End If
            Dim wal = Await WalletPoolMgr.bbWallet(c.ServiceWallet, ev.Coin.CoinCode).ConfigureAwait(False)
            If wal IsNot Nothing AndAlso Not String.IsNullOrEmpty(wal.BBaddress) Then
                pList.Add(New SqlParameter("@toWalletBB", wal.BBaddress))
            End If
            Dim dt As DataTable = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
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
            If Not c.isDisposed Then
                Logger.Log("IncomingTransactionHandler.CreateServiceFeeTransaction", ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function CreateTaxFeeTransactionAsync(c As CustomerHandler, ev As TransferEvent, parentTx As Integer) As Task
        SubTask.Enter("CreateTaxFeeTransactionAsync")
        Try
            Dim amount As Decimal = CDec(ev.Amount) / CDec(Math.Pow(10, ev.Coin.Decimals))
            Dim fee As Decimal = Math.Ceiling(amount * c.TaxFee * 100D / (100D + c.ServiceFee + c.TaxFee)) / 100D 'incoming amount already has fee part of and it shouldn't be taxed
            Dim fromFiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ev.Coin.CoinCode, c.FiatCode, fee).ConfigureAwait(False)
            'Dim t = Await Crypto.SendAsync(IncomingAddress, PrivateKey, ServiceAddress, ev.Coin, amount)

            'Dim CoinAmount As Decimal = CDec(t.Amount) / CDec(Math.Pow(10, t.Coin.Decimals))
            'Dim toFiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ev.Coin.CoinCode, FiatCode, CoinAmount).ConfigureAwait(False)

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", c.CustomerID))
            pList.Add(New SqlParameter("@fromWallet", c.IncomingAddress))
            pList.Add(New SqlParameter("@toWallet", c.ServiceWallet))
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
            If Not String.IsNullOrEmpty(c.CheckingWallet.bbAddress) Then
                pList.Add(New SqlParameter("@fromWalletBB", c.CheckingWallet.bbAddress))
            End If
            Dim wal = Await WalletPoolMgr.bbWallet(c.ServiceWallet, ev.Coin.CoinCode).ConfigureAwait(False)
            If wal IsNot Nothing AndAlso Not String.IsNullOrEmpty(wal.BBaddress) Then
                pList.Add(New SqlParameter("@toWalletBB", wal.BBaddress))
            End If
            Dim dt As DataTable = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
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
            If Not c.isDisposed Then
                Logger.Log("IncomingTransactionHandler.CreateTaxFeeTransaction", ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function CreateKdaConsolidation(c As CustomerHandler, t As TransferEvent, transactionId As Integer, isTransferToBBWallet As Boolean) As Task
        'for now we consolidate only BB wallets
        If Not isTransferToBBWallet Then Return

        Dim ts = ServiceFactory.GetTransactionsService()
        Dim fts = ServiceFactory.GetFinalizationTransactionService()
        Dim acChain = GlobalStaffingCrypto.Crypto.ParseKadenaAddressChain(t.TxID)
        Dim acAddress = GlobalStaffingCrypto.Crypto.ParseKadenaAddressChain(t.To)

        If acChain.Chain = GlobalStaffingCrypto.Crypto.DefaultKDAChain.ToString() Then Return

        'for bb wallet we replaced chainId in t.To, so now we extract original address from t.To and original chainId from t.TxID (as it contains original :XX) and reconstruct real address:chain
        Dim originalTo = $"{acAddress.Address}:{acChain.Chain}"
        Dim dstAddress = $"{acAddress.Address}:{GlobalStaffingCrypto.Crypto.DefaultKDAChain}"
        'if this is a transfer to bbWallet, consolidate to preferred wallet
        If isTransferToBBWallet Then
            Dim prefWallet = Await ReservePoolMgr.GetPreferredPoolWallet(c.reserveID, t.Coin.CoinCode, t.Coin.Network)
            dstAddress = prefWallet.address
        End If

        Dim childTxs = Await ts.FindTransactionsByParentId(transactionId)
        Dim ctxs = childTxs.Where(Function(x) x.type = eTransactionType.Consolidation)

        If ctxs.Any() Then
            Return
        End If

        Dim dt = (Await SessionBasket.ProfilesForCustomerAsync(c.CustomerID)).Tables(0)
        Dim rows As DataRow() = dt.Select("incomingTransfer = 1 and locked = 1")
        Dim profileId = GlobalStaffing.Common.ConvertInteger(rows(0)("id"))
        Dim consCustomerId = c.CustomerID

        If isTransferToBBWallet Then
            profileId = ReservePoolMgr.GetConsolidationDestinationProfileID(c.reserveID)
            consCustomerId = ReservePoolMgr.GetConsolidationCustomerId(c.reserveID)
        End If

        Dim pl1 = ParametersList.Create("id", 0) _
            .Add("customerID", consCustomerId) _
            .Add("type", eTransactionType.Consolidation) _
            .Add("destinationProfileID", profileId) _
            .Add("fromWallet", originalTo) _
            .Add("toWallet", dstAddress) _
            .Add("fromCoinCode", t.Coin.CoinCode) _
            .Add("toCoinCode", t.Coin.CoinCode) _
            .Add("fromNetwork", t.Coin.Network) _
            .Add("network", t.Coin.Network) _
            .Add("transactionSpeeed", eTransferSpeed.Immediate) _
            .Add("fromAmount", -100) _
            .Add("fromAmountFixed", True) _
            .Add("createBy", DBNull.Value) _
            .Add("confirmStatus", eTransactionStatus.Pending) _
            .Add("parentTransactionId", transactionId) _
            .Add("notes", $"wallet consolidation for KDA")

        Dim dtTx = Await ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1.ToArray())
        Dim ctId = dtTx.Rows(0).Field(Of Integer)("id")

        Logger.Info($"CreateKdaConsolidation", $"Created KDA consolidation. Incoming Id: {transactionId}, CtId: {ctId}")
    End Function

    Private Async Function CreateWyreConsolidation(c As CustomerHandler, t As TransferEvent, transactionId As Integer) As Task
        Dim customerId = ReservePoolMgr.GetConsolidationCustomerId()

        'if we already processed this tx, exit
        Dim childTxs = Await FindTransactionsByParentId(transactionId, customerId)
        If childTxs.Any(Function(x) x.type = eTransactionType.Consolidation) Then Return

        Dim dstProfileId = ReservePoolMgr.GetConsolidationDestinationProfileID()
        Dim dstAcc = Await GetWyreMasterAcc(c)

        Dim pl1 = ParametersList.Create("id", 0) _
           .Add("customerID", customerId) _
           .Add("type", eTransactionType.Consolidation) _
           .Add("destinationProfileID", dstProfileId) _
           .Add("fromWallet", t.To) _
           .Add("toWallet", dstAcc) _
           .Add("fromCoinCode", t.Coin.CoinCode) _
           .Add("toCoinCode", t.Coin.CoinCode) _
           .Add("fromNetwork", t.Coin.Network) _
           .Add("network", t.Coin.Network) _
           .Add("transactionSpeeed", eTransferSpeed.Immediate) _
           .Add("fromAmount", t.Amount / CDec(Math.Pow(10, t.Coin.Decimals))) _
           .Add("fromAmountFixed", True) _
           .Add("createBy", DBNull.Value) _
           .Add("confirmStatus", eTransactionStatus.Pending) _
           .Add("parentTransactionId", transactionId) _
           .Add("notes", $"wallet consolidation for WYRE")

        Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pl1).ConfigureAwait(False)
        Dim txId = dt.Rows(0).Field(Of Integer)("id")
        Logger.Info($"CreateWyreConsolidations", $"Created WYRE consolidation. IncomingTx: {t.TxID}, TxId: {txId}")
    End Function
    Private Async Function GetWyreMasterAcc(c As CustomerHandler) As Task(Of String)
        If wyreMasterAcc IsNot Nothing Then
            Return wyreMasterAcc
        End If

        wyreMasterAcc = Await GlobalStaffingCrypto.Crypto.GetWyreMasterAccConsolidationAddress(CryptoExtDataHelper.CreateExtData(c.Customer))
        Return wyreMasterAcc
    End Function

    Private Async Function FindTransactionsByParentId(parentId As Integer, customerId As Integer) As Task(Of List(Of Transaction))
        Dim ds = Await GlobalStaffing.DB.ExecuteDSAsyncV2(CN, "spGetTransactions", ParametersList.Create("parentTransactionID", parentId) _
            .Add("customerID", customerId) _
            .Add("type", -1)).ConfigureAwait(False)
        Dim tx = ds.Tables(0).Select().Select(Function(x) New Transaction(CN, x)).ToList()
        Return tx
    End Function

    Private Async Function SaveWallet(C As CustomerHandler, A As CustomerApp, W As CustomerAccount) As Task
        'Save app, then account, then add new wallet to Wallets
        Dim pl As New List(Of SqlParameter)
        pl.Add(New SqlParameter("@id", A.ID))
        pl.Add(New SqlParameter("@customerID", A.customerID))
        pl.Add(New SqlParameter("@name", A.name))
        pl.Add(New SqlParameter("@updateBy", DBNull.Value))
        pl.Add(New SqlParameter("@groupID", DBNull.Value)) ' let it create new one
        pl.Add(New SqlParameter("@recreateInterval", A.recreateInterval))
        pl.Add(New SqlParameter("@secretKeyID", A.secretKeyID))
        If Not String.IsNullOrEmpty(A.signerKeyID) Then pl.Add(New SqlParameter("@signerKeyID", A.signerKeyID))
        pl.Add(New SqlParameter("@bankID", A.bankID))
        pl.Add(New SqlParameter("@bankName", A.bankName))
        pl.Add(New SqlParameter("@autoreplenish", A.autoReplinish))
        pl.Add(New SqlParameter("@locked", A.locked))
        pl.Add(New SqlParameter("@lockedType", A.lockedType))
        pl.Add(New SqlParameter("@network", A.Network))
        pl.Add(New SqlParameter("@useIntermediate", A.useIntermediate))
        pl.Add(New SqlParameter("@clearGas", A.clearGas))
        If A.bbWallet <> "" Then pl.Add(New SqlParameter("@BBwallet", A.bbWallet))
        If A.bbSecretKeyID <> "" Then pl.Add(New SqlParameter("@bbSecretKeyID", A.bbSecretKeyID))
        'If A.forwardToGroupID > 0 Then pl.Add(New SqlParameter("@forwardToGroupID", A.forwardToGroupID))
        pl.Add(New SqlParameter("@providerId", A.Provider))
        pl.Add(New SqlParameter("@providerData", A.ProviderData))
        pl.Add(New SqlParameter("@tag", A.Tag))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pl.ToArray).ConfigureAwait(False)
        A.groupID = CInt(DT.Rows(0)("groupID"))
        A.ID = CInt(DT.Rows(0)("ID"))

        Dim accName = A.name.Replace(" (auto)", "")
        pl.Clear()
        pl.Add(New SqlParameter("@id", -1))
        pl.Add(New SqlParameter("@customerID", C.CustomerID))
        pl.Add(New SqlParameter("@typeID", If(W.typeID = eAccountType.IncomeWallet, eAccountType.StorageWallet, W.typeID)))
        pl.Add(New SqlParameter("@name", accName))
        pl.Add(New SqlParameter("@appID", A.ID))
        If W.investAPR > 0 Then pl.Add(New SqlParameter("@investAPR", W.investAPR))
        If W.autoInvest Then pl.Add(New SqlParameter("@autoInvest", W.autoInvest))
        If W.favorite Then pl.Add(New SqlParameter("@favorite", W.favorite))
        If W.checkBalance Then pl.Add(New SqlParameter("@checkBalance", W.checkBalance))
        pl.Add(New SqlParameter("@updateBy", 1))
        DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccount", pl.ToArray).ConfigureAwait(False)
        Dim newID = CInt(DT.Rows(0)("id"))
        C.Wallets.Add(New CustomerAccount With {
                        .App = A,
                        .autoInvest = W.autoInvest,
                        .checkBalance = W.checkBalance,
                        .favorite = W.favorite,
                        .ID = newID,
                        .investAPR = W.investAPR,
                        .name = accName,
                        .typeID = If(W.typeID <> eAccountType.IncomeWallet, W.typeID, eAccountType.StorageWallet),
                        .customerID = C.CustomerID,
                        .appID = A.ID,
                        .appGroupID = A.groupID,
                        .CoinCode = A.bankName
})
        SessionBasket.Apps(C.CustomerID) = Nothing

    End Function

    Private Async Function LoadEvents() As Task
        Await EventsSync.WaitAsync().ConfigureAwait(False)
        Try
            If Events Is Nothing Then
                Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransferEvents", {}).ConfigureAwait(False)
                Dim allCoins = Await SessionBasket.AllCoins().ConfigureAwait(False)

                Events = dt.Select().Select(Function(x) New TransferEvent() With {
                    .ID = GlobalStaffing.Common.ConvertLong(x("id")),
                    .Amount = GlobalStaffing.Common.ConvertDecimal(x("amount")),
                    .BlockDate = GlobalStaffing.Common.ConvertDate(x("blockDate")),
                    .BlockNumber = GlobalStaffing.Common.ConvertLong(x("blockNum")),
                    .Coin = allCoins.FindCoin(GlobalStaffing.Common.ConvertString(x("coinCode")), GlobalStaffing.Common.ConvertString(x("network"))),
                    .From = GlobalStaffing.Common.ConvertString(x("fromAddress")),
                    .GasLimit = GlobalStaffing.Common.ConvertLong(x("gasLimit")),
                    .GasPrice = GlobalStaffing.Common.ConvertLong(x("gasPrice")),
                    .Nonce = GlobalStaffing.Common.ConvertLong(x("nonce")),
                    .[To] = GlobalStaffing.Common.ConvertString(x("toAddress")),
                    .TxID = GlobalStaffing.Common.ConvertString(x("txID")),
                    .LogIndex = GlobalStaffing.Common.ConvertInteger(x("logIndex")),
                    .CustomerID = GlobalStaffing.Common.ConvertInteger(x("customerID"))
                }).ToList()
            End If
            workingEvents = New List(Of TransferEvent)(Events)
        Finally
            EventsSync.Release()
        End Try
    End Function

    Public Async Function RemoveEvent(T As TransferEvent) As Task
        Await EventsSync.WaitAsync().ConfigureAwait(False)
        Try
            SavedEvents.Add($"{T.TxID.ToLower}-{T.To.ToLower()}-{T.LogIndex}-{T.BlockHash}")
            If Events IsNot Nothing Then
                Events.Remove(T)
            End If
        Finally
            EventsSync.Release()
        End Try

        Dim pList As New List(Of SqlParameter) From {
            New SqlParameter("@id", T.ID),
            New SqlParameter("@txID", DBNull.Value)
        }
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransferEvent", pList.ToArray()).ConfigureAwait(False)
    End Function

End Class
