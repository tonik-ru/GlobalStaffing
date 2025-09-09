Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto

<WorkingPeriod(120, 900)>
Public Class CommonBalanceTrackingHandler
    Inherits CommonHandlerBase

    Private Shared lostGoodnessCache As New Dictionary(Of Integer, Date)
    Private _msgService As MessagesService
    Public Sub New()
        _msgService = ServiceFactory.GetMessagesService()
    End Sub
    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim DT = Await DB.ExecuteDTAsyncV2(CN, "spGetAppBalanceForCheck").ConfigureAwait(False)
            'Dim tasks = DT.Select().AsParallel().Select(Function(x) CheckApp(x))
            Dim results As New List(Of BalanceTrackingResult)
            Dim olock = New SemaphoreSlim(1, 1)
            Dim tasks = DT.Select().Select(Function(x)
                                               Return Task.Run(Sub()
                                                                   Dim res = CheckApp(x).ConfigureAwait(False).GetAwaiter().GetResult()
                                                                   olock.Wait()
                                                                   results.Add(res)
                                                                   olock.Release()
                                                               End Sub)
                                           End Function).ToList()
            Await Task.WhenAll(tasks).ConfigureAwait(False)

            Dim formatSettings As New Newtonsoft.Json.JsonSerializerSettings With {.DateFormatString = "yyyy-MM-dd HH:mm:ss"}
            Dim json As String = Newtonsoft.Json.JsonConvert.SerializeObject(results.Where(Function(x) x?.Data IsNot Nothing).Select(Function(x) x.Data), formatSettings)
            Dim dtSave = Await DB.ExecuteDTAsyncV2(CN, "spSaveBalanceTrackingV2", {New SqlParameter("@data", json)}).ConfigureAwait(False)
            dtSave.Select().ToList.ForEach(Sub(x)
                                               Dim appID = GlobalStaffing.Common.ConvertInteger(x("appID"))
                                               Dim R = results.FirstOrDefault(Function(rs) rs IsNot Nothing AndAlso rs.Data IsNot Nothing AndAlso rs.Data.appID = appID)
                                               If R Is Nothing Then Return
                                               If lostGoodnessCache.ContainsKey(appID) Then
                                                   If R.isGood Then
                                                       lostGoodnessCache.Remove(appID)
                                                   ElseIf lostGoodnessCache(appID).AddMinutes(8) < Now Then
                                                       Dim message As String = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") & " - Wallet balance changed to unsync. customerID: " & R.Data.customerID & ", accID: " & If(Convert.IsDBNull(x("accountID")), "", x("accountID").ToString) & ", appID: " & appID & ", address: " & R.address & ", coin: " & R.Coin.CoinCode
                                                       If R.Data.blockchainBalance < (R.Data.dbBalance + R.Data.dbPending) Then
                                                           message &= ", blockchain amount LESS than db"
                                                       Else
                                                           message &= ", blockchain amount GREATER than db"
                                                       End If
                                                       _msgService.EnqueueMessage(eTelegramDestination.BbaMonitor, message)
                                                       lostGoodnessCache.Remove(appID)
                                                   End If
                                               Else
                                                   If R.Data.doGoodnessCheck AndAlso CInt(x("changed")) > 0 AndAlso CInt(x("isGood")) = 0 Then
                                                       lostGoodnessCache(appID) = Now
                                                   End If
                                               End If
                                           End Sub)
        Catch ex As Exception
            Logger.Log("CommonBalanceTrackingHandler.RunAsync", ex)
        End Try
    End Function

    Protected Async Function CheckApp(R As DataRow) As Task(Of BalanceTrackingResult)
        Dim res As New BalanceTrackingResultData
        Dim isGood As Boolean
        Dim coin As CryptoCoin
        Dim address As String
        Try
            res.id = 0
            res.doGoodnessCheck = GlobalStaffing.Common.ConvertBoolean(R("proceed"))
            res.appID = GlobalStaffing.Common.ConvertInteger(R("appID"))
            res.customerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
            'res.accountID = Nothing
            res.lastTxID = GlobalStaffing.Common.ConvertInteger(R("lastTxID"))
            res.dbBalance = GlobalStaffing.Common.ConvertDecimal(R("amountCoin"))
            res.dbPending = GlobalStaffing.Common.ConvertDecimal(R("amountCoinPending")) '+ GlobalStaffing.Common.ConvertDecimal(R("toAmountCoinPending"))
            address = GlobalStaffing.Common.ConvertString(R("bankID"))
            Dim coinCode As String = GlobalStaffing.Common.ConvertString(R("coinCode"))
            Dim network As String = GlobalStaffing.Common.ConvertString(R("network"))
            Dim bbWallet As String = GlobalStaffing.Common.ConvertString(R("bbWallet"))
            If Not String.IsNullOrEmpty(bbWallet) Then
                address = bbWallet
                coinCode = GlobalStaffing.Common.ConvertString(R("bbCoinCode"))
                network = "BB"
            End If
            coin = CoinList.FindCoin(coinCode, network)
            For i = 1 To 5
                Try
                    res.blockchainBalance = coin.AmountToDecimal(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    Exit For
                Catch ex As Exception
                    If i = 5 Then
                        Throw
                    End If
                End Try
                Await Task.Delay(500).ConfigureAwait(False)
            Next
            res.lastBlockNumber = Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(coin).ConfigureAwait(False)
            Dim dbAmountWithPending = res.dbBalance + res.dbPending
            Dim isPepe = String.Compare(coinCode, "PEPE", True) = 0
            If isPepe Then
                res.dbBalance = Decimal.Floor(res.dbBalance)
                dbAmountWithPending = Decimal.Floor(dbAmountWithPending)
            End If
            isGood = (res.blockchainBalance = res.dbBalance) OrElse (res.blockchainBalance = dbAmountWithPending) OrElse (isPepe AndAlso Math.Abs(res.blockchainBalance.Value - res.dbBalance.Value) <= 1)

            'If Not isGood AndAlso Not lostGoodnessCache.ContainsKey(res.appID) Then
            '    lostGoodnessCache(res.appID) = Now
            'ElseIf isGood Then
            '    lostGoodnessCache.Remove(res.appID)
            'End If
        Catch ex As Exception
            Logger.Log($"CommonBalanceTrackingHandler.CheckApp appID:{R?("appID")}", ex)
            res = Nothing
        End Try
        Return New BalanceTrackingResult With {.isGood = isGood, .address = address, .Coin = coin, .Data = res}
    End Function

    Class BalanceTrackingResultData
        Public id As Integer
        Public appID As Integer
        Public customerID As Integer
        Public accountID As Integer?
        Public blockchainBalance As Decimal?
        Public dbBalance As Decimal?
        Public dbPending As Decimal?
        Public lastTxID As Integer?
        Public lastBlockNumber As Long?
        Public doGoodnessCheck As Boolean?
    End Class

    Class BalanceTrackingResult
        Public isGood As Boolean
        Public address As String
        Public Coin As CryptoCoin
        Public Data As BalanceTrackingResultData
    End Class
End Class
