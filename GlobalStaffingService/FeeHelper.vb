Option Strict On
Imports GlobalStaffing
Imports GlobalStaffingCrypto

Public Class FeeHelper
    'TODO: refactor to use GetNativeCoinAsync
    Public Shared Function GetGasAmount(details As BlockchainDetail, coin As CryptoCoin) As Decimal
        Dim gasUsed = CDec(details.gasUsed) / CDec(Math.Pow(10, coin.Decimals))
        If coin.isEthBlockchain() Then
            gasUsed = details.gasUsedEth
        ElseIf coin.isTronBlockchain() Then
            gasUsed = CDec(details.gasUsed) / CDec(Math.Pow(10, 6))
        ElseIf coin.isBtcBlockchain() OrElse coin.isLtcBlockchain() Then
            gasUsed = CDec(details.gasUsed) / CDec(Math.Pow(10, 8))
        End If
        Return gasUsed
    End Function

    Public Shared Async Function GetGasFiat(td As BlockchainDetail, fiatCode As String) As Task(Of Decimal)
        Dim coin = Await CryptoCoinService.Instance.ResolveCoinAsync(td.coinCode, td.Network).ConfigureAwait(False)
        Dim gasUsed = GetGasAmount(td, coin)
        Dim gasCoinCode = If(td.GasCoinCode, coin.NativeCoinCode)
        Dim gasFiat = Await CoinRates.ConvertAmountAsync(gasCoinCode, fiatCode, gasUsed).ConfigureAwait(False)
        Return gasFiat
    End Function
End Class
