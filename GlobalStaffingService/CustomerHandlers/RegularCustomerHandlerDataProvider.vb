Imports GlobalStaffing.Biz
Imports GlobalStaffing.DbAccess

Public Class RegularCustomerHandlerDataProvider
    Public Async Function GetData(customerId As Integer, filterBatch As Boolean) As Task(Of CustomerHandlerData)
        Dim ds As DataSet
        Dim params = ParametersList.Create("getAll", 0)
        If customerId > 0 Then
            params.Add("@id", customerId)
        End If

        Dim cn = DbConnectionFactory.CreateConnection()
        ds = Await GlobalStaffing.DB.ExecuteDSAsync(cn, "spGetCustomers", params.ToArray).ConfigureAwait(False)

        ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
        ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
        ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))

        Dim filter = If(filterBatch, "isnull(runBatch,0)=0", "")
        Return New CustomerHandlerData With {.Customers = ds.Tables(0).Select(filter).ToList()}
    End Function
End Class
