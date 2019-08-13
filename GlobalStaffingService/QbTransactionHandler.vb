Imports System.Data.SqlClient
Imports System.Security.Cryptography

<WorkingPeriod(15.0)>
Public Class QbTransactionHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try

            Dim ds As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetInvoiceToSync", New SqlParameter() {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            If ds.Tables(0).Rows.Count = 0 Then
                Return
            End If

            ds.Relations.Add(New DataRelation("Items", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("invoiceID")))

            Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()
            Dim orders = qbOnline.ConvertDsToSyncOrders(ds)

            Dim expenseOrders = orders.Where(Function(order) order.TransactionType <> 1 AndAlso order.TransactionType <> 100 _
                                         AndAlso Not String.IsNullOrEmpty(order.Customer.AccountingCategory) _
                                         AndAlso Not String.IsNullOrEmpty(order.Customer.AccountingVendor)).ToList()
            If expenseOrders.Any() Then
                Await ProcessExpenseOrders(expenseOrders).ConfigureAwait(False)
            End If

            Dim depositOrders = orders.Where(Function(order) order.TransactionType = 1 _
                                         AndAlso Not String.IsNullOrEmpty(order.Customer.AccountingCategory) _
                                         AndAlso Not String.IsNullOrEmpty(order.Customer.AccountingVendor)).ToList()
            If depositOrders.Any() Then
                Await ProcessDepositOrders(depositOrders).ConfigureAwait(False)
            End If

            Dim destinationOrders = orders.Where(Function(order) order.TransactionType = 100).ToList()
            If depositOrders.Any() Then
                Await ProcessDestinationOrders(destinationOrders).ConfigureAwait(False)
            End If

        Catch ex As Exception
            Logger.Log("QbTransactionHandler.CreateServiceFeeTransaction", ex)
        End Try
    End Function

    Private Async Function ProcessDepositOrders(depositOrders As List(Of Global.QbOnline.DataItems.SyncOrder)) As Task

        Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()

        For Each syncOrder As Global.QbOnline.DataItems.SyncOrder In depositOrders
            Dim errorMsg As String = String.Empty
            Dim updateParams As New List(Of SqlParameter)
            updateParams.Add(New SqlParameter("@id", syncOrder.OrderId))
            updateParams.Add(New SqlParameter("@customerID", syncOrder.Customer.CustomerId))
            updateParams.Add(New SqlParameter("@accountingSyncDate", DateTime.Now))

            Try
                Dim qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(syncOrder.Customer.CompanyId, syncOrder.Customer.Token _
                                                                               , GetCompanyType(syncOrder.Customer.Type), syncOrder.Customer.AccountingProxy)
                Dim id = qbOnline.InsertSalesReceipt(qbClient, syncOrder)

                If syncOrder.Customer.AccountingCustomerUpdated Then
                    Await UpdateAccountingCustomer(syncOrder.Customer.Type, syncOrder.coinId, syncOrder.Customer.AccountingCustomer).ConfigureAwait(False)
                End If

                updateParams.Add(New SqlParameter("@accountingID ", id))
            Catch ex As Exception
                errorMsg = ex.Message
                If Not Unauthorized(ex.Message) Then
                    updateParams.Add(New SqlParameter("@accountingError", errorMsg))
                End If
            End Try

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
        Next

    End Function

    Private Async Function ProcessExpenseOrders(expenseOrders As List(Of Global.QbOnline.DataItems.SyncOrder)) As Task

        Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()

        For Each syncOrder As Global.QbOnline.DataItems.SyncOrder In expenseOrders
            Dim errorMsg As String = String.Empty
            Dim updateParams As New List(Of SqlParameter)
            updateParams.Add(New SqlParameter("@id", syncOrder.OrderId))
            updateParams.Add(New SqlParameter("@customerID", syncOrder.Customer.CustomerId))
            updateParams.Add(New SqlParameter("@accountingSyncDate", DateTime.Now))

            Try
                Dim qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(syncOrder.Customer.CompanyId, syncOrder.Customer.Token _
                                                                               , GetCompanyType(syncOrder.Customer.Type), syncOrder.Customer.AccountingProxy)
                Dim id = qbOnline.InsertPurchaseOrder(qbClient, syncOrder)

                updateParams.Add(New SqlParameter("@accountingID ", id))
            Catch ex As Exception
                errorMsg = ex.Message
                If Not Unauthorized(ex.Message) Then
                    updateParams.Add(New SqlParameter("@accountingError", errorMsg))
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
                                                                                , GetCompanyType(syncOrder.TransactionType), syncOrder.Customer.AccountingProxy)
                Dim saleId = qbOnline.InsertSalesReceiptDestinationProfile(qbClient, syncOrder)
                accountingId += saleId
                Try
                    qbClient = Global.GlobalStaffing.SessionBasket.GetQBclient(syncOrder.Customer.CompanyId, syncOrder.Customer.Token _
                                                                                , GetCompanyType(syncOrder.TransactionType), syncOrder.Customer.AccountingProxy)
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
                updateParams.Add(New SqlParameter("@accountingID ", accountingId)) ' $"Sale:{saleId},Expence:{expenceId}"))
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

    Public Shared Function GetCompanyType(type As Integer) As Global.QbOnline.QbMain.eCompanyType

        Select Case type
            Case 1
                Return Global.QbOnline.QbMain.eCompanyType.Private
            Case 2
                Return Global.QbOnline.QbMain.eCompanyType.Public
            Case 100
                Return Global.QbOnline.QbMain.eCompanyType.Destination
            Case Else
                Return Global.QbOnline.QbMain.eCompanyType.Unknown
        End Select
    End Function

End Class
