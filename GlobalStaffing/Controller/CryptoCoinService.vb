Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffingCrypto.Core

Public Class CryptoCoinService
    Private Shared _instance As Lazy(Of CryptoCoinService) = New Lazy(Of CryptoCoinService)()
    Public Shared ReadOnly Property Instance As CryptoCoinService
        Get
            Return _instance.Value
        End Get
    End Property

    Private _coinList As List(Of CryptoCoin)

    Public Function GetCoinList() As List(Of CryptoCoin)
        If _coinList IsNot Nothing Then Return _coinList

        _coinList = Task.Run(Async Function() Await SessionBasket.AllCoins).GetAwaiter().GetResult()

        Return _coinList
    End Function

    Public Async Function GetCoinListAsync() As Task(Of List(Of CryptoCoin))
        If _coinList IsNot Nothing Then Return _coinList

        _coinList = Await SessionBasket.AllCoins().ConfigureAwait(False)

        Return _coinList
    End Function


    Public Function GetNativeCoinForNetwork(network As String) As CryptoCoin
        Dim c = GetCoinList().Where(Function(x) String.Compare(x.Network, network, True) = 0 AndAlso x.IsNative).FirstOrDefault()
        Return c
    End Function

    Public Function GetNativeCoin(coinCode As String, network As String) As CryptoCoin
        Dim c = ResolveCoin(coinCode, network)
        Return GetNativeCoin(c)
    End Function

    Public Function GetNativeCoin(coin As CryptoCoin) As CryptoCoin
        Dim c = GetCoinList().FindCoin(coin.NativeCoinCode, coin.Network)
        Return c
    End Function

    Public Async Function GetNativeCoinAsync(coin As CryptoCoin) As Task(Of CryptoCoin)
        Dim c = (Await GetCoinListAsync().ConfigureAwait(False)).FindCoin(coin.NativeCoinCode, coin.Network)
        Return c
    End Function

    Public Function ResolveCoin(coinCode As String, network As String) As CryptoCoin
        Return GetCoinList().FindCoin(coinCode, network)
    End Function

    Public Async Function ResolveCoinAsync(coinCode As String, network As String) As Task(Of CryptoCoin)
        Dim cl = Await GetCoinListAsync().ConfigureAwait(False)
        Return cl.FindCoin(coinCode, network)
    End Function
End Class
