
Imports System.Data.SqlClient
Imports GlobalStaffing

'<WorkingPeriod(3600)>
'Public Class UnloggedTransactionHandler
'    Inherits CommonHandlerBase

'    Protected Overrides Async Function RunAsync() As Task
'        Try
'            Dim ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0)}).ConfigureAwait(False)
'            ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
'            'ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
'            Dim customers = ds.Tables(0).Select.Select(Function(x) New With {
'                                                           .customerID = Common.ConvertInteger(x("customerID")),
'                                                           .Address = Common.ConvertString(x("entryWallet")),
'                                                           .PrivateKeyID = Common.ConvertString(x("privateKeyID")),
'                                                           .SignerKeyID = Common.ConvertString(x("signerKeyID"))})

'        Catch ex As Exception
'            Logger.Log("UnloggedTransactionHandler.RunAsync", ex)
'        End Try
'    End Function
'End Class
