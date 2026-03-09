Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.Helpers
Imports System.Web.Script.Serialization
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.DbAccess
Imports Microsoft.Ajax.Utilities
Imports OfficeOpenXml.LoadFunctions
Imports Org.BouncyCastle.Ocsp
Imports PlaidApiClient.Models
Imports QbOnline.DataItems.QBO
Imports Soss.Client
Imports Twilio.Http

Public Class restTransactions
    Public Const largeAmountLimit As Decimal = 20000

    Public Shared Function LoadInvoices(id As Integer, publicID As String, Customer As Customer) As List(Of InvoiceV2)
        Dim publicInvoiceID As String = ""

        If publicID <> "" Then
            publicInvoiceID = Common.Decrypt(HttpUtility.UrlDecode(publicID))
            If publicInvoiceID = "" Then
                Throw New gsException("Data corruption")
            End If
        End If

        If Customer Is Nothing AndAlso publicInvoiceID = "" Then
            Throw New gsException("Data missing")
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        If Customer IsNot Nothing Then params.Add(New SqlParameter("@customerID", Customer.ID))
        If id > 0 Then params.Add(New SqlParameter("@id", id))
        If publicInvoiceID <> "" Then params.Add(New SqlParameter("@publicID", publicInvoiceID))

        Dim DS As DataSet
        Try
            DS = DB.ExecuteDS(CN, "spGetInvoiceForPayment", params.ToArray)
            DS.Tables(0).TableName = "Invoice"
            DS.Tables(1).TableName = "Item"
            DS.Tables(2).TableName = "Method"
            DS.Tables(3).TableName = "Payment"
            DS.Tables(4).TableName = "Customer"
            DS.Relations.Add(New DataRelation("Items", DS.Tables("Invoice").Columns("id"), DS.Tables("Item").Columns("invoiceID")))
            DS.Relations.Add(New DataRelation("Methods", DS.Tables("Invoice").Columns("id"), DS.Tables("Method").Columns("invoiceID")))
            DS.Relations.Add(New DataRelation("Payments", DS.Tables("Invoice").Columns("id"), DS.Tables("Payment").Columns("externalPrivateInvoiceID")))
            DS.Relations.Add(New DataRelation("Customer", DS.Tables("Customer").Columns("id"), DS.Tables("Invoice").Columns("toCustomerID")))
        Catch ex As Exception
            Throw New Exception("error processing - " & DB.ConvertToString("spGetInvoiceForPayment", params.ToArray), ex)
        End Try

        Dim invoices As New List(Of InvoiceV2)

        For Each R As DataRow In DS.Tables("Invoice").Rows
            Dim x As New InvoiceV2(R, Customer, (id > 0 OrElse publicInvoiceID <> ""))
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
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim output As GetInvoicesResult = GetInvoices(ActiveCustomer, req)

        'Dim js As New Script.Serialization.JavaScriptSerializer()
        'js.RecursionLimit = 500

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetInvoices(customer As Customer, req As GetInvoicesInput) As GetInvoicesResult
        Dim id As Integer = req.id '  Val(ReqParams("id"))
        Dim details As Boolean = req.details ' Val(ReqParams("details"))

        Dim output As New GetInvoicesResult
        Dim invoices As New List(Of InvoiceV2)

        If id = -1 Then
            invoices.Add(New InvoiceV2(True))
        Else
            invoices = LoadInvoices(id, req.publicID, customer)
            invoices.Sort()
        End If

        If details Then
            output.accounts = customer.Accounts.Where(Function(x) x.IsDepositAllowed).Select(Function(x) New Account.AccountView2(x, customer)).ToList
            output.recipient = SessionBasket.Addresses.Select("type=1").Select(Function(X) New Address.AddressView1(X)).ToList
            output.paymentMapping = SessionBasket.NFTInvoiceAddreessLookup().Select().Select(Function(x) New InvoicePaymentMapping(x)).ToList
        End If
        output.invoices = invoices
        Return output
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

    Public Shared Function SaveInvoice(Request As HttpRequestMessage, req As transactionsSaveInvoiceV2Input) As HttpResponseMessage
        Dim output As SaveInvoiceResult = SaveInvoice(req.invoice, req.forcePayment)

        'map nftInvoices to invoice
        If req.nftInvoiceIDs IsNot Nothing Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim userid = SessionBasket.CurrentVisitor.User.ID

            For Each id In req.nftInvoiceIDs
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", id))
                params.Add(New SqlParameter("@payoutInvoiceID", output.invoice.id))
                params.Add(New SqlParameter("@approveBy", userid))
                params.Add(New SqlParameter("@approveDate", Now))
                Dim DT = DB.ExecuteDT(CN, "spSaveCustomerNftInvoice", params.ToArray)
            Next
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveInvoice(Invoice As InvoiceV2, ForcePayment As InvoicePaymentMapping) As SaveInvoiceResult
        'Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim params As New List(Of SqlParameter)
        Dim errors As New List(Of DataItem)
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New SaveInvoiceResult
        Dim totalFiat As Decimal
        If Invoice.status = eStatus.NewAdded Then
            Invoice.id = -1
        End If
        If Invoice.status <> eStatus.Deleted AndAlso Invoice.items IsNot Nothing AndAlso Invoice.items.Count > 0 Then
            totalFiat = Invoice.items.Sum(Function(x) x.price * x.qty)
        End If

        If Invoice.status <> eStatus.Existing AndAlso Invoice.status <> eStatus.Deleted Then
            If Invoice.items Is Nothing OrElse Invoice.items.Count = 0 Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Items missing"})
            Else
                Dim badItems = Invoice.items.Where(Function(x) x.qty = 0 OrElse x.item.Trim = "")
                If badItems.Count > 0 Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = badItems.Count & " item(s) are not valid"})
                ElseIf totalFiat = 0 Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = "Invoice Total must be greater than 0"})
                End If
            End If
            'If Invoice.paymentMethods Is Nothing OrElse Invoice.paymentMethods.Where(Function(x) x.status <> eStatus.Invalid).Count = 0 Then
            '    errors.Add(New DataItem With {.ID = "critical", .Value = "Payment Method missing"})
            'End If
            If ForcePayment IsNot Nothing AndAlso ForcePayment.clientWallet <> "" Then
                If ForcePayment.clientNote = "" Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = "Client Note is missing"})
                End If
            Else
                If Invoice.expirationDate < Today Then
                    errors.Add(New DataItem With {.ID = "expirationDate", .Value = "Invalid Expiration Date"})
                End If
                If Invoice.status = eStatus.NewAdded Then
                    If Invoice.toAccountID <= 0 Then
                        errors.Add(New DataItem With {.ID = "toAccountID", .Value = "Destination Account is required"})
                    End If
                    If Invoice.addressID <= 0 Then
                        errors.Add(New DataItem With {.ID = "addressID", .Value = "Recipient is required"})
                    End If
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
        End If

        If errors.Count = 0 Then
            Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

            If Invoice.status = eStatus.Deleted Then
                params.Add(New SqlParameter("@id", Invoice.id))
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@deleteItems", 1))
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
                If Invoice.toAccountID > 0 Then params.Add(New SqlParameter("@toAccountID", Invoice.toAccountID))
                params.Add(New SqlParameter("@customerID", Invoice.toCustomerID))
                If Invoice.status = eStatus.NewAdded Then
                    Invoice.publicInvoiceID = Common.Decrypt(HttpUtility.UrlDecode(Invoice.publicURL))
                End If
                If Invoice.publicInvoiceID <> "" Then params.Add(New SqlParameter("@publicInvoiceID", Invoice.publicInvoiceID))
                If Invoice.addressID > 0 Then params.Add(New SqlParameter("@addressID", Invoice.addressID))

                If Invoice.fromCustomerID > 0 Then params.Add(New SqlParameter("@fromCustomerID", Invoice.fromCustomerID))
                If Invoice.accountingID > 0 Then params.Add(New SqlParameter("@accountingID", Invoice.accountingID))
                If Invoice.accountingSyncDate > #1/1/2000# Then params.Add(New SqlParameter("@accountingSyncDate", Invoice.accountingSyncDate))
                If Invoice.accountingDocId <> "" Then params.Add(New SqlParameter("@accountingDocId", Invoice.accountingDocId))

                Dim DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
                Invoice.id = DT.Rows(0).Item("id")
                Invoice.status = eStatus.Existing
            End If

            If Invoice.status <> eStatus.Deleted AndAlso Invoice.items IsNot Nothing AndAlso Invoice.items.Count > 0 Then
                For Each item As InvoiceV2Item In Invoice.items.ToArray
                    If item.status = eStatus.NewAdded Then
                        item.ID = -1
                    End If

                    If item.status = eStatus.Deleted Then
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", item.ID))
                        params.Add(New SqlParameter("@invoiceID", -1))
                        DB.ExecuteDT(CN, "spSaveInvoiceLine", params.ToArray)

                        Invoice.items.Remove(item)
                    ElseIf item.status <> eStatus.Invalid AndAlso item.status <> eStatus.Existing Then
                        Dim itmPrice As Double
                        item.Price = If(Double.TryParse(item.Price, itmPrice), item.Price, siteCommon.ConvertStringToNumber(Web.HttpContext.Current.Request, item.Price, True))
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", item.ID))
                        params.Add(New SqlParameter("@invoiceID", Invoice.id))
                        params.Add(New SqlParameter("@description", item.Item))
                        params.Add(New SqlParameter("@qty", item.Qty))
                        params.Add(New SqlParameter("@note", Common.ConvertString(item.Description)))
                        params.Add(New SqlParameter("@amountFiat", Val(item.Price)))
                        If item.GroupName <> "" Then params.Add(New SqlParameter("@groupName", item.GroupName))

                        Dim DT = DB.ExecuteDT(CN, "spSaveInvoiceLine", params.ToArray)
                        item.ID = DT.Rows(0).Item("id")
                        item.status = eStatus.Existing
                    End If
                Next
            End If

            If ForcePayment IsNot Nothing AndAlso ForcePayment.clientWallet <> "" Then
                Dim W = ActiveCustomer.Accounts.FindAccount(Invoice.toAccountID)
                Dim totalCoinFrom = CoinRates.ConvertAmountAsync(ActiveCustomer.fiatCode, ForcePayment.clientCoin, totalFiat).GetAwaiter.GetResult
                Dim totalCoinTo = totalCoinFrom

                If W.CoinCode <> ForcePayment.clientCoin Then
                    totalCoinTo = CoinRates.ConvertAmountAsync(ActiveCustomer.fiatCode, W.CoinCode, totalFiat).GetAwaiter.GetResult
                End If
                If ForcePayment.clientProfileID = 0 Then
                    ForcePayment.clientProfileID = GetProfile(ForcePayment.customerID, ActiveCustomer.Name, ForcePayment.clientCoin, ForcePayment.clientNetwork, ActiveCustomer.company, ActiveCustomer.address1, ActiveCustomer.address2, ActiveCustomer.city, ActiveCustomer.state, ActiveCustomer.zip, ActiveCustomer.country).ID
                End If

                Dim DTp As DataTable = SessionBasket.ProfilesForCustomerAsync(ForcePayment.customerID).GetAwaiter.GetResult.Tables(0)
                Dim Profile = DTp.Select("id = " & ForcePayment.clientProfileID).Select(Function(x) New DestinationProfile(x))(0)

                params.Clear()
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", ForcePayment.customerID))
                params.Add(New SqlParameter("@fromWallet", ForcePayment.clientWallet))
                params.Add(New SqlParameter("@toWallet", W.Address))
                params.Add(New SqlParameter("@fromCoinCode", ForcePayment.clientCoin))
                params.Add(New SqlParameter("@toCoinCode", W.CoinCode))
                params.Add(New SqlParameter("@fromAmount", totalCoinFrom))
                params.Add(New SqlParameter("@toAmount", totalCoinTo))
                params.Add(New SqlParameter("@fromAmountFiat", totalFiat))
                params.Add(New SqlParameter("@toAmountFiat", totalFiat))
                params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.VendorAutoPay))
                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                params.Add(New SqlParameter("@confirmDate", Now))
                params.Add(New SqlParameter("@createBy", DBNull.Value))
                params.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Urgent))
                params.Add(New SqlParameter("@destinationProfileID", ForcePayment.clientProfileID))
                params.Add(New SqlParameter("@notes", ForcePayment.clientNote))
                params.Add(New SqlParameter("@fromNetwork", ForcePayment.clientNetwork))
                params.Add(New SqlParameter("@network", W.Network))

                If Profile.exchangeProviderAppID > 0 Then
                    params.Add(New SqlParameter("@exchangeProviderAppID", Profile.exchangeProviderAppID))
                End If
                If Profile.exchangeProviderType > 0 Then
                    params.Add(New SqlParameter("@exchangeProviderType", Profile.exchangeProviderType))
                ElseIf ActiveCustomer.allowSystemExchange Then
                    params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
                Else
                    params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.Defi))
                End If
                params.Add(New SqlParameter("@estimateCoinAmount", totalCoinTo))

                If Not String.IsNullOrEmpty(ForcePayment.clientWalletBB) Then
                    params.Add(New SqlParameter("@fromWalletBB", ForcePayment.clientWalletBB))
                End If
                If Not String.IsNullOrEmpty(W.bbWallet) Then
                    params.Add(New SqlParameter("@toWalletBB", W.bbWallet))
                End If
                params.Add(New SqlParameter("@externalPrivateInvoiceID", Invoice.id))
                Dim DT = Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
                output.paymentTransactionID = DT.Rows(0)("id")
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

        output.errors = errors
        output.invoice = If(Invoice.status <> eStatus.Deleted, Invoice, Nothing)

        Return output
    End Function


    Public Shared Function RequestInvoicePayment(customer As Customer, invoiceId As Integer, publicId As String, amountFiat As Decimal, payFromAccount As Account) As List(Of InvoiceCoin)
        Dim inv = LoadInvoices(invoiceId, publicId, customer)(0)
        If inv.totalValue < amountFiat OrElse amountFiat <= 0 Then
            Throw New gsException("Invalid Amount")
        End If
        Dim config As New ConfigService
        Dim exchangeID As ExchangeService.Exchange = config.GetSystemExchangeID.GetAwaiter.GetResult()

        Dim r As New ExchangeService.CreateExchangeTaskRequestV2 With {
            .Addresses = Nothing,
            .ClientId = inv.toCustomerID,
            .ExchangeInfo = New ExchangeService.ExchangeAccountAuth With {
                                .Exchange = exchangeID,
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
                                .Amount = amountFiat,
                                .Asset = New ExchangeService.AssetInfo With {
                                    .Asset = ExchangeService.Asset.USDC,
                                    .ContractAddress = ""
                                }},
                            .FeesIncluded = False,
                            .Network = inv.toNetwork,
                            .OutputAddress = inv.toWalletAddress,
                            .NominatedIn = New ExchangeService.AssetInfo With {
                                    .Asset = inv.toCoinCodeAsset,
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
        If payFromAccount Is Nothing OrElse payFromAccount.CoinCode = "BTC" Then
            coins.Add(New ExchangeService.InvoiceCurrency With {.Decimals = 8, .Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.BTC, .ContractAddress = ""}, .AmountSuffixDigits = 3, .ExtraChargePercent = 2, .ExpireDate = Now.AddHours(2)})
        End If
        If payFromAccount Is Nothing OrElse payFromAccount.CoinCode = "USDC" Then
            coins.Add(New ExchangeService.InvoiceCurrency With {.Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.USDC, .ContractAddress = ""}, .AmountSuffixDigits = 3, .ExtraChargePercent = 0.1, .ExpireDate = Now.AddMinutes(45)})
        End If
        If payFromAccount Is Nothing OrElse payFromAccount.CoinCode = "ETH" Then
            coins.Add(New ExchangeService.InvoiceCurrency With {.Decimals = 8, .Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.ETH, .ContractAddress = ""}, .AmountSuffixDigits = 3, .ExtraChargePercent = 2, .ExpireDate = Now.AddMinutes(45)})
        End If
        If payFromAccount Is Nothing OrElse payFromAccount.CoinCode = "USDT" Then
            coins.Add(New ExchangeService.InvoiceCurrency With {.Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.USDT, .ContractAddress = ""}, .AmountSuffixDigits = 3, .ExtraChargePercent = 0.1, .ExpireDate = Now.AddMinutes(45)})
        End If
        If payFromAccount Is Nothing OrElse payFromAccount.CoinCode = "DOGE" Then
            coins.Add(New ExchangeService.InvoiceCurrency With {.Decimals = 8, .Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.DOGE, .ContractAddress = ""}, .AmountSuffixDigits = 3, .ExtraChargePercent = 2, .ExpireDate = Now.AddMinutes(45)})
        End If
        If payFromAccount Is Nothing OrElse payFromAccount.CoinCode = "LTC" Then
            coins.Add(New ExchangeService.InvoiceCurrency With {.Decimals = 8, .Asset = New ExchangeService.AssetInfo With {.Asset = ExchangeService.Asset.LTC, .ContractAddress = ""}, .AmountSuffixDigits = 3, .ExtraChargePercent = 2, .ExpireDate = Now.AddMinutes(45)})
        End If

        If coins.Count = 0 Then
            Throw New gsException($"Coin {payFromAccount.CoinCode} is not supported at this time")
        End If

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
        params.Add(New SqlParameter("@deletePaymentMethods", 1))
        Dim DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)

        params.Clear()
        params.Add(New SqlParameter("@id", inv.id))
        params.Add(New SqlParameter("@customerID", 0))
        params.Add(New SqlParameter("@deleteItems", 0))
        params.Add(New SqlParameter("@taskID", response.ExchangeTaskId))
        DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)

        For Each x In response.Currencies
            Dim C = allCoins.FirstOrDefault(Function(z)
                                                Select Case x.Asset.Asset
                                                    Case ExchangeService.Asset.BTC
                                                        Return z.CoinCode = "BTC" AndAlso z.Network = "BTC"
                                                    Case ExchangeService.Asset.ETH
                                                        Return z.CoinCode = "ETH" AndAlso z.Network = "ETH"
                                                    Case ExchangeService.Asset.USDC
                                                        Return z.CoinCode = "USDC" AndAlso z.Network = "ETH"
                                                    Case ExchangeService.Asset.USDT
                                                        Return z.CoinCode = "USDT" AndAlso z.Network = "ETH"
                                                    Case ExchangeService.Asset.DOGE
                                                        Return z.CoinCode = "DOGE" AndAlso z.Network = "DOGE"
                                                    Case ExchangeService.Asset.LTC
                                                        Return z.CoinCode = "LTC" AndAlso z.Network = "LTC"
                                                    Case Else
                                                        Return False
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

            Dim fiat As Decimal = CoinRates.ConvertAmountAsync(C.CoinCode, inv.toCustonmerCoinCode, x.ExactAmount / CDec(Math.Pow(10, C.Decimals))).GetAwaiter.GetResult
            If payFromAccount IsNot Nothing Then
                coin.currencies.Add(New InvoiceCurrency With {
                                .coinCode = C.CoinCode,
                                .amount = x.ExactAmount,
                                .amountFormatted = x.ExactAmount / CDec(Math.Pow(10, C.Decimals)),
                                .depositAddress = inv.toWalletAddress,
                                .network = inv.toNetwork,
                                .networkName = "",
                                .expireInSeconds = 0,
                                .isDefault = (C.Network = x.Network),
                                .amountFiat = fiat,
                                .amountFiatFormatted = FormatCurrency(fiat)
                        })
            Else
                coin.currencies.Add(New InvoiceCurrency With {
                                .coinCode = C.CoinCode,
                                .amount = x.ExactAmount,
                                .amountFormatted = x.ExactAmount / CDec(Math.Pow(10, C.Decimals)),
                                .depositAddress = x.DepositAddress,
                                .network = x.Network,
                                .networkName = x.NetworkName,
                                .expireInSeconds = 15 * 60,
                                .isDefault = (C.Network = x.Network),
                                .amountFiat = fiat,
                                .amountFiatFormatted = FormatCurrency(fiat)
                        })
            End If
        Next

        output.ForEach(Function(x)
                           x.currencies.Sort()
                           Return True
                       End Function)
        Return output
    End Function

    Public Shared Function RequestInvoicePayment(Request As HttpRequestMessage, req As RequestInvoicePaymentInput) As HttpResponseMessage
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim fromAccount As Account = Nothing
        If req.fromAccountID Then
            fromAccount = ActiveCustomer.Accounts.FindAccount(req.fromAccountID)
        End If
        Dim output As New List(Of InvoiceCoin)

        If req.deleteAll Then
            Dim inv = LoadInvoices(0, req.publicID, Nothing)(0)

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", inv.id))
            params.Add(New SqlParameter("@customerID", 0))
            params.Add(New SqlParameter("@deletePaymentMethods", 1))
            Dim DT = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
        Else
            output = RequestInvoicePayment(ActiveCustomer, 0, req.publicID, req.amountFiat, fromAccount)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveSelectedInvoicePayment(Request As HttpRequestMessage, req As SaveSelectedInvoicePaymentInput) As HttpResponseMessage
        SaveSelectedInvoicePayment(req)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Sub SaveSelectedInvoicePayment(req As SaveSelectedInvoicePaymentInput)
        Dim publicInvoiceID As String = ""

        If req.publicID <> "" Then
            publicInvoiceID = Common.Decrypt(HttpUtility.UrlDecode(req.publicID))
            If publicInvoiceID = "" Then
                Throw New gsException("Data corruption")
            End If
        Else
            Throw New gsException("Invoice not found")
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@publicInvoiceID", publicInvoiceID))
        params.Add(New SqlParameter("@coinCode", req.coinCode))
        params.Add(New SqlParameter("@network", req.network))
        params.Add(New SqlParameter("@walletAddress", req.walletAddress))
        DB.ExecuteDT(CN, "spSaveInvoiceSelectedPaymentMethod", params.ToArray)
    End Sub

    Public Shared Function GetTransactions(Request As HttpRequestMessage, req As GetTransactionsInput) As HttpResponseMessage
        Dim ActiveCustomer As Customer

        If req.customerID > 0 Then
            Dim a = SessionBasket.CurrentVisitor.Customers.FirstOrDefault(Function(x) x.ID = req.customerID)
            If a IsNot Nothing Then
                'If a.Permission.AllowInvoices = False Then
                '    Throw New gsException("Not allowed")
                'End If
                If req.accountID > 0 Then
                    Throw New gsException("Not allowed")
                End If
            ElseIf Not SessionBasket.CurrentVisitor.ActiveCustomer.IsMasterCustomer OrElse Not Request.GetRequestContext.Principal.IsInRole("AllowMasterTransactions") Then
                Throw New gsException("Not allowed")
                'ElseIf req.accountID > 0 Then
                '    Throw New gsException("Not allowed")
            End If

            ActiveCustomer = New Customer(req.customerID)
        Else
            ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

            If ActiveCustomer Is Nothing Then
                Throw New gsException("Not allowed")
            End If
        End If

        If req.walletAddresses IsNot Nothing AndAlso req.walletAddresses.Count > 0 Then
            req.walletAddress = Join(req.walletAddresses.ToArray, ",")
        End If

        If req.recentOnly Then
            Return GetTransactionRecent(Request, req, ActiveCustomer)
        ElseIf req.walletAddress <> "" OrElse req.id > 0 Then
            Return GetTransactionBlockchain(Request, req, ActiveCustomer)
        ElseIf req.scheduleOnly Then
            Return GetTransactionSchedule(Request, req, ActiveCustomer)
        ElseIf req.qboSyncStatus >= 0 Then
            Return GetTransactionQBO(Request, req, ActiveCustomer)
        ElseIf req.credits Then
            Return GetTransactionCredits(Request, req, ActiveCustomer, Nothing)
        ElseIf req.accountID > 0 Then
            Dim account As Account = ActiveCustomer.Accounts.FindAccount(req.accountID)
            If account?.Type = eAccountType.DebitCard Then
                Return GetTransactionDebitCard(Request, req, ActiveCustomer, account)
            ElseIf account?.Type = eAccountType.Bank Then
                Return GetTransactionBank(Request, req, account)
            ElseIf account?.isCreditAccount Then
                Return GetTransactionCredits(Request, req, ActiveCustomer, account)
            Else
                Throw New Exception("invalid account")
            End If
        Else
            Throw New Exception("Search Condition Missing")
        End If
    End Function

    Public Shared Function SaveTransaction(Request As HttpRequestMessage, req As SaveTransactionInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", -1))
        params.Add(New SqlParameter("@type", -1))
        params.Add(New SqlParameter("@id", req.ID))
        params.Add(New SqlParameter("@webcall", 1))
        Dim DS = GlobalStaffing.DB.ExecuteDS(CN, "spGetTransactions", params.ToArray)
        'DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))

        If DS.Tables(0).Rows.Count = 0 Then
            Throw New gsException($"Transaction ID {req.ID} does not exist.")
        End If

        'for cross customer approval, let user change transaction
        'If DS.Tables(0).Rows(0)("customerID") <> ActiveCustomer.ID Then
        '    Throw New gsException("Forbidden. Transaction does not belong to current account.")
        'End If

        Dim Tr = New TransactionView1(ActiveCustomer, DS.Tables(0)(0), Nothing)

        If req.Cancel Then
            If Tr.allowCancel = False Then
                Throw New gsException("Cancel is not allowed")
            ElseIf Tr.cancelBy > 0 Then
                Throw New gsException("Cancel request is in progress")
            End If

            Dim DT As DataTable

            If Tr.exchangeTicketID > 0 AndAlso Tr.confirmStatus >= eTransactionStatus.Pending Then 'ignore if transaction is back to approve/sign state
                Try
                    Dim ec As New ExchangeService.TokensExchangeServiceClient()
                    ec.CancelTask(Tr.exchangeTicketID)

                    params.Clear()
                    params.Add(New SqlParameter("@id", Tr.id))
                    params.Add(New SqlParameter("@ticketID", Tr.exchangeTicketID))
                    params.Add(New SqlParameter("@cancelBy", SessionBasket.CurrentVisitor.User.ID))

                    DT = DB.ExecuteDT(CN, "spSaveTransactionCancelBy", params.ToArray)
                    SessionBasket.ServiceTransactionRefresh(req.ID) = True
                Catch ex As Exception
                    Throw New gsException("Transaction cannot be cancelled at this time - " & ex.Message)
                End Try
            ElseIf Tr.createDate > Now OrElse Tr.confirmStatus = eTransactionStatus.AdminConfirmation Then 'future payment schedule
                DB.ExecuteDT(CN, "spDeleteTransaction", New SqlParameter() {New SqlParameter("id", Tr.id)})
                SessionBasket.Schedules = Nothing
                SessionBasket.IsNewTransactionWaiting = True
                SessionBasket.ServiceTransactionRefresh(req.ID) = True
            Else
                SessionBasket.TransactionCancelPending(Tr.id) = True

                params.Clear()
                params.Add(New SqlParameter("@id", Tr.id))
                params.Add(New SqlParameter("@ticketID", Tr.exchangeTicketID))
                params.Add(New SqlParameter("@cancelBy", SessionBasket.CurrentVisitor.User.ID))

                DT = DB.ExecuteDT(CN, "spSaveTransactionCancelBy", params.ToArray)
                If DT.Rows(0).Item("result") = 0 Then
                    Tr.exchangeTicketID = Val(DT.Rows(0).Item("exchangeTicketID").ToString)

                    Try
                        Dim ec As New ExchangeService.TokensExchangeServiceClient()
                        ec.CancelTask(Tr.exchangeTicketID)

                        params.Clear()
                        params.Add(New SqlParameter("@id", Tr.id))
                        params.Add(New SqlParameter("@ticketID", Tr.exchangeTicketID))
                        params.Add(New SqlParameter("@cancelBy", SessionBasket.CurrentVisitor.User.ID))

                        DT = DB.ExecuteDT(CN, "spSaveTransactionCancelBy", params.ToArray)
                        If DT.Rows(0).Item("result") = 0 Then
                            Throw New gsException("cannot cancel")
                        End If
                    Catch ex As Exception
                        Throw New gsException("Transaction cannot be cancelled at this time - " & ex.Message)
                    End Try
                End If
                SessionBasket.ServiceTransactionRefresh(req.ID) = True
            End If
            SessionBasket.GetTransactionForSign(ActiveCustomer.ID) = Nothing
            SessionBasket.GetTransactionApprovals(SessionBasket.CurrentVisitor.User.ID) = Nothing
        End If

        If req.ChangeNote Then
            params.Clear()
            params.Add(New SqlParameter("@id", req.ID))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@notes", req.Note))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

            Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
        End If

        If req.Speed > eTransferSpeed.Auto Then
            params.Clear()
            params.Add(New SqlParameter("@id", req.ID))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@transactionSpeeed", req.Speed))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))

            Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
            SessionBasket.ServiceTransactionRefresh(req.ID) = True
        End If

        'If req.ChangeInvoice Then
        '    params.Clear()
        '    params.Add(New SqlParameter("@id", req.ID))
        '    params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        '    params.Add(New SqlParameter("@withdrawInvoiceID", req.ChangeInvoiceID))
        '    params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
        '    params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        '    params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        '    Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
        'End If

        'If req.ChangeSource Then
        '    Dim walletFrom = ActiveCustomer.Accounts.FindAccount(req.NewSourceAccountID)
        '    params.Clear()
        '    params.Add(New SqlParameter("@id", req.ID))
        '    params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        '    params.Add(New SqlParameter("@fromWallet", walletFrom.Address))
        '    params.Add(New SqlParameter("@fromCoinCode", walletFrom.CoinCode))
        '    params.Add(New SqlParameter("@fromNetwork", walletFrom.Network))
        '    params.Add(New SqlParameter("@fromWalletBB", walletFrom.bbWallet))
        '    params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
        '    params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
        '    params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

        '    Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
        '    SessionBasket.ServiceTransactionRefresh(req.ID) = True
        'End If

        If req.ChangeSlippage Then
            params.Clear()
            params.Add(New SqlParameter("@id", req.ID))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@allowedSlippage", req.NewSlippage))
            params.Add(New SqlParameter("@estimateCoinAmount", req.NewSlippageMinAmount))
            Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)

            Dim ec As New ExchangeService.TokensExchangeServiceClient()
            ec.SetExchangeTaskSlippage(New ExchangeService.SetExchangeTaskSlippageRequest With {.ExchangeTaskId = Tr.exchangeTicketID, .MaxSlippagePercent = req.NewSlippage, .MinOutputAmount = req.NewSlippageMinAmount})
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function CreateTransaction(Request As HttpRequestMessage, req As CreateTransactionInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New CreateTransactionResult With {.errors = New List(Of DataItem)}

        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim WalletFrom As Account = Nothing
        Dim WalletTo As Account = Nothing
        Dim appFromR As DataRow = Nothing
        Dim appFrom As App = Nothing
        Dim Profile As DestinationProfile = Nothing
        Dim allReceivingFee As Boolean
        Dim type As GlobalStaffing.eTransactionType

        If req.fromAccountID > 0 Then
            WalletFrom = ActiveCustomer.Accounts.FindAccount(req.fromAccountID)
        ElseIf ActiveCustomer.allowLevel2 Then
            WalletFrom = ActiveCustomer.EntryWallet
        End If
        If req.fromInvestPos Is Nothing Then
            appFromR = SessionBasket.Apps.Select("id = " & WalletFrom.AppID)(0)
            appFrom = New App(appFromR)
            If WalletFrom.Type = eAccountType.Exchange Then
                If appFrom.exchangeID = eExchangeType.SendWyre Then 'wyre withdraw fees are always included into amount
                    allReceivingFee = True
                End If
            End If
        End If

        If req.startRecovery Then
            If appFrom.coldStorageID = "" OrElse (appFrom.mpcRecovery Is Nothing OrElse appFrom.mpcRecovery.available = False) Then
                Throw New gsException("Recovery process is not available")
            End If

            Dim ProfileID = GetProfile(ActiveCustomer.ID, $"Recovery {WalletFrom.CoinCode}-{WalletFrom.Network}", WalletFrom.CoinCode, WalletFrom.Network, ActiveCustomer.company, ActiveCustomer.address1, ActiveCustomer.address2, ActiveCustomer.city, ActiveCustomer.state, ActiveCustomer.zip, ActiveCustomer.country).ID
            Profile = New DestinationProfile(SessionBasket.Profiles.Select("id = " & ProfileID)(0))
            output.profile = Profile
            type = eTransactionType.VendorAutoPay
            req.coinCurrency = Nothing
            req.fromAmount = SessionBasket.AvailableFunds(ActiveCustomer.ID, WalletFrom.Address, WalletFrom.CoinCode).availableCoin
            req.fees = GasMgr.NetworkFeeV2(ActiveCustomer.Coin(If(WalletFrom.CoinCode = "USD" OrElse WalletFrom.CoinCode = "", "USDC", WalletFrom.CoinCode), WalletFrom.Network), eTransferSpeed.Immediate)
        ElseIf req.toAccountID > 0 Then
            WalletTo = ActiveCustomer.Accounts.FindAccount(req.toAccountID)

            If WalletTo.Type = eAccountType.DebitCard Then
                Profile = restProfiles.GetProfileDebitCart(WalletTo)
                req.toProfileID = Profile.ID
                output.profile = Profile

                type = eTransactionType.Vendor
            Else
                type = eTransactionType.Transfer
            End If

            If req.rule IsNot Nothing Then
                req.fromAmount = ConvertAmount("USDC", WalletFrom.CoinCode, req.rule.fromAmountFiat).amountCoin
                req.fees = GasMgr.NetworkFeeV2(ActiveCustomer.Coin(If(WalletFrom.CoinCode = "USD" OrElse WalletFrom.CoinCode = "", "USDC", WalletFrom.CoinCode), WalletFrom.Network), eTransferSpeed.Immediate)
            End If
        ElseIf req.toProfileID > 0 Then
            Profile = New DestinationProfile(SessionBasket.Profiles.Select("id = " & req.toProfileID)(0))
            output.profile = Profile

            If req.toInvestOffer IsNot Nothing AndAlso req.toInvestOffer.id > 0 Then
                type = eTransactionType.Transfer
            ElseIf req.fromInvestPos IsNot Nothing AndAlso req.fromInvestPos.id > 0 Then
                type = eTransactionType.Transfer
                req.fromAmount = req.fromInvestPos.todayBalanceFiat
            ElseIf req.toInvestPos IsNot Nothing AndAlso req.toInvestPos.id > 0 Then
                type = eTransactionType.Transfer
            Else
                type = eTransactionType.Vendor
            End If
        Else
            Throw New gsException("Destination not defined")
        End If

        If req.direction = eTransferDirection.Receiving AndAlso req.exchangeProviderType = eExchangeProviderType.Defi Then
            Throw New gsException("DiFi does not support 'Receiving' route")
        End If

        Dim cache As Soss.Client.NamedCache = Soss.Client.CacheFactory.GetCache(SessionBasket.CacheName)
        Dim estimateKey = $"estimate-{ActiveCustomer.ID}-{SessionBasket.CurrentVisitor.User.ID}"
        If Not req.startRecovery AndAlso req.toInvestOffer Is Nothing AndAlso req.toInvestPos Is Nothing AndAlso req.fromInvestPos Is Nothing AndAlso req.rule Is Nothing Then
            Dim estimateID As String = CType(cache.Retrieve(estimateKey, False), String)
            If String.IsNullOrEmpty(estimateID) Then
                Throw New gsException("Estimate for this request already expired or missing")
            ElseIf estimateID <> req.estimateID Then
                Throw New gsException("Estimate ID doesn't match for this request")
            End If
        End If


        Dim CoinFrom As CryptoCoin = Nothing
        Dim CoinTo As GlobalStaffingCrypto.CryptoCoin = Nothing
        Dim CoinCurrency As GlobalStaffingCrypto.CryptoCoin = Nothing


        If WalletTo IsNot Nothing Then
            CoinTo = ActiveCustomer.Coin(If(WalletTo.CoinCode = "USD" OrElse WalletTo.CoinCode = "", "USDC", WalletTo.CoinCode), WalletTo.Network)
            If WalletTo.Type = eAccountType.DebitCard Then
                req.toAddress = Profile.toAddress
                If Profile.PreferredNetwork <> "" Then req.toNetwork = Profile.PreferredNetwork
            Else
                If WalletTo.Address <> "" Then req.toAddress = WalletTo.Address
                If WalletTo.Network <> "" Then req.toNetwork = WalletTo.Network
            End If
        ElseIf req.toInvestOffer IsNot Nothing Then
            Dim offer = SessionBasket.GetInvestOffers.FirstOrDefault(Function(x) x.id = req.toInvestOffer.id)
            CoinTo = ActiveCustomer.Coin(WalletFrom.Coins(0).coinCode, WalletFrom.Coins(0).network)
            req.toAddress = "invest:" & offer.PoolKey
        ElseIf req.toInvestPos IsNot Nothing Then
            CoinTo = ActiveCustomer.Coin(WalletFrom.Coins(0).coinCode, WalletFrom.Coins(0).network)
            req.toAddress = req.toInvestPos.providerAccountID
        ElseIf req.fromInvestPos IsNot Nothing Then
            WalletTo = ActiveCustomer.Accounts.FindtAccountByAppID(req.fromInvestPos.appID)
            CoinTo = ActiveCustomer.Coin(If(WalletTo.CoinCode = "USD" OrElse WalletTo.CoinCode = "", "USDC", WalletTo.CoinCode), WalletTo.Network)
            req.toAddress = WalletTo.Address
            req.toNetwork = "ETH"

            WalletFrom = New Account With {
                .Address = req.fromInvestPos.providerAccountID,
                .Type = eAccountType.StorageWallet
                }
            WalletFrom.Coins.Add(New AccountCoin With {.coinCode = CoinTo.CoinCode, .network = CoinTo.Network})

            appFromR = SessionBasket.Apps.Select("id = " & WalletTo.AppID)(0)
            appFrom = New App(appFromR)
        Else
            If {"GBP", "EUR"}.Contains(Profile.toCoinCode.ToUpper) Then
                CoinTo = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = Profile.toCoinCode.ToUpper, .Decimals = 2, .ContractAddress = "", .Network = "FIAT"}
            Else
                If Profile.PreferredNetwork = "" AndAlso req.toNetwork = "" Then
                    output.errors.Add(New DataItem With {.ID = "critical", .Value = "Blockchain network cannot be resolved"})
                Else
                    CoinTo = ActiveCustomer.Coin(Profile.toCoinCode, If(Profile.PreferredNetwork <> "", Profile.PreferredNetwork, req.toNetwork), True)
                End If
            End If

            If Profile.PreferredNetwork <> "" Then req.toNetwork = Profile.PreferredNetwork
            If req.toAddress = "" AndAlso Profile.toAddress <> "" Then
                req.toAddress = Profile.toAddress
            End If

            If Profile.toAddress.Replace("123", "") = "" AndAlso req.toAddress = "" Then
                If Profile.withdrawExchangeID > ExchangeService.Exchange.None OrElse Profile.Type = eDestinationProfileType.Withdraw Then
                    'wallet not needed
                    If Profile.withdrawAppID = 0 Then
                        output.errors.Add(New DataItem With {.ID = "txtToAddress", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletRequired2")})
                    End If
                ElseIf Profile.Type <> eDestinationProfileType.SpritzBill Then
                    output.errors.Add(New DataItem With {.ID = "txtToAddress", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletRequired2")})
                End If
            Else
                If Profile.Type <> eDestinationProfileType.BitPay AndAlso Profile.Type <> eDestinationProfileType.BitRefill AndAlso Profile.Type <> eDestinationProfileType.SpritzBill AndAlso Profile.Type <> eDestinationProfileType.SpritzBank Then
                    If req.toNetwork <> "" Then
                        Dim n = SessionBasket.AvailableNetworks(CoinTo.CoinCode).FirstOrDefault(Function(x) x.ID = req.toNetwork)
                        If n Is Nothing Then
                            'try native coin instead of token
                            n = SessionBasket.AvailableNetworks(req.toNetwork).FirstOrDefault
                        End If
                        If n Is Nothing Then
                            Throw New gsException($"No network details available for {CoinTo.CoinCode}")
                        End If
                        If Regex.IsMatch(req.toAddress, n.Value2) = False Then
                            output.errors.Add(New DataItem With {.ID = "txtToAddress", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletInvalid2")})
                        End If
                    Else
                        If Common.isValidCoinAddress(CoinTo, req.toAddress) = False Then
                            output.errors.Add(New DataItem With {.ID = "txtToAddress", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "walletInvalid2")})
                        Else
                            req.toNetwork = CoinTo.Network
                        End If
                    End If
                End If
            End If
        End If

        CoinFrom = ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Key = WalletFrom.CoinCode & "-" & WalletFrom.Network OrElse (x.Key = "USDC-ETH" AndAlso WalletFrom.Type = eAccountType.Exchange)).Value 'wyre account (Exchange) need to extract USDC

        If req.coinCurrency Is Nothing Then
            CoinCurrency = CoinFrom
        ElseIf req.coinCurrency.coinCode = "USD" Then
            CoinCurrency = ActiveCustomer.Coin("USDC", "ETH")
        Else
            CoinCurrency = ActiveCustomer.Coin(req.coinCurrency.coinCode, req.coinCurrency.network, True)
        End If

        Dim usdcAmount As Decimal
        Dim fromAmount As Decimal
        Dim fiatAmount As Decimal

        'If Profile IsNot Nothing _
        '    AndAlso (Profile.Type = eDestinationProfileType.SpritzBill OrElse Profile.Type = eDestinationProfileType.SpritzBank) _
        '    AndAlso req.newFromAmount > 0 Then

        '    If req.newFromAmount > req.amount Then
        '        req.fees -= req.newFromAmount - req.amount
        '    End If

        '    req.amount = req.newFromAmount

        'End If
        If CoinCurrency.CoinCode = WalletFrom.CoinCode Then
            fromAmount = req.fromAmount
        Else
            fromAmount = CDec(CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, WalletFrom.CoinCode, req.fromAmount).GetAwaiter.GetResult)
        End If

        usdcAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(WalletFrom.CoinCode, "USDC", fromAmount).GetAwaiter.GetResult())
        If CoinCurrency.CoinCode = ActiveCustomer.fiatCode Then
            fiatAmount = req.fromAmount
        Else
            fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, ActiveCustomer.fiatCode, req.fromAmount).GetAwaiter.GetResult())
        End If

        If req.exchangeProviderType = eExchangeProviderType.SystemExchange AndAlso fiatAmount > largeAmountLimit AndAlso
            (CoinFrom.CoinCode <> CoinTo.CoinCode OrElse CoinFrom.Network <> CoinTo.Network) Then

            If req.largeAmountDirective = eLargeAmountDirective.None Then
                output.errors.Add(New DataItem With {.ID = "confirmation", .Value = "Large amount transaction directive is required"})
            ElseIf req.direction = eTransferDirection.Receiving AndAlso req.largeAmountDirective = eLargeAmountDirective.Split Then
                Throw New gsException("Large amount transaction cannot deliver exact amount because it will be split into multiple")
            End If
        End If

        Dim holdPayment As TransactionsApprovalRule = Nothing
        If output.errors.Count = 0 Then
            If Profile Is Nothing Then
                Profile = New DestinationProfile(SessionBasket.Profiles.Select("incomingTransfer=1", "id")(0))

                holdPayment = SessionBasket.CustomerApprovalRule(ApprovalRule.eRuleType.Transaction, WalletFrom, ApprovalRule.eRuleTransactionType.Account, WalletTo.ID, fiatAmount)
            Else
                holdPayment = SessionBasket.CustomerApprovalRule(ApprovalRule.eRuleType.Transaction, WalletFrom, ApprovalRule.eRuleTransactionType.Profile, Profile.ID, fiatAmount)
            End If
        End If

        Dim cf = SessionBasket.CheckFeeFunds(ActiveCustomer, req.fees, 0, 0, 0)
        If cf("result") = "fail" Then
            If SessionBasket.Visitor.ActiveCustomer.EntryWallet.Address = req.toAddress Then
                ' ignore if sending to primary
            ElseIf type = eTransactionType.ServiceReplenish Then
                ' ignore if manually replenishing fee account
            ElseIf type = eTransactionType.VendorAutoPay Then
                ' ignore if we cannot cancel auto transactions
            ElseIf SessionBasket.Visitor.ActiveCustomer.IncomingGasWallet = req.toAddress Then
                ' ignore if manually replenish fee station
            Else
                output.errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughForFees").Replace("~FEE~", FormatCurrency(req.fees)), .Value3 = "cID-notEnoughForFees"})
            End If
        End If

        If req.direction = eTransferDirection.Receiving AndAlso WalletFrom.Type = eAccountType.Exchange Then
            output.errors.Add(New DataItem With {.ID = "cboFrom", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "exchangeDirection")})
            'ElseIf usdcAmount < 1 Then
            '    output.errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountRequired")})
        ElseIf (CoinFrom.CoinCode = CoinTo.CoinCode AndAlso
                CoinFrom.Network = CoinTo.Network AndAlso
                (Profile Is Nothing OrElse Profile.Anonymous = eAnonymousType.None)) Then

            'no limit for sending same coin
        ElseIf usdcAmount <= 20 Then 'needs exchange
            output.errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountMustBeMin2")})
        End If

        If output.errors.Count = 0 Then
            If Profile IsNot Nothing Then
                If Profile.fiatLimit7Day > 0 OrElse Profile.fiatLimit30Day > 0 Then
                    Dim DT As DataTable = DB.ExecuteDT(CN, "spGetProfileSpent", New SqlParameter() {New SqlParameter("@profileID", Profile.ID)})
                    If Profile.fiatLimit7Day > 0 AndAlso Profile.fiatLimit7Day < DT.Rows(0).Item("7Day") + usdcAmount Then
                        output.errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountExceedsLimit").Replace("XXX", 7)})
                    ElseIf Profile.fiatLimit30Day > 0 AndAlso Profile.fiatLimit30Day < DT.Rows(0).Item("30Day") + usdcAmount Then
                        output.errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountExceedsLimit").Replace("XXX", 30)})
                    End If
                End If
            End If

            If output.errors.Count = 0 Then
                If WalletFrom.Type = eAccountType.IncomeWallet Then
                    Dim avail As Decimal = SessionBasket.CheckAvailableFunds(ActiveCustomer, WalletFrom, fromAmount, req.fees)
                    If avail < 0 Then
                        output.errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds") & " " & LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & Common.FormatAmount(WalletFrom.CoinCode, fromAmount + avail)})
                    End If
                Else
                    If (WalletTo Is Nothing OrElse WalletTo.Type <> eAccountType.IncomeWallet) AndAlso req.fees > 0 Then
                        If WalletFrom.CoinCode.ToLower <> "btc" Then
                            Dim avail As Decimal = SessionBasket.AvailableFeeFunds(ActiveCustomer.ID).Value
                            If avail - req.fees <= 0 Then
                                If ActiveCustomer.allowLevel2 Then
                                    avail = SessionBasket.CheckAvailableFunds(ActiveCustomer, ActiveCustomer.EntryWallet, 0, req.fees)
                                End If
                                If avail <= 0 Then
                                    output.errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughForFees").Replace("~FEE~", FormatCurrency(req.fees)), .Value3 = "cID-notEnoughForFees"})
                                End If
                            End If
                        End If
                    End If


                    If output.errors.Count = 0 AndAlso req.fromInvestPos Is Nothing Then
                        Dim avail As Decimal = SessionBasket.CheckAvailableFunds(ActiveCustomer, WalletFrom, fromAmount, 0)
                        If avail < 0 Then
                            output.errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds"), .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & Common.FormatAmount(WalletFrom.CoinCode, fromAmount + avail) & If(CoinCurrency.isFiat, "", ", " & LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFundsExt") & Common.FormatAmount(WalletFrom.CoinCode, fromAmount))})
                        End If
                    End If
                End If

                If output.errors.Count > 0 AndAlso req.rule IsNot Nothing AndAlso req.rule.nftInvoiceIDs?.Count > 0 Then
                    'approve nftInvoices even though not enough balance to create transaction
                    If req.rule.nftInvoiceIDs IsNot Nothing Then
                        Dim userid = SessionBasket.CurrentVisitor.User.ID

                        For Each id In req.rule.nftInvoiceIDs
                            Dim params As New List(Of SqlParameter)
                            params.Add(New SqlParameter("@id", id))
                            params.Add(New SqlParameter("@payoutInvoiceID", DBNull.Value))
                            params.Add(New SqlParameter("@approveBy", userid))
                            params.Add(New SqlParameter("@approveDate", Now))
                            Dim DT = DB.ExecuteDT(CN, "spSaveCustomerNftInvoice", params.ToArray)
                        Next
                    End If
                End If
            End If

            If CoinFrom.CoinCode.ToLower = "btc" AndAlso req.prefill <> 100 Then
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
                    output.errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFunds"), .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & coinAmount - btcFees & " " & CoinCurrency.CoinCode})
                ElseIf neededAmount > coinAmount - btcFees Then
                    'todo need make warning
                    output.errors.Add(New DataItem With {.ID = "txtAmount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "notEnoughFundsWFee"), .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Maximum Amount") & ": " & coinAmount - btcFees & " " & CoinCurrency.CoinCode})
                End If
            End If

            If output.errors.Count = 0 AndAlso req.startRecovery = False Then
                Dim tierDT As DataTable = DB.ExecuteDT(CN, "spGetCustomerTierValidation", New SqlParameter() {
                                                                                                        New SqlParameter("@customerID", ActiveCustomer.ID),
                                                                                                        New SqlParameter("@amount", usdcAmount)})
                If tierDT.Rows(0).Item(0).ToString <> "" Then
                    Dim requestLimit As String = ""
                    If ActiveCustomer.MasterUserID = SessionBasket.CurrentVisitor.User.ID Then
                        requestLimit = "requestTierLimit"
                    End If

                    output.errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "accountTierError") & LabelMgr.GetText(LabelMgr.eType.Err, tierDT.Rows(0).Item(0).ToString), .Value3 = requestLimit})
                End If
            End If
        End If

        If output.errors.Count = 0 Then
            If WalletTo IsNot Nothing AndAlso WalletTo.Type = eAccountType.InterestWalet AndAlso WalletTo.InvestType = eInvestAccountType.SendWyre Then
                If req.authentication.agreement = False Then
                    If appFromR("investAccountID").ToString = "" Then
                        output.authentication = New UserAuthenticationResult With {.success = False, .errors = New List(Of DataItem)}
                        output.authentication.success = False
                        output.authentication.agreementContent = "By proceeding you agree to the Wyre+ Rewards User Terms <a href='terms.htm' target='_blank'>Terms of Use</a> and Wyre may use account assets pursuant to those terms and some risk and (ii) you agree to Wyre’s Privacy Policy <a href='privacy.htm' target='_blank'>Privacy Policy</a> and authorize Wyre to share your program account information with Cochain.io."
                    End If
                End If
            End If
            If output.authentication Is Nothing Then
                If type = eTransactionType.Transfer AndAlso (WalletFrom.isColdStorage OrElse req.rule IsNot Nothing) Then
                    'skip authontication if transfering within account from MPC wallet
                    Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "transactions", 0, "Authentication Needed", restUsers.eAuthenticateRequest.Skip, restUsers.eAuthenticateRequest.Skip, restUsers.eAuthenticateRequest.Skip, restUsers.eAuthenticateRequest.Skip, restUsers.eAuthenticateRequest.Skip, restUsers.eAuthenticateRequest.Skip)
                    output.authentication = auth
                Else
                    Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "transactions", 0, "Authentication Needed")
                    output.authentication = auth
                End If
            End If
        End If

        If output.errors.Count = 0 AndAlso output.authentication.success Then
            Dim DT As DataTable
            Dim params As List(Of SqlParameter)

            Dim scheduleID As Integer = 0
            Dim sendWyreWithdraw As Boolean = False
            If WalletFrom.Type = eAccountType.Exchange Then
                If appFrom.exchangeID = eExchangeType.SendWyre Then 'wyre withdraw fees are always included into amount
                    sendWyreWithdraw = True
                End If
            End If

            If req.frequency > eScheduleFrequency.None Then
                Dim convertedAmount As Decimal
                If CoinCurrency.CoinCode = WalletFrom.CoinCode Then
                    convertedAmount = req.fromAmount
                Else
                    convertedAmount = CDec(CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, WalletFrom.CoinCode, req.fromAmount).GetAwaiter.GetResult)
                End If

                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", 0))
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                params.Add(New SqlParameter("@startDate", If(req.executeDate > Now, req.executeDate, Today)))
                params.Add(New SqlParameter("@interval", req.frequency))
                params.Add(New SqlParameter("@coinCode", If(WalletFrom.Type = eAccountType.Exchange, CoinTo.CoinCode, WalletFrom.CoinCode)))
                params.Add(New SqlParameter("@amount", convertedAmount))
                params.Add(New SqlParameter("@transactionSpeeed", req.speed))
                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                DT = DB.ExecuteDT(CN, "spSaveSchedule", params.ToArray)
                scheduleID = DT.Rows(0).Item("id")
                SessionBasket.Schedules = Nothing
            End If

            If req.defiOptimize Then
                If appFrom.autoReplenish = False AndAlso appFrom.coldStorageID = "" Then
                    appFrom.autoReplenish = True
                    restAccounts.SaveApp(appFrom, 0, False, False, eAccountType.None, "")
                    SessionBasket.Apps = Nothing

                    If appFrom.status <> eStatus.Deleted Then
                        restAccounts.CheckAppAllowance(appFromR)
                    End If
                End If
            End If

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", 0))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@type", type)) 'vendor
            If scheduleID > 0 Then params.Add(New SqlParameter("@scheduleID", scheduleID))
            params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
            params.Add(New SqlParameter("@fromWallet", If(WalletFrom.Type = eAccountType.Exchange, "accID: " & WalletFrom.ID, WalletFrom.Address)))
            params.Add(New SqlParameter("@fromCoinCode", If(WalletFrom.Type = eAccountType.Exchange, CoinTo.CoinCode, WalletFrom.CoinCode)))
            params.Add(New SqlParameter("@toWallet", If(WalletTo IsNot Nothing AndAlso WalletTo.Type = eAccountType.Exchange, "accID:" & WalletTo.ID, req.toAddress)))
            params.Add(New SqlParameter("@toCoinCode", If(WalletTo IsNot Nothing AndAlso WalletTo.Type = eAccountType.Exchange, CoinFrom.CoinCode, CoinTo.CoinCode)))

            If CoinCurrency.isFiat = False AndAlso (req.direction = eTransferDirection.Sending OrElse req.feeType = eFeeType.GlossBased) Then
                Dim convertedAmount As Decimal

                If req.prefill > 0 AndAlso req.prefill < 100 AndAlso req.fromInvestPos Is Nothing Then
                    convertedAmount = SessionBasket.AvailableFunds(ActiveCustomer.ID, WalletFrom.Address, WalletFrom.CoinCode).availableCoin

                    If WalletFrom Is SessionBasket.Visitor.ActiveCustomer.EntryWallet AndAlso sendWyreWithdraw = False Then

                        Select Case cf("result")
                            Case "confirm", "success"
                                If WalletFrom.CoinCode = "USDC" Then
                                    convertedAmount -= cf("needed")
                                Else
                                    convertedAmount -= CDec(CoinRates.GetAmountFromCoinAsync("USDC", WalletFrom.CoinCode, cf("needed")).GetAwaiter.GetResult)
                                End If
                        End Select
                    End If

                    Dim Coin = ActiveCustomer.Coin(WalletFrom.CoinCode, WalletFrom.Network)
                    If sendWyreWithdraw = False Then
                        If WalletFrom.CoinCode = "ETH" OrElse WalletFrom.CoinCode = "BTC" Then
                            Dim maxGasSpeed As String
                            Select Case req.speed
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

                            Dim gas = CDec(GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(privateKey, req.toAddress, Coin, convertedAmount * CDec(Math.Pow(10, Coin.Decimals)), maxGasSpeed).GetAwaiter.GetResult)
                            If Coin.isBtcBlockchain Then
                                convertedAmount -= gas * 1.1 / CDec(Math.Pow(10, Coin.Decimals))
                            ElseIf Coin.isEthBlockchain Then
                                convertedAmount -= gas / CDec(Math.Pow(10, Coin.Decimals))
                            End If
                        End If
                    End If

                    convertedAmount = Math.Floor((convertedAmount * req.prefill / 100) * CDec(Math.Pow(10, Coin.Decimals))) / CDec(Math.Pow(10, Coin.Decimals))
                    fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, ActiveCustomer.fiatCode, convertedAmount).GetAwaiter.GetResult())
                ElseIf req.prefill > 0 AndAlso req.fromInvestPos IsNot Nothing Then
                    convertedAmount = req.prefill * -1
                    fiatAmount = (req.fromInvestPos.todayBalanceFiat) * (req.prefill / 100)
                ElseIf req.prefill = 100 Then
                    convertedAmount = -100
                Else
                    If CoinCurrency.CoinCode = WalletFrom.CoinCode Then
                        convertedAmount = req.fromAmount
                    Else
                        convertedAmount = CDec(CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, WalletFrom.CoinCode, req.fromAmount).GetAwaiter.GetResult)
                    End If
                End If

                If req.direction = eTransferDirection.Sending Then
                    params.Add(New SqlParameter("@fromAmount", convertedAmount))
                    params.Add(New SqlParameter("@fromAmountFixed", 1))
                    If req.direction = eTransferDirection.Sending OrElse req.feeType = eFeeType.GlossBased Then
                        If req.toAmount > 0 Then
                            params.Add(New SqlParameter("@toAmount", req.toAmount))
                        Else
                            params.Add(New SqlParameter("@toAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult))
                        End If

                        If req.feeType = eFeeType.GlossBased Then
                            params.Add(New SqlParameter("@toAmountFixed", 1))
                        End If
                    End If
                End If
            End If
            If CoinCurrency.isFiat = False AndAlso (req.direction = eTransferDirection.Receiving) Then
                If req.prefill > 0 Then
                    Throw New Exception("use case not supported")
                End If

                Dim convertedAmount As Decimal
                If CoinCurrency.CoinCode = CoinTo.CoinCode Then
                    convertedAmount = req.fromAmount
                Else
                    convertedAmount = CDec(CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, CoinTo.CoinCode, req.fromAmount).GetAwaiter.GetResult)
                End If
                params.Add(New SqlParameter("@toAmount", convertedAmount))
                params.Add(New SqlParameter("@toAmountFixed", 1))
                If req.direction = eTransferDirection.Receiving Then
                    params.Add(New SqlParameter("@fromAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult))
                End If
            End If
            If CoinCurrency.isFiat Then
                If req.prefill > 0 Then
                    Throw New Exception("use case not supported")
                End If

                Dim convertedAmount As Decimal
                If CoinCurrency.CoinCode = CoinTo.CoinCode Then
                    convertedAmount = fiatAmount
                Else
                    convertedAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult)
                End If
                If req.toAmount > 0 Then
                    params.Add(New SqlParameter("@toAmount", req.toAmount))
                Else
                    params.Add(New SqlParameter("@toAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, fiatAmount).GetAwaiter.GetResult))
                End If
                If sendWyreWithdraw = False Then
                    params.Add(New SqlParameter("@fromAmount", If(req.prefill < 0, req.prefill, convertedAmount)))
                ElseIf req.prefill >= 0 Then
                    params.Add(New SqlParameter("@fromAmount", convertedAmount))
                Else
                    params.Add(New SqlParameter("@fromAmount", convertedAmount * Math.Abs(req.prefill) / 100))
                End If
            End If

            params.Add(New SqlParameter("@fromAmountFiat", fiatAmount))
            If req.toAmount > 0 Then
                Dim a = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, req.toAmount).GetAwaiter.GetResult())
                params.Add(New SqlParameter("@toAmountFiat", a))
            Else
                params.Add(New SqlParameter("@toAmountFiat", fiatAmount))
            End If

            If holdPayment IsNot Nothing AndAlso req.startRecovery = False Then
                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.AdminConfirmation))
            ElseIf appFrom.coldStorageID <> "" Then
                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.mpcSign))
            Else
                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            End If
            params.Add(New SqlParameter("@confirmDate", Now))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@transactionSpeeed", req.speed))
            params.Add(New SqlParameter("@allowedSlippage", req.allowedSlippage))
            params.Add(New SqlParameter("@allowedFiatLoss", req.allowedFiatLoss))
            params.Add(New SqlParameter("@allowedRetries", req.allowedRetries))

            If req.wireNote <> "" Then params.Add(New SqlParameter("@notes", req.wireNote))

            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim resp As DateTime = client.GetEstimatedFinishDate(fiatAmount, 3)
            Dim span As New TimeSpan(resp.Ticks)
            span = span.Subtract(New TimeSpan(Now.Ticks))
            If Common.ConvertInteger(Profile.Anonymous) <> eAnonymousType.None Then
                span = span.Add(New TimeSpan(0, 30, 0))
            End If
            params.Add(New SqlParameter("@timeToComplete", span.Ticks))
            params.Add(New SqlParameter("@estimateFee", req.fees))
            params.Add(New SqlParameter("@network", req.toNetwork))
            params.Add(New SqlParameter("@fromNetwork", WalletFrom.Network))

            If req.exchangeProviderAppID > 0 Then
                params.Add(New SqlParameter("@exchangeProviderAppID", req.exchangeProviderAppID))
            ElseIf Profile.exchangeProviderAppID > 0 Then
                params.Add(New SqlParameter("@exchangeProviderAppID", Profile.exchangeProviderAppID))
            End If
            If req.exchangeProviderType > eExchangeProviderType.None Then
                params.Add(New SqlParameter("@exchangeProviderType", req.exchangeProviderType))
            ElseIf Profile.exchangeProviderType > 0 Then
                params.Add(New SqlParameter("@exchangeProviderType", Profile.exchangeProviderType))
            ElseIf ActiveCustomer.allowSystemExchange Then
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
            Else
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.Defi))
            End If

            If req.executeDate > Now Then params.Add(New SqlParameter("@createDate", req.executeDate))

            If holdPayment IsNot Nothing Then
                If holdPayment.Rule IsNot Nothing Then
                    params.Add(New SqlParameter("@approveRuleId", holdPayment.Rule.ID))
                End If
                params.Add(New SqlParameter("@approveById", holdPayment.ApproveBy1aID))
            End If

            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
            If WalletFrom.IsBB Then
                params.Add(New SqlParameter("@fromWalletBB", WalletFrom.bbWallet))
            End If
            Dim bbW = SessionBasket.AppBB(req.toAddress, CoinTo.CoinCode)
            If bbW IsNot Nothing Then
                params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
            End If
            Dim ToAmount As Decimal = params.FirstOrDefault(Function(x) x.ParameterName.ToLower = "@toamount").Value
            params.Add(New SqlParameter("@estimateCoinAmount", ToAmount))
            If req.receiptID > 0 Then
                params.Add(New SqlParameter("@externalPrivateInvoiceID", req.receiptID)) 'map outgoing transaction to existing invoice, when setting invoice through wizard
            End If

            Dim transactionID As Integer = 0
            If req.largeAmountDirective = eLargeAmountDirective.Split Then
                Dim pFA = params.FirstOrDefault(Function(x) x.ParameterName.ToLower = "@fromamount")
                Dim pFFA = params.FirstOrDefault(Function(x) x.ParameterName.ToLower = "@fromamountfiat")
                Dim pTA = params.FirstOrDefault(Function(x) x.ParameterName.ToLower = "@toamount")
                Dim pTFA = params.FirstOrDefault(Function(x) x.ParameterName.ToLower = "@toamountfiat")

                Dim leftAmount = pFFA.Value
                Dim splitCount = 0
                Do While leftAmount > 0
                    splitCount += 1
                    Dim newParamList As New List(Of SqlParameter)
                    Dim newFiat = Math.Min(largeAmountLimit, leftAmount)
                    If newFiat = leftAmount AndAlso CoinFrom.IsNative Then
                        Dim fee = splitCount * 1.5D * GasMgr.NetworkFeeV2(CoinFrom, eTransferSpeed.Immediate)
                        If newFiat <= fee Then Exit Do
                        newFiat -= fee
                    End If
                    Dim newFromCoinAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, newFiat).GetAwaiter.GetResult)
                    Dim newToCoinAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, newFiat).GetAwaiter.GetResult)

                    For Each P In params
                        If P Is pFFA Then
                            newParamList.Add(New SqlParameter(pFFA.ParameterName, newFiat))
                            newParamList.Add(New SqlParameter(pFA.ParameterName, newFromCoinAmount))
                        ElseIf P Is pFA Then
                            Continue For
                        ElseIf P Is pTFA Then
                            newParamList.Add(New SqlParameter(pTFA.ParameterName, newFiat))
                            newParamList.Add(New SqlParameter(pTA.ParameterName, newToCoinAmount))
                        ElseIf P Is pTA Then
                            Continue For
                        Else
                            newParamList.Add(New SqlParameter(P.ParameterName, P.Value))
                        End If
                    Next
                    leftAmount -= newFiat

                    DT = Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(newParamList, False)
                    If transactionID = 0 Then
                        transactionID = DT.Rows(0).Item("id")
                    End If
                Loop
            Else
                If fiatAmount > largeAmountLimit Then
                    params.Add(New SqlParameter("@maxAmountOverride", 1))
                End If
                DT = Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
                transactionID = DT.Rows(0).Item("id")
            End If

            If req.startRecovery Then
                If appFrom.mpcRecovery IsNot Nothing AndAlso appFrom.mpcRecovery.available Then
                    Dim newParamList As New List(Of SqlParameter)
                    newParamList.Add(New SqlParameter("@id", -1))
                    newParamList.Add(New SqlParameter("@appID", appFrom.id))
                    newParamList.Add(New SqlParameter("@transactionID", transactionID))
                    newParamList.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                    newParamList.Add(New SqlParameter("@admin1userID", appFrom.mpcRecovery.admin1ID))
                    newParamList.Add(New SqlParameter("@admin2userID", appFrom.mpcRecovery.admin2ID))

                    DB.ExecuteNonQuery(CN, "spSaveTransactionsRecovery", newParamList.ToArray)

                    SessionBasket.GetTransactionApprovals(appFrom.mpcRecovery.admin1ID) = Nothing
                End If
            Else
                Dim user = SessionBasket.CurrentVisitor.User
                If holdPayment IsNot Nothing Then
                    SessionBasket.GetTransactionApprovals(user.ID) = Nothing

                    Dim DS = SessionBasket.GetTransactionApprovals(user.ID)
                    output.neededApprovals.AddRange(DS.Tables(0).Select($"transactionID={transactionID}").Select(Function(r) New TransactionApproval(r, TransactionApproval.eAction.AdminApprove, user, ActiveCustomer)).ToList)
                End If
                If appFrom.coldStorageID <> "" Then
                    SessionBasket.GetTransactionForSign(ActiveCustomer.ID) = Nothing

                    DT = SessionBasket.GetTransactionForSign(ActiveCustomer.ID)
                    output.neededApprovals.AddRange(DT.Select($"transactionID={transactionID}").Select(Function(r) New TransactionApproval(r, TransactionApproval.eAction.Sign, user, ActiveCustomer)))
                End If
            End If

            'Dim th = New Threading.Thread(New ThreadStart(Sub()
            '                                                  Threading.Thread.Sleep(1000)
            '                                                  SessionBasket.IsNewTransactionWaiting = True
            '                                              End Sub))
            'th.Start()
            SessionBasket.IsNewTransactionWaiting = True
            'IO.File.AppendAllText("c:\log\trantest.txt", Now.ToString("HH:mm:ss.fff"))

            output.transactionID = transactionID
            output.sourcewallet = WalletFrom.Address
            output.blockchain = restCommon.BlockchainURL(WalletFrom, IIf(WalletFrom.IsBB, Account.eBlockChain.Internal, Account.eBlockChain.External), 0)

            If req.receiptID = 0 AndAlso req.receipt IsNot Nothing AndAlso req.receipt.Count > 0 Then
                Dim PrivateInvoice = New Invoice With {.items = New List(Of InvoiceItem)}
                PrivateInvoice.items = req.receipt.Select(Function(x) New InvoiceItem With {.Description = x.description,
                                                                                            .Item = x.item,
                                                                                            .Price = x.price,
                                                                                            .Qty = x.qty,
                                                                                            .GroupName = x.groupName}).ToList

                PrivateInvoice.addressID = Profile.addressID
                If req.invoceDate > DateTime.MinValue Then PrivateInvoice.invoiceDate = req.invoceDate

                PrivateInvoice.Save(CN, 1, transactionID, ActiveCustomer.ID)

                If req.rule IsNot Nothing Then
                    'map nftInvoices to invoice
                    If req.rule.nftInvoiceIDs IsNot Nothing Then
                        Dim userid = SessionBasket.CurrentVisitor.User.ID

                        For Each id In req.rule.nftInvoiceIDs
                            params = New List(Of SqlParameter)
                            params.Add(New SqlParameter("@id", id))
                            params.Add(New SqlParameter("@payoutInvoiceID", PrivateInvoice.id))
                            params.Add(New SqlParameter("@approveBy", userid))
                            params.Add(New SqlParameter("@approveDate", Now))
                            DT = DB.ExecuteDT(CN, "spSaveCustomerNftInvoice", params.ToArray)
                        Next
                    End If
                End If
            End If
            If req.invoicePublicURL <> "" Then
                'Dim inv = LoadInvoices(0, req.invoicePublicURL, Nothing)(0)

                'If inv.settleDate <= #1/1/2000# Then
                '    params.Clear()
                '    params.Add(New SqlParameter("@id", inv.id))
                '    params.Add(New SqlParameter("@customerID", 0))
                '    params.Add(New SqlParameter("@deletePaymentMethods", 1))
                '    DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)

                '    params.Clear()
                '    params.Add(New SqlParameter("@id", inv.id))
                '    params.Add(New SqlParameter("@customerID", 0))
                '    params.Add(New SqlParameter("@deleteItems", 0))
                '    params.Add(New SqlParameter("@taskID", 0))
                '    DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)

                '    params.Clear()
                '    params.Add(New SqlParameter("@id", -1))
                '    params.Add(New SqlParameter("@invoiceID", inv.id))
                '    params.Add(New SqlParameter("@coinCode", CoinTo.CoinCode))
                '    params.Add(New SqlParameter("@network", CoinTo.Network))
                '    params.Add(New SqlParameter("@amount", ToAmount))
                '    DB.ExecuteDT(CN, "spSaveInvoicePaymentMethod", params.ToArray)
                'End If
            End If

            cache.Remove(estimateKey)

            If appFrom.coldStorageID <> "" Then
                SessionBasket.GetTransactionForSign(ActiveCustomer.ID) = Nothing
            End If
            Notifications.SendPaymentNotification(Profile.Name, FormatCurrency(fiatAmount), transactionID, "", holdPayment)
            SessionBasket.ResetAvailableFunds(ActiveCustomer.ID, WalletFrom.Address, WalletFrom.CoinCode)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function AvailableExchangeProviders(Request As HttpRequestMessage, req As AvailableExchangeProvidersInput) As HttpResponseMessage
        Dim output As New AvailableExchangeProvidersResult With {.exchangeTypes = New List(Of LookupItem2), .directRoute = False}
        Dim ActiveCustomer = SessionBasket.Visitor.ActiveCustomer

        Dim exchanges As String() = New String() {eExchangeType.Binance, eExchangeType.Coinbase, eExchangeType.OKX, eExchangeType.GateIo, eExchangeType.Kraken}

        If req.toAccountID > 0 Then
            'allow user exchanges only for transfers, for compliance
            output.exchangeProviders = SessionBasket.Apps.Select($"exchangeID in({Join(exchanges, ",")})").Select(Function(x) New LookupItem2 With {.ID = x("id"), .Value = x("name")}).ToList
        Else
            output.exchangeProviders = New List(Of LookupItem2)
        End If

        Dim Profile As ProfileView1
        Dim fromCoinCode As String
        Dim fromNetwork As String
        Dim fromType As eAppType
        Dim fromBB As Boolean
        Dim toCoinCode As String
        Dim toNetwork As String
        Dim toType As eAppType
        Dim toBB As Boolean

        Dim preferredExchangeProviderType As eExchangeProviderType
        Dim preferredExchangeProviderAppID As Integer

        If ActiveCustomer.ExchangeProviderAppID > 0 Then
            Dim R = SessionBasket.Apps.Select("id = " & ActiveCustomer.ExchangeProviderAppID).FirstOrDefault
            If R IsNot Nothing Then
                preferredExchangeProviderType = eExchangeProviderType.UserExchange
                preferredExchangeProviderAppID = ActiveCustomer.ExchangeProviderAppID
            End If
        End If

        If req.fromAccountID > 0 Then
            Dim Acc = ActiveCustomer.Accounts.FindAccount(req.fromAccountID)
            Dim App = New App(SessionBasket.Apps.Select("id = " & Acc.AppID).FirstOrDefault)
            fromCoinCode = App.bankName
            fromNetwork = App.network
            fromType = App.type
            fromBB = Acc.IsBB
        Else
            fromCoinCode = req.fromCoinCode
            fromNetwork = req.fromNetwork
            fromType = eAppType.Wallet
            fromBB = False
        End If
        If req.toAccountID > 0 Then
            Dim Acc = ActiveCustomer.Accounts.FindAccount(req.toAccountID)
            Dim App = New App(SessionBasket.Apps.Select("id = " & Acc.AppID).FirstOrDefault)
            toCoinCode = App.bankName
            toNetwork = App.network
            toType = App.type
            toBB = Acc.IsBB
        ElseIf req.profileID > 0 Then
            Profile = SessionBasket.Profiles.Select("id = " & req.profileID, "").Select(Function(x) New ProfileView1(x))(0)
            If Profile.type = eDestinationProfileType.Withdraw Then
                preferredExchangeProviderType = eExchangeProviderType.UserExchange
                preferredExchangeProviderAppID = Profile.withdrawAppID
            Else
                preferredExchangeProviderType = Profile.preferredExchangeProviderType
                preferredExchangeProviderAppID = Profile.preferredExchangeProviderAppID
            End If

            toCoinCode = req.toCoinCode
            toNetwork = req.toNetwork

            Select Case Profile.segment
                Case ProfileView1.eSegment.Vendor, ProfileView1.eSegment.Income
                    If Profile.type = eDestinationProfileType.Exchange Then
                        toType = eAppType.Exchange
                    Else
                        toType = eAppType.Wallet
                    End If
                Case ProfileView1.eSegment.Bank, ProfileView1.eSegment.Wire
                    toType = eAppType.Bank
                Case ProfileView1.eSegment.DebitCard, ProfileView1.eSegment.GiftCard
                    toType = eAppType.DebitCard
            End Select
            toBB = False
        Else
            toCoinCode = req.toCoinCode
            toNetwork = req.toNetwork
            toType = eAppType.Wallet
            toBB = False
        End If

        If String.Compare(fromCoinCode, toCoinCode, True) = 0 AndAlso String.Compare(fromNetwork, toNetwork, True) = 0 Then
            output.directRoute = True
        ElseIf fromBB AndAlso toBB Then
            output.directRoute = True
        Else
            Select Case toType
                Case eAppType.DebitCard
                    Select Case fromCoinCode
                        Case "USDC", "BTC", "ETH"
                            output.directRoute = True
                    End Select
                Case eAppType.Bank
                    Select Case fromCoinCode
                        Case "USDC", "BTC", "ETH"
                            output.directRoute = True
                    End Select
            End Select

            Dim systemSelected As Boolean = preferredExchangeProviderType = eExchangeProviderType.SystemExchange OrElse ActiveCustomer.allowSystemExchange
            Dim userSelected As Boolean = (output.exchangeProviders.Count > 0 OrElse preferredExchangeProviderAppID > 0) AndAlso (preferredExchangeProviderType = eExchangeProviderType.UserExchange OrElse systemSelected = False)
            Dim defiSelected As Boolean = preferredExchangeProviderType = eExchangeProviderType.None OrElse preferredExchangeProviderType = eExchangeProviderType.Defi  'OrElse (systemSelected = False AndAlso userSelected = False)
            Dim defiAvailable As Boolean = True

            If fromCoinCode = "PEP" Or toCoinCode = "PEP" Then
                Throw New gsException("PEP is not available for exchange")
            End If

            If fromType <> eAppType.Wallet OrElse toType <> eAppType.Wallet Then
                defiAvailable = False
            ElseIf req.direction = eTransferDirection.Receiving Then
                defiAvailable = False
            ElseIf fromNetwork.ToUpper = "TRX" OrElse toNetwork.ToUpper = "TRX" _
                    OrElse fromNetwork.ToUpper = "LTC" OrElse toNetwork.ToUpper = "LTC" _
                    OrElse fromNetwork.ToUpper = "DOGE" OrElse toNetwork.ToUpper = "DOGE" _
                    OrElse fromNetwork.ToUpper = "ETC" OrElse toNetwork.ToUpper = "ETC" _
                    OrElse fromNetwork.ToUpper = "KDA" OrElse toNetwork.ToUpper = "KDA" _
                    OrElse fromNetwork.ToUpper = "BEL" OrElse toNetwork.ToUpper = "BEL" _
                    OrElse fromNetwork.ToUpper = "LKY" OrElse toNetwork.ToUpper = "LKY" _
                    OrElse fromNetwork.ToUpper = "JKC" OrElse toNetwork.ToUpper = "JKC" _
                    OrElse fromNetwork.ToUpper = "ZIL" OrElse toNetwork.ToUpper = "ZIL" _
                    OrElse fromNetwork.ToUpper = "ARBEVM" OrElse toNetwork.ToUpper = "ARBEVM" Then
                defiAvailable = False
            End If

            If userSelected Then
                defiSelected = False
                systemSelected = False
            ElseIf defiSelected Then
                systemSelected = False
            End If

            If preferredExchangeProviderAppID > 0 OrElse output.exchangeProviders.Count > 0 Then
                output.exchangeTypes.Add(New LookupItem2 With {.ID = eExchangeProviderType.UserExchange, .Value = "User Exchange", .Selected = userSelected})
            End If
            If ActiveCustomer.allowSystemExchange Then
                output.exchangeTypes.Add(New LookupItem2 With {.ID = eExchangeProviderType.SystemExchange, .Value = "Internal Exchange", .Selected = systemSelected})
            End If
            If defiAvailable Then
                output.exchangeTypes.Add(New LookupItem2 With {.ID = eExchangeProviderType.Defi, .Value = "DeFi", .Selected = defiSelected})
            End If

            If preferredExchangeProviderAppID > 0 Then
                Dim item = output.exchangeProviders.FirstOrDefault(Function(x) x.ID = preferredExchangeProviderAppID)
                If item IsNot Nothing Then
                    item.Selected = True
                End If
            ElseIf output.exchangeProviders.Count > 0 Then
                output.exchangeProviders(0).Selected = True
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function EstimateTransaction(Request As HttpRequestMessage, req As EstimateTransactionInput) As HttpResponseMessage
        Dim output As New EstimateTransactionResult With {.errors = New List(Of DataItem)}
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim WalletFrom As Account = Nothing
        Dim WalletTo As Account = Nothing
        Dim Profile As DestinationProfile = Nothing
        Dim allReceivingFee As Boolean

        If req.transaction.fromAccountID > 0 Then
            WalletFrom = ActiveCustomer.Accounts.FindAccount(req.transaction.fromAccountID)

            If WalletFrom.Type = eAccountType.Exchange Then
                If SessionBasket.Apps.Select("id = " & WalletFrom.AppID)(0)("exchangeID") = eExchangeType.SendWyre Then 'wyre withdraw fees are always included into amount
                    allReceivingFee = True
                End If
            End If
        ElseIf ActiveCustomer.allowLevel2 Then
            WalletFrom = ActiveCustomer.EntryWallet
        End If

        If req.profile IsNot Nothing Then 'used for quickpay to send dummy profile 
            Profile = req.profile.PopulateProfile
        ElseIf req.transaction.toAccountID > 0 Then
            WalletTo = ActiveCustomer.Accounts.FindAccount(req.transaction.toAccountID)
            req.includeNetworks = False

            If WalletTo.Type = eAccountType.DebitCard Then
                Profile = restProfiles.GetProfileDebitCart(WalletTo)
                req.transaction.toProfileID = Profile.ID
            End If
        ElseIf req.transaction.toProfileID > 0 Then
            Profile = New DestinationProfile(SessionBasket.Profiles.Select("id = " & req.transaction.toProfileID)(0))
        Else
            Throw New gsException("Destination not defined")
        End If

        If Profile IsNot Nothing Then
            If req.transaction.toInvestOffer IsNot Nothing Then
                Profile.toAddress = $"invest:{req.transaction.toInvestOffer.poolKey}"
            ElseIf req.transaction.toInvestPos IsNot Nothing Then
                Profile.toAddress = req.transaction.toInvestPos.providerAccountID
            End If
        End If

        Dim CoinFrom = ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Key = WalletFrom.CoinCode & "-" & WalletFrom.Network OrElse (x.Key = "USDC-ETH" AndAlso WalletFrom.Type = eAccountType.Exchange)).Value 'wyre account (Exchange) need to extract USDC
        Dim CoinTo As GlobalStaffingCrypto.CryptoCoin
        Dim CoinCurrency As GlobalStaffingCrypto.CryptoCoin

        If req.transaction.coinCurrency Is Nothing Then
            CoinCurrency = CoinFrom
        ElseIf req.transaction.coinCurrency.coinCode = "USD" Then
            CoinCurrency = ActiveCustomer.Coin("USDC", "ETH")
        Else
            CoinCurrency = ActiveCustomer.Coin(req.transaction.coinCurrency.coinCode, req.transaction.coinCurrency.network, True)
        End If

        If WalletTo IsNot Nothing Then
            CoinTo = ActiveCustomer.Coin(If(WalletTo.CoinCode = "USD" OrElse WalletTo.CoinCode = "", "USDC", WalletTo.CoinCode), WalletTo.Network)
        Else
            If {"GBP", "EUR"}.Contains(Profile.toCoinCode.ToUpper) Then
                CoinTo = New GlobalStaffingCrypto.CryptoCoin With {.CoinCode = Profile.toCoinCode.ToUpper, .Decimals = 0, .ContractAddress = "", .Network = "FIAT"}
            Else
                Dim network As String = "ETH"
                If Profile.PreferredNetwork <> "" Then
                    network = Profile.PreferredNetwork
                ElseIf Profile.toCoinCode.ToLower = "btc" Then
                    network = "btc"
                Else
                    network = "ETH"
                End If
                CoinTo = ActiveCustomer.Coin(Profile.toCoinCode, If(Profile.PreferredNetwork <> "", Profile.PreferredNetwork, network), True)
            End If
        End If


        Dim usdcAmount As Decimal
        Dim allFees As List(Of FeeInfo) = Nothing
        Dim fees As FeeInfo = Nothing
        Dim fiatAmount As Decimal

        If req.transaction.fromAmount = 0 Then
            fees = New FeeInfo
        Else
            If CoinCurrency.CoinCode = "USDC" Then
                usdcAmount = req.transaction.fromAmount
                fiatAmount = usdcAmount
            Else
                usdcAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinCurrency.CoinCode, "USDC", req.transaction.fromAmount).GetAwaiter.GetResult())
                fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, usdcAmount).GetAwaiter.GetResult())
            End If


            allFees = SessionBasket.GetTransferFee(
                        ActiveCustomer,
                        WalletFrom,
                        WalletTo,
                        Profile,
                        req.transaction.toAddress,
                        CoinFrom,
                        req.transaction.fromAmount,
                        CoinCurrency,
                        CoinTo,
                        usdcAmount,
                        True,
                        req.transaction.speed, req.transaction.direction, req.transaction.gurantee, req.includeNetworks,
                        req.transaction.exchangeProviderType, req.transaction.exchangeProviderAppID, req.transaction.allowedRetries, req.transaction.allowedSlippage)

            fees = allFees.FirstOrDefault(Function(x) x.Choosen)

            If fees Is Nothing Then
                Throw New gsException($"{WalletFrom.Network} > {req.transaction.toNetwork} route cannot be resolved ({req.transaction.exchangeProviderType.ToString })")
            End If

            If req.transaction.toNetwork <> "" Then
                If fees.Network <> req.transaction.toNetwork Then
                    Dim override = SessionBasket.AvailableNetworks(CoinTo.CoinCode).FirstOrDefault(Function(x) x.ID = req.transaction.toNetwork)

                    fees.Choosen = False

                    fees = allFees.FirstOrDefault(Function(x) x.Network = override.ID)
                    Try
                        fees.Choosen = True
                    Catch ex As Exception
                        Throw New gsException($"{WalletFrom.Network} > {req.transaction.toNetwork} is not avaialable at this time")
                    End Try

                    allFees.Sort()
                End If
            ElseIf String.IsNullOrEmpty(req.transaction.toAddress) = False Then
                Dim list = SessionBasket.AvailableNetworks(CoinTo.CoinCode).Where(Function(x) Regex.IsMatch(req.transaction.toAddress, x.Value2)).ToList
                If list.Count > 0 AndAlso list.FirstOrDefault(Function(x) x.ID = fees.Network) Is Nothing Then
                    fees.Choosen = False

                    fees = allFees.FirstOrDefault(Function(x) x.Network = list(0).ID)
                    If fees Is Nothing Then
                        output.errors.Add(New DataItem With {.ID = "txtToAddress", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "invalidNetwork")})
                    Else
                        fees.Choosen = True

                        allFees.Sort()
                    End If
                End If
            End If
        End If



        If output.errors.Count = 0 Then
            If allFees IsNot Nothing Then
                For Each F In allFees
                    If CoinCurrency.CoinCode = "USD" OrElse CoinCurrency.CoinCode = "USDC" Then
                        F.FiatSendingFee = F.SendingFee
                        F.FiatReceivingFee = F.ReceivingFee
                    Else
                        F.FiatSendingFee = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, F.SendingFee).GetAwaiter.GetResult())
                        F.FiatReceivingFee = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync("USDC", ActiveCustomer.fiatCode, F.ReceivingFee).GetAwaiter.GetResult())
                    End If

                    If allReceivingFee Then
                        F.FiatReceivingFee += F.FiatSendingFee
                        F.FiatSendingFee = 0
                    Else
                        If F.FiatSendingFee < 5 Then
                            F.FiatSendingFee = Math.Round(F.FiatSendingFee * 1.15 * 100) / 100
                        End If
                    End If
                Next
            End If

            output.fromFeesFiat = fees.FiatSendingFee
            output.fromFeesCoin = CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fees.FiatSendingFee).GetAwaiter.GetResult())
            output.toFees = fees.FiatReceivingFee
            output.feeType = fees.Type
            output.walletFromID = WalletFrom.ID
            If WalletTo IsNot Nothing Then output.walletToID = WalletTo.ID
            output.CoinFrom = New CryptoCoinView1 With {.coinCode = CoinFrom.CoinCode, .network = CoinFrom.Network, .decimals = CoinFrom.Decimals, .isNative = CoinFrom.IsNative}
            output.CoinTo = New CryptoCoinView1 With {.coinCode = CoinTo.CoinCode, .network = CoinTo.Network, .decimals = CoinTo.Decimals, .isNative = CoinFrom.IsNative}
            output.CoinCurrency = New CryptoCoinView1 With {.coinCode = CoinCurrency.CoinCode, .network = CoinCurrency.Network, .decimals = CoinCurrency.Decimals, .isNative = CoinFrom.IsNative}
            output.feeDetails = fees.FeeDetails

            Dim item = SessionBasket.AvailableFunds(ActiveCustomer.ID, WalletFrom.Address, WalletFrom.CoinCode)
            Dim balance As Decimal = item.availableCoin
            Dim usdcBalanceReserved As Decimal = 0
            Dim balanceReserved As Decimal = 0
            If req.transaction.prefill > 0 AndAlso (WalletFrom.CoinCode = "ETH" OrElse WalletFrom.CoinCode = "BTC") Then
                Dim networkFee As Decimal
                If WalletFrom.Provider = eNetworkProvider.Blockchain Then
                    If CoinFrom.isBtcBlockchain Then
                        If WalletFrom.IsBB Then
                            Dim pool = Task.Run(Async Function() Await ReservePoolMgr.ReservePoolAsync(ActiveCustomer.ReserveID, "BTC", "BTC")).GetAwaiter.GetResult()
                            Dim w = ReservePoolMgr.GetPoolConsolidationWallet(pool, "BTC", "BTC")
                            networkFee = Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(w.PrivateKey, Nothing, CoinFrom, item.availableCoin * CDec(Math.Pow(10, CoinFrom.Decimals)), "fastest")).GetAwaiter.GetResult  'got random address from explorer just for calculation
                        Else
                            networkFee = Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(WalletFrom.PrivateKey, Nothing, CoinFrom, item.availableCoin * CDec(Math.Pow(10, CoinFrom.Decimals)), "fastest")).GetAwaiter.GetResult  'got random address from explorer just for calculation
                        End If
                        networkFee = Task.Run(Async Function() Await CoinRates.GetAmountFromCoinAsync("btc", ActiveCustomer.fiatCode, networkFee / CDec(Math.Pow(10, CoinFrom.Decimals)))).GetAwaiter.GetResult
                    Else
                        networkFee = GasMgr.NetworkFeeV2(CoinFrom, eTransferSpeed.Immediate)
                    End If
                End If

                usdcBalanceReserved = networkFee * 1.2
                balanceReserved = CDec(Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinCurrency.CoinCode, "USDC", usdcBalanceReserved)).GetAwaiter.GetResult())
            End If
            If String.Compare(WalletFrom.CoinCode, CoinCurrency.CoinCode, True) = 0 Then
                Dim multiplier = CDec(Math.Pow(10, CoinCurrency.RoundingDigits))
                output.maxCoinCurrency = Math.Floor((balance - balanceReserved) * multiplier) / multiplier
                output.totalCoinCurrency = Math.Floor(balance * multiplier) / multiplier
            Else
                Dim usdAmount As Decimal
                If WalletFrom.CoinCode = "USDC" Then
                    usdAmount = balance
                Else
                    usdAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(WalletFrom.CoinCode, "USDC", balance).GetAwaiter.GetResult())
                End If
                output.maxCoinCurrency = Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinCurrency.CoinCode, "USDC", usdAmount).GetAwaiter.GetResult()), CoinCurrency.RoundingDigits)
                If WalletFrom.CoinCode = "USDC" Then
                    usdAmount = balance - balanceReserved
                Else
                    usdAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(WalletFrom.CoinCode, "USDC", balance - balanceReserved).GetAwaiter.GetResult())
                End If
                output.totalCoinCurrency = Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinCurrency.CoinCode, "USDC", usdAmount).GetAwaiter.GetResult()), CoinCurrency.RoundingDigits)
            End If

            If req.includeETA Then
                Dim client As New ExchangeService.TokensExchangeServiceClient
                Dim response As String = client.GetEstimatedFinishDate(usdcAmount, 1)
                Dim dt As DateTime
                If DateTime.TryParse(response, dt) Then
                    Dim span As New TimeSpan(dt.Ticks)
                    span = span.Subtract(New TimeSpan(Now.Ticks))

                    output.etaTicks = span.Ticks
                    If span.TotalDays >= 1 Then
                        output.etaText = Math.Floor(span.TotalDays) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "days") & " " & Math.Floor(span.TotalHours - Math.Floor(span.TotalDays) * 24) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "hr")
                    ElseIf span.TotalHours >= 1 Then
                        output.etaText = Math.Floor(span.TotalHours) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "hr") & Math.Floor(span.TotalMinutes - Math.Floor(span.TotalHours) * 60) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "min")
                    Else
                        output.etaText = Math.Floor(span.TotalMinutes) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "min")
                    End If
                Else
                    output.etaText = "NOT VALID"
                End If
            End If

            If allFees IsNot Nothing Then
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
                output.availableNetworks = networks
            End If

            'confirmations
            output.feeConfirmations = SessionBasket.CheckFeeFunds(ActiveCustomer, output.fromFeesFiat, req.transaction.fromAmount, req.transaction.fromAccountID, req.transaction.toAccountID)
            Dim confirmation As String = ""
            If req.transaction.toProfileID > 0 Then
                Dim CN As SqlConnection = SessionBasket.CN
                Dim DT As DataTable
                Using CN
                    DT = DB.ExecuteDT(CN, "spGetProfileSpent", New SqlParameter() {New SqlParameter("@profileID", req.transaction.toProfileID)})
                End Using

                If DT.Rows(0)("30Day") = 0 Then
                    Dim P = SessionBasket.Profiles.Select("id = " & req.transaction.toProfileID)(0)
                    confirmation = LabelMgr.GetText(LabelMgr.eType.Help, "sendConfirmation").Replace("XXX", FormatCurrency(req.transaction.fromAmount)) & " " & P("name").ToString
                ElseIf DT.Rows(0)("max") * 1.5 < req.transaction.fromAmount Then
                    Dim P = SessionBasket.Profiles.Select("id = " & req.transaction.toProfileID)(0)
                    confirmation = LabelMgr.GetText(LabelMgr.eType.Help, "sendConfirmation").Replace("XXX", FormatCurrency(req.transaction.fromAmount)) & " " & P("name").ToString
                End If
            ElseIf req.transaction.toAccountID > 0 Then
                Dim W = SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.FindAccount(req.transaction.toAccountID)
                If W IsNot Nothing Then
                    If W.PrivateKeyID = "" Then
                        confirmation = LabelMgr.GetText(LabelMgr.eType.Help, "sendConfirmationRO").Replace("XXX", FormatCurrency(req.transaction.fromAmount))
                    End If
                End If
            End If
            If confirmation <> "" Then
                output.paymentConfirmations = New List(Of String)
                output.paymentConfirmations.Add(confirmation)
            End If


            If req.transaction.fromAmount <= 0 Then
                output.fromAmountFiat = 0
                output.fromAmount = 0
                output.fromAmountFiatTotal = 0

                output.toAmountFiat = 0
                output.toAmount = 0
                output.toAmountFiatTotal = 0
            ElseIf req.transaction.direction = eTransferDirection.Sending Then
                output.fromAmountFiat = fiatAmount
                If CoinFrom.CoinCode = CoinCurrency.CoinCode Then
                    output.fromAmount = req.transaction.fromAmount
                Else
                    output.fromAmount = Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fiatAmount + fees.FiatSendingFee).GetAwaiter.GetResult()), CoinFrom.RoundingDigits)
                End If
                output.fromAmountFiatTotal = fiatAmount + fees.FiatSendingFee

                If fees.OutputAmount > 0 Then
                    'with exchange
                    fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, fees.OutputAmount).GetAwaiter.GetResult())
                    output.toAmountFiat = fiatAmount
                    output.toAmount = fees.OutputAmount
                    output.toAmountFiatTotal = fiatAmount
                Else 'without exchange
                    output.toAmountFiat = fiatAmount
                    output.toAmount = Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, fiatAmount - fees.FiatReceivingFee).GetAwaiter.GetResult()), CoinTo.RoundingDigits)
                    output.toAmountFiatTotal = fiatAmount - fees.FiatReceivingFee
                End If
            Else
                If fees.OutputAmount > 0 Then
                    'with exchange
                    fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fees.InputAmount).GetAwaiter.GetResult())
                    output.fromAmountFiat = fiatAmount
                    output.fromAmount = fees.InputAmount
                    output.fromAmountFiatTotal = fiatAmount

                    fiatAmount = CDec(GlobalStaffing.CoinRates.GetAmountFromCoinAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, fees.OutputAmount).GetAwaiter.GetResult())
                    output.toAmountFiat = fiatAmount
                    output.toAmount = fees.OutputAmount
                    output.toAmountFiatTotal = fiatAmount
                Else 'without exchange
                    output.fromAmountFiat = fiatAmount
                    output.fromAmount = Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinFrom.CoinCode, ActiveCustomer.fiatCode, fiatAmount + fees.FiatSendingFee).GetAwaiter.GetResult()), CoinFrom.RoundingDigits)
                    output.fromAmountFiatTotal = fiatAmount + fees.FiatSendingFee

                    output.toAmountFiat = fiatAmount
                    If CoinTo.CoinCode = CoinCurrency.CoinCode Then
                        output.toAmount = req.transaction.fromAmount
                    Else
                        output.toAmount = Math.Round(CDec(GlobalStaffing.CoinRates.GetAmountFromFiatAsync(CoinTo.CoinCode, ActiveCustomer.fiatCode, fiatAmount - fees.FiatReceivingFee).GetAwaiter.GetResult()), CoinTo.RoundingDigits)
                    End If
                    output.toAmountFiatTotal = fiatAmount - fees.FiatReceivingFee
                End If
            End If

            If req.transaction.exchangeProviderType = eExchangeProviderType.Defi Then
                output.lossAmountFiat = Math.Max(0, output.fromAmountFiat - output.toAmountFiat)
            End If

            If CoinFrom.isEthBlockchain AndAlso req.transaction.speed <> eTransferSpeed.Urgent AndAlso req.transaction.speed <> eTransferSpeed.Immediate AndAlso WalletFrom.IsBB = False Then
                If GasMgr.NetworkFeeV2(CoinFrom, eTransferSpeed.Fast) > ConfigurationManager.AppSettings.Item("EthGasMaxCost") Then
                    output.gasThreshold = ConfigurationManager.AppSettings.Item("EthGasMaxCost")
                End If
            End If

            output.exchangeProviderType = req.transaction.exchangeProviderType
            output.exchangeProviderAppID = req.transaction.exchangeProviderAppID
            If Profile IsNot Nothing AndAlso (Profile.Type = eDestinationProfileType.SpritzBill OrElse Profile.Type = eDestinationProfileType.SpritzBank) Then
                output.newFromAmount = fees.InputAmount
            End If

            output.estimateID = Guid.NewGuid.ToString
            output.destinationWalletAddress = fees.toAddress

            Dim cache As Soss.Client.NamedCache = Soss.Client.CacheFactory.GetCache(SessionBasket.CacheName)
            Dim key = $"estimate-{ActiveCustomer.ID}-{SessionBasket.CurrentVisitor.User.ID}"
            cache.Insert(key, output.estimateID, New CreatePolicy(10, True), True, False)

        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveQBOStatus(Request As HttpRequestMessage, req As SaveQBOStatusInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        For Each id As Integer In Split(req.IDs, ",")
            params.Clear()
            params.Add(New SqlParameter("@id", id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@approveBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@approveStatus", req.accountingStatus))
            params.Add(New SqlParameter("@approveDate", Now))
            If req.accountingStatus = InvoiceBase.eApproveStatus.Synced Then
                params.Add(New SqlParameter("@accountingSyncDate", "1/1/2020"))
                params.Add(New SqlParameter("@accountingID", "0"))
            End If

            Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveInvoice", params.ToArray)
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function
    Public Shared Function GetReciept(Request As HttpRequestMessage, req As GetRecieptInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim DS As DataSet = Invoice.LoadData(CN, SessionBasket.CurrentVisitor.ActiveCustomer.ID, req.invoiceID, InvoiceBase.eApproveStatus.None).GetAwaiter().GetResult()
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        If DS IsNot Nothing Then
            Dim inv As New Invoice
            If req.renderHTML Then
                res.Content = New StringContent(inv.RenderPDF(DS.Tables(0).Rows(0), Web.HttpContext.Current.Request.PhysicalApplicationPath, Invoice.eRender.HTML, req.groupItems))
            Else
                res.Content = New StringContent(inv.RenderPDF(DS.Tables(0).Rows(0), Web.HttpContext.Current.Request.PhysicalApplicationPath, Invoice.eRender.Base64, req.groupItems))
            End If
        Else
            res.Content = New StringContent("Recipt was not found.  ID: " & req.invoiceID)
        End If
        Return res
    End Function

    Public Shared Function SaveReciept(Request As HttpRequestMessage, inv As InvoiceV2, Type As Integer, TransacitonID As Integer) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        inv.Save(CN, Type, TransacitonID, SessionBasket.CurrentVisitor.ActiveCustomer.ID)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function TaskTransferStatus(Request As HttpRequestMessage, req As TaskTransferStatusInput) As HttpResponseMessage
        Dim output As New TaskTransferStatusResult
        output.errors = New List(Of DataItem)

        If req.taskID <= 0 Then
            output.errors.Add(New DataItem With {.ID = "critical", .Value = "ID is required"})
        End If

        If output.errors.Count = 0 Then
            Dim ec As New ExchangeService.TokensExchangeServiceClient()
            Dim status = ec.GetExchangeTaskStatus(req.taskID)

            Dim ID As String = ""
            If status.WithdrawalToBank IsNot Nothing Then
                ID = status.WithdrawalToBank.ExchangeWithdrawId
            Else
                Dim wi = status.Withdrawals?.FirstOrDefault(Function(x) x.Exchange = ExchangeService.Exchange.SendWyre)
                If wi IsNot Nothing Then
                    ID = wi.ExchangeWithdrawId
                Else
                    output.errors.Add(New DataItem With {.ID = "critical", .Value = "Withdraw Information not available at this time"})
                End If
            End If

            If output.errors.Count = 0 Then
                If String.IsNullOrEmpty(ID) Then
                    output.errors.Add(New DataItem With {.ID = "critical", .Value = "ID was not available"})
                End If

                If output.errors.Count = 0 Then
                    output.url = "https://dash.sendwyre.com/track/" & ID
                End If
            End If
        End If


        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function CheckExchangeWhitelistWallet(Request As HttpRequestMessage, req As CheckExchangeWhitelistWalletInput) As HttpResponseMessage
        Dim appR = SessionBasket.Apps.Select("id = " & req.appID).FirstOrDefault
        If appR Is Nothing Then
            Throw New Exception("Exchange App is not available")
        End If
        Dim app = New CustomerApp(appR, "")

        Dim walletResult = SessionBasket.GetExchangeWhitelistAddresses(app, req.coinCode)

        If req.walletAddress <> "" Then
            If walletResult.FirstOrDefault(Function(x) String.Compare(x.Value, req.walletAddress, True) = 0) Is Nothing Then
                Throw New Exception($"Wallet [{req.walletAddress }] was not whitelisted on {app.exchangeID.ToString}")
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function FindUnclaimedTransactionsForInvoice(Request As HttpRequestMessage, req As FindUnclaimedTransactionsForInvoiceInput) As HttpResponseMessage
        Dim pl = ParametersList.Create("InvoiceId", req.InvoiceId) _
            .Add("deviationPercent", 10)
        Dim txs = DB.ExecuteList(Of UnclaimedTransactionDto)(GetCN(), "spFindUnclaimedTransactionsForInvoice", pl)

        Dim tes = Biz.Services.ServiceFactory.GetTokensExchangeService()
        Try
            Dim foundTxs = tes.FindUnclaimedTransactions(New ExchangeService.FindTransactionsRequest With {.InvoiceId = If(SessionBasket.IsLocalAccess, "test", "") & req.InvoiceId})

            For Each ftx In foundTxs.Transactions
                txs.Add(New UnclaimedTransactionDto With
            {
                .amount = ftx.Amount,
                .amountFiat = ftx.AmountFiat,
                .coinCode = ftx.Asset,
                .network = ftx.Network,
                .txId = ftx.TxId,
                .matchPercent = 70
            })
            Next
        Catch ex As Exception When ex.Message.Contains("not found")
            Throw New gsException("No Transactions found")
        End Try

        txs = txs.OrderByDescending(Function(x) x.matchPercent).ToList()
        If txs.Count = 0 Then
            Throw New gsException("No Transactions found")
        End If
        Return Request.CreateResponse(txs)
    End Function

    Public Shared Function MapTransactionToInvoice(Request As HttpRequestMessage, req As MapTransactionToInvoiceInput) As HttpResponseMessage
        If req.transactionId <= 0 Then
            Dim tes = Biz.Services.ServiceFactory.GetTokensExchangeService()
            Try
                tes.MapTransactionToInvoice(New ExchangeService.MapTransactionToInvoiceRequest With {.InvoiceId = req.invoiceId, .TxId = req.txId})
            Catch ex As Exception
                If ex.Message.StartsWith("TES:") Then
                    Dim msg = ex.Message.Substring(5)
                    Throw New ApplicationException(msg)
                End If
            End Try
        Else
            Dim pl = ParametersList.Create("id", req.transactionId) _
                .Add("externalPrivateInvoiceID", req.invoiceId) _
                .Add("customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID) _
                .Add("createBy", DBNull.Value)
            Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(pl.ToArray, False)

            pl = ParametersList.Create("id", req.invoiceId) _
                .Add("customerID", 0) _
                .Add("settleDate", Now)
            DB.ExecuteNonQuery(GetCN, "spSaveInvoice", pl)
        End If
        Return Request.CreateResponse(Net.HttpStatusCode.OK)
    End Function

    Public Shared Function ConvertAmount(Request As HttpRequestMessage, req As ConvertAmountInput) As HttpResponseMessage


        Dim output = ConvertAmount(req.fromCoinCode, req.toCoinCode, req.fromAmount)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Friend Shared Function ConvertAmount(fromCoinCode As String, toCoinCode As String, fromAmount As Decimal) As ConvertAmountResult
        Dim amount As Decimal
        Dim amountFiat As Decimal

        If String.Compare(fromCoinCode, toCoinCode, True) <> 0 Then
            amount = Threading.Tasks.Task.Run(Async Function() Await CoinRates.ConvertAmountAsync(fromCoinCode, toCoinCode, fromAmount)).GetAwaiter.GetResult()
        Else
            amount = fromAmount
        End If

        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        If String.Compare(toCoinCode, ActiveCustomer.fiatCode, True) OrElse String.Compare(toCoinCode, ActiveCustomer.coinCode, True) Then
            amountFiat = amount
        Else
            amountFiat = Threading.Tasks.Task.Run(Async Function() Await CoinRates.ConvertAmountAsync(toCoinCode, SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode, amount)).GetAwaiter.GetResult()
        End If

        Return New ConvertAmountResult() With {.amountCoin = amount,
                                                    .amountFiat = amountFiat}
    End Function

    Public Shared Function SaveSchedule(Request As HttpRequestMessage, req As TransactionViewSchedule) As HttpResponseMessage
        Dim output = New SaveScheduleResult
        Dim errors = New List(Of DataItem)

        If req.status <> eStatus.Deleted AndAlso req.interval > eScheduleFrequency.None Then 'recurring
            If req.endDate > DateTime.MinValue Then
                If req.endDate > DateTime.MinValue AndAlso req.startDate > req.endDate Then
                    errors.Add(New DataItem With {.ID = "txtStopDate", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "stopGreaterStart")})
                ElseIf req.endDate > DateTime.MinValue AndAlso Today >= req.endDate Then
                    errors.Add(New DataItem With {.ID = "txtStopDate", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "stopGreaterToday")})
                End If
            End If
        ElseIf req.interval = 0 Then 'one-time
            If req.startDate <= Today Then
                errors.Add(New DataItem With {.ID = "txtStartDate", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "paymentDateFuture")})
            End If
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)

            If req.interval > eScheduleFrequency.None Then 'recurring
                params.Add(New SqlParameter("@id", req.id))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                If req.startDate > DateTime.MinValue Then params.Add(New SqlParameter("@startDate", req.startDate))
                If req.endDate > DateTime.MinValue Then params.Add(New SqlParameter("@endDate", req.endDate)) Else params.Add(New SqlParameter("@endDate", DBNull.Value))
                If req.status = eStatus.Deleted Then params.Add(New SqlParameter("@destinationProfileID", -1))
                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveSchedule", params.ToArray)
                req.id = DT.Rows(0).Item("id") 'refresh if new record

                SessionBasket.Schedules = Nothing
            ElseIf req.interval = 0 Then 'one-time
                params.Add(New SqlParameter("@id", req.transactionID))
                params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@createDate", req.startDate))
                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))

                Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)

                SessionBasket.Schedules = Nothing
            End If
        End If

        output.errors = errors
        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function CreateCredit(Request As HttpRequestMessage, req As CreateCreditInput) As HttpResponseMessage
        Dim output As New CreateCreditResult With {.errors = New List(Of DataItem)}

        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        If req.amount <= 0 Then
            output.errors.Add(New DataItem With {.ID = "amount", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "amountRequired")})
        End If
        If req.reason = "" Then
            output.errors.Add(New DataItem With {.ID = "reason", .Value = "Reason is required"})
        End If
        If req.toCustomerID = 0 Then
            output.errors.Add(New DataItem With {.ID = "toCustomer", .Value = "Customer is required"})
        End If

        If output.errors.Count = 0 Then
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "credit", 0, "Authentication Needed")
            output.authentication = auth
        End If



        If output.errors.Count = 0 AndAlso output.authentication.success Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            Dim DT As DataTable

            'Create mint WALLET for wattum
            If SessionBasket.Apps(ActiveCustomer.ID).Select("bankName = '" & req.coinCode & "' and network = 'BB' and isCredit=1").Count = 0 Then
                Dim bankId As String
                Dim secretKey As String
                Dim rows = SessionBasket.Apps(ActiveCustomer.ID).Select("network = 'BB' and isCredit=1")
                If rows.Count > 0 Then
                    bankId = rows(0)("bankID").ToString
                    secretKey = rows(0)("secretKeyID").ToString
                Else
                    Dim Coin = New CryptoCoin() With {.CoinCode = "ETH", .Network = "ETH"}
                    Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(Coin).GetAwaiter.GetResult
                    bankId = newWallet.Address
                    secretKey = newWallet.EncodedKey
                End If

                params.Clear()
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@groupID", DBNull.Value))
                params.Add(New SqlParameter("@name", "Credits " & req.coinCode))
                params.Add(New SqlParameter("@SecretKeyID", secretKey))
                params.Add(New SqlParameter("@BankID", bankId))
                params.Add(New SqlParameter("@BankName", req.coinCode))
                params.Add(New SqlParameter("@network", "BB"))
                params.Add(New SqlParameter("@ClearGas", eChoice.No))
                params.Add(New SqlParameter("@UseIntermediate", eChoice.No))
                params.Add(New SqlParameter("@locked", 1))
                params.Add(New SqlParameter("@lockedType", eAppLockType.CreditAccount))
                params.Add(New SqlParameter("@tag", "credit"))

                DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
                Dim appID = DT.Rows(0)("id")

                params.Clear()
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@typeID", eAccountType.StorageWallet))
                params.Add(New SqlParameter("@name", "Credits"))
                params.Add(New SqlParameter("@appID", appID))
                params.Add(New SqlParameter("@favorite ", 1))
                DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

                SessionBasket.Apps(ActiveCustomer.ID) = Nothing
            End If

            'Create credit wALLET for client
            If SessionBasket.Apps(req.toCustomerID).Select("bankName = '" & req.coinCode & "' and network = 'BB' and isCredit=1").Count = 0 Then
                Dim bankId As String
                Dim secretKey As String
                Dim rows = SessionBasket.Apps(req.toCustomerID).Select("network = 'BB' and isCredit=1")
                If rows.Count > 0 Then
                    bankId = rows(0)("bankID").ToString
                    secretKey = rows(0)("secretKeyID").ToString
                Else
                    Dim Coin = New CryptoCoin() With {.CoinCode = "ETH", .Network = "ETH"}
                    Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(Coin).GetAwaiter.GetResult
                    bankId = newWallet.Address
                    secretKey = newWallet.EncodedKey
                End If

                params.Clear()
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", req.toCustomerID))
                params.Add(New SqlParameter("@groupID", DBNull.Value))
                params.Add(New SqlParameter("@name", "Credits " & req.coinCode))
                params.Add(New SqlParameter("@SecretKeyID", secretKey))
                params.Add(New SqlParameter("@BankID", bankId))
                params.Add(New SqlParameter("@BankName", req.coinCode))
                params.Add(New SqlParameter("@network", "BB"))
                params.Add(New SqlParameter("@ClearGas", eChoice.No))
                params.Add(New SqlParameter("@UseIntermediate", eChoice.No))
                params.Add(New SqlParameter("@locked", 1))
                params.Add(New SqlParameter("@lockedType", eAppLockType.CreditAccount))
                params.Add(New SqlParameter("@tag", "credit"))

                DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
                Dim appID = DT.Rows(0)("id")

                params.Clear()
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", req.toCustomerID))
                params.Add(New SqlParameter("@typeID", eAccountType.StorageWallet))
                params.Add(New SqlParameter("@name", "Credits"))
                params.Add(New SqlParameter("@appID", appID))
                params.Add(New SqlParameter("@favorite", 1))
                DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

                SessionBasket.Apps(req.toCustomerID) = Nothing
            End If


            params.Clear()
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@reason", req.reason))
            params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            params.Add(New SqlParameter("@coinCode", req.coinCode))
            params.Add(New SqlParameter("@amount", req.amount))
            params.Add(New SqlParameter("@toCustomerId", req.toCustomerID))

            DT = DB.ExecuteDT(CN, "spSaveBbCredit", params.ToArray)
            output.id = DT.Rows(0).Item("id") 'refresh if new record
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetCustomersForCredit(Request As HttpRequestMessage) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetBbCreditCustomers", params.ToArray)

        Dim output As List(Of AccountNFTAssetTag) = DT.Select.Select(Function(x) New AccountNFTAssetTag() With {.id = x("id"), .tag = x("user").ToString, .tag2 = x("customer")}).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function ProcessTransactionApproval(Request As HttpRequestMessage, req As ProcessTransactionApprovalInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT = DB.ExecuteDT(CN, "spProcessConfirmingTransaction", New SqlParameter() {New SqlParameter("@userID", SessionBasket.CurrentVisitor.User.ID), New SqlParameter("@transationID", req.transactionID), New SqlParameter("@confirmed", req.approved), New SqlParameter("@id", req.approveID)})
        Dim row As DataRow = DT.Rows(0)

        If Common.ConvertInteger(row("transationID")) > 0 Then
            SessionBasket.ServiceTransactionRefresh(req.transactionID) = True
        Else
            SessionBasket.Apps(row("customerID")) = Nothing
            SessionBasket.TransferRules(row("customerID")) = Nothing
        End If

        SessionBasket.GetTransactionApprovals(SessionBasket.CurrentVisitor.User.ID) = Nothing

        If req.transactionID > 0 Then
            SessionBasket.GetTransactionForSign(Common.ConvertInteger(row("customerID"))) = Nothing  'use customerID in case current session is logged in into different customer
            If Common.ConvertInteger(row("customerID")) <> SessionBasket.CurrentVisitor.ActiveCustomer.ID Then
                SessionBasket.GetTransactionForSign(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing
            End If
            SessionBasket.IsNewTransactionWaiting = True
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        Return res
    End Function

    Public Shared Function ProcessTransactionSignature(Request As HttpRequestMessage, req As ProcessTransactionSignatureInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT = DB.ExecuteDT(CN, "spSaveMpcSignTransactionStatus", New SqlParameter() {New SqlParameter("@transactionID", req.transactionID), New SqlParameter("@status", If(req.approved, 1, 0))})
        SessionBasket.ServiceTransactionRefresh(req.transactionID) = True
        SessionBasket.GetTransactionApprovals(SessionBasket.CurrentVisitor.User.ID) = Nothing
        SessionBasket.GetTransactionForSign(DT.Rows(0)("customerID")) = Nothing
        SessionBasket.IsNewTransactionWaiting = True
        If Common.ConvertInteger(DT.Rows(0)("customerID")) <> SessionBasket.CurrentVisitor.ActiveCustomer.ID Then
            SessionBasket.GetTransactionForSign(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing
        End If
        If req.approved = False Then
            Dim mrs = Biz.Services.ServiceFactory.GetMpcRequestsService()
            mrs.RemoveTxSigningRequest(req.transactionID)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        Return res
    End Function

    Public Shared Function ProcessTransactionRecovery(Request As HttpRequestMessage, req As ProcessTransactionRecoveryInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", req.details.id))
        params.Add(New SqlParameter("@appID", req.details.appID))
        params.Add(New SqlParameter("@transactionID", req.transactionID))

        If req.details.admin1CompleteDate > #1/1/2000# Then params.Add(New SqlParameter("@admin1CompleteDate", req.details.admin1CompleteDate))
        If req.details.admin2CompleteDate > #1/1/2000# Then
            params.Add(New SqlParameter("@admin2CompleteDate", req.details.admin2CompleteDate))
            params.Add(New SqlParameter("@admin1result", ""))
        ElseIf req.details.data <> "" Then
            params.Add(New SqlParameter("@admin1result", req.details.data))
        End If

        Dim DT = DB.ExecuteDT(CN, "spSaveTransactionsRecovery", params.ToArray)

        SessionBasket.GetTransactionApprovals(SessionBasket.CurrentVisitor.User.ID) = Nothing
        If req.details.admin1CompleteDate > #1/1/2000# AndAlso req.details.admin1userID = SessionBasket.CurrentVisitor.User.ID Then
            SessionBasket.GetTransactionApprovals(req.details.admin2userID) = Nothing
        End If

        If req.details.admin2CompleteDate > #1/1/2000# Then
            SessionBasket.ServiceTransactionRefresh(req.transactionID) = True
            SessionBasket.GetTransactionForSign(Common.ConvertInteger(DT.Rows(0)("customerID"))) = Nothing  'use customerID in case current session is logged in into different customer
            If Common.ConvertInteger(DT.Rows(0)("customerID")) <> SessionBasket.CurrentVisitor.ActiveCustomer.ID Then
                SessionBasket.GetTransactionForSign(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing
            End If
            SessionBasket.IsNewTransactionWaiting = True
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Dim js As New Script.Serialization.JavaScriptSerializer()
        Return res
    End Function


    '----------------------------

#Region "Private"
    Private Shared Function GetCN() As SqlConnection
        Return Biz.DbConnectionFactory.CreateConnection()
    End Function

    Private Shared Function GetTransactionRecent(Request As HttpRequestMessage, req As GetTransactionsInput, ActiveCustomer As Customer) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New GetTransactionsRecentResult

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        params.Add(New SqlParameter("@fromDt", Today.AddMonths(-1)))
        params.Add(New SqlParameter("@type", -1))
        params.Add(New SqlParameter("@recCount", 30))
        params.Add(New SqlParameter("@recentOnly", 1))

        Dim DS = GlobalStaffing.DB.ExecuteDS(CN, "spGetTransactions", params.ToArray)

        output.transactions = DS.Tables(0).Select("", "sortOrder desc").Where(Function(r)
                                                                                  If r("Type") = 9 AndAlso Val(r("fromAmountFiat").ToString) = 0 Then
                                                                                      'floating wallet archive transaction
                                                                                      Return False
                                                                                  ElseIf r("Type") = 8 AndAlso r("txID").ToString = "N/A" Then
                                                                                      'fake refunds
                                                                                      Return False
                                                                                  ElseIf Common.ConvertBoolean(r("notVisible")) Then
                                                                                      'hidden internal transactions
                                                                                      Return False
                                                                                  Else
                                                                                      Return True
                                                                                  End If
                                                                              End Function).Select(Function(r)
                                                                                                       Dim out = New TransactionViewBase(r)
                                                                                                       out.customerID = req.customerID   'will be blank if searched by transaction ID only
                                                                                                       Return out
                                                                                                   End Function).Where(Function(x)
                                                                                                                           If x.fromAccountName = "" AndAlso x.toAccountName = "" Then
                                                                                                                               Return False
                                                                                                                           Else
                                                                                                                               Return True
                                                                                                                           End If
                                                                                                                       End Function).ToList

        If output.transactions.Any(Function(x)
                                       Select Case x.confirmStatus
                                           Case eTransactionStatus.bbBurn, eTransactionStatus.Pending, eTransactionStatus.ProcessingInt, eTransactionStatus.Step6, eTransactionStatus.Step7
                                               Return True
                                           Case Else
                                               Return False
                                       End Select
                                   End Function) Then
            output.nextUpdate = 10
        ElseIf output.transactions.Any(Function(x) x.completting) Then
            output.nextUpdate = 20
        Else
            output.nextUpdate = 30
        End If

        Dim lastOutgoing = output.transactions.Where(Function(x) x.outgoing = True AndAlso (x.confirmStatus = eTransactionStatus.Complete OrElse x.confirmStatus = eTransactionStatus.Cancelled)).FirstOrDefault
        Dim lastIncoming = output.transactions.Where(Function(x) x.outgoing = False AndAlso (x.confirmStatus = eTransactionStatus.Complete OrElse x.confirmStatus = eTransactionStatus.Cancelled)).FirstOrDefault

        If lastOutgoing IsNot Nothing Then
            output.lastOutgoingDate = lastOutgoing.confirmDate
            output.lastOutgoingAccointID = lastOutgoing.fromAccountID
        End If
        If lastIncoming IsNot Nothing Then
            output.lastIncomingDate = lastIncoming.confirmDate
            output.lastIncomingAccountID = lastIncoming.toAccountID
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Private Shared Function GetTransactionBlockchain(Request As HttpRequestMessage, req As GetTransactionsInput, ActiveCustomer As Customer) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As New GetTransactionsResult

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        params.Add(New SqlParameter("@webCall", 1))

        If req.recentOnly Then
            params.Add(New SqlParameter("@fromDt", Today.AddMonths(-1)))
            params.Add(New SqlParameter("@type", -1))
            params.Add(New SqlParameter("@recentOnly", 1))

        ElseIf req.walletAddress <> "" OrElse req.id > 0 Then
            params.Add(New SqlParameter("@type", -1))
            If req.type > GetTransactionsInput.eSearchType.None Then
                Dim types As String = ""
                Select Case req.type
                    Case GetTransactionsInput.eSearchType.Incoming : types = eTransactionType.Incoming
                    Case GetTransactionsInput.eSearchType.Refund : types = eTransactionType.Refund
                    Case GetTransactionsInput.eSearchType.System : types = String.Join(",", New Integer() {eTransactionType.ServiceTax, eTransactionType.ExchangeFee, eTransactionType.ServiceFee, eTransactionType.ServiceReplenish})
                    Case GetTransactionsInput.eSearchType.Transfer : types = eTransactionType.Transfer
                    Case GetTransactionsInput.eSearchType.Vendor : types = String.Join(",", New Integer() {eTransactionType.Vendor, eTransactionType.VendorAutoPay})
                End Select
                params.Add(New SqlParameter("@searchTypes", types))
            End If
            If req.walletAddress <> "" AndAlso req.walletAddress.ToString.ToLower <> "all" Then
                params.Add(New SqlParameter("@walletAddress", req.walletAddress))
                If req.coinCode <> "" Then params.Add(New SqlParameter("@coinCode", req.coinCode))
            End If
            If req.multiCoin Then params.Add(New SqlParameter("@multiCoin", 1))
            If req.fromDate > DateTime.MinValue Then params.Add(New SqlParameter("@fromDt", req.fromDate))
            If req.toDate > DateTime.MinValue Then params.Add(New SqlParameter("@toDt", req.toDate))
            If req.profileID > 0 Then params.Add(New SqlParameter("@profileID", req.profileID))
            If req.invoice <> "" Then params.Add(New SqlParameter("@invoice", req.invoice))
            If req.id > 0 Then params.Add(New SqlParameter("@id", req.id))
            If req.minFiatAmount > 0 Then params.Add(New SqlParameter("@minFiatAmount", req.minFiatAmount))
            If req.maxFiatAmount > 0 Then params.Add(New SqlParameter("@maxFiatAmount", req.maxFiatAmount))
            If req.status > 0 Then
                Dim status As String = ""
                Select Case req.status
                    Case GetTransactionsInput.eSearchStatus.Cancellled : status = eTransactionStatus.Cancelled
                    Case GetTransactionsInput.eSearchStatus.Complete : status = eTransactionStatus.Complete
                    Case GetTransactionsInput.eSearchStatus.InQueue : status = eTransactionStatus.Pending
                    Case GetTransactionsInput.eSearchStatus.Processing : status = String.Join(",", New Integer() {eTransactionStatus.bbBurn, eTransactionStatus.Processing, eTransactionStatus.ProcessingInt, eTransactionStatus.SentToDestination, eTransactionStatus.Step6, eTransactionStatus.Step7})
                    Case GetTransactionsInput.eSearchStatus.Waiting : status = String.Join(",", New Integer() {eTransactionStatus.AdminConfirmation, eTransactionStatus.mpcSign})
                End Select
                params.Add(New SqlParameter("@status", status))
            End If
            If req.recipientID > 0 Then
                params.Add(New SqlParameter("@profileIDs", String.Join(",", SessionBasket.Profiles.Select($"addressID={req.recipientID}").Select(Function(x) x("id").ToString).ToArray)))
            End If
        End If

        Dim DS = GlobalStaffing.DB.ExecuteDS(CN, "spGetTransactions", params.ToArray)
        DS.Tables(0).TableName = "Transaction"
        DS.Tables(2).TableName = "Approval"
        'Try
        '    DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
        'Catch ex As Exception
        '    Throw New Exception("Error executing " & DB.ConvertToString("spGetTransactions", params.ToArray), ex)
        'End Try


        Dim reqAcc As Account = Nothing
        If req.accountID > 0 Then
            reqAcc = ActiveCustomer.Accounts.FindAccount(req.accountID)
        Else
            If String.IsNullOrEmpty(req.walletAddress) Then req.walletAddress = ""
            If String.IsNullOrEmpty(req.coinCode) Then req.coinCode = ""

            reqAcc = ActiveCustomer.Accounts.FindAccount(req.walletAddress, req.coinCode) ' .FirstOrDefault(Function(x) String.Equals(x.Address, req.walletAddress, StringComparison.CurrentCultureIgnoreCase) AndAlso x.multiCoin = False)
        End If

        output.transactions = DS.Tables(0).Select("", "sortOrder desc").Where(Function(r)
                                                                                  If r("Type") = 9 AndAlso Val(r("fromAmountFiat").ToString) = 0 Then
                                                                                      'floating wallet archive transaction
                                                                                      Return False
                                                                                      'ElseIf r("Type") = 8 AndAlso r("txID").ToString = "N/A" Then
                                                                                      '    'fake refunds
                                                                                      '    Return False
                                                                                  ElseIf Common.ConvertBoolean(r("notVisible")) Then
                                                                                      'hidden internal transactions
                                                                                      Return False
                                                                                  Else
                                                                                      Return True
                                                                                  End If
                                                                              End Function).Select(Function(r)
                                                                                                       Dim out = New TransactionView1(ActiveCustomer, r, reqAcc)
                                                                                                       out.customerID = req.customerID   'will be blank if searched by transaction ID only
                                                                                                       Return out
                                                                                                   End Function).Where(Function(x)
                                                                                                                           If req.recentOnly AndAlso x.Account Is Nothing Then
                                                                                                                               Return False
                                                                                                                           Else
                                                                                                                               Return True
                                                                                                                           End If
                                                                                                                       End Function).ToList

        If output.transactions.Count > 0 Then
            output.startBalance = output.transactions.Last.runningBalance
            output.endBalance = output.transactions.First.runningBalance
            Dim wallets As New HashSet(Of String)
            For Each w In Split(req.walletAddress, ",")
                wallets.Add(w.ToLower)
            Next

            output.debits = output.transactions.Where(Function(x) wallets.Contains(x.fromAddress.ToLower)).Sum(Function(x) x.fromAmountFiat)
            output.credits = output.transactions.Where(Function(x) wallets.Contains(x.toAddress.ToLower)).Sum(Function(x) x.toAmountFiat)
        End If

        If req.includePendingRefund Then
            Try
                output.pendingRefund = SessionBasket.PendingRefunds.FirstOrDefault(Function(x) x.Key = ActiveCustomer.RefundWallet).Value
            Catch
            End Try
        End If


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Private Shared Function GetTransactionDebitCard(Request As HttpRequestMessage, req As GetTransactionsInput, ActiveCustomer As Customer, account As Account) As HttpResponseMessage
        Dim output As New List(Of TransactionViewBank)

        Dim fromDate As DateTime
        Dim toDate As DateTime
        If DateTime.TryParse(req.fromDate, fromDate) = False Then
            fromDate = Today.AddMonths(-1)
        End If
        If DateTime.TryParse(req.toDate, toDate) = False Then
            toDate = Today
        End If

        Dim app As CustomerApp = SessionBasket.Apps(ActiveCustomer.ID).Select("id = " & account.AppID).Select(Function(x) New CustomerApp(x, SessionBasket.GetProxy(ActiveCustomer.ID, Val(x("proxyID").ToString), True)))(0)
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim resp As ExchangeService.GetTransactionHistoryResponse = ec.GetBitPayCardTransactionHistory(New ExchangeService.GetBitPayCardTransactionHistoryRequest _
                                                                With {.Id = app.cardExternalID,
                                                                        .RawData = app.apiKey,
                                                                        .StartDate = fromDate,
                                                                        .EndDate = toDate})

        Dim ignoreList As New List(Of ExchangeService.TransactionInfo1)

        For Each x As ExchangeService.TransactionInfo1 In resp.Data.TransactionList
            If ignoreList.Contains(x) Then
                Continue For
            ElseIf x.Type = "SE" Then
                'ignore authorization void
                ignoreList.AddRange(resp.Data.TransactionList.Where(Function(z) z.Type = "BO" AndAlso x.Time = z.Time AndAlso x.Amount * -1 = z.Amount))
                'ignore authoriaztion
                ignoreList.AddRange(resp.Data.TransactionList.Where(Function(z) z.Type = "AU" AndAlso x.Timestamp = z.Timestamp AndAlso x.Amount = z.Amount AndAlso x.Merchant.Name = z.Merchant.Name))
            End If

            Dim dt As DateTime
            If x.Timestamp < #1/1/2000# Then
                If DateTime.TryParse(x.Time, dt) Then
                    dt = dt.AddHours(3)
                End If
            Else
                dt = x.Timestamp.AddHours(3)
            End If

            Dim type As String = If(Val(x.Amount) < 0, LabelMgr.GetText(LabelMgr.eType.Label, "Debit"), LabelMgr.GetText(LabelMgr.eType.Label, "Credit"))
            Dim amount As String = Math.Abs(Val(x.Amount))
            Dim status As String = x.Status
            Dim desciption As String = x.Description(0)
            If x.Type = "DA" Then
                desciption = "Decline"
            ElseIf x.Type = "SE" Then
                desciption = "Settlement"
            End If

            output.Add(New TransactionViewBank With {.amount = amount,
                            .desciption = desciption,
                            .dt = dt,
                            .merchantName = x.Merchant.Name,
                            .merchantLocation = x.Merchant.City & " " & x.Merchant.State,
                            .status = status,
                            .type = type
                       })
        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Private Shared Function GetTransactionBank(Request As HttpRequestMessage, req As GetTransactionsInput, account As Account) As HttpResponseMessage
        Dim output As New List(Of TransactionViewBank)

        Dim fromDate As DateTime
        Dim toDate As DateTime
        If DateTime.TryParse(req.fromDate, fromDate) = False Then
            fromDate = Today.AddMonths(-1)
        End If
        If DateTime.TryParse(req.toDate, toDate) = False Then
            toDate = Today
        End If

        Dim app As CustomerApp = SessionBasket.Apps.Select("id = " & account.AppID).Select(Function(x) New CustomerApp(x, ""))(0)
        Dim Plaid As PlaidToken = SessionBasket.Plaids.Tables(0).Select("id = " & app.plaidID).Select(Function(x) New PlaidToken(x, Nothing))(0)

        Try
            Dim client As New PlaidApiClient.ApiClient(GlobalStaffing.PlaidTokenController.PlaidEnv, GlobalStaffing.PlaidTokenController.client_id, GlobalStaffing.PlaidTokenController.Secret, GlobalStaffing.PlaidTokenController.PLAID_PUBLIC_KEY)
            Dim resp As PlaidApiClient.Models.ListTransactionsResponse = client.ListTransactions(Plaid.accessToken, fromDate, toDate)

            For Each x As PlaidApiClient.Models.Transaction In resp.Transactions
                Dim dt As DateTime = x.Date
                Dim type As String = If(Val(x.Amount) > 0, "Debit", "Credit")
                Dim amount As String = Math.Abs(Val(x.Amount))

                output.Add(New TransactionViewBank With {.amount = amount,
                            .dt = dt,
                            .merchantName = x.Name,
                            .merchantLocation = Join(x.Category.ToArray, " / "),
                            .type = type
                       })
            Next
        Catch ex As Exception
            If ex.ToString.Contains("PRODUCT_NOT_READY") Then
                Throw New Exception("Connection With your bank being prepared.  Please Try again In few min")
            Else
                Throw
            End If
        End Try


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Private Shared Function GetTransactionQBO(Request As HttpRequestMessage, req As GetTransactionsInput, ActiveCustomer As Customer) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As List(Of TransactionViewQBO)


        Dim params As New List(Of SqlParameter)

        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        params.Add(New SqlParameter("@approveStatus", req.qboSyncStatus))

        Dim DS As DataSet = InvoiceBase.LoadData(CN, ActiveCustomer.ID, 0, req.qboSyncStatus).GetAwaiter.GetResult

        Dim vendors As New Dictionary(Of Integer, List(Of DataItem))
        Dim categories As New Dictionary(Of Integer, List(Of DataItem))

        output = DS.Tables("Order").Select("", "id desc").Select(Function(R)
                                                                     Dim rows As DataRow() = R.GetChildRows("Items")
                                                                     Dim addressR As DataRow = R.GetParentRow("Addresses")
                                                                     Dim description As String = Join(rows.Select(Function(x) x("description").ToString).ToArray, ", ")

                                                                     Dim vendor As String
                                                                     Dim category As String

                                                                     Try
                                                                         Dim qbVendor As List(Of DataItem) = Nothing
                                                                         If vendors.ContainsKey(addressR("type")) = False Then
                                                                             qbVendor = SessionBasket.QBvendors(addressR("type"))
                                                                             vendors.Add(addressR("type"), qbVendor)
                                                                         Else
                                                                             qbVendor = vendors(addressR("type"))
                                                                         End If
                                                                         vendor = qbVendor.FirstOrDefault(Function(x) x.ID = addressR("accountingVendor"))?.Value
                                                                         If vendor Is Nothing Then vendor = "missing"
                                                                     Catch ex As Exception
                                                                         vendor = "missing"
                                                                         If vendors.ContainsKey(addressR("type")) = False Then
                                                                             vendors.Add(addressR("type"), Nothing)
                                                                         End If
                                                                     End Try
                                                                     Try
                                                                         Dim qbCategory As List(Of DataItem) = Nothing
                                                                         If categories.ContainsKey(addressR("type")) = False Then
                                                                             qbCategory = SessionBasket.QBcategories(addressR("type"))
                                                                             categories.Add(addressR("type"), qbCategory)
                                                                         Else
                                                                             qbCategory = categories(addressR("type"))
                                                                         End If
                                                                         category = qbCategory.FirstOrDefault(Function(x) x.ID = addressR("accountingCategory"))?.Value
                                                                         If category Is Nothing Then category = "missing"
                                                                     Catch ex As Exception
                                                                         category = "missing"
                                                                         If categories.ContainsKey(addressR("type")) = False Then
                                                                             categories.Add(addressR("type"), Nothing)
                                                                         End If
                                                                     End Try

                                                                     Dim total As Decimal = R.GetChildRows("Items").Sum(Function(x) CDec(x("amount")))
                                                                     total += R("Tax") + R("Shipping") - R("Discount")
                                                                     total += Math.Floor((R("ExchangeFee") / 100D * total) * 100D) / 100D + R("NetworkFee")

                                                                     Return New TransactionViewQBO With {
                                                                        .amount = total,
                                                                        .category = category,
                                                                        .description = description,
                                                                        .dt = CDate(R("invoiceDate")),
                                                                        .id = R("id"),
                                                                        .recipient = addressR("name"),
                                                                        .recipientID = addressR("id"),
                                                                        .synced = Common.ConvertDate(R("accountingSyncDate")),
                                                                        .type = CType(R("transactionType"), eTransactionType).ToString,
                                                                        .vendor = vendor
                                                                     }
                                                                 End Function).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Private Shared Function GetTransactionSchedule(Request As HttpRequestMessage, req As GetTransactionsInput, ActiveCustomer As Customer) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim output As List(Of TransactionViewSchedule)


        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        If req.fromDate > DateTime.MinValue Then params.Add(New SqlParameter("@fromDt", req.fromDate))
        If req.toDate > DateTime.MinValue Then params.Add(New SqlParameter("@toDt", req.toDate))
        If req.profileID > 0 Then params.Add(New SqlParameter("@profileID", req.profileID))

        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetSchedules", params.ToArray)

        output = DT.Select.Select(Function(x) New TransactionViewSchedule(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Private Shared Function GetTransactionCredits(Request As HttpRequestMessage, req As GetTransactionsInput, ActiveCustomer As Customer, account As Account) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim output As List(Of TransactionViewCredit)

        Dim params As New List(Of SqlParameter)

        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))

        Dim DT = DB.ExecuteDT(CN, "spGetBbCredit", params.ToArray)

        output = DT.Select.Select(Function(x) New TransactionViewCredit(x)).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Friend Shared Function GetProfile(CustomerID As Integer, Name As String, coinCode As String, network As String, company As String, address1 As String, address2 As String, city As String, state As String, zip As String, country As String) As DestinationProfile
        Dim DT As DataTable = SessionBasket.ProfilesForCustomerAsync(CustomerID).GetAwaiter.GetResult.Tables(0)
        Dim rows As DataRow() = DT.Select("name = '" & Name & "'")

        If rows.Count > 0 Then
            Return New DestinationProfile(rows(0))
        Else
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim privateAddressID As Integer = 0
            Dim params As List(Of SqlParameter)

            rows = SessionBasket.Addresses(CustomerID).Select("type=1 and name = '" & Name & "'")
            If rows.Count > 0 Then
                privateAddressID = rows(0)("id")
            Else
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", CustomerID))
                params.Add(New SqlParameter("@company", company))
                params.Add(New SqlParameter("@address1", address1))
                params.Add(New SqlParameter("@address2", address2))
                params.Add(New SqlParameter("@city", city))
                params.Add(New SqlParameter("@state", state))
                params.Add(New SqlParameter("@zip", zip))
                params.Add(New SqlParameter("@country", country))
                params.Add(New SqlParameter("@name", Name))
                params.Add(New SqlParameter("@emailAddress", ""))
                params.Add(New SqlParameter("@phone", ""))
                params.Add(New SqlParameter("@type", 1))
                params.Add(New SqlParameter("@accountingVendor", ""))
                params.Add(New SqlParameter("@accountingCategory", ""))
                params.Add(New SqlParameter("@createBy", DBNull.Value))

                DT = DB.ExecuteDT(CN, "spSaveAddress", params.ToArray)
                privateAddressID = DT.Rows(0).Item("id")

                SessionBasket.Addresses(CustomerID) = Nothing
            End If

            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", CustomerID))
            params.Add(New SqlParameter("@createBy", DBNull.Value))
            params.Add(New SqlParameter("@name", Name))
            params.Add(New SqlParameter("@description", ""))
            params.Add(New SqlParameter("@AddressID", privateAddressID))
            params.Add(New SqlParameter("@Type", eDestinationProfileType.Wallet))
            params.Add(New SqlParameter("@destinationWallet", ""))
            params.Add(New SqlParameter("@toCoinCode", coinCode))
            params.Add(New SqlParameter("@preferredNetwork", network))
            params.Add(New SqlParameter("@AnonymousType", 0))
            params.Add(New SqlParameter("@versionStamp", DBNull.Value))

            DT = DB.ExecuteDT(CN, "spSaveProfile", params.ToArray)
            Dim ID As Integer = DT.Rows(0).Item("id")

            SessionBasket.ResetProfilesForCustomer(CustomerID)
            rows = SessionBasket.ProfilesForCustomerAsync(CustomerID).GetAwaiter.GetResult.Tables(0).Select("id=" & ID)
            Return New DestinationProfile(rows(0))
        End If
    End Function

#End Region


End Class
