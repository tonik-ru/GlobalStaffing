
Imports System.Data.SqlClient

<WorkingPeriod(900)>
Public Class ReserveHandler
    Inherits CommonHandlerBase
    Protected Overrides Async Function RunAsync() As Task

        Try
            If ReservePools?.Count > 0 Then
                'do nothing 
            Else
                ReservePools = Await GlobalStaffing.ReservePoolMgr.LoadAsync.ConfigureAwait(False)
            End If

            For Each P In ReservePools
                Dim Pool As GlobalStaffing.ReservePool = Await GlobalStaffing.ReservePoolMgr.ReservePoolAsync(P.ID).ConfigureAwait(False)

                Dim balanceChanged As Boolean = False
                For Each W In Pool.WalletList
                    Dim coin = CoinList.FirstOrDefault(Function(x) x.CoinCode.ToLower = W.coinCode.ToLower)
                    Dim newBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    If newBalance <> W.WalletBalance Then
                        W.WalletBalance = newBalance
                        balanceChanged = True
                    End If

                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", W.ID))
                    pList.Add(New SqlParameter("@balance", W.WalletBalance))
                    pList.Add(New SqlParameter("@balanceLastcheck", Now))

                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pList.ToArray).ConfigureAwait(False)
                Next
                If balanceChanged Then
                    GlobalStaffing.ReservePoolMgr.ResetPool(Pool.ID)
                End If
            Next


        Catch ex As Exception
            Logger.Log("ReserveHandler.RunAsync", ex)
        End Try
    End Function

    Public Shared ReservePools As List(Of GlobalStaffing.ReservePool)
End Class
