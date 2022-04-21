Imports System.Drawing
Imports EvoPdf

Public Class PDFGenerator
    Shared Sub New()
        HtmlToPdfConverter.PdfConverterConcurrencyLevel = 6 '6 threads
    End Sub
    Public Shared Function Generate(ContentHTML As String, HeaderHTML As String, FooterHTML As String, FooterPages As Boolean, Optional Orientation As PdfPageOrientation = PdfPageOrientation.Portrait) As Byte()
        Dim htmlToPdfConverter As New HtmlToPdfConverter()

        htmlToPdfConverter.LicenseKey = "yUdXRlVVRlJSX1VGXkhWRlVXSFdUSF9fX19GVg=="
        htmlToPdfConverter.ConversionDelay = 0
        htmlToPdfConverter.ManualTriggeringConversionDelay = 0

        htmlToPdfConverter.PdfDocumentOptions.TableHeaderRepeatEnabled = True
        htmlToPdfConverter.PdfDocumentOptions.TableFooterRepeatEnabled = True

        htmlToPdfConverter.PdfDocumentOptions.PdfPageOrientation = Orientation
        htmlToPdfConverter.PdfDocumentOptions.PdfPageSize = PdfPageSize.A4
        htmlToPdfConverter.PdfDocumentOptions.PdfCompressionLevel = PdfCompressionLevel.Normal

        If HeaderHTML <> "" Then
            htmlToPdfConverter.PdfHeaderOptions.HeaderBackColor = Color.White
            Dim header As New HtmlToPdfElement(HeaderHTML, "")
            header.FitWidth = True
            htmlToPdfConverter.PdfHeaderOptions.AddElement(header)

            htmlToPdfConverter.PdfDocumentOptions.ShowHeader = True
        Else
            htmlToPdfConverter.PdfDocumentOptions.TopSpacing = 30
            htmlToPdfConverter.PdfDocumentOptions.ShowHeader = False
        End If

        If FooterHTML <> "" OrElse FooterPages Then
            htmlToPdfConverter.PdfFooterOptions.FooterBackColor = Color.White
            If FooterHTML <> "" Then
                Dim footer As New HtmlToPdfElement(FooterHTML, "")
                footer.FitWidth = True
                htmlToPdfConverter.PdfFooterOptions.AddElement(footer)
            End If
            If FooterPages Then
                Dim footerText As New TextElement(0, 30, "Page &p; of &P;  ", New Font(New FontFamily("Times New Roman"), 10, GraphicsUnit.Point))
                footerText.TextAlign = HorizontalTextAlign.Right
                footerText.ForeColor = Color.DimGray
                footerText.EmbedSysFont = True
                htmlToPdfConverter.PdfFooterOptions.AddElement(footerText)

                If FooterHTML = "" Then
                    Dim footerWidth As Single = htmlToPdfConverter.PdfDocumentOptions.PdfPageSize.Width - htmlToPdfConverter.PdfDocumentOptions.LeftMargin - htmlToPdfConverter.PdfDocumentOptions.RightMargin
                    Dim footerLine As New LineElement(0, 0, footerWidth, 0)
                    footerLine.ForeColor = Color.DimGray
                    htmlToPdfConverter.PdfFooterOptions.AddElement(footerLine)
                End If
            End If

            htmlToPdfConverter.PdfDocumentOptions.ShowFooter = True
        Else
            htmlToPdfConverter.PdfDocumentOptions.BottomSpacing = 30
            htmlToPdfConverter.PdfDocumentOptions.ShowFooter = False
        End If

        Dim outPdfBuffer() As Byte = Nothing
        outPdfBuffer = htmlToPdfConverter.ConvertHtml(ContentHTML, "")

        Return outPdfBuffer
    End Function
End Class
