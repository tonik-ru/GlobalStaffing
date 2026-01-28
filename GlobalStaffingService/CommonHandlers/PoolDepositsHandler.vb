Option Strict On

Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingService.Dto
Imports PoolWithdrawal.Model
Imports System.Threading
Imports System.Xml.Serialization

<WorkingPeriod(900, 600)>
Public Class PoolDepositsHandler
    Inherits CommonHandlerBase

    Private _msgService As MessagesService
    Private _cache As NamedCache

    Private Const DAYS_BEFORE_LAST_TX = 7

    Public Sub New()
        _msgService = ServiceFactory.GetMessagesService()
        _cache = ServiceFactory.GetJsonCache()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Await GetPoolDeposits().ConfigureAwait(False)
    End Function

    Private Function UnifyTxID(txId As String) As String
        If txId.StartsWith("0x") Then
            txId = txId.Substring(2)
        End If
        If txId.EndsWith(":0") Then
            txId = txId.Substring(0, txId.Length - 2)
        End If
        Return txId
    End Function

    Private Async Function GetPoolDeposits() As Task
        Dim runID = Logger.newID()
        Dim st = ExecutionTimeLogger.Start()
        Await ExecutionTimeLogger.Stop($"PoolDepositsHandler.GetPoolDeposits.{runID} started", st).ConfigureAwait(False)

        Dim pl = ParametersList.Create("daysBeforeLastTx", DAYS_BEFORE_LAST_TX)
        Dim DT = Await DB.ExecuteDTAsync(CN, "spGetLatestPoolDepositsByPoolsAndCoins", pl.ToArray()).ConfigureAwait(False)

        Dim latestPoolDepositData = DT.Select.Select(Function(x) New LastPoolDepositData(x)).ToList()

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

                                       Dim poolData As List(Of PoolWithdrawalData) = Nothing
                                       Try
                                           poolData = (Await PoolWithdrawal.PoolWithdrawalService.GetPoolWithdrawalAsync(harvestList, Logger).ConfigureAwait(False)).Pools
                                       Finally
                                           ExecutionTimeLogger.Stop($"PoolDepositsHandler.GetPoolWithdrawalAsync.{runID}{If(poolData Is Nothing, "(interrupted/failed)", "")} id={nftId}", st).ConfigureAwait(False).GetAwaiter().GetResult()
                                       End Try

                                       ' Filter confirmed txs
                                       Dim filteredWithdrawalItems As New List(Of PoolWithdrawalItem)
                                       For Each P In poolData
                                           Dim groupedByCoin = P.WithdrawalItems.GroupBy(Function(x) x.Coin) ' considering that items are already sorted
                                           For Each coinGroup In groupedByCoin
                                               Dim existPoolData = latestPoolDepositData _
                                                    .Where(Function(x) x.NftID = nftId AndAlso x.CoinCode = coinGroup.Key AndAlso x.PoolType = P.PoolType) _
                                                    .OrderByDescending(Function(o) o.TxDate) _
                                                    .ToList()
                                               If Not existPoolData.Any() Then
                                                   filteredWithdrawalItems.AddRange(coinGroup.Where(Function(x) x.Date >= New Date(Date.Now.Year, 1, 1))) ' in case of old records (i had ones)
                                               Else
                                                   For Each coinWItem In coinGroup
                                                       If coinWItem.Date < existPoolData.First().TxDate.AddDays(-DAYS_BEFORE_LAST_TX) Then Continue For ' skip trxs which before our latest db
                                                       Dim ourPD = existPoolData.FirstOrDefault(Function(x) String.Equals(UnifyTxID(x.TxID), UnifyTxID(coinWItem.TxId), StringComparison.OrdinalIgnoreCase))
                                                       Dim coinReliableConfirmations As Integer
                                                       If Not ReliableConfirmations.TryGetValue(coinGroup.Key, coinReliableConfirmations) Then
                                                           coinReliableConfirmations = 1
                                                       End If
                                                       If ourPD IsNot Nothing AndAlso ourPD.Confirmations >= coinReliableConfirmations Then
                                                           Continue For
                                                       End If
                                                       filteredWithdrawalItems.Add(coinWItem)
                                                   Next
                                               End If
                                           Next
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

                                           Dim amountFiat = Await CoinRates.ConvertAmountAsync(W.Coin, "USD", W.Amount).ConfigureAwait(False)

                                           pl = ParametersList.Create("nftID", nftId) _
                                            .Add("poolTypeID", W.PoolType) _
                                            .Add("createDate", W.Date) _
                                            .Add("coinCode", W.Coin) _
                                            .Add("coinAmount", W.Amount) _
                                            .Add("toAddress", W.ToAddress) _
                                            .Add("txID", W.TxId) _
                                            .Add("fiatAmount", amountFiat) _
                                            .Add("minerShare", W.MinerShare)
                                           If Not String.IsNullOrEmpty(W.FromAddress) Then
                                               pl.Add("fromAddress", W.FromAddress)
                                               pl.Add("confirmations", W.Confirmations)
                                           End If

                                           Await DB.ExecuteNonQueryAsync(CN, "spSavePoolDeposit", pl.ToArray()).ConfigureAwait(False)
                                       Next

                                       Await Task.Delay(500).ConfigureAwait(False)
                                   Catch ex As Exception
                                       Logger.Log("PoolDepositsHandler", $"Error saving pool deposit: {nftId} -  {ex.ToString }")
                                   Finally
                                       semaphore.Release()
                                   End Try
                                   InLoopTime = Now
                               End Function))
        Next

        Await Task.WhenAll(tasks).ConfigureAwait(False)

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

                _msgService.EnqueueMessage(notificationChatID, $"Server: {Logger.ServerTag}
{msg}")
            End If

        Next
        Await ExecutionTimeLogger.Stop($"PoolDepositsHandler.GetPoolDeposits.{runID} finished", st).ConfigureAwait(False)
    End Function

    Private Shared _reliableConfirmations As Dictionary(Of String, Integer)
    Private Shared ReadOnly Property ReliableConfirmations As Dictionary(Of String, Integer)
        Get
            If _reliableConfirmations Is Nothing Then
                Dim coins = GetCoinList().GetAwaiter.GetResult()
                Dim coinsConfirmations As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
                For Each coin In coins.Where(Function(x) Not x.isBBNetwork)
                    Try
                        Dim rCount = GlobalStaffingCrypto.Crypto.GetReliablleConfirmationCount(coin)
                        coinsConfirmations.Add(coin.CoinCode, rCount)
                    Catch
                    End Try
                Next
                _reliableConfirmations = coinsConfirmations
            End If
            Return _reliableConfirmations
        End Get
    End Property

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
        Public Sub New(R As DataRow)
            NftID = GlobalStaffing.Common.ConvertInteger(R("nftID"))
            PoolType = CType(GlobalStaffing.Common.ConvertInteger(R("poolTypeID")), eNFTHarvestDataType)
            CoinCode = GlobalStaffing.Common.ConvertString(R("coinCode"))
            TxID = GlobalStaffing.Common.ConvertString(R("txID"))
            TxDate = GlobalStaffing.Common.ConvertDate(R("transactionDate"))
            Confirmations = GlobalStaffing.Common.ConvertInteger(R("confirmations"))
        End Sub
        Property NftID As Integer
        Property PoolType As eNFTHarvestDataType
        Property CoinCode As String
        Property TxID As String
        Property TxDate As Date
        Property Confirmations As Integer
    End Class
End Class
