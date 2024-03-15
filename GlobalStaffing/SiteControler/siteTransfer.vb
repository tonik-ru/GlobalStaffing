Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Threading.Tasks
Imports System.Web.Script.Serialization

Public Class siteTransfer
    Private Shared Function FindKey(ID As String) As String
        Return Web.HttpContext.Current.Request.Params.AllKeys.FirstOrDefault(Function(x) x.ToLower.EndsWith(ID.ToLower))
    End Function

    Public Shared Function RenderInvoice(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim T As NewTransfer = SessionBasket.PendingTransfer
        If T Is Nothing Then
            T = New NewTransfer(True)
        End If

        Dim InvoiceRaw As String = SessionBasket.InvoiceHTML(0)
        Dim ItemRaw As String = SessionBasket.InvoiceHTML(1)

        Dim output As String = ""

        Dim pRow As DataRow = Nothing
        If ReqParams("id") <> "" Then
            Dim rows As DataRow() = Nothing
            rows = SessionBasket.Profiles.Select("id = " & ReqParams("id"))
            pRow = rows(0)
        End If


        Dim ct As Integer
        If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice = False Then
            ct = 1
        ElseIf Common.ConvertInteger(pRow.Item("AnonymousType")) <> eAnonymousType.None AndAlso pRow("toCoinCode").ToString <> "BTC" AndAlso pRow("accountingCompanySale").ToString <> "" Then
            ct = 3
        Else
            ct = 2
        End If
        For invCount As Integer = 1 To ct
            Dim invoice As Invoice = Nothing
            Dim html As String = ""
            Dim invName As String = ""

            Select Case invCount
                Case eInvoiceType.Private
                    If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice = False Then
                        invName = LabelMgr.GetText(LabelMgr.eType.Label, "Invoice")
                    Else
                        invName = LabelMgr.GetText(LabelMgr.eType.Label, "Private") & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Invoice")
                    End If
                    invoice = T.PrivateInvoice
                Case eInvoiceType.Public
                    invName = LabelMgr.GetText(LabelMgr.eType.Label, "Public") & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Invoice")
                    invoice = T.PublicInvoice
                Case eInvoiceType.Sale
                    invName = LabelMgr.GetText(LabelMgr.eType.Label, "Sales") & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Invoice")
                    invoice = T.SaleInvoice
                Case eInvoiceType.Internal
                    invName = LabelMgr.GetText(LabelMgr.eType.Label, "Internal") & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Invoice")
                    invoice = T.InternalInvoice
                    If SessionBasket.CurrentVisitor.ActiveCustomer.Permission.AllowInternalInvoices = False Then
                        Continue For
                    End If
            End Select
            invoice.ExchangeFee = 0 'Val(hExchangeFee.Value)
            invoice.NetworkFee = 0 'Val(hNetworkFee.Value)

            output &= invoice.RenderHTML(invCount, ReqParams(FindKey("hReplenishAmount")))
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(output)
        Return res
    End Function

    Public Shared Function RenderLastInvoice(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim invoice As New Invoice
        invoice.Load(CN, 0, ReqParams("profileID"))
        Dim output As String = invoice.RenderHTML(eInvoiceType.Private, ReqParams(FindKey("hReplenishAmount")))

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(output)
        Return res
    End Function

    Public Shared Function Save(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim T As New NewTransfer(True)
        Dim errors As New List(Of DataItem)
        T.DestinationWallet = ReqParams(FindKey("hWalletAddress")) 'Profile("destinationWallet").ToString

        T.ProfileID = Val(ReqParams(FindKey("cboProfile")))
        T.FromCoinCode = Split(ReqParams(FindKey("cboFromCoin")), "-")(0)
        T.TypeID = Val(ReqParams(FindKey("cboType")))
        T.Amount = Val(ReqParams(FindKey("txtAmount")))
        T.EstimatedFees = Val(ReqParams(FindKey("hFee")))
        T.FeeType = Val(ReqParams(FindKey("hFeeType")))
        T.Speed = Val(ReqParams(FindKey("cboSpeed")))
        T.FrequencyID = ReqParams(FindKey("cboFrequency"))
        T.InvoiceNumber = ReqParams(FindKey("txtInvoce"))
        DateTime.TryParse(ReqParams(FindKey("txtDate")), T.InvoceDate)
        DateTime.TryParse(ReqParams(FindKey("cboPayDate")) & " " & ReqParams(FindKey("cboPayTime")), T.ExecuteDate)
        T.PO = ReqParams(FindKey("txtReference"))
        T.ReplenishAmount = Val(ReqParams(FindKey("hReplenishAmount")))
        T.WithdrawInvoiceID = ReqParams(ReqParams(FindKey("txtBankInvoiceID")))


        If T.ProfileID <= 0 Then
            errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "profileRequired")})
        Else
            Dim ProfileRow As DataRow = SessionBasket.Profiles.Select("id = " & T.ProfileID)(0)
            Dim Profile As DestinationProfile = New DestinationProfile(ProfileRow)
            'If Profile("type") <> 1 AndAlso SessionBasket.Visitor.ActiveCustomer.ExchangeApiKey = "" AndAlso Common.ConvertBoolean(Profile("useIntermediate")) = False Then
            '    errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = "Exchange API key Is required or special transfer must be activated"})
            'End If

            If T.DestinationWallet <> "123" AndAlso Profile.Type <> 4 AndAlso Common.isValidCoinAddress(Profile.toCoinCode, T.DestinationWallet) = False Then
                errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidWallet")})
            End If

            If errors.Count = 0 Then
                PopulateInvoice(1, T)
                If SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                    PopulateInvoice(2, T)
                    PopulateInvoice(3, T)
                End If

                If T.TypeID = 0 Then errors.Add(New DataItem With {.ID = FindKey("cboType"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "transferTypeRequired")})
                If T.ProfileID = 0 Then errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "profileTypeRequired")})
                If T.PrivateInvoice.TotalNoFees = 0 Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice1.1"), .Value = LabelMgr.GetText(LabelMgr.eType.Label, "private") & " " & LabelMgr.GetText(LabelMgr.eType.Err, "invoiceRequired")})
            End If

            If errors.Count = 0 Then
                If T.Amount = 0 Then
                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountRequired")})
                ElseIf T.Amount <= 50 AndAlso ReservePoolMgr.ReserveType(Profile.Type, eTransactionType.Vendor, T.DestinationWallet, T.FromCoinCode, Profile.toCoinCode, Profile.Anonymous, Profile.withdrawExchangeID) <> ReservePoolMgr.eReserveType.NoReserve Then
                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountMustBeMin")})
                Else
                    Dim avail As Decimal = SessionBasket.CheckAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer, SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet, T.Amount, T.EstimatedFees)
                    If avail < 0 Then
                        errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & FormatCurrency(T.Amount + avail)})
                    End If
                End If
            End If
            If errors.Count = 0 Then
                If T.Amount <> T.PrivateInvoice.Total Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice1.1"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidInvoiceAmount").Replace("XXX", T.PrivateInvoice.Total).Replace("YYY", T.Amount)})
            End If
            If errors.Count = 0 AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.HasPublicInvoice Then
                If T.PublicInvoice.Items.Count > 0 AndAlso T.PublicInvoice.Total <> T.PrivateInvoice.Total Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice2.1"), .Value = LabelMgr.GetText(LabelMgr.eType.Label, "public") & " " & LabelMgr.GetText(LabelMgr.eType.Err, "invalidSaleInvoiceAmount")})
                If T.SaleInvoice.Items.Count > 0 AndAlso T.SaleInvoice.Total <> T.PrivateInvoice.Total Then errors.Add(New DataItem With {.ID = FindKey("txtItemPrice3.1"), .Value = LabelMgr.GetText(LabelMgr.eType.Label, "sale") & " " & LabelMgr.GetText(LabelMgr.eType.Err, "invalidSaleInvoiceAmount")})
            End If
            If errors.Count = 0 Then

                If Profile.fiatLimit7Day > 0 OrElse Profile.fiatLimit30Day > 0 Then

                    Dim DT As DataTable = DB.ExecuteDT(CN, "spGetProfileSpent", New SqlParameter() {New SqlParameter("@profileID", T.ProfileID)})
                    If Profile.fiatLimit7Day > 0 AndAlso Profile.fiatLimit7Day < DT.Rows(0).Item("7Day") + T.Amount Then
                        errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountExceedsLimit").Replace("XXX", 7)})
                    ElseIf Profile.fiatLimit30Day > 0 AndAlso Profile.fiatLimit30Day < DT.Rows(0).Item("30Day") + T.Amount Then
                        errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds").Replace("XXX", 30)})
                    End If
                End If

                'If errors.Count = 0 Then
                '    If Profile.Type = eDestinationProfileType.BitPay Then 'binance / bitpay
                '        If T.DestinationWallet.StartsWith("card:") Then
                '            Dim Card As BitPayCard = SessionBasket.BitPayGiftCards.FirstOrDefault(Function(x) x.name = T.DestinationWallet.Replace("card:", ""))
                '            If Card.type = "fixed" Then
                '                If Card.amount.FirstOrDefault(Function(x) x = T.PrivateInvoice.TotalNoFees()) = 0 Then
                '                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount must be one of the following: $" & Join(Card.amount.Select(Function(x) x.ToString).ToArray, ", ")})
                '                End If
                '            Else
                '                If T.PrivateInvoice.TotalNoFees() < Card.minAmount OrElse T.PrivateInvoice.TotalNoFees() > Card.maxAmount Then
                '                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount must be between $" & Card.minAmount & " and $" & Card.maxAmount})
                '                End If
                '            End If
                '        ElseIf T.PrivateInvoice.TotalNoFees < 25 Then
                '            errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount must be equal Or greater than 25"})
                '        End If
                '    End If
                'End If
                'If errors.Count = 0 Then
                '    If Common.ConvertBoolean(Profile("useIntermediate")) = True AndAlso T.Amount > 11000 AndAlso Profile("type") <> 1 Then
                '        errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "Amount exceeds $11,000 for selected Profile"})
                '    End If
                'End If
                If errors.Count = 0 Then
                    If Profile.accountingCompanySale = "" AndAlso T.SaleInvoice.Items.Count > 0 Then
                        errors.Add(New DataItem With {.ID = FindKey("txtItemPrice3.1"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "qbNotLinked")})
                    ElseIf Profile.accountingCompanySale <> "" AndAlso T.SaleInvoice.Items.Count = 0 Then
                        errors.Add(New DataItem With {.ID = FindKey("txtItemPrice3.1"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "salesRecieptRequired")})
                    End If
                End If
                If errors.Count = 0 AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.IsAgreementNeeded AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.OutgoingAgreements Then
                    Dim rows As DataRow() = SessionBasket.Addresses.Select("id=" & Profile.addressID)
                    If rows(0)("triggerID").ToString = "" Then
                        errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "agreementRequired")})
                    End If
                End If
                If errors.Count = 0 Then
                    Dim ExchangeID As ExchangeService.Exchange = Profile.withdrawExchangeID

                    If T.DestinationWallet.StartsWith("card:") = False _
                            AndAlso ExchangeID = ExchangeService.Exchange.None _
                            AndAlso Profile.Type <> eDestinationProfileType.BitPay _
                            AndAlso Profile.Type <> eDestinationProfileType.BitRefill _
                            AndAlso Profile.Type <> eDestinationProfileType.Withdraw Then 'not bitpay and not withdrawal -  needs valid wallet

                        If Common.isValidCoinAddress(Profile.toCoinCode, T.DestinationWallet) = False Then
                            errors.Add(New DataItem With {.ID = FindKey("cboProfile"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletInvalid")})
                        End If
                    End If
                End If

                If errors.Count = 0 Then
                    Dim tierDT As DataTable = DB.ExecuteDT(CN, "spGetCustomerTierValidation", New SqlParameter() {
                                                                                                    New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID),
                                                                                                    New SqlParameter("@amount", T.Amount)})
                    If tierDT.Rows(0).Item(0).ToString <> "" Then
                        Dim requestLimit As String = ""
                        If SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID = SessionBasket.CurrentVisitor.User.ID Then
                            requestLimit = " <a href='#' onclick='requestTierLimit()'>" & LabelMgr.GetText(LabelMgr.eType.Label, "request tier increase") & "</a>"
                        End If
                        errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountTierError") & LabelMgr.GetText(LabelMgr.eType.Err, tierDT.Rows(0).Item(0).ToString) & requestLimit})
                    End If
                End If

                'sendwire EUR withdrawal for sasha
                'If Profile("withdrawApiKey").ToString = "AK-H3GXNQZ2-X79ZHVZ9-4PG6Z42P-YWXNMHTN" Then
                '    If T.Amount < 1500 Then
                '        errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = "EUR Withdrawal requires at least $1500"})
                '    End If
                'End If
            End If

            'If errors.Count = 0 Then
            'Dim reserveAmount As DataItem = ReservePoolMgr.CalculateReserveAmount(T.Amount,
            '                                                                     SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode,
            '                                                                     T.EstimatedFees,
            '                                                                     Profile.Type,
            '                                                                     T.TypeID,
            '                                                                     T.DestinationWallet,
            '                                                                     SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.CoinCode,
            '                                                                     Profile.toCoinCode,
            '                                                                     Profile.Anonymous,
            '                                                                     Profile.withdrawExchangeID)

            'If reserveAmount.Value > 0 Then
            '    Dim ress As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.GetReserve(reserveAmount.ID, reserveAmount.Value, reserveAmount.Value3, True, 0)

            '    If ress Is Nothing Then
            '        Throw New Exception("Not enough reserve to cover full invoice balance")
            '    End If
            'End If
            'End If

            If errors.Count = 0 Then
                SessionBasket.PendingTransfer = T
            End If
        End If



        If errors.Count = 0 Then
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Private Shared Sub PopulateInvoice(ID As Integer, T As NewTransfer)
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim Invoice As Invoice
        Select Case ID
            Case 1
                Try
                    Invoice = T.PrivateInvoice
                    Invoice.AddressID = SessionBasket.Profiles.Select("id = " & T.ProfileID)(0).Item("addressID")
                Catch ex As Exception
                    Throw New Exception("Private Receipient Address couldn't be retrieved", ex)
                End Try
            Case 2
                Try
                    Invoice = T.PublicInvoice
                    Invoice.AddressID = SessionBasket.Profiles.Select("id = " & T.ProfileID)(0).Item("publicAddressID")
                Catch ex As Exception
                    Throw New Exception("Public Receipient Address couldn't be retrieved", ex)
                End Try
            Case 3
                Invoice = T.SaleInvoice
            Case Else
                Exit Sub
        End Select

        Invoice.Memo = ReqParams(FindKey("txtMemo" & ID))
        Invoice.ExchangeFee = 0 ' reqParams(FindKey("txtExchange" & ID))
        Invoice.NetworkFee = 0 'reqParams(FindKey("txtNetword" & ID))
        Invoice.Discount = ReqParams(FindKey("txtDiscount" & ID))
        Invoice.Shipping = ReqParams(FindKey("txtShipping" & ID))
        Invoice.Tax = ReqParams(FindKey("txtTax" & ID))

        Invoice.Items.Clear()
        For i As Integer = 1 To ReqParams(FindKey("hrows" & ID))
            Dim newItem As New InvoiceItem
            newItem.Item = ReqParams(FindKey("txtItemName" & ID & "." & i))

            If newItem.Item = "" OrElse ReqParams(FindKey("txtItemPrice" & ID & "." & i)) = "" Then
                Continue For
            End If

            newItem.Price = ReqParams(FindKey("txtItemPrice" & ID & "." & i))
            newItem.Qty = ReqParams(FindKey("txtItemQty" & ID & "." & i))
            newItem.Description = ReqParams(FindKey("txtItemNote" & ID & "." & i))

            Invoice.Items.Add(newItem)
        Next
    End Sub

    Public Shared Function Initiate(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim errors As New List(Of DataItem)
        Dim T As NewTransfer = SessionBasket.PendingTransfer
        Dim Profile As DestinationProfile = Nothing
        Dim pRow As DataRow = Nothing

        If T Is Nothing Then
            errors.Add(New DataItem With {.ID = "", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "timeExpired")})
        End If

        If errors.Count = 0 Then
            Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "invoicePay", T.Amount, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"))
            If errorResponse IsNot Nothing Then
                Return errorResponse
            End If
        End If
        Dim Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim holdPayment As TransactionsApprovalRule = SessionBasket.CustomerApprovalRule(Customer.EntryWallet, ApprovalRule.eRuleType.Profile, T.ProfileID, T.Amount)
        'If holdPayment IsNot Nothing AndAlso holdPayment.IsMasterWaiting Then
        '    Dim mobileNumber As String = SessionBasket.SMSNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.MasterUserCriticalAlert)
        '    If String.IsNullOrEmpty(SessionBasket.SMSRequest(mobileNumber)) = False Then
        '        errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "adminMustConfirm")})
        '    End If
        'End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim scheduleID As Integer = 0
            Dim DT As DataTable
            Dim params As List(Of SqlParameter)

            pRow = SessionBasket.Profiles.Select("id = " & T.ProfileID)(0)
            Profile = New DestinationProfile(pRow)

            If T.FrequencyID > 0 Then
                'create schedule

                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", 0))
                params.Add(New SqlParameter("@customerID", Customer.ID))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@destinationProfileID", T.ProfileID))
                params.Add(New SqlParameter("@startDate", If(T.ExecuteDate > Now, T.ExecuteDate, Today)))
                params.Add(New SqlParameter("@interval", T.FrequencyID))
                params.Add(New SqlParameter("@coinCode", T.FromCoinCode))
                params.Add(New SqlParameter("@amount", T.Amount))
                params.Add(New SqlParameter("@transactionSpeeed", T.Speed))
                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                DT = DB.ExecuteDT(CN, "spSaveSchedule", params.ToArray)
                scheduleID = DT.Rows(0).Item("id")
                SessionBasket.Schedules = Nothing
            End If

            If T.DestinationWallet = "123" Then
                T.DestinationWallet = ""
            End If


            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", Customer.ID))
            params.Add(New SqlParameter("@type", T.TypeID))
            If scheduleID > 0 Then params.Add(New SqlParameter("@scheduleID", scheduleID))
            params.Add(New SqlParameter("@destinationProfileID", T.ProfileID))
            params.Add(New SqlParameter("@fromWallet", Customer.EntryWallet.Address))
            params.Add(New SqlParameter("@toWallet", T.DestinationWallet))
            params.Add(New SqlParameter("@fromCoinCode", T.FromCoinCode))
            params.Add(New SqlParameter("@toCoinCode", Profile.toCoinCode))
            params.Add(New SqlParameter("@fromAmountFiat", T.Amount))
            params.Add(New SqlParameter("@fromAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.FromCoinCode, Customer.fiatCode, T.Amount).GetAwaiter.GetResult))
            params.Add(New SqlParameter("@toAmountFiat", T.Amount))
            params.Add(New SqlParameter("@toAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(Profile.toCoinCode, Customer.fiatCode, T.Amount).GetAwaiter.GetResult))
            params.Add(New SqlParameter("@confirmStatus", If(holdPayment Is Nothing, eTransactionStatus.Pending, eTransactionStatus.AdminConfirmation)))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@transactionSpeeed", T.Speed))
            params.Add(New SqlParameter("@estimateFee", T.EstimatedFees))
            params.Add(New SqlParameter("@network", Profile.PreferredNetwork))
            params.Add(New SqlParameter("@fromNetwork", Customer.EntryWallet.Network))

            If Profile.exchangeProviderType > 0 Then
                params.Add(New SqlParameter("@exchangeProviderType", Profile.exchangeProviderType))
            ElseIf Customer.allowSystemExchange Then
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
            Else
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.Defi))
            End If

            If holdPayment IsNot Nothing Then
                If holdPayment.Rule IsNot Nothing Then
                    params.Add(New SqlParameter("@approveRuleId", holdPayment.Rule.ID))
                End If
                params.Add(New SqlParameter("@approveById", holdPayment.ApproveBy1aID))
            End If

            If T.FeeType = eFeeType.GlossBased Then
                params.Add(New SqlParameter("@fromAmountFixed", 1))
                params.Add(New SqlParameter("@toAmountFixed", 1))
            End If


            If T.ExecuteDate > Now Then params.Add(New SqlParameter("@createDate", T.ExecuteDate))
            If T.ReplenishAmount > 0 Then params.Add(New SqlParameter("@replenishAmountFiat", T.ReplenishAmount))
            If T.WithdrawInvoiceID <> "" Then params.Add(New SqlParameter("@withdrawInvoiceID", T.WithdrawInvoiceID))


            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim res As DateTime = client.GetEstimatedFinishDate(T.Amount, Val(ReqParams("urgency") + 1))
            Dim span As New TimeSpan(res.Ticks)
            span = span.Subtract(New TimeSpan(Now.Ticks))
            If Profile.Anonymous <> eAnonymousType.None Then
                span = span.Add(New TimeSpan(0, 30, 0))
            End If
            params.Add(New SqlParameter("@timeToComplete", span.Ticks))

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
            If Customer.EntryWallet.IsBB Then
                params.Add(New SqlParameter("@fromWalletBB", Customer.EntryWallet.bbWallet))
            End If
            Dim bbW = SessionBasket.AppBB(T.DestinationWallet, Profile.toCoinCode)
            If bbW IsNot Nothing Then
                params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
            End If

            DT = Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
            Dim transactionID As Integer = DT.Rows(0).Item("id")

            'Dim reserves As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.ReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID, SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID)
            'If reserves IsNot Nothing Then
            '    ReservePoolMgr.SaveReserveLock(transactionID, reserves)
            '    ReservePoolMgr.ReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID, 0) = Nothing
            '    'ReservePoolMgr.ResetPool(SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID)
            'End If

            T.PrivateInvoice.Save(CN, 1, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
            If T.PublicInvoice.Items.Count > 0 Then T.PublicInvoice.Save(CN, 2, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)
            If T.SaleInvoice.Items.Count > 0 Then T.SaleInvoice.Save(CN, 3, transactionID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)

            Notifications.SendPaymentNotification(Profile.Name, FormatCurrency(T.Amount), transactionID, "", holdPayment)
        End If

        If errors.Count = 0 Then
            Dim wallet = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet
            SessionBasket.PendingTransfer = Nothing
            SessionBasket.ResetAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID, wallet.Address, wallet.CoinCode)

            pRow("lastTransaction") = Now
            pRow("fiatLimit7day") = Common.ConvertDecimal(pRow("fiatLimit7day")) + T.Amount
            pRow("fiatLimit30day") = Common.ConvertDecimal(pRow("fiatLimit30day")) + T.Amount
            SessionBasket.Profiles = SessionBasket.Profiles

            'Dim data As String = "[{""wallet"":""" & T.DestinationWallet & """,""walletname"":""" & Profile("name").ToString & """, ""walletdesc"":""" & Left(Profile("description").ToString, 25) & """, ""amount"":""" & FormatCurrency(T.Amount) & """}]"
            Dim out As New Confirmation With {.wallet = T.DestinationWallet, .walletname = Profile.Name, .walletdesc = Left(Profile.Description, 25), .amount = FormatCurrency(T.Amount), .sourcewallet = SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address, .blockchain = "https://etherscan.io/address/" & SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.Address}

            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(js.Serialize(out), Encoding.UTF8, "application/json")
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function
    Public Shared Function InitiateQuickPay(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim errors As New List(Of DataItem)

        Dim profileRow As DataRow = SessionBasket.Profiles.Select("id = " & ReqParams("hProfileID"))(0)
        Dim Profile As DestinationProfile = New DestinationProfile(profileRow)
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim toAddress As String = ""
        Dim network As String = ReqParams("hNetwork")
        Dim cboCurrency = Split(ReqParams("cboCurrency"), "-")
        Dim toCoin As String = profileRow("toCoinCode").ToString
        Dim enteredAmount As Decimal = Val(ReqParams("txtAmount"))
        Dim fees As Decimal = Val(ReqParams(FindKey("hFee")))
        Dim Direction As eTransferDirection = Val(ReqParams("hSendType"))
        Dim feeType As eFeeType = Val(ReqParams("hFeeType"))
        Dim Gurantee As Boolean = (ReqParams("hGuarantee") = "2")
        Dim prefill As Integer = Val(ReqParams("hPrefill"))
        Dim wireNote As String = ReqParams("txtWireNote")

        If cboCurrency(0).ToLower = "usd" Then
            cboCurrency(0) = "USDC"
            cboCurrency(1) = "ETH"
        End If
        Dim CoinCurrency = ActiveCustomer.Coin(cboCurrency(0), cboCurrency(1))
        Dim WalletFrom As Account = Nothing

        If String.IsNullOrEmpty(ReqParams("cboFrom")) = False Then
            WalletFrom = ActiveCustomer.Accounts.FindAccount(ReqParams("cboFrom"))
        End If
        If WalletFrom Is Nothing Then
            WalletFrom = ActiveCustomer.EntryWallet
        End If

        Dim usdcAmount As Decimal
        Dim fromAmount As Decimal
        Dim fiatAmount As Decimal

        If CoinCurrency.CoinCode = WalletFrom.CoinCode Then
            fromAmount = enteredAmount
        Else
            fromAmount = CDec(CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, WalletFrom.CoinCode, enteredAmount).GetAwaiter.GetResult)
        End If

        usdcAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(WalletFrom.CoinCode, "USDC", fromAmount).GetAwaiter.GetResult())
        If CoinCurrency.CoinCode = ActiveCustomer.fiatCode Then
            fiatAmount = enteredAmount
        Else
            fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, ActiveCustomer.fiatCode, enteredAmount).GetAwaiter.GetResult())
        End If

        If ReqParams.AllKeys.FirstOrDefault(Function(x) x = "txtInvoiceID") IsNot Nothing Then
            'bitpay invoice
            Dim client As New GlobalStaffingCrypto.ExchangeService.TokensExchangeServiceClient
            Dim info As ExchangeService.BitPayInvoiceInfo
            Try
                info = client.GetBitPayInvoiceInfo(ReqParams("txtInvoiceID"), cboCurrency(0))
            Catch ex As Exception
                info = Nothing
            End Try
            If info Is Nothing Then
                errors.Add(New DataItem With {.ID = "txtInvoiceID", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidInvoice")})
            Else
                enteredAmount = info.Price
                toCoin = info.Asset
            End If
        Else
            If Profile.toAddress.Replace("123", "") = "" AndAlso ReqParams("txtToAddress") = "" Then
                If Profile.withdrawExchangeID > ExchangeService.Exchange.None OrElse Profile.Type = eDestinationProfileType.Withdraw Then
                    'wallet not needed
                ElseIf Profile.Type <> eDestinationProfileType.SpritzBill Then
                    errors.Add(New DataItem With {.ID = "txtToAddress", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletRequired2")})
                End If
            ElseIf Profile.toAddress.Replace("123", "") <> "" Then
                toAddress = Profile.toAddress
                If String.IsNullOrEmpty(Profile.PreferredNetwork) = False Then
                    network = Profile.PreferredNetwork
                End If
            Else
                toAddress = ReqParams("txtToAddress").Replace("123", "")
                If toAddress <> "123" AndAlso Profile.Type <> eDestinationProfileType.BitPay AndAlso Profile.Type <> eDestinationProfileType.BitRefill Then
                    If network <> "" Then
                        Dim n = SessionBasket.AvailableNetworks(toCoin).FirstOrDefault(Function(x) x.ID = network)
                        If Regex.IsMatch(toAddress, n.Value2) = False Then
                            errors.Add(New DataItem With {.ID = FindKey("txtToAddress"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletInvalid2")})
                        End If
                    ElseIf Common.isValidCoinAddress(toCoin, toAddress) = False Then
                        errors.Add(New DataItem With {.ID = FindKey("txtToAddress"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletInvalid2")})
                    End If
                End If
            End If
        End If

        If Direction = eTransferDirection.Receiving AndAlso WalletFrom.Type = eAccountType.Exchange Then
            errors.Add(New DataItem With {.ID = "cboFrom", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "exchangeDirection")})
        ElseIf usdcAmount = 0 Then
            errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountRequired")})
        ElseIf usdcAmount <= 50 Then
            errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountMustBeMin")})
        Else
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            If Profile.fiatLimit7Day > 0 OrElse Profile.fiatLimit30Day > 0 Then

                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetProfileSpent", New SqlParameter() {New SqlParameter("@profileID", Profile.ID)})
                If Profile.fiatLimit7Day > 0 AndAlso Profile.fiatLimit7Day < DT.Rows(0).Item("7Day") + usdcAmount Then
                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountExceedsLimit").Replace("XXX", 7)})
                ElseIf Profile.fiatLimit30Day > 0 AndAlso Profile.fiatLimit30Day < DT.Rows(0).Item("30Day") + usdcAmount Then
                    errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountExceedsLimit").Replace("XXX", 30)})
                End If
            End If

            If errors.Count = 0 Then
                If WalletFrom.Type = eAccountType.IncomeWallet Then
                    Dim avail As Decimal = SessionBasket.CheckAvailableFunds(ActiveCustomer, WalletFrom, fromAmount, fees)
                    If avail < 0 Then
                        errors.Add(New DataItem With {.ID = FindKey("txtAmount"), .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & Common.FormatAmount(WalletFrom.CoinCode, fromAmount + avail)})
                    End If
                Else
                    If WalletFrom.CoinCode.ToLower <> "btc" Then
                        Dim avail As Decimal = SessionBasket.AvailableFeeFunds(ActiveCustomer.ID).Value
                        If avail + Math.Abs(Math.Min(ActiveCustomer.feeReplenishMin, 0)) - fees < 0 Then
                            avail = SessionBasket.CheckAvailableFunds(ActiveCustomer, ActiveCustomer.EntryWallet, 0, fees)
                            If avail + Math.Abs(Math.Min(ActiveCustomer.feeReplenishMin, 0)) < 0 Then
                                errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughForFees").Replace("~FEE~", FormatCurrency(fees))})
                            End If
                        End If
                    End If

                    If errors.Count = 0 Then
                        Dim avail As Decimal = SessionBasket.CheckAvailableFunds(ActiveCustomer, WalletFrom, fromAmount, 0)
                        If avail < 0 Then
                            errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & Common.FormatAmount(WalletFrom.CoinCode, fromAmount + avail) & If(CoinCurrency.isFiat, "", "<br/>" & LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFundsExt") & Common.FormatAmount(WalletFrom.CoinCode, fromAmount))})
                        End If
                    End If
                End If
            End If

            If WalletFrom.CoinCode.ToLower = "btc" Then
                Dim C As CryptoCoin
                If WalletFrom.IsBB Then
                    C = ActiveCustomer.Coin("BBBTC", "BB")
                Else
                    C = ActiveCustomer.Coin("BTC", "BTC")
                End If
                Dim temp As Decimal = CDec(Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(WalletFrom.IsBB, WalletFrom.bbWallet, WalletFrom.Address), C)).GetAwaiter.GetResult())
                Dim coinAmount As Decimal = temp / CDec(Math.Pow(10, C.Decimals))
                Dim neededAmount As Decimal
                If CoinCurrency.CoinCode.ToLower <> "btc" Then
                    neededAmount = CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, "USD", fromAmount).GetAwaiter.GetResult
                    neededAmount = CoinRates.GetAmountFromFiatAsync("BTC", "USD", neededAmount).GetAwaiter.GetResult
                Else
                    neededAmount = fromAmount
                End If

                Dim btcFees As Decimal = Math.Round(CoinRates.GetAmountFromFiatAsync(WalletFrom.CoinCode, "USD", GasMgr.NetworkFeeV2(WalletFrom.CoinCode, WalletFrom.Network, eTransferSpeed.Normal)).GetAwaiter.GetResult, 8)
                If neededAmount > coinAmount Then
                    errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & coinAmount - btcFees & " " & CoinCurrency.CoinCode})
                ElseIf neededAmount > coinAmount - btcFees Then
                    'todo need make warning
                    errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFundsWFee") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & coinAmount - btcFees & " " & CoinCurrency.CoinCode})
                End If
            End If

            If errors.Count = 0 Then
                Dim tierDT As DataTable = DB.ExecuteDT(CN, "spGetCustomerTierValidation", New SqlParameter() {
                                                                                                    New SqlParameter("@customerID", ActiveCustomer.ID),
                                                                                                    New SqlParameter("@amount", usdcAmount)})
                If tierDT.Rows(0).Item(0).ToString <> "" Then
                    Dim requestLimit As String = ""
                    If ActiveCustomer.MasterUserID = SessionBasket.CurrentVisitor.User.ID Then
                        requestLimit = " <a href='#' onclick='requestTierLimit()'>" & LabelMgr.GetText(LabelMgr.eType.Label, "request tier increase") & "</a>"
                    End If

                    errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountTierError") & LabelMgr.GetText(LabelMgr.eType.Err, tierDT.Rows(0).Item(0).ToString) & requestLimit})
                End If
            End If

            'If errors.Count = 0 AndAlso ReqParams.AllKeys.FirstOrDefault(Function(x) x = "txtInvoiceID") Is Nothing Then
            '    'not bitpay invoice.  
            '    'bitpay Invoice set reserves during validation

            '    Dim reserveAmount As DataItem = ReservePoolMgr.CalculateReserveAmount(usdcAmount,
            '                                                                         SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode,
            '                                                                         Val(ReqParams(FindKey("hFee"))),
            '                                                                         Profile.Type,
            '                                                                         eTransactionType.Vendor,
            '                                                                         toAddress,
            '                                                                         SessionBasket.CurrentVisitor.ActiveCustomer.EntryWallet.CoinCode,
            '                                                                         toCoinCode,
            '                                                                         Profile.Anonymous,
            '                                                                         Profile.withdrawExchangeID)

            '    If reserveAmount.Value > 0 Then
            '        Dim ress As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.GetReserve(reserveAmount.ID, reserveAmount.Value, reserveAmount.Value3, True, 0)

            '        If ress Is Nothing Then
            '            errors.Add(New DataItem With {.ID = "critical", .Value = "Not enough reserve to cover full invoice balance " & reserveAmount.Value & " (" & reserveAmount.Value3 & ")"})

            '            Dim js As New Script.Serialization.JavaScriptSerializer()
            '            js.RecursionLimit = 500

            '            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            '            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            '            Return res
            '        End If
            '    End If
            'End If
        End If

        Dim holdPayment As TransactionsApprovalRule = SessionBasket.CustomerApprovalRule(WalletFrom, ApprovalRule.eRuleType.Profile, Profile.ID, fiatAmount)
        'If holdPayment Then
        '    Dim mobileNumber As String = SessionBasket.SMSNotifications(ActiveCustomer.ID, eNotificationType.MasterUserCriticalAlert)
        '    If String.IsNullOrEmpty(SessionBasket.SMSRequest(mobileNumber)) = False Then
        '        errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "adminMustConfirm")})
        '    End If
        'End If

        If errors.Count = 0 Then
            Dim errorResponse = siteCommon.IsAuthenticatedV2(Request, "quickPay", usdcAmount, LabelMgr.GetText(LabelMgr.eType.Label, "Authentication Needed"))
            If errorResponse IsNot Nothing Then
                Return errorResponse
            End If
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim fromAddress As String
            Dim fromCoin As String

            If WalletFrom.Type = eAccountType.Exchange Then
                fromAddress = "accID: " & WalletFrom.ID
                fromCoin = toCoin
            Else
                fromAddress = WalletFrom.Address
                fromCoin = WalletFrom.CoinCode
            End If

            Dim scheduleID As Integer = 0
            Dim DT As DataTable
            Dim params As List(Of SqlParameter)

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor)) 'vendor
            params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
            params.Add(New SqlParameter("@fromWallet", fromAddress))
            params.Add(New SqlParameter("@toWallet", toAddress))
            params.Add(New SqlParameter("@fromCoinCode", fromCoin))
            params.Add(New SqlParameter("@toCoinCode", toCoin))

            Dim sendWyreWithdraw As Boolean = False
            If WalletFrom.Type = eAccountType.Exchange Then
                If SessionBasket.Apps.Select("id = " & WalletFrom.AppID)(0)("exchangeID") = eExchangeType.SendWyre Then 'wyre withdraw fees are always included into amount
                    sendWyreWithdraw = True
                End If
            End If

            If CoinCurrency.isFiat = False AndAlso (Direction = eTransferDirection.Sending OrElse feeType = eFeeType.GlossBased) Then
                Dim convertedAmount As Decimal


                If prefill > 0 AndAlso prefill < 100 Then
                    convertedAmount = SessionBasket.AvailableFunds(ActiveCustomer.ID, WalletFrom.Address, WalletFrom.CoinCode).availableCoin

                    If WalletFrom Is SessionBasket.Visitor.ActiveCustomer.EntryWallet AndAlso sendWyreWithdraw = False Then
                        Dim cf = SessionBasket.
                            CheckFeeFunds(ActiveCustomer, fees, 0, 0, 0)
                        Select Case cf("result")
                            Case "confirm", "success"
                                If WalletFrom.CoinCode = "USDC" Then
                                    convertedAmount -= cf("needed")
                                Else
                                    convertedAmount -= CDec(CoinRates.GetAmountFromCoinAsync("USDC", WalletFrom.CoinCode, cf("needed")).GetAwaiter.GetResult)
                                End If
                        End Select
                    End If

                    If sendWyreWithdraw = False Then
                        If WalletFrom.CoinCode = "ETH" OrElse WalletFrom.CoinCode = "BTC" Then
                            Dim maxGasSpeed As String
                            Select Case Val(ReqParams("cboSpeed"))
                                Case eTransferSpeed.Safe : maxGasSpeed = "safeLow"
                                Case eTransferSpeed.Normal : maxGasSpeed = "average"
                                Case eTransferSpeed.Fast : maxGasSpeed = "fast"
                                Case eTransferSpeed.Urgent : maxGasSpeed = "fastest"
                                Case eTransferSpeed.Immediate : maxGasSpeed = "fastest"
                                Case Else : maxGasSpeed = Nothing
                            End Select
                            Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                            Dim privateKey = vault.GetString(0, New VaultClient.StorageKey(WalletFrom.PrivateKeyID))

                            Dim Coin = ActiveCustomer.Coin(WalletFrom.CoinCode, WalletFrom.Network)
                            Dim gas = CDec(GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(privateKey, toAddress, Coin, convertedAmount * CDec(Math.Pow(10, Coin.Decimals)), maxGasSpeed).GetAwaiter.GetResult)
                            If Coin.isBtcBlockchain Then
                                convertedAmount -= gas * 1.1 / CDec(Math.Pow(10, Coin.Decimals))
                            ElseIf Coin.isEthBlockchain Then
                                Dim gasPrice = CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice(maxGasSpeed))
                                convertedAmount -= gas * gasPrice / CDec(Math.Pow(10, Coin.Decimals))
                            End If
                        End If
                    End If

                    convertedAmount = convertedAmount * prefill / 100
                    fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, ActiveCustomer.fiatCode, convertedAmount).GetAwaiter.GetResult())
                ElseIf prefill = 100 Then
                    convertedAmount = -100
                Else
                    If CoinCurrency.CoinCode = WalletFrom.CoinCode Then
                        convertedAmount = enteredAmount
                    Else
                        convertedAmount = CDec(CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, WalletFrom.CoinCode, enteredAmount).GetAwaiter.GetResult)
                    End If
                End If

                If Direction = eTransferDirection.Sending Then
                    params.Add(New SqlParameter("@fromAmount", convertedAmount))
                    params.Add(New SqlParameter("@fromAmountFixed", 1))
                    If Direction = eTransferDirection.Sending OrElse feeType = eFeeType.GlossBased Then
                        params.Add(New SqlParameter("@toAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(toCoin, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult))

                        If feeType = eFeeType.GlossBased Then
                            params.Add(New SqlParameter("@toAmountFixed", 1))
                        End If
                    End If
                End If
            End If
            If CoinCurrency.isFiat = False AndAlso (Direction = eTransferDirection.Receiving) Then
                If prefill > 0 Then
                    Throw New Exception("use case not supported")
                End If

                Dim convertedAmount As Decimal
                If CoinCurrency.CoinCode = toCoin Then
                    convertedAmount = enteredAmount
                Else
                    convertedAmount = CDec(CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, toCoin, enteredAmount).GetAwaiter.GetResult)
                End If
                params.Add(New SqlParameter("@toAmount", convertedAmount))
                params.Add(New SqlParameter("@toAmountFixed", 1))
                If Direction = eTransferDirection.Receiving Then
                    params.Add(New SqlParameter("@fromAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoin, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult))
                End If
            End If
            If CoinCurrency.isFiat Then
                If prefill > 0 Then
                    Throw New Exception("use case not supported")
                End If

                Dim convertedAmount As Decimal
                If CoinCurrency.CoinCode = toCoin Then
                    convertedAmount = fiatAmount
                Else
                    convertedAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(fromCoin, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult)
                End If
                params.Add(New SqlParameter("@toAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(toCoin, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult))
                If sendWyreWithdraw = False Then
                    params.Add(New SqlParameter("@fromAmount", If(prefill < 0, prefill, convertedAmount)))
                ElseIf prefill >= 0 Then
                    params.Add(New SqlParameter("@fromAmount", convertedAmount))
                Else
                    params.Add(New SqlParameter("@fromAmount", convertedAmount * Math.Abs(prefill) / 100))
                End If
            End If

            params.Add(New SqlParameter("@fromAmountFiat", fiatAmount))
            params.Add(New SqlParameter("@toAmountFiat", fiatAmount))

            params.Add(New SqlParameter("@confirmStatus", If(holdPayment Is Nothing, eTransactionStatus.Pending, eTransactionStatus.AdminConfirmation)))
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@transactionSpeeed", Val(ReqParams("cboSpeed"))))
            If wireNote <> "" Then params.Add(New SqlParameter("@notes", wireNote))

            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim res As DateTime = client.GetEstimatedFinishDate(fiatAmount, Val(ReqParams("urgency") + 1))
            Dim span As New TimeSpan(res.Ticks)
            span = span.Subtract(New TimeSpan(Now.Ticks))
            If Common.ConvertInteger(Profile.Anonymous) <> eAnonymousType.None Then
                span = span.Add(New TimeSpan(0, 30, 0))
            End If
            params.Add(New SqlParameter("@timeToComplete", span.Ticks))
            params.Add(New SqlParameter("@estimateFee", fees))
            params.Add(New SqlParameter("@network", network))
            params.Add(New SqlParameter("@fromNetwork", WalletFrom.Network))

            If Profile.exchangeProviderType > 0 Then
                params.Add(New SqlParameter("@exchangeProviderType", Profile.exchangeProviderType))
            ElseIf ActiveCustomer.allowSystemExchange Then
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
            Else
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.Defi))
            End If

            If holdPayment IsNot Nothing Then
                If holdPayment.Rule IsNot Nothing Then
                    params.Add(New SqlParameter("@approveRuleId", holdPayment.Rule.ID))
                End If
                params.Add(New SqlParameter("@approveById", holdPayment.ApproveBy1aID))
            End If

            If ReqParams("txtInvoiceID") <> "" Then
                'bitpay invoice
                params.Add(New SqlParameter("@withdrawInvoiceID", ReqParams("txtInvoiceID")))
            End If

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
            If WalletFrom.IsBB Then
                params.Add(New SqlParameter("@fromWalletBB", WalletFrom.bbWallet))
            End If
            Dim bbW = SessionBasket.AppBB(toAddress, toCoin)
            If bbW IsNot Nothing Then
                params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
            End If

            DT = Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
            Dim transactionID As Integer = DT.Rows(0).Item("id")

            'Dim reserves As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.ReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID, SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID)
            'If reserves IsNot Nothing Then
            '    ReservePoolMgr.SaveReserveLock(transactionID, reserves)
            '    ReservePoolMgr.ReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID, 0) = Nothing
            '    'ReservePoolMgr.ResetPool(SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID)
            'End If

            If WalletFrom.Type = eAccountType.IncomeWallet Then
                Dim PublicInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
                Dim PrivateInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
                Dim SalesInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}

                PrivateInvoice.AddressID = Profile.addressID
                PrivateInvoice.ExchangeFee = 0 'reqParams("hExchangeFee")
                PrivateInvoice.NetworkFee = 0 'reqParams("hNetworkFee")
                Dim newItem As New InvoiceItem
                newItem.Item = Profile.Name
                newItem.Price = usdcAmount
                newItem.Qty = 1
                newItem.Description = ""
                PrivateInvoice.Items.Add(newItem)


                PublicInvoice.AddressID = Profile.publicAddressID
                PublicInvoice.ExchangeFee = 0 'reqParams("hExchangeFee")
                PublicInvoice.NetworkFee = 0 'reqParams("hNetworkFee")
                newItem = New InvoiceItem
                newItem.Item = Profile.Name
                newItem.Price = usdcAmount
                newItem.Qty = 1
                newItem.Description = ""
                PublicInvoice.Items.Add(newItem)

                SalesInvoice.AddressID = Profile.publicAddressID
                SalesInvoice.ExchangeFee = 0 'reqParams("hExchangeFee")
                SalesInvoice.NetworkFee = 0 'reqParams("hNetworkFee")
                newItem = New InvoiceItem
                newItem.Item = Profile.Name
                newItem.Price = usdcAmount
                newItem.Qty = 1
                newItem.Description = ""
                SalesInvoice.Items.Add(newItem)


                PrivateInvoice.Save(CN, 1, transactionID, ActiveCustomer.ID)
                If ActiveCustomer.HasPublicInvoice Then
                    PublicInvoice.Save(CN, 2, transactionID, ActiveCustomer.ID)
                    SalesInvoice.Save(CN, 3, transactionID, ActiveCustomer.ID)
                End If
            End If
            Notifications.SendPaymentNotification(Profile.Name, FormatCurrency(fiatAmount), transactionID, "", holdPayment)
        End If

        If errors.Count = 0 Then
            SessionBasket.PendingTransfer = Nothing
            SessionBasket.ResetAvailableFunds(ActiveCustomer.ID, WalletFrom.Address, WalletFrom.CoinCode)

            profileRow("lastTransaction") = Now
            profileRow("fiatLimit7day") = Common.ConvertDecimal(profileRow("fiatLimit7day")) + fiatAmount
            profileRow("fiatLimit30day") = Common.ConvertDecimal(profileRow("fiatLimit30day")) + fiatAmount
            SessionBasket.Profiles = SessionBasket.Profiles

            Dim disclaimer As String = ""
            If cboCurrency(0) <> ActiveCustomer.coinCode Then
                disclaimer = "<br/><span class='muted smaller'>(" & LabelMgr.GetText(LabelMgr.eType.Label, "estimated based on") & enteredAmount & " " & cboCurrency(0) & ")</span>"
            End If
            'Dim data As String = "[{""wallet"":""" & T.DestinationWallet & """,""walletname"":""" & Profile("name").ToString & """, ""walletdesc"":""" & Left(Profile("description").ToString, 25) & """, ""amount"":""" & FormatCurrency(T.Amount) & """}]"
            Dim out As New Confirmation With {.wallet = toAddress, .walletname = Profile.Name, .walletdesc = Left(profileRow("description").ToString, 25), .amount = FormatCurrency(fiatAmount) & disclaimer, .sourcewallet = WalletFrom.Address, .blockchain = "https://etherscan.io/address/" & WalletFrom.Address}

            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(js.Serialize(out), Encoding.UTF8, "application/json")
            Return res
        Else
            Dim js As New Script.Serialization.JavaScriptSerializer()
            js.RecursionLimit = 500

            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Public Shared Function ValidateBitpayInvoice(WalletFrom As Account) As BitpayValidation
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim output As New BitpayValidation
        output.Errors = New List(Of DataItem)
        Dim cboCurrency = Split(ReqParams("cboCurrency"), "-")
        Dim client As New GlobalStaffingCrypto.ExchangeService.TokensExchangeServiceClient
        Dim info As ExchangeService.BitPayInvoiceInfo
        Try
            info = client.GetBitPayInvoiceInfo(ReqParams("txtInvoiceID"), cboCurrency(0))
        Catch ex As Exception
            info = Nothing
        End Try
        If info Is Nothing Then
            output.Errors.Add(New DataItem With {.ID = "txtInvoiceID", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidInvoice")})
        Else
            output.Amount = info.Price
            output.Asset = info.Asset
            Dim CoinCurrency = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(cboCurrency(0), cboCurrency(1))
            Dim usdcAmount As Decimal
            If CoinCurrency.CoinCode = "USDC" Then
                usdcAmount = output.Amount
            Else
                usdcAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, "USDC", output.Amount).GetAwaiter.GetResult())
            End If
            If SessionBasket.AvailableFunds(WalletFrom.Address, WalletFrom.CoinCode) < output.Amount Then
                output.Errors.Add(New DataItem With {.ID = "txtInvoiceID", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountRequired")})
            Else
                Dim avail As Decimal = SessionBasket.CheckAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer, WalletFrom, usdcAmount, Val(ReqParams("hFee")))
                If avail < 0 Then
                    output.Errors.Add(New DataItem With {.ID = "txtInvoiceID", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds") & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & FormatCurrency(usdcAmount + avail)})
                End If
            End If


            'If output.Errors.Count = 0 Then
            '    If SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID <= 0 Then
            '        output.Warning = "Reserve not found to cover full invoice balance"
            '    Else
            '        Dim Profile = SessionBasket.Profiles.Select("id = " & ReqParams("hProfileID")).Select(Function(x) New DestinationProfile(x))(0)

            '        Dim reserveAmount As DataItem = ReservePoolMgr.CalculateReserveAmount(usdcAmount,
            '                                                                             SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode,
            '                                                                             Val(ReqParams("hFee")),
            '                                                                             eDestinationProfileType.BitPay,
            '                                                                             eTransactionType.Vendor,
            '                                                                             ReqParams("txtInvoiceID"),
            '                                                                             WalletFrom.CoinCode,
            '                                                                             output.Asset,
            '                                                                             Profile.Anonymous,
            '                                                                             Profile.withdrawExchangeID)
            '        If reserveAmount.Value > 0 Then
            '            Dim ress As List(Of GlobalStaffing.ReserveAmount) = ReservePoolMgr.GetReserve(reserveAmount.ID, reserveAmount.Value, reserveAmount.Value3, True, 0)

            '            If ress Is Nothing Then
            '                Throw New Exception("Not enough reserve to cover full invoice balance")
            '            End If
            '        End If
            '    End If
            'End If
        End If

        Return output
    End Function

    Structure BitpayValidation
        Public Amount As Decimal
        Public Asset As String
        Public Warning As String
        Public Errors As List(Of DataItem)
    End Structure

    Public Shared Function TransferETA(Request As HttpRequestMessage, IncludeETA As Boolean) As HttpResponseMessage
        Dim errors As New List(Of DataItem)
        Dim output As New Dictionary(Of String, Object)

        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim amount As Decimal
        Dim IncludeAvailableNetworkHTML As Boolean = Val(ReqParams("networkHTML"))
        Dim speed As eTransferSpeed = Val(ReqParams("cboSpeed"))

        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim WalletFrom As Account = Nothing
        If ReqParams("cboFrom") <> "" Then
            WalletFrom = ActiveCustomer.Accounts.FindAccount(ReqParams("cboFrom"))
        Else
            WalletFrom = ActiveCustomer.EntryWallet
        End If

        Dim CoinFrom = ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Key = WalletFrom.CoinCode & "-" & WalletFrom.Network OrElse (x.Key = "USDC-ETH" AndAlso WalletFrom.Type = eAccountType.Exchange AndAlso WalletFrom.CoinCode.Length > 6)).Value
        Dim CoinTo As GlobalStaffingCrypto.CryptoCoin
        Dim CoinCurrency As GlobalStaffingCrypto.CryptoCoin
        Dim Profile As DataRow = Nothing
        Dim Direction As eTransferDirection = Val(ReqParams("hSendType"))
        Dim Gurantee As Boolean = (ReqParams("hGuarantee") = "2")
        Dim network = "ETH"
        Dim cboCurrency = Split(ReqParams("cboCurrency"), "-")
        If ReqParams("hProfileID") <> "" Then
            Profile = SessionBasket.Profiles.Select("id = " & ReqParams("hProfileID"))(0)
        End If

        If cboCurrency(0) <> "" Then
            If cboCurrency(0).ToLower = "btc" Then network = "BTC"
            If cboCurrency(0).ToLower = "usd" Then
                cboCurrency(0) = "USDC"
                cboCurrency(1) = "ETH"
                network = "ETH"
            End If
            CoinCurrency = ActiveCustomer.Coin(cboCurrency(0), cboCurrency(1))

            If Profile Is Nothing Then
                CoinTo = CoinCurrency
            ElseIf {"GBP", "EUR"}.Contains(Profile("toCoinCode").ToUpper) Then
                CoinTo = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = Profile("toCoinCode").ToUpper, .Decimals = 0, .ContractAddress = "", .Network = "FIAT"}
            Else
                If Profile("preferredNetwork").ToString <> "" Then
                    network = Profile("preferredNetwork").ToString
                ElseIf Profile("toCoinCode").tolower = "btc" Then
                    network = "btc"
                Else
                    network = "ETH"
                End If
                CoinTo = ActiveCustomer.Coin(Profile("toCoinCode"), network)
            End If
        Else
            If Profile("preferredNetwork").ToString <> "" Then
                network = Profile("preferredNetwork").ToString
            ElseIf Profile("toCoinCode").tolower = "btc" Then
                network = "btc"
            Else
                network = "ETH"
            End If
            CoinTo = ActiveCustomer.Coin(Profile("toCoinCode"), If(Profile("preferredNetwork").ToString <> "", Profile("preferredNetwork"), network))
            CoinCurrency = CoinFrom
        End If

        If ReqParams("txtInvoiceID") <> "" Then
            'bitpay invoice payment
            Dim result = ValidateBitpayInvoice(ActiveCustomer.EntryWallet)
            errors = result.Errors

            output.Add("bitpayMessage", result.Warning)
            output.Add("bitpayAmount", result.Amount)
            output.Add("bitpayAsset", result.Asset)

            amount = result.Amount
        Else
            amount = Val(ReqParams("txtAmount"))
        End If

        Dim usdcAmount As Decimal
        Dim allFees As List(Of FeeInfo) = Nothing
        Dim fees As FeeInfo = Nothing

        Dim fiatAmount As Decimal

        If errors.Count = 0 Then
            If CoinCurrency.CoinCode = "USDC" Then
                usdcAmount = amount
                fiatAmount = usdcAmount
            Else
                usdcAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, "USDC", amount).GetAwaiter.GetResult())
                fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, usdcAmount).GetAwaiter.GetResult())
            End If
            'ReqParams("cboCurrency")

            allFees = SessionBasket.GetTransferFee(
                                        ActiveCustomer,
                                        WalletFrom,
                                        Nothing,
                                        ReqParams("hProfileID"),
                                        ReqParams("txtToAddress"),
                                        CoinFrom,
                                        amount,
                                        CoinCurrency,
                                        CoinTo,
                                        usdcAmount,
                                        True,
                                        speed, Direction, Gurantee, True, eExchangeProviderType.SystemExchange, 0, 0, 0)

            fees = allFees.FirstOrDefault(Function(x) x.Choosen)

            If ReqParams("hNetwork") <> "" Then
                If fees.Network <> ReqParams("hNetwork") Then
                    Dim override = SessionBasket.AvailableNetworks(CoinTo.CoinCode).FirstOrDefault(Function(x) x.ID = ReqParams("hNetwork"))

                    fees.Choosen = False

                    fees = allFees.FirstOrDefault(Function(x) x.Network = override.ID)
                    fees.Choosen = True

                    allFees.Sort()
                End If
            ElseIf String.IsNullOrEmpty(ReqParams("txtToAddress")) = False Then
                Dim list = SessionBasket.AvailableNetworks(CoinTo.CoinCode).Where(Function(x) Regex.IsMatch(ReqParams("txtToAddress"), x.Value2)).ToList
                If list.Count > 0 AndAlso list.FirstOrDefault(Function(x) x.ID = fees.Network) Is Nothing Then
                    fees.Choosen = False

                    fees = allFees.FirstOrDefault(Function(x) x.Network = list(0).ID)
                    If fees Is Nothing Then
                        errors.Add(New DataItem With {.ID = "txtToAddress", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidNetwork")})
                    Else
                        fees.Choosen = True

                        allFees.Sort()
                    End If
                End If
            End If

            If errors.Count = 0 Then
                For Each F In allFees
                    If CoinCurrency.CoinCode = "USD" OrElse CoinCurrency.CoinCode = "USDC" Then
                        F.FiatSendingFee = F.SendingFee
                        F.FiatReceivingFee = F.ReceivingFee
                    Else
                        F.FiatSendingFee = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, F.SendingFee).GetAwaiter.GetResult())
                        F.FiatReceivingFee = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, F.ReceivingFee).GetAwaiter.GetResult())
                    End If

                    If F.FiatSendingFee < 5 Then
                        F.FiatSendingFee = Math.Round(F.FiatSendingFee * 1.15 * 100) / 100
                    End If
                Next
            End If
        Else
            fees = New FeeInfo
        End If

        If errors.Count = 0 Then
            output.Add("fromFees", fees.FiatSendingFee)
            output.Add("toFees", fees.FiatReceivingFee)
            output.Add("feeType", fees.Type)
            output.Add("fromID", WalletFrom.ID)
            output.Add("toID", "0")
            output.Add("CoinFrom", CoinFrom.CoinCode & "-" & CoinFrom.Network)
            output.Add("CoinTo", CoinTo.CoinCode & "-" & CoinTo.Network)
            output.Add("CoinCurrency", CoinCurrency.CoinCode & "-" & CoinCurrency.Network)

            Dim item = SessionBasket.AvailableFunds(ActiveCustomer.ID, WalletFrom.Address, WalletFrom.CoinCode)
            Dim balance As Decimal = item.availableCoin
            Dim usdcBalanceReserved As Decimal = 0
            Dim balanceReserved As Decimal = 0
            If WalletFrom.Provider = eNetworkProvider.Blockchain AndAlso (WalletFrom.CoinCode = "ETH" OrElse WalletFrom.CoinCode = "BTC") Then
                Dim networkFee As Decimal
                If CoinFrom.isBtcBlockchain Then
                    If WalletFrom.IsBB Then
                        Dim pool = Task.Run(Async Function() Await ReservePoolMgr.ReservePoolAsync(ActiveCustomer.ReserveID, "BTC", "BTC")).GetAwaiter.GetResult()
                        Dim w = ReservePoolMgr.GetPoolConsolidationWallet(pool, "BTC", "BTC")
                        networkFee = Task.Run(Async Function() Await Bitcoin.EstimateFeeAsync(w.PrivateKey, Nothing, item.availableCoin * CDec(Math.Pow(10, CoinFrom.Decimals)), "fastest")).GetAwaiter.GetResult  'got random address from explorer just for calculation
                    Else
                        networkFee = Task.Run(Async Function() Await Bitcoin.EstimateFeeAsync(WalletFrom.PrivateKey, Nothing, item.availableCoin * CDec(Math.Pow(10, CoinFrom.Decimals)), "fastest")).GetAwaiter.GetResult  'got random address from explorer just for calculation
                    End If
                    networkFee = Task.Run(Async Function() Await CoinRates.GetAmountFromCoinAsync("btc", ActiveCustomer.fiatCode, networkFee / CDec(Math.Pow(10, CoinFrom.Decimals)))).GetAwaiter.GetResult
                Else
                    networkFee = GasMgr.NetworkFeeV2(CoinFrom, eTransferSpeed.Immediate)
                End If

                usdcBalanceReserved = networkFee * 1.2
                balanceReserved = CDec(Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinCurrency.CoinCode, "USDC", usdcBalanceReserved)).GetAwaiter.GetResult())
            End If
            If String.Compare(WalletFrom.CoinCode, CoinCurrency.CoinCode, True) = 0 Then
                Dim multiplier = CDec(Math.Pow(10, CoinCurrency.RoundingDigits))
                output.Add("maxCoinCurrency", Math.Floor((balance - balanceReserved) * multiplier) / multiplier)
                output.Add("totalCoinCurrency", Math.Floor(balance * multiplier) / multiplier)
            Else
                Dim usdAmount As Decimal
                If WalletFrom.CoinCode = "USDC" Then
                    usdAmount = balance
                Else
                    usdAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(WalletFrom.CoinCode, "USDC", balance).GetAwaiter.GetResult())
                End If
                output.Add("maxCoinCurrency", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinCurrency.CoinCode, "USDC", usdAmount).GetAwaiter.GetResult()), CoinCurrency.RoundingDigits))
                If WalletFrom.CoinCode = "USDC" Then
                    usdAmount = balance - balanceReserved
                Else
                    usdAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(WalletFrom.CoinCode, "USDC", balance - balanceReserved).GetAwaiter.GetResult())
                End If
                output.Add("totalCoinCurrency", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinCurrency.CoinCode, "USDC", usdAmount).GetAwaiter.GetResult()), CoinCurrency.RoundingDigits))
            End If


            If IncludeETA Then
                Dim client As New ExchangeService.TokensExchangeServiceClient
                Dim response As String = client.GetEstimatedFinishDate(usdcAmount, 1)
                Dim dt As DateTime
                If DateTime.TryParse(response, dt) Then
                    Dim span As New TimeSpan(dt.Ticks)
                    span = span.Subtract(New TimeSpan(Now.Ticks))

                    If span.TotalDays >= 1 Then
                        output.Add("eta", Math.Floor(span.TotalDays) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "days") & " " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "hr"))
                    ElseIf span.TotalHours >= 1 Then
                        output.Add("eta", Math.Floor(span.TotalHours) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "hr") & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "min"))
                    Else
                        output.Add("eta", Math.Floor(span.TotalMinutes) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "min"))
                    End If
                Else
                    output.Add("eta", "NOT VALID")
                End If
            Else
                output.Add("eta", "")
            End If

            Dim networks As New List(Of DataItem)
            For Each F In allFees
                'If F.Choosen OrElse (F.FiatReceivingFee + F.FiatSendingFee < fees.FiatReceivingFee + fees.FiatSendingFee) Then
                Dim d As New DataItem
                d.ID = F.Network
                If fees.FiatReceivingFee + fees.FiatSendingFee > 0 Then
                    d.Value = Math.Round((100 - ((F.FiatReceivingFee + F.FiatSendingFee) * 100 / (fees.FiatReceivingFee + fees.FiatSendingFee))) * 100) / 100
                Else
                    d.Value = 0
                End If
                d.Value2 = F.FiatSendingFee
                d.Value3 = F.FiatReceivingFee
                d.Value4 = F.Choosen

                networks.Add(d)
                'End If
            Next
            If networks.Count > 0 Then
                output.Add("networks", networks)
            Else
                output.Add("networks", "")
            End If

            If IncludeAvailableNetworkHTML AndAlso networks.Count > 0 Then
                Dim html As New StringBuilder
                html.Append("<div class='netChoice_i'><div class='transfers_networks_labels'><span class='transferFunds_lbl'>Available Networks</span></div>")
                html.Append("<div class='gsContextMenu mb-4 s__2' onclick='gsContextMenu(this,event)' data-dropdown data-update='availNetworks' data-update2='hNetwork'>")

                Dim activeNetwork = networks.FirstOrDefault(Function(x) x.Value4 = "True")
                Dim an = SessionBasket.AvailableNetworks(CoinTo.CoinCode).FirstOrDefault(Function(x) x.ID = activeNetwork.ID)
                html.Append("<span class='netChoice_sp'>
                            <div class='netChoice_n' data-id='" & activeNetwork.ID & "'><span>" & an.Value & " (" & activeNetwork.ID & ")</span><span>" & an.Value & "</span></div>" &
                            If(activeNetwork.Value > 0, "<span>Save: " & activeNetwork.Value & "</span>", "") & "
                        </span>")
                html.Append("<div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
                Dim options As String = ""
                Dim count As Integer = 0
                For Each N In networks
                    an = SessionBasket.AvailableNetworks(CoinTo.CoinCode).FirstOrDefault(Function(x) x.ID = N.ID)
                    html.Append("
                        <span class='gs_cm_item netChoice_sp" & If(N.Value4 = "True", " active", "") & "' value='" & N.ID & "'>
                            <div class='netChoice_n' data-id='" & N.ID & "'><span>" & an.Value & " (" & N.ID & ")</span><span>" & an.Value & "</span></div>" &
                            If(N.Value > 0, "<span class='netChoice_s'>Save: " & N.Value & "</span>", "") & "
                        </span>
                    ")
                    options &= ("<option value='" & N.ID & "' " & If(count = 0, " selected='selected'", "") & " data-asset='" & N.ID & "'>" & N.Value & "</Option>")
                    count += 1
                Next
                html.Append("</div>")
                html.Append("</div>")
                html.Append("<select id='availNetworks' name='availNetworks' class='form-select d-none' onchange='tc(""paybill"", ""update"");'>" & options & "</select>")
                html.Append("</div>")
                output.Add("networkHTML", html.ToString)
            End If

            If amount <= 0 Then

                output.Add("fromAmountFiat", 0)
                output.Add("fromAmount", 0)
                output.Add("fromAmountFiatTotal", 0)

                output.Add("toAmountFiat", 0)
                output.Add("toAmount", 0)
                output.Add("toAmountFiatTotal", 0)
            ElseIf Direction = eTransferDirection.Sending Then
                output.Add("fromAmountFiat", fiatAmount)
                If CoinFrom.CoinCode = CoinCurrency.CoinCode Then
                    output.Add("fromAmount", amount)
                Else
                    output.Add("fromAmount", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fiatAmount + fees.FiatSendingFee).GetAwaiter.GetResult()), CoinFrom.RoundingDigits))
                End If
                output.Add("fromAmountFiatTotal", fiatAmount + fees.FiatSendingFee)

                output.Add("toAmountFiat", fiatAmount)
                output.Add("toAmount", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, fiatAmount - fees.FiatReceivingFee).GetAwaiter.GetResult()), CoinTo.RoundingDigits))
                output.Add("toAmountFiatTotal", fiatAmount - fees.FiatReceivingFee)
            Else
                output.Add("fromAmountFiat", fiatAmount)
                output.Add("fromAmount", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fiatAmount + fees.FiatSendingFee).GetAwaiter.GetResult()), CoinFrom.RoundingDigits))
                output.Add("fromAmountFiatTotal", fiatAmount + fees.FiatSendingFee)

                output.Add("toAmountFiat", fiatAmount)
                If CoinTo.CoinCode = CoinCurrency.CoinCode Then
                    output.Add("toAmount", amount)
                Else
                    output.Add("toAmount", Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, fiatAmount - fees.FiatReceivingFee).GetAwaiter.GetResult()), CoinTo.RoundingDigits))
                End If
                output.Add("toAmountFiatTotal", fiatAmount - fees.FiatReceivingFee)
            End If
        End If

        If CoinFrom.isEthBlockchain AndAlso speed <> eTransferSpeed.Urgent AndAlso speed <> eTransferSpeed.Immediate AndAlso WalletFrom.IsBB = False Then
            If GasMgr.NetworkFeeV2(CoinFrom, eTransferSpeed.Fast) > ConfigurationManager.AppSettings.Item("EthGasMaxCost") Then
                output.Add("gasThreshold", ConfigurationManager.AppSettings.Item("EthGasMaxCost"))
            Else
                output.Add("gasThreshold", 0)
            End If
        Else
            output.Add("gasThreshold", 0)
        End If


        Dim js As New Script.Serialization.JavaScriptSerializer()
        js.RecursionLimit = 500
        If errors.Count = 0 Then
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(js.Serialize(output), Encoding.UTF8, "application/json")
            Return res
        Else
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            res.Content = New StringContent(js.Serialize(errors), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Private Shared Function ItemWalletName(DisplayName As String)
        Dim WalletName As String = DisplayName

        If WalletName.Length > 35 Then
            Dim WalletNum = Regex.Match(DisplayName, "(\([^)]*\))[^(]*$")
            WalletName = DisplayName.Substring(0, 31 - WalletNum.Length) & "... " & WalletNum.Value
        End If

        Return WalletName
    End Function

    Public Shared Function PrepareQuickpay(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim ID As String = ReqParams("id")
        'Dim errors As String = ""
        Dim html As New StringBuilder

        Dim pRow As DataRow = SessionBasket.Profiles.Select("id = " & ID)(0)
        Dim Profile As DestinationProfile = New DestinationProfile(pRow)

        'If errors = "" Then
        '    html.Append("<div id='popupProfileEditError' class='popupError' style='display:none'></div>")
        'Else
        '    html.Append("<div class='alert alert-danger alert-dismissible fade show' role='alert'>" + errors + "<button type='button' class='close' data-dismiss='alert' aria-label='Close'></button></div>")
        'End If

        Dim name As String = Profile.Name.ToString.Replace("[", "").Replace("(", "").Replace("'", "").Replace("-", "")
        Dim Initials As String = ""
        If name.Split(" ").Length > 1 Then
            Initials &= Left(Split(name, " ")(0), 1)
            Initials &= Left(Split(name, " ")(1), 1)
        Else
            Initials &= Left(Split(name, " ")(0), 1)
            Initials &= Split(name, " ")(0).Substring(1, 1)
        End If

        Dim desc As String = Left(Profile.Description, 25)
        If desc = "" Then
            desc = SessionBasket.ProfileTypes.FirstOrDefault(Function(x) x.Key = Profile.Type).Value
        End If

        Dim dd As String = ""
        If Profile.withdrawExchangeID > ExchangeService.Exchange.None OrElse Profile.Type = eDestinationProfileType.Withdraw Then
            dd = ""
        Else
            Dim cCoinCode = SessionBasket.CurrentVisitor.ActiveCustomer.coinCode
            Dim network = If(cCoinCode = "BTC", "BTC", "ETH")
            For Each C As KeyValuePair(Of String, GlobalStaffingCrypto.CryptoCoin) In SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.Where(Function(x) x.Key = cCoinCode & "-" & network OrElse x.Key = Profile.toCoinCode)
                dd &= "<a href='javascript:void(0)' class='gs_cm_item' value='" & C.Key & "' data-decimals='" & C.Value.RoundingDigits & "' onclick=""estimateTotal('switch', this)"">" & C.Key & "</a>"
            Next
            dd = "<div class='gsContextMenu hasTitle' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboCurrency' data-open-pos='right middle' data-selectclose>
                <span>" & Profile.toCoinCode & "</span>
                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                    <span class='gs_cm_title'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Select an Asset") & "</span>" & dd & "
                </div>
              </div>"
        End If

        Dim securityType As String = SessionBasket.CurrentVisitor.User.SecurityType
        Dim coinCode As String
        Dim coinCodeDigits As Integer
        If {"GBP", "EUR"}.Contains(Profile.toCoinCode.ToUpper) Then
            coinCode = "USDC-ETH"
            coinCodeDigits = 2
        Else
            Dim network = If(Profile.PreferredNetwork <> "", Profile.PreferredNetwork, If(Profile.toCoinCode = "BTC", "BTC", "ETH"))
            Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(Profile.toCoinCode, network)
            coinCode = coin.CoinCode & "-" & coin.Network
            coinCodeDigits = coin.RoundingDigits
        End If

        html.Append("<div class='editModuleBody transfers_ob widget ns no-edge'>")
        html.Append("   <form name='frmEditQP' id='frmEditQP' autocomplete='off'>")
        html.Append("   <div class='app_pop_wrap'>")
        html.Append("       <div class='app_pop_hdr d-none mdb'><img src='ui/assets/content/icons/app/pay-bill.svg' alt='" & LabelMgr.GetText(LabelMgr.eType.Label, "Pay Bill") & "' class='mSleek_appIcon' style='max-height:25px; max-width:20px;' /><h2 class='mSleek_title'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pay Bill") & "</h2></div>")

        html.Append("           <div class='app_pop_content'>")

        If Profile.Type = eDestinationProfileType.BitPay OrElse Profile.Type = eDestinationProfileType.BitRefill Then
            html.Append("     
            <div id='gcCardInfo' class='gcCardInfo payeeBox' data-name='" & name & "'>
                <div>
                    <div class='payee_circle'>
                        <span>" & Initials & "</span>
                        <div></div>
                    </div>

                    <span Class='h3'>" & name & "</span>
                    <span class='h5'>
                        <span class='gcAvAmounts'><span>" & desc & "</span></span>
                    </span>
                    <table class='lpiWrp AlignCenter'>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Paid Date") & ": <span class='lblLastPaidDate lpiamt'>" & If(Profile.lastTransaction > DateTime.MinValue, Profile.lastTransaction.ToShortDateString, "n/a") & "</span></td>
                    </tr>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Paid Amount") & ": <span class='lpiamt'>" & If(Profile.lastTransaction > DateTime.MinValue, FormatCurrency(Profile.lastAmount), "n/a") & "</span></td>
                    </tr>
                    </table>
                </div>
            </div>

            <div id='accAvailable'><span><span class='muted'>Available Balance: </span> <span class='t-6'>" & FormatCurrency(SessionBasket.AvailableFunds()) & "</span></span></div>
            <div class='gc-popenter'>
                <div class='mod_input_w_dd s__2 nodd wide'>
                    <input type ='text' name='txtInvoiceID' id='txtInvoiceID' class='form-control req' placeholder='Enter Bitpay URL' onkeyup='estimateTotal(this)' onchange='estimateTotal(this)'>
                </div>
                
                <div class='d-flex flex-vm gc_anonymdd mt-4_5 mb-5'>
                    <Label Class='dt w100 text-left muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Speed") & ":
                        <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "Transfer Speed") & "' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                    </label>
                    <div id ='sliderSpeed' class='dt cb'></div>

                    <select id ='cboSpeed' name='cboSpeed' class='d-none'>
                        <option value='1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Slow") & "</option>
                        <option value='2'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Average") & "</option>
                        <option value='3' " & LabelMgr.GetText(LabelMgr.eType.Label, "Fast") & "></option>
                        <option value='4'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Very Fast") & "</option>
                        <option value='10'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Immediate") & "</option>
                    </select>
                </div>
            </div>

            

        <div Class='gc-additional'>
                <input type='hidden' name='cboCurrency' id='cboCurrency' value='" & coinCode & "' data-decimals='" & coinCodeDigits & "'/>
                <input type='hidden' name='hProfileID' id='hProfileID' value='" & ID & "'/>
                <input type='hidden' name='hFee' id='hFee' value='0'/>
                <input type='hidden' name='hPrefill' id='hPrefill' value=''/>
                <input type='hidden' name='fromID' id='fromID' value='" & ID & "'/>
                <input type='hidden' name='toID' id='toID' value=''/>
                <input type='hidden' name='CoinFrom' id='CoinFrom' value='" & coinCode & "' data-decimals='" & coinCodeDigits & "'/>
                <input type='hidden' name='CoinTo' id='CoinTo' value=''/>
                <input type='hidden' name='CoinCurrency' id='CoinCurrency' value='" & coinCode & "' data-decimals='" & coinCodeDigits & "'/>
                <input type='hidden' id='hFeeReplenish' name='hFeeReplenish' value='0' />
                <input type='hidden' name='hTransactionAmount' id='hTransactionAmount' value='0'/>
            </div>

            <div class='transfers_sumBox dt w100 cb'>
                <span class='feeTerm' data-init='*Processing fee will apply.'>*" & LabelMgr.GetText(LabelMgr.eType.Label, "Processing fee will apply") & ".</span>
                <span class='bp_amnt'></span>
                <span class='feeTermEst'></span>
                <span class='bp_msg'></span>
            </div>")
            html.Append("<Button type='button' id='initiateTransferBtn' Class='btn AlignCenter btn-primary btn-glow big gcCardCreate' data-validateBefore='frmEditQP' data-2Fa='" & securityType & "' data-validate='frmEditQP' data-2Farun='initiateQuickPay(~token~)' onclick='show2fa(this, true);'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pay") & "</button>")

        Else
            html.Append("     
            <div id='gcCardInfo' class='gcCardInfo payeeBox' data-name='" & name & "'>
                <div>
                    <div class='payee_circle'>
                        <span>" & Initials & "</span>
                        <div></div>
                    </div>

                    <span Class='h3'>" & name & "</span>
                    <span class='h5'>
                        <span class='gcAvAmounts'><span>" & desc & "</span></span>
                    </span>
                    <table class='lpiWrp AlignCenter'>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Paid Date") & ": <span class='lblLastPaidDate lpiamt'>" & If(Profile.lastTransaction > DateTime.MinValue, Profile.lastTransaction.ToShortDateString, "--") & "</span></td>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Anonymous") & ": <span class='lpiamt'>" & If(Profile.Anonymous <> eAnonymousType.None, LabelMgr.GetText(LabelMgr.eType.Label, "Yes"), LabelMgr.GetText(LabelMgr.eType.Label, "No")) & "</span></td>
                    </tr>
                    <tr>
                        <td>" & LabelMgr.GetText(LabelMgr.eType.Label, "Last Paid Amount") & ": <span class='lpiamt'>" & If(Profile.lastTransaction > DateTime.MinValue, FormatCurrency(Profile.lastAmount), "--") & "</span></td>
                    </tr>
                    </table>
                </div>
            </div>")
            'html.Append(" <div id='accAvailable'><span><span class='muted'>Available Balance: </span> <span class='t-6'>" & FormatCurrency(SessionBasket.AvailableFunds()) & "</span></span></div>")


            html.Append("<div class='gc-popenter'>")


            html.Append("<span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "From Account") & "</span>")
            html.Append("<div class='gsContextMenu funds_show s__2 from  mb-4' onclick='gsContextMenu(this,event)' data-dropdown data-update='cboFrom'>")
            Dim fromOpt As String = ""
            Dim fromOpt2 As String = ""
            Dim initTitle As String = LabelMgr.GetText(LabelMgr.eType.Label, "Select account")
            Dim fromCurrency As String = ""
            Dim fromCurrencyFull As String = ""
            Dim fromID = ""
            Dim count As Integer = 0
            For Each X As Account In SessionBasket.CurrentVisitor.ActiveCustomer.Accounts
                If X.isCreditAccount Then Continue For
                If count = 0 Then
                    fromID = X.ID
                End If
                If X.multiCoin Or X.nftStorage Then
                    For Each XX In X.subAccounts
                        Dim coin As CryptoCoin
                        If ActiveCustomer.AllCoins.Exists(Function(z) String.Compare(z.Key, XX.CoinCode & "-" & XX.Network, True) = 0) Then
                            coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin(XX.CoinCode, XX.Network)
                        Else
                            coin = ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin("USDC", "ETH") 'might contain bank name for exchanges
                        End If

                        Dim item = SessionBasket.AvailableFunds(ActiveCustomer.ID, XX.Address, coin.CoinCode)
                        Dim balance As Decimal = item.availableFiat
                        Dim coinBalance As Decimal = Math.Round(CDec(item.availableCoin), coin.RoundingDigits)
                        Dim coinText As String = FormatCurrency(balance) & If(coin.isStableCoin, "", " (" & coinBalance & " " & coin.CoinCode & ")")

                        fromOpt &= ("<option value='" & XX.ID & "' " & If(XX.ID = ID, " selected='selected'", "") & " data-asset='" & coin.CoinCode & "-" & coin.Network & "' data-type='" & XX.Type & "' data-av='" & balance & "'>" & XX.DisplayName & "</Option>")
                        fromOpt2 &= ("<span class='gs_cm_item " & If(XX.ID = ID, "active", "") & "' value='" & XX.ID & "' data-type='" & XX.Type & "' ><span class='tf_bn'>" & XX.DisplayNameShort & "</span><span class='tf_ba'>" & coinText & "</span></span>")
                        If XX.ID = ID Then
                            fromCurrency = coin.CoinCode
                            fromCurrencyFull = coin.CoinCode & "-" & coin.Network
                            initTitle = "<span class='tf_bn'>" & XX.DisplayName & "</span><span class='tf_ba'>" & coinText & "</span>"
                        End If
                    Next
                ElseIf X.IsPaymentAllowed Then
                    Dim coin As CryptoCoin
                    If SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.Exists(Function(z) String.Compare(z.Key, X.CoinCode & "-" & X.Network, True) = 0) Then
                        coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin(X.CoinCode, X.Network)
                    Else
                        coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.Select(Function(c) c.Value).ToList.FindCoin("USDC", "ETH")  'might have bank name for exchanges
                    End If


                    Dim item = SessionBasket.AvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID, X.Address, coin.CoinCode)
                    Dim balance As Decimal = item.availableFiat
                    Dim coinBalance As Decimal = Math.Round(CDec(item.availableCoin), coin.RoundingDigits)
                    Dim coinText As String = FormatCurrency(balance) & If(coin.isStableCoin, "", " (" & coinBalance & " " & coin.CoinCode & ")")

                    fromOpt &= ("<option value='" & X.ID & "' " & If(count = 0, " selected='selected'", "") & " data-asset='" & coin.CoinCode & "-" & coin.Network & "' data-av='" & balance & "'>" & X.DisplayName & "</Option>")
                    fromOpt2 &= ("<span class='gs_cm_item " & If(count = 0, "active", "") & "' value='" & X.ID & "' ><span class='tf_bn'>" & ItemWalletName(X.DisplayName) & "</span><span class='tf_ba'>" & coinText & "</span></span>")
                    If count = 0 Then
                        fromCurrency = coin.CoinCode
                        fromCurrencyFull = coin.CoinCode & "-" & coin.Network
                        initTitle = "<span class='tf_bn'>" & X.DisplayName & "</span><span class='tf_ba'>" & coinText & "</span>"
                    End If
                End If
                count += 1
            Next

            If fromCurrency = "" Then
                fromCurrency = SessionBasket.CurrentVisitor.ActiveCustomer.coinCode
                fromCurrencyFull = fromCurrency & If(fromCurrency = "BTC", "BTC", "ETH")
            End If
            html.Append("<span>" & initTitle & "</span>")
            html.Append("<div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>")
            html.Append(fromOpt2)
            html.Append("</div></div>") 'end gs_cmw and gsContextMenu
            html.Append("<select id='cboFrom' name='cboFrom' class='form-select d-none' onchange='tc(""fromaccount"", ""switch"")'>" & fromOpt & "</select>")


            html.Append(If(Profile.withdrawExchangeID > ExchangeService.Exchange.None OrElse Profile.Type = eDestinationProfileType.Withdraw, "",
                If(Profile.toAddress.Replace("123", "") = "", "<span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Destination Wallet") & "</span> <input type='text' id='txtToAddress' name='txtToAddress' oninput='tc(""destintionaddress"", event, this)' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "pWalletAddress2") & "' class='form-control s__2 mb-4 req'/> <div id='networkChoice'></div> ", "")) & "
                ")


            html.Append("<span class='transferFunds_lbl fl cl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Send Amount") & "
                        <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "sendDirectionInfo") & "' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                    </span>")
            html.Append("<div class='transferFunds_afill fr cr db mt--1 mmt--2-5'>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""25"")' class='btn btn-default btn-xxs'>25%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""50"")' class='btn btn-default btn-xxs'>50%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""75"")' class='btn btn-default btn-xxs'>75%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""100"")' class='btn btn-default btn-xxs case100'>100%</a>                        
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""100"")' class='btn btn-default btn-xxs caseDust' data-tooltip='100% minus amount reserved for exchange fees'>~100%</a>
                        <a href='javascript:void(0)' onclick='tc(""fillamount"", ""-100"")' class='btn btn-default btn-xxs caseDust'>DUST</a>
                    </div>")
            Dim sendAmount As String = "<div class='gsContextMenu' onclick='gsContextMenu(this,event)' data-dropdown  data-update='hSendType' data-selectclose>
                <span>" & LabelMgr.GetText(LabelMgr.eType.Label, "hSendType.Sending") & "</span>
                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                    <a href='javascript:void(0)' value='1' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "hSendType.Sending") & "</a>
                    <a href='javascript:void(0)' value='2' class='gs_cm_item'>" & LabelMgr.GetText(LabelMgr.eType.Label, "hSendType.Receiving") & "</a>
                </div>
              </div>"
            sendAmount &= "<input type='hidden' name='hSendType' id='hSendType' value='1' onchange=""tc('sendamounttype', 'switch')""/>
                            <input type='hidden' name='hFeeType' id='hFeeType' value=''/>"
            ' 1 = sending 2 = receiving

            dd = ""
            For Each C As GlobalStaffingCrypto.CryptoCoin In SessionBasket.CurrentVisitor.ActiveCustomer.PublicCoins
                dd &= "<a href='javascript:void(0)' class='gs_cm_item' value='" & C.CoinCode & "-" & C.Network & "' data-assetType='crypto' data-decimals='" & C.RoundingDigits & "' onclick='tc(""paybill"", ""switch"", this)'>" & C.CoinCode & "</a>"
            Next
            dd &= "<a href='javascript:void(0)' class='gs_cm_item' value='" & SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode & "-' data-assetType='fiat' data-decimals='" & CryptoCoin.RoundingDigits(SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode) & "' onclick='tc(""paybill"", ""switch"", this)'>" & SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode & "</a>"
            dd = "<div class='gsContextMenu transAssetsMenu hasTitle' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboCurrency' data-update2='CoinCurrency' data-open-pos='left middle' data-selectclose>
                <span>" & fromCurrency & "</span>
                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast transAssetsOpt'>
                    <span class='gs_cm_title'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Select an Asset") & "</span>" & dd & "
                </div>
              </div>"
            html.Append("<div class='mod_input_w_dd s__2 transfers_amount_box mb-4'>")
            html.Append(sendAmount)
            html.Append("<span class='txtAmountWrap'><input inputmode='decimal' name='txtAmount' id='txtAmount' autocomplete='off' type='number' class='form-control req' placeholder='" & LabelMgr.GetText(LabelMgr.eType.Label, "Amount") & "' oninput='tc(""paybill"", event)' style='border-left: 1px solid #ced4da;border-radius: 0;background: transparent;'></span>
                    " & dd & "
                </div>")

            If (Profile.withdrawExchangeID = 3 OrElse Profile.withdrawExchangeID = 5) AndAlso Profile.withdrawBankID = "" Then
                html.Append("<span class='transferFunds_lbl fl cl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Wire Note") & "</span>")
                html.Append("<div class='mod_input_w_dd s__2 mb-4'>")
                html.Append("   <input id='txtWireNote' name='txtWireNote' type='text' class='form-control' />")
                html.Append("</div>")
            End If



            html.Append("<div class='row mb-4'>")
            html.Append("   <div class='col col-6 col_Guarantee'>")
            html.Append("       <span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Guarantee Rate") & "
                                <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "Guarantee") & "' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                            </span>")
            html.Append("       <div class='gsContextMenu transAssetsMenu' onclick='gsContextMenu(this,event)' data-dropdown  data-update='hGuarantee' data-selectclose>
                                <span><svg class='icon-unlock-alt svg-18 muted me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-unlock-alt'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "No") & "</span>
                                <div class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <a href='javascript:void(0)' value='1' class='gs_cm_item'><svg class='icon-unlock-alt svg-18 muted me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-unlock-alt'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "No") & "</a>
                                    <a href='javascript:void(0)' value='2' class='gs_cm_item'><svg class='icon-lock svg-18 me-1'><use xlink:href='ui/assets/content/icons/icons.svg#icon-lock'></use></svg> " & LabelMgr.GetText(LabelMgr.eType.Label, "Yes") & "</a>
                                </div>
                            </div>")
            html.Append("       <input type='hidden' name='hGuarantee' id='hGuarantee' value='1' onchange='tc(""paybill"", ""switch"")'/>")
            html.Append("   </div>") 'end col_Guarantee
            html.Append("   <div class='col col-6 col_Speed'>")
            html.Append("       <span class='transferFunds_lbl'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Speed") & "
                                <a href ='javascript:void(0)' class='gridEdit-infoBtn' data-tooltip='" & LabelMgr.GetText(LabelMgr.eType.Help, "Transfer Speed") & "' data-hasqtip='1425' aria-describedby='qtip-1425'><svg class='icon-help-circled'><use xlink:href='ui/assets/content/icons/icons.svg#icon-help-circled'></use></svg></a>
                            </span>

                            <div class='gsContextMenu transAssetsMenu' onclick='gsContextMenu(this,event)' data-dropdown  data-update='cboSpeed' data-selectclose>
                                <span><img src='ui/assets/content/icons/speed-fast.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Fast") & "</span>
                                <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <a href ='javascript:void(0)' class='gs_cm_item' value='1'><img src='ui/assets/content/icons/speed-slow.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Slow") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='2'><img src='ui/assets/content/icons/speed-average.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Average") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='3'><img src='ui/assets/content/icons/speed-fast.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Fast") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='4'><img src='ui/assets/content/icons/speed-veryfast.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Very Fast") & "</a>
                                    <a href='javascript:void(0)' class='gs_cm_item' value='10'><img src='ui/assets/content/icons/fire.svg' class='img-18 mt--1 me-1'/> " & LabelMgr.GetText(LabelMgr.eType.Label, "Immediate") & "</a>
                            </div>
                            </div>
                            <select id='cboSpeed' name='cboSpeed' class='d-none' onchange='tc(""paybill"", ""switch"")'>
                                <option value='1'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Slow") & "</option>
                                <option value='2'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Average") & "</option>
                                <option value='3' selected>" & LabelMgr.GetText(LabelMgr.eType.Label, "Fast") & "</option>
                                <option value='4'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Very Fast") & "</option>
                                <option value='10'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Immediate") & "</option>
                            </select>
                            ")
            html.Append("   </div>") 'end col_Speed
            html.Append("</div>") 'end row


            html.Append("<input type='hidden' name='cboCurrency' id='cboCurrency' value='" & fromCurrencyFull & "' data-assetType='crypto' data-decimals='" & CryptoCoin.RoundingDigits(fromCurrency) & "'/>")
            html.Append("<input type='hidden' name='hFee' id='hFee' value='0'/>
                    <input type='hidden' name='hPrefill' id='hPrefill' value=''/>
                    <input type='hidden' name='hTransactionAmount' id='hTransactionAmount' value='0'/>
                    <input type='hidden' name='hProfileID' id='hProfileID' value='" & ID & "'/>
                    <input type='hidden' name='fromID' id='fromID' value='" & fromID & "'/>
                    <input type='hidden' name='toID' id='toID' value='0'/>
                    <input type='hidden' name='CoinFrom' id='CoinFrom' value='" & fromCurrencyFull & "'/>
                    <input type='hidden' name='CoinTo' id='CoinTo' value='" & coinCode & "'/>
                    <input type='hidden' name='CoinCurrency' id='CoinCurrency' value='" & fromCurrencyFull & "'/>
                    <input type='hidden' id='hFeeReplenish' name='hFeeReplenish' value='0' />
                    <input type='hidden' id='hNetwork' name='hNetwork' value='' />
                    ")



            html.Append("<div class='app_pop_bottom'>")
            html.Append("   <div class='transfers_summary p-r dt borderRadius w100'>")
            html.Append("       <span class='p-a transfers_info'>" & LabelMgr.GetText(LabelMgr.eType.Help, "estimateFeeInfo") & "</span>")
            html.Append("       <div class='transfers_send_est w50 fl cl text-center'>")
            html.Append("           <label class='db form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Your Account") & "</label>")
            html.Append("           <label class='db small form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Estimated Amount") & "</label>")
            html.Append("           <span class='transfers_send_est_fiat db'>0.00</span>")
            html.Append("           <span class='transfers_send_est_coin db' style='display:none;'>0.00</span>")
            html.Append("           <span class='transfers_send_fee' style='display:none;'>--</span>")
            html.Append("       </div>") 'end transfers_send_est
            html.Append("       <span class='transfers_divide p-a'></span>")
            html.Append("       <div class='transfers_receive_est w50 fr cr text-center'>")
            html.Append("           <label class='db form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Recipient") & "</label>")
            html.Append("           <label class='db small form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Receiving Amount") & "</label>")
            html.Append("           <span class='transfers_receive_est_fiat db'>0.00</span>")
            html.Append("           <span class='transfers_receive_est_coin db' style='display:none;'>0.00</span>")
            html.Append("           <span class='transfers_receive_fee' style='display:none;'>--</span>")
            html.Append("       </div>") 'end transfers_receive_est
            Dim withdrawExchangeID As GlobalStaffingCrypto.ExchangeService.Exchange = CType(Profile.withdrawExchangeID, GlobalStaffingCrypto.ExchangeService.Exchange)
            If (withdrawExchangeID = ExchangeService.Exchange.SendWyre OrElse withdrawExchangeID = ExchangeService.Exchange.SendWyreExternal) Then
                html.Append("       <span class='trans_wire_cutoff text-center p10 fs90 t-6 dn'>The wire transfer cut-off period is 3PM EST / 12PM PST / 8PM UTC</span>")
            End If
            html.Append("   </div>") 'end transfers_summary

            html.Append("</div>") 'end app_pop_bottom

            html.Append("</div>") 'end gc-popenter


        End If
        '<Button type ='button' id='initiateTransferBtn' Class='btn AlignCenter btn-primary btn-glow big gcCardCreate' data-validateBefore='frmEditQP' data-2Fa='2fa' data-validate='frmEditQP' data-2Farun='initiateQuickPay(~token~)' onclick='show2fa(this);'>Pay</button>")

        html.Append("</div>") 'end app_pop_content

        html.Append("</div>") 'end app_pop_wrap
        html.Append("</form>")
        html.Append("</div>") 'end editModuleBody

        html.Append("<div class='editModuleFooter widget minimal'>")
        html.Append("<a href='javascript:void(0)' id='initiateTransferBtn' Class='btn btn-primary' onclick='pa(""quickpay"")'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Pay") & "</a>")
        html.Append("<a href='javascript:void(0)' onclick='overlayBoxClose()' class='btn btn-danger'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel") & "</a>")
        html.Append("</div>") 'end editModuleFooter

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(html.ToString)
        Return res
    End Function



    <Serializable>
    Private Class Confirmation
        Public Property sourcewallet As String
        Public Property wallet As String
        Public Property walletname As String
        Public Property walletdesc As String
        Public Property amount As String
        Public Property blockchain As String
    End Class
End Class
