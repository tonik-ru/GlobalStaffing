Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<WorkingPeriod(300)>
Public Class BatchHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            'since we using BB there is no reason to save on gas and make batches
            Return

            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactionBatch", Nothing).ConfigureAwait(False)

            For Each R As DataRow In DT.Rows
                If R("transactionID").ToString <> "" Then 'processing
                    If Val(R("confirmStatus")) = eTransactionStatus.Complete Then
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", R("id")))
                        params.Add(New SqlParameter("@execTxID", R("txID")))
                        params.Add(New SqlParameter("@execDate", Now))

                        Await GlobalStaffing.DB.ExecuteAsync(CN, "spSaveTransactionBatch", params.ToArray).ConfigureAwait(False)
                    End If
                Else 'new 
                    Dim params As New List(Of SqlParameter)

                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", R("customerID")))
                    params.Add(New SqlParameter("@fromWallet", R("fromWallet").ToString))
                    params.Add(New SqlParameter("@toWallet", R("toWallet").ToString))
                    params.Add(New SqlParameter("@fromCoinCode", R("fromCoinCode").ToString))
                    params.Add(New SqlParameter("@toCoinCode", R("coinCode").ToString))
                    params.Add(New SqlParameter("@fromAmount", R("fromAmount")))
                    params.Add(New SqlParameter("@fromAmountFiat", R("fromAmountFiat")))
                    params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Transfer))
                    params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                    params.Add(New SqlParameter("@confirmDate", Now))
                    params.Add(New SqlParameter("@createBy", DBNull.Value))
                    params.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Immediate))
                    Dim bbW = Await WalletPoolMgr.bbWallet(R("fromWallet").ToString, R("fromCoinCode").ToString).ConfigureAwait(False)
                    If bbW IsNot Nothing Then
                        params.Add(New SqlParameter("@fromWalletBB", bbW.BBaddress))
                    End If
                    bbW = Await WalletPoolMgr.bbWallet(R("toWallet").ToString, R("coinCode").ToString).ConfigureAwait(False)
                    If bbW IsNot Nothing Then
                        params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
                    End If

                    Dim dtR = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(params).ConfigureAwait(False)
                    SessionBasket.IsNewTransactionWaiting = True

                    params = New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", R("id")))
                    params.Add(New SqlParameter("@execTransactionID", dtR.Rows(0)("id")))
                    Await GlobalStaffing.DB.ExecuteAsync(CN, "spSaveTransactionBatch", params.ToArray).ConfigureAwait(False)
                End If
            Next
        Catch ex As Exception
            Logger.Log("BatchHandler.RunAsync", ex)
        End Try
    End Function
End Class
