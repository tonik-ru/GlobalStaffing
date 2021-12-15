Imports System.Data.SqlClient
Imports System.Net.Http

Public Class restSettings
    Public Shared Function GetLookupData(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim output As New GetLookupDataResult

        output.history = New List(Of LookupItem)
        output.history.Add(New LookupItem With {.ID = 0, .Value = "Keep All History"})
        output.history.Add(New LookupItem With {.ID = 7, .Value = "1 Week"})
        output.history.Add(New LookupItem With {.ID = 30, .Value = "1 Month"})
        output.history.Add(New LookupItem With {.ID = 90, .Value = "3 Months"})
        output.history.Add(New LookupItem With {.ID = 180, .Value = "6 Months"})
        output.history.Add(New LookupItem With {.ID = 365, .Value = "1 Year"})

        output.status = New List(Of LookupItem)
        output.history.Add(New LookupItem With {.ID = 1, .Value = "Active"})
        output.history.Add(New LookupItem With {.ID = 2, .Value = "Locked"})
        output.history.Add(New LookupItem With {.ID = 3, .Value = "View Only"})

        output.language = New List(Of LookupItem)
        output.language.Add(New LookupItem With {.ID = "en", .Value = "English"})

        output.tier = New List(Of LookupItem)
        output.tier.Add(New LookupItem With {.ID = 1, .Value = "Tier 1 - Single:100 / Daily:100 / Annual:500"})
        output.tier.Add(New LookupItem With {.ID = 2, .Value = "Tier 2 - Single:1000 / Daily:1000 / Annual:10000"})
        output.tier.Add(New LookupItem With {.ID = 3, .Value = "Tier 3 - Single:1000 / Daily:10000 / Annual:500000"})
        output.tier.Add(New LookupItem With {.ID = 4, .Value = "Tier 4 - Daily:100000 / Annual:5000000"})
        output.tier.Add(New LookupItem With {.ID = 5, .Value = "Tier 5 - Annual:10000000"})

        output.feeRules = New List(Of LookupItem)
        For Each value In [Enum].GetValues(GetType(GlobalStaffing.eMerchantFeeRule))
            output.feeRules.Add(New LookupItem With {.ID = value, .Value = [Enum].GetName(GetType(GlobalStaffing.eMerchantFeeRule), value)})
        Next

        output.questions = restUsers.SecretQuestionList
        output.proxyZones = SessionBasket.ProxyZones(ActiveCustomer.ID).Select("proxyZoneId <> 1").Select(Function(x) New LookupItem With {.ID = x("id"), .Value = x("name").ToString}).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetSettingsData(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetSettingsDataResult
        output.customer = New Customer.CustomerView3(SessionBasket.CurrentVisitor.ActiveCustomer)
        output.user = New User.UserView1(SessionBasket.CurrentVisitor.User)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetEventLog(Request As HttpRequestMessage) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetEventLog", New SqlParameter() {New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID), New SqlParameter("@userID", SessionBasket.CurrentVisitor.User.ID)})

        Dim output As List(Of EventLog) = DT.Select.Select(Function(x) New EventLog(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetDevices(Request As HttpRequestMessage) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DS As DataSet = DB.ExecuteDS(CN, "spGetUserDevice", New SqlParameter() {New SqlParameter("userid", SessionBasket.CurrentVisitor.User.ID)})
        DS.Tables(0).TableName = "Device"
        DS.Tables(1).TableName = "Location"
        DS.Relations.Add(New DataRelation("Location", DS.Tables("Device").Columns("id"), DS.Tables("Location").Columns("id")))

        Dim output As List(Of Device) = DS.Tables("Device").Select.Select(Function(x) New Device(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

End Class
