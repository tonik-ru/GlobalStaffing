Option Strict On
Imports System.Net
Imports GlobalStaffing.Model.Bitrefill

Namespace Biz
    Public Class BitrefillGiftCardProvider
        Implements IGiftCardProvider

        Public Function GetCards() As List(Of GiftCard) Implements IGiftCardProvider.GetCards
            Dim cards = New List(Of GiftCard)
            Dim url = "https://www.bitrefill.com/api/search?c=all-gift-cards&country=&limit=5000&q=&s=2" '"https://www.bitrefill.com/api/search?c=all-gift-cards&country=usa&limit=1000&q=&s=2"
            Dim wc = GetWebClient()
            wc.Encoding = Text.Encoding.UTF8

            Dim dirStr = wc.DownloadString(New Uri(url))
            Dim dir = Newtonsoft.Json.JsonConvert.DeserializeObject(Of CardsDirectory)(dirStr)

            For Each p In dir.products
                If Not p.isRanged AndAlso p.packages Is Nothing Then
                    Continue For
                End If

                Dim localPath = HttpContext.Current.Server.MapPath("~\ui\src\content\images\giftcards\")
                'Dim localPath = "c:\sce\giftCards\"

                Dim sourceURL = $"https://www.bitrefill.com/content/cn/b_rgb%3Affffff%2Cc_pad%2Ch_212%2Cw_350/v{p.iconVersion}/{p.iconImage}.jpg"
                Dim sourceIconURL = $"https://www.bitrefill.com/content/cn/b_rgb%3Affffff%2Cc_pad%2Ch_212%2Cw_350/v{p.iconVersion}/{p.iconImage}.jpg"
                Dim sourceLogoURL = $"https://www.bitrefill.com/content/cn/b_rgb%3Affffff%2Cc_pad%2Ch_212%2Cw_350/v{p.logoVersion}/{p.logoImage}.jpg"

                Dim imageFile = $"{p.iconImage}.jpg"
                Dim imageURL = "\ui\src\content\images\giftcards\" & imageFile

                Dim iconFile = $"{p.iconImage}.jpg"
                Dim iconURL As String = "\ui\src\content\images\giftcards\" & iconFile

                Dim logoFile = $"{p.logoImage}.jpg"
                Dim logoURL As String = "\ui\src\content\images\giftcards\" & logoFile

                If IO.File.Exists(localPath & imageFile) = False Then
                    DownloadFile(sourceURL, localPath & imageFile)
                End If
                If IO.File.Exists(localPath & iconFile) = False Then
                    DownloadFile(sourceIconURL, localPath & iconFile)
                End If
                If IO.File.Exists(localPath & logoFile) = False Then
                    Try
                        DownloadFile(sourceLogoURL, localPath & logoFile)
                    Catch ex As Exception
                        logoFile = iconFile
                    End Try
                End If

                Dim bc = New GiftCard With {.name = p.name,
                                    .cardImage = imageURL,
                                    .currency = p.currency,
                                    .defaultClaimCodeType = "code",
                                    .emailRequired = False,
                                    .icon = iconURL,
                                    .logo = logoURL,
                                    .logoBackgroundColor = p.logoBackground,
                                    .maxAmount = CInt(If(p.isRanged AndAlso p.range IsNot Nothing, p.range.max, p.packages.Max(Function(x) If(x.amount.HasValue, CInt(x.amount), CInt(x.value))))),
                                    .minAmount = CInt(If(p.isRanged AndAlso p.range IsNot Nothing, p.range.min, p.packages.Min(Function(x) If(x.amount.HasValue, CInt(x.amount), CInt(x.value))))),
                                    .redeemUrl = "",
                                    .terms = p.terms,
                                    .type = If(p.isRanged, "range", "fixed"),
                                    .website = "",
                                    .Countries = p.countries,
                                    .Categories = p.categories,
                                    .ProfileType = eDestinationProfileType.BitRefill}

                p.descriptions?.TryGetValue("en", bc.description)
                p.instructions?.TryGetValue("en", bc.redeemInstructions)
                bc.description = If(String.IsNullOrEmpty(bc.description) = False, bc.description.Replace("\n", "<br>"), "")
                bc.terms = If(String.IsNullOrEmpty(bc.terms) = False, bc.terms.Replace("\n", "<br>"), "")
                bc.redeemInstructions = If(String.IsNullOrEmpty(bc.redeemInstructions) = False, bc.redeemInstructions.Replace("\n", "<br>"), "")
                bc.redeemUrl = If(String.IsNullOrEmpty(bc.redeemUrl) = False, bc.redeemUrl.Replace("\n", "<br>"), "")

                For Each pi In p.packages
                    bc.amount.Add(CInt(IIf(pi.amount.HasValue, pi.amount, pi.value)))
                Next

                bc.amount.Sort()
                cards.Add(bc)
            Next

            Return cards
        End Function

        Private Function GetWebClient() As WebClient
            Dim wc = New WebClient()
            wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/89.0.4389.114 Safari/537.36")
            Return wc
        End Function

        Private Sub DownloadFile(address As String, fileName As String)
            Dim wc = GetWebClient()
            wc.DownloadFile(address, fileName)
        End Sub
    End Class
End Namespace
