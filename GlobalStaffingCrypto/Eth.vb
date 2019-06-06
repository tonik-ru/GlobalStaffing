Imports System.Numerics
Imports Nethereum.ABI.FunctionEncoding.Attributes
Imports Nethereum.JsonRpc.Client
Imports Nethereum.StandardTokenEIP20
Imports Nethereum.StandardTokenEIP20.ContractDefinition
Imports Nethereum.Web3
Imports Nethereum.Web3.Accounts

Public Class Eth

    Private Shared blockDates As Dictionary(Of BigInteger, DateTime)
    Private Shared blockRemoveDates As Dictionary(Of BigInteger, DateTime)
    Private Shared ReadOnly ReferenceDate As Date

    Shared Sub New()
        ReferenceDate = New Date(1970, 1, 1)
        blockRemoveDates = New Dictionary(Of BigInteger, Date)
        blockDates = New Dictionary(Of BigInteger, Date)
        'Load from cache
    End Sub

    Public Shared Function GetNewTransactions(incomingAddress As String, privateKey As String, coins As List(Of CryptoCoin), startDate As Date, Optional startblock As ULong = 0) As List(Of TransferEvent)
        Dim reader = New System.Configuration.AppSettingsReader
        Dim Username As String = reader.GetValue("EthUsername", GetType(String)) ' ""
        Dim Password As String = reader.GetValue("EthPassword", GetType(String)) ' "7a046bee5fb4460b98f9c1f15f518eb7"
        Dim Url As String = reader.GetValue("EthUrl", GetType(String)) ' "https://mainnet.infura.io/v3/b1510d0b17e545b59c3aa96db190a3c0"

        'Dim account = New Account(privateKey)
        Dim auth = New UserAuthentication() With {.UserName = Username, .Password = Password}
        Dim TransferEvents As New System.Collections.Concurrent.ConcurrentBag(Of TransferEvent)
        Dim ploop = Parallel.ForEach(coins, Sub(x)
                                                Dim web3 As New Web3(Url, Nothing, auth.GetBasicAuthenticationHeaderValue())
                                                SyncLock x
                                                    If x.Decimals < 0 Then
                                                        Dim S As New StandardTokenService(web3, x.ContractAddress)
                                                        x.Decimals = S.DecimalsQueryAsync.Result
                                                    End If
                                                End SyncLock

                                                Dim changes As List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO)) = GetIncomingTransactions(incomingAddress, startblock, x, web3, New BigInteger(0))
                                                Dim blocks As IEnumerable(Of BigInteger) = GetSuitableBlocks(web3, changes.Select(Function(y) y.Log.BlockNumber.Value).Distinct.OrderBy(Function(z) z), startDate)

                                                changes.Where(Function(z) blocks.Contains(z.Log.BlockNumber.Value)).ToList.ForEach(Sub(y) TransferEvents.Add(New TransferEvent(x, y)))
                                            End Sub)
        While Not ploop.IsCompleted
            Threading.Thread.Sleep(10)
        End While
        Return TransferEvents.ToList
    End Function

    Private Shared Function GetSuitableBlocks(web3 As Web3, blocks As IOrderedEnumerable(Of BigInteger), startDate As Date) As IEnumerable(Of BigInteger)
        If blocks Is Nothing OrElse blocks.Count = 0 Then Return New List(Of BigInteger)
        Dim lastBlock As DateTime = GetBlockDate(web3, blocks.Last)
        If lastBlock < startDate Then Return New List(Of BigInteger)
        Dim firstBlock As DateTime = GetBlockDate(web3, blocks.First)
        If firstBlock < startDate Then Return New List(Of BigInteger)(blocks)
        Dim ret As New List(Of BigInteger)
        For i As Long = 1 To blocks.LongCount - 2
            If GetBlockDate(web3, blocks(i)) >= startDate Then
                ret.Add(blocks(i))
            End If
        Next
        ret.Add(blocks.Last)
        Return ret
    End Function

    Private Shared Function GetBlockDate(web3 As Web3, blockNumber As BigInteger) As Date
        Dim dt As Date
        SyncLock blockDates
            If blockDates.TryGetValue(blockNumber, dt) Then
                blockRemoveDates(blockNumber) = Now.AddDays(3)
                Return dt
            End If
        End SyncLock
        Dim blk = web3.Eth.Blocks.GetBlockWithTransactionsHashesByNumber.SendRequestAsync(New Nethereum.RPC.Eth.DTOs.BlockParameter(New Nethereum.Hex.HexTypes.HexBigInteger(blockNumber))).Result
        dt = ReferenceDate.AddSeconds(blk.Timestamp.Value)
        SyncLock blockDates
            If Not blockDates.TryGetValue(blockNumber, dt) Then
                blockDates(blockNumber) = dt
                blockRemoveDates(blockNumber) = Now.AddDays(3)
            End If
        End SyncLock
        Return dt
    End Function

    Private Shared Function GetIncomingTransactions(incomingAddress As String, startblock As BigInteger, coin As CryptoCoin, web3 As Web3, blockCount As BigInteger) As List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
        Dim events = web3.Eth.GetEvent(Of TransferEventDTO)(coin.ContractAddress)
        Dim fromBlock As New Nethereum.RPC.Eth.DTOs.BlockParameter(startblock)
        Dim toBlock As Nethereum.RPC.Eth.DTOs.BlockParameter = Nothing
        If blockCount > 0 Then
            toBlock = New Nethereum.RPC.Eth.DTOs.BlockParameter(startblock + blockCount - 1)
        End If
        Dim filter = events.CreateFilterInput(Of String, String)(Nothing, incomingAddress, fromBlock, toBlock)
        Dim restart = False
        Try
            Dim changes = events.GetAllChanges(filter).Result
            Return changes.Where(Function(x) x.Log.Removed = False).ToList
        Catch ex As Exception
            If ex.Message.IndexOf("more than 1000 results") > 0 Then
                restart = True
            End If
        End Try
        If restart AndAlso blockCount <> 1 Then
            Dim res As New List(Of Nethereum.Contracts.EventLog(Of TransferEventDTO))
            Dim latestBlock = toBlock?.BlockNumber.Value ' be Nothing only if blockCount=0 

            If blockCount = 0 Then
                latestBlock = web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().Result.Value
                blockCount = latestBlock - startblock + 1
                toBlock = New Nethereum.RPC.Eth.DTOs.BlockParameter(latestBlock)
            End If
            blockCount /= 2
            While blockCount > 0 AndAlso startblock < latestBlock
                If (startblock + blockCount) > latestBlock Then
                    blockCount = latestBlock - startblock + 1
                End If
                Dim changes = GetIncomingTransactions(incomingAddress, startblock, coin, web3, blockCount)
                If changes IsNot Nothing Then
                    res.AddRange(changes)
                    startblock += blockCount
                End If
            End While
            Return res
        End If
        Return Nothing
    End Function
End Class
