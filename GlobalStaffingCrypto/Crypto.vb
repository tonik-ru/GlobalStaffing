Public Class Crypto
    Public Shared Function GetNewTransactions(incomingAddress As String, privateKey As String, coins As List(Of CryptoCoin), startDate As Date) As Object
        If True Then 'replace with check for ethereum blockchain

            Return Eth.GetNewTransactions(incomingAddress, privateKey, coins, startDate)
        End If
    End Function
End Class
