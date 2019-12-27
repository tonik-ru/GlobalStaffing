Imports System.Data.SqlClient
Imports System.Security.Cryptography

<WorkingPeriod(15.0)>
Public Class QbTransactionHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim ds As DataSet = Nothing
            Try
                ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetInvoiceToSync", New SqlParameter() {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            Catch ex As Exception
                Throw New Exception("Error Executing spGetInvoiceToSync " & CustomerID, ex)
            End Try

            If ds.Tables(0).Rows.Count = 0 Then
                Return
            End If

            ds.Tables(0).TableName = "Order"
            ds.Tables(1).TableName = "Item"
            ds.Tables(2).TableName = "Profile"
            ds.Tables(3).TableName = "Address"
            ds.Tables(4).TableName = "Customer"

            ds.Relations.Add(New DataRelation("Items", ds.Tables("Order").Columns("id"), ds.Tables("Item").Columns("invoiceID")))
            ds.Relations.Add(New DataRelation("Profiles", ds.Tables("Profile").Columns("id"), ds.Tables("Order").Columns("profileID")))
            ds.Relations.Add(New DataRelation("Addresses", ds.Tables("Address").Columns("id"), ds.Tables("Profile").Columns("publicAddressID")))
            ds.Relations.Add(New DataRelation("Customers", ds.Tables("Customer").Columns("id"), ds.Tables("Order").Columns("customerID")))

            Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()
            Dim orders = qbOnline.ConvertDsToSyncOrders(ds)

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
            Logger.Log("QbTransactionHandler.CreateServiceFeeTransaction CustomerID: " & CustomerID, ex)
        End Try
    End Function

    Private Async Function ProcessDepositOrders(depositOrders As List(Of Global.QbOnline.DataItems.SyncOrder)) As Task

        Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()
        Dim inv As Global.GlobalStaffing.Invoice = New Global.GlobalStaffing.Invoice()

        For Each syncOrder As Global.QbOnline.DataItems.SyncOrder In depositOrders
            Dim errorMsg As String = String.Empty
            Dim filePath As String = String.Empty
            Dim updateParams As New List(Of SqlParameter)
            updateParams.Add(New SqlParameter("@id", syncOrder.OrderId))
            updateParams.Add(New SqlParameter("@customerID", syncOrder.Customer.CustomerId))
            updateParams.Add(New SqlParameter("@accountingSyncDate", DateTime.Now))

            Try
                Dim qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(syncOrder.Customer.CompanyId, syncOrder.Customer.Token _
                                                                               , syncOrder.Customer.AccountingProxy)

                filePath = inv.RenderPDF(syncOrder.SourceRow, GetWebFolderPath())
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
            Catch ex As Exception
                errorMsg = ex.Message
                If Not Unauthorized(ex.Message) Then
                    updateParams.Add(New SqlParameter("@accountingError", errorMsg))
                End If
            Finally
                If System.IO.File.Exists(filePath) Then
                    System.IO.File.Delete(filePath)
                End If
            End Try

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
        Next

    End Function

    Private Async Function ProcessExpenseOrders(expenseOrders As List(Of Global.QbOnline.DataItems.SyncOrder)) As Task

        Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()
        Dim inv As Global.GlobalStaffing.Invoice = New Global.GlobalStaffing.Invoice()

        For Each syncOrder As Global.QbOnline.DataItems.SyncOrder In expenseOrders
            Dim errorMsg As String = String.Empty
            Dim filePath As String = String.Empty
            Dim updateParams As New List(Of SqlParameter)
            updateParams.Add(New SqlParameter("@id", syncOrder.OrderId))
            updateParams.Add(New SqlParameter("@customerID", syncOrder.Customer.CustomerId))
            updateParams.Add(New SqlParameter("@accountingSyncDate", DateTime.Now))

            Try
                Dim qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(syncOrder.Customer.CompanyId, syncOrder.Customer.Token _
                                                                               , syncOrder.Customer.AccountingProxy)

                filePath = inv.RenderPDF(syncOrder.SourceRow, GetWebFolderPath())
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
            Catch ex As Exception
                errorMsg = ex.Message
                If Not Unauthorized(ex.Message) Then
                    updateParams.Add(New SqlParameter("@accountingError", errorMsg))
                End If
            Finally
                If System.IO.File.Exists(filePath) Then
                    System.IO.File.Delete(filePath)
                End If
            End Try

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
        Next

    End Function

    Private Async Function ProcessDestinationOrders(intermediateTransactions As List(Of Global.QbOnline.DataItems.SyncOrder)) As Task

        Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()

        For Each syncOrder As Global.QbOnline.DataItems.SyncOrder In intermediateTransactions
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
                    If Not Unauthorized(ex.Message) Then
                        updateParams.Add(New SqlParameter("@accountingError", errorMsg))
                    End If
                End Try

            Catch ex As Exception
                errorMsg = ex.Message
                If Not Unauthorized(ex.Message) Then
                    updateParams.Add(New SqlParameter("@accountingError", errorMsg))
                End If
            End Try

            If Not String.IsNullOrEmpty(accountingId) Then
                updateParams.Add(New SqlParameter("@accountingID", accountingId)) ' $"Sale:{saleId},Expence:{expenceId}"))
                updateParams.Add(New SqlParameter("@accountingError", ""))
            End If

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
        Next

    End Function

    Private Function Unauthorized(message As String) As Boolean
        If String.Equals("Unauthorized-401", message, StringComparison.InvariantCulture) Then
            Return True
        Else
            Return False
        End If
    End Function

    Public Async Function UpdateAccountingCustomer(type As Integer, coinCode As Integer, customerId As String) As Task

        Dim updateParams As New List(Of SqlParameter)
        updateParams.Add(New SqlParameter("@id", customerId))

        If type = 1 Then
            updateParams.Add(New SqlParameter("@accountingCustomerIDPrivate", customerId))
        ElseIf type = 2 Then
            updateParams.Add(New SqlParameter("@accountingCustomerIDPublic", customerId))
        End If

        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCoinCode", updateParams.ToArray()).ConfigureAwait(False)
    End Function

    Public Function GetWebFolderPath(Optional sandbox As Boolean = False) As String
        Dim reader = New System.Configuration.AppSettingsReader()
        Return If(sandbox, reader.GetValue("WebFolderPathTest", GetType(String)), reader.GetValue("WebFolderPath", GetType(String)))
    End Function

End Class
