Namespace Dto
    Public Class WalletTransferRequest
        Public Property PoolId As Integer
        Public Property ReserveRuleId As Integer
        Public Property FromWallet As GlobalStaffing.ReserveWallet
        Public Property ToWallet As GlobalStaffing.ReserveWallet
        Public Property CoinAmount As Decimal
        Public Property Network As String
        Public Property ConsolidationRuleId As Integer
        Public Property SendFullAmount As Boolean
    End Class
End Namespace