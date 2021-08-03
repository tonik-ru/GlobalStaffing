Option Strict On
Imports System.Numerics
Imports GlobalStaffingCrypto.BlockchainAccess.Model

Namespace BlockchainAccess
    Public Interface IBlockchainAccess
        Function GetTransactionByHash(coin As CryptoCoin, txID As String) As Task(Of TransferEvent)
        Function GetBlockTimestamp(blockNumber As BigInteger) As Task(Of DateTime)
        Function GetLastBlockAsync() As Task(Of BigInteger)
        Function SendTransaction(coin As CryptoCoin, privateKey As String, TE As TransferEvent) As Task(Of TransferEvent)
        Function PrepareSendAsync(fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, Optional Nonce As BigInteger = Nothing, Optional gasLimit As BigInteger = Nothing) As Task(Of TransferEvent)
        Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin) As Task(Of BigInteger)
        Function GetTransactionStatusAsync(TE As TransferEvent, pk As String, coin As CryptoCoin, Optional ConfirmationsNeeded As Integer = 7) As Task(Of TransactionStatus)
        Function GetEstimateTransactionFeeAsync(privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, speed As String) As Task(Of BigInteger)
        Function CreateWallet() As NewWallet
        Function GetTransactionDetailsAsync(txID As String, coin As CryptoCoin) As Task(Of BlockchainDetail)
        Function AdjustGasPriceAsync(TE As TransferEvent, privateKey As String, signerKey As String, coin As CryptoCoin, Optional maxGasSpeed As String = Nothing) As Task(Of TransferEvent)
        Function PopulateCoinDecimalsAsync(coin As CryptoCoin) As Task
        Function GetWalletAddress(pk As String) As String
    End Interface
End Namespace