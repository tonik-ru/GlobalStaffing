Imports System.Net.Http

Public Class restDeposit
    Public Shared Function GetWyreDeposits(Request As HttpRequestMessage, req As GetWyreDepositsInput) As HttpResponseMessage
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer

        Dim rows As DataRow()
        If req.appID > 0 Then
            rows = SessionBasket.Apps.Select("exchangeID = " & eExchangeType.SendWyre & " and name <> 'Generic Wire' and id = " & req.appID)
        Else
            rows = SessionBasket.Apps.Select("exchangeID = " & eExchangeType.SendWyre & " and name <> 'Generic Wire'")
        End If

        If rows.Count = 0 Then
            Throw New gsException("Wyre Account is required")
        End If

        Dim vault As New VaultClient.DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

        Dim secretKeyText = vault.GetString(0, New VaultClient.StorageKey(rows(0)("secretKeyID").ToString))
        Dim proxy As String = ""
        If rows(0)("proxyID").ToString <> "" Then
            proxy = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, Val(rows(0)("proxyID").ToString), True)
        End If
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim r As New ExchangeService.ListDepositsRequest With {
                .ExchangeInfo = New ExchangeService.ExchangeAccountAuth With {
                                        .Credentials = New ExchangeService.ExchangeApi With {
                                        .ApiKey = rows(0)("apiKey"),
                                        .ApiSecret = secretKeyText,
                                        .Email = rows(0)("tag").ToString},
                                .Exchange = ExchangeService.Exchange.SendWyre,
                                .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                                .Proxy = If(Not String.IsNullOrEmpty(proxy), New ExchangeService.ProxyAccount With {.RawData = proxy}, Nothing)},
                .StartPos = 0
                }
        Dim resp = ec.ListDeposits(r)

        If req.fromDt <= #1/1/2000# Then
            req.fromDt = Now.AddMonths(-2)
        End If

        Dim output As List(Of wyreDeposit) = Nothing
        output = resp.Data.Where(Function(x) x.CreatedAt > req.fromDt).
            Select(Function(x)
                       Return New wyreDeposit With {
                                                .amount = x.Amount,
                                                .createDate = x.CreatedAt,
                                                .id = x.Id,
                                                .sourceName = x.SourceName,
                                                .status = x.Status
                                                }
                   End Function).ToList

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveWyreDeposit(Request As HttpRequestMessage, req As SaveWyreDepositInput) As HttpResponseMessage
        Dim rows = SessionBasket.Apps.Select("exchangeID = " & eExchangeType.SendWyre & " and name <> 'Generic Wire' and id = " & req.appID)
        If rows.Count = 0 Then
            Throw New gsException("Wyre Account is required")
        End If
        If req.accountID = "" OrElse req.amount <= 0 Then
            Throw New gsException("Input is missing")
        End If

        Dim vault As New VaultClient.DataManager(Nothing) With {
                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}
        Dim secretKeyText = vault.GetString(0, New VaultClient.StorageKey(rows(0)("secretKeyID").ToString))
        Dim proxy As String = ""
        If rows(0)("proxyID").ToString <> "" Then
            proxy = SessionBasket.GetProxy(SessionBasket.CurrentVisitor.ActiveCustomer.ID, Val(rows(0)("proxyID").ToString), True)
        End If
        Dim ec As New ExchangeService.TokensExchangeServiceClient()
        Dim r As New ExchangeService.CreateDepositRequest With {
                .ExchangeInfo = New ExchangeService.ExchangeAccountAuth With {
                                        .Credentials = New ExchangeService.ExchangeApi With {
                                        .ApiKey = rows(0)("apiKey"),
                                        .ApiSecret = secretKeyText,
                                        .Email = rows(0)("tag").ToString},
                                .Exchange = ExchangeService.Exchange.SendWyre,
                                .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                                .Proxy = If(Not String.IsNullOrEmpty(proxy), New ExchangeService.ProxyAccount With {.RawData = proxy}, Nothing)},
                .Amount = req.amount,
                .Currency = ExchangeService.Asset.USD,
                .Message = req.message,
                .PaymentMethodId = req.accountID
                }
        Dim resp = ec.CreateSendWyreDeposit(r)

        Dim output As New SaveWyreDepositResult
        Dim temp As String

        output.amount = req.amount
        output.sourceName = resp.SourceName
        output.accountNumber = resp.WireDetails?.AccountNumber
        output.routingNumber = resp.WireDetails?.RoutingNumber

        temp = resp.WireDetails?.Instructions
        If Not String.IsNullOrEmpty(temp) Then
            output.instructions = Split(temp, vbLf).ToList
        End If
        temp = resp.WireDetails?.BankAddress
        If Not String.IsNullOrEmpty(temp) Then
            output.bankAddress = Split(temp, vbLf).ToList
        End If
        temp = resp.WireDetails?.BeneficiaryAddress
        If Not String.IsNullOrEmpty(temp) Then
            output.beneficiary = Split(temp, vbLf).ToList
        End If


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
End Class
