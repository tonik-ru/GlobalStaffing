Imports System.Data.SqlClient
Imports System.Security.Cryptography

<ObsoleteHandler("CommonQbTransactionHandler is calling instead")>
<WorkingPeriod(60)>
Public Class QbTransactionHandler
    Inherits HandlerBase

    Friend Async Function Run2Async(DS As DataSet) As Task
        SubTask.Enter("Run2Async")
        Try
            Await ProcessOutgoingOrders(DS).ConfigureAwait(False)
            Await ProcessIncomingOrders().ConfigureAwait(False)
        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("QbTransactionHandler.RunAsync CustomerID: " & CustomerID, ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try
            Await ProcessOutgoingOrders().ConfigureAwait(False)
            Await ProcessIncomingOrders().ConfigureAwait(False)
        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("QbTransactionHandler.RunAsync CustomerID: " & CustomerID, ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

#Region "Outgoing Transactions"
    Private Async Function ProcessOutgoingOrders(Optional ds As DataSet = Nothing) As Task
        SubTask.Enter("ProcessOutgoingOrders")
        Try
            If ds Is Nothing Then
                ds = Await GlobalStaffing.Invoice.LoadData(CN, CustomerID, 0, GlobalStaffing.InvoiceBase.eApproveStatus.Approved).ConfigureAwait(False)
            End If

            If ds Is Nothing OrElse ds.Tables(0).Rows.Count = 0 Then
                Return
            End If

            Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()
            Dim orders = qbOnline.ConvertDsToSyncOrders(ds, CustomerID)

            Dim expenseOrders = orders.Where(Function(order) order.TransactionType <> 1 AndAlso order.TransactionType <> 100 _
                                     AndAlso Not String.IsNullOrEmpty(order.Customer.AccountingCategory) _
                                     AndAlso Not String.IsNullOrEmpty(order.Customer.AccountingVendor)).ToList()
            If expenseOrders.Any() Then
                Await ProcessExpenseOrders(expenseOrders).ConfigureAwait(False)
            End If

            Dim depositOrders = orders.Where(Function(order) order.TransactionType = 1).ToList()
            If depositOrders.Any() Then
                Await ProcessDepositOrders(depositOrders).ConfigureAwait(False)
            End If

            Dim destinationOrders = orders.Where(Function(order) order.TransactionType = 100).ToList()
            If destinationOrders.Any() Then
                Await ProcessDestinationOrders(destinationOrders).ConfigureAwait(False)
            End If

        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("QbTransactionHandler.CreateServiceFeeTransaction CustomerID: " & CustomerID, ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ProcessDepositOrders(depositOrders As List(Of Global.QbOnline.DataItems.SyncOrder)) As Task
        SubTask.Enter("ProcessDepositOrders")
        Try

            Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()
            Dim inv As Global.GlobalStaffing.Invoice = New Global.GlobalStaffing.Invoice()

            For Each syncOrder As Global.QbOnline.DataItems.SyncOrder In depositOrders
                If Service1.isPaused(CustomerID) Then Return
                Dim errorMsg As String = String.Empty
                Dim filePath As String = String.Empty
                Dim updateParams As New List(Of SqlParameter)
                updateParams.Add(New SqlParameter("@id", syncOrder.OrderId))
                updateParams.Add(New SqlParameter("@customerID", syncOrder.Customer.CustomerId))
                updateParams.Add(New SqlParameter("@accountingSyncDate", DateTime.Now))

                Try
                    Dim qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(syncOrder.Customer.CompanyId, syncOrder.Customer.Token _
                                                                               , syncOrder.Customer.AccountingProxy)

                    filePath = inv.RenderPDF(syncOrder.SourceRow, GetWebFolderPath(), GlobalStaffing.Invoice.eRender.File, True)

                    Dim attachmentId As String = String.Empty
                    Dim qbOrderId As String = syncOrder.AccountingId
                    If (qbOrderId > 0) Then
                        attachmentId = qbOnline.UploadAttachment(qbClient, Global.QbOnline.QbMain.eReferenceType.SalesReceipt, qbOrderId, filePath)
                    Else
                        qbOrderId = qbOnline.InsertSalesReceipt(qbClient, syncOrder)
                        If syncOrder.Customer.AccountingCustomerUpdated Then
                            Await UpdateAccountingCustomer(syncOrder.Customer.Type, syncOrder.coinId, syncOrder.Customer.AccountingCustomer).ConfigureAwait(False)
                        End If
                        attachmentId = qbOnline.UploadAttachment(qbClient, Global.QbOnline.QbMain.eReferenceType.SalesReceipt, qbOrderId, filePath)
                    End If

                    updateParams.Add(New SqlParameter("@accountingID", qbOrderId))
                    If Not String.IsNullOrEmpty(attachmentId) Then updateParams.Add(New SqlParameter("@attachmentID ", attachmentId))
                    updateParams.Add(New SqlParameter("@accountingError", ""))
                    updateParams.Add(New SqlParameter("@approveStatus", 2))
                Catch ex As Exception
                    errorMsg = ex.Message
                    If Not IsSoftError(ex.ToString) Then
                        updateParams.Add(New SqlParameter("@accountingError", errorMsg))
                    End If
                Finally
                    If System.IO.File.Exists(filePath) Then
                        System.IO.File.Delete(filePath)
                    End If
                End Try

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
            Next
        Finally
            SubTask.Exit()
        End Try

    End Function

    Private Async Function ProcessExpenseOrders(expenseOrders As List(Of Global.QbOnline.DataItems.SyncOrder)) As Task
        SubTask.Enter("ProcessExpenseOrders")
        Try

            Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()
            Dim inv As Global.GlobalStaffing.Invoice = New Global.GlobalStaffing.Invoice()

            For Each syncOrder As Global.QbOnline.DataItems.SyncOrder In expenseOrders
                If Service1.isPaused(CustomerID) Then Return
                Dim errorMsg As String = String.Empty
                Dim filePath As String = String.Empty
                Dim updateParams As New List(Of SqlParameter)
                updateParams.Add(New SqlParameter("@id", syncOrder.OrderId))
                updateParams.Add(New SqlParameter("@customerID", syncOrder.Customer.CustomerId))
                updateParams.Add(New SqlParameter("@accountingSyncDate", DateTime.Now))

                Try
                    Dim qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(syncOrder.Customer.CompanyId, syncOrder.Customer.Token _
                                                                               , syncOrder.Customer.AccountingProxy)

                    filePath = inv.RenderPDF(syncOrder.SourceRow, GetWebFolderPath(), GlobalStaffing.Invoice.eRender.File, True)
                    Dim attachmentId As String = String.Empty
                    Dim qbOrderId As String = syncOrder.AccountingId
                    If (qbOrderId > 0) Then
                        attachmentId = qbOnline.UploadAttachment(qbClient, Global.QbOnline.QbMain.eReferenceType.Purchase, qbOrderId, filePath)
                    Else
                        qbOrderId = qbOnline.InsertPurchaseOrder(qbClient, syncOrder)
                        attachmentId = qbOnline.UploadAttachment(qbClient, Global.QbOnline.QbMain.eReferenceType.Purchase, qbOrderId, filePath)
                    End If

                    updateParams.Add(New SqlParameter("@accountingID", qbOrderId))
                    If Not String.IsNullOrEmpty(attachmentId) Then updateParams.Add(New SqlParameter("@attachmentID ", attachmentId))
                    updateParams.Add(New SqlParameter("@accountingError", ""))
                    updateParams.Add(New SqlParameter("@approveStatus", 2))
                Catch ex As Exception
                    errorMsg = ex.Message
                    If Not IsSoftError(ex.ToString) Then
                        updateParams.Add(New SqlParameter("@accountingError", errorMsg))
                    End If
                Finally
                    If System.IO.File.Exists(filePath) Then
                        System.IO.File.Delete(filePath)
                    End If
                End Try

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
            Next
        Finally
            SubTask.Exit()
        End Try

    End Function

    Private Async Function ProcessDestinationOrders(intermediateTransactions As List(Of Global.QbOnline.DataItems.SyncOrder)) As Task
        SubTask.Enter("ProcessDestinationOrders")
        Try

            Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()

            For Each syncOrder As Global.QbOnline.DataItems.SyncOrder In intermediateTransactions
                If Service1.isPaused(CustomerID) Then Return
                Dim errorMsg As String = String.Empty
                Dim accountingId As String = String.Empty
                Dim updateParams As New List(Of SqlParameter)
                updateParams.Add(New SqlParameter("@id", syncOrder.OrderId))
                updateParams.Add(New SqlParameter("@customerID", syncOrder.Customer.CustomerId))
                updateParams.Add(New SqlParameter("@accountingSyncDate", DateTime.Now))

                Try
                    Dim qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(syncOrder.Customer.CompanyId, syncOrder.Customer.Token _
                                                                                , syncOrder.Customer.AccountingProxy)
                    Dim saleId = qbOnline.InsertSalesReceiptDestinationProfile(qbClient, syncOrder)
                    accountingId += saleId
                    Try
                        qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(syncOrder.Customer.CompanyId, syncOrder.Customer.Token _
                                                                                , syncOrder.Customer.AccountingProxy)
                        Dim expenceId = qbOnline.InsertPurchaseOrderDestinationProfile(qbClient, syncOrder)
                        accountingId += $"000{expenceId}"
                    Catch ex As Exception
                        errorMsg = ex.Message
                        If Not IsSoftError(ex.ToString) Then
                            updateParams.Add(New SqlParameter("@accountingError", errorMsg))
                        End If
                    End Try

                Catch ex As Exception
                    errorMsg = ex.Message
                    If Not IsSoftError(ex.ToString) Then
                        updateParams.Add(New SqlParameter("@accountingError", errorMsg))
                    End If
                End Try

                If Not String.IsNullOrEmpty(accountingId) Then
                    updateParams.Add(New SqlParameter("@accountingID", accountingId)) ' $"Sale:{saleId},Expence:{expenceId}"))
                    updateParams.Add(New SqlParameter("@accountingError", ""))
                    updateParams.Add(New SqlParameter("@approveStatus", 2))
                End If

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
            Next
        Finally
            SubTask.Exit()
        End Try

    End Function
#End Region

#Region "Incoming Transactions"
    Private Async Function ProcessIncomingOrders() As Task
        SubTask.Enter("ProcessIncomingOrders")
        Try
            Await ImportInvoices().ConfigureAwait(False)
            'CheckInvoicePayment
        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("QbTransactionHandler.ProcessIncomingOrders CustomerID: " & CustomerID, ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ImportInvoices() As Task
        SubTask.Enter("ImportInvoices")
        Try
            If Service1.isPaused(CustomerID) Then Return

            Try
                If String.IsNullOrEmpty(Customer.AccountingCompanyPrivate) OrElse String.IsNullOrEmpty(Customer.AccountingTokenPrivate) Then Return

                Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()
                Dim qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(Customer.AccountingCompanyPrivate, Customer.AccountingTokenPrivate _
                                                                            , Customer.AccountingProxyPrivate)

                Dim qbInvoices = qbOnline.GetInvoices(qbClient, Nothing, DateTime.Now.AddDays(-4), DateTime.Now)
                For Each invoice As Intuit.Ipp.Data.Invoice In qbInvoices
                    Try
                        If Not String.IsNullOrEmpty(invoice.PrivateNote) AndAlso invoice.PrivateNote.ToLower().Contains("cryptopay option") Then
                            Dim qboInvoiceId As Integer = 0
                            If Not Integer.TryParse(invoice.Id, qboInvoiceId) Then Throw New Exception($"Can't parse Qb InvoiceId: [{invoice.Id}]. CustomerID: [{CustomerID}]")

                            Dim importedOrderDt = Await GetQboOrder(CustomerID, qboInvoiceId).ConfigureAwait(False)
                            If importedOrderDt.Rows.Count > 0 Then
                                ' Check if no errors And Update Note
                                If Not String.IsNullOrEmpty(importedOrderDt.Rows(0).Field(Of String)("accountingError")) Then
                                    If Not IsSoftError(importedOrderDt.Rows(0).Field(Of String)("accountingError")) Then
                                        Throw New Exception($"BBA Invoice: [{importedOrderDt.Rows(0).Field(Of Integer)("id")}] unexpected error. Error [{importedOrderDt.Rows(0).Field(Of String)("accountingError")}]")
                                    Else
                                        Dim sendEmail = invoice.PrivateNote.ToLower().Contains("cryptopay option w/email")
                                        Await UpdateInvoiceAndSendEmail(qbOnline, qbClient, invoice, importedOrderDt.Rows(0).Field(Of String)("emailAddress"), importedOrderDt.Rows(0).Field(Of Integer)("id"),
                                                                        Global.GlobalStaffing.Common.Encrypt(importedOrderDt.Rows(0).Field(Of String)("publicInvoiceID")), sendEmail).ConfigureAwait(False)
                                    End If
                                End If

                                'check if line items were changed
                                If invoice.Balance <> importedOrderDt.Rows(0)("subTotal") Then
                                    Dim inv = GlobalStaffing.restTransactions.LoadInvoices(importedOrderDt.Rows(0)("id"), "", Customer)(0)
                                    inv.items.ForEach(Sub(x) x.status = GlobalStaffing.eStatus.Deleted)
                                    Dim lines = invoice.Line.Where(Function(x) x.DetailType = Intuit.Ipp.Data.LineDetailTypeEnum.SalesItemLineDetail).ToList
                                    If lines.FirstOrDefault(Function(x) x.AnyIntuitObject.Qty <> CInt(x.AnyIntuitObject.Qty)) IsNot Nothing Then
                                        'invoice with decimal qty that can't be detailed
                                        inv.items.Add(New GlobalStaffing.InvoiceV2Item With {
                                                         .price = invoice.Balance,
                                                         .item = $"invoice {invoice.DocNumber}",
                                                         .description = $"invoice {invoice.DocNumber}",
                                                         .qty = 1,
                                                         .status = GlobalStaffing.eStatus.NewAdded
                                                         })
                                    Else
                                        For Each line As Intuit.Ipp.Data.Line In lines
                                            inv.items.Add(New GlobalStaffing.InvoiceV2Item With {
                                                         .price = line.AnyIntuitObject.AnyIntuitObject,
                                                         .item = line.AnyIntuitObject.ItemRef.name,
                                                         .description = line.Description,
                                                         .qty = line.AnyIntuitObject.Qty,
                                                         .status = GlobalStaffing.eStatus.NewAdded
                                                         })
                                        Next
                                    End If

                                    Dim res = Global.GlobalStaffing.restTransactions.SaveInvoice(inv, Nothing)
                                    If res.errors.Any() Then
                                        Throw New Exception($"Can't save invoice. CustomerID: [{CustomerID}] QbInvoiceId: [{invoice.Id}] Errors - [{String.Join(",", res.errors)}]")
                                    End If
                                End If


                                ' Invoice already imported
                                Continue For
                            End If

                            'ValidateAddress
                            Dim countryState = FindCountryState(invoice.BillAddr?.Country, invoice.BillAddr?.CountrySubDivisionCode)
                            If countryState Is Nothing Then
                                Throw New Exception($"Not found Country. InvoiceId: [{invoice.Id}] CustomerID: [{CustomerID}]  Country: [{invoice.BillAddr?.Country}] State: [{invoice.BillAddr?.CountrySubDivisionCode}]")
                            End If

                            qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(Customer.AccountingCompanyPrivate, Customer.AccountingTokenPrivate _
                                                                            , Customer.AccountingProxyPrivate)
                            Dim qbCustomer = qbOnline.GetCustomers(qbClient, invoice.CustomerRef?.Value)
                            If qbCustomer IsNot Nothing AndAlso Not qbCustomer.Any() Then Throw New Exception($"Customer not found in QB. InvoiceId: [{invoice.Id}] CustomerID: [{CustomerID}]")
                            If String.IsNullOrEmpty(qbCustomer(0).PrimaryEmailAddr?.Address) Then Throw New Exception($"QB Email is empty. InvoiceId: [{invoice.Id}] CustomerID: [{CustomerID}]")

                            Dim addressDt = Global.GlobalStaffing.SessionBasket.Addresses(CustomerID)

                            Dim address = Global.GlobalStaffing.SessionBasket.Addresses(CustomerID).AsEnumerable().FirstOrDefault(Function(a) String.Equals(a.Field(Of String)("name"), invoice.CustomerRef?.name) _
                                    AndAlso String.Equals(a.Field(Of String)("address1"), invoice.BillAddr?.Line1) _
                                    AndAlso String.Equals(a.Field(Of String)("address2"), invoice.BillAddr?.Line2) _
                                    AndAlso String.Equals(a.Field(Of String)("country"), countryState.Country) _
                                    AndAlso String.Equals(a.Field(Of String)("city"), invoice.BillAddr?.City) _
                                    AndAlso String.Equals(a.Field(Of String)("state"), countryState.State) _
                                    AndAlso String.Equals(a.Field(Of String)("zip"), invoice.BillAddr?.PostalCode)
                                    )

                            Dim addressId As Integer = 0
                            If address Is Nothing Then
                                Dim dbAddress As DataTable = Await SaveAddress(-1, CustomerID, 1, invoice.CustomerRef?.name, qbCustomer(0).PrimaryPhone?.FreeFormNumber _
                                                    , qbCustomer(0).PrimaryEmailAddr?.Address, invoice.BillAddr?.Line1, invoice.BillAddr?.Line2 _
                                                    , countryState.Country, invoice.BillAddr?.City, countryState.State, invoice.BillAddr?.PostalCode).ConfigureAwait(False)

                                Global.GlobalStaffing.SessionBasket.Addresses(CustomerID) = Nothing
                                addressId = dbAddress.Rows(0).Field(Of Integer)("id")
                            Else
                                addressId = address.Field(Of Integer)("id")
                            End If

                            ' need to check (expirationDate) 
                            ' need to check (status) 
                            Dim invoiceItems As List(Of GlobalStaffing.InvoiceV2Item) = New List(Of GlobalStaffing.InvoiceV2Item)
                            For Each line As Intuit.Ipp.Data.Line In invoice.Line
                                If line.DetailType = Intuit.Ipp.Data.LineDetailTypeEnum.SalesItemLineDetail Then
                                    invoiceItems.Add(New GlobalStaffing.InvoiceV2Item With {
                                                     .price = line.AnyIntuitObject.AnyIntuitObject,
                                                     .item = line.AnyIntuitObject.ItemRef.name,
                                                     .description = line.Description,
                                                     .qty = line.AnyIntuitObject.Qty,
                                                     .status = GlobalStaffing.eStatus.NewAdded
                                                     })
                                End If
                            Next

                            Dim invoiceV2 As Global.GlobalStaffing.InvoiceV2 = New GlobalStaffing.InvoiceV2() With {.id = -1,
                                                                        .toAccountID = Customer.AccountingInvoiceToAccountID,
                                                                        .invoiceDate = invoice.TxnDate,
                                                                        .expirationDate = If(invoice.DueDate < Now, DateTime.Now.AddDays(7), invoice.DueDate.AddDays(7)), ' Setting?
                                                                        .dueDate = invoice.DueDate,
                                                                        .status = GlobalStaffing.eStatus.NewAdded,
                                                                        .addressID = addressId,
                                                                        .toCustomerID = CustomerID,
                                                                        .accountingID = invoice.Id,
                                                                        .accountingSyncDate = DateTime.Now,
                                                                        .accountingDocId = invoice.DocNumber,
                                                                        .items = invoiceItems
                                                                        }

                            Dim invoiceRes = Global.GlobalStaffing.restTransactions.SaveInvoice(invoiceV2, Nothing)
                            If Not invoiceRes.errors.Any() Then
                                Dim sendEmail = invoice.PrivateNote.ToLower().Contains("cryptopay option w/email")
                                Await UpdateInvoiceAndSendEmail(qbOnline, qbClient, invoice, qbCustomer(0).PrimaryEmailAddr?.Address, invoiceRes.invoice.id, invoiceRes.invoice.publicURL, sendEmail).ConfigureAwait(False)
                            Else
                                Throw New Exception($"Can't save invoice. CustomerID: [{CustomerID}] QbInvoiceId: [{invoice.Id}] Errors - [{String.Join(",", invoiceRes.errors)}]")
                            End If
                        End If
                    Catch ex As Exception
                        If Not IsSoftError(ex.ToString) Then
                            If Not isDisposed Then
                                Logger.Log($"QbTransactionHandler.ImportInvoices CustomerID: {CustomerID} QboInvoiceId: {invoice.Id}", ex) 'Do we need this error?
                            End If
                            Throw
                        End If
                    End Try
                Next
            Catch ex As Exception
                If Not IsSoftError(ex.ToString) Then
                    If Not isDisposed Then
                        Logger.Log($"QbTransactionHandler.ImportInvoices CustomerID: {CustomerID} Unexpected exception. Error - [{ex.Message}]", ex)
                    End If
                    Throw New Exception($"QbTransactionHandler.ImportInvoices CustomerID: {CustomerID} Unexpected exception. Error - [{ex.Message}]", ex)
                End If
            End Try
        Finally
            SubTask.Exit()
        End Try

    End Function

    Private Async Function UpdateInvoiceAndSendEmail(qbOnline As Global.QbOnline.QbMain, qbClient As QbOnline.Client.Impl.QBOnlineClient, invoice As Intuit.Ipp.Data.Invoice,
                                                    qbEmailAddress As String, bbaInvoiceID As Integer, bbaInvoicePublicUrl As String, sendEmail As Boolean) As Task
        SubTask.Enter("UpdateInvoiceAndSendEmail")
        Try
            Dim errorMsg As String = String.Empty
            Dim updateParams = New List(Of SqlParameter)
            updateParams.Add(New SqlParameter("@id", bbaInvoiceID))
            updateParams.Add(New SqlParameter("@customerID", CustomerID))

            Dim customerMemo As String = ""
            If String.IsNullOrEmpty(invoice.CustomerMemo?.Value) = False Then
                customerMemo = invoice.CustomerMemo?.Value & vbCrLf & vbCrLf
            End If
            customerMemo &= $"PAY WITH CRYPTO {vbCrLf}https://{Customer.themeURL}/invoice?url={bbaInvoicePublicUrl}"

            Dim privateNote As String = If(String.IsNullOrEmpty(invoice.PrivateNote),
                 $"Synced date {DateTime.Now:MM/dd/yyyy HH:mm}",
                 $"{invoice.PrivateNote}{vbCrLf}Synced date {DateTime.Now:MM/dd/yyyy HH:mm}")
            Try
                qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(Customer.AccountingCompanyPrivate, Customer.AccountingTokenPrivate, Customer.AccountingProxyPrivate)
                qbOnline.UpdateInvoiceNote(qbClient, invoice.DocNumber, Left(customerMemo, 1000), privateNote)

                If sendEmail Then
                    Dim attachmentFilePath As String = ""
                    Dim ds = Await Global.GlobalStaffing.Invoice.LoadData(CN, CustomerID, bbaInvoiceID, GlobalStaffing.InvoiceBase.eApproveStatus.None).ConfigureAwait(False)
                    If ds IsNot Nothing Then
                        Dim inv As New Global.GlobalStaffing.Invoice
                        attachmentFilePath = inv.RenderPDF(ds.Tables(0).Rows(0), GetWebFolderPath(), GlobalStaffing.Invoice.eRender.File, True)
                    End If

                    Dim theme = Global.GlobalStaffing.SessionBasket.CurrentTheme(Customer.themeURL)
                    Dim attachments As String() = {attachmentFilePath}
                    theme.SendEmail(qbEmailAddress, "Invoice Due", $"<p>Please issue a payment using URL below<br><a href='https://{Customer.themeURL}/invoice?url={bbaInvoicePublicUrl}'>{Customer.themeURL}/invoice?url={bbaInvoicePublicUrl}</a></p><p>Invoice details attached</p>Thank you for your business", "", attachments)
                End If
                updateParams.Add(New SqlParameter("@accountingError", ""))

            Catch ex As Exception
                errorMsg = ex.Message
                updateParams.Add(New SqlParameter("@accountingError", ex.Message))
            End Try

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function


    Private Function FindCountryState(country As String, state As String) As CountryState
        SubTask.Enter("FindCountryState")
        Try
            Dim countryState = New CountryState
            Dim countryDr As DataRow = GlobalStaffing.SessionBasket.Countries.Tables(0).Select($"countryCode='{country}'").FirstOrDefault()
            If countryDr Is Nothing Then
                countryDr = GlobalStaffing.SessionBasket.Countries.Tables(0).Select($"countryName='{country}'").FirstOrDefault()
                If countryDr Is Nothing Then
                    countryDr = GlobalStaffing.SessionBasket.Countries.Tables(0).Select($"countryCode3='{country}'").FirstOrDefault()
                    If countryDr Is Nothing Then Return Nothing
                End If
            End If

            countryState.Country = countryDr("countryCode")

            Dim stateDr As DataRow = countryDr.GetChildRows("States").Where(Function(Row) String.Equals(Row("Country"), countryState.Country, StringComparison.OrdinalIgnoreCase) AndAlso String.Equals(Row("State"), state, StringComparison.OrdinalIgnoreCase)).FirstOrDefault()
            If stateDr Is Nothing Then
                stateDr = countryDr.GetChildRows("States").Where(Function(Row) String.Equals(Row("Country"), countryState.Country, StringComparison.OrdinalIgnoreCase) AndAlso String.Equals(Row("Abbr"), state, StringComparison.OrdinalIgnoreCase)).FirstOrDefault()
                If stateDr Is Nothing Then Return Nothing
            End If

            countryState.State = stateDr("Abbr")

            Return countryState
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function GetAddresses(customerId As Integer) As Task(Of DataTable)
        SubTask.Enter("GetAddresses")
        Try

            Dim sqlParams As New List(Of SqlParameter)
            sqlParams.Add(New SqlParameter("@customerID", customerId))

            Return Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetAddresses", sqlParams.ToArray()).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function SaveAddress(id As Integer, customerId As Integer, type As Integer, Optional name As String = Nothing, Optional phone As String = Nothing,
                                       Optional emailAddress As String = Nothing, Optional address1 As String = Nothing, Optional address2 As String = Nothing,
                                       Optional country As String = Nothing, Optional city As String = Nothing, Optional state As String = Nothing,
                                       Optional zip As String = Nothing) As Task(Of DataTable)
        SubTask.Enter("SaveAddress")
        Try

            Dim sqlParams As New List(Of SqlParameter)
            sqlParams.Add(New SqlParameter("@id", id))
            sqlParams.Add(New SqlParameter("@customerID", customerId))
            sqlParams.Add(New SqlParameter("@type", type))

            If name <> Nothing Then sqlParams.Add(New SqlClient.SqlParameter("@name", name))
            If phone <> Nothing Then sqlParams.Add(New SqlClient.SqlParameter("@phone", phone))
            If emailAddress <> Nothing Then sqlParams.Add(New SqlClient.SqlParameter("@emailAddress", emailAddress))
            If address1 <> Nothing Then sqlParams.Add(New SqlClient.SqlParameter("@address1", address1))
            If address2 <> Nothing Then sqlParams.Add(New SqlClient.SqlParameter("@address2", address2))
            If country <> Nothing Then sqlParams.Add(New SqlClient.SqlParameter("@country", country))
            If city <> Nothing Then sqlParams.Add(New SqlClient.SqlParameter("@city", city))
            If state <> Nothing Then sqlParams.Add(New SqlClient.SqlParameter("@state", state))
            If zip <> Nothing Then sqlParams.Add(New SqlClient.SqlParameter("@zip", zip))

            Return Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveAddress", sqlParams.ToArray()).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

#End Region

    Private Function IsSoftError(message As String) As Boolean
        If Unauthorized(message) OrElse CommunicationError(message) OrElse StaleError(message) OrElse message.ToLower.Contains("the operation has timed out") Then
            Return True
        Else
            Return False
        End If
    End Function
    Private Function Unauthorized(message As String) As Boolean
        SubTask.Enter("Unauthorized")
        Try
            If String.Equals("Unauthorized-401", message, StringComparison.InvariantCulture) Then
                Return True
            Else
                Return False
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Function StaleError(message As String) As Boolean
        SubTask.Enter("StaleError")
        Try
            If message.ToLower.Contains("stale object error") Then
                Return True
            Else
                Return False
            End If
        Finally
            SubTask.Exit()
        End Try

    End Function
    Private Function CommunicationError(message As String) As Boolean
        SubTask.Enter("CommunicationError")
        Try
            If message.ToLower.Contains("the remote server returned an error: (502) bad gateway.") OrElse
               message.ToLower.Contains("there was an error while communicating with the ids server") OrElse
               message.ToLower.Contains("endpoint was not found") OrElse
               message.ToLower.Contains("few minutes and try again") OrElse
               message.ToLower.Contains("badgateway") Then
                Return True
            Else
                Return False
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Async Function GetQboOrder(customerId As Integer, qboOrderId As Integer) As Task(Of DataTable)
        SubTask.Enter("GetQboOrder")
        Try
            Dim sqlParams As New List(Of SqlParameter)
            sqlParams.Add(New SqlParameter("@customerID", customerId))
            sqlParams.Add(New SqlParameter("@qboOrderID", qboOrderId))

            Return Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetQboOrder", sqlParams.ToArray()).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Async Function UpdateAccountingCustomer(type As Integer, coinCode As Integer, customerId As String) As Task
        SubTask.Enter("UpdateAccountingCustomer")
        Try

            Dim updateParams As New List(Of SqlParameter)
            updateParams.Add(New SqlParameter("@id", customerId))

            If type = 1 Then
                updateParams.Add(New SqlParameter("@accountingCustomerIDPrivate", customerId))
            ElseIf type = 2 Then
                updateParams.Add(New SqlParameter("@accountingCustomerIDPublic", customerId))
            End If

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCoinCode", updateParams.ToArray()).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Function GetWebFolderPath() As String
        SubTask.Enter("GetWebFolderPath")
        Try
            Dim reader = New System.Configuration.AppSettingsReader()
            Return reader.GetValue("websitePath", GetType(String))
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Class CountryState
        Public Country As String
        Public State As String
    End Class
End Class
