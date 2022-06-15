Option Strict On
Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Xml.Serialization
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports Newtonsoft.Json

<WorkingPeriod(900, 600)>
Public Class NftHarvestStatsHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim alerts As New SortedDictionary(Of String, List(Of List(Of String)))

            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetNFTHarvestData", Nothing).ConfigureAwait(False)
            For Each R As DataRow In DT.Rows
                Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
                Dim harvestList As List(Of NFTHarvestData)
                Using temp = New IO.StringReader(R("harvestData").ToString)
                    harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
                End Using

                For Each H In harvestList
                    Select Case H.type
                        Case eNFTHarvestDataType.viaBTC

                            'get active workers
                            'Dim viaBTCRes As viaBTCResponse
                            'Using client = New Net.WebClient()
                            '    Dim url = "https://www.viabtc.net/res/observer/worker/group?coin=BTC&access_key=" & H.accessKey & "&user_id=" & H.userID
                            '    Dim res = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                            '    Try
                            '        viaBTCRes = Newtonsoft.Json.JsonConvert.DeserializeObject(Of viaBTCResponse)(res)
                            '    Catch ex As Exception
                            '        Throw New Exception("Error parsing " & url & ".  payload: " & res)
                            '    End Try

                            '    If viaBTCRes.message <> "OK" Then
                            '        Logger.Info("NftHarvestStatsHandler.RunAsync", "failed to retrieve viaBTC stat . nftID: " & R("id").ToString & " res: " & res)
                            '        Throw New Exception("failed to retrieve viaBTC stat")
                            '    End If
                            'End Using
                            'Dim data = viaBTCRes.data.FirstOrDefault(Function(x) x.group_id = -1)
                            'If data Is Nothing Then
                            '    Throw New Exception("failed to retrieve viaBTC group")
                            'End If
                            Dim totalUnits As Integer = 0
                            Dim activeUnits As Integer = 0
                            Dim downUnits As String = ""

                            Dim viaBTCWorkerRes As viaBTCWorkerResponse
                            'get worker data
                            Using client = New Net.WebClient()
                                Dim url = "https://www.viabtc.net/res/observer/worker?group_id=-1&access_key=" & H.accessKey & "&coin=BTC&limit=500&user_id=" & H.userID
                                Dim res = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                                Try
                                    viaBTCWorkerRes = Newtonsoft.Json.JsonConvert.DeserializeObject(Of viaBTCWorkerResponse)(res)
                                Catch ex As Exception
                                    Throw New Exception("Error parsing " & url & ".  payload: " & res)
                                End Try

                                If viaBTCWorkerRes.message <> "OK" Then
                                    Logger.Info("NftHarvestStatsHandler.RunAsync", "failed to retrieve viaBTC worker stat . nftID: " & R("id").ToString & " res: " & res)
                                    Throw New Exception("failed to retrieve viaBTC worker stat")
                                End If
                            End Using
                            downUnits = Join(viaBTCWorkerRes.data.data.Where(Function(x) x.status <> "active").Select(Function(x) x.name).ToArray, ",")
                            totalUnits = viaBTCWorkerRes.data.data.Count
                            activeUnits = viaBTCWorkerRes.data.data.Where(Function(x) x.status = "active").Count

                            'prepare worker details
                            Dim workerData As List(Of viaBTCWorkerDetailshort) = viaBTCWorkerRes.data.data.Select(Function(x) New viaBTCWorkerDetailshort With {
                                                                                                                      .name = x.name,
                                                                                                                      .minHashrate = CLng(x.hashrate_10min),
                                                                                                                      .hourHashrate = CLng(x.hashrate_1hour)}).ToList


                            Await Task.Delay(1000).ConfigureAwait(False)

                            'get hashrate stats
                            Dim viaBTCChartRes As viaBTCChartResponse
                            Using client = New Net.WebClient()
                                Dim url = "https://www.viabtc.net/res/observer/hashrate/chart?coin=BTC&access_key=" & H.accessKey & "&interval=hour&utc=true&user_id=" & H.userID
                                Dim res = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                                viaBTCChartRes = Newtonsoft.Json.JsonConvert.DeserializeObject(Of viaBTCChartResponse)(res)
                                If viaBTCChartRes.message <> "OK" Then
                                    Logger.Info("NftHarvestStatsHandler.RunAsync", "failed to retrieve viaBTC stat . nftID: " & R("id").ToString & " res: " & res)
                                    Throw New Exception("failed to retrieve viaBTC stat")
                                End If
                            End Using
                            Dim Epoch As New DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                            Dim chartStart = Epoch.AddMilliseconds(CLng(viaBTCChartRes.data.start)).ToLocalTime
                            Dim datapoints As New List(Of dataPoint)
                            Dim presentationUnit = viaBTCChartRes.data.unit
                            For count = 0 To viaBTCChartRes.data.hashrate.Count - 1
                                datapoints.Add(New dataPoint With {.dt = chartStart.AddHours(count),
                                                                .hashrate = viaBTCChartRes.data.hashrate(count) * If(presentationUnit = "T", 0.001D, 1D),
                                                                .rejectrate = viaBTCChartRes.data.reject_rate(count)})
                            Next
                            Dim formatSettings As New JsonSerializerSettings With {.DateFormatString = "yyyy-MM-dd HH:00"}
                            Dim jsonStats = Newtonsoft.Json.JsonConvert.SerializeObject(datapoints, formatSettings)
                            Dim jsonWorkers = Newtonsoft.Json.JsonConvert.SerializeObject(workerData, formatSettings)
                            Dim pList = ParametersList.Create("nftID", R("id")) _
                                .Add("total", totalUnits) _
                                .Add("active", activeUnits) _
                                .Add("stats", jsonStats) _
                                .Add("@workers", jsonWorkers)
                            If downUnits <> "" Then pList.Add("@inactiveWorkers", downUnits)
                            Dim DTStat = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveNFTMiningStat", pList.ToArray).ConfigureAwait(False)

                            'alert operator about unit down
                            If DTStat.Rows.Count > 0 Then
                                For Each rr As DataRow In DTStat.Rows
                                    Dim status = rr("activeStatus").ToString & "~" & rr("location").ToString
                                    If alerts.ContainsKey(status) = False Then
                                        alerts.Add(status, New List(Of List(Of String)))
                                    End If
                                    If alerts(status) Is Nothing OrElse alerts(status).Count = 0 Then
                                        alerts(status).Add(New List(Of String))
                                    ElseIf alerts(status)(alerts(status).Count - 1).Count > 100 Then '100 workers per message batch
                                        alerts(status).Add(New List(Of String))
                                    End If
                                    alerts(status)(alerts(status).Count - 1).Add(rr("internalName").ToString & vbTab & "sub" & rr("nftID").ToString)
                                Next
                            End If

                            Await Task.Delay(1000).ConfigureAwait(False)

                            'get pending balance
                            If H.apiKey <> "" AndAlso H.userID <> "" Then
                                Using client = New HttpClient
                                    Dim url = "http://199.19.74.152:8002/ViaBtcService/rest/GetAccountBalance"
                                    Dim payload = "{""request"": {""ApiKey"": """ & H.apiKey & """,""SubAccountId"": " & H.userID & ",""CoinCode"": ""BTC""}}"

                                    Dim req = New HttpRequestMessage(HttpMethod.Post, url) With {
                                        .Content = New StringContent(payload, Text.Encoding.UTF8, "application/json")
                                    }

                                    Try
                                        Dim res = Await client.SendAsync(req).ConfigureAwait(False)
                                        Dim response = Await res.Content.ReadAsStringAsync.ConfigureAwait(False)
                                        response = response.Replace("""", "")
                                        pList = ParametersList.Create("@id", R("id")) _
                                                .Add("@pendingBalance", Val(response)) _
                                                .Add("@pendingBalanceCheckDt", Now)

                                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveNFT", pList.ToArray).ConfigureAwait(False)
                                    Catch ex As Net.WebException
                                        Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
                                        Throw New Exception(sr.ReadToEnd)
                                    End Try
                                End Using
                            End If

                            Await Task.Delay(2000).ConfigureAwait(False)

                            'Dim missingDt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetNFTMissingHarvestData", New SqlParameter() {New SqlParameter("@nftID", R("id"))}).ConfigureAwait(False)
                            'If missingDt.Rows.Count > 0 Then
                            '    Dim url = "https://www.viabtc.net/res/observer/hashrate/chart?coin=BTC&access_key=" & H.accessKey & "&interval=hour&utc=true" & "&user_id=" & H.userID

                            'End If
                    End Select
                Next
            Next

            Dim alertHeader As Boolean = False
            Dim Msg As New Text.StringBuilder
            For Each pair In alerts
                If pair.Value IsNot Nothing AndAlso pair.Value.Count > 0 Then
                    Dim alert = Split(pair.Key, "~")
                    For Each batch In pair.Value
                        Dim txt = Join(batch.ToArray(), vbCrLf)

                        If Msg.Length > 0 AndAlso Msg.Length + txt.Length > 4000 Then
                            Dim Bot = New Telegram.Bot.TelegramBotClient("5303394323:AAFWKp0uYpXFKtjmlXgfhf5-T4cLLHocZtM") 't.me/WattumAlertsBot
                            Await Telegram.Bot.TelegramBotClientExtensions.SendTextMessageAsync(Bot, New Telegram.Bot.Types.ChatId(-655563338), Left(Msg.ToString, 4095)).ConfigureAwait(False)

                            Msg.Clear()
                            alertHeader = False
                        End If

                        Dim status As String
                        Select Case CInt(alert(0))
                            Case 1 : status = "active"
                            Case 2 : status = "lowhash"
                            Case 3 : status = "interrupt"
                            Case 4 : status = "down"
                            Case Else : status = "unknown"
                        End Select

                        If alertHeader = False Then
                            Msg.AppendLine($"The follwoing issues detected in {alert(1)}:")
                            alertHeader = True
                        End If
                        Msg.AppendLine(vbCrLf & status & vbCrLf & txt)
                    Next
                End If
            Next
            If Msg.Length > 0 Then
                'chatID -655563338
                'chatTitle "Wattum Alerts"

                Dim Bot = New Telegram.Bot.TelegramBotClient("5303394323:AAFWKp0uYpXFKtjmlXgfhf5-T4cLLHocZtM") 't.me/WattumAlertsBot
                Await Telegram.Bot.TelegramBotClientExtensions.SendTextMessageAsync(Bot, New Telegram.Bot.Types.ChatId(-655563338), Left(Msg.ToString, 4095)).ConfigureAwait(False)
            End If

            Await CollectBlockchainStats().ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("NftHarvestStatsHandler.RunAsync", ex)
        End Try


    End Function

    Private Async Function CollectBlockchainStats() As Task
        Dim obj As cryptoRootobject
        Dim obj2 As cryptoRootobject2
        Using client = New Net.WebClient()
            client.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
            client.Headers.Add("authorization", "Apikey 1edba5e6aab1036a24f703b4cc8bce44febac19cb79ff5b153afc65023c9d797")
            Dim wresult As String = Await client.DownloadStringTaskAsync("https://min-api.cryptocompare.com/data/blockchain/mining/calculator?fsyms=BTC,ETH,LTC&tsyms=USD").ConfigureAwait(False)
            obj = Newtonsoft.Json.JsonConvert.DeserializeObject(Of cryptoRootobject)(wresult)

            wresult = Await client.DownloadStringTaskAsync("https://min-api.cryptocompare.com/data/blockchain/latest?fsym=btc").ConfigureAwait(False)
            obj2 = Newtonsoft.Json.JsonConvert.DeserializeObject(Of cryptoRootobject2)(wresult)
        End Using

        Dim params As List(Of SqlParameter)

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@code", "BTC"))
        params.Add(New SqlParameter("@blockReward", Math.Round(obj.Data.BTC.CoinInfo.BlockReward, 6)))
        params.Add(New SqlParameter("@blockTime", Math.Round(obj.Data.BTC.CoinInfo.BlockTime)))
        params.Add(New SqlParameter("@difficulty", Math.Round(obj2.Data.difficulty, 4)))
        Await DB.ExecuteNonQueryAsync(CN, "spSaveBlockchainStats", params.ToArray, True).ConfigureAwait(False)

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@code", "ETH"))
        params.Add(New SqlParameter("@blockReward", Math.Round(obj.Data.ETH.CoinInfo.BlockReward, 6)))
        params.Add(New SqlParameter("@blockTime", Math.Round(obj.Data.ETH.CoinInfo.BlockTime)))
        Await DB.ExecuteNonQueryAsync(CN, "spSaveBlockchainStats", params.ToArray, True).ConfigureAwait(False)

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@code", "LTC"))
        params.Add(New SqlParameter("@blockReward", Math.Round(obj.Data.LTC.CoinInfo.BlockReward, 6)))
        params.Add(New SqlParameter("@blockTime", Math.Round(obj.Data.LTC.CoinInfo.BlockTime)))
        Await DB.ExecuteNonQueryAsync(CN, "spSaveBlockchainStats", params.ToArray, True).ConfigureAwait(False)
    End Function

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
        Public Property dt As DateTime
        Public Property hashrate As Decimal
        Public Property rejectrate As Decimal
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
        Public Property minHashrate As Long
        Public Property hourHashrate As Long
        Public Property name As String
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
End Class


