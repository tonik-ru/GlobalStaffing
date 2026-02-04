Option Strict On
Imports System.Data.SqlClient
Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports System.Security.Policy
Imports System.Threading
Imports System.Xml.Serialization
Imports F2Pool.Model.V1
Imports F2Pool.Model.Web
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.DbAccess
Imports GlobalStaffing.GetNFTAssetInput
Imports GlobalStaffing.GetNFTStatsResult
Imports GlobalStaffingService.Antpool
Imports HtmlAgilityPack
Imports NBitcoin
Imports NBitcoin.Scripting.PubKeyProvider
Imports Newtonsoft.Json
Imports Nicehash.Api
Imports Nicehash.Client
Imports Nicehash.Model
Imports Nicehash.Model.MiningRig2
Imports Org.BouncyCastle.Asn1

<WorkingPeriod(900, 800)>
Public Class NftHarvestStatsHandler
    Inherits CommonHandlerBase

    Private _msgService As MessagesService

    Public Sub New()
        _msgService = ServiceFactory.GetMessagesService()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim alerts As New List(Of alert)

            Dim runID = Logger.newID()
            Dim whereStr = "NftHarvestStatsHandler.RunAsync"
            Logger.Info(whereStr, $"{runID} started", True)

            Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetNFTHarvestData", Nothing).ConfigureAwait(False)
            DS.Tables(0).TableName = "nft"
            DS.Tables(1).TableName = "coin"
            DS.Relations.Add(New DataRelation("coins", DS.Tables("nft").Columns("id"), DS.Tables("coin").Columns("nftid")))

            Logger.Info(whereStr, $"{runID} spGetNFTHarvestData processed", True)

            Dim testWhere As String = ""

            For Each rNFT As DataRow In DS.Tables("nft").Select(testWhere).ToList
                Logger.Info(whereStr, $"{runID} nftId - {rNFT("id")} started", True)

                Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
                Dim harvestList As List(Of NFTHarvestData)
                Using temp = New IO.StringReader(rNFT("harvestData").ToString)
                    harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
                End Using
                'If harvestList(0).accountName <> "bkSub157" Then
                '    Continue For
                'End If
                'If rNFT("id").ToString <> "162" Then
                '    Continue For
                'End If
                Dim data As New List(Of HarvesterFullData)
                Dim tasks As List(Of Task)
                Try
                    Dim locks As New Dictionary(Of eNFTHarvestDataType, SemaphoreSlim)
                    locks.Add(eNFTHarvestDataType.viaBTC, New SemaphoreSlim(1, 1))
                    locks.Add(eNFTHarvestDataType.eZil, New SemaphoreSlim(1, 1))
                    locks.Add(eNFTHarvestDataType.Antpool, New SemaphoreSlim(1, 1))
                    locks.Add(eNFTHarvestDataType.niceHash, New SemaphoreSlim(1, 1))
                    locks.Add(eNFTHarvestDataType.F2Pool, New SemaphoreSlim(1, 1))
                    locks.Add(eNFTHarvestDataType.emcd, New SemaphoreSlim(1, 1))
                    locks.Add(eNFTHarvestDataType.Miningcore, New SemaphoreSlim(1, 1))

                    tasks = harvestList.Select(Function(H)
                                                   Return Task.Run(Async Function()
                                                                       Dim tmpsw = New Stopwatch()
                                                                       tmpsw.Start()
                                                                       Logger.Info(whereStr, $"{runID} {H.type} [{rNFT("id")}] started", True)
                                                                       Try
                                                                           Dim hfd = New HarvesterFullData() With {.PoolTypeId = CInt(H.type)}
                                                                           Select Case H.type
                                                                               Case eNFTHarvestDataType.viaBTC
                                                                                   Await CollectViaBtcData(rNFT, hfd, H)
                                                                                   Await ProcessViaBTCBalance(rNFT, hfd, H)
                                                                               Case eNFTHarvestDataType.eZil
                                                                                   Await CollectZilData(rNFT, hfd, H)
                                                                                   Await ProcessZilBalance(rNFT, hfd, H)
                                                                               Case eNFTHarvestDataType.Antpool
                                                                                   Await CollectAntpoolData(rNFT, hfd, H)
                                                                                   Await ProcessAntpoolBalance(rNFT, hfd, H)
                                                                               Case eNFTHarvestDataType.niceHash
                                                                                   Await CollectNiceHashData(hfd, H)
                                                                                   Await ProcessNiceHashBalance(rNFT, hfd, H)
                                                                               Case eNFTHarvestDataType.F2Pool
                                                                                   Await CollectF2PoolData(rNFT, hfd, H)
                                                                                   Await ProcessF2PoolBalance(rNFT, hfd, H)
                                                                               Case eNFTHarvestDataType.emcd
                                                                                   Await CollectEmcdData(rNFT, hfd, H)
                                                                                   Await ProcessEmcdBalance(rNFT, hfd, H)
                                                                               Case eNFTHarvestDataType.Miningcore
                                                                                   Await CollectMiningcoreData(rNFT, hfd, H)
                                                                                   Await ProcessMiningcoreBalance(rNFT, hfd, H)
                                                                                   Await ProcessMiningcoreEarnings(rNFT, hfd, H)
                                                                           End Select

                                                                           If hfd.WorkerData?.Count > 0 Then
                                                                               Dim workerNames = String.Join(",", hfd.WorkerData.Where(Function(x) Not String.IsNullOrWhiteSpace(x.name) AndAlso x.dayHashrate > 0).Select(Function(x) x.name))
                                                                               Await ProcessMissedWorkers(GlobalStaffing.Common.ConvertInteger(rNFT("id")), workerNames, H.poolURLinternal)
                                                                           End If

                                                                           If hfd.TotalUnits > 0 Then
                                                                               Await locks(H.type).WaitAsync.ConfigureAwait(False)
                                                                               Try
                                                                                   data.Add(hfd)
                                                                               Finally
                                                                                   locks(H.type).Release()
                                                                               End Try
                                                                           End If
                                                                       Catch ex As TaskCanceledException
                                                                           Throw New TaskCanceledException($"Cannot reach Pool nftid: {rNFT("id").ToString} pool: {[Enum].GetName(GetType(eNFTHarvestDataType), H.type)} err: {ex.Message}", ex)
                                                                       Catch ex As Exception
                                                                           Throw New Exception($"Error collecting Pool Stats nftid: {rNFT("id").ToString} pool: {[Enum].GetName(GetType(eNFTHarvestDataType), H.type)} err: {ex.Message}", ex)
                                                                       End Try
                                                                       Logger.Info(whereStr, $"{runID} {eNFTHarvestDataType.viaBTC} [{rNFT("id")}] ended in {tmpsw.Elapsed}", True)
                                                                   End Function)
                                               End Function).ToList

                    Await Task.WhenAll(tasks).ConfigureAwait(False)

                Catch ex As AggregateException
                    ex.InnerExceptions.ToList.ForEach(Sub(x)
                                                          If TypeOf x IsNot TaskCanceledException Then
                                                              Logger.Log("NftHarvestStatsHandler.RunAsync", x)
                                                          End If
                                                      End Sub)
                    Continue For
                End Try

                Logger.Info(whereStr, $"{runID} nftId - {rNFT("id")} saving", True)

                If data.Count > 1 Then
                    Dim newHfd = New HarvesterFullData()

                    Dim houredDatapoints As New Dictionary(Of Date, List(Of dataPoint))
                    Dim workerData As New List(Of viaBTCWorkerDetailshort)

                    Dim totalUnits = 0
                    Dim otherActiveUnits = 0
                    Dim maxActiveUnits = 0
                    For Each hfd In data
                        Dim curHouredDatapoints = hfd.Datapoints.GroupBy(Function(g) g.dt.Date.AddHours(g.dt.Hour))

                        For Each curHour In curHouredDatapoints
                            If Not houredDatapoints.ContainsKey(curHour.Key) Then
                                houredDatapoints(curHour.Key) = New List(Of dataPoint)
                            End If
                            houredDatapoints(curHour.Key).Add(New dataPoint With {
                                                            .dt = curHour.Key,
                                                            .hashrate = curHour.Sum(Function(x) x.hashrate),
                                                            .rejectrate = curHour.Sum(Function(x) x.rejectrate),
                                                            .unitOfMesure = curHour.First.unitOfMesure,
                                                            .poolTypeId = hfd.PoolTypeId
                                                        })
                        Next

                        If hfd.ActiveUnits > maxActiveUnits Then
                            If maxActiveUnits > 0 Then
                                otherActiveUnits += maxActiveUnits
                            End If
                            maxActiveUnits = hfd.ActiveUnits
                            totalUnits = hfd.TotalUnits
                        Else
                            otherActiveUnits += hfd.ActiveUnits
                        End If
                        workerData.AddRange(hfd.WorkerData)
                    Next
                    newHfd.PendingBalances = data.SelectMany(Function(x) x.PendingBalances).GroupBy(Function(x) x.Key, Function(x, y) New KeyValuePair(Of String, Decimal)(x, y.Sum(Function(z) z.Value))).ToList.ToDictionary(Function(x) x.Key, Function(y) y.Value)
                    newHfd.PoolEarnings = data.SelectMany(Function(x) x.PoolEarnings).GroupBy(Function(kvp) kvp.Key).ToDictionary(
                                        Function(g) g.Key,
                                        Function(g) g.SelectMany(Function(kvp) If(kvp.Value, New List(Of Earning)())).Where(Function(i) Not String.IsNullOrEmpty(i.BlockTxId)).ToList()
                                   )

                    For Each hDp In houredDatapoints.Where(Function(x) x.Value.Count = data.Count)
                        Dim wMaxHr = hDp.Value.OrderByDescending(Function(x) x.hashrate).First()
                        newHfd.Datapoints.Add(wMaxHr)
                    Next

                    newHfd.Datapoints = newHfd.Datapoints.OrderBy(Function(x) x.dt).ToList()

                    Dim grp2 = workerData.GroupBy(Function(x) x.name)
                    For Each g In grp2
                        newHfd.WorkerData.Add(New viaBTCWorkerDetailshort With {
                                                            .name = g.Key,
                                                            .hourHashrate = g.Sum(Function(x) x.hourHashrate),
                                                            .minHashrate = g.Sum(Function(x) x.minHashrate),
                                                            .lastShare = g.Where(Function(x) x.lastShare IsNot Nothing) _
                                                                               .Select(Function(x) x.lastShare) _
                                                                               .DefaultIfEmpty(Nothing) _
                                                                               .Max(),
                                                            .reconnects = g.Max(Function(x) x.reconnects),
                                                            .rejectRate = g.Max(Function(x) x.rejectRate)
                                                        })
                    Next

                    newHfd.DownUnits.AddRange(newHfd.WorkerData.Where(Function(x) x.minHashrate <= 0).Select(Function(x) x.name))
                    newHfd.ActiveUnits = newHfd.WorkerData.Where(Function(x) x.minHashrate > 0).Count
                    newHfd.TotalUnits = totalUnits + otherActiveUnits
                    newHfd.RunId = runID

                    Try
                        Await SaveUnitData(rNFT, newHfd, alerts)
                    Catch ex As Exception
                        Logger.Log("NftHarvestStatsHandler.RunAsync", New Exception($"Error saving stats nftID: {rNFT("id")}", ex))
                        Continue For
                    End Try
                Else
                    If data.Count > 0 AndAlso data(0).TotalUnits > 0 Then
                        For Each dp In data(0).Datapoints
                            dp.poolTypeId = data(0).PoolTypeId
                        Next
                        data(0).RunId = runID
                        Try
                            Await SaveUnitData(rNFT, data(0), alerts)
                        Catch ex As Exception
                            Logger.Log("NftHarvestStatsHandler.RunAsync", New Exception($"Error saving stats nftID: {rNFT("id")}", ex))
                            Continue For
                        End Try
                    End If
                End If
                Logger.Info(whereStr, $"{runID} nftId - {rNFT("id")} saved and ended", True)
            Next

            If alerts.Count > 0 Then
                ProcessAlerts(alerts)
            End If
            Logger.Info(whereStr, $"{runID} processed alerts", True)
            Try
                Await CollectBlockchainStats().ConfigureAwait(False)
            Catch ex As Exception
                Logger.Log("NftHarvestStatsHandler.RunAsync", New Exception("Error collecting Blockchain Stats", ex))
            End Try
            Logger.Info(whereStr, $"{runID} CollectBlockchainStats and ended", True)
        Catch ex As Exception
            Logger.Log("NftHarvestStatsHandler.RunAsync", ex)
        End Try


    End Function

    Private Async Function ProcessMiningcoreBalance(rNFT As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        Dim client = New MiningcoreClient.Client()

        Dim b = Await client.BalancesAsync(New MiningcoreClient.GetBalancesRequest With {.ApiKey = h.apiKey})
        If b?.Balances?.Any() <> True Then Return
        For Each curB In b.Balances
            If hfd.PendingBalances.ContainsKey(curB.Coin.ToUpper) = False Then
                hfd.PendingBalances.Add(curB.Coin.ToUpper, 0)
            End If
            hfd.PendingBalances(curB.Coin.ToUpper) += curB.Amount
        Next
    End Function

    Private Async Function ProcessMiningcoreEarnings(rNFT As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        Dim epoch = New DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        Dim client = New MiningcoreClient.Client()

        Dim earnings As New List(Of MiningcoreClient.Earning)
        Dim pageNum = 0
        Dim itemsPerPage = 100
        While True
            Dim earningsResp As MiningcoreClient.GetEarningsResponse = Nothing
            For tryCount = 1 To 3
                Try
                    earningsResp = Await client.EarningsAsync(h.accessKey, Nothing, pageNum, itemsPerPage)
                    earnings.AddRange(earningsResp.Data)

                    If Not earningsResp.HasMore Or earningsResp.Data.LastOrDefault()?.Created < New DateTimeOffset(Date.Now.AddDays(-7)) = True Then Exit While
                    pageNum += 1
                    Await Task.Delay(100)
                    Exit For
                Catch ex As TaskCanceledException
                    'try again
                End Try

                If tryCount = 3 Then
                    Throw New TaskCanceledException($"Failed to get Miningcore earnings nftid {rNFT("id").ToString}")
                End If
                Await Task.Delay(2000)
            Next
        End While

        For Each earnItem In earnings
            If hfd.PoolEarnings.ContainsKey(earnItem.Coin.ToUpper) = False Then
                hfd.PoolEarnings.Add(earnItem.Coin.ToUpper, New List(Of Earning))
            End If
            hfd.PoolEarnings(earnItem.Coin.ToUpper).Add(New Earning With {
                                        .PoolTypeID = hfd.PoolTypeId,
                                        .Amount = earnItem.Amount,
                                        .BlockTxId = If(String.IsNullOrEmpty(earnItem.BlockTxId), earnItem.Id.ToString(), earnItem.BlockTxId),
                                        .CreatedAt = earnItem.Created.DateTime.ToLocalTime()
                                    })
        Next
    End Function

    Private Async Function CollectMiningcoreData(rNFT As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        Dim epoch = New DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        Dim client = New MiningcoreClient.Client()
        Dim coins = rNFT.GetChildRows("coins").Select(Function(x) x("coin").ToString()).ToList()

        For Each coin In coins
            Dim workers As New List(Of MiningcoreClient.WorkerDetail)
            Dim pageNum = 0
            Dim itemsPerPage = 100
            Dim totalWorkers = 0
            While True
                Dim workersResp As MiningcoreClient.WorkerDetailsResponse = Nothing
                For tryCount = 1 To 3
                    Try
                        workersResp = Await client.WorkersAsync(h.accessKey, coin, pageNum, itemsPerPage)
                        workers.AddRange(workersResp.Workers)
                        totalWorkers = workersResp.TotalCount

                        If Not workersResp.HasMore Then Exit While
                        pageNum += 1
                        Await Task.Delay(100)
                        Exit For
                    Catch ex As TaskCanceledException
                        'try again
                    End Try

                    If tryCount = 3 Then
                        Throw New TaskCanceledException($"Failed to get Miningcore workers nftid {rNFT("id").ToString}")
                    End If
                    Await Task.Delay(2000)
                Next
            End While

            If totalWorkers = 0 Then
                Continue For
            End If

            hfd.TotalUnits += totalWorkers
            Dim inactiveWorkers = workers.Where(Function(x) x.Status <> "online").ToList()
            hfd.ActiveUnits += totalWorkers - inactiveWorkers.Count

            hfd.DownUnits.AddRange(inactiveWorkers.Select(Function(x) x.Worker))

            hfd.WorkerData.AddRange(workers.Select(Function(x) New viaBTCWorkerDetailshort With {
                                                                    .name = x.Worker.ToLower.Replace($"{h.userID.ToLower }.", ""),
                                                                    .minHashrate = CLng(x.Hashrate10min),
                                                                    .hourHashrate = CLng(x.Hashrate1hr),
                                                                    .dayHashrate = CLng(x.Hashrate1d),
                                                                    .lastShare = epoch.AddSeconds(x.LastActive).ToLocalTime(),
                                                                    .reconnects = CInt(x.ConnectionsCount24hrs),
                                                                    .rejectRate = x.RejectionPercent}))


            Dim presentationUnit = "G"
            Dim multiplier As Decimal = 0.000000001D ' hash to Gh multiplier
            Dim hrates = Await client.MinerPerformanceAsync(h.accessKey, coin, MiningcoreClient.SampleInterval.Hour)

            For Each hrc In hrates.Data
                hfd.Datapoints.Add(New dataPoint With {
                                   .dt = epoch.AddSeconds(hrc.Created).ToLocalTime(),
                                   .hashrate = hrc.Hashrate * multiplier,
                                   .rejectrate = hrc.Rejectrate,
                                   .unitOfMesure = presentationUnit})
            Next
        Next

        Await Task.Delay(500).ConfigureAwait(False)
    End Function

    Private Async Function ProcessEmcdBalance(rNFT As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        Dim client = New emcd.ApiClient(h.apiKey)
        Dim coins = rNFT.GetChildRows("coins").Select(Function(x) x("coin").ToString()).ToList()

        Dim b = Await client.GetInfo()
        If b?.coins?.Any() <> True Then Return
        For Each coin In coins
            coin = coin.ToLower()
            If Not b.coins.ContainsKey(coin) Then Continue For

            If hfd.PendingBalances.ContainsKey(coin.ToUpper) = False Then
                hfd.PendingBalances.Add(coin.ToUpper, 0)
            End If
            hfd.PendingBalances(coin.ToUpper) += b.coins(coin).balance
        Next
    End Function

    Private Async Function CollectEmcdData(rNFT As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        Dim epoch = New DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        Dim client = New emcd.ApiClient(h.apiKey)
        Dim coins = rNFT.GetChildRows("coins").Select(Function(x) x("coin").ToString()).ToList()

        For Each coin In coins
            Dim statsRes As emcd.Model.GetWorkersDetailsResponse = Nothing
            For tryCount = 1 To 3
                Try
                    statsRes = Await client.GetWorkersDetails(coin)
                    Exit For
                Catch ex As TaskCanceledException
                    'try again
                End Try

                If tryCount = 3 Then
                    Throw New TaskCanceledException($"Failed to get emcd workers details nftid {rNFT("id")}")
                End If
                Await Task.Delay(2000)
            Next

            Dim totalWorkers = statsRes.total_count.dead_count + statsRes.total_count.inactive + statsRes.total_count.active ' workaround becasuse of some bug on their side

            If totalWorkers = 0 Then
                Continue For
            End If

            hfd.TotalUnits += totalWorkers
            hfd.ActiveUnits += statsRes.total_count.active

            If statsRes.details?.Any() Then
                hfd.DownUnits.AddRange(statsRes.details.Where(Function(x) x.active = 0).Select(Function(x) x.worker))

                hfd.WorkerData.AddRange(statsRes.details.Select(Function(x) New viaBTCWorkerDetailshort With {
                                                                     .name = x.worker.ToLower.Replace($"{h.userID.ToLower }.", ""),
                                                                     .minHashrate = x.hashrate,
                                                                     .hourHashrate = x.hashrate1h,
                                                                     .dayHashrate = x.hashrate24h}))
            End If

            Dim presentationUnit = "G"
            Dim multiplier As Decimal = 0.000000001D ' hash to Gh multiplier
            Dim hrates = Await client.GetHashrate(coin)

            For Each hrc In hrates.data.hrs.week.tsHrsAvg
                hfd.Datapoints.Add(New dataPoint With {
                                   .dt = epoch.AddSeconds(hrc.Key).ToLocalTime(),
                                   .hashrate = CDec(hrc.Value) * multiplier,
                                   .rejectrate = If(hrates.data.hrs.week.rejectsAvg.ContainsKey(hrc.Key), hrates.data.hrs.week.rejectsAvg(hrc.Key), 0),
                                   .unitOfMesure = presentationUnit})
            Next
        Next

        Await Task.Delay(500).ConfigureAwait(False)
    End Function

    Private Async Function ProcessMissedWorkers(nftId As Integer, workerNames As String, poolURL As String) As Task
        If String.IsNullOrWhiteSpace(workerNames) Then
            Return
        End If

        Dim pList = ParametersList.Create("@nftID", nftId) _
                                .Add("@poolURL", poolURL) _
                                .Add("@workers", workerNames)
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveMissedWorkers", pList.ToArray, 180).ConfigureAwait(False)
    End Function

    Private Async Function SaveUnitData(rNft As DataRow, hfd As HarvesterFullData, alerts As List(Of alert)) As Task
        Dim formatSettings As New JsonSerializerSettings With {.DateFormatString = "yyyy-MM-dd HH:00"}
        Dim formatAccurateTimeSettings As New JsonSerializerSettings With {.DateFormatString = "yyyy-MM-dd HH:mm:ss"}
        Dim jsonStats = Newtonsoft.Json.JsonConvert.SerializeObject(hfd.Datapoints, formatSettings)
        Dim jsonWorkers = Newtonsoft.Json.JsonConvert.SerializeObject(hfd.WorkerData, formatAccurateTimeSettings)
        Dim pList = ParametersList.Create("@nftID", rNft("id")) _
                                .Add("@total", hfd.TotalUnits) _
                                .Add("@active", hfd.ActiveUnits) _
                                .Add("@stats", jsonStats) _
                                .Add("@workers", jsonWorkers)
        If hfd.DownUnits.Count > 0 Then pList.Add("@inactiveWorkers", Join(hfd.DownUnits.ToArray, ","))

        Dim DTStat = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveNFTMiningStat", pList.ToArray, 360).ConfigureAwait(False)
        Dim whereStr = "NftHarvestStatsHandler.SaveUnitData"
        Logger.Info(whereStr, $"{hfd.RunId} nftId - {rNft("id")} spSaveNFTMiningStat ended", True)

        'alert operator about unit down
        If DTStat.Rows.Count > 0 Then
            alerts.AddRange(DTStat.Select("").Select(Function(x)
                                                         Dim status As String
                                                         Select Case CInt(x("activeStatus").ToString)
                                                             Case 1 : status = "active"
                                                             Case 2 : status = "lowhash"
                                                             Case 3 : status = "interrupt"
                                                             Case 4 : status = "down"
                                                             Case Else : status = "unknown"
                                                         End Select

                                                         Return New alert With {.assetName = x("internalName").ToString,
                                                                                .location = x("location").ToString,
                                                                                .nftID = CInt(x("nftID").ToString),
                                                                                .statusID = CInt(x("activeStatus").ToString),
                                                                                .status = status}
                                                     End Function))
        End If

        'earning
        For Each item In hfd.PoolEarnings
            Dim coinCode As String = item.Key
            Dim jsonEarnings = Newtonsoft.Json.JsonConvert.SerializeObject(item.Value, formatSettings)

            For Each earning In item.Value
                Dim pListEarning = ParametersList.Create("@nftID", rNft("id")) _
                    .Add("@coinCode", coinCode) _
                    .Add("@earningsJson", jsonEarnings)
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSavePoolEarnings", pListEarning.ToArray, 180).ConfigureAwait(False)
            Next
        Next
        Logger.Info(whereStr, $"{hfd.RunId} nftId - {rNft("id")} PoolEarnings ended", True)

        'pending balances
        For Each item In hfd.PendingBalances
            Dim coinCode As String = item.Key
            Dim amount As Decimal = item.Value

            pList = ParametersList.Create("@nftID", rNft("id")) _
                .Add("@coinCode", coinCode) _
                .Add("@balance", amount)

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerNftPendingBalance", pList.ToArray, 180).ConfigureAwait(False)
        Next
        Logger.Info(whereStr, $"{hfd.RunId} nftId - {rNft("id")} PendingBalances ended", True)
    End Function

    Private Sub ProcessAlerts(alerts As List(Of alert))

        Dim Msg As New Text.StringBuilder

        Dim locations = alerts.GroupBy(Function(x) New With {Key .location = x.location, Key .status = x.status}).Where(Function(x) x.Count > 5).ToList
        For Each L In locations
            Dim txt = $"Location {L.Key.location}  [{L.Key.status}]  <b>{L.Count } alerts</b>"
            If L.Count > 10 Then
                txt &= " Pool: "
                Dim nftIDs = alerts.Where(Function(x) x.location = L.Key.location And x.status = L.Key.status).Select(Function(x) x.nftID).Distinct.ToList
                For Each ID In nftIDs
                    Dim ds = SessionBasket.LoadNFTs(0, 0, 0, False, False, False, eSearchType.Any, "", Nothing, eLogicalOperator.None, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, eLock.None, 0, ID)
                    Dim R = ds.Tables("nft").Rows(0)
                    Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
                    Dim harvestList As List(Of NFTHarvestData)
                    Using temp = New IO.StringReader(R("harvestData").ToString)
                        harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
                    End Using
                    For Each H In harvestList
                        txt &= $" <a href='{H.poolURL}'>{ID.ToString}</a>"
                    Next
                Next
            End If
            Msg.AppendLine(txt)

            If Msg.Length > 4000 Then
                _msgService.EnqueueMessage(eTelegramDestination.MDAlert, Left(Msg.ToString, 4095))
                Msg.Clear()
            End If

            alerts.RemoveAll(Function(x) x.location = L.Key.location AndAlso x.status = L.Key.status)
        Next
        If Msg.Length > 0 Then
            _msgService.EnqueueMessage(eTelegramDestination.MDAlert, Left(Msg.ToString, 4095))
            Msg.Clear()
        End If



        Dim locations2 = alerts.GroupBy(Function(x) x.location).ToList
        For Each L In locations2
            If Msg.Length > 0 Then
                Msg.AppendLine("")
            End If
            Msg.AppendLine($"Issues detected in {L.Key}:")

            Dim grouped = alerts.Where(Function(x) x.location = L.Key).GroupBy(Function(x) x.status).ToList
            For Each g In grouped
                Msg.AppendLine()
                Dim txt = $"{g.Key}{vbCrLf}" & Join(g.ToList.Select(Function(x) $"{x.assetName}  [{x.nftID}]").ToArray, vbCrLf)

                If Msg.Length > 0 AndAlso Msg.Length + txt.Length > 4000 Then
                    _msgService.EnqueueMessage(eTelegramDestination.MDAlert, Left(Msg.ToString, 4095))
                    Msg.Clear()
                End If
                Msg.AppendLine(txt)
            Next
        Next
        If Msg.Length > 0 Then
            _msgService.EnqueueMessage(eTelegramDestination.MDAlert, Left(Msg.ToString, 4095))
            Msg.Clear()
        End If

    End Sub

    Private logDict As New Dictionary(Of eLogErrorType, DateTime)
    Private Sub LogError(ProcessType As eLogErrorType, ErrLocation As String, ErrText As String)
        Dim lastDate As DateTime
        logDict.TryGetValue(ProcessType, lastDate)

        If lastDate = DateTime.MinValue Then
            logDict(ProcessType) = Now
        End If

        If lastDate = DateTime.MinValue OrElse lastDate.AddMinutes(30) > Now Then
            Exit Sub
        End If

        logDict(ProcessType) = Now
        Logger.Log(ErrLocation, ErrText)
    End Sub
    Public Enum eLogErrorType
        none = 0
        Zil = 1
        f2Pool = 2
        viaBTC = 3
    End Enum
    Private Async Function ProcessViaBTCBalance(rNft As DataRow, hfd As HarvesterFullData, harvestData As NFTHarvestData) As Task
        If harvestData.apiKey <> "" AndAlso harvestData.userID <> "" Then
            Using client = New HttpClient
                Dim url = "http://10.50.100.81:8002/ViaBtcService/rest/GetAccountBalanceV2"
                Dim payload = "{""request"": {""ApiKey"": """ & harvestData.apiKey & """,""SubAccountId"": " & harvestData.userID & ",""CoinCode"": ""BTC""}}"

                Dim req = New HttpRequestMessage(HttpMethod.Post, url) With {
                                            .Content = New StringContent(payload, Text.Encoding.UTF8, "application/json")
                                        }

                Try
                    Dim res = Await client.SendAsync(req).ConfigureAwait(False)
                    Dim response = Await res.Content.ReadAsStringAsync.ConfigureAwait(False)
                    Dim balances = Newtonsoft.Json.JsonConvert.DeserializeObject(response, GetType(Generic.Dictionary(Of String, Object)))
                    Dim b As Dictionary(Of String, Object) = CType(balances, Dictionary(Of String, Object))
                    Dim balances2 As List(Of Balance) = CType(Newtonsoft.Json.JsonConvert.DeserializeObject(b("Balances").ToString, GetType(Generic.List(Of Balance))), List(Of Balance))
                    For Each item In balances2.Where(Function(x)
                                                         Select Case x.Coin
                                                             Case "BTC", "ETC", "DOGE", "LTC", "ETH", "ZIL", "TRX"
                                                                 Return True
                                                             Case Else
                                                                 Return False
                                                         End Select
                                                     End Function)
                        If hfd.PendingBalances.ContainsKey(item.Coin.ToUpper) = False Then
                            hfd.PendingBalances.Add(item.Coin.ToUpper, 0)
                        End If
                        hfd.PendingBalances(item.Coin.ToUpper) += CDec(item.Balance)
                    Next

                Catch ex As Net.WebException
                    Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
                    Logger.Log("NftHarvestStatsHandler.ProcessViaBTCBalance", sr.ReadToEnd)
                Catch ex As Exception
                    Logger.Log("NftHarvestStatsHandler.ProcessViaBTCBalance", ex)
                End Try
            End Using
        End If
    End Function
    Private Async Function ProcessZilBalance(rNft As DataRow, hfd As HarvesterFullData, harvestData As NFTHarvestData) As Task
        Return

        Dim balances As zilBalances
        Try
            Using client = New Net.WebClient()
                Dim url = $"https://billing.ezil.me/v2/accounts/{harvestData.accessKey}"
                Dim res = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                balances = Newtonsoft.Json.JsonConvert.DeserializeObject(Of zilBalances)(res, New JsonSerializerSettings With {.NullValueHandling = NullValueHandling.Ignore})
            End Using
        Catch ex As Exception
            LogError(eLogErrorType.Zil, "NftHarvestStatsHandler.ProcessZilBalance", "failed to retrieve eZil balance . nftID: " & rNft("id").ToString & " res: " & ex.Message)
            Return
        End Try

        If balances.created_at < #1/1/2000# Then
            Return
        End If

        For Each B As zilBalance In balances.balances.Where(Function(x)
                                                                If x.amount = 0 Then
                                                                    Return False
                                                                End If
                                                                Select Case x.coin.ToUpper
                                                                    Case "BTC", "ETC", "DOGE", "LTC", "ETH", "ZIL", "TRX"
                                                                        Return True
                                                                    Case Else
                                                                        Return False
                                                                End Select
                                                            End Function)

            If hfd.PendingBalances.ContainsKey(B.coin.ToUpper) = False Then
                hfd.PendingBalances.Add(B.coin.ToUpper, 0)
            End If
            hfd.PendingBalances(B.coin.ToUpper) += CDec(B.amount)
        Next
    End Function
    Private Async Function ProcessNiceHashBalance(rNft As DataRow, hfd As HarvesterFullData, harvestData As NFTHarvestData) As Task
        Dim conf As Configuration = FillNiceHashConf(harvestData)

        Dim accApi = New AccountingApi(conf)
        Dim accBalances = accApi.GetAllAccountBalances().Currencies.Where(Function(x) x.Active.HasValue AndAlso x.Active.Value)

        For Each accBalance In accBalances
            If hfd.PendingBalances.ContainsKey(accBalance.Currency?.ToString().ToUpper) = False Then
                hfd.PendingBalances.Add(accBalance.Currency?.ToString().ToUpper, 0)
            End If
            hfd.PendingBalances(accBalance.Currency?.ToString().ToUpper) += CDec(accBalance.TotalBalance)
        Next
    End Function

    Private Shared Function FillNiceHashConf(harvestData As NFTHarvestData) As Configuration
        Dim conf = New Nicehash.Client.Configuration()
        conf.ApiKey("apiKey") = harvestData.apiKey
        conf.ApiKey("X-API-Key") = harvestData.apiKey
        conf.ApiKey("apiSecret") = harvestData.accessKey
        conf.ApiKey("orgId") = harvestData.userID
        Return conf
    End Function

    Private Shared Sub CheckF2PoolResponse(resp As Object)
        If TypeOf resp Is F2Pool.Model.BaseResponse Then
            Dim v2response As F2Pool.Model.BaseResponse = DirectCast(resp, F2Pool.Model.BaseResponse)
            If Not String.IsNullOrEmpty(v2response.msg) Then
                Throw New Exception(
                    $"Error in F2Pool response! Code [{v2response.code}]. Message [{v2response.msg}]")
            End If
        ElseIf TypeOf resp Is BaseV1Response Then
            Dim v1response As BaseV1Response = DirectCast(resp, BaseV1Response)
            If Not String.IsNullOrEmpty(v1response?.error?.message) Then
                Throw New Exception(
                    $"Error in F2Pool response! Code [{v1response?.error?.code}]. Message [{v1response.error.message}]")
            End If
        ElseIf TypeOf resp Is BaseWebResponse Then
            Dim webresponse As BaseWebResponse = DirectCast(resp, BaseWebResponse)
            If Not String.IsNullOrEmpty(webresponse?.ErrorReason) Then
                Throw New Exception(
                    $"Error in F2Pool response! Message [{webresponse.ErrorReason}]")
            End If
        End If
    End Sub

    Private Async Function ProcessF2PoolBalance(rNFT As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        Dim client = New F2Pool.ApiClient(h.apiKey)
        Dim coins = rNFT.GetChildRows("coins").Select(Function(x) x("coin").ToString()).ToList()

        Try
            For Each coin In coins
                If coin.ToUpper() = "ZIL" Then coin = "ETC"
                Dim currency As String = Nothing
                If Not TryGetF2PoolCurrecyV1(coin, currency) Then
                    Logger.Log("NftHarvestStatsHandler.ProcessF2PoolBalance", New Exception($"Unsupported coin on F2Pool: {coin}, supported coins: : {String.Join(",", F2Pool.CoinsMapper.GetSupportedCoins())}"))
                    Continue For
                End If
                Dim b = Await client.GetAssetDetails(h.accountName, currency)
                CheckF2PoolResponse(b)

                If hfd.PendingBalances.ContainsKey(coin.ToUpper) = False Then
                    hfd.PendingBalances.Add(coin.ToUpper, 0)
                End If
                hfd.PendingBalances(coin.ToUpper) += b.balance_info.balance
            Next
        Catch ex As Exception
            LogError(eLogErrorType.f2Pool, "NftHarvestStatsHandler.ProcessF2PoolBalance", "failed to retrieve F2Pool balance . nftID: " & rNFT("id").ToString & " res: " & ex.Message)
            Return
        End Try
    End Function

    Private Async Function ProcessAntpoolBalance(rNft As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        Dim client = New Antpool.AntpoolClient(h.userID, h.apiKey, h.accessKey)
        Dim coins = rNft.GetChildRows("coins").Select(Function(x) x("coin").ToString()).ToList()

        For Each coin In coins
            Dim b = Await client.GetAccountBalance(coin)

            If hfd.PendingBalances.ContainsKey(coin.ToUpper) = False Then
                hfd.PendingBalances.Add(coin.ToUpper, 0)
            End If
            hfd.PendingBalances(coin.ToUpper) += Decimal.Parse(b.data.balance)
        Next
    End Function

    Private Async Function CollectZilData(rNft As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        Return


        Dim lines As String()
        Try
            Using client = New Net.WebClient()
                Dim url = $"https://stats.ezil.me/current_stats/{h.accessKey}/workers/csv?name=&coin=etc&sort_by=worker&direction=desc"
                client.CachePolicy = New Cache.RequestCachePolicy(Cache.RequestCacheLevel.BypassCache)
                Dim response = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                lines = Split(response, vbLf)
            End Using
        Catch ex As Exception
            LogError(eLogErrorType.Zil, "NftHarvestStatsHandler.CollectZilData", "failed to retrieve eZil stat . nftID: " & rNft("id").ToString & " res: " & ex.Message)
            Return
        End Try

        For i = 1 To lines.Count - 1
            Dim values = Split(lines(i), ",")
            If values.Count < 4 Then
                Exit For
            End If
            hfd.WorkerData.Add(New viaBTCWorkerDetailshort With {
                                                                                .name = values(0),
                                                                                .minHashrate = CLng(values(1)) * 1000000,
                                                                                .hourHashrate = CLng(values(2)) * 1000000})

            hfd.TotalUnits += 1
            hfd.ActiveUnits += If(values(7) = "online", 1, 0)
            If values(7) <> "online" Then
                hfd.DownUnits.Add(values(0))
            End If
        Next

        Await Task.Delay(1000).ConfigureAwait(False)

        'get hashrate stats
        Dim zilChartRes As List(Of zilChartResponseData)
        Try
            Using client = New Net.WebClient()
                Dim url = $"https://stats.ezil.me/historical_stats/{h.accessKey}?time_from={System.Web.HttpUtility.UrlEncode(Now.AddDays(-2).ToUniversalTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"))}&time_to={System.Web.HttpUtility.UrlEncode(Now.ToUniversalTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"))}&coin=etc"
                Dim res = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                zilChartRes = Newtonsoft.Json.JsonConvert.DeserializeObject(Of List(Of zilChartResponseData))(res)
            End Using
        Catch ex As Exception
            LogError(eLogErrorType.Zil, "NftHarvestStatsHandler.CollectZilData", "failed to retrieve eZil hashrate stat . nftID: " & rNft("id").ToString & " res: " & ex.Message)
            Return
        End Try


        For count = 0 To zilChartRes.Count - 1
            Dim multiplier As Decimal = 0.000000001D 'hash to gigahash

            hfd.Datapoints.Add(New dataPoint With {.dt = zilChartRes(count).time.ToLocalTime,
                                                            .hashrate = CDec(zilChartRes(count).short_average_hashrate) * multiplier,
                                                            .rejectrate = If(zilChartRes(count).accepted_shares_count = 0, 0, CDec(zilChartRes(count).rejected_shares_count) / CDec(zilChartRes(count).accepted_shares_count)),
                                                            .unitOfMesure = "G"})
        Next


        Await Task.Delay(1000).ConfigureAwait(False)
    End Function
    Private Async Function CollectViaBtcData(rNft As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        For Each rCoin In rNft.GetChildRows("coins")

            Dim pageCounter = 1
            Do While True
                Dim viaBTCWorkerRes As viaBTCWorkerResponse = Nothing
                'get worker data
                Using client = New webClientEx
                    Dim url As String
                    If Val(h.userID) > 0 Then
                        url = $"https://www.viabtc.net/res/observer/worker?group_id=-1&access_key={h.accessKey}&coin={rCoin("coin")}&limit=500&page={pageCounter}&user_id={h.userID}"
                    Else
                        url = $"https://www.viabtc.net/res/observer/worker?group_id=-1&access_key={h.accessKey}&coin={rCoin("coin")}&limit=500&page={pageCounter}"
                    End If

                    Dim res As String = ""

                    Try
                        res = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                    Catch ex As Exception
                        LogError(eLogErrorType.viaBTC, "NftHarvestStatsHandler.CollectViaBtcData", New Exception($"Error getting data (nftID: {rNft("id").ToString}) from viaBTC {url}", ex).ToString)
                        Return
                    End Try
                    Try
                        viaBTCWorkerRes = Newtonsoft.Json.JsonConvert.DeserializeObject(Of viaBTCWorkerResponse)(res)
                    Catch ex As Exception
                        LogError(eLogErrorType.viaBTC, "NftHarvestStatsHandler.CollectViaBtcData", "Error parsing " & url & ".  payload: " & res)
                        Return
                    End Try

                    If viaBTCWorkerRes.message <> "OK" Then
                        LogError(eLogErrorType.viaBTC, "NftHarvestStatsHandler.CollectViaBtcData", "failed to retrieve viaBTC worker stat . nftID: " & rNft("id").ToString & " res: " & res)
                        Return
                    End If
                End Using
                hfd.DownUnits.AddRange(viaBTCWorkerRes.data.data.Where(Function(x) x.status <> "active").Select(Function(x) x.name))
                hfd.TotalUnits += viaBTCWorkerRes.data.data.Count
                hfd.ActiveUnits += viaBTCWorkerRes.data.data.Where(Function(x) x.status = "active").Count

                'prepare worker details
                hfd.WorkerData.AddRange(viaBTCWorkerRes.data.data.Select(Function(x) New viaBTCWorkerDetailshort With {
                                                                                                  .name = x.name,
                                                                                                  .minHashrate = CLng(x.hashrate_10min),
                                                                                                  .hourHashrate = CLng(x.hashrate_1hour),
                                                                                                  .dayHashrate = CLng(x.hashrate_1day)}).ToList)

                Await Task.Delay(1000).ConfigureAwait(False)

                If viaBTCWorkerRes.data.has_next = False Then
                    Exit Do
                Else
                    pageCounter += 1
                End If
            Loop


            'get hashrate stats
            Dim viaBTCChartRes As viaBTCChartResponse
            Using client = New Net.WebClient()
                Dim url = $"https://www.viabtc.net/res/observer/hashrate/chart?coin={rCoin("coin")}&access_key={h.accessKey}&interval=hour&utc=true&user_id={h.userID}"
                Dim res = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                viaBTCChartRes = Newtonsoft.Json.JsonConvert.DeserializeObject(Of viaBTCChartResponse)(res)
                If viaBTCChartRes.message <> "OK" Then
                    LogError(eLogErrorType.viaBTC, "NftHarvestStatsHandler.CollectViaBtcData", "failed to retrieve viaBTC stat . nftID: " & rNft("id").ToString & " res: " & res)
                    Return
                End If
            End Using
            Dim Epoch As New DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            Dim chartStart = Epoch.AddMilliseconds(CLng(viaBTCChartRes.data.start)).ToLocalTime
            Dim presentationUnit = viaBTCChartRes.data.unit
            For count = 0 To viaBTCChartRes.data.hashrate.Count - 1
                Dim multiplier As Decimal
                Select Case presentationUnit
                    Case "T"
                        'multiplier = 0.001D
                        multiplier = 1000D
                    Case "M"
                        multiplier = 0.001D
                    Case "G"
                        'multiplier = 0.000001D
                        multiplier = 1D
                    Case "P"
                        multiplier = 1000000D
                    Case Else
                        multiplier = 1D
                End Select
                hfd.Datapoints.Add(New dataPoint With {.dt = chartStart.AddHours(count),
                                            .hashrate = viaBTCChartRes.data.hashrate(count) * multiplier,
                                            .rejectrate = viaBTCChartRes.data.reject_rate(count),
                                            .unitOfMesure = presentationUnit})
            Next

            Await Task.Delay(1000).ConfigureAwait(False)
        Next
    End Function

    Private Async Function CollectF2PoolData(rNFT As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        Dim coins = rNFT.GetChildRows("coins").Select(Function(x) x("coin").ToString()).ToList()

        Try
            For Each coin In coins
                If coin.ToUpper() = "ZIL" Then
                    If h.coinCode = "ETC" Then
                        coin = "ETC-ONLY"
                    Else
                        coin = "ETC"
                    End If
                End If
                Dim currency As String = Nothing
                If Not TryGetF2PoolCurrecy(coin, currency) Then
                    If Not TryGetF2PoolCurrecyV1(coin, currency) Then
                        Logger.Log("NftHarvestStatsHandler.CollectF2PoolData", New Exception($"Unsupported coin on F2Pool: {coin}, supported coins for hashrate module V2: {String.Join(",", F2Pool.CoinsMapper.GetHashRateSupportedCoins())}; supported coins for V1: {String.Join(",", F2Pool.CoinsMapper.GetSupportedCoins())}"))
                        Continue For
                    End If
                    Await ProcessCollectF2PoolDataV1(hfd, h, currency)
                Else
                    Await ProcessCollectF2PoolDataV2(hfd, h, currency)
                End If
            Next
        Catch ex As Exception
            LogError(eLogErrorType.f2Pool, "NftHarvestStatsHandler.CollectF2PoolData", "failed to retrieve F2Pool stat . nftID: " & rNFT("id").ToString & " res: " & ex.Message)
            Return
        End Try

        Await Task.Delay(1000).ConfigureAwait(False)
    End Function

    Private Shared Async Function ProcessCollectF2PoolDataV2(hfd As HarvesterFullData, h As NFTHarvestData, currency As String) As Task
        Dim client = New F2Pool.ApiClient(h.apiKey)

        Dim epoch = New DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        Dim workersRes = Await client.GetWorkerList(h.accountName, currency)
        CheckF2PoolResponse(workersRes)

        Dim coinUnits = workersRes?.workers?.Count()
        If coinUnits Is Nothing OrElse coinUnits = 0 Then
            Return
        End If
        hfd.TotalUnits += If(coinUnits, 0)
        hfd.ActiveUnits += If(workersRes?.workers?.Where(Function(x) x.status = F2Pool.Model.WorkerStatus.Online).Count(), 0)

        If coinUnits.Value > 0 Then hfd.DownUnits.AddRange(workersRes.workers.Where(Function(x) x.status <> F2Pool.Model.WorkerStatus.Online) _
            .Select(Function(x) x.hash_rate_info.name))

        Dim hrcs = Await client.GetHarshrateHistorical(h.accountName, currency, 60 * 60)
        CheckF2PoolResponse(hrcs)

        Dim multiplier As Decimal = 0.000000001D

        If hrcs?.history IsNot Nothing Then
            For Each hrc In hrcs.history
                hfd.Datapoints.Add(New dataPoint With {
                                   .dt = epoch.AddMilliseconds(hrc.timestamp).ToLocalTime(),
                                   .hashrate = CDec(hrc.hash_rate) * multiplier,
                                   .rejectrate = CDec(hrc.stale_hash_rate) * multiplier,
                                   .unitOfMesure = "G"})
            Next
        End If

        ' if it's not necessary to have real data for 10 minutes, so we can avaoid extra api call and use approach bellow
        'hfd.WorkerData.AddRange(workersRes.workers.Select(Function(x) New viaBTCWorkerDetailshort With {
        '                                                     .name = x.hash_rate_info.name,
        '                                                     .minHashrate = CLng(CDec(x.hash_rate_info.hash_rate) * multiplier),
        '                                                     .hourHashrate = CLng(CDec(x.hash_rate_info.h1_hash_rate) * multiplier)}))
        If coinUnits.Value > 0 Then
            For Each wrkr In workersRes.workers
                Dim worker = Await client.GetWorkersHarshrateHistorical(h.accountName, currency, wrkr.hash_rate_info.name, 10 * 60, 24 * 60 * 60)
                CheckF2PoolResponse(worker)
                If worker?.history Is Nothing OrElse Not worker.history.Any() Then Continue For
                hfd.WorkerData.Add(New viaBTCWorkerDetailshort With {
                                        .name = wrkr.hash_rate_info.name,
                                        .minHashrate = GetF2PoolHasrateInterval(worker.history, TimeSpan.FromMinutes(10)),
                                        .hourHashrate = GetF2PoolHasrateInterval(worker.history, TimeSpan.FromHours(1)),
                                        .dayHashrate = CLng(worker.history.Average(Function(x) x.hash_rate))})
            Next
        End If
    End Function

    Private Shared Function GetF2PoolHasrateInterval(history As IEnumerable(Of F2Pool.Model.MiningHistoryItem), interval As TimeSpan) As Long
        Dim startTimestampMs As Long = New DateTimeOffset(DateTime.UtcNow - interval).ToUnixTimeMilliseconds()
        Dim hashes = history.Where(Function(x) x.timestamp >= startTimestampMs)
        If Not hashes.Any() Then
            Return 0
        End If
        Return CLng(hashes.Average(Function(x) x.hash_rate))
    End Function

    Private Shared Async Function ProcessCollectF2PoolDataV1(hfd As HarvesterFullData, h As NFTHarvestData, currency As String) As Task
        Dim client = New F2Pool.ApiV1Client(h.apiKey)

        Dim accInformation = Await client.GetAccountInformation(h.accountName, currency)
        CheckF2PoolResponse(accInformation)

        hfd.TotalUnits += CInt(accInformation.worker_length)
        hfd.ActiveUnits += CInt(accInformation.worker_length_online)

        If accInformation.workers IsNot Nothing Then hfd.DownUnits.AddRange(accInformation.workers.Where(Function(x) CDec(x(2)) = 0) _
            .Select(Function(x) x(1).ToString()))

        Dim stats = accInformation.hashrate_history.Select(Function(x)
                                                               Dim localTime = x.Key.ToLocalTime
                                                               Dim dt = localTime.Date.AddHours(localTime.Hour)
                                                               Return New With {
                                                                    .Accepted = x.Value,
                                                                    .Rejected = accInformation.hashrate_history_stale(x.Key),
                                                                    Key dt,
                                                                    localTime
                                                                  }
                                                           End Function).GroupBy(Function(x) x.dt).OrderBy(Function(x) x.Key).ToList()

        Dim multiplier As Decimal = 0.000000001D

        For Each statGroup In stats
            Dim startGroupTime = statGroup.First()
            If startGroupTime.dt < DateTime.Now.Date.AddHours(DateTime.Now.Hour - 2) AndAlso startGroupTime.localTime.Minute <> 0 Then Continue For ' to avoid changing old statistic per hour
            Dim hr = statGroup.Average(Function(x) x.Accepted) * multiplier
            Dim hrRej = statGroup.Average(Function(x) x.Rejected) * multiplier
            hfd.Datapoints.Add(New dataPoint With {
                                                        .dt = statGroup.Key,
                                                        .hashrate = hr,
                                                        .rejectrate = If(hr = 0, 0, hrRej / hr),
                                                        .unitOfMesure = "G"
                                                    })
        Next

        If accInformation.workers IsNot Nothing Then
            For Each worker In accInformation.workers
                hfd.WorkerData.Add(New viaBTCWorkerDetailshort With {
                 .name = worker(0).ToString(),
                 .minHashrate = CLng(worker(1)),
                 .hourHashrate = CLng(worker(2)),
                 .dayHashrate = CLng(CDec(worker(4)) / 86400)}) ' 86400 - these are seconds in a day
            Next
        End If
    End Function

    Private Shared Function TryGetF2PoolCurrecy(coin As String, ByRef currency As String) As Boolean
        currency = F2Pool.CoinsMapper.GetHashRateCurrency(coin)
        If currency Is Nothing Then
            Return False
        End If

        Return True
    End Function

    Private Shared Function TryGetF2PoolCurrecyV1(coin As String, ByRef currency As String) As Boolean
        currency = F2Pool.CoinsMapper.GetCurrency(coin)
        If currency Is Nothing Then
            Return False
        End If

        Return True
    End Function

    Private Async Function CollectAntpoolData(rNft As DataRow, hfd As HarvesterFullData, h As NFTHarvestData) As Task
        Dim epoch = New DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        Dim client = New Antpool.AntpoolClient(h.userID, h.apiKey, h.accessKey)
        Dim coins = rNft.GetChildRows("coins").Select(Function(x) x("coin").ToString()).ToList()

        For Each coin In coins
            Dim statsRes As GetHashrateResponse = Nothing
            For tryCount = 1 To 3
                Try
                    statsRes = Await client.GetMiners(coin)
                    Exit For
                Catch ex As TaskCanceledException
                    'try again
                End Try

                If tryCount = 3 Then
                    Throw New TaskCanceledException($"Failed to get antpool miners nftid {rNft("id").ToString}")
                End If
                Await Task.Delay(2000)
            Next

            If statsRes.data.totalWorkers = 0 Then
                Continue For
            End If

            hfd.TotalUnits += statsRes.data.totalWorkers
            hfd.ActiveUnits += statsRes.data.activeWorkers

            Dim pageNum = 1
            Dim itemsPerPage = 100
            While True
                Dim inactiveWorkers As GetUserWorkerListResponse = Nothing
                For tryCount = 1 To 3
                    Try
                        inactiveWorkers = Await client.GetUserWorkerList(coin, 2, pageNum, itemsPerPage)
                        hfd.DownUnits.AddRange(inactiveWorkers.data.result.rows.Select(Function(x) x.workerId))

                        If pageNum >= inactiveWorkers.data.result.totalPage Then Exit While
                        pageNum += 1
                        Await Task.Delay(100)
                        Exit For
                    Catch ex As TaskCanceledException
                        'try again
                        If itemsPerPage > 50 Then
                            itemsPerPage -= 25
                        End If
                    End Try

                    If tryCount = 3 Then
                        Throw New TaskCanceledException($"Failed to get antpool workers nftid {rNft("id").ToString}")
                    End If
                    Await Task.Delay(2000)
                Next
            End While


            Dim hrcs = Await client.GetHashrateChart(coin)

            Dim multiplier As Decimal = 1
            Dim presentationUnit = ""
            Select Case hrcs.data(0).unit
                Case "TH/s"
                    presentationUnit = "T"
                    multiplier = 1000D
                Case "MH/s"
                    presentationUnit = "M"
                    multiplier = 0.001D
                Case "GH/s"
                    presentationUnit = "G"
                    multiplier = 1D
                Case "PH/s"
                    presentationUnit = "P"
                    multiplier = 1000000D
                Case Else
                    multiplier = 1D
            End Select

            For Each hrc In hrcs.data(0).poolSpeedBeanList
                hfd.Datapoints.Add(New dataPoint With {
                                   .dt = epoch.AddMilliseconds(hrc.date).ToLocalTime(),
                                   .hashrate = CDec(hrc.speed) * multiplier,
                                   .rejectrate = 0,
                                   .unitOfMesure = presentationUnit})
            Next
            pageNum = 1
            itemsPerPage = 100
            While True
                Dim workers As GetWorkersDataResponse = Nothing

                For tryCount = 1 To 3
                    Try
                        workers = Await client.GetWorkers(coin, itemsPerPage, pageNum)
                        Exit For
                    Catch ex As TaskCanceledException
                        'try again
                        If itemsPerPage > 50 Then
                            itemsPerPage -= 25
                        End If
                    End Try

                    If tryCount = 3 Then
                        Throw New TaskCanceledException($"Failed to get antpool worders nftid {rNft("id").ToString}")
                    End If
                    Await Task.Delay(2000)
                Next

                'prepare worker details
                multiplier = 1000000D 'megahash to hash
                hfd.WorkerData.AddRange(workers.data.rows.Select(Function(x) New viaBTCWorkerDetailshort With {
                                                                     .name = x.worker.ToLower.Replace($"{h.userID.ToLower }.", ""),
                                                                     .minHashrate = CLng(CDec(x.last10m) * multiplier),
                                                                     .hourHashrate = CLng(CDec(x.last1h) * multiplier),
                                                                     .dayHashrate = CLng(CDec(x.last1d) * multiplier)}))
                If pageNum >= workers.data.totalPage Then Exit While
                pageNum += 1
                Await Task.Delay(100)
            End While
        Next

        Await Task.Delay(500).ConfigureAwait(False)
    End Function

    Private Shared nhAlgoDictionary As New Dictionary(Of String, MiningAlgorithmDetails)
    Private Function FindNHAlgorithmId(algo As String) As MiningAlgorithmDetails
        Dim result As MiningAlgorithmDetails
        If Not nhAlgoDictionary.TryGetValue(algo, result) Then
            Dim algorithms = New PublicApi().GetMiningAlgorithmDetailList().MiningAlgorithms
            nhAlgoDictionary = algorithms.ToDictionary(Function(x) x.Title, Function(x) x)
        Else
            Return result
        End If
        nhAlgoDictionary.TryGetValue(algo, result)
        Return result
    End Function

    Private Async Function CollectNiceHashData(hfd As HarvesterFullData, harvestData As NFTHarvestData) As Task
        Dim conf As Configuration = FillNiceHashConf(harvestData)

        Dim accApi = New AccountingApi(conf)
        Dim rc = New ReportsApi(conf)
        Dim mp = New MinerPrivateApi(conf)

        Dim usedAlgos As New HashSet(Of String)

        Dim rigsResponse As Nicehash.Model.MiningRigGroup
        Dim rigs As New List(Of Nicehash.Model.MiningRig2)

        Try
            rigsResponse = mp.GetRigs2(25)
            rigs.AddRange(rigsResponse.MiningRigs)
            While rigsResponse.Pagination.Page < rigsResponse.Pagination.TotalPageCount - 1
                rigsResponse = mp.GetRigs2(25, rigsResponse.Pagination.Page + 1)
                rigs.AddRange(rigsResponse.MiningRigs)
            End While
        Catch ex As Exception
            Logger.Log("NftHarvestStatsHandler.RunAsync", New Exception("Error getting mining rigs from niceHash", ex))
            Return
        End Try

        hfd.DownUnits.AddRange(rigs.Where(Function(x) Not x.MinerStatus.HasValue OrElse x.MinerStatus.Value <> MinerStatusEnum.MINING).Select(Function(x) x.RigId))
        hfd.TotalUnits += rigs.Count()
        hfd.ActiveUnits += rigs.Where(Function(x) x.MinerStatus.HasValue AndAlso x.MinerStatus.Value = MinerStatusEnum.MINING).Count()

        Dim oneDayAgo = New DateTimeOffset(DateTime.UtcNow.AddHours(-1)).ToUnixTimeMilliseconds
        oneDayAgo = CLng((oneDayAgo / 300000L)) * 300000L - 1 'we do it in multiples of five minutes downwards

        For Each rig In rigs
            Dim algo = rig.Stats?.FirstOrDefault()?.Algorithm.Description
            If algo Is Nothing Then Continue For

            usedAlgos.Add(algo)
            Dim algoInfo = FindNHAlgorithmId(algo)
            Dim rigStats = mp.GetRigStatsAlgo1(rig.RigId, algoInfo.Order, oneDayAgo)
            Dim timeIndex = rigStats.Columns.IndexOf("time")
            Dim speedAcceptedIndex = rigStats.Columns.IndexOf("speed_accepted")
            If Not rigStats.Data.Any() Then Continue For
            Dim DayAvg = CLng(rigStats.Data.Average(Function(x) CDec(x(speedAcceptedIndex))))
            Dim MinuteAvg = GetNiceHashHasrateInterval(rigStats.Data, timeIndex, speedAcceptedIndex, TimeSpan.FromMinutes(10))
            Dim HourAvg = GetNiceHashHasrateInterval(rigStats.Data, timeIndex, speedAcceptedIndex, TimeSpan.FromHours(1))

            hfd.WorkerData.Add(New viaBTCWorkerDetailshort With {
                                                            .name = rig.RigId,
                                                            .minHashrate = MinuteAvg,
                                                            .hourHashrate = HourAvg,
                                                            .dayHashrate = DayAvg})
        Next

        For Each algo In usedAlgos
            Dim algoInfo = FindNHAlgorithmId(algo)
            Dim rigsStats = mp.GetRigStatsAlgo(algoInfo.Order)
            Dim timeIndex As Integer
            Dim speedAcceptedIndex As Integer
            Dim rejectIndexes As New List(Of Integer)
            For i As Integer = 0 To rigsStats.Columns.Count - 1
                If rigsStats.Columns(i) = "time" Then
                    timeIndex = i
                ElseIf rigsStats.Columns(i) = "speed_accepted" Then
                    speedAcceptedIndex = i
                ElseIf rigsStats.Columns(i).Contains("rejected") Then
                    rejectIndexes.Add(i)
                End If
            Next

            Dim stats = rigsStats.Data.Select(Function(x)
                                                  Dim Rejected = 0D
                                                  For Each rejInd In rejectIndexes
                                                      Rejected += CDec(x(rejInd))
                                                  Next
                                                  Dim localTime = DateTimeOffset.FromUnixTimeMilliseconds(CLng(x(timeIndex))).ToLocalTime
                                                  Dim dt = localTime.Date.AddHours(localTime.Hour)
                                                  Return New With {
                                                    .Accepted = CDec(x(speedAcceptedIndex)),
                                                    Rejected,
                                                    Key dt,
                                                    localTime
                                                  }
                                              End Function).GroupBy(Function(x) x.dt).OrderBy(Function(x) x.Key).ToList()

            Dim multiplier = 1D
            Select Case algoInfo.DisplayMiningFactor
                Case "TH"
                    multiplier = 1000D
                Case "MH"
                    multiplier = 0.001D
                Case "GH"
                    multiplier = 1D
                Case "PH"
                    multiplier = 1000000D
                Case Else
                    multiplier = 1D
            End Select

            For Each statGroup In stats
                Dim startGroupTime = statGroup.Last()
                If startGroupTime.dt < DateTime.Now.Date.AddDays(-1) AndAlso startGroupTime.localTime.Minute <> 0 Then Continue For ' to avoid changing old statistic per hour
                Dim hr = statGroup.Average(Function(x) x.Accepted) * multiplier
                Dim hrRej = statGroup.Average(Function(x) x.Rejected) * multiplier
                hfd.Datapoints.Add(New dataPoint With {
                                   .dt = statGroup.Key,
                                   .hashrate = hr,
                                   .rejectrate = If(hr = 0, 0, hrRej / hr),
                                   .unitOfMesure = algoInfo.DisplayMiningFactor})
            Next
        Next

        Await Task.Delay(1000).ConfigureAwait(False)
    End Function

    Private Shared Function GetNiceHashHasrateInterval(history As List(Of List(Of Object)), timeIndex As Integer, speedAcceptedIndex As Integer, interval As TimeSpan) As Long
        Dim startTimestampMs As Long = New DateTimeOffset(DateTime.UtcNow - interval).ToUnixTimeMilliseconds()
        Dim hashes = history.Where(Function(x) CLng(x(timeIndex)) >= startTimestampMs)
        If Not hashes.Any() Then
            Return 0
        End If
        Return CLng(hashes.Average(Function(x) CDec(x(speedAcceptedIndex))))
    End Function

    Private lastCollection As DateTime = DateTime.MinValue
    Private Async Function CollectBlockchainStats() As Task
        If lastCollection.AddHours(12) > Now Then
            Return
        End If

        Dim obj As cryptoRootobject = Nothing
        Dim obj2 As cryptoRootobject2 = Nothing
        Using client = New Net.WebClient()
            client.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
            client.Headers.Add("authorization", "Apikey 1edba5e6aab1036a24f703b4cc8bce44febac19cb79ff5b153afc65023c9d797")
            Dim wresult As String = Await client.DownloadStringTaskAsync("https://min-api.cryptocompare.com/data/blockchain/mining/calculator?fsyms=BTC,ETH,LTC&tsyms=USD").ConfigureAwait(False)
            obj = Newtonsoft.Json.JsonConvert.DeserializeObject(Of cryptoRootobject)(wresult)
            If obj.Response <> "Error" Then
                wresult = Await client.DownloadStringTaskAsync("https://min-api.cryptocompare.com/data/blockchain/latest?fsym=btc").ConfigureAwait(False)
                obj2 = Newtonsoft.Json.JsonConvert.DeserializeObject(Of cryptoRootobject2)(wresult)
            Else
                obj = Nothing
            End If
        End Using

        Dim viaBTCdata = Await GetViaBTCstats(0)
        If viaBTCdata Is Nothing OrElse viaBTCdata.Count = 0 Then
            Return
        End If

        Dim params As List(Of SqlParameter)

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@code", "BTC"))
        If obj IsNot Nothing Then
            params.Add(New SqlParameter("@blockReward", Math.Round(obj.Data.BTC.CoinInfo.BlockReward, 6)))
            params.Add(New SqlParameter("@blockTime", Math.Round(obj.Data.BTC.CoinInfo.BlockTime)))
            'params.Add(New SqlParameter("@difficulty", Math.Round(obj2.Data.difficulty, 4)))
        End If
        params.Add(New SqlParameter("@difficulty", viaBTCdata("BTC")("difficulty")))
        params.Add(New SqlParameter("@dailyProfit", viaBTCdata("BTC")("dailyProfit")))
        Await DB.ExecuteNonQueryAsync(CN, "spSaveBlockchainStats", params.ToArray, True).ConfigureAwait(False)

        If obj IsNot Nothing Then
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@code", "ETH"))
            params.Add(New SqlParameter("@blockReward", Math.Round(obj.Data.ETH.CoinInfo.BlockReward, 6)))
            params.Add(New SqlParameter("@blockTime", Math.Round(obj.Data.ETH.CoinInfo.BlockTime)))
            Await DB.ExecuteNonQueryAsync(CN, "spSaveBlockchainStats", params.ToArray, True).ConfigureAwait(False)
        End If

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@code", "LTC"))
        If obj IsNot Nothing Then
            params.Add(New SqlParameter("@blockReward", Math.Round(obj.Data.LTC.CoinInfo.BlockReward, 6)))
            params.Add(New SqlParameter("@blockTime", Math.Round(obj.Data.LTC.CoinInfo.BlockTime)))
        End If
        params.Add(New SqlParameter("@difficulty", viaBTCdata("LTC")("difficulty")))
        params.Add(New SqlParameter("@dailyProfit", viaBTCdata("LTC")("dailyProfit")))
        Await DB.ExecuteNonQueryAsync(CN, "spSaveBlockchainStats", params.ToArray, True).ConfigureAwait(False)

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@code", "ETC"))
        params.Add(New SqlParameter("@difficulty", viaBTCdata("ETC")("difficulty")))
        params.Add(New SqlParameter("@dailyProfit", viaBTCdata("ETC")("dailyProfit")))
        Await DB.ExecuteNonQueryAsync(CN, "spSaveBlockchainStats", params.ToArray, True).ConfigureAwait(False)

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@code", "DOGE"))
        If viaBTCdata("DOGE")("difficulty") <> "null" Then params.Add(New SqlParameter("@difficulty", viaBTCdata("DOGE")("difficulty")))
        params.Add(New SqlParameter("@dailyProfit", viaBTCdata("DOGE")("dailyProfit")))
        Await DB.ExecuteNonQueryAsync(CN, "spSaveBlockchainStats", params.ToArray, True).ConfigureAwait(False)


        lastCollection = Now
    End Function

    Private Async Function GetViaBTCstats(StackLevel As Integer) As Task(Of Dictionary(Of String, Dictionary(Of String, String)))
        Try
            Dim output As New Dictionary(Of String, Dictionary(Of String, String))

            Dim html = $"https://www.viabtc.net/"

            Dim Web = New HtmlWeb

            Dim htmlDoc = Await Web.LoadFromWebAsync(html).ConfigureAwait(False)
            Dim node = htmlDoc.DocumentNode.SelectSingleNode("//head/title")
            Dim rows = htmlDoc.DocumentNode.SelectNodes("//div[contains(@class, 'c-block pool-list')]")

            If rows Is Nothing Then
                If htmlDoc.DocumentNode.InnerHtml.Contains("Loading...") And StackLevel < 3 Then
                    Await Task.Delay(5000)
                    output = Await GetViaBTCstats(StackLevel + 1)
                End If
                If output IsNot Nothing Then
                    Return output
                Else
                    Logger.Log("NftHarvestStatsHandler.GetViaBTCstats", htmlDoc.DocumentNode.InnerHtml, "-100", True)
                    Throw New Exception("unexpected viaBTC response")
                End If
            End If

            For Each row In rows
                Dim coinNode = row.SelectSingleNode(".//div[contains(@class, 'coin-name')]")
                If coinNode.InnerText.Contains("BTC") Then
                    output.Add("BTC", Await ViaBTCStat("BTC", row, Nothing))
                ElseIf coinNode.InnerText.Contains("LTC") Then
                    Dim detailRow = row.SelectNodes(".//div[contains(@class, 'ml-2')]")(1)
                    output.Add("LTC", Await ViaBTCStat("LTC", row, detailRow))
                    output.Add("DOGE", Await ViaBTCStat("DOGE", row, detailRow))
                ElseIf coinNode.InnerText.Contains("ETC") Then
                    output.Add("ETC", Await ViaBTCStat("ETC", row, Nothing))
                ElseIf coinNode.InnerText.Contains("KAS") Then
                    output.Add("KAS", Await ViaBTCStat("KAS", row, Nothing))
                End If
            Next

            If output.ContainsKey("BTC") = False Then
                Throw New Exception("viaBTC response missing coin data")
            End If

            Return output
        Catch ex As Exception
            Dim ex2 = New Exception("ViaBTC Stats not available", ex)
            Logger.Log("NftHarvestStatsHandler.GetViaBTCstats", ex2)
            Return Nothing
        End Try
    End Function
    Private Async Function ViaBTCStat(coinCode As String, row As HtmlNode, detailRow As HtmlNode) As Task(Of Dictionary(Of String, String))
        Dim output As New Dictionary(Of String, String)

        Dim columns = row.SelectNodes(".//div[contains(@class, 'text-right')]")

        'daily profit
        Dim dailyData = columns.First.SelectSingleNode(".//div[contains(@class, 'p-r')]")
        Dim value = CDec(Val(dailyData.ChildNodes(2).InnerText))
        If detailRow IsNot Nothing Then
            Dim coinAmount As Decimal
            If coinCode = "LTC" Then
                coinAmount = CDec(Val(Microsoft.VisualBasic.Mid(detailRow.InnerText, detailRow.InnerText.IndexOf("≈") + 2, 20)))
            ElseIf coinCode = "DOGE" Then
                coinAmount = CDec(Val(Microsoft.VisualBasic.Mid(detailRow.InnerText, detailRow.InnerText.IndexOf("+") + 2, 20)))
            Else
                Throw New Exception("not supported coin")
            End If
            value = GlobalStaffing.CoinRates.ConvertAmountAsync(coinCode, "USDC", coinAmount).GetAwaiter.GetResult
        End If
        Select Case dailyData.ChildNodes(4).InnerText.Replace("/", "") 'daily Profit Measure
            Case "K"
                output.Add("dailyProfit", (value * 1000).ToString)
            Case "M"
                output.Add("dailyProfit", (value * 1000000).ToString)
            Case "G"
                output.Add("dailyProfit", (value * 1000000000).ToString)
            Case "T"
                output.Add("dailyProfit", (value * 1000000000000).ToString)
            Case "P"
                output.Add("dailyProfit", (value * 1000000000000000).ToString)
            Case Else
                Throw New Exception($"{coinCode} daily profit was not retrieved")
                'output.Add("dailyProfit", "0")
        End Select

        'difficulty
        Dim diffData As HtmlNode
        Dim diffText As String
        If coinCode = "DOGE" Then
            Try
                Dim Web = New HtmlWeb
                Dim htmlDoc = Await Web.LoadFromWebAsync("https://www.coinwarz.com/mining/dogecoin/difficulty-chart").ConfigureAwait(False)
                diffData = htmlDoc.DocumentNode.SelectSingleNode("//div[.//strong[contains(text(), 'Current Dogecoin Difficulty')]]//strong[contains(@class, 'font-48')]")
                diffText = diffData.InnerText.Replace("DOGE Difficulty:", "")
            Catch ex As Exception
                diffText = ""
            End Try
        Else
            diffData = columns.Last.SelectSingleNode(".//div[contains(@class, 'p-r')]").ChildNodes(0).ChildNodes(0)
            diffText = diffData.InnerText
        End If
        Select Case Right(diffText, 1) 'difficulty Measure
            Case "K"
                output.Add("difficulty", (CDec(Val(diffText)) * 1000).ToString)
            Case "M"
                output.Add("difficulty", (CDec(Val(diffText)) * 1000000).ToString)
            Case "G"
                output.Add("difficulty", (CDec(Val(diffText)) * 1000000000).ToString)
            Case "T"
                output.Add("difficulty", (CDec(Val(diffText)) * 1000000000000).ToString)
            Case "P"
                output.Add("difficulty", (CDec(Val(diffText)) * 1000000000000000).ToString)
            Case Else
                'Throw New Exception("daily profit was not retrieved")
                output.Add("difficulty", "null")
        End Select


        Return output
    End Function

    Private Class alert
        Public Property nftID As Integer
        Public Property location As String
        Public Property statusID As Integer
        Public Property status As String
        Public Property assetName As String
    End Class

    Private Class viaBTCResponse
        Public Property code As Integer
        Public Property data As List(Of viaBTCResponseData)
        Public Property message As String
    End Class
    Private Class viaBTCResponseData
        Public Property active As Integer
        Public Property group_id As Integer
        Public Property group_name As String
        Public Property invalid As Integer
        Public Property total As Integer
        Public Property unactive As Integer
    End Class
    Private Class viaBTCChartResponse
        Public Property code As Integer
        Public Property data As viaBTCChartResponseData
        Public Property message As String
    End Class
    Private Class viaBTCChartResponseData
        Public Property hashrate As List(Of Decimal)
        Public Property reject_rate As List(Of Decimal)
        Public Property start As Long
        Public Property unit As String
    End Class
    Private Class dataPoint
        Private _hashrate As Decimal
        Private _rejectrate As Decimal

        Public Property dt As DateTime
        Public Property poolTypeId As Integer
        Public Property hashrate As Decimal
            Get
                Return _hashrate
            End Get
            Set(value As Decimal)
                _hashrate = Math.Floor(value * 1000000000) / 1000000000
            End Set
        End Property
        Public Property rejectrate As Decimal
            Get
                Return _rejectrate
            End Get
            Set(value As Decimal)
                _rejectrate = Math.Floor(value * 1000000000) / 1000000000
            End Set
        End Property
        Public Property unitOfMesure As String

        Public Overrides Function ToString() As String
            Return $"{dt.ToString} {hashrate}{unitOfMesure}"
        End Function

    End Class
    Public Class viaBTCWorkerResponse
        Public Property code As Integer
        Public Property data As viaBTCWorkerData
        Public Property message As String
    End Class
    Public Class viaBTCWorkerData
        Public Property count As Integer
        Public Property curr_page As Integer
        Public Property data As List(Of viaBTCWorkerDetail)
        Public Property has_next As Boolean
        Public Property total As Integer
        Public Property total_page As Integer
    End Class
    Public Class viaBTCWorkerDetail
        Public Property coin As String
        Public Property group_id As Integer
        Public Property hashrate_10min As String
        Public Property hashrate_1day As String
        Public Property hashrate_1hour As String
        Public Property id As Integer
        Public Property last_active As Integer
        Public Property name As String
        Public Property recent_hashrate As String
        Public Property reject_rate As String
        Public Property status As String
        Public Property user As String
    End Class
    Public Class viaBTCWorkerDetailshort
        Public Property dayHashrate As Long
        Public Property minHashrate As Long
        Public Property hourHashrate As Long
        Public Property name As String
        Public Property rejectRate As Decimal
        Public Property lastShare As Date?
        Public Property reconnects As Integer

        Public Overrides Function ToString() As String
            Return $"{name} {minHashrate}"
        End Function
    End Class




    Public Class cryptoRootobject
        Public Property Response As String
        Public Property Message As String
        Public Property HasWarning As Boolean
        Public Property Type As Integer
        Public Property Data As cryptoData
    End Class

    Public Class cryptoData
        Public Property BTC As Coin
        Public Property ETH As Coin
        Public Property LTC As Coin
    End Class

    Public Class Coin
        Public Property CoinInfo As Coininfo
        Public Property Price As Price
    End Class

    Public Class Coininfo
        Public Property Id As String
        Public Property Name As String
        Public Property FullName As String
        Public Property Internal As String
        Public Property ImageUrl As String
        Public Property Url As String
        Public Property NetHashesPerSecond As Double
        Public Property BlockNumber As Double
        Public Property BlockTime As Double
        Public Property BlockReward As Double
        Public Property TotalCoinsMined As Double
        Public Property AssetLaunchDate As String
        Public Property MaxSupply As Double
    End Class

    Public Class Price
        Public Property USD As Single
    End Class



    Public Class cryptoRootobject2
        Public Property Response As String
        Public Property Message As String
        Public Property HasWarning As Boolean
        Public Property Type As Integer
        Public Property Data As cryptoData2
    End Class


    Public Class cryptoData2
        Public Property id As Integer
        Public Property time As Integer
        Public Property symbol As String
        Public Property partner_symbol As String
        Public Property zero_balance_addresses_all_time As Double
        Public Property unique_addresses_all_time As Double
        Public Property new_addresses As Double
        Public Property active_addresses As Double
        Public Property average_transaction_value As Double
        Public Property block_height As Double
        Public Property hashrate As Double
        Public Property difficulty As Double
        Public Property block_time As Double
        Public Property block_size As Double
        Public Property current_supply As Double
        Public Property transaction_count As Double
        Public Property transaction_count_all_time As Double
        Public Property large_transaction_count As Double
    End Class

    Private Class HarvesterFullData
        Implements IComparer(Of HarvesterFullData)
        Public Property RunId As String
        Public Property PoolTypeId As Integer

        Public Property TotalUnits As Integer
        Public Property ActiveUnits As Integer
        Public Property DownUnits As New List(Of String)
        Public Property Datapoints As List(Of dataPoint) = New List(Of dataPoint)
        Public Property WorkerData As List(Of viaBTCWorkerDetailshort) = New List(Of viaBTCWorkerDetailshort)

        Public Property PendingBalances As New Dictionary(Of String, Decimal)
        Public Property PoolEarnings As New Dictionary(Of String, List(Of Earning))

        Public Function Compare(x As HarvesterFullData, y As HarvesterFullData) As Integer Implements IComparer(Of HarvesterFullData).Compare
            If x.ActiveUnits > 0 AndAlso y.ActiveUnits = 0 Then
                Return -1
            ElseIf x.ActiveUnits = 0 AndAlso y.ActiveUnits > 0 Then
                Return 1
            Else
                Return 0
            End If
        End Function
    End Class
End Class

Public Class Earning
    Public Property PoolTypeID As Integer
    Public Property Amount As Decimal
    Public Property BlockTxId As String
    Public Property CreatedAt As Date
End Class

Public Class viaBTCBalances
    Public Property Balances() As Balance
End Class

Public Class Balance
    Public Property Balance As Double
    Public Property Coin As String
End Class


Public Class zilChartResponseData
    Public Property time As Date
    Public Property long_average_hashrate As Long
    Public Property short_average_hashrate As Long
    Public Property reported_hashrate As Long
    Public Property rejected_shares_count As Integer
    Public Property invalid_shares_count As Integer
    Public Property stale_shares_count As Integer
    Public Property accepted_shares_count As Integer
    Public Property workers_count As Integer
End Class


Public Class zilBalances
    Public Property created_at As Date
    Public Property ip_address_hint As String
    Public Property country_banned As Boolean
    Public Property promocode As zilPromocode
    Public Property ready_for_time_to_min_payout As Boolean
    Public Property balances() As List(Of zilBalance)
End Class

Public Class zilPromocode
    Public Property cashback_share As Single?
    Public Property expires_at As Date?
    Public Property code As String
End Class

Public Class zilBalance
    Public Property coin As String
    Public Property wallet As String
    Public Property amount As Single
    Public Property min_payout As String
End Class

Public Class webClientEx
    Inherits Net.WebClient

    Protected Overrides Function GetWebRequest(address As Uri) As WebRequest
        Dim w As WebRequest = MyBase.GetWebRequest(address)
        w.Timeout = TimeSpan.FromMinutes(3).Milliseconds

        Return w
    End Function

End Class