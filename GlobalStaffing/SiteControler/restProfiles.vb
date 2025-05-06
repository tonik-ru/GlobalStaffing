Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Threading.Tasks
Imports GlobalStaffing.DbAccess
Imports Microsoft.Ajax.Utilities
Imports VaultClient

Public Class restProfiles
    Inherits RestBase

    Public Shared Function getProfileTypes(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output = SessionBasket.ProfileTypes.Select(Function(x) New LookupItem With {.ID = x.Key, .Value = x.Value}).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function getDestinationWalletOrigins(Request As HttpRequestMessage) As HttpResponseMessage
        Dim res = [Enum].GetValues(GetType(eDestinationWalletOrigin)) _
            .Cast(Of eDestinationWalletOrigin) _
            .Select(Function(x) New LookupItem With {.ID = CInt(x), .Value = $"{x.ToString.Replace("_", " ")}"}) _
            .ToList()
        Return OK(Request, res)
    End Function

    Public Shared Function getProfiles(Request As HttpRequestMessage, req As GetProfilesInput) As HttpResponseMessage
        Dim output As New GetProfilesResult With {.profiles = New List(Of ProfileViewFull)}

        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim ActiveUser = SessionBasket.CurrentVisitor.User

        If req.id = -1 Then
            output.profiles.Add(New ProfileViewFull(True))
        ElseIf req.clonefromid > 0 Then
            Dim r = SessionBasket.Profiles.Select("id = " & req.clonefromid, "").Select(Function(x) New ProfileViewFull(x)).FirstOrDefault
            r.id = -1
            r.status = eStatus.NewAdded
            output.profiles.Add(r)
        Else
            If req.sortColumn <> "" AndAlso req.sortDirection = "" Then
                req.sortDirection = "asc"
            ElseIf req.sortColumn = "" Then
                req.sortColumn = "name"
                req.sortDirection = "asc"
            End If

            Dim where As String = ""
            If req.id > 0 Then
                where = "id = " & req.id
            End If
            If req.profileType = GetProfilesInput.eProfileType.Payee Then
                If where <> "" Then where &= " and "
                where = "isnull(incomingWallet,'')='' and isnull(incomingTransfer,0) = 0"
            ElseIf req.profileType = GetProfilesInput.eProfileType.Customer Then
                If where <> "" Then where &= " and "
                where = "(incomingWallet <> '' or  isnull(incomingTransfer,0) <> 0)"
            End If
            If ActiveUser.ProfileRestrictions.Count = 0 Then
                output.profiles = SessionBasket.Profiles.Select(where, req.sortColumn & " " & req.sortDirection).Select(Function(x) New ProfileViewFull(x)).ToList
            Else
                Dim restrictions As List(Of Integer) = SessionBasket.CurrentVisitor.User.ProfileRestrictions
                output.profiles = SessionBasket.Profiles.Select(where, req.sortColumn & " " & req.sortDirection).Where(Function(x) restrictions.Contains(x("id"))).Select(Function(x) New ProfileViewFull(x)).ToList
            End If
        End If

        'Dim lookup As List(Of LookupItem2) = SessionBasket.Apps.Select("exchangeID = " & eExchangeType.Binance).Select(Function(x) New LookupItem2 With {.ID = x("id"), .Value = x("name")}).ToList
        'Dim lookup2 As New List(Of LookupItem2)
        'Dim selected As Boolean = True

        'If lookup.Count > 0 Then
        '    lookup2.Add(New LookupItem2 With {.ID = eExchangeProviderType.UserExchange, .Value = "UserExchange", .Selected = selected})
        '    selected = False
        'End If
        'If ActiveCustomer.allowSystemExchange Then
        '    lookup2.Add(New LookupItem2 With {.ID = eExchangeProviderType.SystemExchange, .Value = "SystemExchange", .Selected = selected})
        '    selected = False
        'End If
        'lookup2.Add(New LookupItem2 With {.ID = eExchangeProviderType.Defi, .Value = "DeFi", .Selected = selected})
        'output.availableExchangeProviders = lookup2
        'output.availableExchangeTypes = lookup2

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Private Shared Function SplitName(strName As String) As Tuple(Of String, String)
        If String.IsNullOrEmpty(strName) Then Return New Tuple(Of String, String)(strName, Nothing)
        Dim p1 = strName.IndexOf(" ")
        If p1 < 0 Then Return New Tuple(Of String, String)(strName, Nothing)
        Return New Tuple(Of String, String)(strName.Substring(0, p1), strName.Substring(p1 + 1))
    End Function

    Public Shared Function saveProfile(Request As HttpRequestMessage, req As saveProfileInput) As HttpResponseMessage
        Dim errors As New List(Of DataItem)

        Dim DT As DataTable
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim P As ProfileViewFull = req.data

        If P.status = eStatus.Invalid OrElse P.status = eStatus.Existing Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Status is not supported"})
        End If
        If P.type = eDestinationProfileType.None Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Type is not supported"})
        End If
        If P.segment = ProfileViewFull.eSegment.None Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Segment is not supported"})
        End If

        If P.status <> eStatus.Deleted Then
            If P.type = eDestinationProfileType.None Then errors.Add(New DataItem With {.ID = "cboType", .Value = "Type is required"})
            If String.IsNullOrEmpty(P.name) OrElse Len(P.name) < 2 Then
                errors.Add(New DataItem With {.ID = "txtName", .Value = "Payee Name is required"})
            End If
            If P.addressID = 0 Then errors.Add(New DataItem With {.ID = "cboAddress", .Value = "Recipient is required"})
            If ActiveCustomer.HasPublicInvoice Then
                If P.publicAddressID = 0 Then errors.Add(New DataItem With {.ID = "cboPublicAddress", .Value = "Public Recipient is required"})
            End If
            If P.toCoinCode = "" Then errors.Add(New DataItem With {.ID = "cboCoin", .Value = "To Coin is required"})

            If P.segment = ProfileViewFull.eSegment.Bank Then
                If P.withdrawAppID = 0 Then errors.Add(New DataItem With {.ID = "cboWithdrawApp", .Value = "Withdraw Bank is required"})
            End If

            Dim withdrawApp As DataRow = Nothing
            Dim exchangeID As eExchangeType = eExchangeType.None

            If P.withdrawAppID > 0 Then
                withdrawApp = SessionBasket.Apps.Select("id = " & P.withdrawAppID)(0)

                If P.status = eStatus.NewAdded Then
                    If P.type = eDestinationProfileType.SpritzBill Then
                        If req.spritz.institutionId <> "" Then
                            Dim apiClient = Biz.ApiClientFactory.CreateSpritzApiClient(SessionBasket.CurrentTheme(""), withdrawApp("apiKey").ToString)
                            Dim acc = apiClient.CreateBillAccount(req.spritz.institutionId, req.spritz.accountNumber).GetAwaiter().GetResult()
                            P.toAddress = acc.Id
                            P.bankSettings = If(P.bankSettings, New BankSettings())
                            P.bankSettings.AccountNumber = req.spritz.accountNumber
                            P.bankSettings.RoutingNumber = req.spritz.institutionId
                        End If
                    ElseIf P.type = eDestinationProfileType.SpritzBank Then
                        Dim apiClient = Biz.ApiClientFactory.CreateSpritzApiClient(SessionBasket.CurrentTheme(""), withdrawApp("apiKey").ToString)
                        Dim acc = apiClient.CreateUsBankAccount(New Spritz.GraphQL.UsBankAccountInput With
                                                                    {
                                                                        .AccountNumber = req.spritz.accountNumber,
                                                                        .Email = If(req.spritz.ownedByUser = False, SessionBasket.CurrentVisitor.User.Email, ""),
                                                                        .Holder = If(req.spritz.ownedByUser = False, req.spritz.holder, ""),
                                                                        .Name = If(req.spritz.ownedByUser = False, "ACH - ", "WITHDRAW - ") & Right(req.spritz.accountNumber, 4),
                                                                        .SubType = req.spritz.subType,
                                                                        .RoutingNumber = req.spritz.routingNumber,
                                                                        .OwnedByUser = req.spritz.ownedByUser
                                                                    }).GetAwaiter().GetResult()

                        Dim sn = SplitName(If(req.spritz.ownedByUser = False, req.spritz.holder, ""))
                        P.toAddress = acc.Id
                        P.bankSettings = If(P.bankSettings, New BankSettings())
                        P.bankSettings.AccountNumber = req.spritz.accountNumber
                        P.bankSettings.RoutingNumber = req.spritz.routingNumber
                        P.bankSettings.FirstName = sn.Item1
                        P.bankSettings.LastName = sn.Item2
                        P.bankSettings.AccountType = req.spritz.subType
                    End If
                End If
                exchangeID = Common.ConvertNumeric(withdrawApp("exchangeID"))
            End If

            If P.type = eDestinationProfileType.Withdraw Then 'wallet / withdrawal
                If exchangeID = eExchangeType.BinanceJE OrElse exchangeID = eExchangeType.Binance Then
                    Select Case P.toCoinCode.ToLower
                        Case "eur", "gbp", "uah"
                            'good to go
                        Case Else
                            errors.Add(New DataItem With {.ID = "cboCoin", .Value = "Only EUR and GBP allowed with withdrawal"})
                    End Select
                End If
                If P.Anonymous > eAnonymousType.None Then
                    'switch to binance route
                    P.type = eDestinationProfileType.Exchange
                End If
            End If

            If withdrawApp IsNot Nothing AndAlso (exchangeID = ExchangeService.Exchange.Coinbase OrElse exchangeID = ExchangeService.Exchange.SendWyre) Then
                If P.toCoinCode.ToLower <> "usdc" Then
                    errors.Add(New DataItem With {.ID = "cboCoin", .Value = "Only USDC allowed with Coinbase or SendWyre"})
                End If
            End If

            If P.type = eDestinationProfileType.BitPay OrElse P.type = eDestinationProfileType.BitRefill Then
                P.preferredNetwork = ""
                If P.toAddress.StartsWith("card:") = False Then
                    P.toAddress = ""
                End If
            ElseIf withdrawApp IsNot Nothing AndAlso exchangeID = ExchangeService.Exchange.SendWyre Then
                P.preferredNetwork = ""
                P.toAddress = ""
            ElseIf String.IsNullOrEmpty(P.toAddress) = False AndAlso P.toAddress.Contains("...") = False AndAlso P.type <> eDestinationProfileType.SpritzBill AndAlso P.type <> eDestinationProfileType.SpritzBank Then
                If P.preferredNetwork <> "" Then
                    Dim n = SessionBasket.AvailableNetworks(P.toCoinCode).FirstOrDefault(Function(x) x.ID = P.preferredNetwork)
                    If Regex.IsMatch(P.toAddress, n.Value2) = False Then
                        errors.Add(New DataItem With {.ID = "txtWallet", .Value = "Destination Wallet is not valid"})
                    End If
                ElseIf Common.isValidCoinAddress(P.toCoinCode, P.toAddress) = False Then
                    errors.Add(New DataItem With {.ID = "txtWallet", .Value = "Destination Wallet is not valid"})
                End If
            ElseIf P.type <> eDestinationProfileType.SpritzBill AndAlso P.type <> eDestinationProfileType.SpritzBank Then
                'network = ""
                P.toAddress = ""
            End If
            If (P.Anonymous <> eAnonymousType.None OrElse P.toCoinCode.ToLower = "btc") AndAlso P.accountingCompanySale <> "" Then
                errors.Add(New DataItem With {.ID = "txtSalesQB", .Value = "Sales QB is available for non-Anonymous with ETH based tokens"})
            End If
            If P.Anonymous = eAnonymousType.Monero AndAlso SessionBasket.Apps.Select("exchangeID=1 and locked=1 and lockedType=2").Count = 0 Then
                errors.Add(New DataItem With {.ID = "cboAnonymous", .Value = "Anonymous Feature requires secondary exchange app"})
            End If
        ElseIf P.status = eStatus.Deleted AndAlso P.segment = ProfileViewFull.eSegment.Vendor Then
            DT = SessionBasket.Profiles
            Dim rows = DT.Select("id=" & P.id)
            If rows.Count = 0 Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Payee was not found"})
            ElseIf rows(0)("totalSchedules") > 0 Then
                errors.Add(New DataItem With {.ID = "critical", .Value = rows(0)("totalSchedules").ToString & " Active Payment Schedule(s) exists for [" & rows(0)("name") & "] payee"})
            End If
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As List(Of SqlParameter)
            Dim addressChanged As Boolean = False

            If P.addressID = -1 Then '"new"
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", P.name))
                params.Add(New SqlParameter("@name", P.name))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@type", 1))
                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                P.addressID = DT.Rows(0).Item("id")
                SessionBasket.Addresses = Nothing
                addressChanged = True
            End If

            If P.publicAddressID = -1 Then '"new"
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", P.name))
                params.Add(New SqlParameter("@name", P.name))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@type", 2))
                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                P.publicAddressID = DT.Rows(0).Item("id")
                SessionBasket.Addresses = Nothing
                addressChanged = True
            End If

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", P.id))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@name", P.name))
            params.Add(New SqlParameter("@description", P.description))
            params.Add(New SqlParameter("@AddressID", P.addressID))
            If P.publicAddressID > 0 Then params.Add(New SqlParameter("@PublicAddressID", P.publicAddressID))
            params.Add(New SqlParameter("@Type", If(P.status = eStatus.Deleted, "-1", P.type)))
            If P.withdrawAppID > 0 Then params.Add(New SqlParameter("@withdrawAppID", P.withdrawAppID))
            params.Add(New SqlParameter("@destinationTransactionNote", P.destinationTransactionNote))
            'params.Add(New SqlParameter("@withdrawExchangeID", Val(ExchangeID)))
            'params.Add(New SqlParameter("@withdrawAPIKey", APIKey))
            'If String.IsNullOrEmpty(SecretKey) = False Then params.Add(New SqlParameter("@withdrawSecretKeyID", SecretKey))
            'params.Add(New SqlParameter("@withdrawBankID", withdrawBankID))
            'params.Add(New SqlParameter("@withdrawBankName", withdrawBankName))
            'params.Add(New SqlParameter("@withdrawProxy", withdrawProxy))
            If String.IsNullOrEmpty(P.toAddress) = False Then params.Add(New SqlParameter("@destinationWallet", P.toAddress))
            If String.IsNullOrEmpty(P.incomingWallet) = False Then params.Add(New SqlParameter("@incomingWallet", P.incomingWallet))
            params.Add(New SqlParameter("@toCoinCode", P.toCoinCode))
            params.Add(New SqlParameter("@fiatLimit7day", P.fiatLimit7Day))
            params.Add(New SqlParameter("@fiatLimit30day", P.fiatLimit30Day))
            params.Add(New SqlParameter("@exchangeDelay", P.exchangeDelay.TotalSeconds))
            params.Add(New SqlParameter("@exchangeSplit", P.exchangeSplit))
            params.Add(New SqlParameter("@AnonymousType", P.Anonymous))
            params.Add(New SqlParameter("@accountingCompanySale", P.accountingCompanySale))
            params.Add(New SqlParameter("@accountingCompanySaleProxyID", P.accountingCompanySaleProxyID))
            params.Add(New SqlParameter("@destinationWalletOriginID", P.destinationWalletOriginID))
            params.Add(New SqlParameter("@active", If(P.active, 1, 0)))
            params.Add(New SqlParameter("@exchangeProviderType", P.preferredExchangeProviderType))
            If P.preferredExchangeProviderAppID > 0 Then params.Add(New SqlParameter("@exchangeProviderAppID", P.preferredExchangeProviderAppID))

            'params.Add(New SqlParameter("@incomingCategoryID", incomingCategoryID))
            If String.IsNullOrEmpty(P.preferredNetwork) = False Then params.Add(New SqlParameter("@preferredNetwork", P.preferredNetwork))


            DT = SessionBasket.Profiles
            Dim rows As DataRow() = DT.Select("id=" & P.id)
            If rows.Count > 0 Then
                params.Add(New SqlParameter("@versionStamp", Common.ConvertLong(rows(0).Item("timeStamp"))))
            Else
                params.Add(New SqlParameter("@versionStamp", DBNull.Value))
            End If

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            If P.bankSettings IsNot Nothing Then
                params.Add(New SqlParameter("@bankAccountType", P.bankSettings.AccountType))
                params.Add(New SqlParameter("@bankFirstName", P.bankSettings.FirstName))
                params.Add(New SqlParameter("@bankLastName", P.bankSettings.LastName))
                params.Add(New SqlParameter("@bankAccountNum", P.bankSettings.AccountNumber))
                params.Add(New SqlParameter("@bankRoutingNum", P.bankSettings.RoutingNumber))
            End If

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            P.id = DT.Rows(0).Item("id") 'refresh if new record

            SessionBasket.Profiles = Nothing
            If addressChanged Then
                SessionBasket.Addresses = Nothing
                Dim dtAddresses = SessionBasket.Addresses
            End If

            If P.status = eStatus.NewAdded OrElse P.status = eStatus.Deleted Then
                SessionBasket.Apps = Nothing
            End If

            If P.status = eStatus.NewAdded Then
                Dim Entity As String = ""
                Select Case P.segment
                    Case ProfileViewFull.eSegment.Vendor : Entity = "Payee"
                    Case ProfileViewFull.eSegment.Income : Entity = "Customer"
                    Case ProfileViewFull.eSegment.Bank : Entity = "Bank Withdrawal"
                    Case ProfileViewFull.eSegment.Wire : Entity = "Wire Transfer"
                    Case Else : Entity = "unknown"
                End Select
                Notifications.SendNewEntityNotification(Entity, P.name)

                ActiveCustomer.NewProfilesCount += 1
                SessionBasket.CurrentVisitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.CurrentVisitor
            End If
        End If

        Dim output As New SaveProfileResult
        If errors.Count = 0 AndAlso req.getQBurl Then
            If P.accountingCompanySale.Replace(" ", "") <> "" Then
                Dim X As New QbOnline.QbMain
                Dim URL As String = X.GetLoginLinkUri(P.accountingCompanySale.Replace(" ", ""), "")

                output.qbURL = URL
            Else
                errors.Add(New DataItem With {.ID = "critical", .Value = "Company is required"})
            End If
        End If


        output.errors = errors
        output.profile = If(P.status <> eStatus.Deleted, P, Nothing)
        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetSpritzBillAccounts(request As HttpRequestMessage, req As ListSpritzBillAccountsInput) As HttpResponseMessage
        Dim app = SessionBasket.GetAppById(req.AppId)

        Dim apiClient = Biz.ApiClientFactory.CreateSpritzApiClient(SessionBasket.CurrentTheme(""), app.apiKey)
        Dim r = apiClient.ListBillAcconts().GetAwaiter().GetResult()
        Dim output = r.Select(Function(x) New SpritzBillAccountDto With {.Id = x.Id, .Name = x.Name, .Institution = x.Institution.Name}).ToList()
        Return OK(request, output)
    End Function

    Public Shared Function FindAnySpritzApp() As App
        Dim app = SessionBasket.Apps.Select.Select(Function(x) New App(x)).FirstOrDefault(Function(x) x.type = eAppType.Spritz AndAlso x.providerSpritzData.kycComplete = True)
        Return app
    End Function

    Public Shared Function GetSpritzInstitutions(request As HttpRequestMessage, req As FindInstitutionsInput) As HttpResponseMessage
        Dim app = FindAnySpritzApp()
        Dim apiClient = Biz.ApiClientFactory.CreateSpritzApiClient(SessionBasket.CurrentTheme(""), app.apiKey)
        Dim billType = If(req.BillType < 0, Nothing, DirectCast(req.BillType, Spritz.GraphQL.BillType))
        Dim r = apiClient.FindBillInstitutions(req.Keyword, billType).GetAwaiter().GetResult()

        Dim output = r.Select(Function(x) New DataItem With {.ID = x.Id, .Value = x.Name, .Value2 = x.Logo}).ToList()
        Return OK(request, output)
    End Function

    Public Shared Function GetSpritzBillTypes(request As HttpRequestMessage) As HttpResponseMessage
        Dim res = [Enum].GetValues(GetType(Spritz.GraphQL.BillType)) _
            .Cast(Of Spritz.GraphQL.BillType) _
            .Select(Function(x) New DataItem With {.ID = CInt(x), .Value = $"{x}"}) _
            .ToList()
        Return OK(request, res)
    End Function

    Public Shared Function GetWalletDetails(request As HttpRequestMessage, req As GetWalletDetailsInput) As HttpResponseMessage
        Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.Select(Function(x) x.Value).ToList.FindCoin(req.coinCode, req.network)
        Dim userID As Integer = SessionBasket.CurrentVisitor.User.ID
        Dim detail = Task.Run(Async Function() Await Biz.Services.ServiceFactory.GetWalletDetailsService.GetWalletDetails(req.address, coin, userID, AddressOf FindCustomerName)).GetAwaiter.GetResult

        Return OK(request, detail)
    End Function

    '----------------------------
    Friend Shared Function FindCustomerName(walletAddress As String, coinCode As String, userID As Integer) As String
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As List(Of SqlParameter)
        params = New List(Of SqlParameter)
        params.Add(New SqlParameter("@userID", userID))
        params.Add(New SqlParameter("@bankId", walletAddress))
        params.Add(New SqlParameter("@bankName", coinCode))
        Dim DT = DB.ExecuteDT(CN, "spFindCustomerByApp", params.ToArray)
        If DT.Rows.Count > 0 Then
            Return DT.Rows(0).Item("name")
        Else
            Return ""
        End If
    End Function

    Friend Shared Function GetProfileDebitCart(WalletTo As Account) As DestinationProfile
        Dim rows As DataRow()
        Dim defaultProfile As String = "BitPay Debit " & WalletTo.DisplayName
        rows = SessionBasket.Profiles.Select("name='" & defaultProfile & "'")

        If rows.Count > 0 Then
            Return New DestinationProfile(rows(0))
        Else
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim App As DataRow = SessionBasket.Apps.Select("id = " & WalletTo.AppID)(0)

            Dim privateAddressID As Integer = 0
            Dim publicAddressID As Integer = 0
            Dim params As List(Of SqlParameter)
            Dim DT As DataTable
            Dim addressCreated As Boolean = False

            rows = SessionBasket.Addresses.Select("type=1 and name = 'BitPay Debit'")
            If rows.Count > 0 Then
                privateAddressID = rows(0)("id")
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", "BitPay Debit"))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", "BitPay Debit"))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 1))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                privateAddressID = DT.Rows(0).Item("id")
                addressCreated = True
            End If

            rows = SessionBasket.Addresses.Select("type=2 and name = 'BitPay Debit'")
            If rows.Count > 0 Then
                publicAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@company", "BitPay Debit"))
                params.Add(New SqlParameter("@address1", ""))
                params.Add(New SqlParameter("@address2", ""))
                params.Add(New SqlParameter("@city", ""))
                params.Add(New SqlParameter("@state", ""))
                params.Add(New SqlParameter("@zip", ""))
                params.Add(New SqlParameter("@country", ""))
                params.Add(New SqlParameter("@name", "BitPay Debit"))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 2))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                publicAddressID = DT.Rows(0).Item("id")
                addressCreated = True
            End If

            If addressCreated Then
                SessionBasket.Addresses = Nothing
            End If


            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@name", defaultProfile))
            params.Add(New SqlParameter("@description", ""))
            params.Add(New SqlParameter("@AddressID", privateAddressID))
            params.Add(New SqlParameter("@PublicAddressID", publicAddressID))
            params.Add(New SqlParameter("@Type", 4))
            params.Add(New SqlParameter("@destinationWallet", "DebitCard:" & App("cardExternalID") & ":" & App("apiKey")))
            params.Add(New SqlParameter("@toCoinCode", "USDC"))
            params.Add(New SqlParameter("@anonymousType", eAnonymousType.None))
            params.Add(New SqlParameter("@versionStamp", DBNull.Value))
            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            Dim ID As Integer = DT.Rows(0).Item("id")

            SessionBasket.Profiles = Nothing
            rows = SessionBasket.Profiles.Select("id=" & ID)
            Return New DestinationProfile(rows(0))
        End If
    End Function



    Public Shared Function GetSpritzBankAccountSubTypes(request As HttpRequestMessage) As HttpResponseMessage
        Dim res = [Enum].GetValues(GetType(Spritz.GraphQL.BankAccountSubType)) _
          .Cast(Of Spritz.GraphQL.BillType) _
          .Select(Function(x) New DataItem With {.ID = CInt(x), .Value = $"{x}"}) _
          .ToList()
        Return OK(request, res)
    End Function

    'Public Shared Function CreateSpritzBillAccount(request As HttpRequestMessage, req As CreateSpritzBillAccountInput) As HttpResponseMessage
    '    Dim app = SessionBasket.GetAppById(req.AppId)

    '    Dim apiClient = Biz.ApiClientFactory.CreateSpritzApiClient(SessionBasket.CurrentTheme(""), app.apiKey)
    '    Dim acc = apiClient.CreateBillAccount(req.InstitutionId, req.AccountNumber).GetAwaiter().GetResult()
    '    'Dim output = New SpritzBillAccountDto With {.Id = acc.Id, .Name = acc.Name, .Institution = acc.Institution.Name}

    '    Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
    '    Dim addressChanged As Boolean = False

    '    If req.addressID = -1 Then '"new"
    '        Dim params = New List(Of SqlParameter)
    '        params.Add(New SqlParameter("@id", -1))
    '        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
    '        params.Add(New SqlParameter("@company", p.name))
    '        params.Add(New SqlParameter("@name", p.name))
    '        params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
    '        params.Add(New SqlParameter("@type", 1))
    '        Dim dt = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
    '        req.addressID = dt.Rows(0).Item("id")
    '        SessionBasket.Addresses = Nothing
    '        addressChanged = True
    '    End If

    '    Dim pl = ParametersList.Create("@id", -1) _
    '        .Add("@customerID", ActiveCustomer.ID) _
    '        .Add("@createBy", SessionBasket.CurrentVisitor.User.ID) _
    '        .Add("@name", $"{acc.Name}. {acc.Institution}") _
    '        .Add("@description", "") _
    '        .Add("@AddressID", Nothing) _
    '        .Add("@PublicAddressID", Nothing) _
    '        .Add("@Type", eDestinationProfileType.SpritzBill) _
    '        .Add("@exchangeProviderAppId", app.id) _
    '        .Add("@destinationWallet", $"{acc.Id}") _
    '        .Add("@toCoinCode", "USDC") _
    '        .Add("@anonymousType", eAnonymousType.None) _
    '        .Add("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore) _
    '        .Add("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs)

    '    Dim dt = DB.ExecuteDTV2(CN, "spSaveProfile", pl)
    '    Dim id = CInt(dt.Rows(0).Item("id"))

    '    SessionBasket.Profiles = Nothing
    '    Dim rows = SessionBasket.Profiles.Select("id=" & id)
    '    Dim p = New ProfileViewFull(rows(0))

    '    Dim output = New SaveProfileResult()
    '    output.profile = p

    '    Return OK(request, output)
    'End Function

    Private Shared Function CreateSpritzBankAccount(request As HttpRequestMessage, req As CreateBankAccountInput) As HttpResponseMessage
        Dim app = SessionBasket.GetAppById(req.AppId)

        Dim apiClient = Biz.ApiClientFactory.CreateSpritzApiClient(SessionBasket.CurrentTheme(""), app.apiKey)
        Dim acc = apiClient.CreateUsBankAccount(New Spritz.GraphQL.UsBankAccountInput With
        {
            .AccountNumber = req.AccountNumber,
            .Email = req.Email,
            .Holder = req.Holder,
            .Name = req.Name,
            .SubType = req.SubType,
            .RoutingNumber = req.RoutingNumber,
            .OwnedByUser = req.OwnedByUser
        }).GetAwaiter().GetResult()

        'save acc.Id to p.toAddress
        Return OK(request, {})
    End Function

End Class
