Option Strict On
Imports System.CodeDom
Imports System.Data.SqlClient
Imports System.Runtime.InteropServices
Imports System.Runtime.InteropServices.ComTypes
Imports System.Threading
Imports System.Web
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports Microsoft.Win32.SafeHandles

<WorkingPeriod(15)>
Public Class TransferRuleHandler
    Inherits CommonHandlerBase

    Private Shared lastRan As DateTime = DateTime.MinValue
    Private Shared runSync As New SemaphoreSlim(1, 1)

    Protected Overrides Async Function RunAsync() As Task
        If Not runSync.Wait(0) Then Return
        Try

            If lastRan.AddMinutes(5) > Now Then
                Return
            End If

            Dim runAgain As Boolean = False

            Dim params As New List(Of SqlParameter)
            'params.Add(New SqlParameter("@ruleid", 225))

            Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomerTransferRules", params.ToArray)
            DS.Tables(0).TableName = "rule"
            DS.Tables(1).TableName = "target"
            DS.Relations.Add(New DataRelation("targets", DS.Tables("rule").Columns("id"), DS.Tables("target").Columns("ruleID")))

            Dim rules = DS.Tables("rule").Select().Select(Function(r) New appTransferRule(r)).ToList

            For Each rule In rules
                If rule.isPause OrElse rule.approveDate = DateTime.MinValue Then
                    Await MarkRuleChecked(rule, True)
                    Continue For
                End If
                If rule.isBillPay Then
                    If Now.Hour >= 21 OrElse Now.Hour <= 3 Then
                        Continue For 'don't process between 10pm and 3am.. NftFeeHandler is not processing fees because viaBTC stats might not be ready yet. income may land earlier than expected
                    End If
                End If
                If rule.isTimeToRun = False Then
                    Await MarkRuleChecked(rule, True)
                    Continue For
                End If


                Dim monitoredApp As CustomerApp = Nothing
                Dim fundApp As CustomerApp = Nothing
                Dim fundProfile As DestinationProfile = Nothing
                Dim outAmountUSD As Decimal = 0
                Dim outAmountCoin As Decimal = 0
                Dim inAmountUSD As Decimal = 0
                Dim inAmountCoin As Decimal = 0
                Dim transactionID As Integer = 0
                monitoredApp = SessionBasket.Apps(rule.customerID).Select($"id={rule.appID}").Select(Function(x) New CustomerApp(x, "")).FirstOrDefault

                Dim monitoredCoin As CryptoCoin
                Try
                    monitoredCoin = (Await GetCoinList().ConfigureAwait(False)).FindCoin(monitoredApp.bankName, monitoredApp.Network)
                    If monitoredCoin Is Nothing Then
                        Continue For
                    End If

                    If String.IsNullOrEmpty(monitoredApp.bbWallet) = False Then
                        monitoredCoin = (Await GetCoinList().ConfigureAwait(False)).FindCoin(monitoredCoin.bbCoinCode, "BB")
                    End If
                Catch ex As Exception
                    Throw New Exception($"Error getting coin [{monitoredApp.bankName}]:[{monitoredApp.Network}] for appID:{monitoredApp?.ID}", ex)
                End Try

                Dim availableBalance As Decimal
                Dim availableBalanceFiat As Decimal
                Dim amountOverride As Boolean = False

                Try
                    availableBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(monitoredCoin.isBBNetwork, monitoredApp.bbWallet, monitoredApp.bankID), monitoredCoin)) / CDec(Math.Pow(10, monitoredCoin.Decimals))
                    availableBalanceFiat = Await GlobalStaffing.CoinRates.ConvertAmountAsync(monitoredCoin.CoinCode, "USD", availableBalance)
                Catch ex As Exception
                    Throw New Exception($"Error getting rates [{monitoredApp.bankName}]:[{monitoredApp.Network}] for appID:{monitoredApp?.ID}  (ruleid: {rule.id })", ex)
                End Try

                If rule.typeID <> appTransferRule.eRuleType.MaintainBalance AndAlso rule.maxBalanceFiat < availableBalanceFiat Then
                    If rule.transferAmountFiat > 0 Then
                        If rule.transferAmountFiat <= availableBalanceFiat Then
                            outAmountUSD = rule.transferAmountFiat
                            outAmountCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", monitoredCoin.CoinCode, outAmountUSD)

                            If outAmountUSD * 2 < availableBalanceFiat Then
                                amountOverride = True
                            End If
                        End If
                    ElseIf rule.maxBalanceFiat = 0 Then
                        outAmountUSD = availableBalanceFiat
                        outAmountCoin = availableBalance
                    Else
                        outAmountUSD = Math.Floor(availableBalanceFiat - rule.maxBalanceFiat)
                        outAmountCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", monitoredCoin.CoinCode, outAmountUSD)
                    End If
                End If

                If rule.typeID = appTransferRule.eRuleType.MaintainBalance AndAlso rule.fundAppGroupID > 0 AndAlso rule.minBalanceFiat > availableBalanceFiat Then
                    If rule.transferAmountFiat > 0 Then
                        inAmountUSD = rule.transferAmountFiat
                        inAmountCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", monitoredCoin.CoinCode, inAmountUSD)
                    Else
                        inAmountUSD = Math.Ceiling(rule.minBalanceFiat - availableBalanceFiat)
                        inAmountCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", monitoredCoin.CoinCode, inAmountUSD)
                    End If
                End If

                If inAmountUSD <= 0 AndAlso outAmountUSD <= 5 Then
                    Await MarkRuleChecked(rule, False)
                    Continue For
                End If



                If outAmountUSD > 0 Then
                    For Each D In rule.Distributions
                        fundApp = Nothing
                        fundProfile = Nothing
                        Dim destinationWallet As String = ""
                        Dim amountUSD As Decimal = 0
                        Dim amountCoin As Decimal = 0
                        If D.percentage = 100 Then
                            amountUSD = outAmountUSD
                            amountCoin = outAmountCoin
                        Else
                            amountUSD = outAmountUSD * D.percentage / 100
                            amountCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", monitoredCoin.CoinCode, Math.Floor(amountUSD * 10000) / 10000)
                        End If

                        If D.appGroupID > 0 Then
                            fundApp = SessionBasket.Apps(rule.customerID).Select($"groupID={D.appGroupID}").Select(Function(x) New CustomerApp(x, "")).FirstOrDefault
                            destinationWallet = fundApp.bankID

                            fundProfile = (Await SessionBasket.ProfilesForCustomerAsync(rule.customerID)).Tables(0).Select("incomingTransfer = 1 and locked = 1").Select(Function(x) New DestinationProfile(x)).FirstOrDefault
                        ElseIf D.profileID > 0 Then
                            fundProfile = (Await SessionBasket.ProfilesForCustomerAsync(rule.customerID)).Tables(0).Select($"id={D.profileID }").Select(Function(x) New DestinationProfile(x)).FirstOrDefault
                            destinationWallet = fundProfile.toAddress
                        End If

                        If amountUSD > 10 Then
                            'convert maximum 10k USD value at a time
                            If amountUSD > restTransactions.largeAmountLimit _
                            AndAlso fundApp IsNot Nothing _
                            AndAlso (String.IsNullOrEmpty(monitoredApp.bbWallet) = False OrElse String.IsNullOrEmpty(fundApp.bbWallet) = False) _
                            AndAlso (fundApp.bankName.ToUpper & fundApp.Network.ToUpper <> monitoredApp.bankName.ToUpper & monitoredApp.Network.ToUpper) Then

                                amountUSD = restTransactions.largeAmountLimit
                                amountCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", monitoredCoin.CoinCode, amountUSD).ConfigureAwait(False)
                                amountOverride = True
                            End If

                            params = New List(Of SqlParameter)
                            params.Add(New SqlParameter("@id", -1))
                            params.Add(New SqlParameter("@customerID", rule.customerID))
                            If fundApp IsNot Nothing Then
                                params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Transfer))
                            Else
                                params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor))
                            End If
                            params.Add(New SqlParameter("@destinationProfileID", fundProfile.ID))
                            params.Add(New SqlParameter("@fromWallet", monitoredApp.bankID))
                            If String.IsNullOrEmpty(monitoredApp.bbWallet) = False Then
                                params.Add(New SqlParameter("@fromWalletBB", monitoredApp.bbWallet))
                            End If
                            Dim toCoinCode As String
                            If fundApp IsNot Nothing Then
                                params.Add(New SqlParameter("@toWallet", fundApp.bankID))
                                If String.IsNullOrEmpty(fundApp.bbWallet) = False Then
                                    params.Add(New SqlParameter("@toWalletBB", fundApp.bbWallet))
                                End If
                                params.Add(New SqlParameter("@toCoinCode", fundApp.bankName))
                                params.Add(New SqlParameter("@network", fundApp.Network))

                                toCoinCode = fundApp.bankName.ToUpper
                            Else
                                params.Add(New SqlParameter("@toWallet", fundProfile.toAddress))
                                params.Add(New SqlParameter("@toCoinCode", fundProfile.toCoinCode))
                                params.Add(New SqlParameter("@network", fundProfile.PreferredNetwork))
                                toCoinCode = fundProfile.toCoinCode.ToUpper
                            End If
                            params.Add(New SqlParameter("@fromCoinCode", monitoredApp.bankName.ToUpper))
                            params.Add(New SqlParameter("@fromAmountFiat", amountUSD))
                            params.Add(New SqlParameter("@fromAmount", amountCoin))
                            params.Add(New SqlParameter("@toAmountFiat", amountUSD))
                            params.Add(New SqlParameter("@fromAmountFixed", DBNull.Value))
                            params.Add(New SqlParameter("@fromNetwork", monitoredApp.Network))
                            If monitoredApp.bankName.ToUpper <> toCoinCode Then
                                If rule.exchangeProviderAppID > 0 Then
                                    params.Add(New SqlParameter("@exchangeProviderAppID", rule.exchangeProviderAppID))
                                    params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.UserExchange))
                                ElseIf rule.exchangeProviderDefaultAppID > 0 Then
                                    params.Add(New SqlParameter("@exchangeProviderAppID", rule.exchangeProviderDefaultAppID))
                                    params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.UserExchange))
                                ElseIf rule.allowSystemExchange Then
                                    params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.SystemExchange))
                                Else
                                    params.Add(New SqlParameter("@exchangeProviderType", eExchangeProviderType.Defi))
                                End If
                            End If

                            If monitoredApp.ColdStorageID <> "" Then
                                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.mpcSign))
                            Else
                                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                            End If
                            params.Add(New SqlParameter("@confirmDate", Now))
                            params.Add(New SqlParameter("@createBy", DBNull.Value))
                            params.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Immediate))
                            params.Add(New SqlParameter("@notes", "auto transfer rule: " & rule.id))

                            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", params.ToArray).ConfigureAwait(False)
                            transactionID = GlobalStaffing.Common.ConvertInteger(DT.Rows(0).Item("id"))

                            If rule.invoiceLine <> "" Then
                                Await MakeInvoice(rule.customerID, fundProfile.addressID, transactionID, rule.invoiceLine, amountUSD)
                            End If
                        End If
                    Next
                End If




                If inAmountUSD > 0 Then
                    fundApp = SessionBasket.Apps(rule.customerID).Select($"groupID={rule.appGroupID}").Select(Function(x) New CustomerApp(x, "")).FirstOrDefault

                    Dim coin = (Await GetCoinList().ConfigureAwait(False)).FindCoin(fundApp.bankName, fundApp.Network)
                    If String.IsNullOrEmpty(fundApp.bbWallet) = False Then
                        coin = (Await GetCoinList().ConfigureAwait(False)).FindCoin(coin.bbCoinCode, "BB")
                    End If
                    Dim avail As Decimal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(coin.isBBNetwork, fundApp.bbWallet, fundApp.bankID), coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    Dim availUSD As Decimal = Await GlobalStaffing.CoinRates.ConvertAmountAsync(coin.CoinCode, "USD", avail).ConfigureAwait(False)
                    If availUSD < inAmountUSD Then
                        inAmountUSD = 0
                    End If
                End If

                If inAmountUSD > 0 AndAlso fundApp IsNot Nothing AndAlso fundProfile IsNot Nothing Then
                    params = New List(Of SqlParameter)
                    params.Add(New SqlParameter("@id", -1))
                    params.Add(New SqlParameter("@customerID", rule.customerID))
                    params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Transfer))
                    params.Add(New SqlParameter("@destinationProfileID", fundProfile.ID))
                    params.Add(New SqlParameter("@fromWallet", fundApp.bankID))
                    If String.IsNullOrEmpty(fundApp.bbWallet) = False Then
                        params.Add(New SqlParameter("@fromWalletBB", fundApp.bbWallet))
                    End If
                    params.Add(New SqlParameter("@toWallet", monitoredApp.bankID))
                    If String.IsNullOrEmpty(monitoredApp.bbWallet) = False Then
                        params.Add(New SqlParameter("@toWalletBB", monitoredApp.bbWallet))
                    End If
                    params.Add(New SqlParameter("@toCoinCode", monitoredApp.bankName))
                    params.Add(New SqlParameter("@network", monitoredApp.Network))
                    params.Add(New SqlParameter("@fromCoinCode", fundApp.bankName.ToUpper))
                    params.Add(New SqlParameter("@fromAmountFiat", inAmountUSD))
                    params.Add(New SqlParameter("@fromAmount", inAmountCoin))
                    params.Add(New SqlParameter("@toAmountFiat", inAmountUSD))
                    params.Add(New SqlParameter("@fromAmountFixed", DBNull.Value))
                    params.Add(New SqlParameter("@fromNetwork", fundApp.Network))

                    params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                    params.Add(New SqlParameter("@confirmDate", Now))
                    params.Add(New SqlParameter("@createBy", DBNull.Value))
                    params.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Immediate))
                    params.Add(New SqlParameter("@notes", "auto transfer rule: " & rule.id))

                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", params.ToArray).ConfigureAwait(false)
                    transactionID = GlobalStaffing.Common.ConvertInteger(DT.Rows(0).Item("id"))

                    If rule.invoiceLine <> "" Then
                        Await MakeInvoice(rule.customerID, fundProfile.addressID, transactionID, rule.invoiceLine, inAmountUSD)
                    End If
                End If

                If Not amountOverride Then
                    Await MarkRuleChecked(rule, False).ConfigureAwait(False)
                    runAgain = True
                End If
            Next

            If Not runAgain Then
                lastRan = Now
            End If
        Finally
            runSync.Release()
        End Try
    End Function

    Private Async Function MakeInvoice(CustomerID As Integer, addressID As Integer, TransactionID As Integer, invoiceLine As String, amountUSD As Decimal) As Task(Of Boolean)
        Dim newInvoice = New GlobalStaffing.Invoice() With {
                    .id = -1,
                    .items = New List(Of GlobalStaffing.InvoiceItem),
                    .discount = 0,
                    .exchangeFee = 0,
                    .networkFee = 0,
                    .tax = 0,
                    .shipping = 0,
                    .memo = "",
                    .addressID = addressID}

        newInvoice.items.Add(New GlobalStaffing.InvoiceItem() With {
                    .ID = -1,
                    .Item = invoiceLine,
                    .Description = "",
                    .Price = amountUSD,
                    .Qty = 1})

        Await newInvoice.SaveAsync(CN, CustomerID, 1, TransactionID)
        Return True
    End Function

    Private Async Function MarkRuleChecked(rule As appTransferRule, CheckOnly As Boolean) As Task(Of Boolean)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", rule.id))
        params.Add(New SqlParameter("@lastCheckDate", Now))
        If Not CheckOnly Then
            params.Add(New SqlParameter("@lastRunDate", Now))
        End If
        params.Add(New SqlParameter("@versionStamp", rule.versionStamp))

        Try
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerTransferRule", params.ToArray)
        Catch ex As Exception
            If ex.ToString.Contains(" outdated") Then
                Return True
            Else
                Throw
            End If
        End Try
        Return True
    End Function

End Class
