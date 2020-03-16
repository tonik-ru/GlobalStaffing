Imports System.Net
Imports System.Numerics
Imports NBitcoin
Imports Newtonsoft.Json

Public Class Bitcoin
    Public Sub New()

    End Sub

    Public Shared Async Function GetBalanceAsync(Address As String, coin As CryptoCoin) As Task(Of BigInteger)
        If coin.CoinCode.ToLower <> "btc" Then Return 0
        Dim wc As New WebClient()
        Dim json = Await wc.DownloadStringTaskAsync("https://api.bitcore.io/api/BTC/mainnet/address/" + Address + "/balance").ConfigureAwait(False)
        Dim jo = JsonConvert.DeserializeObject(json)
        Dim ret = BigInteger.Parse(jo("balance").Value)
        Return ret
    End Function

    Public Shared Function CreateWallet() As NewWallet
        Dim wallet As New NewWallet
        Dim k As New Key
        wallet.privateKey = k.GetWif(Network.Main).ToString
        wallet.address = k.GetWif(Network.Main).GetAddress(ScriptPubKeyType.Legacy).ToString
        Return wallet
    End Function

    Public Shared Async Function SendAsync(fromAddress As String, privateKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, Optional tryCount As Integer = 3, Optional Nonce As BigInteger = Nothing) As Task(Of String)

    End Function
End Class
