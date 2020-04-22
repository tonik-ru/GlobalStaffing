<Serializable>
Public Class WalletBasket
    Public Wallet As GlobalStaffingCrypto.NewWallet
    Public CreateDate As DateTime
    Public EncodedKey As String
    Public EncodedSignKey As String

    Public ReadOnly Property Address As String
        Get
            Return Wallet?.address
        End Get
    End Property

End Class
