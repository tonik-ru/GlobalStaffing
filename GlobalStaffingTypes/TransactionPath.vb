Imports GlobalStaffingCrypto

Public Class TransactionPath
    Public Path As eTransactionPath
    Public fromCoin As CryptoCoin
    Public toCoin As CryptoCoin
    Public P As DestinationProfile
    Public Wfrom As CustomerAccount
    Public Wto As CustomerAccount
    Public Anonymous As eAnonymousType
    Public isSameReservePool As Boolean
    Public Customer As Object
End Class
