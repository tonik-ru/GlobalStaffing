Imports System.Data.SqlClient
Imports System.Net.Http
Public Class restReports
    Public Shared Function GetReports(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New List(Of Report)

        Dim P = SessionBasket.CurrentVisitor.ActiveCustomer.Permission

        If P.AllowReportTransactions Then
            Dim R = New Report With {.ID = 1, .Name = "Transaction Details"}
            R.Creteria.Add(New ReportCriteria With {.ID = 1, .Name = "Type", .DataType = ReportCriteria.eCriteriaDataType.SingleSelect, .Value = 0, .DataValues = New List(Of LookupItem)})
            R.Creteria(0).DataValues.Add(New LookupItem() With {.ID = 1, .Value = "First-In First-Out"})
            R.Creteria(0).DataValues.Add(New LookupItem() With {.ID = 2, .Value = "Last-In First-Out"})
            R.Creteria(0).DataValues.Add(New LookupItem() With {.ID = 3, .Value = "Highest-Price First-Out"})
            R.Creteria(0).DataValues.Add(New LookupItem() With {.ID = 4, .Value = "Lowest-Price First-Out"})
            R.Creteria(0).DataValues.Add(New LookupItem() With {.ID = 5, .Value = "Closest-Cost First-Out"})
            R.Creteria.Add(New ReportCriteria With {.ID = 2, .Name = "From", .DataType = ReportCriteria.eCriteriaDataType.Date, .Value = New DateTime(Today.Year, 1, 1)})
            R.Creteria.Add(New ReportCriteria With {.ID = 3, .Name = "To", .DataType = ReportCriteria.eCriteriaDataType.Date, .Value = Today})
            R.Creteria.Add(New ReportCriteria With {.ID = 4, .Name = "Monthly Breakdown", .DataType = ReportCriteria.eCriteriaDataType.Checkbox, .Value = 0})

            output.Add(R)
        End If

        If P.AllowReportPL Then
            Dim R = New Report With {.ID = 1, .Name = "Profits & Losses"}
            R.Creteria.Add(New ReportCriteria With {.ID = 1, .Name = "Wallet", .DataType = ReportCriteria.eCriteriaDataType.SingleSelect, .Value = 0, .DataValues = New List(Of LookupItem)})
            R.Creteria(0).DataValues.Add(New LookupItem() With {.ID = "0", .Value = "All"})
            For Each A In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Where(Function(x) x.Type = eAccountType.IncomeWallet OrElse x.Type = eAccountType.StorageWallet)
                R.Creteria(0).DataValues.Add(New LookupItem() With {.ID = A.ID, .Value = A.DisplayName})
            Next
            R.Creteria.Add(New ReportCriteria With {.ID = 2, .Name = "From", .DataType = ReportCriteria.eCriteriaDataType.Date, .Value = New DateTime(Today.Year, 1, 1)})
            R.Creteria.Add(New ReportCriteria With {.ID = 3, .Name = "To", .DataType = ReportCriteria.eCriteriaDataType.Date, .Value = Today})
            R.Creteria.Add(New ReportCriteria With {.ID = 4, .Name = "Monthly Breakdown", .DataType = ReportCriteria.eCriteriaDataType.Checkbox, .Value = 0})

            output.Add(R)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function RunReport(Request As HttpRequestMessage, req As RunReportInput) As HttpResponseMessage
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent("", Encoding.UTF8, "application/json")
        Return res
    End Function
End Class
