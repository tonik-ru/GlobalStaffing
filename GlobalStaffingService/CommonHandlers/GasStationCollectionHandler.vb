Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<WorkingPeriod(900)>
Public Class GasStationCollectionHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim gas = GasMgr.NetworkFeeV2("USDC", "ETH", eTransferSpeed.Fast)

            If gas <= 0 Then
                Return
            End If


            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetGasCollection", New SqlParameter() {New SqlParameter("@gasPrice", gas)}).ConfigureAwait(False)
            For Each R In DT.Rows
                If R("amountCoin") < R("amount") OrElse R("amount") < 5 OrElse R("amount") < gas * 2 Then
                    'not enough funds in primary
                    Continue For
                End If

                Dim flag As eUrgencyFlag = Val(R("flag"))

                Dim profile = (Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(R("customerID")).ConfigureAwait(False))?.Tables(0).Select("incomingTransfer=1")?.FirstOrDefault()?.Field(Of Integer)("id")

                Dim params As New List(Of SqlParameter)

                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", R("customerID")))
                params.Add(New SqlParameter("@fromWallet", R("walletAddress").ToString))
                params.Add(New SqlParameter("@toWallet", R("feeServiceWallet").ToString))
                params.Add(New SqlParameter("@fromCoinCode", R("coinCode").ToString))
                params.Add(New SqlParameter("@fromNetwork", R("network").ToString))
                params.Add(New SqlParameter("@toCoinCode", "USDC"))
                params.Add(New SqlParameter("@fromAmount", R("amount")))
                params.Add(New SqlParameter("@fromAmountFiat", R("amount")))
                params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.ServiceReplenish))
                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                params.Add(New SqlParameter("@confirmDate", Now))
                params.Add(New SqlParameter("@createBy", DBNull.Value))
                params.Add(New SqlParameter("@network", "ETH"))
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))

                Dim bbW = Await WalletPoolMgr.bbWallet(R("walletAddress").ToString, R("coinCode").ToString).ConfigureAwait(False)
                If bbW IsNot Nothing Then
                    params.Add(New SqlParameter("@fromWalletBB", bbW.BBaddress))
                End If
                bbW = Await WalletPoolMgr.bbWallet(R("feeServiceWallet").ToString, "USDC").ConfigureAwait(False)
                If bbW IsNot Nothing Then
                    params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
                End If
                If profile.HasValue AndAlso profile.Value > 0 Then
                    params.Add(New SqlParameter("@destinationProfileID", profile))
                End If
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(params).ConfigureAwait(False)
            Next
        Catch ex As Exception
            Logger.Log("GasStationCollectionHandler.RunAsync", ex)
        End Try
    End Function

    Public Enum eUrgencyFlag
        Urgent = 0
        Expired = 1
        Scheduled = 2
    End Enum
End Class
