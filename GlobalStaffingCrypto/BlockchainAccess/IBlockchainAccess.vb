Option Strict On
Imports System.Numerics
Imports GlobalStaffingCrypto.BlockchainAccess.Model

Namespace BlockchainAccess
    Public Interface IBlockchainAccess
        Function GetTransactionByHash(coin As CryptoCoin, txID As String) As Task(Of TransferEvent)
        Function GetBlockTimestamp(blockNumber As BigInteger) As Task(Of DateTime)
        Function GetLastBlockAsync() As Task(Of BigInteger)
        Function SendTransaction(privateKey As String, TE As TransferEvent) As Task(Of TransferEvent)
        Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As BigInteger? = Nothing, Optional gasLimit As BigInteger? = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent)
        Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin, Optional blockNumber As ULong = 0) As Task(Of BigInteger)
        Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = -1) As Task(Of Crypto.TransactionStatusResult)
        Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String) As Task(Of BigInteger)
        Function CreateWallets(coin As CryptoCoin, name As String) As Task(Of List(Of NewWallet))
        Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail)
        Function GetAdjustInterval() As TimeSpan
        Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing, Optional allowDecreaseAmount As Boolean = False) As Task(Of TransferEvent)
        Function PopulateCoinDecimalsAsync(coin As CryptoCoin) As Task
        Function GetWalletAddress(pk As String, coin As CryptoCoin) As Task(Of String)
        Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0) As Task(Of List(Of TransferEvent))
        Function IsValidCoin(coin As CryptoCoin) As Boolean
        Function GetAllTransactionsAsync(AddressList As IEnumerable(Of String), coins As List(Of CryptoCoin), startDate As Date, Optional startBlock As ULong = 0, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
        Function GetFeeRates() As Task(Of Dictionary(Of String, BigInteger))
        Function GetRecommendedFeeRates() As IDictionary(Of String, Decimal)
        Function GetGasMultiplier(coinCode As String) As Decimal
        Function FindStartBlock(dt As Date, zero As BigInteger) As Task(Of BigInteger)
        Function NormalizeToAddress(toAddress As String, toCoin As CryptoCoin) As String
        Function GetDefaultSpeed() As String
        Function GetBlockTransactionsAsync(coins As List(Of CryptoCoin), startBlock As ULong, Optional endBlock As ULong = ULong.MaxValue, Optional getIncoming As Boolean = True, Optional getOutgoing As Boolean = True) As Task(Of List(Of TransferEvent))
        Function GetActiveWalletsAsync(incomingAddresses As List(Of String), startblock As BigInteger, endBlock As BigInteger) As Task(Of List(Of String))
        Function GetReliableConfirmationCount() As Integer
        Function SignTransaction(coin As CryptoCoin, privateKey As String, te As TransferEvent) As Task(Of TransferEvent)
        Function GetWaitAdjustCancelled() As Boolean
    End Interface

    Public Interface IAddressVariants
        Function GetAddressVariants(address As String) As List(Of String)
    End Interface

    Public Interface IIsContractAddress
        Function IsContractAddress(address As String) As Task(Of Boolean)
    End Interface

    Public Interface IGetWalletTransactions
        Function GetWalletTransactionsAsync(walletAddress As String, coins As List(Of CryptoCoin)) As Task(Of WalletDetails)
    End Interface

    Public Interface IGetBlockInfo
        Function GetBlockInfo(blockNum As BigInteger, blockHash As String) As Task(Of BlockInfo)
    End Interface
End Namespace