Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.Model.Bitrefill
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.Models

<WorkingPeriod(15, 60)>
<ObsoleteHandlerAttribute("Not used anymore")>
Public Class NetworkRollbackHandler
    Inherits CommonHandlerBase

    Protected Blocks As List(Of BlockInfo)
    Private Shared runLimit As New SemaphoreSlim(1, 1)
    Private blocksSync As New SemaphoreSlim(1, 1)

    Protected Overrides Async Function RunAsync() As Task
        Return
        If Not Await runLimit.WaitAsync(0).ConfigureAwait(False) Then Return
        Try
            If IncomingHandler.Blockchains.Count = 0 Then Return
            Dim Blockchains = IncomingHandler.Blockchains.ToList
            Dim cache = CacheFactory.GetCache(SessionBasket.CacheName)

            Dim dt = Await cache.GetOrAddWithPollingAsync("BlockInfo", Async Function()
                                                                           Return Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spGetBlockInfo").ConfigureAwait(False)
                                                                       End Function, 60).ConfigureAwait(False)
            Blocks = dt.Select().Select(Function(x)
                                            Return New BlockInfo With {
                                            .BlockDate = x("blockDate"),
                                            .BlockHash = x("blockHash"),
                                            .BlockNum = New BigInteger(Convert.ToUInt64(x("blockNum"))),
                                            .Chain = x("chain"),
                                            .Network = x("network")}
                                        End Function).ToList()
            Dim tasks As New List(Of Task)
            For Each B In Blockchains '.Where(Function(x) x.Network = "ETH")
                tasks.Add(ProcessNetwork(B.Network, B.VariantID))
            Next

            Await Task.WhenAll(tasks).ConfigureAwait(False)
            Await SaveBlockInfo().ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("NetworkRollbackHandler.RunAsync", ex)
        Finally
            runLimit.Release()
        End Try
    End Function

    Private Async Function ProcessNetwork(Network As String, Chain As Integer) As Task
        Try
            Dim coin = CoinList.FirstOrDefault(Function(x) x.Network.ToLower() = Network.ToLower())
            Dim lb = New BigInteger(Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(coin, CryptoExtDataHelper.CreateExtData(Chain)).ConfigureAwait(False))
            Dim bList = Blocks.Where(Function(x) x.Network.ToLower() = Network.ToLower() AndAlso x.Chain = Chain).ToList
            Dim start = If(bList.Any, bList.Min(Function(x) x.BlockNum), lb - 10)
            Dim rollback As BigInteger = 0
            If lb - start > 200 Then lb = start + 200
            For nb As BigInteger = start To lb
                Dim info = Await GlobalStaffingCrypto.Crypto.GetBlockInfo(Network, nb, Nothing, CryptoExtDataHelper.CreateExtData(Chain)).ConfigureAwait(False)
                Dim bn = nb
                Dim B = bList.FirstOrDefault(Function(x) x.BlockNum = bn)
                If B IsNot Nothing Then
                    If B.BlockHash <> info.BlockHash Then
                        Await ProcessRolledBack(B).ConfigureAwait(False)
                        B.BlockHash = info.BlockHash
                        B.BlockDate = info.BlockDate
                        B.UpdateAction = eBlockInfoUpdate.Update
                        If rollback = 0 Then rollback = bn
                    Else
                        B.UpdateAction = eBlockInfoUpdate.Ignore
                    End If
                Else
                    info.UpdateAction = eBlockInfoUpdate.Update
                    Await blocksSync.WaitAsync().ConfigureAwait(False)
                    Try
                        Blocks.Add(info)
                    Finally
                        blocksSync.Release()
                    End Try
                End If
            Next
            'If rollback > 0 Then IncomingHandler.Rollback(Network, Chain, rollback)
            Dim lastBlock = Blocks.FirstOrDefault(Function(x) x.Network = Network AndAlso x.Chain = Chain AndAlso x.BlockNum = lb)
            Dim lst = bList.Where(Function(x) x.UpdateAction = eBlockInfoUpdate.Ignore).ToList
            For Each B In lst
                If (lb - B.BlockNum) <= 10 Then Continue For
                If B.BlockDate.AddMinutes(3) < lastBlock.BlockDate Then B.UpdateAction = eBlockInfoUpdate.Remove
            Next

        Catch ex As Exception
            Logger.Log($"NetworkRollbackHandler.ProcessNetwork({Network})", ex)
        End Try
    End Function

    Private Async Function ProcessRolledBack(B As BlockInfo) As Task
        Try
            Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateRolledBackTransactions", {New SqlParameter("@blockHash", B.BlockHash)}).ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log($"NetworkRollbackHandler.ProcessRolledBack({B.Network}, {B.BlockNum}, {B.BlockHash})", ex)
        End Try
    End Function

    Private Async Function SaveBlockInfo() As Task
        Dim dataStr = Newtonsoft.Json.JsonConvert.SerializeObject(Blocks.Where(Function(x) x.UpdateAction <> eBlockInfoUpdate.Ignore))
        Dim newDT = Await DB.ExecuteDTAsyncV2(CN, "spSaveBlockInfos", {New SqlParameter("@json", dataStr)}).ConfigureAwait(False)
        Dim cache = CacheFactory.GetCache(SessionBasket.CacheName)
        cache.Insert("BlockInfo", newDT, New CreatePolicy(60), True, False)
    End Function

End Class
