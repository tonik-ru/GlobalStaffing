Imports Nethereum.Hex.HexConvertors.Extensions
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports System.Data.SqlClient
Imports System.Threading

<WorkingPeriod(60)>
Public Class ArchiveAppHandler
    Inherits HandlerBase

    Protected Shared CheckAllDic As New Dictionary(Of Integer, DateTime)

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try

            Dim currentAppID As Integer
            If Not GasPriceHandler.GasPriceReady OrElse Customer.ActiveStatus <> Customer.eActiveStatus.Active Then Return
            Try
                Dim grpList = Wallets.Select(Function(x) x.appGroupID).ToList
                Dim coins = Me.Coins.Where(Function(x) x.CoinCode.ToLower = "usdc" Or x.CoinCode.ToLower = "eth").ToList 'TODO ask If we need another eth coins then change to isETHBlockchain
                Dim addresses As New List(Of String)

                Dim a = Apps.Where(Function(x) x.Archives.Count > 0 AndAlso x.bankName.ToLower <> "btc" AndAlso grpList.Contains(x.groupID) AndAlso String.IsNullOrEmpty(x.bbWallet)).
                    Select(Function(z)
                               Dim list As New List(Of String)
                               list.Add(z.bankID)
                               list.AddRange(z.Archives.Select(Function(y) y.bankID))
                               Return list
                           End Function).ToList
                a.ForEach(Sub(x) addresses.AddRange(x))

                If addresses.Count = 0 Then
                    Return
                End If

                Dim params As New List(Of SqlParameter)
                Dim aLastBlock As ULong = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(coins.First).ConfigureAwait(False)
                Dim activeWallets As List(Of String) = Await GlobalStaffingCrypto.Crypto.GetActiveWalletsAsync(addresses, ArchiveLastBlock, aLastBlock).ConfigureAwait(False)
                Dim CheckAll As Boolean = False
                Dim resetBlock As Boolean = False
                Dim CheckAllDate As DateTime
                SyncLock CheckAllDic
                    If Not CheckAllDic.TryGetValue(CustomerID, CheckAllDate) Then
                        CheckAllDate = DateTime.MinValue
                        CheckAllDic(CustomerID) = CheckAllDate
                    End If
                End SyncLock
                If CheckAllDate.AddDays(1) < Now Then CheckAll = True

                For Each toApp In Apps.Where(Function(x) x.Provider = eNetworkProvider.Blockchain AndAlso x.Archives.Count > 0 AndAlso x.bankName.ToLower <> "btc" AndAlso grpList.Contains(x.groupID))
                    For Each App In toApp.Archives.Where(Function(x) Not String.IsNullOrEmpty(x.secretKeyID) AndAlso x.Provider = eNetworkProvider.Blockchain)
                        If CheckAll OrElse activeWallets.FirstOrDefault(Function(x) String.Compare(App.bankID, x, True) = 0) IsNot Nothing Then
                            currentAppID = App.ID
                            Dim transfered As New Dictionary(Of String, Decimal)
                            params.Clear()
                            For Each coin In coins.Where(Function(x) x.isEthBlockchain()).OrderBy(Function(x) If(x.CoinCode.ToLower = "eth", "ZZZZZZZZZ", x.CoinCode)) 'make sure ETH will be last one processed
                                Dim Balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(App.bankID, coin).ConfigureAwait(False))
                                If Balance = 0 Then
                                    Continue For
                                End If
                                Dim fiatBalance = Await CoinRates.GetAmountFromCoinAsync(coin.CoinCode, FiatCode, Balance / CDec(Math.Pow(10, coin.Decimals))).ConfigureAwait(False)
                                If fiatBalance > 1 Then
                                    Dim gasUsedFiat As Decimal = 0
                                    Dim txID As String = ""
                                    Dim ethRepl = ReplenishmentHandler.GetReplenishmentForNetwork(Me.Customer.themeURL, CryptoCoin.NetworkEth, eReplenishmentType.Regular)

                                    If coin.CoinCode.ToLower = "eth" Then
                                        Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(App.bankID, PendingTransactionHandler.ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))
                                        If ethBalance > 0 Then
                                            fiatBalance = Await CoinRates.GetAmountFromCoinAsync("ETH", FiatCode, ethBalance).ConfigureAwait(False)
                                            If fiatBalance > 2 Then
                                                Dim gasPrice = CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast")) / CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))
                                                Dim ethValue = 21000 * gasPrice
                                                ethBalance -= ethValue
                                                If GlobalStaffingCrypto.Crypto.GetWalletAddress(toApp.SecretKey, coin).HexToByteArray().ToHex(False) <> toApp.bankID.HexToByteArray().ToHex(False) Then
                                                    Throw New AddressChangeAttackException($"AppID={toApp.ID.ToString()}")
                                                End If

                                                If toApp.bankName.ToLower = "eth" Then
                                                    Dim TE = Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, App.bankID, App.SecretKey, App.SignerKey, App.secretKeyID, App.signerKeyID, toApp.bankID, PendingTransactionHandler.ethcoin, ethBalance * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals)), "fast", Nothing, False, True, "archive" & App.ID & coin.CoinCode).ConfigureAwait(False)
                                                    If TE.LastError IsNot Nothing OrElse String.IsNullOrEmpty(TE.TxID) Then
                                                        Throw New Exception("Error transfering from archive " & App.bankID & " to " & toApp.bankID, TE.LastError)
                                                    End If
                                                    txID = TE.TxID
                                                    gasUsedFiat += CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast")) * GasMgr.GasMultipier(coin.CoinCode)
                                                    transfered(coin.CoinCode) = fiatBalance
                                                    resetBlock = True
                                                Else 'give back to replenishment
                                                    Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, App.bankID, App.SecretKey, App.SignerKey, App.secretKeyID, App.signerKeyID, ethRepl.FromAddress, PendingTransactionHandler.ethcoin, ethBalance * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals)), "fast", Nothing, True, True, "archive" & App.ID & coin.CoinCode).ConfigureAwait(False)
                                                End If

                                                If params.Count = 0 Then
                                                    params.Add(New SqlParameter("@archiveLastTransferDate", Now))
                                                End If
                                            End If
                                        End If
                                    ElseIf coin.CoinCode.ToLower = "btc" Then
                                        gasUsedFiat += CDec(Bitcoin.RecommendedFeeRate("fastest")) * GasMgr.GasMultipier(coin.CoinCode)
                                        'TODO .. missing code
                                    Else
                                        Dim gasPrice = CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast")) / CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))
                                        Dim ethValue = 100000 * gasPrice
                                        Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(App.bankID, PendingTransactionHandler.ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))
                                        If ethBalance < ethValue Then
                                            Dim ethAmount = Await CoinRates.GetAmountFromFiatAsync("ETH", FiatCode, ethRepl.AmountFiat).ConfigureAwait(False) * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))
                                            If GlobalStaffingCrypto.Crypto.GetWalletAddress(App.SecretKey, coin).HexToByteArray().ToHex(False) <> App.bankID.HexToByteArray().ToHex(False) Then
                                                Throw New AddressChangeAttackException($"AppID={App.ID.ToString()}")
                                            End If
                                            gasUsedFiat += CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast")) * GasMgr.GasMultipier(coin.CoinCode)
                                            Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Me.Customer.themeURL, Nothing, 0, 0, 0, PendingTransactionHandler.EthReplenishment, App.bankID, FiatCode, 0, coin, "", True).ConfigureAwait(False)
                                            If String.IsNullOrEmpty(id) Then
                                                Return
                                            End If
                                        End If

                                        If GlobalStaffingCrypto.Crypto.GetWalletAddress(toApp.SecretKey, coin).HexToByteArray().ToHex(False) <> toApp.bankID.HexToByteArray().ToHex(False) Then
                                            Throw New AddressChangeAttackException($"AppID={toApp.ID.ToString()}")
                                        End If
                                        gasUsedFiat += CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast")) * GasMgr.GasMultipier(coin.CoinCode)
                                        Dim TE = Await PendingTransactionHandler.SendAsync(CN, Nothing, 0, 0, 0, App.bankID, App.SecretKey, App.SignerKey, App.secretKeyID, App.signerKeyID, toApp.bankID, coin, Balance, "fast", Nothing, False, True, "archive" & App.ID & coin.CoinCode).ConfigureAwait(False)
                                        If TE.LastError IsNot Nothing OrElse String.IsNullOrEmpty(TE.TxID) Then
                                            Throw New Exception("Error transfering from archive " & App.bankID & " to " & toApp.bankID, TE.LastError)
                                        End If
                                        txID = TE.TxID
                                        If params.Count = 0 Then
                                            params.Add(New SqlParameter("@archiveLastTransferDate", Now))
                                        End If
                                        transfered(coin.CoinCode) = fiatBalance
                                        resetBlock = True
                                    End If

                                    'record transaction and fees
                                    If txID <> "" Then
                                        Dim Profile As DataRow = (Await SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)).Tables(0).Select("incomingTransfer=1", "id")(0)
                                        Balance = Balance / CDec(Math.Pow(10, coin.Decimals))
                                        Dim pList As New List(Of SqlParameter)
                                        pList.Add(New SqlParameter("@id", -1))
                                        pList.Add(New SqlParameter("@customerID", CustomerID))
                                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                                        pList.Add(New SqlParameter("@confirmDate", Now))
                                        pList.Add(New SqlParameter("@fromWallet", App.bankID))
                                        pList.Add(New SqlParameter("@toWallet", toApp.bankID))
                                        pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                                        pList.Add(New SqlParameter("@toCoinCode", coin.CoinCode))
                                        pList.Add(New SqlParameter("@fromAmount", Balance))
                                        pList.Add(New SqlParameter("@toAmount", Balance))
                                        pList.Add(New SqlParameter("@txID", "archive transfer: " & txID))
                                        pList.Add(New SqlParameter("@type", eTransactionType.Transfer))
                                        pList.Add(New SqlParameter("@destinationProfileID", Profile("id")))
                                        pList.Add(New SqlParameter("@fromAmountFiat", 0))
                                        pList.Add(New SqlParameter("@toAmountFiat", 0))
                                        pList.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Fast))
                                        If Not String.IsNullOrEmpty(App.bbWallet) Then
                                            pList.Add(New SqlParameter("@fromWalletBB", App.bbWallet))
                                        End If
                                        If Not String.IsNullOrEmpty(toApp.bbWallet) Then
                                            pList.Add(New SqlParameter("@toWalletBB", toApp.bbWallet))
                                        End If
                                        Dim DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                                        Dim transactionID As Integer = DT.Rows(0)("id")

                                        If coin.CoinCode.ToLower = "btc" Then
                                            gasUsedFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("btc", FiatCode, gasUsedFiat).ConfigureAwait(False)
                                        Else
                                            gasUsedFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, gasUsedFiat / CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))).ConfigureAwait(False)
                                        End If
                                        Dim gasUsedFiatWithProfit = Math.Ceiling((gasUsedFiat * 1.5) * 100) / 100
                                        Await PendingTransactionHandler.InsertTransactionFeeAsync(CustomerID, transactionID, 0, -gasUsedFiat, -gasUsedFiatWithProfit, 1, txID, 0, App.groupID).ConfigureAwait(False)

                                    End If

                                End If
                            Next

                            If transfered.Count > 0 Then
                                GlobalStaffing.SessionBasket.Apps(CustomerID) = Nothing

                                params.Add(New SqlParameter("@id", App.ID))
                                params.Add(New SqlParameter("@customerID", toApp.customerID))
                                params.Add(New SqlParameter("@groupID", toApp.groupID))
                                params.Add(New SqlParameter("@archiveScanDate", Now))

                                Await DB.ExecuteDTAsync(CN, "spSaveCustomerApp", params.ToArray).ConfigureAwait(False)

                                transfered.Keys.ToList.ForEach(Sub(x)
                                                                   GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, toApp.bankID, x)
                                                               End Sub)
                            End If
                        End If
                    Next

                Next

                If CheckAll Then
                    SyncLock CheckAllDic
                        CheckAllDic(CustomerID) = Now
                    End SyncLock
                End If

                If resetBlock Then
                    params.Clear()
                    params.Add(New SqlParameter("@id", CustomerID))
                    params.Add(New SqlParameter("@blockchain", "ETH"))
                    params.Add(New SqlParameter("@archiveLastBlock", CLng(aLastBlock)))
                    Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", params.ToArray()).ConfigureAwait(False)
                End If

            Catch ex As Exception
                If Not isDisposed Then
                    Logger.Log("ArchiveAppHandler.RunAsync appID = " & currentAppID, ex)
                End If
            End Try

        Finally
            SubTask.Exit()
        End Try
    End Function
End Class
