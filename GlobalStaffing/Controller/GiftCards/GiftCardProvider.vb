Namespace Biz
    Public Class GiftCardProvider
        Public Shared Function GetAllCards() As List(Of GiftCard)
            Dim provider As IGiftCardProvider = New BitrefillGiftCardProvider()
            Dim output As List(Of GiftCard) = New List(Of GiftCard)
            'output = provider.GetCards()

            'For Each Card In output.Where(Function(x) x.name.StartsWith("Bitrefill Balance Card")).ToArray
            '    output.Remove(Card)
            'Next

            'Dim DT As DataTable = SessionBasket.Countries.Tables(0)
            'For Each Card In output
            '    Dim rows = SessionBasket.Countries.Tables(0).Select("countryCode='" & Card.Countries(0) & "'")
            '    If rows.Count > 0 Then
            '        Dim cR = rows(0)
            '        Dim foundText As String = ""
            '        If Card.name.EndsWith(" " & cR("countryName")) Then
            '            foundText = " " & cR("countryName")
            '        ElseIf Card.name.EndsWith(" " & cR("countryCode3")) Then
            '            foundText = " " & cR("countryCode3")
            '        ElseIf Card.name.EndsWith(" " & cR("countryCode")) Then
            '            foundText = " " & cR("countryCode")
            '        ElseIf cR("backsymbol").ToString <> "" AndAlso Card.name.EndsWith(" " & cR("backsymbol")) Then
            '            foundText = " " & cR("backsymbol").ToString
            '        ElseIf Card.name.EndsWith(" UK") Then
            '            foundText = " UK"
            '        ElseIf Card.name.EndsWith(" Russia") Then
            '            foundText = " Russia"
            '        ElseIf Card.name.EndsWith(" UAE") Then 'United Arab Emirates
            '            foundText = " UAE"
            '        ElseIf Card.name.EndsWith(" Korea") Then 'south korea
            '            foundText = " Korea"
            '        ElseIf Card.name.EndsWith(" South Korea") Then
            '            foundText = " South Korea"
            '        End If

            '        If foundText <> "" Then
            '            Card.name = Left(Card.name, Len(Card.name) - Len(foundText))
            '        End If
            '    End If
            'Next

            provider = New BitPayGiftCardProvider
            Dim bitpay = provider.GetCards

            For Each Card In bitpay
                Dim c = output.FirstOrDefault(Function(X) X.name.ToLower.Replace("-", "").Replace(" ", "").StartsWith(Card.name.ToLower.Replace("-", "").Replace(" ", "")) AndAlso X.Countries.Contains("US"))
                If c IsNot Nothing Then
                    If Card.redeemUrl <> "" Then c.redeemUrl = Card.redeemUrl
                    If Card.website <> "" Then c.website = Card.website
                Else
                    Card.Categories = New List(Of String)
                    Card.Categories.Add("other")
                    Card.Countries = New List(Of String)
                    Card.Countries.Add("US")

                    output.Add(Card)
                End If
            Next

            Return output
        End Function
    End Class
End Namespace