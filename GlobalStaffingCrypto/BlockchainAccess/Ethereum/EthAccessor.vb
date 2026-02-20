Option Strict On
Imports System.Numerics
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports GlobalStaffingCrypto.Services
Imports Nethereum.Hex.HexTypes
Imports Nethereum.RPC

Namespace BlockchainAccess.Ethereum
    Public Class EthAccessor
        Implements IBlockchainAccess, IIsContractAddress, IGetWalletTransactions, IGetBlockInfo

        Protected _eth As EthBase
        Protected _ethMultiSig As EthMultiSig

        Protected _nativeCoin As CryptoCoin

        Public ReadOnly Property NativeCoin As CryptoCoin
            Get
                Return _nativeCoin
            End Get
        End Property

        Public Sub New()
            _nativeCoin = New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .Network = "ETH"}
            _eth = New EthBase()
            _ethMultiSig = New EthMultiSig()
        End Sub

        Public Async Function GetTransactionByHash(coin As CryptoCoin, txID As String) As Task(Of TransferEvent) Implements IBlockchainAccess.GetTransactionByHash
            Dim t = Await _eth.GetTransactionByHash(txID).ConfigureAwait(False)
            If t IsNot Nothing Then
                Return New TransferEvent(coin, t)
            Else
                Return Nothing
            End If
        End Function

        Public Function GetBlockTimestamp(blockNumber As BigInteger) As Task(Of Date) Implements IBlockchainAccess.GetBlockTimestamp
            Throw New NotImplementedException()
        End Function

        Public Async Function GetLastBlockAsync() As Task(Of BigInteger) Implements IBlockchainAccess.GetLastBlockAsync
            Dim r = Await _eth.GetNodeLastBlockAsync().ConfigureAwait(False)
            Return New BigInteger(r)
        End Function

        Public Function SendTransaction(privateKey As String, TE As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SendTransaction
            Return _eth.SendTransaction(privateKey, TE)
        End Function

        Public Async Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As BigInteger? = Nothing, Optional gasLimit As BigInteger? = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.PrepareSendAsync
            Try
                If Not String.IsNullOrEmpty(possibleTxID) Then
                    Dim details = Await _eth.GetTransactionDetailsAsync(possibleTxID, coin).ConfigureAwait(False)
                    If details IsNot Nothing Then
                        Dim te1 = New TransferEvent(coin, possibleTxID)
                        te1.From = fromAddress
                        te1.To = toAddress
                        te1.Amount = amount
                        Return te1
                    End If
                End If
                Dim te As TransferEvent
                If Not String.IsNullOrEmpty(signerKey) Then
                    If signerKey.ToLower = "cowswap" Then
                        te = Await _eth.PrepareCowSwapAsync(fromAddress, privateKey, coin, amount, Nonce)
                    Else
                        te = Await _ethMultiSig.SendMultisigAsync(fromAddress, privateKey, signerKey, toAddress, coin, amount, gasSpeed, Nonce:=If(Nonce Is Nothing, Nothing, New HexBigInteger(Nonce.Value)), gasLimit:=If(gasLimit Is Nothing, Nothing, New HexBigInteger(gasLimit.Value))).ConfigureAwait(False)
                    End If
                Else
                    te = Await _eth.PrepareSendAsync(fromAddress, privateKey, toAddress, coin, amount, gasSpeed, Nonce:=If(Nonce Is Nothing, Nothing, New HexBigInteger(Nonce.Value)), gasLimit:=If(gasLimit Is Nothing, Nothing, New HexBigInteger(gasLimit.Value))).ConfigureAwait(False)
                End If
                Return te
            Catch ex As Exception
                Return New TransferEvent(ex)
            End Try
        End Function

        Public Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger) Implements IBlockchainAccess.GetBalanceAsync
            Return _eth.GetBalanceAsync(incomingAddress, coin)
        End Function

        Public Async Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult) Implements IBlockchainAccess.GetTransactionStatusAsync
            Dim r = Await _eth.GetTransactionStatusAsync(TE, pk, coin, ConfirmationsNeeded).ConfigureAwait(False)
            Return r
        End Function

        Public Async Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String) As Task(Of BigInteger) Implements IBlockchainAccess.GetEstimateTransactionFeeAsync
            Dim gasNeeded = Await _eth.EstimateGasAsync(privateKey, toAddress, coin, amount).ConfigureAwait(False)
            Dim gasPrice = GetRecommendedFeeRates(speed)
            Return New BigInteger(CDec(gasNeeded) * gasPrice)
        End Function

        Public Function CreateWallets(coin As CryptoCoin, name As String) As Task(Of List(Of NewWallet)) Implements IBlockchainAccess.CreateWallets
            Dim w = _eth.CreateWallet()
            Return Task.FromResult(New List(Of NewWallet) From {w})
        End Function

        Public Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail) Implements IBlockchainAccess.GetTransactionDetailsAsync
            Return _eth.GetTransactionDetailsAsync(txID, coin)
        End Function

        Public Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent) Implements IBlockchainAccess.AdjustGasPriceAsync
            Return _eth.AdjustGasPriceAsync(TE, privateKey, signerKey, coin, maxGasSpeed)
        End Function

        Public Function PopulateCoinDecimalsAsync(coin As CryptoCoin) As Task Implements IBlockchainAccess.PopulateCoinDecimalsAsync
            Return _eth.GetDecimalsAsync(coin)
        End Function

        Public Function GetWalletAddress(pk As String, coin As CryptoCoin) As Task(Of String) Implements IBlockchainAccess.GetWalletAddress
            Return Task.FromResult(_eth.GetWalletAddress(pk))
        End Function

        Public Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetNewTransactionsAsync
            Return _eth.GetNewTransactionsAsync(incomingAddress, coins, startDate, startBlock)
        End Function

        Public Overridable Function IsValidCoin(coin As CryptoCoin) As Boolean Implements IBlockchainAccess.IsValidCoin
            Return coin.isEthBlockchain()
        End Function

        Public Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetAllTransactionsAsync
            Return _eth.GetAllTransactionsAsync(AddressList, coins, startDate, startBlock, endBlock, getIncoming, getOutgoing)
        End Function

        Public Function GetWalletTransactionsAsync(walletAddress As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails) Implements IGetWalletTransactions.GetWalletTransactionsAsync
            Return _eth.GetWalletTransactionsAsync(walletAddress, coins)
        End Function

        Public Overridable Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger)) Implements IBlockchainAccess.GetFeeRates
            Return _eth.GetGasPrices()
        End Function

        Public Function GetRecommendedFeeRates() As IDictionary(Of String, Decimal) Implements IBlockchainAccess.GetRecommendedFeeRates
            Return _eth.RecommendedGasPrices
        End Function

        Public Overridable Function GetGasMultiplier(coinCode As String) As Decimal Implements IBlockchainAccess.GetGasMultiplier
            If String.Compare(coinCode, _nativeCoin.CoinCode, True) = 0 Then
                Return 21000
            Else
                Return 75000
            End If
        End Function

        Public Function FindStartBlock(dt As Date, zero As BigInteger) As Task(Of BigInteger) Implements IBlockchainAccess.FindStartBlock
            Throw New NotImplementedException()
        End Function

        Public Function NormalizeToAddress(toAddress As String, toCoin As CryptoCoin) As String Implements IBlockchainAccess.NormalizeToAddress
            Throw New NotImplementedException()
        End Function

        Public Function GetDefaultSpeed() As String Implements IBlockchainAccess.GetDefaultSpeed
            Throw New NotImplementedException()
        End Function

        Public Overridable Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent)) Implements IBlockchainAccess.GetBlockTransactionsAsync
            Return _eth.GetBlockTransactionsAsync(coins, startBlock, endBlock, getIncoming, getOutgoing)
        End Function

        Public Function GetAdjustInterval() As TimeSpan Implements IBlockchainAccess.GetAdjustInterval
            Return _eth.GetAdjustInterval
        End Function

        Public Async Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String)) Implements IBlockchainAccess.GetActiveWalletsAsync
            Return Await _eth.GetActiveWalletsAsync(incomingAddresses, startblock, endBlock)
        End Function

        Public Function GetReliableConfirmationCount() As Integer Implements IBlockchainAccess.GetReliableConfirmationCount
            Return _eth.GetReliableConfirmationCount
        End Function

        Public Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent) Implements IBlockchainAccess.SignTransaction
            Return _eth.SignTransaction(coin, privateKey, te)
        End Function

        Public Function GetWaitAdjustCancelled() As Boolean Implements IBlockchainAccess.GetWaitAdjustCancelled
            Return False
        End Function

        Public Function GetEth() As EthBase
            Return _eth
        End Function
        Public Function PeriodicMaintenance() As Task
            Return _eth.PeriodicMaintenance()
        End Function

        Friend Function GetEthMultiSig() As Object
            Return _ethMultiSig
        End Function

        Public Overridable Async Function IsContractAddress(address As String) As Task(Of Boolean) Implements IIsContractAddress.IsContractAddress
            Return Await _eth.IsContractAddressAsync(address)
        End Function

        Public Async Function GetBlockInfo(blockNum As BigInteger, blockHash As String) As Task(Of BlockInfo) Implements IGetBlockInfo.GetBlockInfo
            Return Await _eth.GetBlockInfo(blockNum, blockHash).ConfigureAwait(False)
        End Function
    End Class
End Namespace