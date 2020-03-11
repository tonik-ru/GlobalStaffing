
Imports System.Data.SqlClient

<WorkingPeriod(900)>
Public Class ReserveHandler
    Inherits CommonHandlerBase
    Protected Overrides Async Function RunAsync() As Task
        Try
            If ReservePools?.Count > 0 Then
            Else
                Dim ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("customerID", -1)}).ConfigureAwait(False)
                ds.Relations.Add("Wallets", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("reserveID"))
                ReservePools = ds.Tables(0).Select().Select(Function(x) New GlobalStaffing.ReservePool(x)).ToList
            End If
            For Each P In ReservePools
                For Each W In P.Wallets
                    Dim coin = CoinList.FirstOrDefault(Function(x) x.CoinCode.ToLower = W.coinCode.ToLower)
                    W.Balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))

                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", W.ID))
                    pList.Add(New SqlParameter("@balance", W.Balance))
                    pList.Add(New SqlParameter("@balanceLastcheck", Now))

                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pList.ToArray).ConfigureAwait(False)
                Next
            Next
        Catch ex As Exception
            Logger.Log("ReserveHandler.RunAsync", ex)
        End Try
    End Function

    Public Shared ReservePools As List(Of GlobalStaffing.ReservePool)
End Class
