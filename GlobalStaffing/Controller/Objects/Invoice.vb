Imports System.Data.SqlClient

<Serializable>
Public Class Invoice
    Inherits InvoiceBase

    Public Function RenderHTML(InvoiceType As eInvoiceType, ReplenishAmount As Decimal) As String
        Dim InvoiceRaw As String = SessionBasket.InvoiceHTML(0)
        Dim ItemRaw As String = SessionBasket.InvoiceHTML(1)

        Dim html As String = ""
        Dim invName As String = ""

        Select Case InvoiceType
            Case eInvoiceType.None
                invName = "Invoice"
            Case 1
                If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                    invName = "Private Receipt <span class='invoiceToTooltip private'>See Recipient</span>"
                Else
                    invName = "Receipt <span class='invoiceToTooltip private'>See Recipient</span>"
                End If
            Case 2
                invName = "Public Receipt <span class='invoiceToTooltip public private'>See Recipient</span>"
            Case 3 : invName = "Sales Invoice"
            Case 4 : invName = "Internal Invoice"
                If SessionBasket.CurrentVisitor.ActiveCustomer.Permission.AllowInternalInvoices = False Then
                    Return ""
                End If
        End Select
        html = InvoiceRaw

        html = html.Replace("~invoiceID~", Me.ID)
        html = html.Replace("~id~", InvoiceType)
        html = html.Replace("~invoiceName~", invName)
        html = html.Replace("~memo~", Me.Memo)
        html = html.Replace("~subTotal~", FormatCurrency(Me.SubTotal))
        html = html.Replace("~exchange~", Math.Floor(Me.ExchangeFee * 100) / 100)
        html = html.Replace("~network~", Math.Floor(Me.NetworkFee * 100) / 100)
        html = html.Replace("~discount~", Math.Floor(Me.Discount * 100) / 100)
        html = html.Replace("~shipping~", Math.Floor(Me.Shipping * 100) / 100)
        html = html.Replace("~tax~", Math.Floor(Me.Tax * 100) / 100)
        html = html.Replace("~total~", FormatCurrency(Me.Total))
        html = html.Replace("~networkControl~", If(InvoiceType = 1, " readonly ", ""))
        html = html.Replace("~exchangeControl~", If(InvoiceType = 1, " readonly ", ""))

        'If ReplenishAmount > 0 Then
        '    html = html.Replace("~addFeeClass~", "hasAddFee")
        '    html = html.Replace("~addFeeAmount~", "Includes $" & ReplenishAmount & " ETH")
        'Else
        '    html = html.Replace("~addFeeClass~", "")
        '    html = html.Replace("~addFeeAmount~", "")
        'End If

        Dim fields As String = ""
        For itemCount As Integer = 1 To Me.Items.Count
            Dim item As InvoiceItem = Me.Items(itemCount - 1)
            Dim field As String = ItemRaw
            field = field.Replace("~id~", InvoiceType & "." & itemCount)
            field = field.Replace("~itemName~", item.Item)
            field = field.Replace("~itemPrice~", If(item.Price > 0, Math.Floor(item.Price * 100) / 100, ""))
            field = field.Replace("~itemQty~", If(item.Qty > 0, item.Qty, "1"))
            field = field.Replace("~itemNote~", item.Description)
            field = field.Replace("~itemTotal~", FormatCurrency(item.Price * item.Qty))
            field = field.Replace("~itemRemove~", If(itemCount = 1, "", "<a href='javascript:void(0)' class='tra_invoiceRemoveItem' onclick='invoiceRemoveItem(this)'>Remove</a>"))

            fields &= field
        Next
        html = html.Replace("~hrows~", Me.Items.Count)

        Return html.Replace("~fields~", fields)

    End Function

    Public Function RenderPDF(R As DataRow, WebFolder As String, Output As eRender, GroupItems As Boolean) As Object

        Dim InvoiceRaw As String
        Dim ItemRaw As String
        Dim html As String = ""

        Dim profileR As DataRow = R.GetParentRow("Profiles")
        Dim profileAddR As DataRow = Nothing
        Dim customerR As DataRow = R.GetParentRow("Customers")

        If profileR IsNot Nothing Then
            profileAddR = profileR.GetParentRow(If(Common.ConvertBoolean(R("hasPublicInvoice")), "AddressesPu", "AddressesPr"))
        End If

        Me.exchangeFee = R("exchangeFee")
        Me.networkFee = R("networkFee")
        Me.discount = R("discount")
        Me.shipping = R("shipping")
        Me.tax = R("tax")
        Me.themeURL = R("url")
        Me.groupNameExists = Common.ConvertBoolean(R("groupNameExists"))
        Me.items = New List(Of InvoiceItem)

        For Each rItem As DataRow In R.GetChildRows("Items")
            Dim item As New InvoiceItem
            item.ID = rItem("invoiceId")
            item.Item = rItem("description")
            item.Qty = rItem("qty")
            'item.Description = rItem("note")
            item.Price = rItem("amountFiat")
            item.GroupName = rItem("groupName").ToString

            Me.items.Add(item)
        Next



        InvoiceRaw = IO.File.ReadAllText(WebFolder & "\invoicePDFtemplate.html")
        ItemRaw = IO.File.ReadAllText(WebFolder & "\invoicePDFitemtemplate.html")

        Dim billerAddress As String = ""
        If profileAddR IsNot Nothing AndAlso profileAddR("address1").ToString <> "" Then
            billerAddress = profileAddR("address1").ToString & " " & profileAddR("address2").ToString
            If profileAddR("city").ToString <> "" Then
                billerAddress &= "<br/>" & profileAddR("city").ToString
                If profileAddR("state").ToString <> "" OrElse profileAddR("zip").ToString <> "" Then
                    billerAddress &= ", " & profileAddR("state").ToString & " " & profileAddR("zip").ToString
                End If
            End If
            If profileAddR("country").ToString <> "" Then
                billerAddress &= "<br/>" & profileAddR("country").ToString
            End If
        End If
        If profileAddR IsNot Nothing AndAlso profileAddR("emailAddress").ToString <> "" Then
            If billerAddress <> "" Then
                billerAddress &= "<br/>" & profileAddR("emailAddress").ToString
            Else
                billerAddress &= profileAddR("emailAddress").ToString
            End If
        End If


        Dim billTo As String = customerR("billToHTML").ToString
        If billTo.Trim <> "" Then
            billTo = "<span style='font-size: 18px; line-height: 18px; font-weight: 500; display: block; padding-bottom: 15px;'>Bill To:</span>" & billTo
        End If


        Dim fields As String = ""
        If groupNameExists AndAlso GroupItems Then
            Dim groupped = items.
                    GroupBy(Function(x) x.GroupName,
                            Function(y) y,
                            Function(a, b) New With {.GroupName = a, .sumPrice = Math.Floor(b.Sum(Function(y) y.Price * y.Qty) * 100) / 100}).
                    ToList
            For Each g In groupped
                Dim field As String = ItemRaw.Replace("~itemName~", g.GroupName) _
                                    .Replace("~itemPrice~", g.sumPrice) _
                                    .Replace("~itemQty~", 1) _
                                    .Replace("~itemTotal~", FormatCurrency(g.sumPrice))

                fields &= field
            Next
        Else
            For itemCount As Integer = 1 To Me.items.Count
                Dim item As InvoiceItem = Me.items(itemCount - 1)
                Dim field As String = ItemRaw.Replace("~itemName~", item.Item) _
                    .Replace("~itemPrice~", If(item.Price > 0, Math.Floor(item.Price * 100) / 100, "")) _
                    .Replace("~itemQty~", If(item.Qty > 0, item.Qty, "1")) _
                    .Replace("~itemTotal~", FormatCurrency(item.Price * item.Qty))

                fields &= field
            Next
        End If


        Dim company = ""
        If profileAddR IsNot Nothing Then
            company = profileAddR("company").ToString
        End If

        html = InvoiceRaw.Replace("~billerName~", company) _
            .Replace("~billerAddress~", billerAddress) _
            .Replace("~invoiceNum~", R("id").ToString) _
            .Replace("~invoiceDate~", CDate(R("invoiceDate")).ToShortDateString) _
            .Replace("~dueDate~", CDate(R("invoiceDate")).ToShortDateString) _
            .Replace("~paidDate~", CDate(R("invoiceDate")).ToShortDateString) _
            .Replace("~billTo~", billTo) _
            .Replace("~total~", FormatCurrency(Me.Total)) _
            .Replace("~subtotal~", FormatCurrency(Me.SubTotal)) _
            .Replace("~tax~", FormatCurrency(Me.tax)) _
            .Replace("~fee~", FormatCurrency(Me.TotalFees)) _
            .Replace("~items~", fields) _
            .Replace("~disclaimer~", "")

        If Output = eRender.HTML Then
            Return html
        ElseIf Output = eRender.None Then
            Throw New gsException("Output not supported")
        Else
            Dim theme = SessionBasket.CurrentTheme(themeURL)
            Dim themePath = theme.ThemePath

            Dim headerHTML As String = ""
            Dim footerHTML As String = ""
            If IO.File.Exists(themePath & "\pdf\header.htm") Then
                headerHTML = IO.File.ReadAllText(themePath & "\pdf\header.htm").Replace("~path~", "file:///" & themePath.Replace("\", "/") & "/pdf/")
            End If
            If IO.File.Exists(themePath & "\pdf\footer.htm") Then
                footerHTML = IO.File.ReadAllText(themePath & "\pdf\footer.htm").Replace("~path~", "file:///" & themePath.Replace("\", "/") & "/pdf/")
            End If

            Dim raw = PDFGenerator.Generate(html, headerHTML, footerHTML, False)

            Select Case Output
                Case eRender.Bytes
                    Return raw
                Case eRender.Base64
                    Return Convert.ToBase64String(raw)
                Case eRender.File
                    Dim fileName = System.IO.Path.GetTempPath() + Guid.NewGuid().ToString() + ".pdf"
                    IO.File.WriteAllBytes(fileName, raw)
                    Return fileName
                Case Else
                    Return Nothing
            End Select
        End If
    End Function

    Public Enum eRender
        None = 0
        HTML = 1
        File = 2
        Bytes = 3
        Base64 = 4
    End Enum
End Class
