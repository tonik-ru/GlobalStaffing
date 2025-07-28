Imports GlobalStaffingCrypto
Public Class InvestWithdrawalPrepare
    Property ProviderAccountID As String
    Property ToWallet As String
    Property FromWallet As String
    Property Coin As CryptoCoin
    Property Amount As Decimal
    Property TaskID As String
    Property MaxSlippagePercent As Double
End Class
