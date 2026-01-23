Imports System.Data.SqlClient
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports Microsoft.Ajax.Utilities

Public Class restBilling
    Public Shared Function GetTransactionFees(Request As HttpRequestMessage, req As GetTransactionFeesInput) As HttpResponseMessage
        Dim ActiveCustomer As Customer
        If req IsNot Nothing AndAlso req.customerID > 0 Then
            If Not SessionBasket.CurrentVisitor.ActiveCustomer.IsMasterCustomer OrElse Not Request.GetRequestContext.Principal.IsInRole("master") Then
                Throw New gsException("Not allowed")
            End If

            ActiveCustomer = New Customer(req.customerID)
        Else
            ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactionFees", New SqlClient.SqlParameter() {
                                            New SqlClient.SqlParameter("@customerID", ActiveCustomer.ID),
                                            New SqlClient.SqlParameter("@fromDt", Today.AddMonths(-10))})


        Dim output As New GetTransactionFeesResult
        output.transactions = DT.Select.Take(40).Select(Function(x) New TransactionFee() With {.type = x("type").ToString,
            .transactionID = Common.ConvertInteger(x("transactionID")),
            .amount = Common.ConvertDecimal(x("amount")),
            .createDate = Common.ConvertDate(x("createDate")),
            .description = x("description").ToString,
            .name = x("name").ToString,
            .transAmount = Common.ConvertDecimal(x("transAmount"))}).ToList

        output.feeReplenishAmount = ActiveCustomer.feeReplenishAmount

        output.terms = New List(Of LookupItem)
        output.terms.Add(New LookupItem With {.ID = "Base Transaction Fee", .Value = ActiveCustomer.ExchangeFee & "%"})
        output.terms.Add(New LookupItem With {.ID = "Wallet To Wallet in same currency", .Value = FeeDescription(ActiveCustomer.feeWalletType, ActiveCustomer.feeWallet, ActiveCustomer.feeWalletMin, ActiveCustomer.feeWalletMax)})
        output.terms.Add(New LookupItem With {.ID = "Other Exchange Operations", .Value = FeeDescription(ActiveCustomer.feeExchangeType, ActiveCustomer.feeExchange, ActiveCustomer.feeExchangeMin, ActiveCustomer.feeExchangeMax)})
        output.terms.Add(New LookupItem With {.ID = "Anonymous", .Value = FeeDescription(ActiveCustomer.feeAnonymousType, ActiveCustomer.feeAnonymous, ActiveCustomer.feeAnonymousMin, ActiveCustomer.feeAnonymousMax)})
        output.terms.Add(New LookupItem With {.ID = "Debit / Gift Cards", .Value = FeeDescription(ActiveCustomer.feeCardType, ActiveCustomer.feeCard, 0, 0)})
        output.terms.Add(New LookupItem With {.ID = "FIAT Withdrawal Coinbase", .Value = FeeDescription(ActiveCustomer.feeWithdrawCBType, ActiveCustomer.feeWithdrawCB, ActiveCustomer.feeWithdrawCBMin, ActiveCustomer.feeWithdrawCBMax)})
        output.terms.Add(New LookupItem With {.ID = "FIAT Withdrawal SendWyre (USD)", .Value = FeeDescription(ActiveCustomer.feeWithdrawSWusdcType, ActiveCustomer.feeWithdrawSWusdc, ActiveCustomer.feeWithdrawSWusdcMin, ActiveCustomer.feeWithdrawSWusdcMax)})
        output.terms.Add(New LookupItem With {.ID = "FIAT Withdrawal SendWyre (USD)", .Value = FeeDescription(ActiveCustomer.feeWithdrawSWothType, ActiveCustomer.feeWithdrawSWoth, ActiveCustomer.feeWithdrawSWothMin, ActiveCustomer.feeWithdrawSWothMax)})

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetTransactionFeeDetails(Request As HttpRequestMessage, ID As Integer) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@transactionID", ID))
        Dim DS As DataSet = DB.ExecuteDS(CN, "spGetTransactionFeeDetails", params.ToArray)
        DS.Tables(0).TableName = "info"
        DS.Tables(1).TableName = "fees"
        DS.Tables(2).TableName = "transactions"

        Dim output As New GetTransactionFeeDetailsResult
        output.fromAmount = DS.Tables("info").Rows(0)("fromAmountFiat")
        output.toAmount = DS.Tables("info").Rows(0)("toAmountFiat")
        output.fee = Math.Abs(DS.Tables("info").Rows(0)("serviceFee"))
        output.withdrawLoss = DS.Tables("info").Rows(0)("withdrawLoss")

        output.fees = New List(Of TransactionFeeDetail)
        output.transactions = New List(Of TransactionFeeDetail)

        If DS.Tables("info").Rows.Count > 0 AndAlso DS.Tables("info").Rows(0)("serviceFee") <> 0 Then
            output.transactions.Add(New TransactionFeeDetail With {.Type = "Service Fee", .Cost = Math.Abs(DS.Tables("info").Rows(0)("serviceFee"))})
        End If

        If DS.Tables("transactions").Rows.Count > 0 Then
            output.transactions.AddRange(DS.Tables("transactions").Rows.Cast(Of DataRow).Select(Function(x)
                                                                                                    Dim type As String
                                                                                                    If x("isGas") Then : type = "Gas"
                                                                                                    ElseIf Val(x("intermediateID").ToString) > 0 Then : type = "Proxy Transfer"
                                                                                                    ElseIf x("groupID").ToString <> "" Then : type = "Coin Exchange"
                                                                                                    Else : type = "Network Transfer"
                                                                                                    End If

                                                                                                    Return New TransactionFeeDetail With {.Type = type,
                                                                                                        .Cost = Math.Abs(Val(x("gasFiat").ToString)),
                                                                                                        .From = Left(x("fromWallet").ToString, 4) & "..." & Right(x("fromWallet").ToString, 4),
                                                                                                        .[To] = Left(x("toWallet").ToString, 4) & "..." & Right(x("toWallet").ToString, 4)}
                                                                                                End Function))
        End If

        If DS.Tables("fees").Rows.Count > 0 Then
            output.fees.AddRange(DS.Tables("fees").Rows.Cast(Of DataRow).Select(Function(x)
                                                                                    Dim type As String
                                                                                    Select Case x("typeID")
                                                                                        Case 1 : type = "Transaction Cost"
                                                                                        Case 2 : type = "Exchange"
                                                                                        Case 3 : type = "Withdrawal"
                                                                                        Case 4 : type = "Replenishment"
                                                                                        Case 5 : type = If(x("amount") < 0, "Reserve Used", "Refund")
                                                                                        Case Else : type = "unknown"
                                                                                    End Select

                                                                                    Return New TransactionFeeDetail With {.Type = type,
                                                                                                                                    .Cost = Math.Abs(Val(x("amount")))}
                                                                                End Function))
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function SaveReplenishAmount(Request As HttpRequestMessage, newAmount As Decimal) As HttpResponseMessage
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
        params.Add(New SqlParameter("@feeReplenishAmount", newAmount))
        params.Add(New SqlParameter("@updateBy", SessionBasket.CurrentVisitor.User.ID))
        params.Add(New SqlParameter("@versionStamp", SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp))
        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveCustomer", params.ToArray)

        SessionBasket.CurrentVisitor.ActiveCustomer.TimeStamp = DT.Rows(0).Item("timeStamp")
        SessionBasket.CurrentVisitor.ActiveCustomer.feeReplenishAmount = newAmount
        SessionBasket.Visitor.IsDirty = True
        SessionBasket.Visitor = SessionBasket.Visitor

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        Return res
    End Function

    Public Shared Function ReplenishFeeAccount(Request As HttpRequestMessage, req As ReplenishFeeAccountInput) As HttpResponseMessage
        Dim Customer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim Account As Account = Nothing

        Dim errors As New List(Of DataItem)

        If req.fromAccountID > 0 Then
            Account = Customer.Accounts.FindAccount(req.fromAccountID)
        ElseIf Customer.allowLevel2 Then
            Account = Customer.EntryWallet
        Else
            errors.Add(New DataItem With {.ID = "chkFund", .Value = "Source Account is required"})
        End If

        Dim toCoinCode As String
        Dim fromAmount As Decimal
        Dim toWallet As String
        Dim network As String = "ETH"
        If req.dedicatedGasWallet <> "" Then
            toWallet = req.dedicatedGasWallet
            toCoinCode = "ETH"
            fromAmount = Threading.Tasks.Task.Run(Async Function() Await CoinRates.ConvertAmountAsync("USDC", toCoinCode, req.replenishAmount)).GetAwaiter.GetResult()
        Else
            toWallet = Customer.FeeServiceWallet
            toCoinCode = "USDC"
            fromAmount = req.replenishAmount
        End If


        If errors.Count = 0 Then
            If fromAmount <= 0 Then errors.Add(New DataItem With {.ID = "chkFund", .Value = "Amount Missing"})
            If SessionBasket.CheckAvailableFunds(Customer, Account, fromAmount, 0, True) < 0 Then
                errors.Add(New DataItem With {.ID = "chkFund", .Value = "Not enough funds to proceed"})
            End If
        End If


        If errors.Count = 0 Then
            Try
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

                Dim profileID As Integer = SessionBasket.Profiles.Select("incomingTransfer = 1 and locked = 1")(0)("id")
                Dim params As List(Of SqlParameter)
                params = New List(Of SqlParameter)

                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", Customer.ID))
                params.Add(New SqlParameter("@fromWallet", Account.Address))
                params.Add(New SqlParameter("@toWallet", toWallet))
                params.Add(New SqlParameter("@toCoinCode", toCoinCode))
                params.Add(New SqlParameter("@network", network))
                params.Add(New SqlParameter("@fromCoinCode", Account.CoinCode))
                params.Add(New SqlParameter("@fromAmount", fromAmount))
                params.Add(New SqlParameter("@fromAmountFiat", req.replenishAmount))
                params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.ServiceReplenish))
                If Account.isColdStorage Then
                    params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.mpcSign))
                Else
                    params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                End If
                params.Add(New SqlParameter("@confirmDate", Now))
                params.Add(New SqlParameter("@createBy", SessionBasket.CurrentVisitor.User.ID))
                params.Add(New SqlParameter("@dangerScore", SessionBasket.CurrentVisitor.DangerMgr.DangerScore))
                params.Add(New SqlParameter("@dangerScoreReason", SessionBasket.CurrentVisitor.DangerMgr.DangerScoreIDs))
                params.Add(New SqlParameter("@fromNetwork", network))
                params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
                params.Add(New SqlParameter("@destinationProfileID", profileID))

                If Account.IsBB Then
                    params.Add(New SqlParameter("@fromWalletBB", Account.bbWallet))
                End If
                Dim bbW = SessionBasket.AppBB(Customer.FeeServiceWallet, "USDC")
                If bbW IsNot Nothing Then
                    params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
                End If
                Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDT(params, False)
            Catch ex As Exception
                errors.Add(New DataItem With {.ID = "critical", .Value = ex.Message})
            End Try
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(If(errors.Count = 0, Net.HttpStatusCode.OK, Net.HttpStatusCode.Ambiguous))
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(errors), Encoding.UTF8, "application/json")
        Return res
    End Function



    '-----------------
    Private Shared Function FeeDescription(Type As eFeeType, Amount As Decimal, Min As Decimal, Max As Decimal) As String
        Dim output As String = ""
        Select Case Type
            Case eFeeType.None
                output = LabelMgr.GetText(LabelMgr.eType.Label, "Gas Price")
            Case eFeeType.Free
                output = LabelMgr.GetText(LabelMgr.eType.Label, "Free")
            Case eFeeType.GlossBased
                output = Amount & LabelMgr.GetText(LabelMgr.eType.Label, "% from transaction amount")
            Case eFeeType.Flat
                output = FormatCurrency(Amount) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "per transaction")
            Case eFeeType.CostBased
                output = LabelMgr.GetText(LabelMgr.eType.Label, "Blockchain cost")
        End Select
        If Min > 0 AndAlso Max > 0 Then
            If Min = Max Then
                output &= " " & FormatCurrency(Min)
            Else
                output &= " " & LabelMgr.GetText(LabelMgr.eType.Label, "with minimum of") & " " & FormatCurrency(Min) & " " & LabelMgr.GetText(LabelMgr.eType.Label, "and capped at") & " " & FormatCurrency(Max)
            End If
        ElseIf Min > 0 Then
            output &= " " & LabelMgr.GetText(LabelMgr.eType.Label, "with minimum of") & " " & FormatCurrency(Min)
        ElseIf Max > 0 Then
            output &= " " & LabelMgr.GetText(LabelMgr.eType.Label, "with cap of") & " " & FormatCurrency(Max)
        End If

        Return output
    End Function
End Class
