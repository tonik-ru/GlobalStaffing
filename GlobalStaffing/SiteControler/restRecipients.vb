Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class restRecipients
    Public Shared Function GetRecipients(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim id As Integer = Val(ReqParams("id"))
        Dim sortColumn As String = ReqParams("sortCol")
        Dim SortDirection As String = ReqParams("sortDir")
        Dim details As Boolean = Val(ReqParams("details"))
        Dim clonefromid As Integer = Val(ReqParams("clonefromid")) > 0
        Dim output As New Dictionary(Of String, Object)
        Dim list As New List(Of Address)

        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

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
        End If

        output.Add("recipients", list)
        output.Add("qboExists", ActiveCustomer.AccountingCompanyPrivate <> "" OrElse ActiveCustomer.AccountingCompanyPublic <> "")
        output.Add("hasPublicInvoice", ActiveCustomer.HasPublicInvoice)

        If details Then
            If SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate <> "" Then
                Try
                    Dim x = SessionBasket.QBvendors(1)
                    x = SessionBasket.QBcategories(1)
                    output.Add("accountingCompanyPrivate", "ok")
                Catch ex As Exception
                    output.Add("accountingCompanyPrivate", ex.Message)
                End Try
            End If
            If SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic <> "" Then
                Try
                    Dim x = SessionBasket.QBvendors(2)
                    x = SessionBasket.QBcategories(2)
                    output.Add("accountingCompanyPublic", "ok")
                Catch ex As Exception
                    output.Add("accountingCompanyPublic", ex.Message)
                End Try
            End If
        Else
            output.Add("accountingCompanyPrivate", "")
            output.Add("accountingCompanyPublic", "")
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

            If Recipient.bankAccountNum <> "" OrElse Recipient.bankSwiftBic <> "" Then
                If Recipient.typeID <> 1 Then
                    errors.Add(New DataItem With {.ID = "cboBankCompanyType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "privateWire")})
                Else
                    If String.IsNullOrEmpty(Recipient.bankCompanyType) Then errors.Add(New DataItem With {.ID = "cboBankCompanyType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "companyTypeRequired")})
                    If String.IsNullOrEmpty(Recipient.bankAccountType) Then errors.Add(New DataItem With {.ID = "cboBankAccountType", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountTypeRequired")})
                    If String.IsNullOrEmpty(Recipient.bankCurrency) Then errors.Add(New DataItem With {.ID = "cboBankCurrency", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "currencyRequired")})
                    If String.IsNullOrEmpty(Recipient.bankFirstName) Then errors.Add(New DataItem With {.ID = "txtBankFirstName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "firstRequired")})
                    If String.IsNullOrEmpty(Recipient.bankLastName) Then errors.Add(New DataItem With {.ID = "txtBankLastName", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "lastRequired")})
                End If
            End If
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
                resetQB = True
            End If
        End If

        If resetQB Then
            SessionBasket.ResetQbCache()
        End If


        Dim output As New Dictionary(Of String, Object)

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

            params.Add(New SqlParameter("@bankCompanyType", Recipient.bankCompanyType))
            params.Add(New SqlParameter("@bankAccountType", Recipient.bankAccountType))
            params.Add(New SqlParameter("@bankCurrency", Recipient.bankCurrency))
            params.Add(New SqlParameter("@bankCountry", Recipient.bankCountry))
            params.Add(New SqlParameter("@bankFirstName", Recipient.bankFirstName))
            params.Add(New SqlParameter("@bankLastName", Recipient.bankLastName))
            params.Add(New SqlParameter("@bankAccountNum", Recipient.bankAccountNum))
            params.Add(New SqlParameter("@bankRoutingNum", Recipient.bankRoutingNum))
            params.Add(New SqlParameter("@bankSwiftBic", Recipient.bankSwiftBic))


            params.Add(New SqlParameter("@type", If(Recipient.status = eStatus.Deleted, -1, Recipient.typeID)))
            params.Add(New SqlParameter("@accountingVendor", Recipient.accountingVendor))
            params.Add(New SqlParameter("@accountingCategory", Recipient.accountingCategory))
            If Recipient.categoryID <> "" Then params.Add(New SqlParameter("@categoryID", Recipient.categoryID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@linkedCustomerID", Recipient.linkedCustomerID))

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
            Recipient.id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Addresses = Nothing

            output.Add("status", "ok")
            output.Add("message", Nothing)
        Else
            output.Add("status", "fail")
            output.Add("message", errors)
        End If

        output.Add("data", If(Recipient.status <> eStatus.Deleted, Recipient, Nothing))
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function CustomerSearch(Request As HttpRequestMessage, SearchRequest As Customer.SearchRequest) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@phrase", SearchRequest.Phrase))
        If SearchRequest.PostalCode <> "" Then params.Add(New SqlParameter("@postalCode", SearchRequest.PostalCode))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetCustomerByCompanySearch", params.ToArray)

        Dim list = DT.Select.Select(Function(x) New Customer.CustomerView1(x)).ToList

        Dim output As New Dictionary(Of String, Object)
        output.Add("status", "ok")
        output.Add("message", Nothing)
        output.Add("data", list)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
End Class
