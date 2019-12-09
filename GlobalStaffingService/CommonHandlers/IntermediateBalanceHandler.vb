Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<DailyStartTime("2:30 pm")>
Public Class IntermediateBalanceHandler
    Inherits CommonHandlerBase

    Protected CoinList As List(Of CryptoCoin)
    Private Shared sync As New SemaphoreSlim(1, 1)

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim dt = Await DB.ExecuteDTAsync(CN, "spGetCustomerCoinCode", New SqlParameter() {}).ConfigureAwait(False)
            CoinList = dt.Select.Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals")))}).ToList()
            dt = Await DB.ExecuteDTAsync(CN, "spGetIntermediateProfile", New SqlParameter() {New SqlParameter("@id", 0)}).ConfigureAwait(False)
            Dim ipList = dt.Select.Select(Function(x) New IntermediateProfile(x))
            Dim tasks = ipList.Where(Function(x) Not String.IsNullOrEmpty(x.entryWallet)).Select(Function(y) GetBalances(y))
            Await Task.WhenAll(tasks).ConfigureAwait(False)
        Catch ex As Exception
            Logger.Log("IntermediateBalanceHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function GetBalances(ip As IntermediateProfile) As Task
        For Each coin In CoinList.SkipWhile(Function(x) x.CoinCode.ToLower = "btc")
            Dim bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(ip.entryWallet, coin).ConfigureAwait(False)
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@profileID", ip.ID))
            pList.Add(New SqlParameter("@coinCode", coin.CoinCode))
            pList.Add(New SqlParameter("@balance", CDec(bal / Math.Pow(10, coin.Decimals))))
            Await sync.WaitAsync()
            Try
                Await DB.ExecuteDTAsync(CN, "spSaveIntermediateBalance", pList.ToArray()).ConfigureAwait(False)
            Finally
                sync.Release()
            End Try
        Next
    End Function
End Class
