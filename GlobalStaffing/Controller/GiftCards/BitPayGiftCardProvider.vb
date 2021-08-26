Imports System.Net

Namespace Biz
    Public Class BitPayGiftCardProvider
        Implements IGiftCardProvider

        Public Function GetGiftCards() As List(Of GiftCard) Implements IGiftCardProvider.GetCards
            Dim cards = New List(Of GiftCard)
            Dim url As String = "https://bitpay.com/gift-cards/cards"
            Dim req As Net.HttpWebRequest = Net.WebRequest.Create(url)
            req.Method = "GET"
            Dim res As Net.HttpWebResponse = req.GetResponse()
            If (req.HaveResponse AndAlso res IsNot Nothing) Then
                Dim reader As IO.StreamReader = New IO.StreamReader(res.GetResponseStream())
                Dim sbSource As Text.StringBuilder = New Text.StringBuilder(reader.ReadToEnd())

                Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
                Dim o As Object = ser.DeserializeObject(sbSource.ToString)
                If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                    For Each item As KeyValuePair(Of String, Object) In CType(o, Generic.Dictionary(Of String, Object))
                        Dim X As GiftCard = Nothing
                        For Each values As Dictionary(Of String, Object) In item.Value
                            If X Is Nothing Then
                                Dim localPath As String = Web.HttpContext.Current.Server.MapPath("~\ui\src\content\images\giftcards\")

                                Dim sourceURL As New Uri(values.FirstOrDefault(Function(z) z.Key = "cardImage").Value)
                                Dim sourceIconURL As New Uri(values.FirstOrDefault(Function(z) z.Key = "icon").Value)
                                Dim sourceLogoURL As New Uri(values.FirstOrDefault(Function(z) z.Key = "logo").Value)

                                Dim imageFile As String = sourceURL.Segments(sourceURL.Segments.Count - 2).Replace("/", "") & "-" & sourceURL.Segments(sourceURL.Segments.Count - 1)
                                Dim imageURL As String = "\ui\src\content\images\giftcards\" & imageFile

                                Dim iconFile As String = sourceIconURL.Segments(sourceIconURL.Segments.Count - 2).Replace("/", "") & "-" & sourceIconURL.Segments(sourceIconURL.Segments.Count - 1)
                                Dim iconURL As String = "\ui\src\content\images\giftcards\" & iconFile

                                Dim logoFile As String = sourceLogoURL.Segments(sourceLogoURL.Segments.Count - 2).Replace("/", "") & "-" & sourceLogoURL.Segments(sourceLogoURL.Segments.Count - 1)
                                Dim logoURL As String = "\ui\src\content\images\giftcards\" & logoFile

                                If IO.File.Exists(localPath & imageFile) = False Then
                                    Dim wc As New WebClient
                                    wc.DownloadFile(sourceURL, localPath & imageFile)
                                End If
                                If IO.File.Exists(localPath & iconFile) = False Then
                                    Dim wc As New WebClient
                                    wc.DownloadFile(sourceIconURL, localPath & iconFile)
                                End If
                                If IO.File.Exists(localPath & logoFile) = False Then
                                    Dim wc As New WebClient
                                    Try
                                        wc.DownloadFile(sourceLogoURL, localPath & logoFile)
                                    Catch ex As Exception
                                        logoFile = iconFile
                                    End Try
                                End If

                                X = New GiftCard With {.name = item.Key,
                                                    .cardImage = imageURL,
                                                    .currency = values.FirstOrDefault(Function(z) z.Key = "currency").Value,
                                                    .defaultClaimCodeType = values.FirstOrDefault(Function(z) z.Key = "defaultClaimCodeType").Value,
                                                    .description = values.FirstOrDefault(Function(z) z.Key = "description").Value,
                                                    .emailRequired = Common.ConvertBoolean(values.FirstOrDefault(Function(z) z.Key = "emailRequired").Value),
                                                    .icon = iconURL,
                                                    .logo = logoURL,
                                                    .logoBackgroundColor = values.FirstOrDefault(Function(z) z.Key = "logoBackgroundColor").Value,
                                                    .maxAmount = Val(values.FirstOrDefault(Function(z) z.Key = "maxAmount").Value),
                                                    .minAmount = Val(values.FirstOrDefault(Function(z) z.Key = "minAmount").Value),
                                                    .redeemInstructions = values.FirstOrDefault(Function(z) z.Key = "redeemInstructions").Value,
                                                    .redeemUrl = values.FirstOrDefault(Function(z) z.Key = "redeemUrl").Value,
                                                    .terms = values.FirstOrDefault(Function(z) z.Key = "terms").Value,
                                                    .type = values.FirstOrDefault(Function(z) z.Key = "type").Value,
                                                    .website = values.FirstOrDefault(Function(z) z.Key = "website").Value,
                                                    .ProfileType = eDestinationProfileType.BitPay}

                                X.description = If(String.IsNullOrEmpty(X.description) = False, X.description.Replace("\n", "<br>"), "")
                                X.terms = If(String.IsNullOrEmpty(X.terms) = False, X.terms.Replace("\n", "<br>"), "")
                                X.redeemInstructions = If(String.IsNullOrEmpty(X.redeemInstructions) = False, X.redeemInstructions.Replace("\n", "<br>"), "")
                                X.redeemUrl = If(String.IsNullOrEmpty(X.redeemUrl) = False, X.redeemUrl.Replace("\n", "<br>"), "")
                            End If
                            X.amount.Add(Val(values.FirstOrDefault(Function(z) z.Key = "amount").Value))
                            X.amount.Sort()
                        Next

                        If X.type = "fixed" AndAlso X.amount.Count > 1 Then
                            X.maxAmount = 0
                            X.minAmount = 0
                        End If
                        cards.Add(X)

                    Next
                Else
                End If
            End If
            req = Nothing
            res.Close()
            res = Nothing
            Return cards
        End Function
    End Class
End Namespace