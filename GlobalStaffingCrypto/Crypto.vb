Imports System.Numerics
Imports GlobalStaffingCrypto

Public Class Crypto
    Public Shared Async Function GetNewTransactionsAsync(incomingAddress As String, coins As List(Of CryptoCoin), startDate As Date) As Task(Of List(Of TransferEvent))
        If True Then 'replace with check for ethereum blockchain

            Return Await Eth.GetNewTransactionsAsync(incomingAddress, coins, startDate)
        End If
        Return Nothing
    End Function

    Public Shared Async Function SendAsync(fromAddress As String, privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal) As Task(Of TransferEvent)
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.SendAsync(fromAddress, privateKey, toAddress, coin, amount)
        End If
        Return Nothing
    End Function

    Public Shared Async Function PeriodicMaintenance() As Task
        Await Eth.PeriodicMaintenance
    End Function

    Public Shared Async Function GetBalanceAsync(incomingAddress As String, coin As CryptoCoin) As Task(Of BigInteger)
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.GetBalanceAsync(incomingAddress, coin)
        End If
        Return Nothing
    End Function

    Public Shared Async Function GetCoinDecimalsAsync(coin As CryptoCoin) As Task
        If True Then 'replace with check for ethereum blockchain
            Await Eth.GetDecimalsAsync(coin)
        End If
    End Function

    Public Shared Async Function GetEstimateTransactionFeeAsync(toAddress As String, coin As CryptoCoin, amount As Decimal) As Task(Of BigInteger)
        If True Then 'replace with check for ethereum blockchain
            Return Await Eth.GetEstimateTransactionFeeAsync(toAddress, coin, amount)
        End If
        Return Nothing
    End Function

    Public Shared Async Function GetTransactionStatusAsync(txID As String, coin As CryptoCoin) As Task(Of Integer)
        If True Then
            Return Await Eth.GetTransactionStatusAsync(txID, coin)
        End If
        Return Nothing
    End Function
End Class
