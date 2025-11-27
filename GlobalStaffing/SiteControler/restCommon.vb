Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Web.Script.Serialization
Imports Soss.Client
Imports Twilio
Imports Twilio.Rest.Api.V2010.Account
Imports Twilio.Rest.Lookups.V1

Public Class restCommon
    Public Shared Function getToken(Request As HttpRequestMessage) As HttpResponseMessage
        Dim tokenPlain As String = Now.AddMinutes(SessionBasket.tokenCacheMinutes) & "~" & SessionBasket.CurrentSessionID

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Common.Encrypt(tokenPlain), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function refreshToken(Request As HttpRequestMessage) As HttpResponseMessage
        Dim sessId As String = Web.HttpContext.Current.Request.Headers("sid")
        If String.IsNullOrEmpty(sessId) Then
            Throw New gsException("Bad Header")
        Else
            Try
                Dim parts As String() = Split(Common.Decrypt(sessId), "~")
                sessId = parts(1)
                'Dim dt As DateTime = CDate(parts(0))
                'If dt.AddMinutes(SessionBasket.tokenCacheMinutes * 2) < Now Then
                '    Throw New gsException("Token Expired")
                'End If
            Catch ex As Exception
                Throw New gsException("Bad Header")
            End Try
        End If

        Dim tokenPlain As String = Now.AddMinutes(SessionBasket.tokenCacheMinutes) & "~" & sessId

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Common.Encrypt(tokenPlain), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function Countries(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output = SessionBasket.Countries.Tables(0).Select("", "countryName").Select(Function(x) New Country() With {
                                                                                                    .code = x("countryCode").ToString,
                                                                                                    .name = x("countryName").ToString,
                                                                                                    .front = x("frontSymbol").ToString,
                                                                                                    .back = x("backSymbol").ToString,
                                                                                                    .mask = x("phoneMask").ToString,
                                                                                                    .phoneCode = x("countryPhoneCode").ToString}).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function StatesByCountry(Request As HttpRequestMessage, req As StatesByCountryInput) As HttpResponseMessage
        'Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim rows = SessionBasket.Countries.Tables(0).Select("countryCode='" & req.code & "'")
        Dim output As New StatesByCountryResult
        If rows.Count > 0 Then
            Dim R As DataRow = rows(0)

            Dim list As List(Of LookupItem) = R.GetChildRows("States").Select(Function(x)
                                                                                  Return New LookupItem() With {.ID = x("abbr").ToString,'.Replace("XX", "") nate doesn't want blanks
                                                                                                            .Value = If(x("state").ToString = "", x("abbr").ToString, x("state").ToString)}
                                                                              End Function).ToList

            output.states = list
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SetHandshakeValue(Request As HttpRequestMessage, req As HandshakeValue) As HttpResponseMessage
        Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
        cache.Insert("handshake" & req.id, req.value, New CreatePolicy(1, True), True, False)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function
    Public Shared Function GetHandshakeValue(Request As HttpRequestMessage, req As HandshakeValue) As HttpResponseMessage
        Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
        Dim output = CType(cache.Retrieve("handshake" & req.id, False), Int64)

        req.value = output
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(req), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function AvailableNetworks(Request As HttpRequestMessage, req As AvailableNetworksInput) As HttpResponseMessage

        Dim output = SessionBasket.AvailableNetworks(req.coinCode).Select(Function(x) New Network With {.network = x.ID,
                                                                                                        .title = x.Value,
                                                                                                        .regex = x.Value2,
                                                                                                        .isDefault = x.Value3}).ToList
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function Themes(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output =
            SessionBasket.GetAllThemes().
               Where(Function(x) x.masterCustomerID = SessionBasket.CurrentVisitor.ActiveCustomer.ID).
               Select(Function(x) New LookupItem With {.ID = x.ID, .Value = x.Name}).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getBankAccount(Request As HttpRequestMessage, req As getBankAccountInput) As HttpResponseMessage
        Dim proxy As String = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, req.proxyID, True)

        Dim output = restCommon.GetBankAccountsString(req.exchangeID, req.apiK, req.secretK, proxy, req.appID, req.profileID, "")
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getCaptchaKey(Request As HttpRequestMessage) As HttpResponseMessage
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(SessionBasket.CurrentTheme("").recaptchaClient, Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function sessionSettings(Request As HttpRequestMessage, req As SessionSettingsInput) As HttpResponseMessage
        Dim output As New sessionSettingsResult
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim U = SessionBasket.CurrentVisitor.User

        If SessionBasket.CurrentVisitor.isActiveCustomerReady Then
            output.cryptoDefault = ActiveCustomer.coinCode & "-" & If(ActiveCustomer.coinCode = "BTC", "BTC", "ETH")
            output.currency = ActiveCustomer.fiatCode & "-"
            output.isLoggedIn = True
            output.customerName = ActiveCustomer.Name
            output.isMasterUser = (ActiveCustomer.MasterUserID = U.ID)
            output.permissions = New UserPermission.UserPermissionView
            output.testingLevel = U.testingLevel
            output.publicInvoice = ActiveCustomer.HasPublicInvoice
            If ActiveCustomer.kycBlockLevel > 0 OrElse ActiveCustomer.KYCMasterUserBlock > 0 Then
                output.kycLevel = Math.Max(ActiveCustomer.kycBlockLevel, ActiveCustomer.KYCMasterUserBlock)
            End If
            output.reserveID = ActiveCustomer.ReserveID
            output.customerState = ActiveCustomer.ActiveStatus
            'If req.availableFunds Then
            '    output.availableFunds = SessionBasket.AvailableFunds
            'End If
            If req.escrow Then
                Dim bal As DataItem = SessionBasket.AvailableFeeFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID)
                output.escrow = bal.Value
            End If
            'If req.approvals Then
            'output.approvals = restUsers.GetTransactionApprovals
            'End If
            If req.gasPrices Then
                Try
                    Dim coin As New CryptoCoin With {.CoinCode = "USDC", .Network = "ETH"}
                    Dim coin2 As New CryptoCoin With {.CoinCode = "BTC", .Network = "BTC"}
                    Dim list As New List(Of LookupItem)
                    list.Add(New LookupItem() With {.ID = "gasPriceERC20usdc", .Value = FormatCurrency(GasMgr.NetworkFeeV2(coin, eTransferSpeed.Fast))})
                    list.Add(New LookupItem() With {.ID = "gasPriceERC20unit", .Value = GasMgr.NetworkFeeUnits("USDC", eTransferSpeed.Fast) & " gwei"})
                    list.Add(New LookupItem() With {.ID = "gasPriceBTCusdc", .Value = FormatCurrency(GasMgr.NetworkFeeV2(coin2, eTransferSpeed.Fast))})
                    list.Add(New LookupItem() With {.ID = "gasPriceBTCunit", .Value = GasMgr.NetworkFeeUnits("BTC", eTransferSpeed.Fast) & " sat"})
                    output.gasPrices = list
                Catch ex As Exception
                End Try
            End If
            If req.customers Then
                output.customerList = CustomerList(SessionBasket.CurrentVisitor.Customers)
            End If
            'If req.menu Then
            '    output.headerMenu = HeaderMenus()
            'End If
            If req.pendingInvoices Then
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@pendingOnly", 1))
                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetInvoiceForPayment", params.ToArray)
                output.pendingInvoices = DT.Rows(0).Item("count")
            End If
            If req.announcements Then
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                params.Add(New SqlParameter("@userID", U.ID))
                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetAnnouncement", params.ToArray)
                output.announcements = DT.Select.Select(Function(x) New Announcement(x)).ToList
            End If
            output.publicTokens = SessionBasket.CurrentVisitor.ActiveCustomer.PublicCoins.Select(Function(x) New CryptoCoinView1(x)).ToList
            output.startDate = ActiveCustomer.StartDate
            output.accountingToken = (ActiveCustomer.AccountingTokenPrivate <> "")
        End If

        Try
            Dim sid As String = Web.HttpContext.Current.Request.Headers("sid")
            If String.IsNullOrEmpty(sid) = False Then
                Dim parts As String() = Split(Common.Decrypt(sid), "~")
                Dim dt = CDate(parts(0))
                output.tokenDt = dt.ToUniversalTime
            End If
        Catch ex As Exception
        End Try

        If U IsNot Nothing Then
            If U.ResetPassRequired Then
                output.loginStatus = eLoginStatus.passReset
            ElseIf SessionBasket.CurrentVisitor.DeviceAuthorized = False Then
                output.loginStatus = eLoginStatus.need2fa
            ElseIf U.SecretQuestionsID = "" Then
                output.loginStatus = eLoginStatus.missingQuestions
            ElseIf ActiveCustomer Is Nothing Then
                output.loginStatus = eLoginStatus.chooseCustomer
            Else
                output.loginStatus = eLoginStatus.Success
            End If
            output.countryCode = U.MobileCountryCode
            output.firstName = U.Fname
            output.emailAddress = U.Email
            output.kycLevel = Math.Max(output.kycLevel, U.KYCBlockLevel)
            If output.kycLevel = 0 Then
                output.kycApproved = U.KYCApproved
                If Not U.KYCApproved Then
                    Dim kyc = SessionBasket.KYC(U.KYCid)
                    output.kycSubmitted = kyc.SubmittedOn > kyc.ApproveDate AndAlso kyc.SubmittedOn > kyc.RejectDate

                    If output.kycSubmitted = False Then
                        If kyc.RejectRequest <> "" Then
                            output.kycRejectReasons = SessionBasket.KYCRejectReasons.Select("id in (" & kyc.RejectRequest & ")").Select(Function(x) x("description").ToString).ToList
                        End If
                    End If
                End If
            End If
            output.uKycId = U.KYCid
            output.uid = U.ID
            If ActiveCustomer IsNot Nothing Then
                output.cid = ActiveCustomer.ID
                output.incomingGasWallet = ActiveCustomer.IncomingGasWallet
                output.replenishGasWallet = ActiveCustomer.GasWallet

                Dim coin = ActiveCustomer.Coin("ETH", "ETH")
                Dim amount As Decimal
                Dim amountFiat As Decimal
                If ActiveCustomer.GasWallet <> "" Then
                    amount = Threading.Tasks.Task.Run(Async Function()
                                                          Try
                                                              Return CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(ActiveCustomer.GasWallet, coin))
                                                          Catch ex As Exception
                                                              Throw New Exception($"Error Getting balance [{ActiveCustomer.GasWallet}] [{coin.CoinCode}] cid:{ActiveCustomer.ID}", ex)
                                                          End Try
                                                      End Function).GetAwaiter.GetResult() / CDec(Math.Pow(10, coin.Decimals))
                    amountFiat = Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.ConvertAmountAsync(coin.CoinCode, ActiveCustomer.fiatCode, amount)).GetAwaiter.GetResult
                End If

                output.replenishGasWalletBalanceCoin = amount
                output.replenishGasWalletBalanceFiat = amountFiat
            End If

            output.isSuperUser = U.SuperUser
        Else
            Dim attempts As List(Of DateTime) = SessionBasket.IpAddressLoginAttempts(SessionBasket.CurrentVisitor.IPAddress)
            If attempts.Count > restUsers.captchaAttempts Then
                output.captchaNeeded = True
            End If
        End If

        Select Case output.currency
            Case "USD-"
                output.currencyFormat = "$x"
            Case "EUR-"
                output.currencyFormat = "x€"
            Case "GBP-"
                output.currencyFormat = "£x"
        End Select
        output.locale = Web.HttpContext.Current.Request.UserLanguages.First
        output.decimals = New Globalization.CultureInfo(output.locale).NumberFormat.CurrencyDecimalSeparator
        output.thousands = New Globalization.CultureInfo(output.locale).NumberFormat.CurrencyGroupSeparator
        output.theme = SessionBasket.CurrentTheme("").ID
        output.dictDt = LabelMgr.DictionaryDate
        output.systemState = SessionBasket.SystemState



        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetWallet(Request As HttpRequestMessage, req As GetWalletInput) As HttpResponseMessage
        Dim ReqParams As NameValueCollection = Web.HttpContext.Current.Request.Params

        Dim address As String = ""
        Dim coin As New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .Network = "ETH"}
        Try
            address = GlobalStaffingCrypto.Crypto.GetWalletAddress(req.key, coin)
        Catch
        End Try

        If address = "" Then
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.Ambiguous)
            Return res
        Else
            Dim output As New GetWalletResult With {.address = address}
            Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
            res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
            Return res
        End If
    End Function

    Public Shared Function WriteLog(Request As HttpRequestMessage, req As WriteLogInput) As HttpResponseMessage
        Dim V = SessionBasket.CurrentVisitor
        Dim text = $"Theme:{SessionBasket.CurrentTheme("").ID} / User:{V.User.ID} / Customer:{V.ActiveCustomer.ID}"

        Dim filepath As String = $"c:\Log\apirest-{Now.ToString("yyyy-MM-dd")}.log"
        IO.File.AppendAllText(filepath, $"{Environment.NewLine}-----{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")} {req.location} - {text}{Environment.NewLine}")

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    '--------------------
    Friend Shared Function BlockchainURL(Acc As Account, Type As Account.eBlockChain, Balance As Decimal) As String
        If Acc.Type <> eAccountType.Exchange AndAlso Acc.Type <> eAccountType.InterestWalet AndAlso Acc.InvestType <> eInvestAccountType.SendWyre Then
            Return BlockchainURL(Type, Balance, Acc.Network, Acc.CoinCode, Acc.bbCoinCode, Acc.Address, Acc.bbWallet)
        Else
            Return ""
        End If
    End Function
    Friend Shared Function BlockchainURL(Type As Account.eBlockChain, Balance As Decimal, Network As String, CoinCode As String, bbCoinCode As String, address As String, bbAddress As String) As String
        If SessionBasket.CurrentVisitor.ActiveCustomer Is Nothing Then
            Return ""
        End If

        If CoinCode.StartsWith("BB") Then
            If Type = Account.eBlockChain.Internal OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode <> "") Then
                Return "https://explorer.zephyrmining.com/" & address & If(Balance > 0, "/token-transfers", "/transactions")
            End If
        ElseIf CoinCode = "BTC" Then
            If (Type = Account.eBlockChain.External AndAlso address <> bbAddress) OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode = "") Then
                If SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID = 2 Then  'wyre reserve
                    Return ""
                Else
                    Return WalletBlockChainURL("BTC", address)
                End If
            ElseIf Type = Account.eBlockChain.Internal OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode <> "") Then
                Return "https://explorer.zephyrmining.com/" & bbAddress & If(Balance > 0, "/token-transfers", "/transactions")
            End If
        ElseIf CoinCode = "DOGE" Then
            If (Type = Account.eBlockChain.External AndAlso address <> bbAddress) OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode = "") Then
                If SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID = 2 Then  'wyre reserve
                    Return ""
                Else
                    Return WalletBlockChainURL("DOGE", address)
                End If
            ElseIf Type = Account.eBlockChain.Internal OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode <> "") Then
                Return "https://explorer.zephyrmining.com:4000/" & bbAddress & If(Balance > 0, "/token-transfers", "/transactions")
            End If
        ElseIf CoinCode = "LTC" Then
            If (Type = Account.eBlockChain.External AndAlso address <> bbAddress) OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode = "") Then
                If SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID = 2 Then  'wyre reserve
                    Return ""
                Else
                    Return WalletBlockChainURL("LTC", address)
                End If
            ElseIf Type = Account.eBlockChain.Internal OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode <> "") Then
                Return "https://explorer.zephyrmining.com:4000/" & bbAddress & If(Balance > 0, "/token-transfers", "/transactions")
            End If
        ElseIf CoinCode = "KAS" Then
            If (Type = Account.eBlockChain.External AndAlso address <> bbAddress) OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode = "") Then
                If SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID = 2 Then  'wyre reserve
                    Return ""
                Else
                    Return WalletBlockChainURL("KAS", address)
                End If
            ElseIf Type = Account.eBlockChain.Internal OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode <> "") Then
                Return "https://explorer.zephyrmining.com:4000/" & bbAddress & If(Balance > 0, "/token-transfers", "/transactions")
            End If
        ElseIf Network = "TRX" Then
            If (Type = Account.eBlockChain.External AndAlso address <> bbAddress) OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode = "") Then
                If SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID = 2 Then  'wyre reserve
                    Return ""
                Else
                    Return WalletBlockChainURL("TRX", address)
                End If
            ElseIf Type = Account.eBlockChain.Internal OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode <> "") Then
                Return "https://explorer.zephyrmining.com:4000/" & bbAddress & If(Balance > 0, "/token-transfers", "/transactions")
            End If
        ElseIf Network = "KDA" Then
            If (Type = Account.eBlockChain.External AndAlso address <> bbAddress) OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode = "") Then
                If SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID = 2 Then  'wyre reserve
                    Return ""
                Else
                    Return WalletBlockChainURL("KDA", address)
                End If
            ElseIf Type = Account.eBlockChain.Internal OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode <> "") Then
                Return "https://explorer.zephyrmining.com:4000/" & bbAddress & If(Balance > 0, "/token-transfers", "/transactions")
            End If

        Else
            If Type = Account.eBlockChain.External OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode = "") Then
                If SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID = 2 Then  'wyre reserve
                    Return ""
                Else
                    Return WalletBlockChainURL("ETH", address)
                End If
            ElseIf Type = Account.eBlockChain.Internal OrElse (Type = Account.eBlockChain.Auto AndAlso bbCoinCode <> "") Then
                Return "https://explorer.zephyrmining.com:4000/" & bbAddress & If(Balance > 0, "/token-transfers", "/transactions")
            End If
        End If

        Return ""
    End Function
    Friend Shared Function TxBlockChainURL(Network As String, txID As String) As String
        If txID = "" Then
            Return ""
        End If

        If Network = "BTC" Then
            Return $"https://www.blockchain.com/explorer/transactions/btc/{txID}"
        ElseIf Network = "DOGE" Then
            Return $"https://dogechain.info/tx/{txID}"
        ElseIf Network = "LTC" Then
            Return $"https://blockexplorer.one/litecoin/mainnet/tx/{txID}"
        ElseIf Network = "KAS" Then
            Return $"https://explorer.kaspa.org/txs/{txID}"
        ElseIf Network = "TRX" Then
            Return $"https://tronscan.org/#/transaction/{txID}"
        ElseIf Network = "KDA" Then
            Return $"https://explorer.chainweb.com/mainnet/txdetail/{txID}"
        Else
            Return $"https://etherscan.io/tx/{txID}"
        End If

        Return ""
    End Function

    Friend Shared Function WalletBlockChainURL(Network As String, address As String) As String
        If address = "" Then
            Return ""
        End If

        If Network = "BTC" Then
            Return $"https://www.blockchain.com/btc/address/{address}"
        ElseIf Network = "DOGE" Then
            Return $"https://dogechain.info/address/{address}"
        ElseIf Network = "LTC" Then
            Return $"https://blockexplorer.one/litecoin/mainnet/address/{address}"
        ElseIf Network = "KAS" Then
            Return $"https://explorer.kaspa.org/addresses/{address}"
        ElseIf Network = "TRX" Then
            Return $"https://tronscan.org/#/address/{address}"
        ElseIf Network = "KDA" Then
            Return $"https://explorer.chainweb.com/mainnet/account/{address}?token=coin"
        Else
            Return $"https://etherscan.io/address/{address}"
        End If

        Return ""
    End Function

    Friend Shared Function GetBankAccountsString(ExchangeID As ExchangeService.Exchange, apiK As String, secretK As String, Proxy As String, appID As String, profileID As String, SelectedValue As String) As List(Of LookupItem)
        Dim output As New List(Of LookupItem)
        Dim secretKey As String = ""
        Dim list As List(Of DataItem) = Nothing
        If secretK <> "" Then
            secretKey = secretK
        ElseIf appID <> "" Then
            Dim rows As DataRow() = SessionBasket.Apps.Select("id = " & appID)
            If rows.Count > 0 Then
                secretKey = rows(0)("secretKeyID").ToString
            End If
        ElseIf profileID <> "" Then
            Dim rows As DataRow() = SessionBasket.Profiles.Select("id = " & profileID)
            If rows.Count > 0 Then
                secretKey = rows(0)("withdrawsecretKeyID").ToString
            End If
        End If
        'If ExchangeID = ExchangeService.Exchange.SendWyreExternal Then
        '    apiK = ID
        'End If
        Dim err As Boolean = False
        If secretKey <> "" AndAlso apiK <> "" AndAlso (ExchangeID = ExchangeService.Exchange.Coinbase OrElse ExchangeID = ExchangeService.Exchange.SendWyre) Then
            Try
                list = SessionBasket.ExchangeBankAccounts(ExchangeID, apiK, secretKey, Proxy)
            Catch ex As Exception
                If ex.InnerException IsNot Nothing Then
                    If ex.ToString.Contains("Invalid API key") Then
                        Throw New gsException("Bank can't be retrieved. Please re-enter the API key to your bank account.")
                    Else
                        Throw New Exception("Bank can't be retrieved", ex)
                    End If
                Else
                    Throw New gsException("Bank can't be retrieved")
                End If
            End Try
            If list Is Nothing Then
                output.Add(New LookupItem With {.ID = "", .Value = "couldn't retrieve"})
                err = True
            End If
        Else
            output.Add(New LookupItem With {.ID = "", .Value = "none"})
            err = True
        End If

        If ExchangeID = eExchangeType.SendWyre AndAlso err = False Then
            output.Add(New LookupItem With {.ID = "profile", .Value = "Profile defined", .Selected = If(SelectedValue = "", True, False)})
        End If

        If list IsNot Nothing Then
            Dim found As Boolean = False
            For Each a As DataItem In list
                output.Add(New LookupItem With {.ID = a.ID & "~" & a.Value, .Value = a.Value, .Selected = If(SelectedValue = a.ID, True, False)})
            Next
        End If
        Return output
    End Function

    Friend Shared Function CustomerList(Customers As List(Of Customer)) As Dictionary(Of String, Object)
        Dim V As Visitor = SessionBasket.CurrentVisitor
        Dim output As New Dictionary(Of String, Object)

        Dim groupCount As Integer = 0
        Dim companyPinned As New List(Of Customer.CustomerView2)
        Dim companyNotPinned As New List(Of Customer.CustomerView2)
        Dim groups As String() = V.Customers.Where(Function(x) x.Tag <> "").Select(Function(x) x.Tag.ToUpper).Distinct.ToArray

        For Each C As Customer In Customers
            If C.Tag <> "" Then
                groupCount += 1
            End If

            If C.PreferedCustomer Then
                companyPinned.Add(New Customer.CustomerView2(C, V.User.ID))
            Else
                companyNotPinned.Add(New Customer.CustomerView2(C, V.User.ID))
            End If
        Next

        output.Add("pinned", companyPinned)
        output.Add("notpinned", companyNotPinned)
        output.Add("groups", groups)

        Return output
    End Function
    'Private Shared Function HeaderMenus() As Dictionary(Of String, String)
    '    Dim output As New Dictionary(Of String, String)
    '    Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
    '    Dim UP As UserPermission = ActiveCustomer.Permission
    '    Dim superUser As Boolean = SessionBasket.CurrentVisitor.User.SuperUser OrElse ActiveCustomer.MasterUserID = SessionBasket.CurrentVisitor.User.ID


    '    output.Add("Dashboard", "/Wallets")
    '    output.Add("Transaction", "/Transactions")
    '    output.Add("Wallets", If(superUser OrElse UP.AllowAccounts, "/accounts", ""))
    '    output.Add("TransferRules", If(superUser OrElse UP.AllowTransferRules, "/transerRules", ""))
    '    output.Add("Pay Bills", If(superUser OrElse UP.AllowTransfer, "/Pay/Bill", ""))
    '    output.Add("Transfer Funds", If(superUser OrElse UP.AllowTransfer, "/Wallets?tb=1", ""))
    '    output.Add("Withdraw To Bank", If(superUser OrElse UP.AllowTransfer, "/Pay/Withdraw", ""))
    '    output.Add("Send Wire Transfer", If(superUser OrElse UP.AllowTransfer, "/Pay/Wire", ""))
    '    output.Add("Invoices", If(superUser OrElse UP.AllowInvoices, "/request", ""))
    '    output.Add("Onetime Deposit", If(superUser OrElse UP.AllowTransfer, "/Deposits", ""))
    '    output.Add("Recurring Deposits", If(superUser OrElse UP.AllowDepositSchedule, "/DepositSchedule", ""))
    '    output.Add("Recipients", If(superUser OrElse UP.AllowRecipient, "/Recipient", ""))
    '    output.Add("Accounts", If(superUser OrElse UP.AllowTransfer, "/Accounts", ""))
    '    output.Add("Gift Cards", If(superUser OrElse (UP.AllowTransfer AndAlso UP.AllowProfiles), "/GiftCards", ""))
    '    output.Add("Users", If(superUser OrElse UP.AllowUsers, "/Users", ""))
    '    output.Add("Reports", If(superUser OrElse UP.AllowReports, "/Reports", ""))

    '    output.Add("NFT Assets", If(superUser OrElse UP.AllowNftAssets, "/miners", ""))
    '    output.Add("NFT Assets Edit", If(superUser OrElse UP.AllowNftAssetsEdit, "/miners", ""))
    '    output.Add("New Customer", If(ActiveCustomer.IsMasterCustomer AndAlso (superUser OrElse UP.AllowUsers), "/NewCustomer", ""))
    '    output.Add("Compliance", If(ActiveCustomer.IsMasterCustomer AndAlso (superUser OrElse UP.AllowMasterKYC), "/KYC", ""))
    '    output.Add("Clients", If(ActiveCustomer.IsMasterCustomer AndAlso (superUser OrElse UP.AllowMasterUsers), "/KYC", ""))
    '    output.Add("Transactions", If(ActiveCustomer.IsMasterCustomer AndAlso (superUser OrElse UP.AllowMasterTransactions), "/KYC", ""))
    '    output.Add("Reserves", If(ActiveCustomer.IsMasterCustomer AndAlso superUser, "/Reserves", ""))
    '    output.Add("Exchanges", If(ActiveCustomer.IsMasterCustomer AndAlso superUser, "/Exchanges", ""))
    '    output.Add("Proxies", If(ActiveCustomer.IsMasterCustomer, "/Proxies", ""))
    '    output.Add("Blocked IPs", If(ActiveCustomer.IsMasterCustomer, "/blockedips", ""))
    '    output.Add("Adhoc Reports", If(ActiveCustomer.IsMasterCustomer, "/ReportAdhoc", ""))
    '    output.Add("Cashflow", If(ActiveCustomer.IsMasterCustomer, "/Cashflow", ""))

    '    Return output
    'End Function

    Public Shared Function GetPhoneNumberDetails(CountryCode As String, MobileNumber As String, ThemeUrl As String) As PhoneDetail
        Try
            Dim Theme As Theme = SessionBasket.CurrentTheme(ThemeUrl)
            Dim countryR = SessionBasket.Countries.Tables(0).Select("countryCode='" & CountryCode & "'")(0)

            Dim accountSid = Theme.smsAccount ' "AC82416426413e621bc89a9e09803767c5"
            Dim authToken = Theme.smsToken ' "b4131cb1d6039780a674e7ad01de679f"
            Dim sourcePhone = Theme.smsPhone '"+16466920040"
            Dim destinationPhone = "+" & countryR("countryPhoneCode") & MobileNumber

            TwilioClient.Init(accountSid, authToken)

            Dim type As New List(Of String)
            type.Add("carrier")

            Dim phoneNumber = PhoneNumberResource.Fetch(pathPhoneNumber:=New Twilio.Types.PhoneNumber(destinationPhone),
                                                        type:=type)

            Dim output As New PhoneDetail With {
                .CarrierName = phoneNumber.Carrier("name")?.ToLower,
                .Type = phoneNumber.Carrier("type")?.ToLower,
                .ErrorCode = phoneNumber.Carrier("error_code")
                }


            'If output.ErrorCode = "60601" Then
            '    output.ErrorText = "Canada Phone number could not be validated at this time. Contact us for further assistance"
            'ElseIf output.ErrorCode <> "" Then
            '    output.ErrorText = "Phone number could not be validated. Try again later or contact us for further assistance"
            'End If
            'If output.Type = "voip" AndAlso output.CarrierName <> "" Then
            '    output.CarrierName = "voip; " & output.CarrierName
            'ElseIf output.Type <> "mobile" Then
            '    output.ErrorText = "Not a valid mobile phone number. Please put a valid number and try again"
            'End If
            'If output.CarrierName = "" Then
            '    output.ErrorText = "Burner numbers are not allowed"
            'End If

            Return output

        Catch ex As Exception
            If ex.ToString.Contains("was not found") Then
                Return New PhoneDetail With {.ErrorText = "Not valid phone number"}
            Else
                IO.File.AppendAllText("c:\log\notificationError.txt", Now & " Error getting phone number details: Phone: " & MobileNumber & vbCrLf & ex.ToString & vbCrLf)
                Return New PhoneDetail With {.ErrorText = ex.Message}
            End If
        End Try

    End Function



    <Serializable>
    Public Class PhoneDetail
        Public Property Type As String
        Public Property CarrierName As String
        Public Property ErrorCode As String
        Public Property ErrorText As String
    End Class
End Class
