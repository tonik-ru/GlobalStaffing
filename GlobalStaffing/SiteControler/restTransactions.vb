Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization

Public Class restTransactions
    Private Shared Function LoadInvoices(id As Integer, publicID As String) As List(Of InvoiceV2)
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim publicInvoiceID As String = ""

        If publicID <> "" Then
            publicInvoiceID = Common.Decrypt(publicID)
            If publicInvoiceID = "" Then
                Throw New gsException("Data corruption")
            End If
        End If

        If ActiveCustomer Is Nothing AndAlso publicInvoiceID = "" Then
            Throw New gsException("Data missing")
        End If


        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        If ActiveCustomer IsNot Nothing Then params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        If id > 0 Then params.Add(New SqlParameter("@id", id))
        If publicInvoiceID <> "" Then params.Add(New SqlParameter("@publicID", publicInvoiceID))

        Dim DS As DataSet = DB.ExecuteDS(CN, "spGetInvoiceForPayment", params.ToArray)
        DS.Tables(0).TableName = "Invoice"
        DS.Tables(1).TableName = "Item"
        DS.Tables(2).TableName = "Method"
        DS.Tables(3).TableName = "Payment"
        DS.Tables(4).TableName = "Customer"
        DS.Relations.Add(New DataRelation("Items", DS.Tables("Invoice").Columns("id"), DS.Tables("Item").Columns("invoiceID")))
        DS.Relations.Add(New DataRelation("Methods", DS.Tables("Invoice").Columns("id"), DS.Tables("Method").Columns("invoiceID")))
        DS.Relations.Add(New DataRelation("Payments", DS.Tables("Invoice").Columns("id"), DS.Tables("Payment").Columns("externalPrivateInvoiceID")))
        DS.Relations.Add(New DataRelation("Customer", DS.Tables("Customer").Columns("id"), DS.Tables("Invoice").Columns("customerID")))

        Dim invoices As New List(Of InvoiceV2)

        For Each R As DataRow In DS.Tables("Invoice").Rows
            Dim x As New InvoiceV2(R, ActiveCustomer, (id > 0 OrElse publicInvoiceID <> ""))
            x.publicInvoiceID = "" 'don't send it to the client
            'If x.paymentMethods IsNot Nothing Then

            '    x.paymentMethods.ForEach(Sub(z)
            '                                 z.secretKeyID = "" 'don't send it to the client
            '                             End Sub)

            '    If ActiveCustomer IsNot Nothing Then
            '        x.paymentMethods.AddRange(ActiveCustomer.AllCoins.Where(Function(z)
            '                                                                    Return x.paymentMethods.Exists(Function(y) y.coinCode = z.Value.CoinCode AndAlso y.network = z.Value.Network) = False AndAlso z.Value.isBBNetwork = False AndAlso z.Value.isTronBlockchain = False
            '                                                                End Function).Select(Function(z)
            '                                                                                         Return New InvoicePaymentMethod With {.coinCode = z.Value.CoinCode, .network = z.Value.Network, .id = 0, .status = eStatus.Invalid}
            '                                                                                     End Function).ToList)
            '    End If
            'End If
            invoices.Add(x)
        Next

        Return invoices
    End Function

    Public Shared Function GetInvoices(Request As HttpRequestMessage, req As GetInvoicesInput) As HttpResponseMessage
        Dim id As Integer = req.id '  Val(ReqParams("id"))
        Dim details As Boolean = req.details ' Val(ReqParams("details"))

        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim output As New GetInvoicesResult
        Dim invoices As New List(Of InvoiceV2)

        If id = -1 Then
            invoices.Add(New InvoiceV2(True))
        Else
            invoices = LoadInvoices(id, req.publicID)
        End If

        If details Then
            output.accounts = ActiveCustomer.Accounts.Where(Function(x) x.IsDepositAllowed).Select(Function(x) New Account.AccountView1(x, ActiveCustomer)).ToList
            output.recipient = SessionBasket.Addresses.Select("type=1").Select(Function(X) New Address.AddressView1(X)).ToList
        End If
        output.invoices = invoices

        'Dim js As New Script.Serialization.JavaScriptSerializer()
        'js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    'Public Shared Function GetInvoiceV2(Request As HttpRequestMessage, req As GetInvoicesInput) As HttpResponseMessage
    '    If req Is Nothing Then Throw New ApplicationException("Input is null")

    '    Dim res = New GetInvoicesResult With {.invoices = New List(Of InvoiceV2)()}
    '    res.invoices = New List(Of InvoiceV2)()
    '    Dim inv = New InvoiceV2()
    '    inv.addressID = 2323
    '    inv.memo = $"{req.id}-{req.details}-{req.publicInvoiceId}"

    '    res.invoices.Add(inv)

    '    Dim r1 = Request.CreateResponse(Net.HttpStatusCode.OK, res)
    '    Return r1
    'End Function

    Public Shared Function SaveInvoice(Request As HttpRequestMessage, Invoice As InvoiceV2) As HttpResponseMessage
        'Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim params As New List(Of SqlParameter)
        Dim errors As New List(Of DataItem)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If Invoice.status = eStatus.NewAdded Then
            Invoice.id = -1
        End If

        If Invoice.status <> eStatus.Existing AndAlso Invoice.status <> eStatus.Deleted Then
            If Invoice.items Is Nothing OrElse Invoice.items.Count = 0 Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Items missing"})
            Else
                Dim badItems = Invoice.items.Where(Function(x) x.qty = 0 Or x.item.Trim = "")
                If badItems.Count > 0 Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = badItems.Count & " item(s) are not valid"})
                ElseIf Invoice.items.Sum(Function(x) x.price * x.qty) = 0 Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = "Invoice Total must be greater than 0"})
                End If
            End If
            'If Invoice.paymentMethods Is Nothing OrElse Invoice.paymentMethods.Where(Function(x) x.status <> eStatus.Invalid).Count = 0 Then
            '    errors.Add(New DataItem With {.ID = "critical", .Value = "Payment Method missing"})
            'End If
            If Invoice.expirationDate < Today Then
                errors.Add(New DataItem With {.ID = "expirationDate", .Value = "Invalid Expiration Date"})
            End If
            If Invoice.toAccountID <= 0 Then
                errors.Add(New DataItem With {.ID = "toAccountID", .Value = "Destination Account is required"})
            End If
            If Invoice.addressID <= 0 Then
                errors.Add(New DataItem With {.ID = "addressID", .Value = "Recipient is required"})
            End If
            If Invoice.dueDate < #1/1/2000# Then
                errors.Add(New DataItem With {.ID = "dueDate", .Value = "Due Date is required"})
            End If
            If Invoice.invoiceDate < #1/1/2000# Then
                errors.Add(New DataItem With {.ID = "invoiceDate", .Value = "Invoice Date is required"})
            End If
            If Invoice.publicURL = "" Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "data corruption"})
            End If
        End If

        If errors.Count = 0 Then
            If Invoice.status = eStatus.Deleted Then
                params.Add(New SqlParameter("@id", Invoice.id))
                params.Add(New SqlParameter("@customerID", -1))
                Dim DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
            ElseIf Invoice.status <> eStatus.Invalid AndAlso Invoice.status <> eStatus.Existing Then
                params.Add(New SqlParameter("@id", Invoice.id))
                params.Add(New SqlParameter("@exchangeFee", Invoice.exchangeFee))
                params.Add(New SqlParameter("@networkFee", Invoice.networkFee))
                params.Add(New SqlParameter("@discount", Invoice.discount))
                params.Add(New SqlParameter("@shipping", Invoice.shipping))
                params.Add(New SqlParameter("@tax", Invoice.tax))
                params.Add(New SqlParameter("@memo", Invoice.memo))
                params.Add(New SqlParameter("@InvoiceType", 1))
                params.Add(New SqlParameter("@dueDate", Invoice.dueDate))
                params.Add(New SqlParameter("@invoiceDate", Invoice.invoiceDate))
                params.Add(New SqlParameter("@expirationDate", Invoice.expirationDate))
                params.Add(New SqlParameter("@toAccountID", Invoice.toAccountID))
                params.Add(New SqlParameter("@customerID", Invoice.toCustomerID))
                If Invoice.status = eStatus.NewAdded Then
                    Invoice.publicInvoiceID = Common.Decrypt(Invoice.publicURL)
                End If
                If Invoice.publicInvoiceID <> "" Then params.Add(New SqlParameter("@publicInvoiceID", Invoice.publicInvoiceID))
                params.Add(New SqlParameter("@addressID", Invoice.addressID))

                If Invoice.fromCustomerID > 0 Then params.Add(New SqlParameter("@fromCustomerID", Invoice.fromCustomerID))

                Dim DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
                Invoice.id = DT.Rows(0).Item("id")
                Invoice.status = eStatus.Existing
            End If

            If Invoice.status <> eStatus.Deleted AndAlso Invoice.items IsNot Nothing AndAlso Invoice.items.Count > 0 Then
                For Each item As InvoiceV2Item In Invoice.items.ToArray
                    If item.status = eStatus.NewAdded Then
                        item.id = -1
                    End If

                    If item.status = eStatus.Deleted Then
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", item.id))
                        params.Add(New SqlParameter("@invoiceID", -1))
                        DB.ExecuteDT(CN, "spSaveInvoiceLine", params.ToArray)

                        Invoice.items.Remove(item)
                    ElseIf item.status <> eStatus.Invalid AndAlso item.status <> eStatus.Existing Then
                        item.price = siteCommon.ConvertStringToNumber(Web.HttpContext.Current.Request, item.price, True)
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", item.id))
                        params.Add(New SqlParameter("@invoiceID", Invoice.id))
                        params.Add(New SqlParameter("@description", item.item))
                        params.Add(New SqlParameter("@qty", item.qty))
                        params.Add(New SqlParameter("@note", Common.ConvertString(item.description)))
                        params.Add(New SqlParameter("@amountFiat", Val(item.price) * item.qty))

                        Dim DT = DB.ExecuteDT(CN, "spSaveInvoiceLine", params.ToArray)
                        item.id = DT.Rows(0).Item("id")
                        item.status = eStatus.Existing
                    End If
                Next
            End If

            '    If Invoice.status <> eStatus.Deleted AndAlso Invoice.paymentMethods IsNot Nothing AndAlso Invoice.paymentMethods.Count > 0 Then
            '        For Each item As InvoicePaymentMethod In Invoice.paymentMethods.ToArray
            '            If item.status = eStatus.NewAdded Then
            '                item.id = -1
            '            End If

            '            If item.status = eStatus.Deleted Then
            '                params = New List(Of SqlParameter)
            '                params.Add(New SqlParameter("@id", item.id))
            '                params.Add(New SqlParameter("@invoiceID", -1))
            '                DB.ExecuteDT(CN, "spSaveInvoicePaymentMethod", params.ToArray)
            '                Invoice.paymentMethods.Remove(item)
            '            ElseIf item.status <> eStatus.Invalid AndAlso item.status <> eStatus.Existing Then
            '                params = New List(Of SqlParameter)

            '                If item.status = eStatus.NewAdded AndAlso item.secretKeyID = "" Then
            '                    Dim coin = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.CoinCode.ToLower = item.coinCode.ToLower AndAlso ((String.IsNullOrEmpty(item.network) AndAlso x.Value.Network = "ETH") OrElse x.Value.Network = item.network)).Value
            '                    Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult

            '                    item.walletAddress = newWallet.Address
            '                    item.secretKeyID = newWallet.EncodedKey

            '                    params.Add(New SqlParameter("@walletAddress", item.walletAddress))
            '                    params.Add(New SqlParameter("@secretKeyID", item.secretKeyID))

            '                    item.secretKeyID = "" 'dont send it back to the client
            '                End If

            '                params.Add(New SqlParameter("@id", item.id))
            '                params.Add(New SqlParameter("@invoiceID", Invoice.id))
            '                params.Add(New SqlParameter("@coinCode", item.coinCode))
            '                params.Add(New SqlParameter("@network", item.network))

            '                Dim DT = DB.ExecuteDT(CN, "spSaveInvoicePaymentMethod", params.ToArray)
            '                item.id = DT.Rows(0).Item("id")
            '                item.status = eStatus.Existing
            '            End If
            '        Next
            '    End If
        End If

        Dim output As New SaveInvoiceResult
        output.errors = errors
        output.invoice = If(Invoice.status <> eStatus.Deleted, Invoice, Nothing)
        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function RequestInvoicePayment(Request As HttpRequestMessage, req As RequestInvoicePaymentInput) As HttpResponseMessage
        Dim inv = LoadInvoices(0, req.publicID)(0)
        Dim errors As New List(Of DataItem)

        If inv.totalValue < req.amountFiat OrElse req.amountFiat <= 0 Then
            Throw New gsException("Invalid Amount")
        End If

        If inv.invoiceStatus = InvoiceV2.eInvoiceStatus.WaitingPayment Then
            Throw New gsException("Waiting for payment")
        End If

        Dim r As New ExchangeService.CreateExchangeTaskRequestV2 With {
            .Addresses = Nothing,
            .ClientId = inv.toCustomerID,
            .ExchangeInfo = New ExchangeService.ExchangeAccountAuth With {
                                .Exchange = ExchangeService.Exchange.Binance,
                                .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseCarousel
                            },
            .AnonymousExchangeInfo = Nothing,
            .ExternalTaskId = Nothing,
            .Input = New ExchangeService.AssetAmount() With {
                            .Amount = 0,
                            .Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.USDC}
                            },
            .IntermediateWallets = Nothing,
            .Output = New ExchangeService.AssetOutput With {
                            .Amount = New ExchangeService.AssetAmount With {
                                .Amount = req.amountFiat,
                                .Asset = New ExchangeService.AssetInfo With {
                                    .Asset = ExchangeService.Asset.USDC,
                                    .ContractAddress = ""
                                }},
                            .FeesIncluded = False,
                            .Network = inv.toNetwork,
                            .OutputAddress = inv.toWalletAddress,
                            .NominatedIn = New ExchangeService.AssetInfo With {
                                    .Asset = ExchangeService.Asset.USDC,
                                    .ContractAddress = ""
                                }
                     },
            .ReservesAddress = Nothing,
            .ReserveWallets = Nothing,
            .SendAnonymously = False,
            .TaskDestination = ExchangeService.TaskDestination.Auto,
            .Urgency = ExchangeService.ExchangeUrgency.Level4,
            .WalletFundsSource = Nothing,
            .WithdrawDelay = New TimeSpan(),
            .UseSecondExchange = False,
            .SecondExchangeInfo = Nothing,
            .WithdrawToBankExchangeInfo = Nothing,
            .RefundAddress = Nothing,
            .RefundAmount = 0,
            .FundsSource = ExchangeService.FundsSource.AwaitDeposit,
            .CardProvider = ExchangeService.CardProvider.None
        }

        Dim coins As New List(Of ExchangeService.InvoiceCurrency)
        coins.Add(New ExchangeService.InvoiceCurrency With {.Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.BTC, .ContractAddress = ""}, .AmountSuffixDigits = 3, .ExtraChargePercent = 2, .ExpireDate = Now.AddHours(2)})
        coins.Add(New ExchangeService.InvoiceCurrency With {.Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.USDC, .ContractAddress = ""}, .AmountSuffixDigits = 3, .ExtraChargePercent = 0.1, .ExpireDate = Now.AddMinutes(45)})
        coins.Add(New ExchangeService.InvoiceCurrency With {.Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.ETH, .ContractAddress = ""}, .AmountSuffixDigits = 3, .ExtraChargePercent = 2, .ExpireDate = Now.AddMinutes(45)})
        coins.Add(New ExchangeService.InvoiceCurrency With {.Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.USDT, .ContractAddress = ""}, .AmountSuffixDigits = 3, .ExtraChargePercent = 0.1, .ExpireDate = Now.AddMinutes(45)})

        Dim xx As New ExchangeService.CreateExchangeTaskForInvoiceRequest With {
            .ExchangeRequest = r,
            .ExternalInvoice = New ExchangeService.ExternalInvoice With {
                .AvailableCurrencies = coins.ToArray,
                .Id = If(SessionBasket.IsLocalAccess, "test", "") & inv.id,
                .AmountSuffix = inv.id
                }
        }

        Dim client As New ExchangeService.TokensExchangeServiceClient()
        Dim response = client.CreateExchangeTaskForInvoice(xx)

        Dim output As New List(Of InvoiceCoin)
        Dim allCoins = Threading.Tasks.Task.Run(Async Function() Await SessionBasket.AllCoins).GetAwaiter.GetResult

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", inv.id))
        params.Add(New SqlParameter("@customerID", 0))
        params.Add(New SqlParameter("@taskID", response.ExchangeTaskId))
        params.Add(New SqlParameter("@deletePaymentMethods", 1))
        Dim DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)

        For Each x In response.Currencies
            Dim C = allCoins.FirstOrDefault(Function(z)
                                                Select Case x.Asset.Asset
                                                    Case ExchangeService.Asset.BTC
                                                        Return z.CoinCode = "BTC"
                                                    Case ExchangeService.Asset.ETH
                                                        Return z.CoinCode = "ETH"
                                                    Case ExchangeService.Asset.USDC
                                                        Return z.CoinCode = "USDC"
                                                    Case ExchangeService.Asset.USDT
                                                        Return z.CoinCode = "USDT"
                                                    Case Else
                                                        Return 1 = 0
                                                End Select
                                            End Function)

            params.Clear()
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@invoiceID", inv.id))
            params.Add(New SqlParameter("@coinCode", C.CoinCode))
            params.Add(New SqlParameter("@network", x.Network))
            params.Add(New SqlParameter("@amount", x.ExactAmount))
            DT = DB.ExecuteDT(CN, "spSaveInvoicePaymentMethod", params.ToArray)

            Dim coin = output.FirstOrDefault(Function(z) z.coinCode = C.CoinCode)
            If coin Is Nothing Then
                coin = New InvoiceCoin With {.coinCode = C.CoinCode, .currencies = New List(Of InvoiceCurrency)}
                output.Add(coin)
            End If

            coin.currencies.Add(New InvoiceCurrency With {
                                .coinCode = C.CoinCode,
                                .amount = x.ExactAmount,
                                .amountFormatted = x.ExactAmount / CDec(Math.Pow(10, C.Decimals)),
                                .depositAddress = x.DepositAddress,
                                .network = x.Network,
                                .networkName = x.NetworkName,
                                .expireInSeconds = 15 * 60
                        })
        Next


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res

    End Function

    Public Shared Function SaveSelectedInvoicePayment(Request As HttpRequestMessage, req As SaveSelectedInvoicePaymentInput) As HttpResponseMessage
        Dim publicInvoiceID As String = ""

        If req.publicID <> "" Then
            publicInvoiceID = Common.Decrypt(req.publicID)
            If publicInvoiceID = "" Then
                Throw New gsException("Data corruption")
            End If
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@publicInvoiceID", publicInvoiceID))
        params.Add(New SqlParameter("@coinCode", req.coinCode))
        params.Add(New SqlParameter("@network", req.network))
        DB.ExecuteDT(CN, "spSaveInvoiceSelectedPaymentMethod", params.ToArray)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function GetTransactions(Request As HttpRequestMessage, req As GetTransactionsInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim output As List(Of TransactionView1)


        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        If req.recentOnly Then
            params.Add(New SqlParameter("@fromDt", Today.AddMonths(-1)))
            params.Add(New SqlParameter("@type", -1))
            params.Add(New SqlParameter("@recCount", 30))

        ElseIf req.walletAddress <> "" Then
            params.Add(New SqlParameter("@type", If(req.type > 0, req.type, -1)))
            params.Add(New SqlParameter("@walletAddress", req.walletAddress))
            If req.fromDate > DateTime.MinValue Then params.Add(New SqlParameter("@fromDt", req.fromDate))
            If req.toDate > DateTime.MinValue Then params.Add(New SqlParameter("@toDt", req.toDate))
            If req.profileID > 0 Then params.Add(New SqlParameter("@profileID", req.profileID))
            If req.status > 0 Then params.Add(New SqlParameter("@status", req.status))
            If req.invoice <> "" Then params.Add(New SqlParameter("@invoice", req.invoice))
            If req.id > 0 Then params.Add(New SqlParameter("@id", req.id))
        Else
            Throw New Exception("Search Condition Missing")
        End If

        Dim DS = GlobalStaffing.DB.ExecuteDS(CN, "spGetTransactions", params.ToArray)
        DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))

        output = DS.Tables(0).Select.Where(Function(r)
                                               If r("Type") = 9 AndAlso Val(r("fromAmountFiat").ToString) = 0 Then
                                                   'floating wallet archive transaction
                                                   Return False
                                               Else
                                                   Return True
                                               End If
                                           End Function).Select(Function(r) New TransactionView1(ActiveCustomer, r)).Where(Function(x)
                                                                                                                               If req.recentOnly AndAlso x.Account Is Nothing Then
                                                                                                                                   Return False
                                                                                                                               Else
                                                                                                                                   Return True
                                                                                                                               End If
                                                                                                                           End Function).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveTransaction(Request As HttpRequestMessage, req As SaveTransactionInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        params.Add(New SqlParameter("@type", -1))
        params.Add(New SqlParameter("@id", req.ID))
        Dim DS = GlobalStaffing.DB.ExecuteDS(CN, "spGetTransactions", params.ToArray)
        DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
        Dim Tr = New TransactionView1(ActiveCustomer, DS.Tables(0)(0))

        If req.Cancel Then
            If Tr.allowCancel = False Then
                Throw New gsException("Cancel is not allowed")
            ElseIf Tr.cancelBy > 0 Then
                Throw New gsException("Cancel request is in progress")
            End If

            Dim DT As DataTable

            If Tr.exchangeTicketID > 0 Then
                Try
                    Dim ec As New ExchangeService.TokensExchangeServiceClient()
                    ec.CancelTask(Tr.exchangeTicketID)

                    params.Clear()
                    params.Add(New SqlParameter("@id", Tr.ID))
                    params.Add(New SqlParameter("@ticketID", Tr.exchangeTicketID))
                    params.Add(New SqlParameter("@cancelBy", SessionBasket.CurrentVisitor.User.ID))

                    DT = DB.ExecuteDT(CN, "spSaveTransactionCancelBy", params.ToArray)
                Catch ex As Exception
                    Throw New gsException("Transaction cannot be cancelled at this time")
                End Try
            ElseIf Tr.createDate > Now Then 'future payment schedule
                DB.ExecuteDT(CN, "spDeleteTransaction", New SqlParameter() {New SqlParameter("id", Tr.ID)})
                SessionBasket.Schedules = Nothing
            Else
                SessionBasket.TransactionCancelPending(Tr.ID) = True

                params.Clear()
                params.Add(New SqlParameter("@id", Tr.ID))
                params.Add(New SqlParameter("@ticketID", Tr.exchangeTicketID))
                params.Add(New SqlParameter("@cancelBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveTransactionCancelBy", params.ToArray)
                If DT.Rows(0).Item("result") = 0 Then
                    Tr.exchangeTicketID = DT.Rows(0).Item("exchangeTicketID")

                    Try
                        Dim ec As New ExchangeService.TokensExchangeServiceClient()
                        ec.CancelTask(Tr.exchangeTicketID)

                        params.Clear()
                        params.Add(New SqlParameter("@id", Tr.ID))
                        params.Add(New SqlParameter("@ticketID", Tr.exchangeTicketID))
                        params.Add(New SqlParameter("@cancelBy", SessionBasket.CurrentVisitor.User.ID))

                        DT = DB.ExecuteDT(CN, "spSaveTransactionCancelBy", params.ToArray)
                    Catch ex As Exception
                        Throw New gsException("Transaction cannot be cancelled at this time")
                    End Try
                End If
            End If
        End If

        If req.ChangeNote Then
            params.Clear()
            params.Add(New SqlParameter("@id", req.ID))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@notes", req.Note))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
        End If

        If req.Speed > eTransferSpeed.Auto Then
            params.Clear()
            params.Add(New SqlParameter("@id", req.ID))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@transactionSpeeed", req.Speed))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

            DB.ExecuteDT(CN, "spSaveTransaction", params.ToArray)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function
End Class
