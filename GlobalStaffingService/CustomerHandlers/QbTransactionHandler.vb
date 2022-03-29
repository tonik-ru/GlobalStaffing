Imports System.Data.SqlClient
Imports System.Security.Cryptography

<WorkingPeriod(60)>
Public Class QbTransactionHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try
            Dim ds As DataSet = Await GlobalStaffing.Invoice.LoadData(CN, CustomerID, 0, GlobalStaffing.InvoiceBase.eApproveStatus.Approved).ConfigureAwait(False)

            If ds Is Nothing OrElse ds.Tables(0).Rows.Count = 0 Then
                Return
            End If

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
                    updateParams.Add(New SqlParameter("@approveStatus", 2))
                End If

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
            Next
        Finally
            SubTask.Exit()
        End Try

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

    Public Function GetWebFolderPath(Optional sandbox As Boolean = False) As String
        SubTask.Enter("GetWebFolderPath")
        Try
            Dim reader = New System.Configuration.AppSettingsReader()
            Return If(sandbox, reader.GetValue("WebFolderPathTest", GetType(String)), reader.GetValue("WebFolderPath", GetType(String)))
        Finally
            SubTask.Exit()
        End Try
    End Function

End Class
