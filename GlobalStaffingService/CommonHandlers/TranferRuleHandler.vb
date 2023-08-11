Option Strict On
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports Microsoft.Win32.SafeHandles

<WorkingPeriod(60)>
Public Class TranferRuleHandler
    Inherits CommonHandlerBase
    Protected Overrides Async Function RunAsync() As Task
        'Return

        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetCustomerTransferRules", Nothing)
        Dim rules = DT.Select().Select(Function(r) New appTransferRule(r)).ToList

        For Each rule In rules
            Dim monitoredApp As CustomerApp = Nothing
            Dim fundApp As CustomerApp = Nothing
            Dim fundProfile As DestinationProfile = Nothing
            Dim destinationWallet As String = ""
            Dim outAmountUSD As Decimal = 0
            Dim outAmountCoin As Decimal = 0
            Dim inAmountUSD As Decimal = 0
            Dim inAmountCoin As Decimal = 0
            Dim transactionID As Integer = 0


            monitoredApp = SessionBasket.Apps(rule.customerID).Select($"id={rule.appID}").Select(Function(x) New CustomerApp(x, "")).FirstOrDefault

            Dim monitoredCoin As CryptoCoin
            Try
                monitoredCoin = (Await GetCoinList()).FindCoin(monitoredApp.bankName, monitoredApp.Network)
                If String.IsNullOrEmpty(monitoredApp.bbWallet) = False Then
                    monitoredCoin = (Await GetCoinList()).FindCoin(monitoredCoin.bbCoinCode, "BB")
                End If
            Catch ex As Exception
                Throw New Exception($"Error getting coin [{monitoredApp.bankName}]:[{monitoredApp.Network}] for appID:{monitoredApp?.ID}", ex)
            End Try

            Dim availableBalance As Decimal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(monitoredCoin.isBBNetwork, monitoredApp.bbWallet, monitoredApp.bankID), monitoredCoin)) / CDec(Math.Pow(10, monitoredCoin.Decimals))
            Dim availableBalanceFiat As Decimal = Await GlobalStaffing.CoinRates.ConvertAmountAsync(monitoredCoin.CoinCode, "USD", availableBalance)

            If rule.maxBalanceFiat < availableBalanceFiat Then
                If rule.transferAmountFiat > 0 Then
                    outAmountUSD = rule.transferAmountFiat
                    outAmountCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", monitoredCoin.CoinCode, outAmountUSD)
                ElseIf rule.maxBalanceFiat = 0 Then
                    outAmountUSD = availableBalanceFiat
                    outAmountCoin = -100
                Else
                    outAmountUSD = Math.Floor(availableBalanceFiat - rule.maxBalanceFiat)
                    outAmountCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", monitoredCoin.CoinCode, outAmountUSD)
                End If
            End If
            If rule.minBalanceFiat > availableBalanceFiat Then
                inAmountUSD = Math.Ceiling(rule.minBalanceFiat - availableBalanceFiat)
                inAmountCoin = Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", monitoredCoin.CoinCode, inAmountUSD)
            End If

            If inAmountUSD <= 0 AndAlso outAmountUSD <= 2 Then
                Await MarkRuleChecked(rule)
                Continue For
            End If


            If rule.fundAppGroupID > 0 Then
                fundApp = SessionBasket.Apps(rule.customerID).Select($"groupID={rule.fundAppGroupID}").Select(Function(x) New CustomerApp(x, "")).FirstOrDefault
                destinationWallet = fundApp.bankID

                fundProfile = (Await SessionBasket.ProfilesForCustomerAsync(rule.customerID)).Tables(0).Select("incomingTransfer = 1 and locked = 1").Select(Function(x) New DestinationProfile(x)).FirstOrDefault
            ElseIf rule.fundProfileID > 0 Then
                fundProfile = (Await SessionBasket.ProfilesForCustomerAsync(rule.customerID)).Tables(0).Select($"id={rule.fundProfileID }").Select(Function(x) New DestinationProfile(x)).FirstOrDefault
                destinationWallet = fundProfile.toAddress
            End If

            If outAmountUSD > 0 Then
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", rule.customerID))
                If fundApp IsNot Nothing Then
                    params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Transfer))
                Else
                    params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor))
                End If
                params.Add(New SqlParameter("@destinationProfileID", fundProfile.ID))
                params.Add(New SqlParameter("@fromWallet", monitoredApp.bankID.ToLower))
                If String.IsNullOrEmpty(monitoredApp.bbWallet) = False Then
                    params.Add(New SqlParameter("@fromWalletBB", monitoredApp.bbWallet))
                End If
                If fundApp IsNot Nothing Then
                    params.Add(New SqlParameter("@toWallet", fundApp.bankID))
                    If String.IsNullOrEmpty(fundApp.bbWallet) = False Then
                        params.Add(New SqlParameter("@toWalletBB", fundApp.bbWallet))
                    End If
                    params.Add(New SqlParameter("@toCoinCode", fundApp.bankName))
                    params.Add(New SqlParameter("@network", fundApp.Network))
                Else
                    params.Add(New SqlParameter("@toWallet", fundProfile.toAddress))
                    params.Add(New SqlParameter("@toCoinCode", fundProfile.toCoinCode))
                    params.Add(New SqlParameter("@network", fundProfile.PreferredNetwork))
                End If
                params.Add(New SqlParameter("@fromCoinCode", monitoredApp.bankName.ToUpper))
                params.Add(New SqlParameter("@fromAmountFiat", outAmountUSD))
                params.Add(New SqlParameter("@fromAmount", outAmountCoin))
                params.Add(New SqlParameter("@toAmountFiat", outAmountUSD))
                params.Add(New SqlParameter("@fromAmountFixed", 1))
                params.Add(New SqlParameter("@fromNetwork", monitoredApp.Network))

                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                params.Add(New SqlParameter("@confirmDate", Now))
                params.Add(New SqlParameter("@createBy", DBNull.Value))
                params.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Immediate))

                DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", params.ToArray)
                transactionID = GlobalStaffing.Common.ConvertInteger(DT.Rows(0).Item("id"))

                If rule.invoiceLine <> "" Then
                    Await MakeInvoice(rule.customerID, fundProfile.addressID, transactionID, rule.invoiceLine, outAmountUSD)
                End If
            End If

            If inAmountUSD > 0 Then
                Dim coin = (Await GetCoinList()).FindCoin(fundApp.bankName, fundApp.Network)
                If String.IsNullOrEmpty(fundApp.bbWallet) = False Then
                    coin = (Await GetCoinList()).FindCoin(coin.bbCoinCode, "BB")
                End If
                Dim avail As Decimal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(coin.isBBNetwork, fundApp.bbWallet, fundApp.bankID), coin)) / CDec(Math.Pow(10, coin.Decimals))
                Dim availUSD As Decimal = Await GlobalStaffing.CoinRates.ConvertAmountAsync(coin.CoinCode, "USD", avail)
                If availUSD < inAmountUSD Then
                    inAmountUSD = 0
                End If
            End If

            If inAmountUSD > 0 Then
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", -1))
                params.Add(New SqlParameter("@customerID", rule.customerID))
                params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Transfer))
                params.Add(New SqlParameter("@destinationProfileID", fundProfile.ID))
                params.Add(New SqlParameter("@fromWallet", fundApp.bankID.ToLower))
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
                params.Add(New SqlParameter("@fromAmountFixed", 1))
                params.Add(New SqlParameter("@fromNetwork", fundApp.Network))

                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                params.Add(New SqlParameter("@confirmDate", Now))
                params.Add(New SqlParameter("@createBy", DBNull.Value))
                params.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Immediate))

                DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", params.ToArray)
                transactionID = GlobalStaffing.Common.ConvertInteger(DT.Rows(0).Item("id"))

                If rule.invoiceLine <> "" Then
                    Await MakeInvoice(rule.customerID, fundProfile.addressID, transactionID, rule.invoiceLine, inAmountUSD)
                End If
            End If

            Await MarkRuleChecked(rule)
        Next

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

    Private Async Function MarkRuleChecked(rule As appTransferRule) As Task(Of Boolean)
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", rule.id))
        params.Add(New SqlParameter("@lastCheckDate", Now))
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

    Public Class appTransferRule
        Public Sub New()

        End Sub

        Public Sub New(r As DataRow)
            id = GlobalStaffing.Common.ConvertInteger(r("id"))
            appID = GlobalStaffing.Common.ConvertInteger(r("appID"))
            appGroupID = GlobalStaffing.Common.ConvertInteger(r("appGroupID"))
            customerID = GlobalStaffing.Common.ConvertInteger(r("customerID"))
            minBalanceFiat = GlobalStaffing.Common.ConvertDecimal(r("minBalanceFiat"))
            maxBalanceFiat = GlobalStaffing.Common.ConvertDecimal(r("maxBalanceFiat"))
            transferAmountFiat = GlobalStaffing.Common.ConvertDecimal(r("transferAmountFiat"))
            fundAppGroupID = GlobalStaffing.Common.ConvertInteger(r("fundAppGroupID"))
            fundProfileID = GlobalStaffing.Common.ConvertInteger(r("fundProfileID"))
            invoiceLine = GlobalStaffing.Common.ConvertString(r("invoiceLine"))
            lastCheckDate = GlobalStaffing.Common.ConvertDate(r("lastCheckDate"))
            versionStamp = GlobalStaffing.Common.ConvertLong(r("versionStamp"))
        End Sub

        Public Property id As Integer
        Public Property appID As Integer
        Public Property appGroupID As Integer
        Public Property customerID As Integer
        Public Property minBalanceFiat As Decimal
        Public Property maxBalanceFiat As Decimal
        Public Property transferAmountFiat As Decimal
        Public Property fundAppGroupID As Integer
        Public Property fundProfileID As Integer
        Public Property invoiceLine As String
        Public Property lastCheckDate As DateTime
        Public Property versionStamp As Int64
    End Class
End Class
