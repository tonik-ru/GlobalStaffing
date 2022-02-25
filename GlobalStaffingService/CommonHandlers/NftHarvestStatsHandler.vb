Option Strict On
Imports System.Data.SqlClient
Imports System.Xml.Serialization
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports Newtonsoft.Json

<WorkingPeriod(3600)>
Public Class NftHarvestStatsHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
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
                            Dim viaBTCRes As viaBTCResponse
                            Using client = New Net.WebClient()
                                Dim url = "https://www.viabtc.net/res/observer/worker/group?coin=BTC&access_key=" & H.accessKey & "&user_id=" & H.userID
                                Dim res = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                                Try
                                    viaBTCRes = Newtonsoft.Json.JsonConvert.DeserializeObject(Of viaBTCResponse)(res)
                                Catch ex As Exception
                                    Throw New Exception("Error parsing " & url & ".  payload: " & res)
                                End Try

                                If viaBTCRes.message <> "OK" Then
                                    Logger.Info("NftHarvestStatsHandler.RunAsync", "failed to retrieve viaBTC stat . nftID: " & R("id").ToString & " res: " & res)
                                    Throw New Exception("failed to retrieve viaBTC stat")
                                End If
                            End Using
                            Dim data = viaBTCRes.data.FirstOrDefault(Function(x) x.group_id = -1)
                            If data Is Nothing Then
                                Throw New Exception("failed to retrieve viaBTC group")
                            End If

                            'get hashrate stats
                            Dim viaBTCChartRes As viaBTCChartResponse
                            Using client = New Net.WebClient()
                                Dim url = "https://www.viabtc.net/res/observer/hashrate/chart?coin=BTC&access_key=" & H.accessKey & "&interval=hour&utc=true" & "&user_id=" & H.userID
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
                            For count = 0 To viaBTCChartRes.data.hashrate.Count - 1
                                datapoints.Add(New dataPoint With {.dt = chartStart.AddHours(count), .hashrate = viaBTCChartRes.data.hashrate(count), .rejectrate = viaBTCChartRes.data.reject_rate(count)})
                            Next
                            Dim formatSettings As New JsonSerializerSettings With {.DateFormatString = "yyyy-MM-dd HH:00"}
                            Dim jsonStats = Newtonsoft.Json.JsonConvert.SerializeObject(datapoints, formatSettings)



                            Dim pList = ParametersList.Create("nftID", R("id")) _
                                .Add("total", data.total) _
                                .Add("active", data.active) _
                                .Add("stats", jsonStats)
                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveNFTMiningStat", pList.ToArray).ConfigureAwait(False)



                            Await Task.Delay(2000).ConfigureAwait(False)

                            'Dim missingDt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetNFTMissingHarvestData", New SqlParameter() {New SqlParameter("@nftID", R("id"))}).ConfigureAwait(False)
                            'If missingDt.Rows.Count > 0 Then
                            '    Dim url = "https://www.viabtc.net/res/observer/hashrate/chart?coin=BTC&access_key=" & H.accessKey & "&interval=hour&utc=true" & "&user_id=" & H.userID

                            'End If
                    End Select
                Next
            Next
        Catch ex As Exception
            Logger.Log("NftHarvestStatsHandler.RunAsync", ex)
        End Try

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
End Class
