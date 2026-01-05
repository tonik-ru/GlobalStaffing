Imports Newtonsoft.Json
Imports System.Net
Imports System.Net.Http
Imports GlobalStaffingCrypto.BlockchainAccess.Ethereum.Etherscan.DTO

Public Class EtherscanClient
    Implements IDisposable

    Private ReadOnly _apiKey As String
    Private ReadOnly _baseUrl As String
    Private ReadOnly _httpClient As HttpClient
    Protected Shared ReadOnly _timeConstraint As RateLimiter.TimeLimiter

    Shared Sub New()
        _timeConstraint = RateLimiter.TimeLimiter.GetFromMaxCountByInterval(3, TimeSpan.FromMilliseconds(900))
    End Sub

    Sub New(baseUrl As String, apiKey As String, Optional webclient As HttpClient = Nothing)
        Me._apiKey = apiKey
        Me._httpClient = If(webclient, New HttpClient())
        Me._baseUrl = baseUrl
    End Sub

    Public Async Function GetNormalTransactions(walletAddress As String, Optional page As Integer = 1, Optional offset As Integer = 100, Optional sortAsc As Boolean = False) As Task(Of EtherscanTransactionDto)
        Dim query = PrepareQuery("account", "txlist")
        Dim url = $"{_baseUrl}{query}&address={walletAddress}&page={page}&offset={offset}&sort={If(sortAsc, "asc", "desc")}"
        Return Await DoRequest(Of EtherscanTransactionDto)(url).ConfigureAwait(False)
    End Function

    Public Async Function GetERC20Transactions(walletAddress As String, contractAddress As String, Optional page As Integer = 1, Optional offset As Integer = 100, Optional sortAsc As Boolean = False) As Task(Of EtherscanTransactionDto)
        Dim query = PrepareQuery("account", "tokentx")
        Dim url = $"{_baseUrl}{query}&address={walletAddress}&contractaddress={contractAddress}&page={page}&offset={offset}&sort={If(sortAsc, "asc", "desc")}"
        Return Await DoRequest(Of EtherscanTransactionDto)(url).ConfigureAwait(False)
    End Function

    Private Function PrepareQuery(moduleName As String, actionName As String) As String
        Return $"/api?chainid=1&apikey={_apiKey}&module={moduleName}&action={actionName}"
    End Function

    Private Async Function DoRequest(Of T As EtherscanBaseResponse)(url As String) As Task(Of T)
        Dim responseContent = Await Core.Executor.ExecuteWithRetryAsync(Function() _timeConstraint.Perform(Function() _httpClient.GetStringAsync(url)), 3, 1).ConfigureAwait(False)
        Dim res As T = JsonConvert.DeserializeObject(Of T)(responseContent)
        If res.message <> "OK" AndAlso res.message <> "No transactions found" Then
            Throw New Exception($"EtherscanClient Error on url: {url} | message: {res.message}")
        End If
        Return res
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        _httpClient?.Dispose()
    End Sub
End Class
