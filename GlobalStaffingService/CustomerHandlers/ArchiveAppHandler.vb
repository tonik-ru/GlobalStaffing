Imports Nethereum.Hex.HexConvertors.Extensions
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<WorkingPeriod(60)>
Public Class ArchiveAppHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task

        Dim grpList = Wallets.Select(Function(x) x.appGroupID).ToList
        For Each App In Apps.Where(Function(x) x.archiveDate > #1/1/2000# AndAlso x.bankName.ToLower <> "btc" AndAlso grpList.Contains(x.groupID))
            Dim exitApp As Boolean = False
            Dim toApp = Apps.FirstOrDefault(Function(x) x.groupID = App.groupID AndAlso x.archiveDate < #1/1/2000#)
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
                    Else
                        If Eth.GetWalletAddress(toApp.SecretKey).HexToByteArray().ToHex(False) <> toApp.bankID.HexToByteArray().ToHex(False) Then
                            Throw New AddressChangeAttackException($"AppID={toApp.ID.ToString()}")
                        End If
                        Await Eth.SendAsync(App.bankID, App.SecretKey, toApp.bankID, coin, Balance, "fast").ConfigureAwait(False)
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
                End If
            End If
        Next

    End Function
End Class
