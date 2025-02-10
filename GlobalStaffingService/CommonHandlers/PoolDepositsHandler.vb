Option Strict On

Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto
Imports GlobalStaffingService.Dto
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

        Dim DT = Await DB.ExecuteDTAsync(CN, "spGetLatestPoolDeposits", Nothing).ConfigureAwait(False)

        Dim DS = Await DB.ExecuteDSAsync(CN, "spGetNFTHarvestData", New SqlParameter() {New SqlParameter("@skipPaused", 1)}).ConfigureAwait(False)
        DS.Tables(0).TableName = "nft"
        Dim testWhere As String = ""

        Dim maxThreads As Integer = 5
        Dim semaphore As New SemaphoreSlim(maxThreads, maxThreads)

        Dim tasks As New List(Of Task)

        'recordd new deposits
        For Each rNft As DataRow In DS.Tables("nft").Select(testWhere) '.Where(Function(x) {171, 176, 179, 180, 184, 186, 187}.Contains(x.id) = False).ToArray()
            tasks.Add(Task.Run(Async Function()
                                   Dim nftId As Integer = CInt(rNft("id"))
                                   Await semaphore.WaitAsync()
                                   Try
                                       Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
                                       Dim harvestList As List(Of NFTHarvestData)
                                       Using temp = New IO.StringReader(rNft("harvestData").ToString)
                                           harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
                                       End Using

                                       Dim row = DT.Select($"nftid={nftId}").FirstOrDefault
                                       Dim startDt As DateTime = #1/1/2024#
                                       Dim dt2 = GlobalStaffing.Common.ConvertDate(row?("notConfirmDate")) ' the latest unconfirmed date within week
                                       If row IsNot Nothing Then
                                           Dim dt1 = GlobalStaffing.Common.ConvertDate(row("confirmDate"))
                                           If dt1 > dt2 Then
                                               If harvestList.Count > 1 Then
                                                   startDt = dt1.AddHours(-6) 'in case one pool is later then another
                                               Else
                                                   startDt = dt1.AddSeconds(30)
                                               End If
                                           ElseIf dt2 > startDt Then
                                               startDt = dt2.AddHours(-1)
                                           End If
                                       End If

                                       Dim poolData As List(Of PoolWithdrawalData) = Nothing
                                       Try
                                           poolData = (Await PoolWithdrawal.PoolWithdrawalService.GetPoolWithdrawalAsync(harvestList, Logger, startDt).ConfigureAwait(False)).Pools
                                       Finally
                                           ExecutionTimeLogger.Stop($"PoolDepositsHandler.GetPoolWithdrawalAsync.{runID}{If(poolData Is Nothing, "(interrupted/failed)", "")} id={nftId}", st).ConfigureAwait(False).GetAwaiter().GetResult()
                                       End Try
                                       For Each P In poolData
                                           For Each W In P.WithdrawalItems
                                               Select Case W.Coin.ToUpper
                                                   Case "KDA" : W.TxId &= ":0"
                                                   Case "ZIL", "ETC" : W.TxId = "0x" & W.TxId
                                               End Select

                                               Dim pList As New List(Of SqlParameter)
                                               pList.Add(New SqlParameter("@nftID", nftId))
                                               pList.Add(New SqlParameter("@poolTypeID", P.PoolType))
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
                                       Next

                                       ' update uncorfirmed transactions
                                       If dt2 <> DateTime.MinValue Then ' it will contain data if unconfirmed transactions in the last 7 days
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

                                           Await PoolWithdrawal.PoolWithdrawalService.FillWithBlockchain(uncorfirmedTrs, Logger).ConfigureAwait(False)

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
End Class
