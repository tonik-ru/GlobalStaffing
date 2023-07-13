Imports GlobalStaffing

Namespace Dto
    Public Class WalletTransferRequest
        Public Property Dt As DateTime
        Public Property PoolId As Integer
        Public Property ReserveRuleId As Integer
        Public Property FromWallet As GlobalStaffing.ReserveWallet
        Public Property ToWallet As GlobalStaffing.ReserveWallet
        Public Property AmountCoin As Decimal
        Public Property Network As String
        Public Property ConsolidationRuleId As Integer
        Public Property SendFullAmount As Boolean
        Public Property DestinationProfileId As Integer?
        Public Property TransferReason As eTransferReason
    End Class
End Namespace