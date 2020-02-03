Imports System.Data.SqlClient

<Serializable>
Public Class Invoice
    Public Property ID As Integer

    Public Property Memo As String
    Public Property AddressID As Integer

    Public Property Items As List(Of InvoiceItem)
    Public Property Discount As Decimal
    Public Property Shipping As Decimal
    Public Property Tax As Decimal

    Public Property ExchangeFee As Decimal
    Public Property NetworkFee As Decimal
    Public Property CreateDate As DateTime

    Public Function SubTotal() As Decimal
        Return Items.Sum(Function(x) x.Price * x.Qty)
    End Function
    Public Function Total() As Decimal
        Dim x As Decimal = SubTotal() + Tax + Shipping - Discount
        x += Math.Floor((ExchangeFee / 100D * x) * 100D) / 100D + NetworkFee
        Return x
    End Function
    Public Function TotalNoFees() As Decimal
        Return SubTotal() + Tax + Shipping - Discount
    End Function
    Public Function TotalFees() As Decimal
        Dim x As Decimal = SubTotal() + Tax + Shipping - Discount
        Return Math.Floor((ExchangeFee / 100D * x) * 100D) / 100D + NetworkFee
    End Function

    Public Function Load(CN As SqlConnection, ID As Integer, ProfileID As Integer) As Boolean
        Dim params As New List(Of SqlParameter)
        If ID > 0 Then params.Add(New SqlParameter("@id", ID))
        If ProfileID > 0 Then params.Add(New SqlParameter("@profileid", ProfileID))

        Dim DS As DataSet = DB.ExecuteDS(CN, "spGetInvoice", params.ToArray)
        DS.Tables(0).TableName = "Invoice"
        DS.Tables(1).TableName = "Item"
        DS.Relations.Add(New DataRelation("Items", DS.Tables("Invoice").Columns("id"), DS.Tables("Item").Columns("invoiceID")))

        If DS.Tables("Invoice").Rows.Count = 0 Then
            Return False
        End If

        Dim rInvoice As DataRow = DS.Tables("Invoice").Rows(0)

        Me.ID = rInvoice("id")
        Me.CreateDate = rInvoice("createDate")
        Me.ExchangeFee = rInvoice("exchangeFee")
        Me.NetworkFee = rInvoice("networkFee")
        Me.Discount = rInvoice("discount")
        Me.Shipping = rInvoice("shipping")
        Me.Tax = rInvoice("tax")
        Me.Memo = rInvoice("memo").ToString
        Me.Items = New List(Of InvoiceItem)

        For Each R As DataRow In rInvoice.GetChildRows("Items")
            Dim item As New InvoiceItem
            item.ID = R("id")
            item.Item = R("description")
            item.Qty = R("qty")
            item.Description = R("note")
            item.Price = R("amountFiat") / R("qty")

            Me.Items.Add(item)
        Next

        Return True
    End Function

    Public Function Save(CN As SqlConnection, InvoiceType As Integer, TransactionID As Integer) As Boolean
        Dim params As List(Of SqlParameter)
        Dim DT As DataTable

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", Me.ID))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@transactionID", TransactionID))
        params.Add(New SqlParameter("@exchangeFee", Me.ExchangeFee))
        params.Add(New SqlParameter("@networkFee", Me.NetworkFee))
        params.Add(New SqlParameter("@discount", Me.Discount))
        params.Add(New SqlParameter("@shipping", Me.Shipping))
        params.Add(New SqlParameter("@tax", Me.Tax))
        params.Add(New SqlParameter("@memo", Me.Memo))
        params.Add(New SqlParameter("@InvoiceType", InvoiceType))
        If AddressID > 0 Then params.Add(New SqlParameter("@addressID", AddressID))
        params.Add(New SqlParameter("@deleteItems", 1))  'clear all items before saving  items again

        DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
        Me.ID = DT.Rows(0).Item("id")

        For Each item As InvoiceItem In Items
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", item.ID))
            params.Add(New SqlParameter("@invoiceID", Me.ID))
            params.Add(New SqlParameter("@description", item.Item))
            params.Add(New SqlParameter("@qty", item.Qty))
            params.Add(New SqlParameter("@note", item.Description))
            params.Add(New SqlParameter("@amountFiat", item.Price * item.Qty))

            DT = DB.ExecuteDT(CN, "spSaveInvoiceLine", params.ToArray)
            item.ID = DT.Rows(0).Item("id")
        Next

        Return True
    End Function

    Public Async Function SaveAsync(CN As SqlConnection, CustomerID As Integer, InvoiceType As Integer, TransactionID As Integer) As Threading.Tasks.Task(Of Boolean)
        Dim params As List(Of SqlParameter)
        Dim DT As DataTable

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", Me.ID))
        params.Add(New SqlParameter("@customerID", CustomerID))
        params.Add(New SqlParameter("@transactionID", TransactionID))
        params.Add(New SqlParameter("@exchangeFee", Me.ExchangeFee))
        params.Add(New SqlParameter("@networkFee", Me.NetworkFee))
        params.Add(New SqlParameter("@discount", Me.Discount))
        params.Add(New SqlParameter("@shipping", Me.Shipping))
        params.Add(New SqlParameter("@tax", Me.Tax))
        params.Add(New SqlParameter("@memo", Me.Memo))
        params.Add(New SqlParameter("@InvoiceType", InvoiceType))
        If AddressID > 0 Then params.Add(New SqlParameter("@addressID", AddressID))
        params.Add(New SqlParameter("@deleteItems", 1))  'clear all items before saving  items again

        DT = Await DB.ExecuteDTAsync(CN, "spSaveInvoice", params.ToArray).ConfigureAwait(False)
        Me.ID = DT.Rows(0).Item("id")

        For Each item As InvoiceItem In Items
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", item.ID))
            params.Add(New SqlParameter("@invoiceID", Me.ID))
            params.Add(New SqlParameter("@description", item.Item))
            params.Add(New SqlParameter("@qty", item.Qty))
            params.Add(New SqlParameter("@note", item.Description))
            params.Add(New SqlParameter("@amountFiat", item.Price * item.Qty))

            DT = Await DB.ExecuteDTAsync(CN, "spSaveInvoiceLine", params.ToArray).ConfigureAwait(False)
            item.ID = DT.Rows(0).Item("id")
        Next

        Return True
    End Function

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

    Public Function RenderPDF(R As DataRow, WebFolder As String, RenderFile As Boolean) As String

        Dim InvoiceRaw As String
        Dim ItemRaw As String
        Dim html As String = ""

        Dim profileR As DataRow = R.GetParentRow("Profiles")
        Dim profileAddR As DataRow = profileR.GetParentRow("Addresses")
        Dim customerR As DataRow = R.GetParentRow("Customers")


        Me.ExchangeFee = R("exchangeFee")
        Me.NetworkFee = R("networkFee")
        Me.Discount = R("discount")
        Me.Shipping = R("shipping")
        Me.Tax = R("tax")
        Me.Items = New List(Of InvoiceItem)

        For Each rItem As DataRow In R.GetChildRows("Items")
            Dim item As New InvoiceItem
            item.ID = rItem("invoiceId")
            item.Item = rItem("description")
            item.Qty = rItem("qty")
            'item.Description = rItem("note")
            item.Price = rItem("amountFiat")

            Me.Items.Add(item)
        Next



        InvoiceRaw = IO.File.ReadAllText(WebFolder & "\invoicePDFtemplate.html")
        ItemRaw = IO.File.ReadAllText(WebFolder & "\invoicePDFitemtemplate.html")

        Dim billerAddress As String = profileAddR("address1").ToString & " " & profileAddR("address2").ToString &
            "<br/>" & profileAddR("city").ToString & ", " & profileAddR("state").ToString & " " & profileAddR("zip").ToString &
            "<br/>" & profileAddR("country").ToString &
            "<br/>" & profileAddR("emailAddress").ToString


        Dim fields As String = ""
        For itemCount As Integer = 1 To Me.Items.Count
            Dim item As InvoiceItem = Me.Items(itemCount - 1)
            Dim field As String = ItemRaw.Replace("~itemName~", item.Item) _
                .Replace("~itemPrice~", If(item.Price > 0, Math.Floor(item.Price * 100) / 100, "")) _
                .Replace("~itemQty~", If(item.Qty > 0, item.Qty, "1")) _
                .Replace("~itemTotal~", FormatCurrency(item.Price * item.Qty))

            fields &= field
        Next


        html = InvoiceRaw.Replace("~billerName~", profileAddR("company").ToString) _
            .Replace("~billerAddress~", billerAddress) _
            .Replace("~invoiceNum~", R("id").ToString) _
            .Replace("~invoiceDate~", CDate(R("invoiceDate")).ToShortDateString) _
            .Replace("~dueDate~", CDate(R("invoiceDate")).ToShortDateString) _
            .Replace("~paidDate~", CDate(R("invoiceDate")).ToShortDateString) _
            .Replace("~billTo~", customerR("billToHTML").ToString) _
            .Replace("~total~", FormatCurrency(Me.Total)) _
            .Replace("~subtotal~", FormatCurrency(Me.SubTotal)) _
            .Replace("~tax~", FormatCurrency(Me.Tax)) _
            .Replace("~fee~", FormatCurrency(Me.TotalFees)) _
            .Replace("~items~", fields) _
            .Replace("~disclaimer~", "")


        If RenderFile Then
            If IO.Directory.Exists(WebFolder & "\Temp\") = False Then
                IO.Directory.CreateDirectory(WebFolder & "\Temp\")
            End If
            Dim OutputFilename As String = WebFolder & "\Temp\" & Guid.NewGuid.ToString & ".pdf"

            Dim obj As ExpertPdf.HtmlToPdf.PdfConverter = New ExpertPdf.HtmlToPdf.PdfConverter
            obj.AvoidTextBreak = True
            obj.NavigationTimeout = 120
            obj.SavePdfFromHtmlStringToFile(html, OutputFilename)
            'obj.SavePdfFromUrlToFile(GlobalSettings.GeneralSettings.TempPath & filename, GlobalSettings.GeneralSettings.TempPath & pdfFile)
            Return OutputFilename
        Else
            Return html
        End If

    End Function

    Public Shared Async Function LoadData(CN As SqlConnection, CustomerID As Integer, InvoiceID As Integer) As Threading.Tasks.Task(Of DataSet)
        Dim DS As DataSet
        Try
            DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetInvoiceToSync", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@id", InvoiceID)}).ConfigureAwait(False)
        Catch ex As Exception
            Throw New Exception("Error Executing spGetInvoiceToSync " & CustomerID, ex)
        End Try

        If DS.Tables(0).Rows.Count = 0 Then
            Return Nothing
        End If

        DS.Tables(0).TableName = "Order"
        DS.Tables(1).TableName = "Item"
        DS.Tables(2).TableName = "Profile"
        DS.Tables(3).TableName = "Address"
        DS.Tables(4).TableName = "Customer"

        DS.Relations.Add(New DataRelation("Items", DS.Tables("Order").Columns("id"), DS.Tables("Item").Columns("invoiceID")))
        DS.Relations.Add(New DataRelation("Profiles", DS.Tables("Profile").Columns("id"), DS.Tables("Order").Columns("profileID")))
        DS.Relations.Add(New DataRelation("Addresses", DS.Tables("Address").Columns("id"), DS.Tables("Profile").Columns("publicAddressID")))
        DS.Relations.Add(New DataRelation("Customers", DS.Tables("Customer").Columns("id"), DS.Tables("Order").Columns("customerID")))

        Return DS
    End Function


    Public Enum eInvoiceType As Integer
        None = 0
        [Private] = 1
        [Public] = 2
        [Sale] = 3
        [Internal] = 4
    End Enum
End Class
