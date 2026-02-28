Imports System.Data.Common
Imports System.Data.SqlClient
Imports System.Linq.Expressions
Imports System.Net.Http
Imports System.ServiceModel.Configuration
Imports System.Windows.Controls
Imports System.Windows.Documents
Imports System.Xml.Serialization
Imports GlobalStaffingCrypto.BlockchainAccess
Imports Microsoft.Ajax.Utilities
Imports OfficeOpenXml
Imports OfficeOpenXml.Table.PivotTable
Imports Twilio.Rest

Public Class restReports
    Public Shared Function GetReports(Request As HttpRequestMessage, req As GetReportsInput) As HttpResponseMessage
        Dim ActiveCustomer As Customer
        Dim superUser As Boolean
        Dim nftHost As Boolean
        Dim nftHolder As Boolean
        If req IsNot Nothing AndAlso req.customerID > 0 Then
            If Not SessionBasket.CurrentVisitor.ActiveCustomer.IsMasterCustomer OrElse Not Request.GetRequestContext.Principal.IsInRole("AllowMasterTransactions") Then
                Throw New gsException("Not allowed")
            End If

            ActiveCustomer = New Customer(req.customerID)
            superUser = True
        Else
            If Not Request.GetRequestContext.Principal.IsInRole("AllowReports") Then
                Throw New gsException("Not allowed")
            End If

            ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
            superUser = SessionBasket.CurrentVisitor.User.SuperUser
        End If
        nftHost = SessionBasket.NFTLookup.Tables("nft").Select($"hostCustomerID={ActiveCustomer.ID}").Count > 0
        nftHolder = SessionBasket.NFTLookup.Tables("holder").Select($"customerCustomerID={ActiveCustomer.ID}").Count > 0

        Dim output As New List(Of Report)
        Dim P = ActiveCustomer.Permission

        If superUser OrElse P.AllowReportTransactions Then
            Dim R = New Report With {.id = 1, .name = "Transaction Details"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Type", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = 1, .dataValues = New List(Of LookupItem)})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 1, .Value = "First-In First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 2, .Value = "Last-In First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 3, .Value = "Highest-Price First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 4, .Value = "Lowest-Price First-Out"})
            R.creterias(0).dataValues.Add(New LookupItem() With {.ID = 5, .Value = "Closest-Cost First-Out"})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Monthly Breakdown", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})
            R.actions.Add(New ReportAction With {.id = 2, .name = "Lock Period"})

            output.Add(R)
        End If

        If superUser OrElse P.AllowReportPL Then
            Dim R = New Report With {.id = 2, .name = "Profits & Losses"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Wallet", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = False})
            'R.creterias(0).dataValues.Add(New LookupItem() With {.ID = "0", .Value = "All"})
            For Each A In ActiveCustomer.Accounts.Where(Function(x) x.Type = eAccountType.IncomeWallet OrElse x.Type = eAccountType.StorageWallet)
                If A.subAccounts.Count > 0 And 1 = 0 Then
                    R.creterias(0).dataValues.Add(New LookupItem() With {.ID = A.subAccounts(0).ID, .Value = A.DisplayName})
                    'R.creterias(0).dataValues.AddRange(A.subAccounts.Select(Function(x) New LookupItem() With {.ID = x.ID, .Value = x.DisplayName}))
                Else
                    R.creterias(0).dataValues.Add(New LookupItem() With {.ID = A.ID, .Value = A.DisplayName})
                End If
                If A.Type = eAccountType.IncomeWallet Then
                    R.creterias(0).value = A.ID
                End If
            Next
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .group = "range", .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .group = "range", .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Monthly Breakdown", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = False})
            Dim creteria = R.creterias.Last
            creteria.dataValues.Add(New LookupItem() With {.ID = "0", .Value = "No Breakdown"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "1", .Value = "Monthly"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "2", .Value = "Quartly"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "3", .Value = "Daily"})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If superUser OrElse P.AllowInvoices OrElse P.AllowInternalInvoices Then
            Dim R = New Report With {.id = 3, .name = "Activity"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Wallet", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = "", .dataValues = New List(Of LookupItem), .required = False})
            'R.creterias(0).dataValues.Add(New LookupItem() With {.ID = "", .Value = "All", .Selected = True})
            For Each A In ActiveCustomer.Accounts.Where(Function(x) x.Type = eAccountType.IncomeWallet OrElse x.Type = eAccountType.StorageWallet)
                If A.subAccounts.Count > 0 Then
                    R.creterias(0).dataValues.Add(New LookupItem() With {.ID = A.subAccounts(0).Address, .Value = A.DisplayName})
                Else
                    R.creterias(0).dataValues.Add(New LookupItem() With {.ID = A.Address, .Value = A.DisplayName})
                End If
            Next
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1), .required = False})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today, .required = False})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Type", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = False})
            Dim creteria = R.creterias.Last
            creteria.dataValues.Add(New LookupItem() With {.ID = "0", .Value = "Any"})
            For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionTypes.Where(Function(x) x.Key > 0).ToList
                creteria.dataValues.Add(New LookupItem() With {.ID = type.Key, .Value = type.Value})
            Next
            R.creterias.Add(New ReportCriteria With {.id = 5, .name = "Profile", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = False})
            creteria = R.creterias.Last
            creteria.dataValues.Add(New LookupItem() With {.ID = "0", .Value = "Any"})
            For Each row As DataRow In SessionBasket.Profiles.Rows
                creteria.dataValues.Add(New LookupItem() With {.ID = row("id"), .Value = row("name") & If(row("description").ToString <> "", " (" & row("description").ToString & ")", "")})
            Next
            R.creterias.Add(New ReportCriteria With {.id = 6, .name = "Status", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = False})
            creteria = R.creterias.Last
            'creteria.dataValues.Add(New LookupItem() With {.ID = "0", .Value = "Any"})
            Dim status As New Dictionary(Of String, String)
            For Each type As KeyValuePair(Of Integer, String) In SessionBasket.TransactionStatuses
                If type.Key = 0 Then Continue For
                If status.ContainsKey(type.Value) Then
                    status(type.Value) &= "," & type.Key
                Else
                    status.Add(type.Value, type.Key)
                End If
            Next
            creteria.dataValues.AddRange(status.Select(Function(x) New LookupItem() With {.ID = x.Value, .Value = x.Key}))

            R.creterias.Add(New ReportCriteria With {.id = 7, .name = "Transaction ID", .dataType = ReportCriteria.eCriteriaDataType.Text, .value = "", .required = False})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If superUser OrElse P.AllowInvoices OrElse P.AllowInternalInvoices Then
            Dim R = New Report With {.id = 4, .name = "Scheduled Payments"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Profile", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = False})
            Dim creteria = R.creterias.Last
            creteria.dataValues.Add(New LookupItem() With {.ID = "0", .Value = "Any"})
            For Each row As DataRow In SessionBasket.Profiles.Rows
                creteria.dataValues.Add(New LookupItem() With {.ID = row("id"), .Value = row("name") & If(row("description").ToString <> "", " (" & row("description").ToString & ")", "")})
            Next

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If nftHost AndAlso (superUser OrElse P.AllowNftAssets) Then
            Dim R = New Report With {.id = 5, .name = "Mining Clients"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Client Name", .dataType = ReportCriteria.eCriteriaDataType.Text, .value = "", .required = False})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Show Totals", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 1})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If nftHost AndAlso (superUser OrElse P.AllowNftAssets) Then
            Dim R = New Report With {.id = 6, .name = "Mining Billing"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Client Name", .dataType = ReportCriteria.eCriteriaDataType.Text, .value = "", .required = False})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Show Totals", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 1})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If (superUser OrElse P.AllowReportTransactions) AndAlso ActiveCustomer.AllCoins.Select(Function(x) x.Value).FirstOrDefault(Function(x) x.isCredit) IsNot Nothing Then
            Dim R = New Report With {.id = 7, .name = "Credits and Coupons"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Client Name", .dataType = ReportCriteria.eCriteriaDataType.Text, .value = "", .required = False})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "Issued From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Issued To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Spent From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 5, .name = "Spent To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If nftHolder AndAlso (superUser OrElse P.AllowNftAssets) Then
            Dim R = New Report With {.id = 8, .name = "Mining Income"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, Today.Month, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Breakdown", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If nftHost AndAlso (superUser OrElse P.AllowNftAssets) Then
            Dim R = New Report With {.id = 9, .name = "Mining Hosting Invoices"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today.AddDays(-30)})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Client Name", .dataType = ReportCriteria.eCriteriaDataType.Text, .value = "", .required = False})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Item Breakdown", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If nftHost AndAlso (superUser OrElse P.AllowNftAssets) Then
            Dim R = New Report With {.id = 10, .name = "Mining Performance"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today.AddDays(-30)})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Package", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = False})
            Dim creteria = R.creterias.Last
            For Each row As DataRow In SessionBasket.NFTLookup.Tables("nft").Select($"hostCustomerID={ActiveCustomer.ID}", "name asc")
                creteria.dataValues.Add(New LookupItem() With {.ID = row("id"), .Value = row("name")})
            Next

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If nftHolder AndAlso (superUser OrElse P.AllowNftAssets) Then
            Dim R = New Report With {.id = 11, .name = "Mining Income By Coin"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, Today.Month, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Package", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = True})
            Dim creteria = R.creterias.Last
            Dim ids = Join(SessionBasket.NFTLookup.Tables("holder").Select($"customerCustomerID={ActiveCustomer.ID}").Select(Function(x) x("nftID").ToString).Distinct.ToArray, ",")
            For Each row As DataRow In SessionBasket.NFTLookup.Tables("nft").Select($"id in ({ids})", "name asc")
                creteria.dataValues.Add(New LookupItem() With {.ID = row("id"), .Value = row("name")})
            Next
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Algorithm", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = "", .dataValues = New List(Of LookupItem), .required = False})
            creteria = R.creterias.Last
            creteria.dataValues.Add(New LookupItem() With {.ID = "Scrypt", .Value = "Scrypt"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "SHA-256", .Value = "SHA-256"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "Etchash", .Value = "Etchash"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "Kadena", .Value = "Kadena"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "kHeavyHash", .Value = "kHeavyHash"})
            R.creterias.Add(New ReportCriteria With {.id = 5, .name = "Breakdown", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If nftHolder AndAlso (superUser OrElse P.AllowNftAssets) Then
            Dim R = New Report With {.id = 12, .name = "Mining Income By PO"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Purchased From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "Purchased To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Algorithm", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = "", .dataValues = New List(Of LookupItem), .required = False})
            Dim creteria = R.creterias.Last
            creteria.dataValues.Add(New LookupItem() With {.ID = "Scrypt", .Value = "Scrypt"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "SHA-256", .Value = "SHA-256"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "Etchash", .Value = "Etchash"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "Kadena", .Value = "Kadena"})
            creteria.dataValues.Add(New LookupItem() With {.ID = "kHeavyHash", .Value = "kHeavyHash"})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If nftHolder AndAlso (superUser OrElse P.AllowNftAssets) Then
            Dim R = New Report With {.id = 13, .name = "Mining Assets"}
            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If nftHolder AndAlso (superUser OrElse P.AllowNftAssets) Then
            Dim R = New Report With {.id = 14, .name = "Mining Pool Deposits"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Package", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = True})
            Dim creteria = R.creterias.Last
            Dim ids = Join(SessionBasket.NFTLookup.Tables("holder").Select($"customerCustomerID={ActiveCustomer.ID}").Select(Function(x) x("nftID").ToString).Distinct.ToArray, ",")
            For Each row As DataRow In SessionBasket.NFTLookup.Tables("nft").Select($"id in ({ids})", "name asc")
                creteria.dataValues.Add(New LookupItem() With {.ID = row("id"), .Value = row("name")})
            Next
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, Today.Month, 1)})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Pool", .dataType = ReportCriteria.eCriteriaDataType.SingleSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = False})
            creteria = R.creterias.Last
            For Each value In [Enum].GetValues(GetType(eNFTHarvestDataType))
                creteria.dataValues.Add(New LookupItem() With {.ID = value, .Value = [Enum].GetName(GetType(eNFTHarvestDataType), value)})
            Next

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If superUser OrElse P.AllowReportTransactions Then
            Dim R = New Report With {.id = 15, .name = "Conversion Losses"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Coin", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = 0, .dataValues = New List(Of LookupItem)})
            R.creterias(0).dataValues.AddRange(ActiveCustomer.AllCoins.Where(Function(x) x.Value.isCredit = False AndAlso x.Value.isBBNetwork = False AndAlso x.Value.isStableCoin = False).Select(Function(z)
                                                                                                                                                                                                      Return New LookupItem() With {.ID = z.Value.CoinCode, .Value = z.Value.CoinCode}
                                                                                                                                                                                                   End Function).ToList)
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1), .required = True})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If superUser OrElse P.AllowReportTransactions Then
            Dim R = New Report With {.id = 16, .name = "Gas Account Activity"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = New DateTime(Today.Year, 1, 1), .required = True})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today, .required = True})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})

            output.Add(R)
        End If

        If superUser Then
            Dim R = New Report With {.id = 17, .name = "System Custody"}
            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})
            output.Add(R)
        End If

        If nftHolder AndAlso (superUser OrElse P.AllowNftAssets) Then
            Dim R = New Report With {.id = 18, .name = "Unknown Assets"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today.AddDays(-7), .required = True})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today, .required = True})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Package", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = True})
            Dim creteria = R.creterias.Last
            Dim ids = Join(SessionBasket.NFTLookup.Tables("holder").Select($"customerCustomerID={ActiveCustomer.ID}").Select(Function(x) x("nftID").ToString).Distinct.ToArray, ",")
            For Each row As DataRow In SessionBasket.NFTLookup.Tables("nft").Select($"id in ({ids})", "name asc")
                creteria.dataValues.Add(New LookupItem() With {.ID = row("id"), .Value = row("name")})
            Next

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})
            output.Add(R)
        End If

        If superUser Then
            Dim R = New Report With {.id = 19, .name = "Rent & Hosting"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "From", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today.AddDays(-7), .required = True})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "To", .dataType = ReportCriteria.eCriteriaDataType.Date, .value = Today, .required = True})

            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Wallet", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = True})
            Dim creteria = R.creterias.Last
            For Each A In ActiveCustomer.Accounts.Where(Function(x) x.Type = eAccountType.IncomeWallet OrElse x.Type = eAccountType.StorageWallet)
                If A.subAccounts.Count > 0 Then
                    creteria.dataValues.Add(New LookupItem() With {.ID = A.subAccounts(0).ID, .Value = A.DisplayName})
                    'R.creterias(0).dataValues.AddRange(A.subAccounts.Select(Function(x) New LookupItem() With {.ID = x.ID, .Value = x.DisplayName}))
                Else
                    creteria.dataValues.Add(New LookupItem() With {.ID = A.ID, .Value = A.DisplayName})
                End If
                If A.Type = eAccountType.IncomeWallet Then
                    creteria.value = A.ID
                End If
            Next

            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Exclude Profile", .dataType = ReportCriteria.eCriteriaDataType.MultiSelect, .value = 0, .dataValues = New List(Of LookupItem), .required = False})
            creteria = R.creterias.Last
            creteria.dataValues.Add(New LookupItem() With {.ID = "0", .Value = "None"})
            For Each row As DataRow In SessionBasket.Profiles.Rows
                creteria.dataValues.Add(New LookupItem() With {.ID = row("id"), .Value = row("name") & If(row("description").ToString <> "", " (" & row("description").ToString & ")", "")})
            Next

            R.creterias.Add(New ReportCriteria With {.id = 5, .name = "Offset Ratio", .dataType = ReportCriteria.eCriteriaDataType.Text, .value = 1, .required = True})
            R.creterias.Add(New ReportCriteria With {.id = 6, .name = "Sliding Expense", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 1, .required = True})

            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})
            output.Add(R)
        End If


        If superUser OrElse P.AllowTransfer Then
            Dim R = New Report With {.id = 20, .name = "Stake Offer TVL"}
            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})
            output.Add(R)
        End If

        If superUser Then
            Dim R = New Report With {.id = 21, .name = "User Walles"}
            R.creterias.Add(New ReportCriteria With {.id = 1, .name = "Non-Zero Balance", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 1})
            R.creterias.Add(New ReportCriteria With {.id = 2, .name = "Only BB", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})
            R.creterias.Add(New ReportCriteria With {.id = 3, .name = "Only MPC", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})
            R.creterias.Add(New ReportCriteria With {.id = 4, .name = "Only Readonly", .dataType = ReportCriteria.eCriteriaDataType.Checkbox, .value = 0})
            R.actions.Add(New ReportAction With {.id = 1, .name = "Generate"})
            output.Add(R)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function RunReport(Request As HttpRequestMessage, req As RunReportInput) As HttpResponseMessage
        Dim ActiveCustomer As Customer
        If req.customerID > 0 Then
            If Not SessionBasket.CurrentVisitor.ActiveCustomer.IsMasterCustomer OrElse Not Request.GetRequestContext.Principal.IsInRole("AllowMasterTransactions") Then
                Throw New gsException("Not allowed")
            End If

            ActiveCustomer = New Customer(req.customerID)
        Else
            If Not Request.GetRequestContext.Principal.IsInRole("AllowReports") Then
                Throw New gsException("Not allowed")
            End If

            ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        End If


        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        Dim breakdownList As New List(Of DataRow())
        Dim dateColumn As DataColumn = Nothing
        Dim output As String = ""
        Dim mediaType As String = "application/json"
        Dim groupCols As New List(Of String)
        Dim aggregateColsSum As New List(Of String)
        Dim aggregateColsAvg As New List(Of String)

        Select Case req.Report.id
            Case 1 'Gain/Loss Transaction Details FIFO
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
                Dim breakdown = CBool(req.Report.creterias.FirstOrDefault(Function(x) x.id = 4).value)
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                Dim dt As DataTable
                dt = DB.ExecuteDT(CN, "spGetReportTransactions", params.ToArray)
                If breakdown = False Then
                    breakdownList.Add(dt.Select("createDate >= '" & fromDt & "' and createDate <= '" & toDt & "'"))
                Else
                    Dim currentMonth = New DateTime(CDate(fromDt).Year, CDate(fromDt).Month, 1)
                    While currentMonth.AddMonths(1) < New DateTime(CDate(toDt).Year, CDate(toDt).Month, 1)
                        breakdownList.Add(dt.Select("createDate >= '" & currentMonth & "' and createDate < '" & currentMonth.AddMonths(1) & "'"))
                        currentMonth = currentMonth.AddMonths(1)
                    End While
                End If

                dateColumn = dt.Columns.Item("createDate")

            Case 2 'Profit and Loss Finacials
                Dim wallet = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
                Dim breakdown = CInt(req.Report.creterias.FirstOrDefault(Function(x) x.id = 4).value)
                If wallet <> "" Then
                    Dim temp As New List(Of Account)
                    Dim list = Split(wallet, ",").Select(Function(x) CInt(x)).ToList
                    For Each id In list
                        Dim a = ActiveCustomer.Accounts.FindAccount(id)

                        If a Is Nothing Then
                            Continue For
                        End If
                        If a.subAccount = False AndAlso a.nftStorage = False Then
                            If a.Address = "" AndAlso a.subAccounts.Count > 0 Then
                                a = a.subAccounts.Where(Function(x) x.AppID = a.AppID).FirstOrDefault
                            End If
                            temp.Add(a)
                        Else
                            temp.AddRange(ActiveCustomer.Accounts.FindParentAccount(a.ID).subAccounts)
                        End If
                    Next

                    wallet = Join(temp.Select(Function(x) x.Address).ToArray, ",")
                End If
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@walletAddress", wallet))
                params.Add(New SqlParameter("@fromDt", fromDt))
                params.Add(New SqlParameter("@toDt", toDt))
                If req.responseType = RunReportInput.eResponseType.RawData Then
                    If breakdown > 0 Then
                        params.Add(New SqlParameter("@breakdown", breakdown))

                        If breakdown = 3 Then 'daily
                            If Common.ConvertDate(toDt).Subtract(Common.ConvertDate(toDt)).TotalDays > 14 Then
                                Throw New gsException("Date Range cannot exceed 14 days")
                            End If
                        End If
                    End If
                Else
                    params.Add(New SqlParameter("@breakdown", 100))
                End If
                Dim DS = DB.ExecuteDS(CN, "spGetPandL", params.ToArray)

                If req.responseType = RunReportInput.eResponseType.RawData Then
                    output = PandLcontentV2(DS, fromDt, toDt, breakdown)

                    mediaType = "application/json" '"text/HTML"
                    req.responseType = RunReportInput.eResponseType.None
                Else
                    breakdownList.Add(DS.Tables(0).Select())
                End If
            Case 222 'Profit and Loss Finacials  OLD HTML
                'Dim wallet = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                'Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                'Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
                'Dim breakdown = CBool(req.Report.creterias.FirstOrDefault(Function(x) x.id = 4).value)
                'If wallet <> "0" Then
                '    wallet = ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = wallet).Address
                'End If
                'output = PandLcontent(fromDt, toDt, wallet, breakdown)
                'mediaType = "application/json" '"text/HTML"
                'req.responseType = RunReportInput.eResponseType.None
            Case 3 'wallet activity
                Dim wallet = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1)?.value
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2)?.value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3)?.value
                Dim type = req.Report.creterias.FirstOrDefault(Function(x) x.id = 4)?.value
                Dim profile = req.Report.creterias.FirstOrDefault(Function(x) x.id = 5)?.value
                Dim status = req.Report.creterias.FirstOrDefault(Function(x) x.id = 6)?.value
                Dim txID = req.Report.creterias.FirstOrDefault(Function(x) x.id = 7)?.value
                If String.IsNullOrEmpty(txID) Then
                    txID = 0
                End If
                'If wallet <> "0" AndAlso Not String.IsNullOrEmpty(wallet) Then
                '    wallet = ActiveCustomer.Accounts.FindAccount(CInt(wallet)).Address
                'Else
                '    wallet = "0"
                'End If

                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@type", If(type > 0, type, -1)))
                If wallet <> "" Then params.Add(New SqlParameter("@walletAddress", wallet))
                If fromDt <> "" Then params.Add(New SqlParameter("@fromDt", fromDt))
                If toDt <> "" Then params.Add(New SqlParameter("@toDt", toDt))
                If profile > 0 Then params.Add(New SqlParameter("@profileID", profile))
                If status > 0 Then params.Add(New SqlParameter("@status", status))

                If Convert.ToInt32(txID) > 0 Then params.Add(New SqlParameter("@id", txID))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactions", params.ToArray)
                Dim qbPrivate As List(Of DataItem) = SessionBasket.QBcategories(1)

                Dim dtOutput As New DataTable
                dtOutput.Columns.Add(New DataColumn("Date", GetType(DateTime)))
                dtOutput.Columns.Add(New DataColumn("Type", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("Invoice", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("PO", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("Receipient", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("Descriptor", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("Agreement", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("Status", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("From", GetType(Decimal)))
                dtOutput.Columns.Add(New DataColumn("To", GetType(Decimal)))
                dtOutput.Columns.Add(New DataColumn("Coin", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("Note", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("QB Sync", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("QB", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("TxID", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("FromWallet", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("ToWallet", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("FromAccount", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("ToAccount", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("FromReserveWallet", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("ReserveTx", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("Running Balance", GetType(Decimal)))
                dtOutput.Columns.Add(New DataColumn("ID", GetType(Integer)))
                For Each row As DataRow In DT.Rows
                    Dim privateCat = ""
                    If qbPrivate IsNot Nothing AndAlso row("privateQBcat").ToString <> "" Then
                        privateCat = qbPrivate.FirstOrDefault(Function(x) x.ID = row("privateQBcat").ToString)?.Value
                    End If
                    Dim newRow = dtOutput.NewRow
                    newRow("Date") = row("createDate")
                    newRow("Type") = CType(row("type"), eTransactionType).ToString
                    newRow("Invoice") = row("Invoice")
                    newRow("PO") = row("PO")
                    newRow("Receipient") = row("name")
                    newRow("Descriptor") = row("description")
                    newRow("Agreement") = row("agreement")
                    newRow("Status") = SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = Common.ConvertInteger(row("confirmStatus"))).Value
                    newRow("From") = row("fromAmountFiat")
                    newRow("To") = row("toAmountFiat")
                    newRow("Coin") = row("toAmount").ToString.TrimEnd("0"c).TrimEnd("."c) & " " & row("toCoinCode").ToString
                    newRow("Note") = row("notes")
                    newRow("QB Sync") = row("privateInvoiceStatus")
                    newRow("QB") = privateCat
                    newRow("TxID") = row("txID")
                    newRow("FromWallet") = row("fromWallet")
                    newRow("ToWallet") = row("toWallet")
                    newRow("FromAccount") = row("fromAccountName")
                    newRow("ToAccount") = row("toAccountName")
                    newRow("FromReserveWallet") = row("reserveWallet").ToString
                    newRow("ReserveTx") = row("reserveTx").ToString
                    newRow("Running Balance") = Val(row("runningBalance").ToString)
                    newRow("ID") = row("id")
                    dtOutput.Rows.Add(newRow)
                Next
                breakdownList.Add(dtOutput.Select())

            Case 4 'scheduled payments
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim profile = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value

                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                If fromDt <> "" Then params.Add(New SqlParameter("@fromDt", fromDt))
                If toDt <> "" Then params.Add(New SqlParameter("@toDt", toDt))
                If profile > 0 Then params.Add(New SqlParameter("@profileID", profile))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetSchedules", params.ToArray)

                Dim dtOutput As New DataTable
                dtOutput.Columns.Add(New DataColumn("Recipient", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("Type", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("Next Payment", GetType(DateTime)))
                dtOutput.Columns.Add(New DataColumn("Amount", GetType(Decimal)))
                dtOutput.Columns.Add(New DataColumn("Coin", GetType(String)))
                dtOutput.Columns.Add(New DataColumn("Last Payment", GetType(DateTime)))

                For Each row As DataRow In DT.Rows
                    Dim newRow = dtOutput.NewRow
                    newRow("Recipient") = SessionBasket.Profiles.Select("id=" & row("destinationProfileID").ToString)(0)("name")
                    newRow("Type") = CType(row("type"), eTransactionType).ToString
                    newRow("Next Payment") = row("nextTransaction")
                    newRow("Amount") = row("amount")
                    newRow("Coin") = row("coinCode")
                    newRow("Last Payment") = row("lastTransaction")

                    dtOutput.Rows.Add(newRow)
                Next
                breakdownList.Add(dtOutput.Select())

            Case 5 'Mining Clients
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim clientName = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
                Dim showTotal = CBool(req.Report.creterias.FirstOrDefault(Function(x) x.id = 4).value)

                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                If fromDt <> "" Then params.Add(New SqlParameter("@fromDt", fromDt))
                If toDt <> "" Then params.Add(New SqlParameter("@toDt", toDt))
                If clientName <> "" Then params.Add(New SqlParameter("@clientName", clientName))
                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportNFTclients", params.ToArray)
                breakdownList.Add(dt.Select())
                If showTotal Then
                    groupCols.Add("Client")
                    aggregateColsSum.Add("Units")
                End If

            Case 6 'Mining Billing
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim clientName = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
                Dim showTotal = CBool(req.Report.creterias.FirstOrDefault(Function(x) x.id = 4).value)

                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                If fromDt <> "" Then params.Add(New SqlParameter("@fromDt", fromDt))
                If toDt <> "" Then params.Add(New SqlParameter("@toDt", toDt))
                If clientName <> "" Then params.Add(New SqlParameter("@clientName", clientName))
                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportNFTIncome", params.ToArray)
                breakdownList.Add(dt.Select())
                'breakdownList(0).ToList.ForEach(Sub(x)
                '                                    x("Pending") &= " [" & FormatCurrency(CoinRates.ConvertAmountAsync("BTC", "USD", Val(x("Pending"))).GetAwaiter.GetResult) & "]"
                '                                End Sub)
                If showTotal Then
                    groupCols.AddRange(New String() {"Client"})
                    aggregateColsSum.AddRange(New String() {"Hosting", "Management", "Credits", "Coupons", "Balance", "Paid", "Received"})
                End If
            Case 7 'credits and coupons
                Dim clientName = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim fromIDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim toIDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
                Dim fromSDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 4).value
                Dim toSDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 5).value

                If clientName <> "" Then params.Add(New SqlParameter("@clientName", clientName))
                If fromIDt <> "" Then params.Add(New SqlParameter("@fromIssueDt", fromIDt))
                If toIDt <> "" Then params.Add(New SqlParameter("@toIssueDt", toIDt))
                If fromSDt <> "" Then params.Add(New SqlParameter("@fromUsedDt", fromSDt))
                If toSDt <> "" Then params.Add(New SqlParameter("@toUsedDt", toSDt))
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportCredits", params.ToArray)
                breakdownList.Add(dt.Select())

            Case 8 'Mining Income
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim breakdown = CBool(req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value)

                params.Add(New SqlParameter("@clientCustomerID", ActiveCustomer.ID))
                If fromDt <> "" Then params.Add(New SqlParameter("@startDate", fromDt))
                If toDt <> "" Then params.Add(New SqlParameter("@endDate", toDt))
                If breakdown = "1" Then params.Add(New SqlParameter("@breakdown", 1))
                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportNFTIncome2", params.ToArray, False, Nothing, 80)
                breakdownList.Add(dt.Select())

                groupCols.AddRange(New String() {""})
                aggregateColsSum.AddRange(New String() {"deposits USD", "hostingFee", "net profit"})
                aggregateColsAvg.AddRange(New String() {"deposits USD", "hostingFee", "net profit"})
            Case 9 'Mining Hosting invoices
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim clientName = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
                Dim breakdown = CBool(req.Report.creterias.FirstOrDefault(Function(x) x.id = 4).value)

                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                If fromDt <> "" Then params.Add(New SqlParameter("@startDate", fromDt))
                If toDt <> "" Then params.Add(New SqlParameter("@endDate", toDt))
                If breakdown = "1" Then params.Add(New SqlParameter("@breakdown", 1))
                If clientName <> "" Then params.Add(New SqlParameter("@clientName", clientName))
                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportNFTServiceInvoices", params.ToArray)
                breakdownList.Add(dt.Select())
            Case 10 'Mining Performance
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim nftID = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value

                params.Add(New SqlParameter("@nftid", nftID))
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@startDate", fromDt))
                params.Add(New SqlParameter("@endDate", toDt))
                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportNftPerformance", params.ToArray)
                breakdownList.Add(dt.Select())
            Case 11 'Mining Income By Coin
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim nftIDs = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
                Dim algorithm = Common.ConvertString(req.Report.creterias.FirstOrDefault(Function(x) x.id = 4).value)
                Dim breakdown = CBool(req.Report.creterias.FirstOrDefault(Function(x) x.id = 5).value)

                params.Add(New SqlParameter("@nftids", nftIDs))
                params.Add(New SqlParameter("@clientCustomerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@startDate", fromDt))
                params.Add(New SqlParameter("@endDate", toDt))
                params.Add(New SqlParameter("@algorithm", algorithm))
                If breakdown = "1" Then params.Add(New SqlParameter("@breakPackages", 1))
                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportNFTIncomeByCoin", params.ToArray)
                breakdownList.Add(dt.Select())
            Case 12 'Mining Income By PO
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim algorithm = Common.ConvertString(req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value)

                params.Add(New SqlParameter("@clientCustomerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@startDate", fromDt))
                params.Add(New SqlParameter("@endDate", toDt))
                params.Add(New SqlParameter("@algorithm", algorithm))
                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportNFTIncomeByPO", params.ToArray)
                breakdownList.Add(dt.Select())
            Case 13 'Mining Assets
                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportNFTAssets", params.ToArray)
                breakdownList.Add(dt.Select())
            Case 14 'Mining Pool Deposits
                Dim nftIDs = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
                Dim pool = req.Report.creterias.FirstOrDefault(Function(x) x.id = 4).value

                params.Add(New SqlParameter("@ownerCustomerId", ActiveCustomer.ID))
                If fromDt <> "" Then params.Add(New SqlParameter("@fromDt", fromDt))
                If toDt <> "" Then params.Add(New SqlParameter("@toDt", toDt))
                If nftIDs <> "" Then params.Add(New SqlParameter("@nftIDs", nftIDs))
                If pool <> "" AndAlso pool <> "0" Then params.Add(New SqlParameter("@poolTypeIDs", pool))

                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetNftPoolDeposits", params.ToArray)
                breakdownList.Add(dt.Select())
            Case 15 'conversion losses
                Dim coinCodes = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value

                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                If fromDt <> "" Then params.Add(New SqlParameter("@fromDt", fromDt))
                If toDt <> "" Then params.Add(New SqlParameter("@toDt", toDt))
                If coinCodes <> "" Then params.Add(New SqlParameter("@fromCoin", coinCodes))

                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportConversionLosses", params.ToArray)
                breakdownList.Add(dt.Select())

                groupCols.AddRange(New String() {"fromCoinCode"})
                aggregateColsAvg.AddRange(New String() {"Loss %"})
            Case 16 'gas account activity
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactionFees", New SqlClient.SqlParameter() {
                                                    New SqlClient.SqlParameter("@customerID", ActiveCustomer.ID),
                                                    New SqlClient.SqlParameter("@fromDt", fromDt),
                                                    New SqlClient.SqlParameter("@toDt", CDate(toDt).AddDays(1))})
                breakdownList.Add(DT.Select())
            Case 17 'System Custody
                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetCoinBalances", Nothing)
                breakdownList.Add(DT.Select())
            Case 18 'Unknown assets
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim nftIDs = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value

                params.Add(New SqlParameter("@nftIDs", nftIDs))
                params.Add(New SqlParameter("@fromDt", fromDt))
                params.Add(New SqlParameter("@toDt", toDt))

                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetMissingWorkers", params.ToArray)
                breakdownList.Add(dt.Select())
            Case 19 'Rent & Hosting
                Dim fromDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 1).value
                Dim toDt = req.Report.creterias.FirstOrDefault(Function(x) x.id = 2).value
                Dim wallet = req.Report.creterias.FirstOrDefault(Function(x) x.id = 3).value
                If wallet <> "" Then
                    Dim temp As New List(Of Account)
                    Dim list = Split(wallet, ",").Select(Function(x) CInt(x)).ToList
                    For Each id In list
                        Dim a = ActiveCustomer.Accounts.FindAccount(id)

                        If a Is Nothing Then
                            Continue For
                        End If
                        If a.subAccount = False Then
                            temp.Add(a)
                        Else
                            temp.AddRange(ActiveCustomer.Accounts.FindParentAccount(a.ID).subAccounts)
                        End If
                    Next

                    wallet = Join(temp.Select(Function(x) x.Address).ToArray, ",")
                End If
                Dim profile = req.Report.creterias.FirstOrDefault(Function(x) x.id = 4)?.value
                Dim Offset = req.Report.creterias.FirstOrDefault(Function(x) x.id = 5)?.value
                Dim SlidingExpense = req.Report.creterias.FirstOrDefault(Function(x) x.id = 6)?.value

                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@fromDt", fromDt))
                params.Add(New SqlParameter("@toDt", toDt))
                params.Add(New SqlParameter("@walletAddress", wallet))
                If profile <> "" Then params.Add(New SqlParameter("@excludeProfiles", profile))
                params.Add(New SqlParameter("@SlidingExpense", SlidingExpense))
                params.Add(New SqlParameter("@decreseRatio", Offset))

                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportRentHosting", params.ToArray)
                breakdownList.Add(dt.Select())
            Case 20 'Stake Offer TVL
                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetReportInvestOfferTVL", params.ToArray)
                breakdownList.Add(dt.Select())
            Case 21 'User Wallets
                params.Add(New SqlParameter("@nonZeroBalance", req.Report.creterias.FirstOrDefault(Function(x) x.id = 1)?.value))
                params.Add(New SqlParameter("@onlyBB", req.Report.creterias.FirstOrDefault(Function(x) x.id = 2)?.value))
                params.Add(New SqlParameter("@onlyMpc", req.Report.creterias.FirstOrDefault(Function(x) x.id = 3)?.value))
                params.Add(New SqlParameter("@onlyReadOnly", req.Report.creterias.FirstOrDefault(Function(x) x.id = 4)?.value))

                Dim dt As DataTable = DB.ExecuteDT(CN, "spGetAllUserWallets", params.ToArray)
                breakdownList.Add(dt.Select())
        End Select



        Select Case req.responseType
            Case RunReportInput.eResponseType.CSV
                output = BuildDelimited(breakdownList, ",")
            Case RunReportInput.eResponseType.Pdf
                output = BuildPDF(breakdownList, groupCols, aggregateColsSum, aggregateColsAvg)
            Case RunReportInput.eResponseType.RawData
                output = ConvertDataset(breakdownList, groupCols, aggregateColsSum, aggregateColsAvg)
            Case RunReportInput.eResponseType.Tab
                output = BuildDelimited(breakdownList, vbTab)
            Case RunReportInput.eResponseType.Excel
                output = BuildExcel(breakdownList, dateColumn, groupCols, aggregateColsSum, aggregateColsAvg)
        End Select

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, mediaType)
        Return res
    End Function

    Friend Shared Function BuildDelimited(breakdownList As List(Of DataRow()), delimiter As String) As String
        If breakdownList.Count = 0 OrElse breakdownList(0).Count = 0 Then
            Return ""
        End If

        Dim quote As String = ""
        If delimiter = "," Then quote = """"

        Dim output As New StringBuilder
        Dim counter = 0
        For Each C As DataColumn In breakdownList(0)(0).Table.Columns
            If counter > 0 Then output.Append(delimiter)
            output.Append(quote & C.ColumnName & quote)
            counter += 1
        Next
        output.Append(vbCrLf)


        Dim listCounter = 0
        For Each list In breakdownList
            For Each R In list
                counter = 0
                For Each C As DataColumn In breakdownList(0)(0).Table.Columns
                    If counter > 0 Then output.Append(delimiter)
                    Select Case C.DataType
                        Case GetType(String), GetType(Char), GetType(Boolean), GetType(DateTime)
                            output.Append(quote & R.Item(C).ToString & quote)
                        Case Else
                            output.Append(R.Item(C).ToString)
                    End Select

                    counter += 1
                Next
                output.Append(vbCrLf)
            Next

            If listCounter > 0 Then
                output.Append(vbCrLf & vbCrLf)
            End If
            listCounter += 1
        Next

        Return output.ToString
    End Function

    Friend Shared Function BuildPDF(breakdownList As List(Of DataRow()), groupCols As List(Of String), aggregateColsSum As List(Of String), aggregateColsAvg As List(Of String)) As String
        If breakdownList.Count = 0 OrElse breakdownList(0).Count = 0 Then
            Return ""
        End If

        Dim output As New StringBuilder
        output.Append("<!doctype html><html><head><meta charset ='utf-8'><title>Export</title></head><body>")
        For Each list In breakdownList
            Dim aggregateValsSum As New Dictionary(Of String, Decimal)
            Dim aggregateValsAvg As New Dictionary(Of String, Decimal)

            If breakdownList.Count > 1 Then
                output.Append("<div style='page-break-before: always; page-break-after: always; width: 100%; text-align: center'>")
            End If

            output.Append("<table width='100%' style='width:100%;' cellpadding='0' cellspacing='0' border='0'><thead><tr>")
            For Each C As DataColumn In list(0).Table.Columns
                output.Append("<th align='left' style='font-size: 17px; line-height: 17px; border-bottom: 2px  solid black; padding: 10px;' width='45%'>" & C.ColumnName & "</th>")
            Next
            output.Append("</thead><tbody>")

            If groupCols Is Nothing OrElse groupCols.Count = 0 Then
                For Each R In list
                    output.Append("<tr>")
                    For Each C As DataColumn In list(0).Table.Columns
                        output.Append("<td align='left' valign='top' style='padding: 5px 10px; border-bottom: 1px solid #ccc;'>" & R.Item(C).ToString & "</td>")
                    Next
                    output.Append("</tr>")
                Next
            Else
                Dim currentValue As String = ""
                If list.Count > 0 Then
                    For Each C As DataColumn In list(0).Table.Columns
                        If groupCols.Contains(C.ColumnName) Then
                            currentValue &= list(0)(C).ToString
                        End If
                    Next
                End If
                For i = 0 To list.Count - 1
                    Dim nextValue As String = ""
                    If i < list.Count - 1 Then
                        For Each C As DataColumn In list(i + 1).Table.Columns
                            If groupCols.Contains(C.ColumnName) Then
                                nextValue &= list(i + 1)(C).ToString
                            End If
                        Next
                    End If

                    Dim item As DataRow = list(i)

                    Dim key As String = ""
                    For Each C As DataColumn In item.Table.Columns
                        If groupCols.Contains(C.ColumnName) Then
                            key &= item(C).ToString
                        End If
                    Next

                    output.Append("<tr>")
                    For Each C As DataColumn In item.Table.Columns
                        If groupCols.Contains(C.ColumnName) AndAlso aggregateValsSum.Count > 0 Then
                            output.Append("<td align='left' valign='top' style='padding: 5px 10px; border-bottom: 1px solid #ccc;'>&nbsp;</td>")
                        Else
                            output.Append("<td align='left' valign='top' style='padding: 5px 10px; border-bottom: 1px solid #ccc;'>" & item(C).ToString & "</td>")
                        End If
                    Next
                    output.Append("</tr>")

                    If aggregateColsSum.Count > 0 Then
                        For Each C As DataColumn In item.Table.Columns
                            If aggregateColsSum.Contains(C.ColumnName) Then
                                If aggregateValsSum.ContainsKey(C.ColumnName) Then
                                    aggregateValsSum(C.ColumnName) += Val(item(C).ToString)
                                Else
                                    aggregateValsSum.Add(C.ColumnName, Val(item(C).ToString))
                                End If
                                If aggregateColsAvg.Contains(C.ColumnName) Then
                                    If aggregateValsAvg.ContainsKey(C.ColumnName) Then
                                        aggregateValsAvg(C.ColumnName) += 1
                                    Else
                                        aggregateValsAvg.Add(C.ColumnName, 1)
                                    End If
                                End If
                            End If
                        Next
                    End If


                    If aggregateValsSum.Count > 0 Then
                        If i = list.Count - 1 OrElse nextValue <> currentValue Then
                            output.Append("<tr>")
                            For Each C As DataColumn In item.Table.Columns
                                If aggregateColsSum.Contains(C.ColumnName) Then
                                    output.Append("<th align='left' style='font-size: 15px; line-height: 17px; border-top: 2px  solid #ccc; padding: 10px 0px 10px;' width='45%'>" & aggregateValsSum(C.ColumnName) & "</th>")
                                ElseIf item.Table.Columns(0) Is C Then
                                    output.Append("<th align='left' style='font-size: 15px; line-height: 17px; border-top: 2px  solid #ccc; padding: 10px 0px 10px;' width='45%'>Total</th>")
                                Else
                                    output.Append("<th align='left' style='font-size: 15px; line-height: 17px; border-top: 2px  solid #ccc; padding: 10px 0px 10px;' width='45%'>&nbsp;</th>")
                                End If
                            Next
                            output.Append("</tr>")

                            If aggregateValsAvg.Count > 0 Then
                                output.Append("<tr>")
                                For Each C As DataColumn In item.Table.Columns
                                    If aggregateColsAvg.Contains(C.ColumnName) Then
                                        output.Append("<th align='left' style='font-size: 15px; line-height: 17px; border-top: 2px  solid #ccc; padding: 10px 0px 10px;' width='45%'>" & Math.Round(aggregateValsSum(C.ColumnName) / aggregateValsAvg(C.ColumnName), 2) & "</th>")
                                    ElseIf item.Table.Columns(0) Is C Then
                                        output.Append("<th align='left' style='font-size: 15px; line-height: 17px; border-top: 2px  solid #ccc; padding: 10px 0px 10px;' width='45%'>Avg</th>")
                                    Else
                                        output.Append("<th align='left' style='font-size: 15px; line-height: 17px; border-top: 2px  solid #ccc; padding: 10px 0px 10px;' width='45%'>&nbsp;</th>")
                                    End If
                                Next
                                output.Append("</tr>")
                            End If

                            aggregateValsSum.Clear()
                        End If
                        currentValue = nextValue
                    End If
                Next
            End If


            output.Append("</tbody></table>")
            If breakdownList.Count > 1 Then
                output.Append("</div>")
            End If
        Next
        output.Append("</body></html>")

        Dim raw = PDFGenerator.Generate(output.ToString, "", "", False, If(breakdownList(0)(0).Table.Columns.Count > 5, EvoPdf.PdfPageOrientation.Landscape, EvoPdf.PdfPageOrientation.Portrait))
        Return Convert.ToBase64String(raw)
    End Function

    Friend Shared Function BuildExcel(breakdownList As List(Of DataRow()), DateColumn As DataColumn, groupCols As List(Of String), aggregateColsSum As List(Of String), aggregateColsAvg As List(Of String)) As String
        If breakdownList.Count = 0 OrElse breakdownList(0).Count = 0 Then
            Return ""
        End If

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial
        Dim output As Byte()

        Using package = New ExcelPackage()
            For Each list In breakdownList
                Dim aggregateValsSum As New Dictionary(Of String, Decimal)
                Dim aggregateValsAvg As New Dictionary(Of String, Decimal)

                Dim title As String
                If breakdownList.Count > 0 AndAlso DateColumn IsNot Nothing Then
                    title = New DateTime(CDate(list(0).Item(DateColumn)).Year, CDate(list(0)(DateColumn)).Month, 1).ToShortDateString
                ElseIf breakdownList.Count > 1 Then
                    title = "Sheet" & package.Workbook.Worksheets.Count + 1
                Else
                    title = "Export"
                End If
                Dim sheet = package.Workbook.Worksheets.Add(title)
                Dim row As Integer = 1
                Dim col As Integer = 1

                For Each C As DataColumn In list(0).Table.Columns
                    sheet.Cells(row, col).Value = C.ColumnName
                    col += 1
                Next

                If groupCols Is Nothing OrElse groupCols.Count = 0 Then
                    For Each R In list
                        row += 1
                        col = 1
                        For Each C As DataColumn In list(0).Table.Columns
                            sheet.Cells(row, col).Value = R.Item(C).ToString
                            col += 1
                        Next
                    Next
                Else
                    Dim currentValue As String = ""
                    If list.Count > 0 Then
                        For Each C As DataColumn In list(0).Table.Columns
                            If groupCols.Contains(C.ColumnName) Then
                                currentValue &= list(0)(C).ToString
                            End If
                        Next
                    End If
                    For i = 0 To list.Count - 1
                        Dim nextValue As String = ""
                        If i < list.Count - 1 Then
                            For Each C As DataColumn In list(i + 1).Table.Columns
                                If groupCols.Contains(C.ColumnName) Then
                                    nextValue &= list(i + 1)(C).ToString
                                End If
                            Next
                        End If

                        Dim item As DataRow = list(i)

                        Dim key As String = ""
                        For Each C As DataColumn In item.Table.Columns
                            If groupCols.Contains(C.ColumnName) Then
                                key &= item(C).ToString
                            End If
                        Next

                        row += 1
                        col = 1
                        For Each C As DataColumn In item.Table.Columns
                            If groupCols.Contains(C.ColumnName) AndAlso aggregateValsSum.Count > 0 Then
                                sheet.Cells(row, col).Value = ""
                            Else
                                sheet.Cells(row, col).Value = item(C).ToString
                            End If
                            col += 1
                        Next

                        If aggregateColsSum.Count > 0 Then
                            For Each C As DataColumn In item.Table.Columns
                                If aggregateColsSum.Contains(C.ColumnName) Then
                                    If aggregateValsSum.ContainsKey(C.ColumnName) Then
                                        aggregateValsSum(C.ColumnName) += Val(item(C).ToString)
                                    Else
                                        aggregateValsSum.Add(C.ColumnName, Val(item(C).ToString))
                                    End If
                                    If aggregateColsAvg.Contains(C.ColumnName) Then
                                        If aggregateValsAvg.ContainsKey(C.ColumnName) Then
                                            aggregateValsAvg(C.ColumnName) += 1
                                        Else
                                            aggregateValsAvg.Add(C.ColumnName, 1)
                                        End If
                                    End If
                                End If
                            Next
                        End If


                        If aggregateValsSum.Count > 0 Then
                            If i = list.Count - 1 OrElse nextValue <> currentValue Then
                                row += 1
                                col = 1
                                For Each C As DataColumn In item.Table.Columns
                                    If aggregateColsSum.Contains(C.ColumnName) Then
                                        sheet.Cells(row, col).Value = aggregateValsSum(C.ColumnName)
                                    ElseIf item.Table.Columns(0) Is C Then
                                        sheet.Cells(row, col).Value = "Total"
                                    Else
                                        sheet.Cells(row, col).Value = ""
                                    End If
                                    col += 1
                                Next

                                If aggregateValsAvg.Count > 0 Then
                                    row += 1
                                    col = 1
                                    For Each C As DataColumn In item.Table.Columns
                                        If aggregateColsAvg.Contains(C.ColumnName) Then
                                            sheet.Cells(row, col).Value = Math.Round(aggregateValsSum(C.ColumnName) / aggregateValsAvg(C.ColumnName), 2)
                                        ElseIf item.Table.Columns(0) Is C Then
                                            sheet.Cells(row, col).Value = "Avg"
                                        Else
                                            sheet.Cells(row, col).Value = ""
                                        End If
                                        col += 1
                                    Next
                                End If
                                aggregateValsSum.Clear()
                            End If
                            currentValue = nextValue
                        End If

                    Next
                End If

            Next
            output = package.GetAsByteArray()
        End Using
        Return Convert.ToBase64String(output)
    End Function

    Friend Shared Function ConvertDataset(breakdownList As List(Of DataRow()), groupCols As List(Of String), aggregateColsSum As List(Of String), aggregateColsAvg As List(Of String)) As String
        Dim output As New List(Of ExportSheet)

        If breakdownList.Count = 0 OrElse breakdownList(0).Count = 0 Then
            Return ""
        End If

        Dim hiddenSumColumns As New List(Of String)
        hiddenSumColumns.AddRange(aggregateColsAvg.Where(Function(x) Not aggregateColsSum.Contains(x)))
        aggregateColsSum.AddRange(hiddenSumColumns)

        Dim serializer As New XmlSerializer(GetType(List(Of DataItem)))

        For Each list In breakdownList
            Dim aggregateValsSum As New Dictionary(Of String, Decimal)
            Dim aggregateValsAvg As New Dictionary(Of String, Decimal)

            Dim s = New ExportSheet With {.Name = "Sheet" & output.Count + 1}
            Dim cols As DataColumn()
            ReDim cols(list(0).Table.Columns.Count - 1)
            list(0).Table.Columns.CopyTo(cols, 0)
            s.Columns = cols.Select(Function(x) New ExportColumn With {.Name = x.ColumnName, .DataType = x.DataType.ToString}).ToList

            If groupCols Is Nothing OrElse groupCols.Count = 0 Then
                s.Items = list.Select(Function(x)
                                          Dim out As New ExportRow With {.Values = New List(Of ExportValue)}
                                          For Each C As DataColumn In x.Table.Columns
                                              If x(C).ToString.StartsWith("<ArrayOfDataItem") Then
                                                  Using temp = New IO.StringReader(x(C).ToString)
                                                      out.Values.Add(New ExportValue With {.ColumnName = C.ColumnName, .DataType = "Array", .Values = CType(serializer.Deserialize(temp), List(Of DataItem))})
                                                  End Using
                                              Else
                                                  out.Values.Add(New ExportValue With {.ColumnName = C.ColumnName, .DataType = C.DataType.ToString, .Value = x(C).ToString})
                                              End If
                                          Next
                                          Return out
                                      End Function).ToList
            Else
                s.Items = New List(Of ExportRow)
                Dim currentValue As String = ""
                If list.Count > 0 Then
                    For Each C As DataColumn In list(0).Table.Columns
                        If groupCols.Contains(C.ColumnName) Then
                            currentValue &= list(0)(C).ToString
                        End If
                    Next
                End If
                For i = 0 To list.Count - 1
                    Dim nextValue As String = ""
                    If i < list.Count - 1 Then
                        For Each C As DataColumn In list(i + 1).Table.Columns
                            If groupCols.Contains(C.ColumnName) Then
                                nextValue &= list(i + 1)(C).ToString
                            End If
                        Next
                    End If

                    Dim item As DataRow = list(i)

                    Dim row = New ExportRow With {.Values = New List(Of ExportValue)}
                    For Each C As DataColumn In item.Table.Columns
                        If groupCols.Contains(C.ColumnName) AndAlso aggregateValsSum.Count > 0 Then
                            row.Values.Add(New ExportValue With {.ColumnName = C.ColumnName, .DataType = "System.String", .Value = ""})
                        Else
                            If item(C).ToString.StartsWith("<ArrayOfDataItem") Then
                                Using temp = New IO.StringReader(item(C).ToString)
                                    row.Values.Add(New ExportValue With {.ColumnName = C.ColumnName, .DataType = "Array", .Values = CType(serializer.Deserialize(temp), List(Of DataItem))})
                                End Using
                            Else
                                row.Values.Add(New ExportValue With {.ColumnName = C.ColumnName, .DataType = C.DataType.ToString, .Value = item(C).ToString})
                            End If
                        End If
                    Next
                    s.Items.Add(row)

                    If aggregateColsSum.Count > 0 Then
                        For Each C As DataColumn In item.Table.Columns
                            If aggregateColsSum.Contains(C.ColumnName) Then
                                If aggregateValsSum.ContainsKey(C.ColumnName) Then
                                    aggregateValsSum(C.ColumnName) += Val(item(C).ToString)
                                Else
                                    aggregateValsSum.Add(C.ColumnName, Val(item(C).ToString))
                                End If
                                If aggregateColsAvg.Contains(C.ColumnName) Then
                                    If aggregateValsAvg.ContainsKey(C.ColumnName) Then
                                        aggregateValsAvg(C.ColumnName) += 1
                                    Else
                                        aggregateValsAvg.Add(C.ColumnName, 1)
                                    End If
                                End If
                            End If
                        Next
                    End If

                    If aggregateValsSum.Count > 0 Then
                        If i = list.Count - 1 OrElse nextValue <> currentValue Then
                            Dim gRow = New ExportRow With {.Values = New List(Of ExportValue), .Type = eExportRowType.Footer}
                            Dim sumColumnFound As Boolean = False
                            For Each C As DataColumn In item.Table.Columns
                                If aggregateColsSum.Contains(C.ColumnName) AndAlso hiddenSumColumns.Contains(C.ColumnName) = False Then
                                    gRow.Values.Add(New ExportValue With {.ColumnName = C.ColumnName, .DataType = C.DataType.ToString, .Value = aggregateValsSum(C.ColumnName)})
                                    sumColumnFound = True
                                Else
                                    gRow.Values.Add(New ExportValue With {.ColumnName = C.ColumnName, .DataType = "System.String", .Value = ""})
                                End If
                            Next
                            If gRow.Values(0).Value = "" Then gRow.Values(0).Value = "Total"
                            If sumColumnFound Then
                                s.Items.Add(gRow)
                            End If

                            If aggregateValsAvg.Count > 0 Then
                                gRow = New ExportRow With {.Values = New List(Of ExportValue), .Type = eExportRowType.Footer}
                                For Each C As DataColumn In item.Table.Columns
                                    If aggregateColsAvg.Contains(C.ColumnName) Then
                                        gRow.Values.Add(New ExportValue With {.ColumnName = C.ColumnName, .DataType = C.DataType.ToString, .Value = Math.Round(aggregateValsSum(C.ColumnName) / aggregateValsAvg(C.ColumnName), 2)})
                                    Else
                                        gRow.Values.Add(New ExportValue With {.ColumnName = C.ColumnName, .DataType = "System.String", .Value = ""})
                                    End If
                                Next
                                If gRow.Values(0).Value = "" Then gRow.Values(0).Value = "Avg"
                                s.Items.Add(gRow)
                            End If

                            aggregateValsSum.Clear()
                        End If
                        currentValue = nextValue
                    End If
                Next
            End If
            output.Add(s)
        Next


        Return Newtonsoft.Json.JsonConvert.SerializeObject(output)
    End Function

    Public Class ExportResult
        Public Property columns As New List(Of ExportColumn)
        Public Property categories As New List(Of String)
        Public Property incomeRows As New List(Of ExportRowEx)
        Public Property expenseRows As New List(Of ExportRowEx)
        Public Property netRows As New List(Of ExportRowEx)
    End Class

    Public Class ExportSheet
        Public Property Name As String
        Public Property Columns As List(Of ExportColumn)
        Public Property Items As List(Of ExportRow)
    End Class
    Public Class ExportColumn
        Public Property Name As String
        Public Property DataType As String
    End Class
    Public Class ExportRow
        Public Property Values As List(Of ExportValue)
        Public Property Type As eExportRowType
    End Class
    Public Class ExportRowEx
        Inherits ExportRow
        Public Property Category As String
        Public Property Rows As List(Of ExportRowEx)
        Public Property dataID1 As Integer
        Public Property dataName1 As String
        Public Property dataID2 As Integer
        Public Property dataName2 As String
        Public Property chartLegendName As String
    End Class
    Public Class ExportValue
        Public Property ColumnName As String
        Public Property Value As String
        Public Property Values As List(Of DataItem)
        Public Property DataType As String
    End Class

    Public Enum eExportRowType
        Data = 0
        Header = 1
        Footer = 2
        Category = 3
    End Enum

    Private Shared Function PandLcontentV2(DS As DataSet, dtFrom As DateTime, dtTo As DateTime, breakdown As Integer) As String
        DS.Tables(0).TableName = "Income"
        DS.Tables(1).TableName = "Expense"
        DS.Tables(2).TableName = "Withdraw"
        DS.Tables(3).TableName = "Breakdown"

        'Dim output = (columns:=New List(Of ExportColumn),
        '            categories:=New List(Of String),
        '            incomeRows:=New List(Of ExportRowEx),
        '            expenseRows:=New List(Of ExportRowEx),
        '            netRows:=New List(Of ExportRowEx))
        Dim output As New ExportResult

        If breakdown > 0 Then
            Dim totalsI As New Dictionary(Of String, Decimal)
            Dim totalsE As New Dictionary(Of String, Decimal)
            Dim totalsW As New Dictionary(Of String, Decimal)
            Dim totalCat As Dictionary(Of String, Decimal)
            output.categories = DS.Tables("Income").Select("", "cat").Select(Function(x) x("cat").ToString).Distinct.ToList
            Dim vendors As List(Of String) = DS.Tables("Expense").Select("", "cat").Select(Function(x) x("cat").ToString).Distinct.ToList
            Dim banks As List(Of String) = DS.Tables("Withdraw").Select("", "cat").Select(Function(x) x("cat").ToString).Distinct.ToList
            Dim catRows As Dictionary(Of String, List(Of DataRow))

            output.columns.Add(New ExportColumn With {.Name = "Name", .DataType = GetType(Decimal).ToString})
            Dim dt As DateTime = dtFrom
            If breakdown = 1 Then 'monthly
                Do While dt < dtTo
                    output.columns.Add(New ExportColumn With {.Name = Year(dt) & "-" & Month(dt), .DataType = GetType(Decimal).ToString})
                    dt = DateAdd(DateInterval.Month, 1, dt)
                Loop
            ElseIf breakdown = 2 Then 'quaterly
                Dim ids As New HashSet(Of Integer)
                Do While dt < dtTo
                    Dim q = Convert.ToInt16((dt.Month - 1) / 3) + 1
                    If ids.Contains(q) = False Then
                        output.columns.Add(New ExportColumn With {.Name = Year(dt) & "-" & q, .DataType = GetType(Decimal).ToString})
                        ids.Add(q)
                    End If
                    dt = DateAdd(DateInterval.Month, 1, dt)
                Loop
            ElseIf breakdown = 3 Then 'daily
                Do While dt < dtTo
                    output.columns.Add(New ExportColumn With {.Name = Month(dt) & "-" & Day(dt), .DataType = GetType(Decimal).ToString})
                    dt = DateAdd(DateInterval.Day, 1, dt)
                Loop
            End If

            output.columns.Add(New ExportColumn With {.Name = "Total", .DataType = GetType(Decimal).ToString})

            For Each cat In output.categories
                Dim row As New ExportRowEx With {.Type = eExportRowType.Category, .Category = cat, .Values = New List(Of ExportValue), .Rows = New List(Of ExportRowEx)}
                output.incomeRows.Add(row)
                row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = cat})

                totalCat = New Dictionary(Of String, Decimal)
                catRows = New Dictionary(Of String, List(Of DataRow))
                For Each c In output.columns
                    If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                        Dim rows = DS.Tables("Income").Select("cat = '" & cat.Replace("'", "''") & "' and y = " & Split(c.Name, "-")(0) & " and m = " & Split(c.Name, "-")(1))
                        Dim value As Decimal = 0
                        If rows.Count > 0 Then
                            value = rows.Sum(Function(x) Val(x("amount")))
                        End If
                        row.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = value})
                        If totalsI.ContainsKey(c.Name) Then
                            totalsI(c.Name) += value
                        Else
                            totalsI(c.Name) = value
                        End If
                        If totalCat.ContainsKey(c.Name & cat) Then
                            totalCat(c.Name & cat) += value
                        Else
                            totalCat(c.Name & cat) = value
                        End If

                        catRows.Add(c.Name, DS.Tables("Breakdown").Select("expense=0 and cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "' and y = " & Split(c.Name, "-")(0) & " and m = " & Split(c.Name, "-")(1), "cat").ToList)
                    ElseIf c.Name = "Total" Then
                        row.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalCat.Values.ToList.Sum})
                    End If
                Next


                'expand inner categories
                Dim tempLists As New List(Of DataRow)
                For Each item In catRows.Values
                    tempLists.AddRange(item)
                Next
                Dim vendorList = tempLists.Select(Function(x) x("pid").ToString & "||" & x("pname").ToString & "||" & x("aid").ToString & "||" & x("aname").ToString).Distinct.ToList
                'vendorList.Sort()

                If vendorList.Count > 1 Then
                    Dim row2 As ExportRowEx
                    For Each vRaw In vendorList
                        row2 = New ExportRowEx With {.Type = eExportRowType.Category, .Category = cat, .Values = New List(Of ExportValue)}
                        Dim parts = Split(vRaw, "||")
                        Dim pID = parts(0)
                        Dim pName = parts(1)
                        Dim aID = parts(2)
                        Dim aName = parts(3)

                        row2.dataID1 = pID
                        row2.dataName1 = pName
                        row2.dataID2 = aID
                        row2.dataName2 = aName
                        row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = pName & " " & aName})

                        row.Rows.Add(row2)

                        For Each c In output.columns
                            If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                                Dim rowsB = catRows(c.Name).Where(Function(x) x("pid") = pID AndAlso x("aid") = aID)
                                If rowsB.Count > 0 Then
                                    row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = rowsB(0)("amount")})
                                Else
                                    row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = 0})
                                End If
                            ElseIf c.Name = "Total" Then
                                Dim amount = DS.Tables("Breakdown").Select("expense=0 and cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "' and pid = " & pID & " and aid = " & aID).Sum(Function(x) Val(x("amount").ToString))
                                row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = amount})
                            End If
                        Next
                    Next

                    row2 = New ExportRowEx With {.Category = cat, .Type = eExportRowType.Footer, .Values = New List(Of ExportValue), .Rows = New List(Of ExportRowEx)}
                    row.Rows.Add(row2)
                    'output.incomeRows.Add(row)
                    row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & cat})
                    For Each c In output.columns
                        If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                            row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalCat(c.Name & cat)})
                        ElseIf c.Name = "Total" Then
                            row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalCat.Values.ToList.Sum})
                        End If
                    Next
                Else
                    row.Type = eExportRowType.Data
                End If

            Next

            Dim iRow = New ExportRowEx With {.Type = eExportRowType.Footer, .Values = New List(Of ExportValue), .chartLegendName = "Income"}
            output.incomeRows.Add(iRow)
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Total Income")})

            For Each c In output.columns
                If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                    Dim value As Decimal
                    totalsI.TryGetValue(c.Name, value)
                    iRow.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = value})
                ElseIf c.Name = "Total" Then
                    iRow.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalsI.Values.ToList.Sum})
                End If
            Next


            'EXPENSE
            For Each cat In vendors
                Dim R = DS.Tables("Expense").Select("cat = '" & cat.Replace("'", "''") & "'")(0)

                Dim catText As String
                If R("catID") > 0 OrElse R("cat").ToString.StartsWith("_") Then
                    catText = R("cat")
                Else
                    catText = cat
                End If

                Dim row As New ExportRowEx With {.Type = eExportRowType.Category, .Category = catText, .Values = New List(Of ExportValue), .Rows = New List(Of ExportRowEx)}
                output.expenseRows.Add(row)
                row.dataID1 = R("pid")
                row.dataID2 = R("aid")
                row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = catText})

                totalCat = New Dictionary(Of String, Decimal)
                catRows = New Dictionary(Of String, List(Of DataRow))
                For Each c In output.columns
                    If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                        Dim rows = DS.Tables("Expense").Select("cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "' and y = " & Split(c.Name, "-")(0) & " and m = " & Split(c.Name, "-")(1))
                        Dim value As Decimal = 0
                        If rows.Count > 0 Then
                            value = rows.Sum(Function(x) Val(x("amount")))
                        End If

                        row.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = value})

                        If totalsE.ContainsKey(c.Name) Then
                            totalsE(c.Name) += value
                        Else
                            totalsE(c.Name) = value
                        End If
                        If totalCat.ContainsKey(c.Name & cat) Then
                            totalCat(c.Name & cat) += value
                        Else
                            totalCat(c.Name & cat) = value
                        End If

                        If cat = "uncategorized" Then
                            catRows.Add(c.Name, DS.Tables("Breakdown").Select("expense=1 and cat = '' and y = " & Split(c.Name, "-")(0) & " and m = " & Split(c.Name, "-")(1), "cat").ToList)
                        Else
                            catRows.Add(c.Name, DS.Tables("Breakdown").Select("expense=1 and cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "' and y = " & Split(c.Name, "-")(0) & " and m = " & Split(c.Name, "-")(1), "cat").ToList)
                        End If
                    ElseIf c.Name = "Total" Then
                        row.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalCat.Values.ToList.Sum})
                    End If
                Next

                'expand inner categories
                Dim tempLists As New List(Of DataRow)
                For Each item In catRows.Values
                    tempLists.AddRange(item)
                Next
                Dim vendorList = tempLists.Select(Function(x) x("pid").ToString & "||" & x("pname").ToString & "||" & x("aid").ToString & "||" & x("aname").ToString).Distinct.ToList
                'vendorList.Sort()
                Dim row2 As ExportRowEx
                For Each vRaw In vendorList
                    row2 = New ExportRowEx With {.Category = catText, .Values = New List(Of ExportValue)}
                    Dim parts = Split(vRaw, "||")
                    Dim pID = parts(0)
                    Dim pName = parts(1)
                    Dim aID = parts(2)
                    Dim aName = parts(3)

                    row2.dataID1 = pID
                    row2.dataName1 = pName
                    row2.dataID2 = aID
                    row2.dataName2 = aName
                    row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = pName & " " & aName})
                    row.Rows.Add(row2)

                    For Each c In output.columns
                        If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                            Dim rowsB = catRows(c.Name).Where(Function(x) x("pid") = pID AndAlso x("aid") = aID AndAlso x("pname") = pName)

                            If rowsB.Count > 0 Then
                                row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = rowsB(0)("amount")})
                            Else
                                row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = 0})
                            End If
                        ElseIf c.Name = "Total" Then
                            Dim amount = DS.Tables("Breakdown").Select("expense=1 and (catId=-1 or cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "') and pid = " & pID & " and aid = " & aID).Sum(Function(x) Val(x("amount").ToString))
                            row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = amount})
                        End If
                    Next
                Next

                If catText <> "" Then
                    row2 = New ExportRowEx With {.Category = catText, .Type = eExportRowType.Footer, .Values = New List(Of ExportValue), .Rows = New List(Of ExportRowEx)}
                    row.Rows.Add(row2)
                    'output.expenseRows.Add(row2)
                    row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & catText})
                    For Each c In output.columns
                        If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                            row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalCat(c.Name & catText)})
                        ElseIf c.Name = "Total" Then
                            row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalCat.Values.ToList.Sum})
                        End If
                    Next
                End If
            Next

            iRow = New ExportRowEx With {.Type = eExportRowType.Footer, .Values = New List(Of ExportValue), .chartLegendName = "Expense"}
            output.expenseRows.Add(iRow)
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = "Total Expense"})

            For Each c In output.columns
                If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                    Dim value As Decimal
                    totalsE.TryGetValue(c.Name, value)
                    iRow.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = value})
                ElseIf c.Name = "Total" Then
                    iRow.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalsE.Values.ToList.Sum})
                End If
            Next

            iRow = New ExportRowEx With {.Type = eExportRowType.Footer, .Values = New List(Of ExportValue), .chartLegendName = "Profit"}
            output.netRows.Add(iRow)
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = "Gross Profit"})

            For Each c In output.columns
                If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                    Dim valueI As Decimal, valueE As Decimal
                    totalsI.TryGetValue(c.Name, valueI)
                    totalsE.TryGetValue(c.Name, valueE)
                    iRow.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = valueI - valueE})
                ElseIf c.Name = "Total" Then
                    iRow.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalsI.Values.ToList.Sum - totalsE.Values.ToList.Sum})
                End If
            Next


            'WITDHRAW / BANK TRANSFERS
            For Each cat In banks
                Dim R = DS.Tables("Withdraw").Select("cat = '" & cat.Replace("'", "''") & "'")(0)

                Dim catText As String
                If R("catID") > 0 OrElse R("cat").ToString.StartsWith("_") Then
                    catText = R("cat")
                Else
                    catText = cat
                End If

                Dim row As New ExportRowEx With {.Type = eExportRowType.Category, .Category = catText, .Values = New List(Of ExportValue), .Rows = New List(Of ExportRowEx)}
                output.netRows.Add(row)
                row.dataID1 = R("pid")
                row.dataID2 = R("aid")
                row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = catText})

                totalCat = New Dictionary(Of String, Decimal)
                catRows = New Dictionary(Of String, List(Of DataRow))
                For Each c In output.columns
                    If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                        Dim rows = DS.Tables("Withdraw").Select("cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "' and y = " & Split(c.Name, "-")(0) & " and m = " & Split(c.Name, "-")(1))
                        Dim value As Decimal = 0
                        If rows.Count > 0 Then
                            value = rows.Sum(Function(x) Val(x("amount")))
                        End If

                        row.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = value})

                        If totalsW.ContainsKey(c.Name) Then
                            totalsW(c.Name) += value
                        Else
                            totalsW(c.Name) = value
                        End If
                        If totalCat.ContainsKey(c.Name & cat) Then
                            totalCat(c.Name & cat) += value
                        Else
                            totalCat(c.Name & cat) = value
                        End If

                        If cat = "uncategorized" Then
                            catRows.Add(c.Name, DS.Tables("Breakdown").Select("expense=2 and cat = '' and y = " & Split(c.Name, "-")(0) & " and m = " & Split(c.Name, "-")(1), "cat").ToList)
                        Else
                            catRows.Add(c.Name, DS.Tables("Breakdown").Select("expense=2 and cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "' and y = " & Split(c.Name, "-")(0) & " and m = " & Split(c.Name, "-")(1), "cat").ToList)
                        End If
                    ElseIf c.Name = "Total" Then
                        row.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalCat.Values.ToList.Sum})
                    End If
                Next

                'expand inner categories
                Dim tempLists As New List(Of DataRow)
                For Each item In catRows.Values
                    tempLists.AddRange(item)
                Next
                Dim vendorList = tempLists.Select(Function(x) x("pid").ToString & "||" & x("pname").ToString & "||" & x("aid").ToString & "||" & x("aname").ToString).Distinct.ToList
                'vendorList.Sort()
                Dim row2 As ExportRowEx
                For Each vRaw In vendorList
                    row2 = New ExportRowEx With {.Category = catText, .Values = New List(Of ExportValue)}
                    Dim parts = Split(vRaw, "||")
                    Dim pID = parts(0)
                    Dim pName = parts(1)
                    Dim aID = parts(2)
                    Dim aName = parts(3)

                    row2.dataID1 = pID
                    row2.dataName1 = pName
                    row2.dataID2 = aID
                    row2.dataName2 = aName
                    row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = pName & " " & aName})
                    row.Rows.Add(row2)

                    For Each c In output.columns
                        If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                            Dim rowsB = catRows(c.Name).Where(Function(x) x("pid") = pID AndAlso x("aid") = aID AndAlso x("pname") = pName)

                            If rowsB.Count > 0 Then
                                row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = rowsB(0)("amount")})
                            Else
                                row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = 0})
                            End If
                        ElseIf c.Name = "Total" Then
                            Dim amount = DS.Tables("Breakdown").Select("expense=2 and (catId=-1 or cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "') and pid = " & pID & " and aid = " & aID).Sum(Function(x) Val(x("amount").ToString))
                            row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = amount})
                        End If
                    Next
                Next

                If catText <> "" Then
                    row2 = New ExportRowEx With {.Category = catText, .Type = eExportRowType.Footer, .Values = New List(Of ExportValue), .Rows = New List(Of ExportRowEx)}
                    row.Rows.Add(row2)
                    'output.expenseRows.Add(row2)
                    row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & cat})
                    For Each c In output.columns
                        If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                            row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalCat(c.Name & cat)})
                        ElseIf c.Name = "Total" Then
                            row2.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalCat.Values.ToList.Sum})
                        End If
                    Next
                End If
            Next

            iRow = New ExportRowEx With {.Type = eExportRowType.Footer, .Values = New List(Of ExportValue)}
            output.netRows.Add(iRow)
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = "Total Withdraw"})

            For Each c In output.columns
                If c.Name <> "Total" AndAlso c.Name <> "Name" Then
                    Dim value As Decimal
                    totalsW.TryGetValue(c.Name, value)
                    iRow.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = value})
                ElseIf c.Name = "Total" Then
                    iRow.Values.Add(New ExportValue With {.ColumnName = c.Name, .DataType = GetType(Decimal).ToString, .Value = totalsW.Values.ToList.Sum})
                End If
            Next

        Else
            output.columns.Add(New ExportColumn With {.Name = "Name", .DataType = GetType(Decimal).ToString})
            output.columns.Add(New ExportColumn With {.Name = "Amount", .DataType = GetType(Decimal).ToString})

            Dim totalCat As New Dictionary(Of String, Decimal)

            For Each R As DataRow In DS.Tables("Income").Rows
                Dim dataID As String = ""
                Dim rowsB = DS.Tables("Breakdown").Select("expense=0 and catid <>-2 and cat = '" & R("cat").ToString.Replace("'", "''") & "'", "cat")

                Dim row As New ExportRowEx With {.Type = eExportRowType.Category, .Category = If(R("catid") > 0, R("cat"), ""), .Values = New List(Of ExportValue), .Rows = New List(Of ExportRowEx)}
                output.incomeRows.Add(row)

                If totalCat.ContainsKey(R("cat")) Then
                    totalCat(R("cat")) += R("amount")
                Else
                    totalCat(R("cat")) = R("amount")
                End If

                If rowsB.Count > 0 Then
                    For Each r2 In rowsB
                        Dim row2 = New ExportRowEx With {.Category = R("cat"), .Values = New List(Of ExportValue)}
                        row2.dataID1 = r2("pid")
                        row2.dataName1 = r2("pname").ToString
                        row2.dataID2 = r2("aid")
                        row2.dataName2 = r2("aname").ToString
                        row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = r2("cat")}) 'If(r2("catID") > 0, r2("cat"), r2("pname").ToString & " " & r2("aname").ToString)})
                        row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = r2("amount")})

                        row.Rows.Add(row2)
                    Next

                    row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & R("cat")})
                    row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = (totalCat(R("cat")))})
                End If
            Next
            Dim totalIncome As Decimal = totalCat.Values.Sum()

            Dim iRow = New ExportRowEx With {.Type = eExportRowType.Footer, .Values = New List(Of ExportValue)}
            output.incomeRows.Add(iRow)
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Total Income")})
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = totalIncome})


            'Expense
            totalCat = New Dictionary(Of String, Decimal)
            For Each R As DataRow In DS.Tables("Expense").Rows
                Dim rowsB As DataRow() = Nothing
                Dim cat As String = ""
                Dim amount As String = ""
                Dim dataID As String = ""

                rowsB = DS.Tables("Breakdown").Select("expense=1 and catId<>-1 and pid = " & R("pid") & " and aid = " & R("aid") & " and cat = '" & R("cat").ToString.Replace("'", "''") & "'", "cat")
                cat = R("cat")
                amount = reportCurrencyFormat(R("amount"))

                If totalCat.ContainsKey(R("cat")) Then
                    totalCat(R("cat") & R("pid") & R("aid")) += R("amount")
                Else
                    totalCat(R("cat") & R("pid") & R("aid")) = R("amount")
                End If

                Dim row As New ExportRowEx With {.Category = cat, .Values = New List(Of ExportValue), .Rows = New List(Of ExportRowEx)}
                output.expenseRows.Add(row)
                row.dataID1 = R("pid")
                row.dataID2 = R("aid")

                If rowsB IsNot Nothing AndAlso rowsB.Count > 0 Then
                    For Each r2 In rowsB
                        Dim row2 = New ExportRowEx With {.Category = R("cat"), .Values = New List(Of ExportValue)}
                        row2.dataID1 = R("pid")
                        row2.dataName1 = r2("pname").ToString
                        row2.dataID2 = R("aid")
                        row2.dataName2 = r2("aname").ToString
                        row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = r2("pname").ToString & " " & r2("aname").ToString})
                        row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = r2("amount")})

                        row.Rows.Add(row2)
                    Next

                    row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & R("cat")})
                    row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = (totalCat(R("cat") & R("pid") & R("aid")))})
                Else
                    row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = cat})
                    row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = R("amount")})
                End If

            Next
            Dim totalExpense As Decimal = totalCat.Values.Sum

            iRow = New ExportRowEx With {.Type = eExportRowType.Footer, .Values = New List(Of ExportValue)}
            output.expenseRows.Add(iRow)
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = "Total Expense"})
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = totalExpense})

            iRow = New ExportRowEx With {.Type = eExportRowType.Footer, .Values = New List(Of ExportValue)}
            output.netRows.Add(iRow)
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = "Gross Profit"})
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = totalIncome - totalExpense})

            'WITDHRAW / BANK TRANSFERS 
            totalCat = New Dictionary(Of String, Decimal)
            For Each R As DataRow In DS.Tables("Withdraw").Rows
                Dim rowsB As DataRow() = Nothing
                Dim cat As String = ""
                Dim amount As String = ""
                Dim dataID As String = ""

                rowsB = DS.Tables("Breakdown").Select("expense=2 and catId<>-1 and pid = " & R("pid") & " and aid = " & R("aid") & " and cat = '" & R("cat").ToString.Replace("'", "''") & "'", "cat")
                cat = R("cat")
                amount = reportCurrencyFormat(R("amount"))

                If totalCat.ContainsKey(R("cat")) Then
                    totalCat(R("cat") & R("pid") & R("aid")) += R("amount")
                Else
                    totalCat(R("cat") & R("pid") & R("aid")) = R("amount")
                End If

                Dim row As New ExportRowEx With {.Category = cat, .Values = New List(Of ExportValue), .Rows = New List(Of ExportRowEx)}
                output.netRows.Add(row)
                row.dataID1 = R("pid")
                row.dataID2 = R("aid")

                If rowsB IsNot Nothing AndAlso rowsB.Count > 0 Then
                    For Each r2 In rowsB
                        Dim row2 = New ExportRowEx With {.Category = R("cat"), .Values = New List(Of ExportValue)}
                        row2.dataID1 = R("pid")
                        row2.dataName1 = r2("pname").ToString
                        row2.dataID2 = R("aid")
                        row2.dataName2 = r2("aname").ToString
                        row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = r2("pname").ToString & " " & r2("aname").ToString})
                        row2.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = r2("amount")})

                        row.Rows.Add(row2)
                    Next

                    row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & R("cat")})
                    row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = (totalCat(R("cat") & R("pid") & R("aid")))})
                Else
                    row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = cat})
                    row.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = R("amount")})
                End If

            Next
            Dim totalWithdraw As Decimal = totalCat.Values.Sum

            iRow = New ExportRowEx With {.Type = eExportRowType.Footer, .Values = New List(Of ExportValue)}
            output.netRows.Add(iRow)
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(String).ToString, .Value = "Total Withdraw"})
            iRow.Values.Add(New ExportValue With {.ColumnName = "", .DataType = GetType(Decimal).ToString, .Value = totalWithdraw})
        End If


        Return Newtonsoft.Json.JsonConvert.SerializeObject(output)
    End Function

    Private Shared Function PandLcontent(fromDt As String, toDt As String, wallet As String, monthlyBreakdown As Boolean) As String
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim dtFrom As DateTime
        Dim dtTo As DateTime
        If fromDt <> "" Then
            dtFrom = fromDt
        Else
            dtFrom = "1/1/" & Year(Now)
        End If
        If toDt <> "" Then
            dtTo = toDt
        Else
            dtTo = Today
        End If

        Dim entryWallet = SessionBasket.CurrentVisitor?.ActiveCustomer?.EntryWallet.Address
        Dim targetWalletAddress As String = ""
        If wallet <> "" AndAlso wallet <> "0" Then
            targetWalletAddress = wallet
        End If
        'If targetWalletAddress = "" Then targetWalletAddress = entryWallet

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@walletAddress", targetWalletAddress))
        params.Add(New SqlParameter("@fromDt", dtFrom))
        params.Add(New SqlParameter("@toDt", dtTo))
        If monthlyBreakdown Then
            params.Add(New SqlParameter("@breakdown", 1))
        End If

        Dim DS As DataSet = DB.ExecuteDS(CN, "spGetPandL", params.ToArray)
        DS.Tables(0).TableName = "Income"
        DS.Tables(1).TableName = "Expense"
        DS.Tables(2).TableName = "Breakdown"

        Dim html As New StringBuilder

        If monthlyBreakdown Then
            Dim columns As New List(Of String)
            Dim totalsI As New Dictionary(Of String, Decimal)
            Dim totalsE As New Dictionary(Of String, Decimal)
            Dim totalCat As Dictionary(Of String, Decimal)
            Dim categories As List(Of String) = DS.Tables(0).Select("").Select(Function(x) x("cat").ToString).Distinct.ToList
            Dim vendors As List(Of String) = DS.Tables(1).Select("").Select(Function(x) x("cat").ToString).Distinct.ToList
            Dim catRows As Dictionary(Of String, List(Of DataRow))
            Dim rowCounter As Integer = 1

            Dim dt As DateTime = dtFrom
            Dim counter As Integer = 0
            Dim cCount As Integer = 0
            Do While dt < dtTo
                columns.Add(Year(dt) & "-" & Month(dt))
                dt = DateAdd(DateInterval.Month, 1, dt)
            Loop
            columns.Add("Total")


            html.Append("<div class='grid_regular db-i fl cb w100 borderRadius shadow-normal mb-5'>")
            html.Append("<div class='stickytable_wrp fl cb'>")

            html.Append("<table class='trans_fin styled modv3 nostrip collapsible no-h noAction'>")

            html.Append("<thead>")
            html.Append("<tr><th>&nbsp;</th>")
            For Each c In columns
                html.Append("<th>" & c & "</th>")
            Next
            html.Append("</tr>")
            html.Append("</thead>")

            counter = categories.Count
            cCount = columns.Count
            html.Append("<tbody>")
            html.Append("<tr class='no-h'><th class='t-6 pt30 bb-0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Incomes") & "</th><td class='bb-0' colspan='" & cCount & "'></td></tr>")


            For Each cat In categories
                totalCat = New Dictionary(Of String, Decimal)
                catRows = New Dictionary(Of String, List(Of DataRow))
                html.Append("<tr data-id='" & rowCounter & "'  onclick=""tableCollapseRow(this,'" & rowCounter & "')""><th>" & cat & "</th>")
                For Each c In columns
                    If c <> "Total" Then
                        Dim rows = DS.Tables(0).Select("cat = '" & cat.Replace("'", "''") & "' and y = " & Split(c, "-")(0) & " and m = " & Split(c, "-")(1))
                        Dim value As Decimal = 0
                        If rows.Count > 0 Then
                            value = rows(0)("amount")
                        End If
                        html.Append("<td>" & reportCurrencyFormat(value) & "</td>")
                        If totalsI.ContainsKey(c) Then
                            totalsI(c) += value
                        Else
                            totalsI(c) = value
                        End If
                        If totalCat.ContainsKey(c & cat) Then
                            totalCat(c & cat) += value
                        Else
                            totalCat(c & cat) = value
                        End If

                        catRows.Add(c, DS.Tables("Breakdown").Select("(catId=-1 or cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "') and y = " & Split(c, "-")(0) & " and m = " & Split(c, "-")(1)).ToList)
                    Else
                        html.Append("<td class='t-6'>" & reportCurrencyFormat(totalsI.Values.ToList.Sum) & "</td>")
                    End If
                Next
                html.Append("</tr>")

                'expand inner categories
                Dim tempLists As New List(Of DataRow)
                For Each item In catRows.Values
                    tempLists.AddRange(item)
                Next
                Dim vendorList = tempLists.Select(Function(x) x("pid").ToString & "||" & x("pname").ToString & "||" & x("aid").ToString & "||" & x("aname").ToString).Distinct.ToList
                vendorList.Sort()

                For Each vRaw In vendorList
                    Dim parts = Split(vRaw, "||")
                    Dim pID = parts(0)
                    Dim pName = parts(1)
                    Dim aID = parts(2)
                    Dim aName = parts(3)

                    html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th><a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-pid='" & pID & "' class='trans_fin_colgname t-4'>" & pName & "</a><a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgsubname t-4' data-aid='" & aID & "'>" & aName & "</a></th>")
                    For Each c In columns
                        If c <> "Total" Then
                            Dim rowsB = catRows(c).Where(Function(x) x("pid") = pID AndAlso x("aid") = aID)
                            If rowsB.Count > 0 Then
                                html.Append("<td>" & reportCurrencyFormat(rowsB(0)("amount")) & "</td>")
                            Else
                                html.Append("<td>" & reportCurrencyFormat(0) & "</td>")
                            End If
                        Else
                            Dim amount = DS.Tables("Breakdown").Select("(catId=-1 or cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "') and pid = " & pID & " and aid = " & aID).Sum(Function(x) Val(x("amount").ToString))
                            html.Append("<td class='t-6'>" & reportCurrencyFormat(amount) & "</td>")
                        End If
                    Next
                    html.Append("</tr>")
                Next

                html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th class='t-6 bb-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & cat & "</th>")
                For Each c In columns
                    If c <> "Total" Then
                        html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalCat(c & cat)) & "</td>")
                    Else
                        html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalCat.Values.ToList.Sum) & "</td>")
                    End If
                Next
                html.Append("</tr>")

                rowCounter += 1
            Next

            html.Append("<tr><th class='bb-1 t-6'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & "</th>")
            For Each c In columns
                If c <> "Total" Then
                    Dim value As Decimal
                    totalsI.TryGetValue(c, value)
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(value) & "</td>")
                Else
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalsI.Values.ToList.Sum) & "</td>")
                End If
            Next
            html.Append("</tr>")


            'EXPENSE
            html.Append("<tr class='no-h'><th class='pt30 t-6 bb-0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Expenses") & "</th><td class='bb-0' colspan='" & cCount & "'></td></tr>")
            For Each cat In vendors
                Dim R = DS.Tables(1).Select("cat = '" & cat.Replace("'", "''") & "'")(0)

                Dim catText As String
                Dim dataID As String = ""
                If R("pid") > 0 AndAlso R("aid") > 0 Then
                    catText = "<a data-aid='" & R("aid") & "' data-pid='" & R("pid") & "'>" & cat & "</a>"
                ElseIf R("aid") > 0 Then
                    catText = "<a data-aid='" & R("aid") & "'>" & cat & "</a>"
                ElseIf R("pid") > 0 Then
                    catText = "<a data-pid='" & R("pid") & "'>" & cat & "</a>"
                Else
                    catText = R("cat")
                    dataID = "data-id='" & rowCounter & "' onclick=""tableCollapseRow(this,'" & rowCounter & "')"""
                End If

                totalCat = New Dictionary(Of String, Decimal)
                catRows = New Dictionary(Of String, List(Of DataRow))
                html.Append("<tr " & dataID & "><th>" & catText & "</th>")
                For Each c In columns
                    If c <> "Total" Then
                        Dim rows = DS.Tables(1).Select("cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "' and y = " & Split(c, "-")(0) & " and m = " & Split(c, "-")(1))
                        Dim value As Decimal = 0
                        If rows.Count > 0 Then
                            value = rows(0)("amount")
                        End If

                        If R("pid") > 0 AndAlso R("aid") > 0 Then
                            catText = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "' data-pid='" & R("pid") & "' data-from='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1) & "' data-to='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1).AddMonths(1).AddDays(-1) & "'>" & reportCurrencyFormat(value) & "</a>"
                        ElseIf R("aid") > 0 Then
                            catText = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "' data-from='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1) & "' data-to='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1).AddMonths(1).AddDays(-1) & "'>" & reportCurrencyFormat(value) & "</a>"
                        ElseIf R("pid") > 0 Then
                            catText = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-pid='" & R("pid") & "' data-from='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1) & "' data-to='" & New DateTime(Split(c, "-")(0), Split(c, "-")(1), 1).AddMonths(1).AddDays(-1) & "'>" & reportCurrencyFormat(value) & "</a>"
                        Else
                            catText = reportCurrencyFormat(value)
                        End If

                        html.Append("<td>" & catText & "</a></td>")
                        If totalsE.ContainsKey(c) Then
                            totalsE(c) += value
                        Else
                            totalsE(c) = value
                        End If
                        If totalCat.ContainsKey(c & cat) Then
                            totalCat(c & cat) += value
                        Else
                            totalCat(c & cat) = value
                        End If

                        If cat = "uncategorized" Then
                            catRows.Add(c, DS.Tables("Breakdown").Select("catId = -2 and y = " & Split(c, "-")(0) & " and m = " & Split(c, "-")(1)).ToList)
                        Else
                            catRows.Add(c, DS.Tables("Breakdown").Select("cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "' and y = " & Split(c, "-")(0) & " and m = " & Split(c, "-")(1)).ToList)
                        End If
                    Else
                        html.Append("<td class='t-6'>" & reportCurrencyFormat(totalCat.Values.ToList.Sum) & "</td>")
                    End If
                Next
                html.Append("</tr>")

                'expand inner categories
                Dim tempLists As New List(Of DataRow)
                For Each item In catRows.Values
                    tempLists.AddRange(item)
                Next
                Dim vendorList = tempLists.Select(Function(x) x("pid").ToString & "||" & x("pname").ToString & "||" & x("aid").ToString & "||" & x("aname").ToString).Distinct.ToList
                vendorList.Sort()

                For Each vRaw In vendorList
                    Dim parts = Split(vRaw, "||")
                    Dim pID = parts(0)
                    Dim pName = parts(1)
                    Dim aID = parts(2)
                    Dim aName = parts(3)

                    html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th><a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgname t-4' data-pid='" & pID & "'>" & pName & "</a> <a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgsubname t-4' data-aid='" & aID & "'>" & aName & "</a></th>")
                    For Each c In columns
                        If c <> "Total" Then
                            Dim rowsB = catRows(c).Where(Function(x) x("pid") = pID AndAlso x("aid") = aID)

                            If rowsB.Count > 0 Then
                                html.Append("<td>" & reportCurrencyFormat(rowsB(0)("amount")) & "</td>")
                            Else
                                html.Append("<td>" & reportCurrencyFormat(0) & "</td>")
                            End If
                        Else
                            Dim amount = DS.Tables("Breakdown").Select("(catId=-1 or cat = '" & cat.Replace("'", "''").Replace("uncategorized", "") & "') and pid = " & pID & " and aid = " & aID).Sum(Function(x) Val(x("amount").ToString))
                            html.Append("<td>" & reportCurrencyFormat(amount) & "</td>")
                        End If
                    Next
                    html.Append("</tr>")
                Next

                html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th class='t-6 bb-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & cat & "</th>")
                For Each c In columns
                    If c <> "Total" Then
                        html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalCat(c & cat)) & "</td>")
                    Else
                        html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalCat.Values.ToList.Sum) & "</td>")
                    End If
                Next
                html.Append("</tr>")

                rowCounter += 1

            Next

            html.Append("<tr><th class='bb-1'>Total Expense</th>")
            For Each c In columns
                If c <> "Total" Then
                    Dim value As Decimal
                    totalsE.TryGetValue(c, value)
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(value) & "</td>")
                Else
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalsE.Values.ToList.Sum) & "</td>")
                End If
            Next
            html.Append("</tr>")


            html.Append("<tr><th class='bb-1'>NET</th>")
            For Each c In columns
                If c <> "Total" Then
                    Dim valueI As Decimal, valueE As Decimal
                    totalsI.TryGetValue(c, valueI)
                    totalsE.TryGetValue(c, valueE)
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(valueI - valueE) & "</td>")
                Else
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalsI.Values.ToList.Sum - totalsE.Values.ToList.Sum) & "</td>")
                End If
            Next
            html.Append("</tr>")

            html.Append("</tbody>")
            html.Append("</table>")
        Else
            Dim totalCat As New Dictionary(Of String, Decimal)
            Dim rowCounter As Integer = 1
            html.Append("<div class='grid_regular db-i fl cb w100 borderRadius shadow-normal mb-5'>")

            html.Append("<table class='trans_fin styled modv3 nostrip collapsible no-h noAction tlf'>")

            html.Append("<tr class='no-h'><th class='t-6 bb-0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Incomes") & "</th></tr>")

            For Each R As DataRow In DS.Tables(0).Rows
                Dim dataID As String = ""
                Dim rowsB = DS.Tables("Breakdown").Select("catID=" & R("catID"))

                If rowsB.Count > 0 Then
                    dataID = "data-id='" & rowCounter & "' onclick=""tableCollapseRow(this,'" & rowCounter & "')"""
                End If

                html.Append("<tr " & dataID & "><th>" & R("cat") & "</th><td class='text-left'>" & reportCurrencyFormat(R("amount")) & "</tr>")

                If totalCat.ContainsKey(R("cat")) Then
                    totalCat(R("cat")) += R("amount")
                Else
                    totalCat(R("cat")) = R("amount")
                End If

                If rowsB.Count > 0 Then
                    For Each r2 In rowsB
                        html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th><a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgname t-4' data-pid='" & r2("pid") & "'>" & r2("pname") & "</a> <a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgsubname t-4' data-aid='" & r2("aid") & "'>" & r2("aname") & "</a></th><td class='text-left'>" & reportCurrencyFormat(r2("amount")) & "</tr>")
                    Next

                    html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th class='t-6 bb-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & R("cat") & "</th>")
                    html.Append("<td class='t-6 text-left bb-1'>" & reportCurrencyFormat(totalCat(R("cat"))) & "</td>")
                    html.Append("</tr>")
                End If
                rowCounter += 1
            Next
            Dim totalIncome As Decimal = totalCat.Values.Sum()

            html.Append("<tr><th class='bb-1 t-6'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total Income") & "</th><td class='bb-1 text-left'>" & reportCurrencyFormat(totalIncome) & "</td></tr>")

            html.Append("<tr class='no-h'><th class='pt30 t-6 bb-0'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Expenses") & "</th></tr>")
            totalCat = New Dictionary(Of String, Decimal)
            For Each R As DataRow In DS.Tables(1).Rows
                Dim rowsB As DataRow() = Nothing
                Dim cat As String = ""
                Dim amount As String = ""
                Dim dataID As String = ""

                If R("pid") > 0 AndAlso R("aid") > 0 Then
                    cat = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "' data-pid='" & R("pid") & "'>" & R("cat") & "</a>"
                    amount = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "' data-pid='" & R("pid") & "'>" & reportCurrencyFormat(R("amount")) & "</a>"
                ElseIf R("aid") > 0 Then
                    cat = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "'>" & R("cat") & "</a>"
                    amount = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-aid='" & R("aid") & "'>" & reportCurrencyFormat(R("amount")) & "</a>"
                ElseIf R("pid") > 0 Then
                    cat = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-pid='" & R("pid") & "'>" & R("cat") & "</a>"
                    amount = "<a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-pid='" & R("pid") & "'>" & reportCurrencyFormat(R("amount")) & "</a>"
                Else
                    cat = R("cat")
                    rowsB = DS.Tables("Breakdown").Select("catID=" & R("catID"))
                    amount = reportCurrencyFormat(R("amount"))
                    dataID = "data-id='" & rowCounter & "' onclick=""tableCollapseRow(this,'" & rowCounter & "')"""
                End If

                If totalCat.ContainsKey(R("cat")) Then
                    totalCat(R("cat")) += R("amount")
                Else
                    totalCat(R("cat")) = R("amount")
                End If

                html.Append("<tr " & dataID & "><th>" & cat & "</th><td class='text-left'>" & amount & "</td></tr>")

                If rowsB IsNot Nothing AndAlso rowsB.Count > 0 Then
                    For Each r2 In rowsB
                        html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th><a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgname t-4' data-pid='" & R("pid") & "'>" & r2("pname") & "</a> <a href='javascript:void(0)' onclick='transFinOpenDet(this)' class='trans_fin_colgsubname t-4' data-aid='" & R("aid") & "'>" & r2("aname") & "</a></th><td class='text-left'><a href='javascript:void(0)' onclick='transFinOpenDet(this)' data-pid='" & R("pid") & "'>" & reportCurrencyFormat(r2("amount")) & "</a></td></tr>")
                    Next

                    html.Append("<tr data-parentid='" & rowCounter & "' class='animated slideDown animated-fast'><th class='t-6 bb-1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total") & " " & R("cat") & "</th>")
                    html.Append("<td class='t-6 bb-1'>" & reportCurrencyFormat(totalCat(R("cat"))) & "</td>")
                    html.Append("</tr>")
                End If

                rowCounter += 1
            Next
            Dim totalExpense As Decimal = totalCat.Values.Sum

            html.Append("<tr><th class='bb-1 t-6'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Total Expense") & "</th><td class='bb-1 text-left'>" & reportCurrencyFormat(totalExpense) & "</td></tr>")

            html.Append("<tr><th class='bb-1 t-6'>" & LabelMgr.GetText(LabelMgr.eType.Label, "NET Profit") & "</th><td class='bb-1 text-left'>" & reportCurrencyFormat(totalIncome - totalExpense) & "</td></tr>")
            html.Append("</table>")
            html.Append("</div>") 'end stickytable_wrp
            html.Append("</div>") 'end grid_regular
        End If


        Return html.ToString
    End Function
    Private Shared Function reportCurrencyFormat(Value As Decimal) As String
        If Value <= 0 Then
            Return ""
        Else
            Return FormatCurrency(Value)
        End If
    End Function
End Class
