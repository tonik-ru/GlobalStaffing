
Imports System.Data.SqlClient

<WorkingPeriod(900)>
Public Class ReserveHandler
    Inherits CommonHandlerBase
    Protected Overrides Async Function RunAsync() As Task

        Try
            ReservePools = Await GlobalStaffing.ReservePoolMgr.LoadAsync.ConfigureAwait(False)

            For Each P In ReservePools
                Dim Pool As GlobalStaffing.ReservePool = Await GlobalStaffing.ReservePoolMgr.ReservePoolAsync(P.ID, "").ConfigureAwait(False)

                For Each W In Pool.Wallets
                    Dim coin = CoinList.FirstOrDefault(Function(x) x.CoinCode.ToLower = W.coinCode.ToLower)
                    Dim newBalance As Decimal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    'Dim newPending As Decimal
                    If newBalance <> W.WalletBalance Then
                        'Using CN
                        '    Dim DT As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("@walletID", W.ID)}).ConfigureAwait(False)
                        '    Dim Wallet As New GlobalStaffing.ReserveWallet(DT.Rows(0))
                        '    newPending = DT.Rows(0).Item("pendingBalance")
                        'End Using

                        Await GlobalStaffing.ReservePoolMgr.SetWalletBalance(W, newBalance).ConfigureAwait(False)
                    End If

                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", W.ID))
                    pList.Add(New SqlParameter("@balance", W.WalletBalance))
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
