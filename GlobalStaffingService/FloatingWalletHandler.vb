Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto

Public Class FloatingWalletHandler

    Public Shared LastRun As DateTime = DateTime.MinValue

    Public Shared Async Function RunAsync() As Task
        Try
            If (Now - LastRun).TotalHours >= 1 Then
                LastRun = Now
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim ds As DataSet
                If System.Reflection.Assembly.GetEntryAssembly().GetName().Name = "Tester" Then
                    ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0), New SqlParameter("@id", 40)}).ConfigureAwait(False)
                Else
                    ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0)}).ConfigureAwait(False)
                End If
                ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
                ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
                For Each R As DataRow In ds.Tables(0).Select("isnull(runBatch,0)=0 and activeStatus=1")
                    Dim CustomerID = GlobalStaffing.Common.ConvertInteger(R("id"))
                    Dim allowGasReplenish = GlobalStaffing.Common.ConvertBoolean(R("allowGasReplenish"))
                    Dim FiatCode As String = GlobalStaffing.Common.ConvertString(R("fiatCode"))
                    Dim dsPlaids = GlobalStaffing.SessionBasket.Plaids(CustomerID)
                    Dim Plaids = dsPlaids.Tables(1).Select.Select(Function(x) New PlaidAccount(x)).ToList()
                    'PlaidTokens = dsPlaids.Tables(0).Select.Select(Function(x) New PlaidToken(x, Plaids)).ToList()
                    Dim Apps = GlobalStaffing.SessionBasket.Apps(CustomerID).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
                    Dim Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .Network = Row("network").ToString, .isCredit = GlobalStaffing.Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = GlobalStaffing.Common.ConvertInteger(Row("creditCustomerID"))}).ToList()
                    Dim Wallets = R.GetChildRows("CustomerAccounts").Select(Function(Row) New CustomerAccount(Row, Apps, Plaids)).ToList()
                    Service1.IncrementWorkingThreads(CustomerID)
                    Service1.DecrementWorkingThreads(CustomerID) ' increment then decrement. Need this to ensure entry for the customer will exists when I set pause on the customer

                    Dim badWallets = Wallets.Where(Function(x) x.App Is Nothing).ToList
                    For Each W In badWallets
                        HandlerBase.Logger.Log("FloatingWalletHandler.RunAsync", New Exception("Missing app. Wallet: " & W.ID & " appID: " & W.appID & " groupID: " & W.appGroupID))
                    Next

                    Dim Wal = Wallets.FirstOrDefault(Function(x) x.typeID = eAccountType.IncomeWallet)
                    If Wal?.App IsNot Nothing Then
                        If Wal.App.isMultisig AndAlso String.IsNullOrEmpty(Wal.App.signerKeyID) Then
                            Dim coin = Coins.FindCoin(Wal.CoinCode, Wal.network)
                            If coin IsNot Nothing Then
                                Try
                                    Dim wallet As GlobalStaffing.WalletBasket = Await GlobalStaffing.WalletPoolMgr.GetWalletsAsync(coin).ConfigureAwait(False)
                                    Dim contract = Await GlobalStaffingCrypto.Crypto.CreateMultisigWalletAsync(Wal.PrivateKey, wallet.Address, Wal.CoinCode, Nothing).ConfigureAwait(False)
                                    If Not String.IsNullOrEmpty(contract) Then
                                        Wal.App.signerKeyID = wallet.EncodedKey
                                        Dim pList As New List(Of SqlParameter)
                                        pList.Add(New SqlParameter("@id", Wal.App.ID))
                                        pList.Add(New SqlParameter("@customerID", Wal.App.customerID))
                                        pList.Add(New SqlParameter("@groupID", Wal.App.groupID))
                                        pList.Add(New SqlParameter("@signerKeyID", wallet.EncodedKey))
                                        pList.Add(New SqlParameter("@bankID", contract))
                                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pList.ToArray()).ConfigureAwait(False)
                                        SessionBasket.Apps(Wal.App.customerID) = Nothing

                                        Dim fromAddress As String = GlobalStaffingCrypto.Crypto.GetWalletAddress(Wal.PrivateKey, coin)
                                        Dim balance = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(fromAddress, coin).ConfigureAwait(False)

                                        Dim te = Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, fromAddress, Wal.PrivateKey, Nothing, Wal.PrivateKeyID, Nothing, contract, coin, balance, Nothing, Nothing, False, True, "float" & Wal.App.ID & coin.CoinCode)
                                        If te.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te.TxID) Then
                                            HandlerBase.Logger.Log("FloatingWalletHandler.RunAsync", New Exception("Failed to send coins to Multisig. Customer: " + CustomerID.ToString() + ", appID: " + Wal.App.ID.ToString(), te.LastError))
                                        End If
                                    End If
                                Catch ex As Exception
                                    HandlerBase.Logger.Log("FloatingWalletHandler.RunAsync", New Exception("Failed to switch to Multisig. Customer: " + CustomerID.ToString() + ", appID: " + Wal.App.ID.ToString(), ex))
                                End Try
                            End If
                        ElseIf Not Wal.App.isMultisig AndAlso Not String.IsNullOrEmpty(Wal.App.signerKeyID) Then
                        End If
                    End If

                    If (Wallets.Exists(Function(x) x.App IsNot Nothing AndAlso x.App.recreateInterval > 0)) Then
                        Service1.CustomerSetPause(CustomerID, True)
                        Try
                            Dim start = Now
                            While Service1.CustomerThreads(CustomerID) <> 0
                                Await Task.Delay(500)
                                If (Now - start).TotalSeconds > 60 Then
                                    Dim logText = String.Join(vbCrLf & vbTab, HandlerBase.TaskList.ToArray.Where(Function(x) x.CustomerID = CustomerID AndAlso x.EndTime = DateTime.MinValue).Select(Function(y) y.TaskName + " started at " + y.StartTime.ToString("yyyy-MM-dd HH:mm:ss.fff") + ": " + y.SubTask.ToString()))
                                    HandlerBase.Logger.Log("FloatingWalletHandler.RunAsync", New Exception("Failed to pause customer " + CustomerID.ToString() + " " + logText))
                                    Service1.CustomerSetPause(CustomerID, False)
                                    Continue For
                                End If
                            End While

                            Dim walletsToProcess As List(Of CustomerAccount) = Wallets.Where(Function(x) (x.typeID = eAccountType.IncomeWallet OrElse x.typeID = eAccountType.StorageWallet) _
                                                                                AndAlso x.App IsNot Nothing _
                                                                                AndAlso x.App.recreateInterval > 0 _
                                                                                AndAlso x.App.createDate.AddDays(x.App.recreateInterval) <= Now _
                                                                                AndAlso x.App.recreateCheckDate.AddDays(1) <= Now).ToList

                            If walletsToProcess.Count = 0 Then
                                Continue For
                            End If

                            If GlobalStaffing.SessionBasket.LoggedInIntoCustomer(CustomerID).Count > 0 Then
                                Continue For
                            End If


                            Dim newApps = New List(Of CustomerApp)
                            Dim balances As New Dictionary(Of String, Decimal)

                            For Each W In walletsToProcess
                                Dim coin = Coins.FindCoin(W.CoinCode, W.network)
                                Dim Balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.address, coin).ConfigureAwait(False))
                                Dim fiatBalance As Decimal = 0

                                If Balance > 0 Then
                                    fiatBalance = Await CoinRates.GetAmountFromCoinAsync(coin.CoinCode, FiatCode, Balance / CDec(Math.Pow(10, coin.Decimals))).ConfigureAwait(False)
                                End If

                                If fiatBalance < 10 Then
                                    Dim params As New List(Of SqlParameter)
                                    params.Add(New SqlParameter("@id", W.App.ID))
                                    params.Add(New SqlParameter("@customerID", W.App.customerID))
                                    params.Add(New SqlParameter("@groupID", W.App.groupID))
                                    params.Add(New SqlParameter("@recreateCheckDate", Now))
                                    Await DB.ExecuteDTAsync(CN, "spSaveCustomerApp", params.ToArray).ConfigureAwait(False)

                                    Continue For
                                End If

                                balances.Add(W.address, Balance)

                                Dim newW As GlobalStaffing.WalletBasket = Await GlobalStaffing.WalletPoolMgr.GetWalletsAsync(coin)
                                Dim newApp As CustomerApp = W.App.Clone(newW)
                                Dim pList As New List(Of SqlParameter)
                                pList.Add(New SqlParameter("@id", newApp.ID))
                                pList.Add(New SqlParameter("@customerID", newApp.customerID))
                                pList.Add(New SqlParameter("@name", newApp.name))
                                pList.Add(New SqlParameter("@updateBy", DBNull.Value))
                                pList.Add(New SqlParameter("@groupID", newApp.groupID))
                                pList.Add(New SqlParameter("@recreateInterval", newApp.recreateInterval))
                                pList.Add(New SqlParameter("@secretKeyID", newApp.secretKeyID))
                                If Not String.IsNullOrEmpty(newApp.signerKeyID) Then pList.Add(New SqlParameter("@signerKeyID", newApp.signerKeyID))
                                pList.Add(New SqlParameter("@bankID", newApp.bankID))
                                pList.Add(New SqlParameter("@bankName", newApp.bankName))
                                pList.Add(New SqlParameter("@autoreplenish", newApp.autoReplinish))
                                pList.Add(New SqlParameter("@locked", newApp.locked))
                                pList.Add(New SqlParameter("@network", newApp.Network))
                                pList.Add(New SqlParameter("@useIntermediate", newApp.useIntermediate))
                                pList.Add(New SqlParameter("@clearGas", newApp.clearGas))
                                If newApp.bbWallet <> "" Then pList.Add(New SqlParameter("@BBwallet", newApp.bbWallet))
                                If newApp.bbSecretKeyID <> "" Then pList.Add(New SqlParameter("@bbSecretKeyID", newApp.bbSecretKeyID))
                                'If newApp.forwardToGroupID > 0 Then pList.Add(New SqlParameter("@forwardToGroupID", newApp.forwardToGroupID))


                                'If newApp.InvestTypeID > 0 Then
                                '    pList.Add(New SqlParameter("@investTypeID", newApp.InvestTypeID))
                                '    pList.Add(New SqlParameter("@investAccountID", newApp.InvestAccountID))
                                '    pList.Add(New SqlParameter("@investAccessKey", newApp.InvestAccessKey))
                                '    pList.Add(New SqlParameter("@investSecretKeyID", newApp.InvestSecretKeyID))
                                '    pList.Add(New SqlParameter("@investUsername", newApp.InvestUsername))
                                '    pList.Add(New SqlParameter("@investPassword", newApp.InvestPassword))
                                'End If
                                Dim DT = Await DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pList.ToArray).ConfigureAwait(False)
                                newApp.ID = DT.Rows(0)("id")
                                newApps.Add(newApp)
                            Next

                            If newApps.Count > 0 Then
                                SessionBasket.Apps(CustomerID) = Nothing
                            End If

                            For Each W In walletsToProcess
                                If balances.ContainsKey(W.address) = False Then
                                    Continue For
                                End If

                                W.App.archiveDate = Now
                                Dim pList As New List(Of SqlParameter)
                                pList.Add(New SqlParameter("@id", W.App.ID))
                                pList.Add(New SqlParameter("@customerID", W.App.customerID))
                                pList.Add(New SqlParameter("@groupID", W.App.groupID))
                                pList.Add(New SqlParameter("@archiveDate", W.App.archiveDate))
                                Dim DT = Await DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pList.ToArray).ConfigureAwait(False)

                                Dim newApp As CustomerApp = newApps.FirstOrDefault(Function(x) x.name = W.App.name AndAlso x.groupID = W.App.groupID)
                                Dim coin = Coins.FindCoin(W.CoinCode, W.network)
                                Dim balance As Decimal = balances.Item(W.address)
                                Dim gasUsedFiat As Decimal = 0

                                If coin.CoinCode.ToLower = "eth" Then
                                    balance -= CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fastest") * GasMgr.GetGasMultiplier(coin))
                                    gasUsedFiat += CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fastest")) * GasMgr.GetGasMultiplier(coin)
                                ElseIf coin.CoinCode.ToLower <> "btc" Then
                                    If allowGasReplenish Then
                                        Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(R("themeURL").ToString, Nothing, 0, 0, 0, PendingTransactionHandler.EthReplenishment, W.address, FiatCode, 0, coin, "", False, Apps).ConfigureAwait(False)
                                        If String.IsNullOrEmpty(id) Then
                                            Continue For
                                        End If
                                    End If
                                    gasUsedFiat += CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fastest")) * GasMgr.GetGasMultiplier(coin)
                                Else
                                    gasUsedFiat += CDec(Bitcoin.RecommendedFeeRate("fastest")) * GasMgr.GetGasMultiplier(coin)
                                End If
                                Dim te = Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, W.address, W.PrivateKey, W.SignerKey, W.PrivateKeyID, W.SignerKeyID, newApp.bankID, coin, balance, "fastest", Nothing, False, True, "float" & newApp.ID).ConfigureAwait(False)
                                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                                    HandlerBase.Logger.Log("FloatingWalletHandler.RunAsync funds wallet: " & W.address, New Exception("Error on process transaction wallet/wallet in SendAsync", te?.LastError))
                                    Continue For
                                End If
                                Dim txID As String = te.TxID

                                Dim Profile As DataRow = (Await SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)).Tables(0).Select("incomingTransfer=1", "id")(0)
                                balance = balance / CDec(Math.Pow(10, coin.Decimals))
                                pList.Clear()
                                pList.Add(New SqlParameter("@id", -1))
                                pList.Add(New SqlParameter("@customerID", CustomerID))
                                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Unknown))
                                pList.Add(New SqlParameter("@confirmDate", Now))
                                pList.Add(New SqlParameter("@fromWallet", W.address))
                                pList.Add(New SqlParameter("@toWallet", newApp.bankID))
                                pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                                pList.Add(New SqlParameter("@toCoinCode", coin.CoinCode))
                                pList.Add(New SqlParameter("@fromAmount", balance))
                                pList.Add(New SqlParameter("@toAmount", balance))
                                pList.Add(New SqlParameter("@txID", txID))
                                pList.Add(New SqlParameter("@type", eTransactionType.Transfer))
                                pList.Add(New SqlParameter("@destinationProfileID", Profile("id")))
                                pList.Add(New SqlParameter("@fromAmountFiat", 0))
                                pList.Add(New SqlParameter("@toAmountFiat", 0))
                                pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                                pList.Add(New SqlParameter("@fromNetwork", coin.Network))
                                pList.Add(New SqlParameter("@network", coin.Network))
                                pList.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
                                DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                                Dim transactionID As Integer = DT.Rows(0)("id")

                                Dim T As New Transaction With {.id = transactionID, .Details = New List(Of TransactionDetail)}


                                If coin.CoinCode.ToLower <> "eth" AndAlso coin.CoinCode.ToLower <> "btc" Then  'take gas
                                    coin = PendingTransactionHandler.ethcoin
                                    balance = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.address, coin).ConfigureAwait(False) - GlobalStaffingCrypto.Crypto.RecommendedGasPrice("average") * GasMgr.GetGasMultiplier(coin)
                                    If balance > 0 Then
                                        te = Await PendingTransactionHandler.SendAsync(CN, T, 0, 0, 0, W.address, W.PrivateKey, W.SignerKey, W.PrivateKeyID, W.SignerKeyID, newApp.bankID, coin, balance, "average", Nothing, True, True).ConfigureAwait(False)
                                        If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                                            If te.LastError.ToString.Contains("insufficient funds for gas") Then
                                                balance = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.address, coin).ConfigureAwait(False) - GlobalStaffingCrypto.Crypto.RecommendedGasPrice("average") * GasMgr.GetGasMultiplier(coin)
                                                te = Await PendingTransactionHandler.SendAsync(CN, T, 0, 0, 0, W.address, W.PrivateKey, W.SignerKey, W.PrivateKeyID, W.SignerKeyID, newApp.bankID, coin, balance, "average", Nothing, True, True).ConfigureAwait(False)
                                                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                                                    HandlerBase.Logger.Log("FloatingWalletHandler.RunAsync eth wallet: " & W.address & " / amount: " & balance, New Exception("Error on process transaction wallet/wallet in SendAsync", te?.LastError))
                                                End If
                                            End If
                                        End If
                                        gasUsedFiat += CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("average")) * GasMgr.GetGasMultiplier(coin)
                                    End If
                                End If

                                If coin.CoinCode.ToLower = "btc" Then
                                    gasUsedFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("btc", FiatCode, gasUsedFiat).ConfigureAwait(False)
                                Else
                                    gasUsedFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, gasUsedFiat / CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))).ConfigureAwait(False)
                                End If
                                Dim gasUsedFiatWithProfit = Math.Ceiling((1 + (gasUsedFiat * 1.5)) * 100) / 100
                                Await PendingTransactionHandler.InsertTransactionFeeAsync(W.App.customerID, transactionID, 0, -gasUsedFiat, -gasUsedFiatWithProfit, 1, txID, 0, W.appGroupID).ConfigureAwait(False)

                                If W.typeID <> eAccountType.IncomeWallet Then 'keep status as 0 so it will not be counted toward available balance
                                    pList.Clear()
                                    pList.Add(New SqlParameter("@id", transactionID))
                                    pList.Add(New SqlParameter("@customerID", CustomerID))
                                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                                    pList.Add(New SqlParameter("@confirmDate", Now))
                                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                                End If
                            Next
                            If walletsToProcess.Count > 0 Then
                                SessionBasket.Apps(CustomerID) = Nothing
                            End If

                        Finally
                            Service1.CustomerSetPause(CustomerID, False)
                        End Try
                    End If
                Next

            End If
        Catch ex As Exception
            HandlerBase.Logger.Log("FloatingWalletHandler.RunAsync", ex)
        End Try
    End Function

    Private Shared Function GetNewWallet(W As CustomerAccount) As NewWallet
        Dim coinCode = W.App.bankName
        Dim walletAppID = W.App.ID
        Return GlobalStaffingCrypto.Crypto.CreateWallet(New CryptoCoin With {.CoinCode = coinCode, .Network = W.App.Network}).GetAwaiter.GetResult
    End Function
End Class
