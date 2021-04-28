Namespace Biz
    Public Class GiftCardProvider
        Public Shared Function GetAllCards() As List(Of GiftCard)
            Dim provider As IGiftCardProvider = New BitrefillGiftCardProvider()
            Dim output As List(Of GiftCard) = provider.GetCards()

            provider = New BitPayGiftCardProvider
            Dim bitpay = provider.GetCards

            For Each Card In bitpay
                Dim c = output.FirstOrDefault(Function(X) X.name.ToLower.Replace("-", "").Replace(" ", "").StartsWith(Card.name.ToLower.Replace("-", "").Replace(" ", "")) AndAlso X.Countries.Contains("US"))
                If c IsNot Nothing Then
                    If Card.redeemUrl <> "" Then c.redeemUrl = Card.redeemUrl
                    If Card.website <> "" Then c.website = Card.website
                Else
                    Card.Categories = New List(Of String)
                    Card.Categories.Add("Other")

                    output.Add(Card)
                End If
            Next

            Return output
        End Function
    End Class
End Namespace