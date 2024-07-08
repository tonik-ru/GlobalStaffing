Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class restRecipients
    Public Shared Function GetRecipients(Request As HttpRequestMessage, req As GetRecipientsInput) As HttpResponseMessage
        'Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim id As Integer = req.id ' Val(ReqParams("id"))
        Dim sortColumn As String = req.sortColumn ' ReqParams("sortCol")
        Dim SortDirection As String = req.sortDirection ' ReqParams("sortDir")
        Dim details As Boolean = req.details ' Val(ReqParams("details"))
        Dim clonefromid As Integer = req.clonefromid ' Val(ReqParams("clonefromid")) > 0

        Dim output As New GetRecipientsResult
        Dim list As New List(Of Address)

        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim ActiveUser = SessionBasket.CurrentVisitor.User

        If id = -1 Then
            list.Add(New Address(True))
        ElseIf clonefromid > 0 Then
            Dim r = SessionBasket.Addresses.Select("id = " & clonefromid, "").Select(Function(x) New Address(x)).FirstOrDefault
            r.id = -1
            r.status = eStatus.NewAdded
            list.Add(r)
        Else
            Dim where As String = If(id > 0, "id=" & id & " and ", "") & If(SessionBasket.CurrentVisitor.User.SuperUser = False, "type <> 3", "1=1")
            If sortColumn <> "" AndAlso SortDirection = "" Then
                SortDirection = "asc"
            End If

            If sortColumn <> "" Then
                list = SessionBasket.Addresses.Select(where, sortColumn & " " & SortDirection).Select(Function(x) New Address(x)).ToList
            Else
                list = SessionBasket.Addresses.Select(where, "name").Select(Function(x) New Address(x)).ToList
            End If

            Dim allProfileRows As List(Of DataRow)
            'where = "isnull(active,1)=1 and isnull(incomingWallet,'')='' and isnull(incomingTransfer,0)=0 and toCoinCode in ('" & String.Join("','", ActiveCustomer.AllCoins.Where(Function(x) x.Value.isCredit = False).Select(Function(x) x.Value.CoinCode)) & "')"
            where = "isnull(incomingWallet,'')='' and isnull(incomingTransfer,0)=0 and toCoinCode in ('" & String.Join("','", ActiveCustomer.AllCoins.Where(Function(x) x.Value.isCredit = False).Select(Function(x) x.Value.CoinCode)) & "')"

            If ActiveUser.ProfileRestrictions.Count = 0 Then
                allProfileRows = SessionBasket.Profiles.Select(where, "name").ToList
            Else
                Dim restrictions As List(Of Integer) = SessionBasket.CurrentVisitor.User.ProfileRestrictions
                allProfileRows = SessionBasket.Profiles.Select(where, "name").Where(Function(x) restrictions.Contains(x("id"))).ToList
            End If

            list.ForEach(Sub(x)

                             Dim apps = SessionBasket.Apps

                             If details Then
                                 x.profilesFull = allProfileRows.Where(Function(z) z("addressID") = x.id).Select(Function(z) New ProfileViewFull(z)).ToList
                                 x.profilesFull.ForEach(Sub(z)
                                                            If z.withdrawAppID > 0 AndAlso apps.Rows.Find(z.withdrawAppID) Is Nothing Then
                                                                z.withdrawAppID = 0
                                                            End If
                                                        End Sub)
                             Else
                                 x.profiles = allProfileRows.Where(Function(z) z("addressID") = x.id).Select(Function(z) New ProfileView1(z)).ToList
                                 x.profiles.ForEach(Sub(z)
                                                        If z.withdrawAppID > 0 AndAlso apps.Rows.Find(z.withdrawAppID) Is Nothing Then
                                                            z.withdrawAppID = 0
                                                        End If
                                                    End Sub)
                             End If
                         End Sub)
        End If

        output.recipients = list
        output.qboExists = ActiveCustomer.AccountingCompanyPrivate <> "" OrElse ActiveCustomer.AccountingCompanyPublic <> ""
        output.hasPublicInvoice = ActiveCustomer.HasPublicInvoice

        If details Then
            If SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate <> "" Then
                Try
                    Dim x = SessionBasket.QBvendors(1)
                    x = SessionBasket.QBcategories(1)
                    output.accountingCompanyPrivate = "ok"
                Catch ex As Exception
                    output.accountingCompanyPrivate = ex.Message
                End Try
            End If
            If SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic <> "" Then
                Try
                    Dim x = SessionBasket.QBvendors(2)
                    x = SessionBasket.QBcategories(2)
                    output.accountingCompanyPublic = "ok"
                Catch ex As Exception
                    output.accountingCompanyPublic = ex.Message
                End Try
            End If

            If list.Count = 1 Then
                Dim lookup As List(Of LookupItem)

                lookup = New List(Of LookupItem)
                Try
                    If list(0).accountingVendor <> "" Then
                        lookup = SessionBasket.QBvendors(list(0).typeID).Select(Function(x) New LookupItem With {.ID = x.ID, .Value = x.Value, .Selected = x.ID = list(0).accountingVendor}).ToList
                        If lookup.Count = 0 Then
                            Throw New Exception("error retrieving")
                        End If
                        'lookup.Insert(1, New LookupItem With {.ID = "-1", .Value = "-- " & LabelMgr.GetText(LabelMgr.eType.Label, "new record") & " --"})
                    End If
                Catch ex As Exception
                    lookup.Add(New LookupItem With {.ID = list(0).accountingVendor, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "ERROR RETRIEVING")})
                End Try
                output.accountingVendor = lookup

                lookup = New List(Of LookupItem)
                Try
                    If list(0).accountingCategory <> "" Then
                        lookup = SessionBasket.QBcategories(list(0).typeID).Select(Function(x) New LookupItem With {.ID = x.ID, .Value = x.Value, .Selected = x.ID = list(0).accountingCategory}).ToList
                        If lookup.Count = 0 Then
                            Throw New Exception("error retrieving")
                        End If
                        'lookup.Insert(1, New LookupItem With {.ID = "-1", .Value = "-- " & LabelMgr.GetText(LabelMgr.eType.Label, "new record") & " --"})
                    End If
                Catch ex As Exception
                    lookup.Add(New LookupItem With {.ID = list(0).accountingVendor, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "ERROR RETRIEVING")})
                End Try
                output.accountingCategory = lookup


                lookup = New List(Of LookupItem)
                lookup.Add(New LookupItem With {.ID = "1", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Private"), .Selected = If(list(0).typeID = 1, True, False)})
                lookup.Add(New LookupItem With {.ID = "2", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Public"), .Selected = If(list(0).typeID = 2, True, False)})
                lookup.Add(New LookupItem With {.ID = "3", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Internal"), .Selected = If(list(0).typeID = 3, True, False)})

                If ActiveCustomer.OutgoingAgreements Then
                    lookup = SessionBasket.AgreementTriggers.Select.Select(Function(x) New LookupItem With {.ID = x("id").ToString, .Value = x("name").ToString}).ToList
                    output.aggreementTrigger = lookup
                Else
                    output.aggreementTrigger = New List(Of LookupItem)
                End If

                lookup = SessionBasket.AddressCategories.Select("typeID=1", "name").Select(Function(x) New LookupItem() With {.ID = x("id"), .Value = x("name").ToString, .Selected = If(x("id").ToString = list(0).categoryID, 1, 0)}).ToList
                output.addressCategories = lookup


                'lookup = New List(Of LookupItem)
                'lookup.Add(New LookupItem With {.ID = 0, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Individual"), .Selected = If(list(0).bankCompanyType = 0, True, False)})
                'lookup.Add(New LookupItem With {.ID = 1, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Corporate"), .Selected = If(list(0).bankCompanyType = 1, True, False)})
                'output.bankCompanyType = lookup


                'lookup = New List(Of LookupItem)
                'lookup.Add(New LookupItem With {.ID = 0, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Checking"), .Selected = If(list(0).bankAccountType = 0, True, False)})
                'lookup.Add(New LookupItem With {.ID = 1, .Value = LabelMgr.GetText(LabelMgr.eType.Label, "SavingAccount"), .Selected = If(list(0).bankAccountType = 1, True, False)})
                'output.bankAccountType = lookup


                'lookup = New List(Of LookupItem)
                'If list(0).bankCurrency = "" Then
                '    lookup.Insert(0, New LookupItem With {.ID = "", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Choose one")})
                'End If
                'lookup.Add(New LookupItem With {.ID = "EUR", .Value = "EUR", .Selected = If(list(0).bankCurrency = "EUR", True, False)})
                'lookup.Add(New LookupItem With {.ID = "USD", .Value = "USD", .Selected = If(list(0).bankCurrency = "USD", True, False)})
                'lookup.Add(New LookupItem With {.ID = "UAH", .Value = "UAH", .Selected = If(list(0).bankCurrency = "UAH", True, False)})
                'lookup.Add(New LookupItem With {.ID = "GBP", .Value = "GBP", .Selected = If(list(0).bankCurrency = "GBP", True, False)})
                'output.bankCurrency = lookup


                'lookup = SessionBasket.SendWyreCountries.Select(Function(x) New LookupItem With {.ID = x.ID, .Value = x.Value, .Selected = If(list(0).bankCountry = x.ID, True, False)}).ToList
                ''If list(0).bankCountry = "" Then
                ''    lookup.Insert(0, New LookupItem With {.ID = "", .Value = LabelMgr.GetText(LabelMgr.eType.Label, "Choose one")})
                ''End If
                'output.sendWyreCountries = lookup

                If req.fromCoinCode <> "" Then
                    list(0).profiles.ForEach(Sub(z)
                                                 Dim lookup2 = New List(Of LookupItem2)
                                                 If String.Compare(req.fromCoinCode, z.toCoinCode, True) = 1 OrElse String.Compare(req.fromNetwork, z.preferredNetwork, True) = 1 Then
                                                     lookup2.Add(New LookupItem2 With {.ID = eExchangeProviderType.Defi, .Value = "DeFi", .Selected = (z.preferredExchangeProviderType = eExchangeProviderType.Defi)})
                                                     If ActiveCustomer.allowSystemExchange Then
                                                         lookup2.Add(New LookupItem2 With {.ID = eExchangeProviderType.SystemExchange, .Value = "SystemExchange", .Selected = (z.preferredExchangeProviderType = eExchangeProviderType.SystemExchange)})
                                                     End If
                                                     If z.preferredExchangeProviderAppID > 0 Then
                                                         lookup2.Add(New LookupItem2 With {.ID = eExchangeProviderType.UserExchange, .Value = "UserExchange", .Selected = (z.preferredExchangeProviderType = eExchangeProviderType.UserExchange)})
                                                     End If
                                                 End If
                                                 z.availableExchangeProviderType = lookup2
                                             End Sub)

                End If
            End If
        End If


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveRecipient(Request As HttpRequestMessage, Recipient As Address) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        If Recipient.status = eStatus.NewAdded Then
            Recipient.id = -1
        End If

        Dim errors As New List(Of DataItem)
        Dim resetQB As Boolean = False

        If Recipient.typeID <> -1 AndAlso Recipient.status <> eStatus.Deleted Then
            If Recipient.typeID < 1 Then errors.Add(New DataItem With {.ID = "cboType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "typeRquired")})
            If String.IsNullOrEmpty(Recipient.name) Then errors.Add(New DataItem With {.ID = "txtName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "NameRequired")})
            If String.IsNullOrEmpty(Recipient.company) Then errors.Add(New DataItem With {.ID = "txtCompany", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "companyRequired")})
            If Recipient.typeID = "1" AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements AndAlso String.IsNullOrEmpty(Recipient.emailAddress) Then
                errors.Add(New DataItem With {.ID = "txtEmail", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "emailRequired")})
            End If

            'If Recipient.bankAccountNum <> "" OrElse Recipient.bankSwiftBic <> "" Then
            '    If Recipient.typeID <> 1 Then
            '        errors.Add(New DataItem With {.ID = "cboBankCompanyType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "privateWire")})
            '    Else
            '        If String.IsNullOrEmpty(Recipient.bankCompanyType) Then errors.Add(New DataItem With {.ID = "cboBankCompanyType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "companyTypeRequired")})
            '        If String.IsNullOrEmpty(Recipient.bankAccountType) Then errors.Add(New DataItem With {.ID = "cboBankAccountType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountTypeRequired")})
            '        If String.IsNullOrEmpty(Recipient.bankCurrency) Then errors.Add(New DataItem With {.ID = "cboBankCurrency", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "currencyRequired")})
            '        If String.IsNullOrEmpty(Recipient.bankFirstName) Then errors.Add(New DataItem With {.ID = "txtBankFirstName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "firstRequired")})
            '        If String.IsNullOrEmpty(Recipient.bankLastName) Then errors.Add(New DataItem With {.ID = "txtBankLastName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "lastRequired")})
            '    End If
            'End If
        End If

        If errors.Count = 0 Then
            If Recipient.accountingVendor = "-1" Then
                Dim comp As String = ""
                Dim token As String = ""
                Dim proxyKey As String = ""
                Select Case Recipient.typeID
                    Case "1"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate
                    Case "2"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic
                End Select


                Dim client As New QbOnline.QbMain
                Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token, proxyKey)

                Try
                    Recipient.accountingVendor = client.CreateVendor(qbClient, Left(Recipient.accountingVendorNewName, 16), Recipient.company, Recipient.phone, Recipient.country, Recipient.city, Recipient.state, Recipient.zip, Recipient.address1, Recipient.address2)
                Catch ex As Exception
                    errors.Add(New DataItem With {.ID = "cboVendorQBO", .Value = "Vendor could not be saved - " & ex.ToString})
                End Try
                resetQB = True
            End If
        End If

        If errors.Count = 0 Then
            If Recipient.accountingCategory = "-1" Then
                Dim comp As String = ""
                Dim token As String = ""
                Dim proxyKey As String = ""
                Select Case Recipient.typeID
                    Case "1"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate
                    Case "2"
                        token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
                        comp = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
                        proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic
                End Select

                Dim client As New QbOnline.QbMain
                Try
                    Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = SessionBasket.GetQBclient(comp, token, proxyKey)

                    Try
                        Recipient.accountingCategory = client.CreateCategory(qbClient, QbOnline.QbMain.eAccountType.Expense, Recipient.accountingCategoryNewName, QbOnline.QbMain.eAccountClassification.Expense, "OfficeGeneralAdministrativeExpenses")
                    Catch ex As Exception
                        If ex.ToString.Contains("subscription period ended") Then
                            errors.Add(New DataItem With {.ID = "cboCategoryQBO", .Value = "Category could not be saved - Your Quickbooks billing subscription has expired, please renew it and try again"})
                        Else
                            errors.Add(New DataItem With {.ID = "cboCategoryQBO", .Value = "Category could not be saved - " & ex.ToString})
                        End If
                    End Try
                Catch ex As Exception
                    If ex.ToString.Contains("Token never fetched and refresh token not provided") Then
                        errors.Add(New DataItem With {.ID = "cboCategoryQBO", .Value = "Quickbooks token is not valid"})
                    End If
                End Try

                resetQB = True
            End If
        End If

        If resetQB Then
            SessionBasket.ResetQbCache()
        End If


        Dim output As New SaveRecipientResult

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", Recipient.id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@company", Recipient.company))
            params.Add(New SqlParameter("@address1", Recipient.address1))
            params.Add(New SqlParameter("@address2", Recipient.address2))
            params.Add(New SqlParameter("@city", Recipient.city))
            params.Add(New SqlParameter("@state", Recipient.state))
            params.Add(New SqlParameter("@zip", Recipient.zip))
            params.Add(New SqlParameter("@country", Recipient.country))
            params.Add(New SqlParameter("@name", Recipient.name))
            params.Add(New SqlParameter("@emailAddress", Recipient.emailAddress))
            params.Add(New SqlParameter("@ein", Recipient.ein))
            If Val(Recipient.triggerID) > 0 Then params.Add(New SqlParameter("@triggerID", Recipient.triggerID))
            params.Add(New SqlParameter("@phone", Recipient.phone))

            'params.Add(New SqlParameter("@bankCompanyType", Recipient.bankCompanyType))
            'params.Add(New SqlParameter("@bankAccountType", Recipient.bankAccountType))
            'params.Add(New SqlParameter("@bankCurrency", Recipient.bankCurrency))
            'params.Add(New SqlParameter("@bankCountry", Recipient.bankCountry))
            'params.Add(New SqlParameter("@bankFirstName", Recipient.bankFirstName))
            'params.Add(New SqlParameter("@bankLastName", Recipient.bankLastName))
            'params.Add(New SqlParameter("@bankAccountNum", Recipient.bankAccountNum))
            'params.Add(New SqlParameter("@bankRoutingNum", Recipient.bankRoutingNum))
            'params.Add(New SqlParameter("@bankSwiftBic", Recipient.bankSwiftBic))


            params.Add(New SqlParameter("@type", If(Recipient.status = eStatus.Deleted, -1, Recipient.typeID)))
            params.Add(New SqlParameter("@accountingVendor", Recipient.accountingVendor))
            params.Add(New SqlParameter("@accountingCategory", Recipient.accountingCategory))
            If Recipient.categoryID <> 0 Then params.Add(New SqlParameter("@categoryID", Recipient.categoryID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@linkedCustomerID", Recipient.linkedCustomerID))
            params.Add(New SqlParameter("@tag", Recipient.tag))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
            Recipient.id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Addresses = Nothing
            SessionBasket.Profiles = Nothing
        Else
            output.errors = errors
        End If

        output.recipient = If(Recipient.status <> eStatus.Deleted, Recipient, Nothing)
        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetRecipientCategories(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As New GetRecipientCategoriesResult
        Dim list As New List(Of RecipientCategory)

        list = SessionBasket.AddressCategories.Select("typeID=1", "name").Select(Function(x) New RecipientCategory() With {.id = x("id"), .name = x("name").ToString, .status = eStatus.Existing}).ToList
        output.Categories = list

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function SaveRecipientCategory(Request As HttpRequestMessage, Category As RecipientCategory) As HttpResponseMessage
        Dim output As New SaveRecipientCategoryResult

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", Category.id))
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@name", Category.name))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveAddressCategories", params.ToArray)
        Category.id = DT.Rows(0).Item("id") 'refresh if new record
        output.category = Category

        SessionBasket.AddressCategories = Nothing

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function


    Public Shared Function CustomerSearch(Request As HttpRequestMessage, SearchRequest As CustomerSearchInput) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@phrase", SearchRequest.Phrase))
        If SearchRequest.PostalCode <> "" Then params.Add(New SqlParameter("@postalCode", SearchRequest.PostalCode))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetCustomerByCompanySearch", params.ToArray)

        Dim list = DT.Select.Select(Function(x) New Customer.CustomerView1(x)).ToList

        Dim output As New CustomerSearchResult
        output.customers = list

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function


End Class
