Imports System.Data.SqlClient
Imports System.Net.Http

Public Class restAccounts
    Public Shared Function getAccounts(Request As HttpRequestMessage, req As AccountsInput) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim output As List(Of Account.AccountView3) = Nothing

        If req.all Then
            output = ActiveCustomer.Accounts.Select(Function(x) New Account.AccountView3(x, Nothing)).ToList
        ElseIf req.dashboard Then
            output = ActiveCustomer.Accounts.Where(Function(x)
                                                       Select Case x.Type
                                                           Case eAccountType.IncomeWallet, eAccountType.InterestWalet, eAccountType.StorageWallet
                                                               Return True
                                                           Case Else
                                                               Return False
                                                       End Select
                                                   End Function).Select(Function(x) New Account.AccountView3(x, ActiveCustomer)).ToList
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveAccount(Request As HttpRequestMessage, req As SaveAccountInput) As HttpResponseMessage
        Dim errors As New List(Of DataItem)

        Dim DT As DataTable
        Dim W As Account
        Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer

        If req.data.status = eStatus.Invalid OrElse req.data.status = eStatus.Existing Then
            errors.Add(New DataItem With {.ID = "critical", .Value = "Status is not supported"})
        End If
        If req.data.id > 0 Then
            W = ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID = req.data.id)
        Else
            W = New Account
            W.ID = -1
            Select Case req.type
                Case eAccountType.StorageWallet, eAccountType.Exchange, eAccountType.DebitCard, eAccountType.Bank
                    W.Type = req.type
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
                If req.type = eAccountType.StorageWallet AndAlso req.data.appID > 0 AndAlso ActiveCustomer.Accounts.FirstOrDefault(Function(x) x.ID <> req.data.id AndAlso x.AppID = req.data.appID) IsNot Nothing Then
                    errors.Add(New DataItem With {.ID = "cboApp", .Value = "Another Account already mapped to this wallet"})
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
                If req.data.appID > 0 Then
                    Dim rows As DataRow() = SessionBasket.Apps.Select("id = " & req.data.appID)
                    W.Address = rows(0)("bankID").ToString
                    W.AutoInvest = req.data.autoInvest
                    W.AppID = req.data.appID
                    W.CoinCode = rows(0)("bankName").ToString
                    W.PrivateKeyID = rows(0)("secretKeyID").ToString
                    W.bbCoinCode = rows(0)("bbCoinCode").ToString
                    W.bbWallet = rows(0)("bbWallet").ToString
                    W.PlaidID = req.data.plaidID
                    exchangeID = Common.ConvertInteger(rows(0)("exchangeID"))
                End If
                W.ID = req.data.id
                W.Name = req.data.name
                W.Favorite = req.data.favorite
                W.CheckBalance = req.data.checkBalance
                If W.CoinCode = "" And exchangeID = eExchangeType.None Then
                    'W.CoinCode = "USDC"
                    Throw New Exception("Account CoinCode is missing")
                End If

                If req.data.status = eStatus.NewAdded Then
                    SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Add(W)

                    If req.type = eAccountType.StorageWallet Then
                        Dim C = SessionBasket.CurrentVisitor.ActiveCustomer.Coin(W.CoinCode, W.Network)
                        Dim temp As Decimal = CDec(Threading.Tasks.Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.Address, C)).GetAwaiter.GetResult())
                        Dim coinAmount As Decimal = temp / CDec(Math.Pow(10, C.Decimals))
                        Dim fiatAmount As Decimal = CoinRates.GetAmountFromCoinAsync(W.CoinCode, SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode, coinAmount).GetAwaiter.GetResult
                        SessionBasket.SetAvailableFunds(SessionBasket.CurrentVisitor.ActiveCustomer.ID, W.ID, W.Address, W.CoinCode, fiatAmount, coinAmount)
                    End If
                End If
            Else
                SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Remove(W)
            End If

            If req.data.status = eStatus.Deleted OrElse req.data.status = eStatus.NewAdded Then
                SessionBasket.Apps = Nothing
            End If

            SessionBasket.Visitor.IsDirty = True
            SessionBasket.Visitor = SessionBasket.Visitor
        End If

        Dim output As New SaveAccountResult
        output.errors = errors
        output.account = If(req.data.status <> eStatus.Deleted, req.data, Nothing)
        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getApps(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output As List(Of App)

        output = SessionBasket.Apps.Select.Select(Function(x) New App(x))
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getPlaids(Request As HttpRequestMessage, req As getPlaidsInput) As HttpResponseMessage
        Dim output As List(Of Plaid)
        If req.id = 0 Then
            output = SessionBasket.Plaids.Tables("Plaid").Select.Select(Function(x) New Plaid(x))
        Else
            output = SessionBasket.Plaids.Tables("Plaid").Select("id=" & req.id).Select(Function(x) New Plaid(x))
        End If
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getProxies(Request As HttpRequestMessage, req As GetProxiesInput) As HttpResponseMessage
        Dim output As List(Of Proxy)

        output = SessionBasket.ProxyZones(SessionBasket.CurrentVisitor.ActiveCustomer.ID).Select("proxyZoneId <> 1").Select(Function(x) New Proxy(x))
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function getBankAccount(Request As HttpRequestMessage, req As getBankAccountInput) As HttpResponseMessage
        Dim proxy As String = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, req.proxyID, True)

        Dim output = GetBankAccountsString(req.exchangeID, req.apiK, req.secretK, proxy, req.appID, "")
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


    '--------------------------------
    Private Shared Function GetBankAccountsString(ExchangeID As ExchangeService.Exchange, apiK As String, secretK As String, Proxy As String, ID As String, SelectedValue As String) As List(Of LookupItem)
        Dim output As New List(Of LookupItem)
        Dim secretKey As String = ""
        Dim list As List(Of DataItem) = Nothing
        If secretK <> "" Then
            secretKey = secretK
        ElseIf ID <> "" Then
            Dim rows As DataRow() = SessionBasket.Apps.Select("id = " & ID)
            If rows.Count > 0 Then
                secretKey = rows(0)("secretKeyID").ToString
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
End Class
