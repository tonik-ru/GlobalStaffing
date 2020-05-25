Imports Nethereum.Hex.HexConvertors.Extensions
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports System.Data.SqlClient

<WorkingPeriod(60)>
Public Class ArchiveAppHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task

        Dim grpList = Wallets.Select(Function(x) x.appGroupID).ToList
        For Each toApp In Apps.Where(Function(x) x.Archives.Count > 0 AndAlso x.bankName.ToLower <> "btc" AndAlso grpList.Contains(x.groupID))
            For Each App In toApp.Archives
                Dim scanNeeded As Boolean = False

                If App.archiveLastTransferDate.AddDays(7) > Now AndAlso App.archiveScanDate.AddMinutes(5) > Now Then
                    scanNeeded = True
                ElseIf App.archiveLastTransferDate.AddMonths(1) > Now AndAlso App.archiveScanDate.AddHours(1) > Now Then
                    scanNeeded = True
                ElseIf App.archiveLastTransferDate.AddMonths(2) > Now AndAlso App.archiveScanDate.AddHours(3) > Now Then
                    scanNeeded = True
                ElseIf App.archiveLastTransferDate.AddMonths(6) > Now AndAlso App.archiveScanDate.AddDays(1) > Now Then
                    scanNeeded = True
                ElseIf App.archiveLastTransferDate.AddYears(1) > Now AndAlso App.archiveScanDate.AddDays(7) > Now Then
                    scanNeeded = True
                    'ElseIf App.archiveScanDate.AddMonths(1) < Now Then
                    '    scanNeeded = True
                End If

                If Not scanNeeded Then
                    Continue For
                End If

                Dim exitApp As Boolean = False
                Dim params As New List(Of SqlParameter)

                For Each coin In Coins.Where(Function(x) x.CoinCode.ToLower <> "btc" AndAlso x.CoinCode.ToLower <> "eth")
                    Dim Balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(App.bankID, coin).ConfigureAwait(False))
                    Dim fiatBalance = Await CoinRates.GetAmountFromCoinAsync(coin.CoinCode, FiatCode, Balance / CDec(Math.Pow(10, coin.Decimals))).ConfigureAwait(False)
                    If fiatBalance > 2 Then
                        Dim gasPrice = CDec(Eth.RecommendedGasPrice("fast")) / CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))
                        Dim ethValue = 100000 * gasPrice
                        Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(App.bankID, PendingTransactionHandler.ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))
                        If ethBalance < ethValue Then
                            Dim ethAmount = Await CoinRates.GetAmountFromFiatAsync("ETH", FiatCode, PendingTransactionHandler.EthReplenishment.AmountFiat).ConfigureAwait(False) * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))
                            If Eth.GetWalletAddress(App.SecretKey).HexToByteArray().ToHex(False) <> App.bankID.HexToByteArray().ToHex(False) Then
                                Throw New AddressChangeAttackException($"AppID={App.ID.ToString()}")
                            End If
                            Await Eth.SendAsync(PendingTransactionHandler.EthReplenishment.FromAddress, PendingTransactionHandler.EthReplenishment.PrivateKey, App.bankID, PendingTransactionHandler.ethcoin, ethAmount, "fast").ConfigureAwait(False)
                            If params.Count = 0 Then
                                params.Add(New SqlParameter("@archiveLastTransferDate", Now))
                            End If
                        Else
                            If Eth.GetWalletAddress(toApp.SecretKey).HexToByteArray().ToHex(False) <> toApp.bankID.HexToByteArray().ToHex(False) Then
                                Throw New AddressChangeAttackException($"AppID={toApp.ID.ToString()}")
                            End If
                            Await Eth.SendAsync(App.bankID, App.SecretKey, toApp.bankID, coin, Balance, "fast").ConfigureAwait(False)
                            If params.Count = 0 Then
                                params.Add(New SqlParameter("@archiveLastTransferDate", Now))
                            End If
                        End If
                        exitApp = True
                        Exit For
                    End If
                Next

                If Not exitApp Then
                    Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(App.bankID, PendingTransactionHandler.ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))
                    Dim fiatBalance = Await CoinRates.GetAmountFromCoinAsync("ETH", FiatCode, ethBalance).ConfigureAwait(False)
                    If fiatBalance > 2 Then
                        Dim gasPrice = CDec(Eth.RecommendedGasPrice("fast")) / CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))
                        Dim ethValue = 21000 * gasPrice
                        ethBalance -= ethValue
                        If Eth.GetWalletAddress(toApp.SecretKey).HexToByteArray().ToHex(False) <> toApp.bankID.HexToByteArray().ToHex(False) Then
                            Throw New AddressChangeAttackException($"AppID={toApp.ID.ToString()}")
                        End If
                        Await Eth.SendAsync(App.bankID, App.SecretKey, toApp.bankID, PendingTransactionHandler.ethcoin, ethBalance * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals)), "fast").ConfigureAwait(False)
                        If params.Count = 0 Then
                            params.Add(New SqlParameter("@archiveLastTransferDate", Now))
                        End If
                    End If
                End If


                params.Add(New SqlParameter("@id", App.ID))
                params.Add(New SqlParameter("@customerID", toApp.customerID))
                params.Add(New SqlParameter("@groupID", toApp.groupID))
                params.Add(New SqlParameter("@archiveScanDate", Now))

                Await DB.ExecuteDTAsync(CN, "spSaveCustomerApp", params.ToArray).ConfigureAwait(False)
            Next
        Next

    End Function
End Class
