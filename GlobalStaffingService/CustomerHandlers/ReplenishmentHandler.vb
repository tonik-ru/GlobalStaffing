Imports System.Data.SqlClient
Imports GlobalStaffingCrypto
Imports GlobalStaffingService

'<DailyStartTime("2 am")>
<WorkingPeriod(300)>
Public Class ReplenishmentHandler
    Inherits HandlerBase

    Public Shared Property IntermediateReplenishment As New EthReplenishment
    Shared Property ethcoin As New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .ContractAddress = ""}

    Protected Overrides Async Function RunAsync() As Task
        Try

            If isIntermediateReplenishmentAvailable Then
                For Each App In Apps.Where(Function(x) x.autoReplinish = True AndAlso x.bankName <> "BTC")
                    Dim ethamount As Decimal = 0
                    Dim replenishAmount As Decimal = GlobalStaffing.SessionBasket.ReplenishmentNeeded(ethcoin, 1, App.bankID)
                    If replenishAmount > 0 Then
                        Await ReplenishGasIfNeeded(IntermediateReplenishment, App.bankID, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, ethcoin.Decimals))), "").ConfigureAwait(False)
                    End If
                Next
            End If

        Catch ex As Exception
            Logger.Log("ReplenishmentHandler.RunAsync", ex)
        End Try
    End Function

    Public Shared ReadOnly Property isIntermediateReplenishmentAvailable As Boolean
        Get
            Return IntermediateReplenishment.AmountFiat > 0 AndAlso IntermediateReplenishment.LowLimit > 0 AndAlso Not String.IsNullOrEmpty(IntermediateReplenishment.FromAddress) AndAlso Not String.IsNullOrEmpty(IntermediateReplenishment.PrivateKey)
        End Get
    End Property

    Public Shared Async Function ReplenishGasIfNeeded(replenishment As EthReplenishment, toAddress As String, FiatCode As String, reserve As Numerics.BigInteger, coinCode As String) As Task(Of String)
        If coinCode.ToLower = "btc" Then Return Nothing
        Dim fiatAmount As Decimal = 0
        If replenishment.LowLimit > 0 Then
            Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(toAddress, ethcoin).ConfigureAwait(False) - reserve) / CDec(Math.Pow(10, ethcoin.Decimals))
            fiatAmount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ethcoin.CoinCode, FiatCode, ethBalance).ConfigureAwait(False)
        End If
        If replenishment.LowLimit <= 0 OrElse fiatAmount < replenishment.LowLimit Then
            Dim amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ethcoin.CoinCode, FiatCode, replenishment.AmountFiat).ConfigureAwait(False)
            Dim replBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(replenishment.FromAddress, ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, ethcoin.Decimals))
            If replBalance < (amount * 2 + Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ethcoin.CoinCode, FiatCode, 1).ConfigureAwait(False)) Then
                'Await Logger.SendEmailNotificationAsync("Insufficient Gas", $"Need to replenish eth for replenishment source {replenishment.FromAddress}")
                Throw New Exception($"Need to replenish eth for replenishment source {replenishment.FromAddress}")
            End If
            Dim result = Await GlobalStaffingCrypto.Crypto.SendAsync(replenishment.FromAddress, replenishment.PrivateKey, toAddress, ethcoin, amount * CDec(Math.Pow(10, ethcoin.Decimals)), Nothing).ConfigureAwait(False)
            If result Is Nothing OrElse result.LastError IsNot Nothing OrElse String.IsNullOrEmpty(result.TxID) Then
                Throw New Exception("Got error on gas replenishment attempt", result?.LastError)
            End If
            Dim receipt = Await GlobalStaffingCrypto.Crypto.WaitReceipt(ethcoin, result.TxID).ConfigureAwait(False)
            If receipt Then Return result.TxID
        End If
        Return Nothing
    End Function

End Class
