<Serializable>
Public Class WalletBasket
    Public Wallet As GlobalStaffingCrypto.NewWallet
    Public CreateDate As DateTime
    Public EncodedKey As String
    Public EncodedSignKey As String
    Public Property Network As String
    Public Property Provider As eNetworkProvider

    Public ReadOnly Property Address As String
        Get
            Return Wallet?.address
        End Get
    End Property

End Class

Public Enum eNetworkProvider
    Blockchain = 0
    Wyre = 1
    Spritz = 2
End Enum