Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Runtime.InteropServices
Imports System.Runtime.InteropServices.ComTypes
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.Mvc
Imports GlobalStaffing.Core
Imports GlobalStaffingCrypto.ExchangeService
Imports Microsoft.Ajax.Utilities
Imports Newtonsoft.Json
Imports OfficeOpenXml.LoadFunctions
Imports Org.BouncyCastle.Ocsp
Imports PlaidApiClient.Models
Imports SignerApi
Imports Soss.Client
Imports VaultClient

Public Class restAccounts
    Inherits RestBase

    Public Shared Function getAccounts(Request As HttpRequestMessage, req As AccountsInput) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim output As New AccountsResult

        Dim list = ActiveCustomer.Accounts.Where(Function(x)
                                                     Dim good As Boolean = True
                                                     If req.accountIDs IsNot Nothing AndAlso req.accountIDs.Count > 0 AndAlso req.accountIDs.Contains(x.ID) = False Then
                                                         good = False
                                                     ElseIf req.pinned = eChoice.Yes AndAlso Not x.Favorite Then
                                                         good = False
                                                     ElseIf req.pinned = eChoice.No AndAlso x.Favorite Then
                                                         good = False
                                                     ElseIf req.exposure = eChoice.Yes AndAlso x.isColdStorage Then
                                                         good = False
                                                     ElseIf req.exposure = eChoice.No AndAlso Not x.isColdStorage Then
                                                         good = False
                                                     ElseIf req.ownership = eChoice.Yes AndAlso x.PrivateKeyID = "" AndAlso x.BBSecretKeyID = "" Then
                                                         good = False
                                                     ElseIf req.ownership = eChoice.No AndAlso (x.PrivateKeyID <> "" OrElse x.BBSecretKeyID <> "") Then
                                                         good = False
                                                     End If

                                                     If good AndAlso req.coins IsNot Nothing AndAlso req.coins.Count > 0 Then
                                                         Dim found As Boolean = False
                                                         For Each c In x.Coins
                                                             If req.coins.Exists(Function(z) z.ToUpper = c.coinCode.ToUpper) Then
                                                                 found = True
                                                                 Exit For
                                                             End If
                                                         Next
                                                         good = found
                                                     End If

                                                     Return good
                                                 End Function).ToList

        If req.includeBalance = eChoice.Auto Then
            If list.Count < 3 Then
                req.includeBalance = eChoice.Yes
            Else
                req.includeBalance = eChoice.No
            End If
        End If

        Dim ac As Customer
        If req.includeBalance Then
            ac = ActiveCustomer
        Else
            ac = Nothing
        End If

        Dim converted = list.Select(Function(x) New Account.AccountView3(x, ac)).Where(Function(x) x.status <> eStatus.Deleted).ToList
        If req.balanceOperator <> 0 Then
            If ac Is Nothing Then
                Throw New gsException("balances are not included into query and cannot be filtered")
            End If

            output.accounts = converted.Where(Function(x)
                                                  If req.balanceOperator = 1 AndAlso x.balanceFiat < req.balanceAmount Then
                                                      Return True
                                                  ElseIf req.balanceOperator = 2 AndAlso x.balanceFiat > req.balanceAmount Then
                                                      Return True
                                                  ElseIf req.balanceOperator = 3 AndAlso x.balanceFiat = req.balanceAmount Then
                                                      Return True
                                                  Else
                                                      Return False
                                                  End If
                                              End Function).ToList
        Else
            output.accounts = converted
        End If

        If req.includeBalance Then
            output.ownBalanceFiat = output.accounts.Where(Function(x) x.isPrivateKeyExists).Sum(Function(x) x.balanceFiat)
            output.monitorBalanceFiat = output.accounts.Where(Function(x) Not x.isPrivateKeyExists).Sum(Function(x) x.balanceFiat)

            For Each A In output.accounts
                For Each C In A.coins
                    If A.isPrivateKeyExists Then
                        If output.ownBalanceCoin.ContainsKey(C.coinCode) Then
                            output.ownBalanceCoin(C.coinCode) += C.balanceCoin
                        Else
                            output.ownBalanceCoin.Add(C.coinCode, C.balanceCoin)
                        End If
                    Else
                        If output.monitorBalanceCoin.ContainsKey(C.coinCode) Then
                            output.monitorBalanceCoin(C.coinCode) += C.balanceCoin
                        Else
                            output.monitorBalanceCoin.Add(C.coinCode, C.balanceCoin)
                        End If
                    End If
                Next
            Next
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveAccountSortOrder(Request As HttpRequestMessage, req As SaveAccountSortOrderInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim changed As Boolean = False
        Dim prevOrder As Integer = 0

        With SessionBasket.CurrentVisitor.ActiveCustomer
            Dim list As List(Of Account) = .Accounts.Where(Function(x) x.subAccount = False).ToList
            For counter As Integer = 0 To req.IDs.Count - 1
                Dim W As Account = list(counter)
                If W.ID <> req.IDs(counter) OrElse prevOrder > W.DisplayOrder Then
                    Dim z As Integer = counter
                    W = list.FindAccount(req.IDs(z))
                    W.DisplayOrder = prevOrder + 1
                    changed = True

                    Dim params As List(Of SqlParameter)
                    params = New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", W.ID))
                    params.Add(New SqlParameter("@customerID", .ID))
                    params.Add(New SqlParameter("@displayOrder", W.DisplayOrder))
                    DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)

                    If W.subAccounts?.Count > 0 Then
                        For Each y In W.subAccounts
                            y.DisplayOrder = W.DisplayOrder

                            params = New List(Of SqlParameter)
                            params.Add(New SqlParameter("@id", y.ID))
                            params.Add(New SqlParameter("@customerID", .ID))
                            params.Add(New SqlParameter("@displayOrder", y.DisplayOrder))
                            DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)
                        Next
                    End If
                End If
                prevOrder = W.DisplayOrder
            Next

            If changed Then
                .Accounts.Sort()
                SessionBasket.Visitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor
            End If
        End With

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function SaveAccountBulk(Request As HttpRequestMessage, req As SaveAccountBulkInput) As HttpResponseMessage
        Dim errors As New List(Of DataItem)
        Dim W As Account
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        For Each r In req.data
            If r.status <> eStatus.Deleted AndAlso r.status <> eStatus.Updated Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Status is not supported"})
            End If

            W = ActiveCustomer.Accounts.FindAccount(r.id)
            If r.status = eStatus.Deleted AndAlso W.Type = eAccountType.StorageWallet AndAlso W.IsTransferAllowed AndAlso SessionBasket.AvailableFunds(W.Address, W.CoinCode) > 0 Then
                errors.Add(New DataItem With {.ID = "critical", .Value = "Account must be empty in order to remove it"})
            End If

            If errors.Count > 0 Then
                Exit For
            End If

        Next

        If errors.Count = 0 Then
            For Each r In req.data
                Dim accInput As New SaveAccountInput With {.data = r}
                SaveAccount(New HttpRequestMessage, accInput, False)
            Next
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(errors), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function SaveAccount(Request As HttpRequestMessage, req As SaveAccountInput, checkCurrentBalance As Boolean) As HttpResponseMessage
        Dim errors As New List(Of DataItem)

        Dim DT As DataTable
        Dim W As Account
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        If req.data.status = eStatus.Invalid OrElse req.data.status = eStatus.Existing Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Status is not supported"})
        End If
        If req.data.id > 0 Then
            W = ActiveCustomer.Accounts.FindAccount(req.data.id)
        Else
            W = New Account
            W.ID = -1
            Select Case req.data.type
                Case eAccountType.StorageWallet, eAccountType.Exchange, eAccountType.DebitCard, eAccountType.Bank
                    W.Type = req.data.type
                Case Else
                    errors.Add(New DataItem With {.ID = "critical", .Value = "Type is not supported"})
            End Select
        End If

        If errors.Count = 0 Then
            If Not req.data.status = eStatus.Deleted Then
                If req.data.name.Trim = "" Then
                    errors.Add(New DataItem With {.ID = "txtWalletName", .Value = "Account Name is required"})
                ElseIf Len(req.data.name) > 100 Then
                    errors.Add(New DataItem With {.ID = "txtWalletName", .Value = "Account Name cannot exceed 100 characters"})
                End If
                If W.Type <> eAccountType.IncomeWallet AndAlso req.data.appID = 0 Then errors.Add(New DataItem With {.ID = "cboApp", .Value = "App is required"})
                If req.data.type = eAccountType.StorageWallet AndAlso req.data.appID > 0 AndAlso ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID <> req.data.id AndAlso x.AppID = req.data.appID AndAlso (x.subAccounts Is Nothing OrElse x.subAccounts.Count = 0)) IsNot Nothing Then
                    errors.Add(New DataItem With {.ID = "cboApp", .Value = "Another Account already mapped to this wallet"})
                End If
            Else
                If W.Type = eAccountType.StorageWallet AndAlso W.IsTransferAllowed AndAlso SessionBasket.AvailableFunds(W.Address, W.CoinCode) > 0 Then
                    errors.Add(New DataItem With {.ID = "critical", .Value = "Account must be empty in order to remove it"})
                End If
            End If
        End If

        If errors.Count = 0 Then
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim params As List(Of SqlParameter)
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", req.data.id))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            If req.data.status <> eStatus.Deleted Then params.Add(New SqlParameter("@typeID", W.Type)) Else params.Add(New SqlParameter("@typeID", 0))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@name", req.data.name))
            If req.data.appID > 0 Then params.Add(New SqlParameter("@appID", req.data.appID))
            If req.data.plaidID > 0 Then params.Add(New SqlParameter("@plaidID", req.data.plaidID))
            params.Add(New SqlParameter("@autoInvest", If(req.data.autoInvest, 1, 0)))
            If W.Type <> eAccountType.InterestWalet AndAlso W.Type <> eAccountType.IncomeWallet Then params.Add(New SqlParameter("@favorite", If(req.data.favorite, 1, 0)))
            If W.Type <> eAccountType.InterestWalet AndAlso W.Type <> eAccountType.IncomeWallet Then params.Add(New SqlParameter("@checkBalance", If(req.data.checkBalance, 1, 0)))

            DT = DB.ExecuteDT(CN, "spSaveCustomerAccount", params.ToArray)
            req.data.id = DT.Rows(0).Item("id") 'refresh if new record

            If Not req.data.status = eStatus.Deleted Then
                Dim exchangeID As eExchangeType = eExchangeType.None
                W.AutoInvest = req.data.autoInvest
                W.AppID = req.data.appID
                W.PlaidID = req.data.plaidID

                If req.App IsNot Nothing Then
                    W.GroupID = req.App.groupID
                    W.PrivateKeyID = req.App.secretKey
                    W.BBSecretKeyID = req.App.bbWalletSecretKey
                    W.bbWallet = req.App.bbWalletAddress
                    W.Address = req.App.bankID
                    'Source.Coins(0).coinCodeDisplayName = ""

                    Dim C As CryptoCoin = ActiveCustomer.Coin(req.App.bankName, req.App.network)
                    W.Coins.Add(New AccountCoin(C))
                ElseIf req.data.appID > 0 Then
                    Dim rows As DataRow() = SessionBasket.Apps.Select("id = " & req.data.appID)

                    W.GroupID = rows(0)("groupID")
                    W.PrivateKeyID = rows(0)("secretKeyID").ToString
                    W.BBSecretKeyID = rows(0)("bbSecretKeyID").ToString
                    W.bbWallet = rows(0)("bbWallet").ToString
                    exchangeID = Common.ConvertInteger(rows(0)("exchangeID"))
                    If rows(0)("bankID").ToString = "" AndAlso W.PlaidID > 0 Then
                        W.Address = "plaid" & W.PlaidID
                    ElseIf exchangeID > 0 Then 'andalso rr("Address").ToString = ""
                        W.Address = "exchange" & W.AppID
                    Else
                        W.Address = rows(0)("bankID").ToString
                    End If
                    If req.data.status = eStatus.NewAdded Then
                        Dim c = W.Coins.FirstOrDefault(Function(x) x.coinCode.ToUpper = rows(0)("bankName").ToString.ToUpper AndAlso x.network.ToUpper = rows(0)("network").ToString.ToUpper)
                        If c Is Nothing Then
                            Dim c2 = ActiveCustomer.Coin(rows(0)("bankName").ToString.ToUpper, rows(0)("network").ToString.ToUpper)
                            If c2 IsNot Nothing Then
                                W.Coins.Add(New AccountCoin(c2))
                            End If
                        End If
                    End If
                End If

                W.ID = req.data.id
                W.Name = req.data.name
                W.Favorite = req.data.favorite
                W.CheckBalance = req.data.checkBalance
                If W.CoinCode = "" And exchangeID = eExchangeType.None Then
                    'W.CoinCode = "USDC"
                    Throw New gsException("Account CoinCode is missing")
                End If

                If req.data.status = eStatus.NewAdded Then
                    ActiveCustomer.Accounts.Add(W)

                    If req.data.type = eAccountType.StorageWallet Then 'AndAlso checkCurrentBalance Then
                        Try
                            Dim C As CryptoCoin
                            If W.IsBB Then
                                C = ActiveCustomer.Coin(W.Coins(0).bbCoinCode, "BB")
                            Else
                                C = ActiveCustomer.Coin(W.Coins(0).coinCode, W.Coins(0).network)
                            End If
                            Dim temp As Decimal = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(W.IsBB, W.bbWallet, W.Address), C)).GetAwaiter.GetResult())
                            Dim coinAmount As Decimal = temp / CDec(Math.Pow(10, C.Decimals))
                            Dim fiatAmount As Decimal = CoinRates.GetAmountFromCoinAsync(W.CoinCode, ActiveCustomer.fiatCode, coinAmount).GetAwaiter.GetResult
                            SessionBasket.SetAvailableFunds(ActiveCustomer.ID, W.ID, W.Address, W.CoinCode, fiatAmount, coinAmount)
                        Catch ex As Exception
                            If ex.ToString.Contains("Ensure the value is valid for the abi type") OrElse ex.ToString.Contains("An error occurred while sending the request") Then
                                Throw New gsException("Wallet address is invalid")
                            Else
                                Throw
                            End If
                        End Try
                    End If
                ElseIf req.data.status = eStatus.Updated Then
                    If W.subAccount Then
                        Dim parent = ActiveCustomer.Accounts.FindParentAccount(W.ID)
                        If parent IsNot Nothing Then
                            parent.Name = W.Name
                            parent.Favorite = W.Favorite
                        End If
                    End If
                End If
            Else
                If W.subAccount Then
                    Dim pW = ActiveCustomer.Accounts.FindParentAccount(W.ID)
                    pW.subAccounts.Remove(W)
                    If pW.subAccounts.Count = 0 Then
                        ActiveCustomer.Accounts.Remove(pW)
                    End If
                Else
                    ActiveCustomer.Accounts.Remove(W)
                End If
            End If

            If req.App Is Nothing AndAlso (req.data.status = eStatus.Deleted OrElse req.data.status = eStatus.NewAdded) Then
                SessionBasket.Apps = Nothing
            End If

            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor

            If req.data.status <> eStatus.Deleted Then
                req.data.status = eStatus.Existing
            End If
        End If

        Dim output As New SaveAccountResult
        output.errors = errors
        output.account = If(req.data.status <> eStatus.Deleted, New Account.AccountView3(W, ActiveCustomer), Nothing)
        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getTransferRules(Request As HttpRequestMessage) As HttpResponseMessage
        Return OK(Request, SessionBasket.TransferRules)
    End Function
    Public Shared Function SaveTransferRule(Request As HttpRequestMessage, req As SaveTransferRuleInput) As HttpResponseMessage
        Dim output As New SaveTransferRuleResult With {.errors = New List(Of DataItem)}

        If req.rule.status = eStatus.NewAdded AndAlso req.rule.Distributions IsNot Nothing AndAlso req.rule.Distributions.Exists(Function(x) x.profileID > 0) Then
            Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "TranfserRule", 0, "Authentication Needed")
            output.authentication = auth
        Else
            output.authentication = New UserAuthenticationResult With {.success = True, .errors = New List(Of DataItem)}
        End If

        If output.errors.Count = 0 AndAlso output.authentication.success Then
            output.rule = SaveTransferRule(req.rule)
        End If

        Return OK(Request, output)
    End Function


    Public Shared Function getApps(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As List(Of App)

        output = SessionBasket.Apps.Select.Select(Function(x) New App(x)).ToList
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getPlaids(Request As HttpRequestMessage, req As getPlaidsInput) As HttpResponseMessage
        Dim output As List(Of Plaid)
        If req.id = 0 Then
            output = SessionBasket.Plaids.Tables("Plaid").Select.Select(Function(x) New Plaid(x)).ToList
        Else
            output = SessionBasket.Plaids.Tables("Plaid").Select("id=" & req.id).Select(Function(x) New Plaid(x)).ToList
        End If
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getProxies(Request As HttpRequestMessage, req As GetProxiesInput) As HttpResponseMessage
        Dim output As List(Of Proxy)

        output = SessionBasket.ProxyZones(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Select("proxyZoneId <> 1").Select(Function(x) New Proxy(x)).ToList
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getDebitCards(Request As HttpRequestMessage, req As getDebitCardsInput) As HttpResponseMessage
        Dim client As New ExchangeService.TokensExchangeServiceClient
        Dim resp As ExchangeService.ListBitPayCardsResponse = client.ListBitpayCards(req.hash)
        Dim output = resp.Cards.Where(Function(x) x.Provider = "galileo" AndAlso x.CardType = "virtual").Select(Function(x) New LookupItem With {.ID = x.Id & "~" & x.LastFourDigits & "~" & "USD", .Value = "MasterCard ****-****-****-" & x.LastFourDigits}).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Private Shared Function IsAllowedNetwork(network As String, customer As Customer) As Boolean
        Return True
        'If String.Compare(network, CryptoCoin.NetworkTron, True) = 0 Then
        '    Return customer.ID = 40 OrElse customer.ID = 59
        'Else
        '    Return True
        'End If
    End Function

    Public Shared Function SaveApp(Request As HttpRequestMessage, req As SaveAppInput) As HttpResponseMessage
        Dim output As New SaveAppResult With {.errors = New List(Of DataItem)}
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        If req.data.status = eStatus.Invalid OrElse (req.data.status = eStatus.Existing) Then
            output.errors.Add(New DataItem With {.ID = "critical", .Value = "Status is not supported"})
        End If
        If req.data.type = eAppType.None Then
            output.errors.Add(New DataItem With {.ID = "critical", .Value = "Type is not supported"})
        End If

        Dim app = req.data
        Dim bbwallet As Boolean = False
        Dim clearSecretKey As Boolean = False
        Dim balanceAdjustment As Boolean = False
        Dim bbBlockchain As Boolean = False
        Dim createWallet As Boolean = False

        If String.IsNullOrEmpty(app.bankID) = False AndAlso app.bankID.Contains("~") Then
            Dim parts As String() = Split(app.bankID, "~")
            If app.type = eAppType.DebitCard Then
                app.cardExternalID = parts(0)
                app.bankID = parts(1)
                app.bankName = parts(2)
            Else 'exchange
                app.bankID = parts(0)
                app.bankName = parts(1)
                If app.status = eStatus.NewAdded AndAlso String.IsNullOrEmpty(app.name) Then
                    app.name = app.bankName
                End If
            End If
        End If

        If output.errors.Count = 0 Then
            If app.status <> eStatus.Deleted AndAlso app.status <> eStatus.Existing Then
                If String.IsNullOrEmpty(app.name) Then output.errors.Add(New DataItem With {.ID = "txtAppName", .Value = "App Name is required"})

                Select Case app.type
                    Case eAppType.Wallet
                        If app.bankName = "" AndAlso app.network = "" AndAlso app.coins?.Count = 1 Then ' in case of update
                            app.bankName = app.coins(0).coinCode
                            app.network = app.coins(0).network
                        ElseIf app.bankName <> "" AndAlso app.network <> "" AndAlso (app.coins Is Nothing OrElse app.coins.Count = 0) Then 'old code compatability
                            app.coins = New List(Of CryptoCoinView1)
                            app.coins.Add(New CryptoCoinView1 With {.coinCode = app.bankName, .network = app.network})
                        End If

                        If app.status = eStatus.NewAdded AndAlso app.bankID = "" Then output.errors.Add(New DataItem With {.ID = "cboBank", .Value = "Wallet Address is required"})
                        If app.status = eStatus.NewAdded AndAlso app.bankID = "< NEW >" Then
                            createWallet = True

                            If app.coins?.Count = 0 Then
                                If app.network <> "" Then
                                    Dim n = SessionBasket.AvailableNetworks(app.bankName).FirstOrDefault(Function(x) x.ID = app.network)
                                    If Regex.IsMatch(app.bankID, n.Value2) = False Then
                                        output.errors.Add(New DataItem With {.ID = "cboBank", .Value = "Wallet Address is not valid"})
                                    End If
                                ElseIf Common.isValidCoinAddress(app.bankName, app.bankID) = False Then
                                    output.errors.Add(New DataItem With {.ID = "cboBank", .Value = "Wallet Address is not valid"})
                                End If
                            End If

                            If ActiveCustomer.AllCoins.Exists(Function(x) x.Value.isBBNetwork = True) AndAlso app.forceOriginalBlockchain = False Then
                                bbwallet = True
                            End If
                        End If

                        If app.coins?.Count = 0 AndAlso app.lockedType <> eAppLockType.NftStorage Then
                            'If app.network <> "ETH" AndAlso app.network <> "BTC" Then
                            If Not WalletPoolMgr.IsSupportedNetwork(app.network) OrElse Not IsAllowedNetwork(app.network, ActiveCustomer) Then
                                output.errors.Add(New DataItem With {.ID = "cboNetwork", .Value = "Wallet Network is not valid"})
                            End If

                            If app.network <> "ETH" AndAlso app.clearGas <> eChoice.No Then
                                output.errors.Add(New DataItem With {.ID = "cboclearGas", .Value = "Threat monitor available for ERC20 tokens only"})
                            End If
                        ElseIf app.lockedType <> eAppLockType.NftStorage Then
                            For Each coin In app.coins
                                'If coin.network <> "ETH" AndAlso coin.network <> "BTC" Then
                                If Not WalletPoolMgr.IsSupportedNetwork(coin.network) OrElse Not IsAllowedNetwork(coin.network, ActiveCustomer) Then
                                    output.errors.Add(New DataItem With {.ID = "cboNetwork", .Value = "Wallet Network is not valid"})
                                    Exit For
                                End If

                                If coin.network <> "ETH" AndAlso app.clearGas <> eChoice.No Then
                                    output.errors.Add(New DataItem With {.ID = "cboclearGas", .Value = "Threat monitor available for ERC20 tokens only"})
                                    Exit For
                                End If
                            Next
                        End If

                        If bbwallet = False AndAlso createWallet = True Then
                            If app.status = eStatus.NewAdded AndAlso SessionBasket.Apps.Select("bankID = '" & app.bankID & "' and id <> " & app.id & " and bankName = '" & app.bankName & "'").Count > 0 Then
                                output.errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "This Wallet already exists"})
                            End If
                        ElseIf bbwallet AndAlso createWallet Then
                            If app.status = eStatus.NewAdded AndAlso SessionBasket.Apps.Select("bankID = '" & app.bankID & "' and id <> " & app.id).Count > 0 Then
                                output.errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "This Wallet already exists"})
                            End If
                        End If

                        If app.coins?.Count = 0 AndAlso app.bankName = "" Then
                            output.errors.Add(New DataItem With {.ID = "cboCoin", .Value = "Coin is required"})
                        ElseIf app.bankName <> "" AndAlso app.bankName.Trim.ToLower = "btc" AndAlso app.recreateInterval > 0 Then
                            output.errors.Add(New DataItem With {.ID = "cboRecreate", .Value = "Floating wallet is not available for BTC at this time"})
                        End If

                        If app.type = eAppType.Wallet AndAlso app.status = eStatus.Updated AndAlso app.secretKey <> "" Then
                            output.errors.Add(New DataItem With {.ID = "cboCoin", .Value = "Secret Key is locked"})
                        End If

                        If output.errors.Count = 0 Then
                            If String.IsNullOrEmpty(app.bankID) Then
                                app.bankID = ""
                            ElseIf app.bankID.Contains("...") Then
                                app.bankID = ""
                                If String.IsNullOrEmpty(app.secretKey) = False Then
                                    clearSecretKey = True
                                End If
                            ElseIf app.status = eStatus.NewAdded AndAlso app.bankID.Length > 10 Then
                                If String.IsNullOrEmpty(app.secretKey) = False Then
                                    clearSecretKey = True
                                End If
                                balanceAdjustment = True
                            End If

                            If bbwallet Then
                                Dim coin = ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.CoinCode.ToLower = "eth" AndAlso x.Value.Network = "ETH").Value
                                Dim newWallet As WalletBasket = WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult
                                app.bbWalletAddress = newWallet.Address
                                app.bbWalletSecretKey = newWallet.EncodedKey
                            End If
                        End If

                    Case eAppType.Exchange
                        If String.IsNullOrEmpty(app.secretKey) = False Then
                            clearSecretKey = True
                        End If
                        Select Case app.exchangeID
                            Case ExchangeService.Exchange.SendWyre, ExchangeService.Exchange.Coinbase
                                If SessionBasket.Apps.Select("exchangeID =" & app.exchangeID & " and id <> " & app.id & " and apiKey = '" & app.apiKey & "' and bankID = '" & app.bankID.Replace("profile", "") & "'").Count > 0 Then
                                    output.errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "Another App with this API key and Bank already exists"})
                                End If
                            Case Else
                                If SessionBasket.Apps.Select("exchangeID =" & app.exchangeID & " and id <> " & app.id & " and apiKey = '" & app.apiKey & "'").Count > 0 Then
                                    output.errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "Another App with this API key and Bank already exists"})
                                ElseIf app.lockedType > 0 AndAlso SessionBasket.Apps.Select("exchangeID =" & app.exchangeID & " and id <> " & app.id & " and lockedType = " & app.lockedType).Count > 0 Then
                                    output.errors.Add(New DataItem With {.ID = "txtAPIkey", .Value = "Another App with this API key already setup as coin-exchange"})
                                End If
                        End Select

                    Case eAppType.DebitCard
                        If app.status = eStatus.NewAdded AndAlso String.IsNullOrEmpty(app.bankID) Then
                            output.errors.Add(New DataItem With {.ID = "cboBank", .Value = "Card is required"})
                        End If
                        If app.autoReplenish AndAlso (app.autoReplinishAmount = 0 OrElse app.autoReplinishMinTrigger = 0) Then
                            output.errors.Add(New DataItem With {.ID = "chkReplenish", .Value = "Auto Replenishment settings are missing"})
                        ElseIf app.autoReplenish AndAlso app.autoReplinishAmount < 10 Then
                            output.errors.Add(New DataItem With {.ID = "txtReplenishAmount", .Value = "Auto Replenish amount has be greater than $10"})
                        End If
                End Select
            End If
        End If

        If output.errors.Count = 0 AndAlso (output.authentication Is Nothing OrElse output.authentication.success) Then
            Dim extKey As String = ""
            Dim groupID As Integer = 0
            If app.status <> eStatus.Deleted AndAlso clearSecretKey Then
                Dim vault As New DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                Dim temp As IStorageKey = vault.AddString(app.secretKey)
                app.secretKey = temp.EncodedKey

                If app.id > 0 Then
                    Dim R As DataRow = SessionBasket.Apps.Select("id = " & app.id)(0)
                    extKey = R("SecretKeyID").ToString
                    If String.IsNullOrEmpty(extKey) = False Then
                        vault.RemoveData(New StorageKey(extKey))
                    End If
                End If
            ElseIf app.status = eStatus.Deleted Then
                Dim R As DataRow = SessionBasket.Apps.Select("id = " & app.id)(0)
                extKey = R("SecretKeyID").ToString
                groupID = R("groupID").ToString
            End If

            Dim isWyreCustomer = False
            If createWallet Then
                Dim newAccountName = app.name
                Dim createdWallets = New Dictionary(Of String, WalletBasket)()

                For Each coinView In app.coins
                    Dim coin = ActiveCustomer.AllCoins.FirstOrDefault(Function(x) String.Compare(coinView.coinCode, x.Value.CoinCode, True) = 0 AndAlso
                                                                              String.Compare(coinView.network, x.Value.Network, True) = 0).Value
                    If coin Is Nothing Then
                        output.errors.Add(New DataItem With {.ID = "critial", .Value = $"{coinView.coinCode} is not defined"})
                    End If

                    Dim newWallet As WalletBasket = Nothing
                    createdWallets.TryGetValue(coin.Network, newWallet)
                    If newWallet Is Nothing Then
                        Dim newWallets As List(Of WalletBasket) = Nothing
                        If app.coldStorageID <> "" Then
                            newWallets = WalletPoolMgr.GetColdWalletAsync(app.coldStorageID, app.network).GetAwaiter.GetResult()
                        Else
                            newWallets = WalletPoolMgr.GetWalletsV2Async(coin, ActiveCustomer).GetAwaiter.GetResult()
                        End If

                        newWallet = newWallets.First(Function(x) String.Compare(x.Wallet.network, coin.Network) = 0)

                        'we will get:
                        'w.Network = WYRE, w.Wallet.Network = ETH (for wyre)
                        'w.Network = ETH (for regular wallet)
                        newWallets.ForEach(Sub(x) createdWallets(x.Wallet.network) = x)
                    End If

                    If newWallet Is Nothing Then Continue For

                    isWyreCustomer = (newWallet.Provider = eNetworkProvider.Wyre)

                    app.id = -1
                    app.name = newAccountName & If(app.coins.Count > 1, $" {coin.CoinCode}", "")
                    app.bankID = newWallet.Address
                    app.bankName = coin.CoinCode
                    app.network = coin.Network 'target network ("ETH" for ex)
                    app.reserveWalletNetwork = newWallet.Network 'may be "WYRE" or target net
                    app.secretKey = newWallet.EncodedKey
                    app.ProviderData = newWallet.Wallet.walletData
                    app.provider = newWallet.Provider

                    SaveApp(app, groupID, balanceAdjustment, clearSecretKey, req.createAccount, newAccountName)
                Next
            Else
                SaveApp(app, groupID, balanceAdjustment, clearSecretKey, eAccountType.None, "")
            End If

            If isWyreCustomer Then
                Dim wcwSvc = Biz.Services.ServiceFactory.GetWyreCustomerWalletService()
                wcwSvc.ResetCache()
            End If

            If app.status <> eStatus.Deleted Then
                SessionBasket.Profiles = Nothing
                SessionBasket.DepositSchedule = Nothing
            End If

            SessionBasket.Apps = Nothing

            If app.status <> eStatus.Deleted Then
                Dim R As DataRow = SessionBasket.Apps.Select("id = " & app.id)(0)
                CheckAppAllowance(R)
            End If


            'If app.status = eStatus.Deleted AndAlso String.IsNullOrEmpty(extKey) = False Then
            '    Dim vault As New DataManager(Nothing) With {
            '        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
            '        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
            '        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            '    vault.RemoveData(New StorageKey(extKey))
            'End If

            If app.status = eStatus.NewAdded Then
                Dim Entity As String = ""
                Select Case app.type
                    Case eAppType.Exchange : Entity = "App"
                    Case eAppType.Wallet : Entity = "Storage Wallet"
                    Case eAppType.DebitCard : Entity = "Debit Card"
                    Case Else : Entity = "unknown"
                End Select
                Notifications.SendNewEntityNotification(Entity, app.name)
            ElseIf app.status = eStatus.Updated Then
                If app.type = eAppType.Wallet Then
                    For Each A In ActiveCustomer.Accounts.Where(Function(x) x.AppID = app.id)
                        If String.IsNullOrEmpty(app.secretKey) = False AndAlso A.PrivateKeyID = "" Then
                            A.PrivateKeyID = app.secretKey
                            SessionBasket.Visitor.IsDirty = True
                            SessionBasket.Visitor = SessionBasket.Visitor
                        End If
                    Next
                End If
            End If

            If req.createAccount AndAlso createWallet AndAlso app.coins.Count > 1 Then
                ActiveCustomer.GroupAccounts()

                SessionBasket.Visitor.IsDirty = True
                SessionBasket.Visitor = SessionBasket.Visitor
            End If

            If app.status <> eStatus.Deleted Then
                app.status = eStatus.Existing
            End If
        End If


        output.app = If(app.status <> eStatus.Deleted, app, Nothing)
        Dim res As HttpResponseMessage = Request.CreateResponse(If(output.errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Private Shared Function SaveTransferRule(Rule As appTransferRule) As appTransferRule
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        Dim DT As DataTable

        If Rule.fundAppGroupID > 0 AndAlso Rule.appGroupID = Rule.fundAppGroupID Then
            Throw New gsException("Source and destination cannot be the same")
        ElseIf Rule.Distributions IsNot Nothing AndAlso Rule.Distributions.Exists(Function(x) x.appGroupID = Rule.appGroupID) Then
            Throw New gsException("Source and distribution destination cannot be the same")
        End If

        Dim holdPayment As TransactionsApprovalRule = Nothing

        If Rule.id > 0 AndAlso Rule.status <> eStatus.Existing AndAlso Rule.status <> eStatus.Deleted Then
            Dim extRule = SessionBasket.TransferRules.FirstOrDefault(Function(x) x.id = Rule.id)

            'skip approval if changing anything on existing rule except isPause
            If extRule Is Nothing OrElse extRule.isPause = Rule.isPause Then
                holdPayment = SessionBasket.CustomerApprovalRule(ApprovalRule.eRuleType.TransferRule, Nothing, ApprovalRule.eRuleTransactionType.None, 0, 0)
            End If
        Else
            holdPayment = SessionBasket.CustomerApprovalRule(ApprovalRule.eRuleType.TransferRule, Nothing, ApprovalRule.eRuleTransactionType.None, 0, 0)
        End If

        Dim formatSettings As New Newtonsoft.Json.JsonSerializerSettings With {.DateFormatString = "yyyy-MM-dd HH:00"}
        Dim jsonTargets As String = Nothing
        If Rule.Distributions IsNot Nothing Then jsonTargets = Newtonsoft.Json.JsonConvert.SerializeObject(Rule.Distributions, formatSettings)
        params.Clear()
        params.Add(New SqlParameter("@id", Rule.id))
        params.Add(New SqlParameter("@invoiceLine", Rule.invoiceLine))
        If Rule.status = eStatus.Deleted Then
            params.Add(New SqlParameter("@appGroupID", 0))
        ElseIf Rule.status <> eStatus.Existing Then

            If holdPayment IsNot Nothing Then
                params.Add(New SqlParameter("@approveRuleId", holdPayment.Rule.ID))
            End If

            params.Add(New SqlParameter("@appGroupID", Rule.appGroupID))
            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
            params.Add(New SqlParameter("@minBalanceFiat", Rule.minBalanceFiat))
            params.Add(New SqlParameter("@maxBalanceFiat", Rule.maxBalanceFiat))
            params.Add(New SqlParameter("@transferAmountFiat", Rule.transferAmountFiat))
            If Rule.fundAppGroupID > 0 Then params.Add(New SqlParameter("@fundAppGroupID", Rule.fundAppGroupID))
            params.Add(New SqlParameter("@targets", jsonTargets))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@isPause", Rule.isPause))
            params.Add(New SqlParameter("@frequencyID", Rule.frequencyID))
            params.Add(New SqlParameter("@exchangeProviderAppID", Rule.exchangeProviderAppID))
        End If

        Try
            DT = DB.ExecuteDT(CN, "spSaveCustomerTransferRule", params.ToArray)
            If Rule.status = eStatus.NewAdded Then
                Rule.id = DT.Rows(0).Item("id")
                Rule.approveID = Common.ConvertInteger(DT.Rows(0).Item("approveID"))
                SessionBasket.GetTransactionApprovals(SessionBasket.CurrentVisitor.User.ID) = Nothing
            End If
            If Rule.status <> eStatus.Deleted Then
                Rule.status = eStatus.Existing
            End If
        Catch ex As Exception
            Throw
        Finally
            SessionBasket.TransferRules = Nothing
        End Try
        SessionBasket.Apps = Nothing

        Return Rule
    End Function

    Friend Shared Function SaveApp(app As App, groupID As Integer, balanceAdjustment As Boolean, clearSecretKey As Boolean, createAccountType As eAccountType, newAccountName As String) As App
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        Dim DT As DataTable = Nothing

        Dim holdPayment As TransactionsApprovalRule = SessionBasket.CustomerApprovalRule(ApprovalRule.eRuleType.Wallet, Nothing, ApprovalRule.eRuleTransactionType.None, 0, 0)


        If app.status <> eStatus.Existing OrElse app.id <= 0 Then
            params.Clear()

            'check permission again.  SaveApp may be called in chain from different functions
            Dim superUser As Boolean = SessionBasket.CurrentVisitor.User.SuperUser OrElse ActiveCustomer.MasterUserID = SessionBasket.CurrentVisitor.User.ID
            If superUser = False AndAlso ActiveCustomer.Permission.AllowAccounts = False AndAlso ActiveCustomer.Permission.AllowTransfer = False Then
                Throw New gsException("Saving App is restricted")
            End If

            'If app.autoReplenish AndAlso app.coldStorageID <> "" Then
            '    Throw New gsException("Cold storage wallt cannot be optimized for DeFi")
            'End If

            If holdPayment IsNot Nothing Then
                params.Add(New SqlParameter("@approveRuleId", holdPayment.Rule.ID))
            End If

            params.Add(New SqlParameter("@id", app.id))
            params.Add(New SqlParameter("@customerID", If(app.status = eStatus.Deleted, 0, ActiveCustomer.ID)))
            params.Add(New SqlParameter("@groupID", groupID))
            params.Add(New SqlParameter("@name", app.name))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            If app.exchangeID > 0 Then params.Add(New SqlParameter("@ExchangeID", app.exchangeID))
            If app.apiKey <> "" Then params.Add(New SqlParameter("@APIKey", app.apiKey))
            If String.IsNullOrEmpty(app.secretKey) = False Then params.Add(New SqlParameter("@SecretKeyID", app.secretKey))
            If app.bankID = "profile" Then
                params.Add(New SqlParameter("@BankID", ""))
            ElseIf app.bankID <> "" Then
                params.Add(New SqlParameter("@BankID", app.bankID))
            End If
            If app.bankName <> "" AndAlso app.bankName.Trim <> "" Then params.Add(New SqlParameter("@BankName", app.bankName))
            If app.network <> "" Then params.Add(New SqlParameter("@network", app.network))
            If app.wyreUserID <> "" Then params.Add(New SqlParameter("@wyreUserID", app.wyreUserID))
            'If Not String.IsNullOrEmpty(app.reserveWalletNetwork) Then params.Add(New SqlParameter("@reserveWalletNetwork", app.reserveWalletNetwork))
            If Not String.IsNullOrEmpty(app.ProviderData) Then params.Add(New SqlParameter("@ProviderData", app.ProviderData))
            params.Add(New SqlParameter("@providerId", app.provider))
            params.Add(New SqlParameter("@coldStorageID", app.coldStorageID))
            params.Add(New SqlParameter("@gasReplenishAppGroupID", app.gasReplenishAppGroupID))
            If app.coldStorageApproveBy > 0 Then params.Add(New SqlParameter("@coldStorageApproveBy", app.coldStorageApproveBy))
            If app.coldStorageID <> "" AndAlso app.mpcRecovery IsNot Nothing Then
                If app.mpcRecovery.available = True Then
                    Dim rows = SessionBasket.mpcRecoveryAdmins.Select($"active=1")

                    app.mpcRecovery.admin1ID = rows(0)("userid")
                    app.mpcRecovery.admin1Name = $"{rows(0)("fname").ToString} {rows(0)("lname").ToString}"
                    app.mpcRecovery.admin2ID = rows(1)("userid")
                    app.mpcRecovery.admin2Name = $"{rows(1)("fname").ToString} {rows(1)("lname").ToString}"
                End If
                Dim dataStr = ObjectMapper.Stringify(app.mpcRecovery)
                params.Add(New SqlParameter("@coldStorageData", dataStr))
            End If

            Select Case app.type
                Case eAppType.DebitCard
                    If app.cardExternalID <> "" Then params.Add(New SqlParameter("@cardExternalID", app.cardExternalID))
                    params.Add(New SqlParameter("@autoReplenish", app.autoReplenish))
                    params.Add(New SqlParameter("@autoReplinishMinTrigger", app.autoReplinishMinTrigger))
                    params.Add(New SqlParameter("@autoReplinishAmount", app.autoReplinishAmount))

                Case eAppType.Wallet
                    params.Add(New SqlParameter("@autoReplenish", app.autoReplenish))
                    params.Add(New SqlParameter("@recreateInterval", app.recreateInterval))

                    params.Add(New SqlParameter("@ClearGas", app.clearGas))
                    params.Add(New SqlParameter("@UseIntermediate", app.useIntermediate))
                    'params.Add(New SqlParameter("@forwardToGroupID", app.forwardToGroupID))

                    If app.bbWalletAddress <> "" Then params.Add(New SqlParameter("@bbwallet", app.bbWalletAddress))
                    If app.bbWalletSecretKey <> "" Then params.Add(New SqlParameter("@bbSecretKeyID", app.bbWalletSecretKey))

                    If app.status = eStatus.NewAdded AndAlso clearSecretKey Then
                        params.Add(New SqlParameter("@secretKeyExposedDate", Now))
                        params.Add(New SqlParameter("@secretKeyExposedBy", SessionBasket.CurrentVisitor.User.ID))
                    End If
                Case eAppType.Exchange
                    params.Add(New SqlParameter("@tag", app.tag))
            End Select

            If app.proxyID > 0 Then params.Add(New SqlParameter("@ProxyID", app.proxyID))

            If app.locked Then
                params.Add(New SqlParameter("@locked", 1))
                params.Add(New SqlParameter("@lockedType", app.lockedType))
            ElseIf app.type = eAppType.Exchange Then
                params.Add(New SqlParameter("@locked", 0))
                params.Add(New SqlParameter("@lockedType", 0))
            End If

            If balanceAdjustment Then
                Try
                    Dim coin = ActiveCustomer.Coin(app.bankName.ToUpper, app.network)
                    Dim Amount = Threading.Tasks.Task.Run(Async Function() CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(app.bankID, coin))).GetAwaiter.GetResult() / CDec(Math.Pow(10, coin.Decimals))
                    'Dim Amount = CDec(GlobalStaffingCrypto.Crypto.GetBalanceAsync(app.bankID, coin).GetAwaiter.GetResult) / CDec(Math.Pow(10, coin.Decimals))
                    If coin.isStableCoin Then
                        Amount = Math.Round(Amount, 2)
                    End If
                    If Amount > 0 Then
                        Dim amountFiat As Decimal = Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.ConvertAmountAsync(coin.CoinCode, ActiveCustomer.fiatCode, Amount)).GetAwaiter.GetResult
                        params.Add(New SqlParameter("@adjustedBalanceCoin", Amount))
                        params.Add(New SqlParameter("@adjustedBalanceFiat", amountFiat))
                    End If
                Catch ex As Exception
                    If ex.ToString.Contains("Ensure the value is valid for the abi type") OrElse ex.ToString.Contains("An error occurred while sending the request") Then
                        Throw New gsException("Wallet address is invalid")
                    Else
                        Throw
                    End If
                End Try
            End If

            Try
                DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
            Catch ex As Exception
                If ex.ToString.Contains("Profile exists from selected app") Then
                    Throw New gsException("This record can't be deleted because a profile is connected to it")
                ElseIf ex.ToString.Contains("Account exists from selected app") Then
                    Throw New gsException("This record can't be deleted because a account is connected to it")
                ElseIf ex.ToString.Contains("Recurring Deposit exists from selected app") Then
                    Throw New gsException("This record can't be deleted because a recurring deposit is connected to it")
                ElseIf ex.ToString.Contains("Account already exists") Then
                    Throw New gsException("Account already exists")
                Else
                    Throw
                End If
            End Try
        End If

        SessionBasket.Apps(ActiveCustomer.ID) = Nothing

        If app.id <= 0 Then
            app.id = DT.Rows(0).Item("id") 'refresh if new record
            app.groupID = DT.Rows(0).Item("groupID")
            app.approveID = Common.ConvertInteger(DT.Rows(0).Item("approveID"))

            If app.approveID > 0 Then
                SessionBasket.GetTransactionApprovals(SessionBasket.CurrentVisitor.User.ID) = Nothing
            End If
        End If

        If createAccountType <> eAccountType.None Then
            If app.id <= 0 Then
                Throw New gsException("Underliying app was not created")
            End If

            Dim accInput As New SaveAccountInput With {.data = New Account.AccountView3}
            accInput.data.id = -1
            accInput.data.status = eStatus.NewAdded
            accInput.data.type = createAccountType
            accInput.data.name = newAccountName
            accInput.data.appID = app.id
            accInput.data.plaidID = 0 ' app missing it. not supported
            accInput.data.favorite = True
            accInput.data.checkBalance = True

            accInput.App = app

            SaveAccount(New HttpRequestMessage, accInput, balanceAdjustment)
        End If

        Return app
    End Function

    Public Shared Function CreateWyreUser(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim ActiveUser As User = SessionBasket.CurrentVisitor.User

        Dim rows = SessionBasket.Apps.Select("exchangeID in (3) and isnull(bankName,'') = '' and name <> 'Generic Wire'")
        Dim appID As Integer = 0
        If rows.Count = 0 Then
            'no sendwyre app found. need to be created

            rows = SessionBasket.Apps.Select("exchangeID in (3) and isnull(bankName,'') = '' and name = 'Generic Wire'")
            If rows.Count = 0 Then
                If ActiveUser.ID <> ActiveCustomer.MasterUserID Then
                    Throw New gsException("Only account owner is able to create withdraw link")
                End If

                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim params As New List(Of SqlParameter)
                Dim DT As DataTable
                params.Add(New SqlParameter("@userID", ActiveUser.ID))
                DT = DB.ExecuteDT(CN, "spGetGenericWyreApp", params.ToArray)

                If DT.Rows.Count > 0 Then
                    rows = DT.Select("appID > 0 and name = 'Generic Wire' and customerID = " & ActiveCustomer.ID)
                    If rows.Count = 0 Then
                        'current customer doesn't have wyre user and must be added

                        rows = DT.Select("appID > 0 and name = 'Generic Wire'")
                        If rows.Count > 0 Then
                            'wyre user app already exists in another customer.  reuse the app
                            params.Clear()
                            params.Add(New SqlParameter("@id", -1))
                            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                            params.Add(New SqlParameter("@groupID", 0))
                            params.Add(New SqlParameter("@name", "Generic Wire"))
                            params.Add(New SqlParameter("@updateBy", ActiveUser.ID))
                            params.Add(New SqlParameter("@ExchangeID", ExchangeService.Exchange.SendWyre))
                            params.Add(New SqlParameter("@APIKey", rows(0)("apiKey")))
                            params.Add(New SqlParameter("@SecretKeyID", rows(0)("secretKeyID")))
                            params.Add(New SqlParameter("@wyreUserID", rows(0)("wyreUserID")))
                            params.Add(New SqlParameter("@locked", 1))
                            params.Add(New SqlParameter("@lockedType", eAppLockType.SystemAccount))

                            DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
                            appID = DT.Rows(0)("id")
                        Else
                            'user never had wyre user. create new
                            Dim kyc = SessionBasket.KYC(ActiveUser.KYCid)
                            If kyc.Dob < #1/1/1900# OrElse kyc.CountryCode = "" Then
                                Throw New gsException("KYC is required")
                            End If

                            Dim Theme = SessionBasket.CurrentTheme("")
                            Dim apiKey As String = Theme.masterWyreApiKey
                            Dim apiSecret As String = Theme.masterWyreApiSecret
                            Dim apiEnv As String = ConfigurationManager.AppSettings("MasterWyreEnv")

                            'apiEnv = "1"
                            'apiKey = "AK-RZVAU8H9-JPHT3ZAB-TGWTLQLC-YBGUL6BT"
                            'apiSecret = "SK-WUYQ24ZT-6GHBAGQM-ZPFWCFDN-263F2CF8"

                            Dim resp As WyreApi.Model.UserInfo = Nothing
                            Try
                                Dim fname = ActiveUser.Fname
                                If fname.Contains(" ") Then
                                    fname = ActiveUser.Fname.Split(" ")(0)
                                End If
                                Dim client = New WyreApi.ApiClient(apiKey, apiSecret, If(apiEnv = 0, WyreApi.Model.ApiEnvironment.Sandbox, WyreApi.Model.ApiEnvironment.Production))
                                Dim req = New WyreApi.Model.CreateUserRequest With {
                                    .Blockchains = New List(Of String) From {"BTC", "ETH"},
                                    .Scopes = New List(Of String) From {"TRANSFER", "ACH"},
                                    .Immediate = False,
                                    .Fields = New WyreApi.Model.UserFieldsList From {
                                        {"firstName", fname},
                                        {"lastName", ActiveUser.Lname},
                                        {"dateOfBirth", kyc.Dob.ToString("yyyy-MM-dd")},
                                        {"residenceAddress", New With
                                            {
                                                .Street1 = kyc.Address1,
                                                .Street2 = kyc.Address2,
                                                .City = kyc.City,
                                                .State = kyc.State,
                                                .PostalCode = kyc.PostalCode,
                                                .Country = kyc.CountryCode
                                            }
                                        }
                                        }
                                    }
                                '{"cellphone", ActiveUser.PhoneCountryCode & ActiveUser.Mobile},
                                '{"email", ActiveUser.Email},
                                '{"dateOfBirth", kyc.Dob.ToString("yyyy-MM-dd")}

                                resp = client.CreateUser(req).GetAwaiter.GetResult
                            Catch ex As Exception
                                Throw ex
                                'Debug.Print(ex.ToString)
                            End Try

                            Dim wyreUserId = resp.Id

                            Dim vault As New DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                            Dim temp As IStorageKey = vault.AddString(apiSecret)
                            Dim secretKeyID = temp.EncodedKey

                            params.Clear()
                            params.Add(New SqlParameter("@id", -1))
                            params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                            params.Add(New SqlParameter("@groupID", 0))
                            params.Add(New SqlParameter("@name", "Generic Wire"))
                            params.Add(New SqlParameter("@updateBy", ActiveUser.ID))
                            params.Add(New SqlParameter("@ExchangeID", ExchangeService.Exchange.SendWyre))
                            params.Add(New SqlParameter("@APIKey", apiKey))
                            params.Add(New SqlParameter("@SecretKeyID", secretKeyID))
                            params.Add(New SqlParameter("@wyreUserID", wyreUserId))
                            params.Add(New SqlParameter("@locked", 1))
                            params.Add(New SqlParameter("@lockedType", eAppLockType.SystemAccount))

                            DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
                            appID = DT.Rows(0).Item("id")
                        End If

                        SessionBasket.Profiles = Nothing
                        SessionBasket.DepositSchedule = Nothing
                        SessionBasket.Apps = Nothing
                    Else
                        appID = rows(0)("id")
                    End If
                Else
                    Throw New gsException("Only account owner with approved KYC is able to create withdraw link")
                End If
            Else
                appID = rows(0)("id")
            End If
        Else
            appID = rows(0)("id")
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        'Dim app = New App(SessionBasket.Apps.Select("id = " & appID)(0))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(SessionBasket.Apps.Select("exchangeID in (3) and isnull(bankName,'') = ''").Select(Function(x) New App(x)).ToList), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function WyreBankPaymentMethod(Request As HttpRequestMessage, req As WyreBankPaymentMethodInput) As HttpResponseMessage
        Dim errors As New List(Of DataItem)

        If req.beneficiaryType = 0 Then 'individual
            If String.IsNullOrEmpty(req.firstNameOnAccount) Then errors.Add(New DataItem With {.ID = "txtWireFirst", .Value = "First Name is required"})
            If String.IsNullOrEmpty(req.lastNameOnAccount) Then errors.Add(New DataItem With {.ID = "txtWireLast", .Value = "Last Name Is required"})
            If String.IsNullOrEmpty(req.beneficiaryPhoneNumber) Then errors.Add(New DataItem With {.ID = "txtWirePhone", .Value = "Phone is required"})
        Else ' corporate
            If String.IsNullOrEmpty(req.beneficiaryCompanyName) Then errors.Add(New DataItem With {.ID = "txtWireCompany", .Value = "Company is required"})
            If String.IsNullOrEmpty(req.beneficiaryEinTin) Then errors.Add(New DataItem With {.ID = "txtWireEIN", .Value = "EIN is required"})
            If String.IsNullOrEmpty(req.beneficiaryLandlineNumber) Then errors.Add(New DataItem With {.ID = "txtWireLandPhone", .Value = "Landline is required"})
            If String.IsNullOrEmpty(req.beneficiaryEmailAddress) Then errors.Add(New DataItem With {.ID = "txtWireEmail", .Value = "Email is required"})
        End If

        If String.IsNullOrEmpty(req.accountNumber) Then errors.Add(New DataItem With {.ID = "txtWireAccount", .Value = "Account # is required"})
        If String.IsNullOrEmpty(req.routingNumber) Then errors.Add(New DataItem With {.ID = "txtWireRouting", .Value = "Routing # is required"})

        If errors.Count = 0 Then
            'Dim ExchangeID As ExchangeService.Exchange = Val(ReqParams("cboExchange"))
            'If ExchangeID = ExchangeService.Exchange.SendWyreExternal Then
            '    Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            '    Dim list As New List(Of SqlParameter)

            '    list.Add(New SqlParameter("@appID", ReqParams("id")))
            '    list.Add(New SqlParameter("@BeneficiaryType", ReqParams("cboWireType")))
            '    list.Add(New SqlParameter("@FirstNameOnAccount", ReqParams("txtWireFirst")))
            '    list.Add(New SqlParameter("@LastNameOnAccount", ReqParams("txtWireLast")))
            '    list.Add(New SqlParameter("@BeneficiaryCompanyName", ReqParams("txtWireCompany")))
            '    list.Add(New SqlParameter("@Country", ReqParams("cboWireCountry")))
            '    list.Add(New SqlParameter("@BeneficiaryName", ReqParams("txtWireName")))
            '    list.Add(New SqlParameter("@BeneficiaryAddress", ReqParams("txtWireAddress")))
            '    list.Add(New SqlParameter("@BeneficiaryAddress2", ReqParams("txtWireAddress2")))
            '    list.Add(New SqlParameter("@BeneficiaryCity", ReqParams("txtWireCity")))
            '    list.Add(New SqlParameter("@BeneficiaryEinTin", ReqParams("txtWireEIN")))
            '    list.Add(New SqlParameter("@BeneficiaryPhoneNumber", ReqParams("txtWirePhone")))
            '    list.Add(New SqlParameter("@BeneficiaryLandlineNumber", ReqParams("txtWireLandPhone")))
            '    list.Add(New SqlParameter("@BeneficiaryEmailAddress", ReqParams("txtWireEmail")))
            '    list.Add(New SqlParameter("@Currency", ReqParams("cboWireCurrency")))
            '    list.Add(New SqlParameter("@AccountNumber", ReqParams("txtWireAccount")))
            '    list.Add(New SqlParameter("@RoutingNumber", ReqParams("txtWireRouting")))
            '    list.Add(New SqlParameter("@AccountType", ReqParams("cboWireAccount")))
            '    list.Add(New SqlParameter("@SwiftBic", ReqParams("txtWireSwift")))

            '    Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveWithdrawBank", list.ToArray)
            '    SessionBasket.ResetExchangeBankAccounts(ReqParams("id"))
            'Else 'sendwyre internal
            Dim secretKey As String
            If String.IsNullOrEmpty(req.secretKey) = False Then
                secretKey = req.secretKey
            Else
                Dim vault As New VaultClient.DataManager(Nothing) With {
                                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                Dim rows As DataRow() = SessionBasket.Apps.Select("id = " & req.appID)
                secretKey = vault.GetString(0, New VaultClient.StorageKey(rows(0)("secretKeyID")))
            End If

            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim r As New ExchangeService.CreatePaymentMethodRequest
            Dim p As New ExchangeService.BankPaymentMethodInfo
            r.PaymentMethod = p
            p.BeneficiaryType = req.beneficiaryType
            p.FirstNameOnAccount = req.firstNameOnAccount
            p.LastNameOnAccount = req.lastNameOnAccount
            p.BeneficiaryCompanyName = req.beneficiaryCompanyName
            p.Country = req.country
            p.BeneficiaryName = req.beneficiaryName
            p.BeneficiaryAddress = req.beneficiaryAddress
            p.BeneficiaryAddress2 = req.beneficiaryAddress2
            p.BeneficiaryCity = req.beneficiaryCity

            p.BeneficiaryEinTin = req.beneficiaryEinTin
            p.BeneficiaryPhoneNumber = req.beneficiaryPhoneNumber
            p.BeneficiaryLandlineNumber = req.beneficiaryLandlineNumber
            p.BeneficiaryEmailAddress = req.beneficiaryEmailAddress
            p.Currency = req.currency
            p.AccountNumber = req.accountNumber
            p.RoutingNumber = req.routingNumber
            p.AccountType = req.accountType
            p.SwiftBic = req.swiftBic

            Dim proxy As String = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, req.proxyID, True)

            r.Proxy = New ExchangeService.ProxyAccount With {.RawData = proxy}
            r.ExchangeAccount = New ExchangeService.ExchangeApi With {.ApiKey = req.apiKey, .ApiSecret = secretKey}

            client.CreateSendWyrePaymentMethod(r)
            SessionBasket.ResetExchangeBankAccounts(req.apiKey)
            ' End If
        End If

        Dim res As HttpResponseMessage = If(errors.Count > 0, Net.HttpStatusCode.Ambiguous, Request.CreateResponse(Net.HttpStatusCode.OK))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(errors), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function WalletExport(Request As HttpRequestMessage, req As WalletExportInput) As HttpResponseMessage
        Throw New gsException("Export is disabled")

        If req.authentication Is Nothing Then
            Throw New gsException("Authentication is missing")
        End If

        Dim output As New WalletExportResult

        Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "walletExport", 0, "Wallet Export", SMS:=siteCommon.eAuthenticateRequest.Force, Email:=siteCommon.eAuthenticateRequest.Force, Questions:=siteCommon.eAuthenticateRequest.Force)
        output.authentication = auth

        If auth.success Then
            Dim vault As New VaultClient.DataManager(Nothing) With {
                                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            Dim R As DataRow = SessionBasket.Apps.Select("id = " & req.id)(0)

            If R("bbWallet").ToString <> "" Then
                Throw New gsException("Sidechain wallets are not exportable")
            End If

            output.address = R("bankID").ToString
            output.key = vault.GetString(0, New VaultClient.StorageKey(R("secretKeyID")))

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            Dim DT As DataTable
            params.Add(New SqlParameter("@createdBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@typeID", 7))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@appID", R("id")))
            params.Add(New SqlParameter("@details", ""))
            params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
            params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
            DT = DB.ExecuteDT(CN, "spSaveEventLog", params.ToArray)

            params.Clear()
            params.Add(New SqlParameter("@id", req.id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@groupID", 0))
            params.Add(New SqlParameter("@secretKeyExposedDate", Now))
            params.Add(New SqlParameter("@secretKeyExposedBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
            DT = DB.ExecuteDT(CN, "spSaveCustomerApp", params.ToArray)
            SessionBasket.Apps(SessionBasket.CurrentVisitor.ActiveCustomer.ID) = Nothing
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getCoinBalances(Request As HttpRequestMessage) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim output As New List(Of coinBalance)

        For Each Acc In ActiveCustomer.Accounts
            Dim subjects As New List(Of Account)
            If Acc.subAccounts Is Nothing Then
                subjects.Add(Acc)
            Else
                subjects.AddRange(Acc.subAccounts)
            End If

            For Each A In subjects
                For Each C In A.Coins
                    Dim walletBalance = SessionBasket.AvailableFunds(ActiveCustomer.ID, A.Address, C.coinCode)
                    Dim availEscrow As Decimal

                    If walletBalance.availableCoin <= 0 Then
                        If A.Type <> eAccountType.IncomeWallet Then
                            Continue For
                        ElseIf A.Type = eAccountType.IncomeWallet Then
                            availEscrow = SessionBasket.AvailableFeeFunds(ActiveCustomer.ID).Value
                            If availEscrow <= 0 Then
                                Continue For
                            End If
                        End If
                    End If

                    Dim b As coinBalance = output.FirstOrDefault(Function(x) x.coinCode = C.coinCode AndAlso x.network = C.network)
                    If b Is Nothing Then
                        b = New coinBalance With {.coinCode = C.coinCode, .network = C.network, .appIDs = New List(Of Integer)}
                        output.Add(b)
                    End If

                    b.coinBalance += Math.Round(CDec(walletBalance.availableCoin), CryptoCoin.RoundingDigits(C.coinCode))
                    b.fiatBalance += walletBalance.availableFiat

                    If A.Type = eAccountType.IncomeWallet Then
                        b.coinBalance += availEscrow
                        b.fiatBalance += availEscrow
                    End If
                    b.appIDs.Add(A.AppID)
                Next
            Next

        Next

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getAppBalanceTimeline(Request As HttpRequestMessage, req As getAppBalanceTimelineInput) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        Dim DT As DataTable
        params.Add(New SqlParameter("@accountID", req.accountID))
        params.Add(New SqlParameter("@typeID", req.type))
        DT = DB.ExecuteDT(CN, "spGetCustomerAppBalanceTimeline", params.ToArray)

        Dim output As New getAppBalanceTimelineResult
        output.labels = DT.Select.Select(Function(x) x("dt").ToString).ToList
        output.fiatValues = DT.Select.Select(Function(x) Common.ConvertDecimal(x("amountFiat"))).ToList
        output.rateValues = DT.Select.Select(Function(x) Common.ConvertDecimal(x("coinRate"))).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function getTotalBalanceTimeline(Request As HttpRequestMessage, req As getTotalBalanceTimelineInput) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        Dim DT As DataTable
        params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
        If req.coinCodes?.Count > 0 Then
            params.Add(New SqlParameter("@coinCodes", Join(req.coinCodes.ToArray, ",")))
        End If
        If req.appGroupIDs?.Count > 0 Then
            params.Add(New SqlParameter("@appGroupIDs", Join(req.appGroupIDs.ToArray, ",")))
        End If
        params.Add(New SqlParameter("@typeID", req.type))
        DT = DB.ExecuteDT(CN, "spGetCustomerBalanceTimeline", params.ToArray)

        Dim output As New getTotalBalanceTimelineResult With {.coins = New List(Of getTotalBalanceTimelineResult.timeLineCoin)}
        If DT.Rows.Count > 0 Then
            output.labels = DT.Select.Select(Function(x) x("dt").ToString).Distinct.ToList
            Dim items = DT.Select("").Select(Function(x) New DataItem With {.ID = x("coinCode"), .Value = x("dt").ToString, .Value2 = x("amountFiat").ToString, .Value3 = x("amountCoin").ToString}).ToList
            For Each gr In items.GroupBy(Function(x) x.ID)
                Dim coin = New getTotalBalanceTimelineResult.timeLineCoin With {.coin = gr.Key}
                Dim temp = gr.ToList.Select(Function(x)
                                                Return New getTotalBalanceTimelineResult.timeLineCandle With {.label = x.Value, .amountCoin = x.Value3, .amountFiat = x.Value2}
                                            End Function).ToList
                coin.candles = temp

                coin.amountFiat = CDec(Task.Run(Async Function() Await GlobalStaffing.CoinRates.ConvertAmountAsync(coin.coin, ActiveCustomer.fiatCode, temp.Last.amountCoin)).GetAwaiter.GetResult())
                coin.amountCoin = temp.Last.amountCoin
                output.coins.Add(coin)
            Next

            Dim grT = output.coins.SelectMany(Function(x) x.candles).ToList.GroupBy(Function(x) x.label)
            Dim coinT = New getTotalBalanceTimelineResult.timeLineCoin With {.coin = "total"}
            coinT.candles = grT.ToList.Select(Function(x) New getTotalBalanceTimelineResult.timeLineCandle With {.label = x.Key, .amountFiat = x.Sum(Function(z) z.amountFiat)}).ToList
            coinT.amountCoin = coinT.candles.Last.amountCoin
            coinT.amountFiat = coinT.candles.Last.amountFiat
            output.coins.Add(coinT)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function


    Public Shared Function dustAccounts(Request As HttpRequestMessage, req As dustAccountsInput) As HttpResponseMessage
        If req.authentication Is Nothing Then
            Throw New gsException("Authentication is missing")
        End If
        If req.coins.FirstOrDefault(Function(x) String.IsNullOrEmpty(x.withdrawAddress)) IsNot Nothing Then
            Throw New gsException("Withdraw Address is required for all coins with existing balances")
        End If

        Dim output As New dustAccountsResult With {.errors = New List(Of DataItem)}

        Dim auth = restUsers.AuthenticationNeeded(Request, req.authentication, "dustAccounts", 0, "Authentication Needed")
        output.authentication = auth

        If output.errors.Count = 0 AndAlso output.authentication.success Then
            Dim list As New List(Of Object)

            For Each c In req.coins
                For Each app In c.appIDs
                    Dim x = New With {.appID = app, .address = c.withdrawAddress}
                    list.Add(x)
                Next
            Next

            Dim dataStr = Newtonsoft.Json.JsonConvert.SerializeObject(list)

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            Dim DT As DataTable
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@reason", req.reason))
            params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
            params.Add(New SqlParameter("@json", dataStr))
            DT = DB.ExecuteDT(CN, "spSaveCustomerClosingDetailsBulk", params.ToArray)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function CreateSpritzUser(request As HttpRequestMessage, req As CreateSpritzUserInput) As HttpResponseMessage
        Dim apiClient = Biz.ApiClientFactory.CreateSpritzApiClient(SessionBasket.CurrentTheme(""))
        Dim u As SpritzApiClient.CreateUserResponseDto
        If req.useExisting Then
            u = apiClient.ValidateKey(req.Email, req.otp.Trim).GetAwaiter().GetResult()
        Else
            u = apiClient.CreateUser(req.Email).GetAwaiter().GetResult()
        End If

        'here we must create CustomerApp and save u.ApiKey
        Dim data = New SpritzAccountData With {.id = u.UserId, .email = u.Email}
        Dim dataStr = ObjectMapper.Stringify(data)
        Dim app = New App With
        {
            .apiKey = u.ApiKey,
            .bankID = u.UserId,
            .name = $"Spritz {u.Email}",
            .bankName = $"Spritz {u.Email}",
            .provider = eNetworkProvider.Spritz,
            .ProviderData = dataStr,
            .status = eStatus.NewAdded,
            .type = eAppType.Spritz
        }

        If req.useExisting Then
            apiClient.SetApiKey(u.ApiKey)
            Dim v = apiClient.GetUserVerification().GetAwaiter().GetResult()
            Dim kycComplete = v.Identity.Status = Spritz.GraphQL.ModuleStatus.Active
            data.kycStatus = v.Identity.Status.ToString()
            data.kycComplete = kycComplete
            data.kycUrl = v.Identity.VerificationUrl

            If data.kycComplete Then
                dataStr = ObjectMapper.Stringify(data)
                app.providerSpritzData = data
                app.ProviderData = dataStr
                app.status = eStatus.Updated
            End If
        End If

        Dim ar = SaveApp(app, 0, False, False, eAccountType.None, "")

        If String.IsNullOrEmpty(data.kycUrl) Then
            apiClient.SetApiKey(u.ApiKey)
            Dim v = apiClient.GetUserVerification().GetAwaiter().GetResult()
            data.kycUrl = v.Identity.VerificationUrl
            dataStr = ObjectMapper.Stringify(data)
            app.ProviderData = dataStr
            app.status = eStatus.Updated
            SaveApp(app, 0, False, False, eAccountType.None, "")
        End If

        Dim output = New SaveAppResult()
        app.providerSpritzData = data
        output.app = app
        Return OK(request, output)
    End Function

    Public Shared Function RequestSpritzUserKey(request As HttpRequestMessage, req As RequestSpritzUserKeyInput) As HttpResponseMessage
        Dim apiClient = Biz.ApiClientFactory.CreateSpritzApiClient(SessionBasket.CurrentTheme(""))
        apiClient.RequestKey(req.email).GetAwaiter().GetResult()

        Return OK(request)
    End Function

    Public Shared Function RefreshSpritzUser(request As HttpRequestMessage, req As RefreshSpritzAccountInput) As HttpResponseMessage
        Dim app = SessionBasket.GetAppById(req.AppId)
        If app.providerSpritzData.kycComplete = True Then
            Return OK(request, New SaveAppResult With {.app = app})
        End If


        Dim apiClient = Biz.ApiClientFactory.CreateSpritzApiClient(SessionBasket.CurrentTheme(""), app.apiKey)
        Dim u = apiClient.GetCurrentUserAndVerification().GetAwaiter().GetResult()
        Dim kycComplete = u.Verification.Identity.Status = Spritz.GraphQL.ModuleStatus.Active
        Dim data = New SpritzAccountData With {.id = u.User.Id, .email = u.User.Email, .kycStatus = u.Verification.Identity.Status.ToString(), .kycComplete = kycComplete, .kycUrl = u.Verification.Identity.VerificationUrl}

        Dim dataStr = ObjectMapper.Stringify(data)
        app.providerSpritzData = data
        If data.kycComplete Then
            app.ProviderData = dataStr
            app.status = eStatus.Updated
            SaveApp(app, 0, False, False, eAccountType.None, "")
        End If

        Return OK(request, New SaveAppResult With {.app = app})
    End Function

    Public Shared Function GetGasBalance(request As HttpRequestMessage, req As GetGasBalanceInput) As HttpResponseMessage
        Dim output As New GetGasBalanceResult

        Dim delayMs = 10000
        Dim lock As New Object
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim Apps = SessionBasket.Apps
        Dim allTasks = New List(Of Task)


        For Each appID In req.appIDs
            Dim t = Threading.Tasks.Task.Run(Async Function()
                                                 Dim res = New GetGasBalanceResult.balance
                                                 Try
                                                     Dim app = Apps.Select($"id={appID}").Select(Function(x) New App(x)).FirstOrDefault
                                                     Dim coin As CryptoCoin = Nothing
                                                     If app.network = "ETH" Then
                                                         coin = New CryptoCoin With {.CoinCode = "ETH", .Network = "ETH", .Decimals = 18}
                                                     ElseIf app.network = "TRX" Then
                                                         coin = New CryptoCoin With {.CoinCode = "TRX", .Network = "TRX", .Decimals = 6}
                                                     End If

                                                     res.appID = appID
                                                     res.coinCode = app.bankName
                                                     res.network = app.network

                                                     SyncLock lock
                                                         output.balances.Add(res)
                                                     End SyncLock

                                                     If coin Is Nothing Then
                                                         Return res
                                                     End If

                                                     Dim Amount = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(app.bankID, coin)) / CDec(Math.Pow(10, coin.Decimals))

                                                     res.coinBalance = Amount
                                                     res.fiatBalance = CDec(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode, "USDC", Amount).ConfigureAwait(False))
                                                     res.success = True
                                                     res.status = "ok"
                                                 Catch ex As Exception
                                                     res.status = ex.Message
                                                 End Try

                                                 Return res
                                             End Function)
            allTasks.Add(t)
        Next

        Dim batch = Task.WhenAny(Task.WhenAll(allTasks), Task.Delay(delayMs))
        batch.GetAwaiter.GetResult()

        output.balances.ForEach(Sub(x)
                                    If x.status = "" AndAlso x.success = False Then
                                        x.status = "timeout"
                                    End If
                                End Sub)


        Return OK(request, output)
    End Function

    Friend Shared Function CheckAppAllowance(appRow As DataRow) As Boolean
        If SessionBasket.IsLocalAccess Then
            Return True
        End If

        Dim App As New App(appRow)

        If App.type = eAppType.Wallet AndAlso App.bbWallet = "" AndAlso App.coldStorageID = "" Then
            Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
            Dim ec As New ExchangeService.TokensExchangeServiceClient()
            Dim cCoin = ActiveCustomer.Coin(App.bankName, App.network)
            If cCoin.IsNative Then
                Return True 'allowance not needed for native coins
            End If
            Dim r = New ExchangeService.GetTokenAllowanceRequest With {.WalletAddress = App.bankID,
                                                                       .Coin = App.bankName,
                                                                       .Network = App.network}
            Dim res As ExchangeService.TokenAllowanceResponse = ec.GetTokenAllowance(r)
            Dim ExchangeTaskIds As New List(Of Integer)
            Dim action As String = ""
            If res.Allowances.Count > 0 AndAlso App.autoReplenish = False Then
                Dim secretkey = Common.GetVaultStringAsync(appRow("secretKeyID").ToString).GetAwaiter().GetResult()

                res.Allowances.ForEach(Sub(x)
                                           Dim rr = New ExchangeService.SetTokenAllowanceRequest With {.Addresses = New ExchangeService.AddressInfo() {New AddressInfo With {.Address = App.bankID, .Tag = "revoke"}},
                                                                                                       .Spender = x.Spender,
                                                                                                       .ExternalTaskId = $"{App.bankID}-{Now.ToString("ddMMyyyyhh")}",
                                                                                                       .Amount = New AssetAmount With {.Asset = New AssetInfo With {.Asset = GlobalStaffingCrypto.Crypto.CreateAssetInfo(cCoin).Asset, .ContractAddress = cCoin.ContractAddress}, .Amount = 0},
                                                                                                       .WalletFundsSource = New WalletAccount With {.Address = App.bankID, .Network = App.network, .PrivateKey = secretkey}
                                                                                                       }
                                           Dim res2 = ec.CreateAllowanceTask(rr)
                                           ExchangeTaskIds.Add(res2.ExchangeTaskId)
                                       End Sub)
                action = "revoke"
            ElseIf res.Allowances.Count = 0 AndAlso App.autoReplenish Then
                Dim secretkey = Common.GetVaultStringAsync(appRow("secretKeyID").ToString).GetAwaiter().GetResult()

                Dim rr = New ExchangeService.SetTokenAllowanceRequest With {.Addresses = New ExchangeService.AddressInfo() {New AddressInfo With {.Address = App.bankID, .Tag = "grant"}},
                                                                            .Spender = "routerV3Address",
                                                                            .ExternalTaskId = $"{App.bankID}-{Now.ToString("ddMMyyyyhh")}",
                                                                            .Amount = New AssetAmount With {.Asset = New AssetInfo With {.Asset = GlobalStaffingCrypto.Crypto.CreateAssetInfo(cCoin).Asset, .ContractAddress = cCoin.ContractAddress}, .Amount = 100000000},
                                                                            .WalletFundsSource = New WalletAccount With {.Address = App.bankID, .Network = App.network, .PrivateKey = secretkey}
                                                                            }
                Dim res2 = ec.CreateAllowanceTask(rr)
                ExchangeTaskIds.Add(res2.ExchangeTaskId)
                action = "grant"
            End If

            If ExchangeTaskIds.Count > 0 Then

                Dim Profile = SessionBasket.Profiles.Select("incomingTransfer=1", "id").Select(Function(x) New DestinationProfile(x))(0)

                For Each ExchangeTaskId In ExchangeTaskIds
                    Dim Params As New List(Of SqlParameter)

                    Params.Add(New SqlParameter("@id", 0))
                    Params.Add(New SqlParameter("@customerID", ActiveCustomer.ID))
                    Params.Add(New SqlParameter("@type", 9)) 'transfer
                    Params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                    Params.Add(New SqlParameter("@fromWallet", App.bankID))
                    Params.Add(New SqlParameter("@fromCoinCode", App.bankName))
                    Params.Add(New SqlParameter("@toWallet", App.bankID))
                    Params.Add(New SqlParameter("@toCoinCode", App.bankName))
                    Params.Add(New SqlParameter("@fromAmount", 1))
                    Params.Add(New SqlParameter("@toAmount", 1))
                    Params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Step7))
                    Params.Add(New SqlParameter("@confirmDate", Now))
                    Params.Add(New SqlParameter("@notes", "defi contract " & action))
                    Params.Add(New SqlParameter("@network", App.network))
                    Params.Add(New SqlParameter("@fromNetwork", App.network))
                    Params.Add(New SqlParameter("@exchangeTicketID", ExchangeTaskId))
                    Params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                    Params.Add(New SqlParameter("@fromAmountFiat", 1))
                    Params.Add(New SqlParameter("@toAmountFiat", 1))
                    Params.Add(New SqlParameter("@fromAmountFixed", 1))
                    Dim DT = Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(Params, False)
                Next
            End If
        End If

        Return True
    End Function

    Public Shared Function MapAppNftDeposit(Request As HttpRequestMessage, req As MapAppNftDepositInput) As HttpResponseMessage
        Dim app = SessionBasket.GetAppById(req.appID)
        Using client = New HttpClient
            Dim url = $"{restNFT.GetViaBtcServiceUrl()}/ViaBtcService/rest/UpdateWithdrawAddress"

            Dim fullPayloadObject = New With {
                .request = New With {
                    .ApiKey = "ZnYzX2JiYS5iaXRrZXJuQG91dGxvb2suY29tX3Mwaw==",
                    .NftId = req.package.id,
                    .WithdrawAddresses = {
                                        New With {
                                            .Coin = app.bankName,
                                            .Address = app.bankID
                                        }
                                    }.ToList()
                    }
            }

            Dim payload As String = Newtonsoft.Json.JsonConvert.SerializeObject(fullPayloadObject)

            Dim reqH = New HttpRequestMessage(HttpMethod.Post, url) With {
                                        .Content = New StringContent(payload, Text.Encoding.UTF8, "application/json")
                                    }

            Try
                Dim resH = System.Threading.Tasks.Task.Run(Async Function() Await client.SendAsync(reqH).ConfigureAwait(False)).GetAwaiter.GetResult
                Dim resstr = resH.Content.ReadAsStringAsync().GetAwaiter.GetResult
                If resstr.StartsWith("Errors") Then
                    Dim _msgService = Biz.Services.ServiceFactory.GetMessagesService()
                    _msgService.EnqueueMessage(eTelegramDestination.BbaAlerts, $"Error adding withdraw wallet - {resstr}")
                    Throw New Exception(resstr)
                End If
                If resH.IsSuccessStatusCode = False Then
                    Throw New Exception($"Error adding withdraw wallet - {resH.ReasonPhrase} [{resH.RequestMessage}]")
                End If
            Catch ex As Net.WebException
                Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
                Throw New Exception("Error while configuring pool withrawal address.", New Exception(sr.ReadToEnd))
            End Try
        End Using


        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim params As New List(Of SqlParameter)
        Dim DT As DataTable
        params.Add(New SqlParameter("@nftid", req.package.id))
        params.Add(New SqlParameter("@appid", req.appID))
        DT = DB.ExecuteDT(CN, "spSaveCustomerAppNftDeposit", params.ToArray)

        Dim activeCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim parentAcc = activeCustomer.Accounts.FirstOrDefault(Function(x) x.lockType = eAppLockType.NftStorage)
        If parentAcc IsNot Nothing Then
            Dim acc = activeCustomer.Accounts.FindtAccountByAppID(req.appID)

            acc.parentAccountID = parentAcc.ID
            acc.nftStorage = True
            acc.subAccount = True

            parentAcc.subAccounts.Add(acc)
            activeCustomer.Accounts.Remove(acc)

            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.CurrentVisitor
        End If
        SessionBasket.PoolPackages(activeCustomer.ID, 0) = Nothing


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function
End Class