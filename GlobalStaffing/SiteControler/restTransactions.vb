Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class restTransactions
    Public Shared Function GetInvoices(Request As HttpRequestMessage, req As GetInvoicesInput) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim id As Integer = req.id '  Val(ReqParams("id"))
        Dim details As Boolean = req.details ' Val(ReqParams("details"))
        Dim publicInvoiceID As String = ""

        'If ReqParams("publicID") <> "" Then
        '    publicInvoiceID = Common.Decrypt(ReqParams("publicID"))
        'End If
        If req.publicID <> "" Then
            publicInvoiceID = Common.Decrypt(req.publicID)
            If publicInvoiceID = "" Then
                Throw New gsException("Data corruption")
            End If
        End If

        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim output As New GetInvoicesResult
        Dim invoices As New List(Of InvoiceV2)

        If ActiveCustomer Is Nothing AndAlso publicInvoiceID = "" Then
            Throw New gsException("Data missing")
        End If

        If id = -1 Then
            invoices.Add(New InvoiceV2(True))
        Else
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            If ActiveCustomer IsNot Nothing Then params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            If id > 0 Then params.Add(New SqlParameter("@id", id))
            If publicInvoiceID <> "" Then params.Add(New SqlParameter("@publicID", publicInvoiceID))

            Dim DS As DataSet = DB.ExecuteDS(CN, "spGetInvoiceForPayment", params.ToArray)
            DS.Tables(0).TableName = "Invoice"
            DS.Tables(1).TableName = "Item"
            DS.Tables(2).TableName = "Method"
            DS.Tables(3).TableName = "Payment"
            DS.Tables(4).TableName = "Customer"
            DS.Relations.Add(New DataRelation("Items", DS.Tables("Invoice").Columns("id"), DS.Tables("Item").Columns("invoiceID")))
            DS.Relations.Add(New DataRelation("Methods", DS.Tables("Invoice").Columns("id"), DS.Tables("Method").Columns("invoiceID")))
            DS.Relations.Add(New DataRelation("Payments", DS.Tables("Invoice").Columns("id"), DS.Tables("Payment").Columns("externalPrivateInvoiceID")))
            DS.Relations.Add(New DataRelation("Customer", DS.Tables("Customer").Columns("id"), DS.Tables("Invoice").Columns("customerID")))

            For Each R As DataRow In DS.Tables("Invoice").Rows
                Dim x As New InvoiceV2(R, ActiveCustomer, (id > 0 OrElse publicInvoiceID <> ""))
                x.publicInvoiceID = "" 'don't send it to the client
                If x.paymentMethods IsNot Nothing Then

                    x.paymentMethods.ForEach(Sub(z)
                                                 z.secretKeyID = "" 'don't send it to the client
                                             End Sub)

                    If ActiveCustomer IsNot Nothing Then
                        x.paymentMethods.AddRange(ActiveCustomer.AllCoins.Where(Function(z)
                                                                                    Return x.paymentMethods.Exists(Function(y) y.coinCode = z.Value.CoinCode AndAlso y.network = z.Value.Network) = False AndAlso z.Value.isBBNetwork = False AndAlso z.Value.isTronBlockchain = False
                                                                                End Function).Select(Function(z)
                                                                                                         Return New InvoicePaymentMethod With {.coinCode = z.Value.CoinCode, .network = z.Value.Network, .id = 0, .status = eStatus.Invalid}
                                                                                                     End Function).ToList)
                    End If
                End If
                invoices.Add(x)
            Next
        End If

        If details Then
            output.accounts = ActiveCustomer.Accounts.Where(Function(x) x.IsDepositAllowed).Select(Function(x) New Account.AccountView1(x, ActiveCustomer)).ToList
            output.recipient = SessionBasket.Addresses.Select("type=1").Select(Function(X) New Address.AddressView1(X)).ToList
        End If
        output.invoices = invoices

        'Dim js As New Script.Serialization.JavaScriptSerializer()
        'js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    'Public Shared Function GetInvoiceV2(Request As HttpRequestMessage, req As GetInvoicesInput) As HttpResponseMessage
    '    If req Is Nothing Then Throw New ApplicationException("Input is null")

    '    Dim res = New GetInvoicesResult With {.invoices = New List(Of InvoiceV2)()}
    '    res.invoices = New List(Of InvoiceV2)()
    '    Dim inv = New InvoiceV2()
    '    inv.addressID = 2323
    '    inv.memo = $"{req.id}-{req.details}-{req.publicInvoiceId}"

    '    res.invoices.Add(inv)

    '    Dim r1 = Request.CreateResponse(Net.HttpStatusCode.OK, res)
    '    Return r1
    'End Function

    Public Shared Function SaveInvoice(Request As HttpRequestMessage, Invoice As InvoiceV2) As HttpResponseMessage
        'Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim params As New List(Of SqlParameter)
        Dim errors As New List(Of DataItem)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If Invoice.status = eStatus.NewAdded Then
            Invoice.id = -1
        End If

        If Invoice.status <> eStatus.Existing Then
            If Invoice.items Is Nothing OrElse Invoice.items.Count = 0 Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Items missing"})
            Else
                Dim badItems = Invoice.items.Where(Function(x) x.qty = 0 Or x.item.Trim = "")
                If badItems.Count > 0 Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = badItems.Count & " item(s) are not valid"})
                ElseIf Invoice.items.Sum(Function(x) x.price * x.qty) = 0 Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = "Invoice Total must be greater than 0"})
                End If
            End If
            If Invoice.paymentMethods Is Nothing OrElse Invoice.paymentMethods.Where(Function(x) x.status <> eStatus.Invalid).Count = 0 Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Payment Method missing"})
            End If
            If Invoice.expirationDate < Today Then
                errors.Add(New DataItem With {.ID = "expirationDate", .Value = "Invalid Expiration Date"})
            End If
            If Invoice.toAccountID <= 0 Then
                errors.Add(New DataItem With {.ID = "toAccountID", .Value = "Destination Account is required"})
            End If
            If Invoice.addressID <= 0 Then
                errors.Add(New DataItem With {.ID = "addressID", .Value = "Recipient is required"})
            End If
            If Invoice.dueDate < #1/1/2000# Then
                errors.Add(New DataItem With {.ID = "dueDate", .Value = "Due Date is required"})
            End If
            If Invoice.invoiceDate < #1/1/2000# Then
                errors.Add(New DataItem With {.ID = "invoiceDate", .Value = "Invoice Date is required"})
            End If
            If Invoice.publicURL = "" Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "data corruption"})
            End If
        End If

        If errors.Count = 0 Then
            If Invoice.status = eStatus.Deleted Then
                params.Add(New SqlParameter("@id", Invoice.id))
                params.Add(New SqlParameter("@customerID", -1))
                Dim DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
            ElseIf Invoice.status <> eStatus.Invalid AndAlso Invoice.status <> eStatus.Existing Then
                params.Add(New SqlParameter("@id", Invoice.id))
                params.Add(New SqlParameter("@exchangeFee", Invoice.exchangeFee))
                params.Add(New SqlParameter("@networkFee", Invoice.networkFee))
                params.Add(New SqlParameter("@discount", Invoice.discount))
                params.Add(New SqlParameter("@shipping", Invoice.shipping))
                params.Add(New SqlParameter("@tax", Invoice.tax))
                params.Add(New SqlParameter("@memo", Invoice.memo))
                params.Add(New SqlParameter("@InvoiceType", 1))
                params.Add(New SqlParameter("@dueDate", Invoice.dueDate))
                params.Add(New SqlParameter("@invoiceDate", Invoice.invoiceDate))
                params.Add(New SqlParameter("@expirationDate", Invoice.expirationDate))
                params.Add(New SqlParameter("@toAccountID", Invoice.toAccountID))
                params.Add(New SqlParameter("@customerID", Invoice.toCustomerID))
                If Invoice.status = eStatus.NewAdded Then
                    Invoice.publicInvoiceID = Common.Decrypt(Invoice.publicURL)
                End If
                If Invoice.publicInvoiceID <> "" Then params.Add(New SqlParameter("@publicInvoiceID", Invoice.publicInvoiceID))
                params.Add(New SqlParameter("@addressID", Invoice.addressID))

                If Invoice.fromCustomerID > 0 Then params.Add(New SqlParameter("@fromCustomerID", Invoice.fromCustomerID))

                Dim DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
                Invoice.id = DT.Rows(0).Item("id")
                Invoice.status = eStatus.Existing
            End If

            If Invoice.status <> eStatus.Deleted AndAlso Invoice.items IsNot Nothing AndAlso Invoice.items.Count > 0 Then
                For Each item As InvoiceV2Item In Invoice.items.ToArray
                    If item.status = eStatus.NewAdded Then
                        item.id = -1
                    End If

                    If item.status = eStatus.Deleted Then
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", item.id))
                        params.Add(New SqlParameter("@invoiceID", -1))
                        DB.ExecuteDT(CN, "spSaveInvoiceLine", params.ToArray)

                        Invoice.items.Remove(item)
                    ElseIf item.status <> eStatus.Invalid AndAlso item.status <> eStatus.Existing Then
                        item.price = siteCommon.ConvertStringToNumber(Web.HttpContext.Current.Request, item.price, True)
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", item.id))
                        params.Add(New SqlParameter("@invoiceID", Invoice.id))
                        params.Add(New SqlParameter("@description", item.item))
                        params.Add(New SqlParameter("@qty", item.qty))
                        params.Add(New SqlParameter("@note", Common.ConvertString(item.description)))
                        params.Add(New SqlParameter("@amountFiat", Val(item.price) * item.qty))

                        Dim DT = DB.ExecuteDT(CN, "spSaveInvoiceLine", params.ToArray)
                        item.id = DT.Rows(0).Item("id")
                        item.status = eStatus.Existing
                    End If
                Next
            End If

            If Invoice.status <> eStatus.Deleted AndAlso Invoice.paymentMethods IsNot Nothing AndAlso Invoice.paymentMethods.Count > 0 Then
                For Each item As InvoicePaymentMethod In Invoice.paymentMethods.ToArray
                    If item.status = eStatus.NewAdded Then
                        item.id = -1
                    End If

                    If item.status = eStatus.Deleted Then
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", item.id))
                        params.Add(New SqlParameter("@invoiceID", -1))
                        DB.ExecuteDT(CN, "spSaveInvoicePaymentMethod", params.ToArray)
                        Invoice.paymentMethods.Remove(item)
                    ElseIf item.status <> eStatus.Invalid AndAlso item.status <> eStatus.Existing Then
                        params = New List(Of SqlParameter)

                        If item.status = eStatus.NewAdded AndAlso item.secretKeyID = "" Then
                            Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.CoinCode.ToLower = item.coinCode.ToLower AndAlso ((String.IsNullOrEmpty(item.network) AndAlso x.Value.Network = "ETH") OrElse x.Value.Network = item.network)).Value
                            Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult

                            item.walletAddress = newWallet.Address
                            item.secretKeyID = newWallet.EncodedKey

                            params.Add(New SqlParameter("@walletAddress", item.walletAddress))
                            params.Add(New SqlParameter("@secretKeyID", item.secretKeyID))

                            item.secretKeyID = "" 'dont send it back to the client
                        End If

                        params.Add(New SqlParameter("@id", item.id))
                        params.Add(New SqlParameter("@invoiceID", Invoice.id))
                        params.Add(New SqlParameter("@coinCode", item.coinCode))
                        params.Add(New SqlParameter("@network", item.network))

                        Dim DT = DB.ExecuteDT(CN, "spSaveInvoicePaymentMethod", params.ToArray)
                        item.id = DT.Rows(0).Item("id")
                        item.status = eStatus.Existing
                    End If
                Next
            End If
        End If

        Dim output As New SaveInvoiceResult
        output.errors = errors
        output.invoice = If(Invoice.status <> eStatus.Deleted, Invoice, Nothing)
        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
End Class
