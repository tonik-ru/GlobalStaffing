Imports System.Data.SqlClient
Imports System.Net.Http
Public Class restReports
    Public Shared Function GetReports(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New List(Of Report)

        Dim P = SessionBasket.CurrentVisitor.ActiveCustomer.Permission

        If P.AllowReportTransactions Then
            Dim R = New Report With {.ID = 1, .Name = "Transaction Details"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Type", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = -1, .dataValues = New List(Of LookupItem)})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 1, .Value = "First-In First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 2, .Value = "Last-In First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 3, .Value = "Highest-Price First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 4, .Value = "Lowest-Price First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 5, .Value = "Closest-Cost First-Out"})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Monthly Breakdown", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Download"})
            R.actions.Add(New ReportAction With {.id = 2, .name = "Lock Period"})

            output.Add(R)
        End If

        If P.AllowReportPL Then
            Dim R = New Report With {.ID = 2, .Name = "Profits & Losses"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Wallet", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = 0, .dataValues = New List(Of LookupItem)})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = "0", .Value = "All"})
            For Each A In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Where(Function(x) x.Type = eAccountType.IncomeWallet OrElse x.Type = eAccountType.StorageWallet)
                R.creterias(0).dataValues.Add(New LookupItem() With {.ID = A.ID, .Value = A.DisplayName})
            Next
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Monthly Breakdown", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Download"})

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
