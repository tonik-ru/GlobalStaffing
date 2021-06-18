Namespace Biz
    Public Class GiftCardProviderFactory
        Public Shared Function GetGiftCardProvider() As IGiftCardProvider
            'Return New BitrefillGiftCardProvider()
            Return New BitPayGiftCardProvider()
        End Function
    End Class
End Namespace