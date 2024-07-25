Option Strict On
Imports System.Net
Imports System.Net.Http
Imports System.Runtime.InteropServices
Imports System.Security.Cryptography
Imports System.Text
Imports GlobalStaffingCrypto.Utils
Imports Newtonsoft.Json

Namespace Antpool
    Public Class AntpoolClient
        Private _client As HttpClient
        Private _userId As String
        Private _apiKey As String
        Private _apiSecret As String

        Public Sub New(userId As String, apiKey As String, apiSecret As String)
            _client = New HttpClient With {.BaseAddress = New Uri("https://antpool.com/api/")}
            _client.Timeout = TimeSpan.FromSeconds(20)
            _userId = userId
            _apiKey = apiKey
            _apiSecret = apiSecret
        End Sub

        Public Function GetMiners(coin As String) As Task(Of GetHashrateResponse)
            Dim r = New GetHashrateRequest() With {.coin = coin}
            Return ExecutePostRequest(Of GetHashrateResponse)("hashrate.htm", r)
        End Function

        Public Function GetWorkers(coin As String, pageSize As Integer, pageNum As Integer) As Task(Of GetWorkersDataResponse)
            Dim r = New GetWorkersRequest() With {.coin = coin, .pageEnable = 1, .pageSize = pageSize, .page = pageNum}
            Return ExecutePostRequest(Of GetWorkersDataResponse)("workers.htm", r)
        End Function

        Public Function GetAccountOverview(coin As String) As Task(Of GetAccountOverviewResponse)
            Dim r = New GetAccountOverviewRequest() With {.coin = coin, .userId = _userId}
            Return ExecutePostRequest(Of GetAccountOverviewResponse)("accountOverview.htm", r)
        End Function

        Public Function GetHashrateChart(coin As String) As Task(Of GetHashrateChartResponse)
            Dim r = New GetHashrateChartRequest With {.coinType = coin, .userId = _userId, .type = 2}
            Return ExecutePostRequest(Of GetHashrateChartResponse)("userHashrateChart.htm", r)
        End Function

        Public Function GetUserWorkerList(coin As String, workerStatus As Integer, page As Integer, pageSize As Integer) As Task(Of GetUserWorkerListResponse)
            Dim r = New GetUserWorkerListRequest With {.coinType = coin, .userId = _userId, .workerStatus = workerStatus, .pageSize = pageSize, .page = page}
            Return ExecutePostRequest(Of GetUserWorkerListResponse)("userWorkerList.htm", r)
        End Function

        Public Function GetAccountBalance(coin As String) As Task(Of GetAccountBalanceResponse)
            Dim r = New GetAccountBalanceRequest With {.coin = coin, .userId = _userId}
            Return ExecutePostRequest(Of GetAccountBalanceResponse)("account.htm", r)
        End Function

        Private Async Function ExecutePostRequest(Of T)(requestUri As String, r As BaseRequest) As Task(Of T)
            Dim sig = GetSignature()
            r.signature = sig.Item2
            r.nonce = $"{sig.Item1}"
            r.key = _apiKey

            Dim formContent = New FormUrlEncodedContent(ToKeyValues(r))
            'Dim formContent = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(r), Encoding.UTF8, "application/json")

            Dim resp As HttpResponseMessage
            Try
                resp = Await _client.PostAsync(requestUri, formContent)
            Catch ex As TaskCanceledException
                Throw New TaskCanceledException($"error reading: {requestUri}", ex)
            End Try
            resp.EnsureSuccessStatusCode()

            Dim res = JsonConvert.DeserializeObject(Of T)(Await resp.Content.ReadAsStringAsync())
            Dim br = TryCast(res, BaseResponse)
            If br IsNot Nothing AndAlso br.code <> 0 Then Throw New ApplicationException(br.message)
            Return res
        End Function

        Private Function GetSignature() As Tuple(Of Long, String)
            Dim nonce = TimeHelper.ConvertToUnixTime(DateTime.Now)
            Dim strMsg = $"{_userId}{_apiKey}{nonce}"

            Dim key = Encoding.Default.GetBytes(_apiSecret)

            Using hmac = New HMACSHA256(key)
                Dim hashValue As Byte() = hmac.ComputeHash(Encoding.UTF8.GetBytes(strMsg))
                Dim hex = New StringBuilder(hashValue.Length * 2)

                For Each b In hashValue
                    hex.AppendFormat("{0:X2}", b)
                Next

                Return New Tuple(Of Long, String)(nonce, hex.ToString())
            End Using
        End Function

        Public Function ToKeyValues(obj As Object) As Dictionary(Of String, String)
            Dim keyvalues = obj.GetType() _
                .GetProperties() _
                .Where(Function(x) x.GetValue(obj) IsNot Nothing) _
                .ToDictionary(Function(x) x.Name, Function(x) $"{x.GetValue(obj)}")
            Return keyvalues
        End Function
    End Class
End Namespace