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

            Dim t1 As Task = Nothing
            Dim t2 As Task = Nothing

            If orders.Any() Then

                Dim expenseOrders = orders.Where(Function(order) order.TransactionType <> 1 _
                    AndAlso Not String.IsNullOrEmpty(order.Customer.AccountingCategory) _
                    AndAlso Not String.IsNullOrEmpty(order.Customer.AccountingVendor)).ToList()
                If expenseOrders.Any() Then
                    t1 = ProcessExpenseOrders(expenseOrders)
                End If

                Dim depositOrders = orders.Where(Function(order) order.TransactionType = 1 _
                    AndAlso Not String.IsNullOrEmpty(order.Customer.AccountingCategory) _
                    AndAlso Not String.IsNullOrEmpty(order.Customer.AccountingVendor)).ToList()
                If depositOrders.Any() Then
                    t2 = ProcessDepositOrders(depositOrders)
                End If

            End If

            If t1 Is Nothing Then
                t1 = Task.Delay(10)
            End If

            If t2 Is Nothing Then
                t2 = Task.Delay(10)
            End If

            Await Task.WhenAll(New Task() {t1, t2}).ConfigureAwait(False)

        Catch ex As Exception
            Logger.Log("QbTransactionHandler.CreateServiceFeeTransaction", ex)
        End Try
    End Function

    Private Async Function ProcessDepositOrders(depositOrders As List(Of Global.QbOnline.DataItems.SyncOrder)) As Task

        Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()

        Dim currentToken = String.Empty
        If depositOrders.First.Customer.TokenExpireDate < DateTime.Now Then
            currentToken = qbOnline.GetCurrentToken(depositOrders.First.Customer.Token, depositOrders.First.Customer.Token)
        Else
            currentToken = depositOrders.First.Customer.Token
        End If

        If (TokenUpdated(depositOrders.First.Customer.Token, currentToken)) Then
            Await UpdateQbToken(currentToken, depositOrders.First.Customer.CompanyId).ConfigureAwait(False)
        End If

        For Each syncOrder As Global.QbOnline.DataItems.SyncOrder In depositOrders
            Dim errorMsg As String = String.Empty
            Dim updateParams As New List(Of SqlParameter)
            updateParams.Add(New SqlParameter("@id", syncOrder.OrderId))
            updateParams.Add(New SqlParameter("@customerID", syncOrder.Customer.CustomerId))
            updateParams.Add(New SqlParameter("@accountingSyncDate", DateTime.Now))

            Try
                Dim qbCurrentToken = String.Empty
                Dim id = qbOnline.InsertSalesReceipt(currentToken, syncOrder.Customer.CompanyId, syncOrder, qbCurrentToken)
                If TokenUpdated(currentToken, qbCurrentToken) Then
                    currentToken = qbCurrentToken
                End If

                If syncOrder.Customer.AccountingCustomerUpdated Then
                    Await UpdateAccountingCustomer(syncOrder.Customer.Type, syncOrder.coinId, syncOrder.Customer.AccountingCustomer).ConfigureAwait(False)
                End If

                updateParams.Add(New SqlParameter("@accountingID ", id))
            Catch ex As Exception
                errorMsg = ex.Message
                updateParams.Add(New SqlParameter("@accountingError", errorMsg))
            End Try

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
        Next

        If (TokenUpdated(depositOrders.First.Customer.Token, currentToken)) Then
            Await UpdateQbToken(currentToken, depositOrders.First.Customer.CompanyId).ConfigureAwait(False)
        End If

    End Function

    Private Async Function ProcessExpenseOrders(expenseOrders As List(Of Global.QbOnline.DataItems.SyncOrder)) As Task

        Dim qbOnline As Global.QbOnline.QbMain = New Global.QbOnline.QbMain()

        Dim currentToken = String.Empty
        If expenseOrders.First.Customer.TokenExpireDate < DateTime.Now Then
            currentToken = qbOnline.GetCurrentToken(expenseOrders.First.Customer.Token, expenseOrders.First.Customer.Token)
        Else
            currentToken = expenseOrders.First.Customer.Token
        End If

        If (TokenUpdated(expenseOrders.First.Customer.Token, currentToken)) Then
            Await UpdateQbToken(currentToken, expenseOrders.First.Customer.CompanyId).ConfigureAwait(False)
        End If

        For Each syncOrder As Global.QbOnline.DataItems.SyncOrder In expenseOrders
            Dim errorMsg As String = String.Empty
            Dim updateParams As New List(Of SqlParameter)
            updateParams.Add(New SqlParameter("@id", syncOrder.OrderId))
            updateParams.Add(New SqlParameter("@customerID", syncOrder.Customer.CustomerId))
            updateParams.Add(New SqlParameter("@accountingSyncDate", DateTime.Now))

            Try

                Dim qbCurrentToken = String.Empty
                Dim id = qbOnline.InsertPurchaseOrder(currentToken, syncOrder.Customer.CompanyId, syncOrder, qbCurrentToken)
                If TokenUpdated(currentToken, qbCurrentToken) Then
                    currentToken = qbCurrentToken
                End If

                updateParams.Add(New SqlParameter("@accountingID ", id))
            Catch ex As Exception
                errorMsg = ex.Message
                updateParams.Add(New SqlParameter("@accountingError", errorMsg))
            End Try

            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvoice", updateParams.ToArray()).ConfigureAwait(False)
        Next

        If (TokenUpdated(expenseOrders.First.Customer.Token, currentToken)) Then
            Await UpdateQbToken(currentToken, expenseOrders.First.Customer.CompanyId).ConfigureAwait(False)
        End If

    End Function

    Private Async Function UpdateQbToken(currentToken As String, companyId As Integer) As Task

        Dim tokenParams As New List(Of SqlParameter)
        tokenParams.Add(New SqlParameter("@company", companyId))
        tokenParams.Add(New SqlParameter("@token", currentToken))

        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveQBtoken", tokenParams.ToArray()).ConfigureAwait(False)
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

    Private Function TokenUpdated(oldToken As String, newToken As String) As Boolean

        If oldToken <> newToken Then
            Return True
        End If

        Return False
    End Function

End Class
