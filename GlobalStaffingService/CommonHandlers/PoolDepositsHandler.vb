Option Strict On

Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingService.Dto
Imports PoolDeposits.Model
Imports PoolWithdrawal.Model
Imports System.Data.SqlClient
Imports System.Threading
Imports System.Xml.Serialization

<WorkingPeriod(900, 600)>
Public Class PoolDepositsHandler
    Inherits CommonHandlerBase

    Private _msgService As MessagesService
    Private _cache As NamedCache

    Public Sub New()
        _msgService = ServiceFactory.GetMessagesService()
        _cache = ServiceFactory.GetJsonCache()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Await GetPoolDeposits().ConfigureAwait(False)
    End Function

    Private Async Function GetPoolDeposits() As Task
        Dim runID = Logger.newID()
        Dim st = ExecutionTimeLogger.Start()
        Await ExecutionTimeLogger.Stop($"PoolDepositsHandler.GetPoolDeposits.{runID} started", st).ConfigureAwait(False)

        Dim pl = ParametersList.Create("jsonReliableCount", GetReliableConfirmationsJson())
        Dim DT = Await DB.ExecuteDTAsync(CN, "spGetLatestPoolDepositsByPoolsAndCoins", pl.ToArray()).ConfigureAwait(False)

        Dim latestPoolDepositData As Dictionary(Of Integer, LastPoolDepositData) = FillLatestPoolDepositData(DT)

        Dim DS = Await DB.ExecuteDSAsync(CN, "spGetNFTHarvestData", Nothing).ConfigureAwait(False)
        DS.Tables(0).TableName = "nft"
        Dim testWhere As String = ""

        Dim maxThreads As Integer = 5
        Dim semaphore As New SemaphoreSlim(maxThreads, maxThreads)

        Dim tasks As New List(Of Task)

        'recordd new deposits
        For Each rNft As DataRow In DS.Tables("nft").Select(testWhere)
            tasks.Add(Task.Run(Async Function()
                                   Dim nftId As Integer = CInt(rNft("id"))
                                   Await semaphore.WaitAsync()
                                   Try
                                       Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
                                       Dim harvestList As List(Of NFTHarvestData)
                                       Using temp = New IO.StringReader(rNft("harvestData").ToString)
                                           harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
                                       End Using

                                       Dim nftPoolData As LastPoolDepositData = Nothing
                                       latestPoolDepositData.TryGetValue(nftId, nftPoolData)
                                       Dim startDt As New DateTime(DateTime.Now.Year, 1, 1) ' relying more on coinDates
                                       'For Each harvest In harvestList
                                       '    Dim hStartDate = GetStartDate(nftPoolData, harvest.type)
                                       '    If hStartDate > startDt Then ' select max date of min in pools
                                       '        startDt = hStartDate
                                       '    End If
                                       'Next

                                       Dim poolData As List(Of PoolWithdrawalData) = Nothing
                                       Try
                                           poolData = (Await PoolWithdrawal.PoolWithdrawalService.GetPoolWithdrawalAsync(harvestList, Logger, startDt, Nothing, GetCoinDates(nftPoolData)).ConfigureAwait(False)).Pools
                                       Finally
                                           ExecutionTimeLogger.Stop($"PoolDepositsHandler.GetPoolWithdrawalAsync.{runID}{If(poolData Is Nothing, "(interrupted/failed)", "")} id={nftId}", st).ConfigureAwait(False).GetAwaiter().GetResult()
                                       End Try

                                       ' Filter confirmed txs
                                       Dim filteredWithdrawalItems As New List(Of PoolWithdrawalItem)
                                       For Each P In poolData
                                           If nftPoolData IsNot Nothing AndAlso nftPoolData.Pools.ContainsKey(P.PoolType) Then
                                               Dim groupedByCoin = P.WithdrawalItems.GroupBy(Function(x) x.Coin) ' considering that items are already sorted
                                               For Each coinGroup In groupedByCoin
                                                   If Not nftPoolData.Pools(P.PoolType).Coin.ContainsKey(coinGroup.Key) Then
                                                       filteredWithdrawalItems.AddRange(coinGroup)
                                                       Continue For
                                                   End If
                                                   Dim coinWithdrawalItems As New List(Of PoolWithdrawalItem)
                                                   For Each coinWItem In coinGroup
                                                       If String.Equals(coinWItem.TxId, nftPoolData.Pools(P.PoolType).Coin(coinGroup.Key).LastConfirmedTxId, StringComparison.OrdinalIgnoreCase) Then
                                                           coinWithdrawalItems = New List(Of PoolWithdrawalItem)() ' just reset list to skip previos trxs
                                                       Else
                                                           coinWithdrawalItems.Add(coinWItem)
                                                       End If
                                                   Next
                                                   filteredWithdrawalItems.AddRange(coinWithdrawalItems)
                                               Next
                                           Else
                                               filteredWithdrawalItems.AddRange(P.WithdrawalItems)
                                           End If
                                       Next

                                       Try
                                           Await PoolWithdrawal.PoolWithdrawalService.FillWithBlockchain(filteredWithdrawalItems, Logger).ConfigureAwait(False)
                                       Finally
                                           ExecutionTimeLogger.Stop($"PoolDepositsHandler.FillWithBlockchain.{runID} filtered trxs={filteredWithdrawalItems.Count} id={nftId}", st).ConfigureAwait(False).GetAwaiter().GetResult()
                                       End Try

                                       For Each W In filteredWithdrawalItems
                                           Select Case W.Coin.ToUpper
                                               Case "KDA" : W.TxId &= ":0"
                                               Case "ZIL", "ETC" : W.TxId = "0x" & W.TxId
                                           End Select

                                           Dim pList As New List(Of SqlParameter)
                                           pList.Add(New SqlParameter("@nftID", nftId))
                                           pList.Add(New SqlParameter("@poolTypeID", W.PoolType))
                                           pList.Add(New SqlParameter("@createDate", W.Date))
                                           pList.Add(New SqlParameter("@coinCode", W.Coin))
                                           pList.Add(New SqlParameter("@coinAmount", W.Amount))
                                           pList.Add(New SqlParameter("@toAddress", W.ToAddress))
                                           pList.Add(New SqlParameter("@txID", W.TxId))
                                           If Not String.IsNullOrEmpty(W.FromAddress) Then
                                               pList.Add(New SqlParameter("@fromAddress", W.FromAddress))
                                               pList.Add(New SqlParameter("@confirmations", W.Confirmations))
                                           End If

                                           Await DB.ExecuteNonQueryAsync(CN, "spSavePoolDeposit", pList.ToArray()).ConfigureAwait(False)
                                       Next

                                       ' update uncorfirmed transactions
                                       If GetMinPDDate(nftPoolData, False) <> DateTime.MinValue Then ' it will contain data if unconfirmed transactions in the last 7 days
                                           Dim pList As New List(Of SqlParameter)
                                           pList.Add(New SqlParameter("@nftID", nftId))
                                           pList.Add(New SqlParameter("@uncorfirmed", 1))
                                           pList.Add(New SqlParameter("@fromDate", Date.Today.AddDays(-7))) ' we will receive the latest unconfirmed trxs values within a week, but we will also be able to process them sequentially if we use the t2 variable.

                                           Dim dtUncorfirmed = Await DB.ExecuteDTAsync(CN, "spGetPoolDeposit", pList.ToArray()).ConfigureAwait(False)

                                           Dim uncorfirmedTrs = dtUncorfirmed.Select().Select(Function(x)
                                                                                                  Return New PoolWithdrawal.Model.PoolWithdrawalItem With {
                                                                           .TxId = GlobalStaffing.Common.ConvertString(x("txID")),
                                                                           .Coin = GlobalStaffing.Common.ConvertString(x("coinCode"))
                                                                           }
                                                                                              End Function).ToList()

                                           Try
                                               Await PoolWithdrawal.PoolWithdrawalService.FillWithBlockchain(uncorfirmedTrs, Logger).ConfigureAwait(False)
                                           Finally
                                               ExecutionTimeLogger.Stop($"PoolDepositsHandler.FillWithBlockchain.{runID} unconfirmed trxs={uncorfirmedTrs.Count} id={nftId}", st).ConfigureAwait(False).GetAwaiter().GetResult()
                                           End Try

                                           For Each item In uncorfirmedTrs.Where(Function(x) x.Confirmations <> 0)
                                               pList.Clear()
                                               pList.Add(New SqlParameter("@nftID", nftId))
                                               pList.Add(New SqlParameter("@txID", item.TxId))
                                               If Not String.IsNullOrEmpty(item.FromAddress) Then
                                                   pList.Add(New SqlParameter("@fromAddress", item.FromAddress))
                                               End If
                                               pList.Add(New SqlParameter("@confirmations", item.Confirmations))

                                               Await DB.ExecuteNonQueryAsync(CN, "spSavePoolDeposit", pList.ToArray()).ConfigureAwait(False)
                                           Next
                                       End If

                                       Await Task.Delay(500).ConfigureAwait(False)
                                   Catch ex As Exception
                                       Logger.Log("PoolDepositsHandler", $"Error saving pool deposit: {nftId} -  {ex.ToString }")
                                   Finally
                                       semaphore.Release()
                                   End Try
                                   InLoopTime = Now
                               End Function))
        Next

        Task.WhenAll(tasks).Wait()

        'check if pool didn't delay deposit
        DT = Await DB.ExecuteDTAsync(CN, "spGetLatestPoolDeposits", Nothing).ConfigureAwait(False)
        For Each R As DataRow In DT.Rows
            Dim lastDeposit = GlobalStaffing.Common.ConvertDate(R("confirmDate"))
            Dim avgDelay = GlobalStaffing.Common.ConvertInteger(R("avgDeposit"))
            Dim nftID = GlobalStaffing.Common.ConvertInteger(R("nftID"))
            Dim lastDepositProcessed = GlobalStaffing.Common.ConvertDate(R("lastDepositProcessed"))
            Dim notificationChatID = R("notificationChatID").ToString

            If lastDeposit < Today.AddDays(-5) OrElse avgDelay < 240 OrElse notificationChatID = "" Then
                Continue For
            End If

            Dim msg = ""

            If lastDeposit.AddMinutes(avgDelay * 1.4) < Now Then
                msg = $"Pool deposit is delayed or missing - Last successful deposit: {lastDeposit}.  Package: {nftID}"
            ElseIf lastDeposit.AddMinutes(60) < Now AndAlso lastDepositProcessed < #1/1/2024# Then
                msg = $"Pool deposit detected but not processed.  Package: {nftID}"
            End If

            If msg <> "" Then
                Dim lastNotification = GetLastNotification(nftID)

                Dim notificationsCount = 0
                Dim lastNotificationDate = DateTime.MinValue
                If lastNotification IsNot Nothing Then
                    notificationsCount = lastNotification.Count
                    lastNotificationDate = lastNotification.LastDt
                End If

                Dim ts = TimeSpan.FromHours(24)
                Dim nextMinDate = lastNotificationDate.Add(ts)

                If DateTime.Now <= nextMinDate Then Continue For

                If lastNotification Is Nothing Then
                    lastNotification = New DurationNotification With
                    {
                        .TransactionId = nftID
                    }
                End If

                AddNotification(lastNotification)

                _msgService.EnqueueMessage(notificationChatID, msg)
            End If

        Next
        Await ExecutionTimeLogger.Stop($"PoolDepositsHandler.GetPoolDeposits.{runID} finished", st).ConfigureAwait(False)
    End Function

    Private Function GetMinPDDate(lastPoolDepositData As LastPoolDepositData, confirmed As Boolean, Optional poolType As eNFTHarvestDataType = eNFTHarvestDataType.None, Optional coinCode As String = Nothing) As Date
        If lastPoolDepositData Is Nothing Then Return Date.MinValue
        Dim items As IEnumerable(Of LastPoolDepositItem)
        If poolType = eNFTHarvestDataType.None Then
            items = lastPoolDepositData.Pools.Values.SelectMany(Function(a) a.Coin.Values)
        Else
            If Not lastPoolDepositData.Pools.ContainsKey(poolType) Then Return Date.MinValue
            items = lastPoolDepositData.Pools(poolType).Coin.Values
        End If
        If Not String.IsNullOrEmpty(coinCode) Then
            items = items.Where(Function(x) String.Equals(x.Coin, coinCode, StringComparison.OrdinalIgnoreCase))
        End If
        Dim dates = items.Select(Function(x) If(confirmed, x.LastConfirmedDate, x.NotConfirmedDate)).Where(Function(x) x <> Date.MinValue)
        If Not dates.Any() Then Return Date.MinValue
        Return dates.Min()
    End Function

    Private Function GetCoinDates(lastPoolDepositData As LastPoolDepositData) As CoinDates
        If lastPoolDepositData Is Nothing Then Return Nothing
        Dim res As New CoinDates
        For Each pData In lastPoolDepositData.Pools
            Dim curCoinsDates As CoinDatePool = Nothing
            If Not res.Pools.TryGetValue(pData.Key, curCoinsDates) Then
                curCoinsDates = New CoinDatePool() With {.Coins = New Dictionary(Of String, Date)()}
                res.Pools(pData.Key) = curCoinsDates
            End If
            curCoinsDates.FromDate = GetStartDate(lastPoolDepositData, pData.Key)
            For Each coin In pData.Value.Coin
                Dim curMinDate = GetStartDate(lastPoolDepositData, pData.Key, coin.Key)
                If curCoinsDates.Coins.ContainsKey(coin.Key) Then
                    If curCoinsDates.Coins(coin.Key) > curMinDate Then
                        curCoinsDates.Coins(coin.Key) = curMinDate
                    End If
                Else
                    curCoinsDates.Coins(coin.Key) = curMinDate
                End If
            Next
        Next
        Return res
    End Function

    Private Function GetStartDate(nftPoolData As LastPoolDepositData, poolType As eNFTHarvestDataType, Optional coinCode As String = Nothing) As Date
        Dim startDt As New DateTime(DateTime.Now.Year, 1, 1) ' begin of current year
        Dim dt2 = GetMinPDDate(nftPoolData, False, poolType, coinCode) ' the latest unconfirmed date within week
        If nftPoolData IsNot Nothing Then
            Dim dt1 = GetMinPDDate(nftPoolData, True, poolType, coinCode)
            If dt1 > dt2 Then
                startDt = dt1.AddSeconds(30)
            ElseIf dt2 > startDt Then
                startDt = dt2.AddHours(-1)
            End If
        End If

        Return startDt
    End Function

    Private Shared Function FillLatestPoolDepositData(DT As DataTable) As Dictionary(Of Integer, LastPoolDepositData)
        Dim latestPoolDepositData As New Dictionary(Of Integer, LastPoolDepositData)()
        For Each poolR As DataRow In DT.Rows
            Dim pNftId = GlobalStaffing.Common.ConvertInteger(poolR("nftID"))
            Dim curPoolDepositData As LastPoolDepositData = Nothing
            If Not latestPoolDepositData.TryGetValue(pNftId, curPoolDepositData) Then
                curPoolDepositData = New LastPoolDepositData()
                latestPoolDepositData.Add(pNftId, curPoolDepositData)
            End If
            Dim poolType = CType(GlobalStaffing.Common.ConvertInteger(poolR("poolTypeID")), eNFTHarvestDataType)
            Dim val = New LastPoolDepositItem With {
                    .Coin = GlobalStaffing.Common.ConvertString(poolR("coinCode")),
                    .LastConfirmedDate = GlobalStaffing.Common.ConvertDate(poolR("confirmDate")),
                    .NotConfirmedDate = GlobalStaffing.Common.ConvertDate(poolR("notConfirmDate")),
                    .LastConfirmedTxId = GlobalStaffing.Common.ConvertString(poolR("confirmTxID"))
                }
            If Not curPoolDepositData.Pools.ContainsKey(poolType) Then
                curPoolDepositData.Pools(poolType) = New LastPoolDepositCoinData() 'New List(Of LastPoolDepositItem) From {val}
                curPoolDepositData.Pools(poolType).Coin(val.Coin) = val
            Else
                curPoolDepositData.Pools(poolType).Coin(val.Coin) = val
            End If
        Next

        Return latestPoolDepositData
    End Function

    Private Shared reliableConfirmationsJson As String
    Private Shared Function GetReliableConfirmationsJson() As String
        If String.IsNullOrEmpty(reliableConfirmationsJson) Then
            Dim data = GetReliableConfirmations().Select(Function(b) New With {
                .coinCode = b.Key,
                .reliableCount = b.Value
            }).ToList()
            reliableConfirmationsJson = Newtonsoft.Json.JsonConvert.SerializeObject(data)
        End If
        Return reliableConfirmationsJson
    End Function

    Private Shared reliableConfirmations As Dictionary(Of String, Integer)
    Private Shared Function GetReliableConfirmations() As Dictionary(Of String, Integer)
        If reliableConfirmations Is Nothing Then
            Dim coins = GetCoinList().GetAwaiter.GetResult()
            Dim coinsConfirmations As New Dictionary(Of String, Integer)
            For Each coin In coins.Where(Function(x) Not x.isBBNetwork)
                Try
                    Dim rCount = GlobalStaffingCrypto.Crypto.GetReliablleConfirmationCount(coin)
                    coinsConfirmations.Add(coin.CoinCode, rCount)
                Catch
                End Try
            Next
            reliableConfirmations = coinsConfirmations
        End If
        Return reliableConfirmations
    End Function

    Private Sub AddNotification(dn As DurationNotification)
        Dim key = $"nih_{dn.TransactionId}"
        dn.Count += 1
        dn.LastDt = DateTime.Now
        _cache.Insert(key, dn, New CreatePolicy(TimeSpan.FromHours(72), True), True, False)
    End Sub

    Private Function GetLastNotification(id As Integer) As DurationNotification
        Dim key = $"nih_{id}"
        Return DirectCast(_cache.Get(key), DurationNotification)
    End Function

    Private Class LastPoolDepositData
        Property Pools As Dictionary(Of eNFTHarvestDataType, LastPoolDepositCoinData) = New Dictionary(Of eNFTHarvestDataType, LastPoolDepositCoinData)()
    End Class

    Private Class LastPoolDepositCoinData
        Property Coin As Dictionary(Of String, LastPoolDepositItem) = New Dictionary(Of String, LastPoolDepositItem)()
    End Class

    Private Class LastPoolDepositItem
        Property LastConfirmedTxId As String
        Property LastConfirmedDate As Date
        Property NotConfirmedDate As Date
        Property Coin As String
    End Class
End Class
