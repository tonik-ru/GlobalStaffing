Namespace BlockchainAccess.Model
    Public Class CustomerCryptoWalletInfo
        Public Property CustomerId As Integer
        Public Property Address As String
        Public Property CoinCode As String
        Public Property Network As String
        Public Property WalletData As Wyre.Model.WalletInfo
    End Class
End Namespace