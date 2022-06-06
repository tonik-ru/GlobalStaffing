Imports System.Data.SqlClient

<Serializable>
Public Class InvoiceBase
    Public Property id As Integer

    Public Property memo As String
    Public Property addressID As Integer

    Public Overridable Property items As List(Of InvoiceItem)
    Public Property discount As Decimal
    Public Property shipping As Decimal
    Public Property tax As Decimal

    Public Property exchangeFee As Decimal
    Public Property networkFee As Decimal
    Public Property createDate As DateTime

    Public Property invoiceDate As DateTime
    Public Property dueDate As DateTime
    Public Property expirationDate As DateTime
    Public Property groupNameExists As Boolean
    Public Property themeURL As String 'to grab theme graphics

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
            item.Price = R("amountFiat")

            Me.Items.Add(item)
        Next

        Return True
    End Function

    Public Function Save(CN As SqlConnection, InvoiceType As Integer, TransactionID As Integer, CustomerID As Integer) As Boolean
        Dim params As List(Of SqlParameter)
        Dim DT As DataTable

        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", Me.ID))
        params.Add(New SqlParameter("@customerID", CustomerID))
        If TransactionID > 0 Then params.Add(New SqlParameter("@transactionID", TransactionID))
        params.Add(New SqlParameter("@exchangeFee", Me.ExchangeFee))
        params.Add(New SqlParameter("@networkFee", Me.NetworkFee))
        params.Add(New SqlParameter("@discount", Me.Discount))
        params.Add(New SqlParameter("@shipping", Me.Shipping))
        params.Add(New SqlParameter("@tax", Me.Tax))
        params.Add(New SqlParameter("@memo", Me.Memo))
        params.Add(New SqlParameter("@InvoiceType", InvoiceType))
        If AddressID > 0 Then params.Add(New SqlParameter("@addressID", AddressID))
        params.Add(New SqlParameter("@deleteItems", 1))  'clear all items before saving  items again

        If items.FirstOrDefault(Function(x) x.GroupName <> "") IsNot Nothing Then
            params.Add(New SqlParameter("@groupNameExists", 1))
        End If

        DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
        Me.ID = DT.Rows(0).Item("id")

        For Each item As InvoiceItem In Items
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", item.ID))
            params.Add(New SqlParameter("@invoiceID", Me.ID))
            params.Add(New SqlParameter("@description", item.Item))
            params.Add(New SqlParameter("@qty", item.Qty))
            params.Add(New SqlParameter("@note", item.Description))
            params.Add(New SqlParameter("@amountFiat", item.Price))
            If item.GroupName <> "" Then params.Add(New SqlParameter("@groupName", item.GroupName))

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
            params.Add(New SqlParameter("@amountFiat", item.Price))
            If item.GroupName <> "" Then params.Add(New SqlParameter("@groupName", item.GroupName))

            DT = Await DB.ExecuteDTAsync(CN, "spSaveInvoiceLine", params.ToArray).ConfigureAwait(False)
            item.ID = DT.Rows(0).Item("id")
        Next

        Return True
    End Function

    Public Shared Async Function LoadData(CN As SqlConnection, CustomerID As Integer, InvoiceID As Integer, ApproveStatus As eApproveStatus) As Threading.Tasks.Task(Of DataSet)
        Dim DS As DataSet
        Try
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", CustomerID))
            If InvoiceID > 0 Then params.Add(New SqlParameter("@id", InvoiceID))
            If ApproveStatus <> eApproveStatus.None Then params.Add(New SqlParameter("@approveStatus", ApproveStatus))

            DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetInvoiceToSync", params.ToArray).ConfigureAwait(False)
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
        DS.Relations.Add(New DataRelation("AddressesPu", DS.Tables("Address").Columns("id"), DS.Tables("Profile").Columns("publicAddressID")))
        DS.Relations.Add(New DataRelation("AddressesPr", DS.Tables("Address").Columns("id"), DS.Tables("Profile").Columns("addressID")))
        DS.Relations.Add(New DataRelation("Customers", DS.Tables("Customer").Columns("id"), DS.Tables("Order").Columns("customerID")))
        DS.Relations.Add(New DataRelation("Addresses", DS.Tables("Address").Columns("id"), DS.Tables("Order").Columns("addressID")))

        Return DS
    End Function


    Public Enum eApproveStatus
        None = -1
        Pending = 0
        Approved = 1
        Synced = 2
    End Enum
End Class
