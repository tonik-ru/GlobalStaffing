Option Strict On
Imports GlobalStaffingCrypto

Public Class FeeHelper
    Public Shared Function GetGasAmount(details As BlockchainDetail, coin As CryptoCoin) As Decimal
        Dim gasUsed = 0D
        If coin.isEthBlockchain Then
            gasUsed = details.gasUsedEth
        ElseIf coin.isTronBlockchain() Then
            gasUsed = CDec(details.gasPrice) / CDec(Math.Pow(10, 6))
        ElseIf coin.isBtcBlockchain Then
            gasUsed = details.gasUsedBtc
        End If
        Return gasUsed
    End Function
End Class
