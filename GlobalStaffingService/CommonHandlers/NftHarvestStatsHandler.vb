Option Strict On
Imports System.Xml.Serialization
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess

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
                            Dim viaBTCRes As viaBTCResponse
                            Using client = New Net.WebClient()
                                Dim url = "https://www.viabtc.net/res/observer/worker/group?coin=BTC&access_key=" & H.accessKey & "&user_id=" & H.userID
                                Dim res = Await client.DownloadStringTaskAsync(url).ConfigureAwait(False)
                                viaBTCRes = Newtonsoft.Json.JsonConvert.DeserializeObject(Of viaBTCResponse)(res)
                                If viaBTCRes.message <> "OK" Then
                                    Logger.Info("NftHarvestStatsHandler.RunAsync", "failed to retrieve viaBTC stat . nftID: " & R("id").ToString & " res: " & res)
                                    Throw New Exception("failed to retrieve viaBTC stat")
                                End If
                            End Using
                            Dim data = viaBTCRes.data.FirstOrDefault(Function(x) x.group_id = -1)
                            If data Is Nothing Then
                                Throw New Exception("failed to retrieve viaBTC group")
                            End If

                            Dim pList = ParametersList.Create("nftID", R("id")) _
                                .Add("total", data.total) _
                                .Add("active", data.active)
                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveNFTMiningStat", pList.ToArray).ConfigureAwait(False)

                            Await Task.Delay(2000).ConfigureAwait(False)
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
End Class
