Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingService

'<DailyStartTime("2 am")>
<WorkingPeriod(300)>
Public Class ReplenishmentHandler
    Inherits HandlerBase

    Shared Property ethcoin As New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .ContractAddress = "", .isBBNetwork = False, .Network = "ETH"}
    Shared Property bbethcoin As New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .ContractAddress = "", .isBBNetwork = True, .Network = "BB"}

    Dim exchangeReplenishTime As DateTime = DateTime.MinValue

    Shared sendLock As New Threading.SemaphoreSlim(1, 1)

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try
            If Not GasPriceHandler.GasPriceReady Then Return

            Dim reader = New AppSettingsReader()
            Dim cID As Integer = reader.GetValue("EthReplenishmentFromCustomer", GetType(Integer))
            If CustomerID = cID Then
                Dim pID As Integer = reader.GetValue("EthReplenishmentFromProfile", GetType(Integer))
                Await CheckGasWallet(PendingTransactionHandler.EthReplenishment.FromAddress, pID).ConfigureAwait(False)
            End If


            If isIntermediateReplenishmentAvailable Then
                For Each App In Apps.Where(Function(x) x.autoReplinish = True AndAlso x.bankName <> "BTC" AndAlso x.exchangeID = ExchangeService.Exchange.None AndAlso x.cardExternalID = "")
                    If Service1.isPaused(CustomerID) Then Return
                    Dim ethamount As Decimal = 0
                    Dim gasCoin As CryptoCoin = ethcoin
                    Dim address As String = App.bankID
                    If Not String.IsNullOrEmpty(App.bbWallet) Then
                        gasCoin = bbethcoin
                        address = App.bbWallet
                    End If
                    Dim replenishAmount As Decimal = GlobalStaffing.SessionBasket.ReplenishmentNeeded(gasCoin, 1, address)
                    If replenishAmount > 0 Then
                        Await ReplenishGasIfNeeded(Nothing, 0, 0, 0, PendingTransactionHandler.IntermediateReplenishment, address, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, ethcoin.Decimals))), gasCoin, "", True).ConfigureAwait(False)
                    End If
                Next

                'check if intermidiate wallet needs to be refilled
                cID = reader.GetValue("IntermediateReplenishmentFromCustomer", GetType(Integer))
                If CustomerID = cID Then
                    Dim pID As Integer = reader.GetValue("IntermediateReplenishmentFromProfile", GetType(Integer))
                    Await CheckGasWallet(PendingTransactionHandler.IntermediateReplenishment.FromAddress, pID).ConfigureAwait(False)
                End If


                cID = reader.GetValue("ExchangeReserveReplinishFromCustomer", GetType(Integer))
                If CustomerID = cID Then
                    Dim pID As Integer = reader.GetValue("ExchangeReserveReplinishFromProfile", GetType(Integer))
                    Await CheckExchangeReserve(pID).ConfigureAwait(False)
                End If
            End If

        Catch ex As Exception
            Logger.Log("ReplenishmentHandler.RunAsync", ex)
        End Try
        SubTask.Exit()
    End Function

    Public Shared ReadOnly Property isIntermediateReplenishmentAvailable As Boolean
        Get
            Return PendingTransactionHandler.isIntermediateReplenishmentAvailable
        End Get
    End Property

    Public Shared Async Function ReplenishBBGasIfNeeded(T As GlobalStaffing.Transaction, tiID As Integer, trID As Integer, iID As Integer, replenishment As EthReplenishment, toAddress As String, FiatCode As String, reserve As Numerics.BigInteger, coinCode As String, originalToAddress As String, Optional WaitComplete As Boolean = False) As Task(Of String)
        If coinCode.ToLower.StartsWith("bb") = False Then Return Nothing
        ' hardcoded replenishment for bb eth
        Dim bbLowLimit = 0.0001D
        Dim replenishmentAmount = 0.0005

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(toAddress, bbethcoin).ConfigureAwait(False) - reserve) / CDec(Math.Pow(10, bbethcoin.Decimals))
        If ethBalance < bbLowLimit Then
            If originalToAddress.ToLower <> replenishment.FromAddress.ToLower AndAlso originalToAddress.ToLower <> PendingTransactionHandler.IntermediateReplenishment.FromAddress.ToLower Then
                Dim replBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(replenishment.FromAddress, bbethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, bbethcoin.Decimals))
                If replBalance < 0.001 Then
                    'Await Logger.SendEmailNotificationAsync("Insufficient Gas", $"Need to replenish eth for replenishment source {replenishment.FromAddress}")
                    Throw New Exception($"Need to replenish BB gas for replenishment source {replenishment.FromAddress}")
                End If
            End If
            If T Is Nothing Then
                T = New GlobalStaffing.Transaction With {.id = 0, .Details = New List(Of GlobalStaffing.TransactionDetail)}
            End If

            Dim result As TransferEvent = Nothing
            Await sendLock.WaitAsync.ConfigureAwait(False)
            Try
                result = Await PendingTransactionHandler.SendAsync(CN, T, tiID, trID, iID, replenishment.FromAddress, replenishment.PrivateKey, Nothing, replenishment.PrivateKeyID, Nothing, toAddress, bbethcoin, replenishmentAmount * CDec(Math.Pow(10, bbethcoin.Decimals)), If(T Is Nothing, "fast", Nothing), Nothing, True).ConfigureAwait(False)
                If result Is Nothing OrElse result.LastError IsNot Nothing OrElse String.IsNullOrEmpty(result.TxID) Then
                    Throw New Exception("Got error on gas replenishment attempt", result?.LastError)
                End If
            Finally
                sendLock.Release()
            End Try

            Dim start = Now
            Do
                Dim receipt = Await PendingTransactionHandler.WaitReceipt(CN, result.TxID, T, tiID, trID, iID, replenishment.FromAddress, replenishment.PrivateKey, Nothing, toAddress, bbethcoin, replenishmentAmount * CDec(Math.Pow(10, bbethcoin.Decimals)), True, "").ConfigureAwait(False)
                If receipt = GlobalStaffing.eTransactionStatus.Complete Then
                    Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas)
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Complete, detail).ConfigureAwait(False)

                    ' This commented block of code will add fees for BB blockchain gas replenishment

                    'Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(result.TxID, ethcoin).ConfigureAwait(False)
                    'Dim gasUsedFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, details.gasUsedEth).ConfigureAwait(False)
                    'If gasUsedFiat <> 0 Then
                    '    Await PendingTransactionHandler.InsertTransactionFeeAsync(detail.customerID, T.id, 0, -gasUsedFiat, -gasUsedFiat, GlobalStaffing.eTransactrionFeeType.Gas, result.TxID, 0, 0).ConfigureAwait(False)
                    'End If

                    Return result.TxID
                ElseIf receipt = GlobalStaffing.eTransactionStatus.Cancelled Then
                    Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas)
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Pending, detail).ConfigureAwait(False)

                    Return Nothing
                End If
            Loop While WaitComplete AndAlso start.AddMinutes(10) > Now

            Return Nothing
        Else
            If T IsNot Nothing AndAlso T.Details IsNot Nothing Then
                Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas)
                Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Complete, detail).ConfigureAwait(False)
            End If
            Return "skip"
        End If
    End Function

    Public Shared Async Function ReplenishGasIfNeeded(T As GlobalStaffing.Transaction, tiID As Integer, trID As Integer, iID As Integer, replenishment As EthReplenishment, toAddress As String, FiatCode As String, reserve As Numerics.BigInteger, coin As CryptoCoin, originalToAddress As String, Optional WaitComplete As Boolean = False) As Task(Of String)
        If coin.isbbEthBlockchain Then
            Return Await ReplenishBBGasIfNeeded(T, tiID, trID, iID, replenishment, toAddress, FiatCode, reserve, coin.CoinCode, originalToAddress, WaitComplete).ConfigureAwait(False)
        End If

        If Not coin.isEthBlockchain OrElse (coin.CoinCode.ToLower = "eth" AndAlso replenishment IsNot PendingTransactionHandler.IntermediateReplenishment) Then Return Nothing


        Dim fiatAmount As Decimal = 0
        If replenishment.LowLimit > 0 Then
            Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(toAddress, ethcoin).ConfigureAwait(False) - reserve) / CDec(Math.Pow(10, ethcoin.Decimals))
            fiatAmount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ethcoin.CoinCode, FiatCode, ethBalance).ConfigureAwait(False)
        End If
        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        If T Is Nothing Then
            T = New GlobalStaffing.Transaction With {.id = 0, .Details = New List(Of GlobalStaffing.TransactionDetail), .transactionSpeed = GlobalStaffing.eTransferSpeed.Auto}
        End If

        ' TODO: change here to NetworkFeeV2
        Dim lowLimit As Decimal = If(T.transactionSpeed >= GlobalStaffing.eTransferSpeed.Urgent, GlobalStaffing.GasMgr.NetworkFee("USDC", GlobalStaffing.eTransferSpeed.Urgent), replenishment.LowLimit)
        Dim amountFiat As Decimal = If(T.transactionSpeed >= GlobalStaffing.eTransferSpeed.Urgent, lowLimit * 2, replenishment.AmountFiat)

        If originalToAddress.StartsWith("DebitCard:") Then
            lowLimit *= 2
            amountFiat *= 2
        End If

        If lowLimit <= 0 OrElse fiatAmount < lowLimit Then
            Dim amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ethcoin.CoinCode, FiatCode, amountFiat).ConfigureAwait(False)
            If originalToAddress.ToLower <> replenishment.FromAddress.ToLower AndAlso originalToAddress.ToLower <> PendingTransactionHandler.IntermediateReplenishment.FromAddress.ToLower Then
                Dim replBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(replenishment.FromAddress, ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, ethcoin.Decimals))
                fiatAmount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ethcoin.CoinCode, FiatCode, replBalance).ConfigureAwait(False)
                If fiatAmount < If(replenishment.FromAddress.ToLower = PendingTransactionHandler.IntermediateReplenishment.FromAddress, 400, 200) Then
                    'Await Logger.SendEmailNotificationAsync("Insufficient Gas", $"Need to replenish eth for replenishment source {replenishment.FromAddress}")
                    Throw New Exception($"Need to replenish gas for replenishment source {replenishment.FromAddress}")
                End If
            End If

            Dim result As TransferEvent = Nothing
            Await sendLock.WaitAsync.ConfigureAwait(False)
            Try
                result = Await PendingTransactionHandler.SendAsync(CN, T, tiID, trID, iID, replenishment.FromAddress, replenishment.PrivateKey, Nothing, replenishment.PrivateKeyID, Nothing, toAddress, ethcoin, amount * CDec(Math.Pow(10, ethcoin.Decimals)), If(T Is Nothing, "fast", Nothing), Nothing, True).ConfigureAwait(False)
                If result Is Nothing OrElse result.LastError IsNot Nothing OrElse String.IsNullOrEmpty(result.TxID) Then
                    Throw New Exception("Got error on gas replenishment attempt", result?.LastError)
                End If
            Finally
                sendLock.Release()
            End Try

            Dim start = Now
            Do
                Dim receipt = Await PendingTransactionHandler.WaitReceipt(CN, result.TxID, T, tiID, trID, iID, replenishment.FromAddress, replenishment.PrivateKey, Nothing, toAddress, ethcoin, amount * CDec(Math.Pow(10, ethcoin.Decimals)), True, "").ConfigureAwait(False)
                If receipt = GlobalStaffing.eTransactionStatus.Complete Then
                    Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(result.TxID, ethcoin).ConfigureAwait(False)
                    Dim gasUsedFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, details.gasUsedEth).ConfigureAwait(False)

                    Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas)
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Complete, detail).ConfigureAwait(False)

                    If gasUsedFiat <> 0 AndAlso detail IsNot Nothing Then
                        Try
                            Dim filed As Decimal = -(details.gasUsedEth * SessionBasket.GasReplenishSpendingUnitPrice(ethcoin.CoinCode, ethcoin.Network) + gasUsedFiat)
                            Await PendingTransactionHandler.InsertTransactionFeeAsync(detail.customerID, T.id, 0, -gasUsedFiat, filed, GlobalStaffing.eTransactrionFeeType.Gas, result.TxID, 0, 0).ConfigureAwait(False)
                        Catch ex As Exception
                            Logger.Log("Replenish", ex)
                            Throw
                        End Try
                    End If

                    Return result.TxID
                ElseIf receipt = GlobalStaffing.eTransactionStatus.Cancelled Then
                    Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas)
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Pending, detail).ConfigureAwait(False)

                    Return Nothing
                End If
            Loop While WaitComplete AndAlso start.AddMinutes(10) > Now

            Return Nothing
        Else
            If T IsNot Nothing AndAlso T.Details IsNot Nothing Then
                Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas AndAlso x.fromCoinCode.ToLower = T.fromCoinCode.ToLower)
                Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Complete, detail).ConfigureAwait(False)
            End If
            Return "skip"
        End If
    End Function

    Private Async Function CheckGasWallet(TargetAddress As String, SourceProfileID As Integer) As Task(Of Boolean)
        SubTask.Enter("CheckGasWallet")
        Try
            If exchangeReplenishTime > DateTime.MinValue AndAlso exchangeReplenishTime.AddMinutes(20) > Now Then
                Return False
            End If

            ' GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast") - gas price for next block
            ' 75000 - gas limit for usdc transaction
            ' 2 - double in the replenishment code
            ' 10 - require funds for 10 transactions
            ' 1.0E+18 - convert from wei to ETH amount
            Dim ethNeededAmount = CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast") * 75000 * 2 * 10) / CDec(1.0E+18)

            Dim reader = New AppSettingsReader()

            Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(TargetAddress, ethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, ethcoin.Decimals))


            If ethBalance < ethNeededAmount / 2 Then
                Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

                Dim DT As DataTable
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", CustomerID))
                params.Add(New SqlParameter("@type", -1))
                params.Add(New SqlParameter("@fromDt", Now.AddHours(-3)))
                params.Add(New SqlParameter("@toWallet", TargetAddress))
                DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", params.ToArray).ConfigureAwait(False)

                If DT.Select("confirmStatus in (1,4,5,6,7,8)").Count > 0 Then
                    'another replenish transaction already in progress
                    Return True
                End If

                Dim fiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(ethcoin.CoinCode, FiatCode, ethNeededAmount).ConfigureAwait(False)

                ' replenish for 1000 or more with stepping by 100 or 500+ if critical level reached
                Dim fiatAmountToCharge = Math.Max(1000, Math.Ceiling(fiatAmount / 100) * 100) '1000

                Dim avail As Decimal = GlobalStaffing.SessionBasket.AvailableFunds(CustomerID, CheckingWallet.address, "USDC").availableCoin
                If avail < fiatAmountToCharge Then
                    Dim minEthBalance As Decimal = ethNeededAmount / 10 * 3 'at least for 2 transactions
                    If ethBalance < minEthBalance Then 'critical level reached
                        If avail > 500 Then
                            fiatAmountToCharge = Math.Floor(avail - 10)  'emergency funding with whatever available
                        Else
                            Throw New Exception("Not enough funds in " & Customer.Name & " to replenish Gas Wallet")
                        End If
                    Else
                        'wait until enough money to fund for 10 transactions or critical level reached
                        Return True
                    End If
                End If

                ethBalance = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ethcoin.CoinCode, FiatCode, fiatAmountToCharge)

                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
                Dim Profile = dsProfiles.Tables(0).Select("id = " & SourceProfileID).Select(Function(x) New GlobalStaffing.DestinationProfile(x)).First


                Dim client As New ExchangeService.TokensExchangeServiceClient
                Dim res As DateTime = Await client.GetEstimatedFinishDateAsync(fiatAmountToCharge, 1).ConfigureAwait(False)

                Dim coin = Coins.FindCoin(CheckingWallet.CoinCode, CheckingWallet.network)
                Dim fromAccount As New GlobalStaffing.Account With {.Type = CheckingWallet.typeID, .AppID = CheckingWallet.appID}
                Dim estimatedFee = GlobalStaffing.SessionBasket.GetTransferFee(Customer, fromAccount, Nothing, Profile.ID, "", coin, ethBalance, ethcoin, ethcoin, fiatAmountToCharge, False, GlobalStaffing.eTransferSpeed.Auto, 1, False, False).FirstOrDefault(Function(x) x.Choosen)

                Dim span As New TimeSpan(res.Ticks)
                span = span.Subtract(New TimeSpan(Now.Ticks))



                'Dim reserveAmount As GlobalStaffing.DataItem = GlobalStaffing.ReservePoolMgr.CalculateReserveAmount(fiatAmountToCharge,
                '                                                                         "USD",
                '                                                                         estimatedFee,
                '                                                                         Profile.Type,
                '                                                                         GlobalStaffing.eTransactionType.Vendor,
                '                                                                         Profile.toAddress,
                '                                                                         CheckingWallet.CoinCode,
                '                                                                         "ETH",
                '                                                                         Profile.Anonymous,
                '                                                                         Profile.withdrawExchangeID)

                'If reserveAmount.Value > 0 Then
                '    Dim ress As List(Of GlobalStaffing.ReserveAmount) = Await GlobalStaffing.ReservePoolMgr.GetReserve(CustomerID, reserveID, reserveAmount.ID, reserveAmount.Value, reserveAmount.Value3, True, 0).ConfigureAwait(False)

                '    If ress Is Nothing Then
                '        Throw New Exception("Not enough reserve to replenish gas wallet.")
                '    End If
                'End If


                params.Clear()
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", 0))
                params.Add(New SqlParameter("@customerID", CustomerID))
                params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor)) 'vendor
                params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                params.Add(New SqlParameter("@fromWallet", CheckingWallet.address))
                params.Add(New SqlParameter("@toWallet", Profile.toAddress))
                params.Add(New SqlParameter("@fromCoinCode", CheckingWallet.CoinCode))
                params.Add(New SqlParameter("@toCoinCode", "ETH"))

                params.Add(New SqlParameter("@fromAmountFiat", fiatAmountToCharge))
                'params.Add(New SqlParameter("@toAmount", Math.Round(ethBalance, 8)))
                'params.Add(New SqlParameter("@toAmountFixed", 1))
                params.Add(New SqlParameter("@fromNetwork", CheckingWallet.network))
                params.Add(New SqlParameter("@network", "ETH"))


                params.Add(New SqlParameter("@fromAmount", Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", CheckingWallet.CoinCode, fiatAmountToCharge).ConfigureAwait(False))) 'TODO: coin conversion
                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                params.Add(New SqlParameter("@confirmDate", Now))
                params.Add(New SqlParameter("@createBy", DBNull.Value))
                params.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Immediate))

                params.Add(New SqlParameter("@timeToComplete", span.Ticks))
                params.Add(New SqlParameter("@estimateFee", estimatedFee.SendingFee))
                params.Add(New SqlParameter("@notes", "gas replenish: " & Profile.toAddress))
                If CheckingWallet.bbAddress <> "" Then
                    params.Add(New SqlParameter("@fromWalletBB", CheckingWallet.bbAddress))
                End If
                Dim bbW = SessionBasket.AppBB(Profile.toAddress, "ETH")
                If bbW IsNot Nothing Then
                    params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
                End If
                DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", params.ToArray).ConfigureAwait(False)
                Dim transactionID As Integer = DT.Rows(0).Item("id")

                'Dim reserves As List(Of GlobalStaffing.ReserveAmount) = GlobalStaffing.ReservePoolMgr.ReserveLock(CustomerID, reserveID)
                'If reserves IsNot Nothing Then
                '    Await GlobalStaffing.ReservePoolMgr.SaveReserveLock(CustomerID, transactionID, reserves).ConfigureAwait(False)
                '    GlobalStaffing.ReservePoolMgr.ReserveLock(CustomerID, 0) = Nothing
                'End If


                Dim PrivateInvoice = New GlobalStaffing.Invoice With {.items = New List(Of GlobalStaffing.InvoiceItem)}

                PrivateInvoice.addressID = Profile.addressID
                PrivateInvoice.exchangeFee = 0 'reqParams("hExchangeFee")
                PrivateInvoice.networkFee = 0 'reqParams("hNetworkFee")
                Dim newItem As New GlobalStaffing.InvoiceItem
                newItem.Item = Profile.Name
                newItem.Price = fiatAmountToCharge
                newItem.Qty = 1
                newItem.Description = ""
                PrivateInvoice.items.Add(newItem)

                Await PrivateInvoice.SaveAsync(CN, CustomerID, 1, transactionID).ConfigureAwait(False)

                Await Task.Delay(2000).ConfigureAwait(False)
                exchangeReplenishTime = Now
            End If

            Return True
        Finally
            SubTask.Exit()
        End Try

    End Function

    Private Async Function CheckExchangeReserve(SourceProfileID As Integer) As Task(Of Boolean)
        SubTask.Enter("CheckExchangeReserve")
        Try

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim DT As DataTable
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", CustomerID))
            params.Add(New SqlParameter("@type", -1))
            params.Add(New SqlParameter("@fromDt", Now.AddDays(-1)))
            params.Add(New SqlParameter("@profileID", SourceProfileID))
            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", params.ToArray).ConfigureAwait(False)

            If DT.Select("confirmStatus in (1,4,5,6,7,8)").Count > 0 Then
                'another replenish transaction already in progress
                Return True
            ElseIf DT.Select("confirmStatus = 2 and createDate > '" & Now.AddMinutes(-30) & "'").Count > 0 Then
                'another replenishment finished but binance might not reflect the new balance yet
                Return True
            End If

            Dim fromCoin As CryptoCoin = Coins.FindCoin(CheckingWallet.CoinCode, CheckingWallet.network)


            params.Clear()
            params.Add(New SqlParameter("@customerID", CustomerID))
            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetReserveExchanges", params.ToArray).ConfigureAwait(False)

            Dim subjects As New Dictionary(Of String, ExchangeService.BalanceInfo)
            Dim dsProfiles As DataSet = Nothing
            Dim Profile As GlobalStaffing.DestinationProfile = Nothing

            Dim fiatAmount As Decimal = 1500

            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim accounts As ExchangeService.BalanceAccountInfo() = client.ListBinanceBalances(True).Accounts
            For Each A As ExchangeService.BalanceAccountInfo In accounts
                Dim affected As Boolean = False
                For Each B In A.Balances
                    Select Case B.Asset
                        Case "USDC" ', "USDT", "ETH", "BTC"
                            If subjects.ContainsKey(A.ApiKey) = False AndAlso B.BalanceUSD < fiatAmount Then
                                subjects.Add(A.ApiKey, B)
                                affected = True
                            End If
                    End Select
                Next
                If Not affected Then
                    subjects.Add(A.ApiKey, Nothing)
                End If
            Next

            For Each R As DataRow In DT.Rows
                If subjects.ContainsKey(R("apiKey")) = False Then
                    Dim res As ExchangeService.GetBalancesResult

                    Try
                        Dim secretKey As String = GlobalStaffing.Common.GetVaultStringAsync(R("secretKeyID")).GetAwaiter().GetResult()

                        res = client.GetBalances(New ExchangeService.GetBalancesRequest _
                                        With {.Exchange = ExchangeService.Exchange.Binance,
                                                .ExchangeApi = New ExchangeService.ExchangeApi With {.ApiKey = R("apiKey"), .ApiSecret = secretKey, .Email = "replenishHandler"},
                                                .Proxy = New ExchangeService.ProxyAccount With {.RawData = R("proxy").ToString},
                                                .ResolveDepositAddress = True
                                        })

                        Dim affected As Boolean = False
                        For Each B In res.Balances
                            Select Case B.Asset
                                Case "USDC" ', "USDT", "ETH", "BTC"
                                    If subjects.ContainsKey(R("apiKey")) = False AndAlso B.BalanceUSD < fiatAmount Then
                                        If String.IsNullOrEmpty(B.DepositAddress) Then
                                            Throw New Exception("Failed to get Exchange Deposit Address for API key: " & R("apiKey"))
                                        End If
                                        subjects.Add(R("apiKey"), B)
                                        affected = True
                                    End If
                            End Select
                        Next
                        If Not affected Then
                            subjects.Add(R("apiKey"), Nothing)
                        End If
                    Catch ex As Exception
                        Logger.Log("ReplenishmentHandler.CheckExchangeReserve", "Failed to get balance - " & R("apiKey") & " - " & ex.ToString)
                    End Try
                End If
            Next

            Dim availableBalance = GlobalStaffing.SessionBasket.AvailableFunds(CustomerID, CheckingWallet.address, CheckingWallet.CoinCode).availableFiat

            For Each pair In subjects
                If pair.Value Is Nothing Then
                    Continue For
                End If

                If dsProfiles Is Nothing Then
                    dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
                    Profile = dsProfiles.Tables(0).Select("id = " & SourceProfileID).Select(Function(x) New GlobalStaffing.DestinationProfile(x)).FirstOrDefault
                End If

                availableBalance -= fiatAmount

                If availableBalance < 1 Then
                    Logger.Log("ReplenishmentHandler.CheckExchangeReserve", "Failed to to replenish. Not enough funds to send. Exchange - " & pair.Value.Account & ". wallet: " & pair.Value.DepositAddress)
                    Exit For
                End If

                params.Clear()
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", 0))
                params.Add(New SqlParameter("@customerID", CustomerID))
                params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor)) 'vendor
                params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                params.Add(New SqlParameter("@fromWallet", CheckingWallet.address))
                params.Add(New SqlParameter("@toWallet", pair.Value.DepositAddress))
                params.Add(New SqlParameter("@fromCoinCode", CheckingWallet.CoinCode))
                params.Add(New SqlParameter("@toCoinCode", pair.Value.Asset))

                params.Add(New SqlParameter("@fromAmount", fiatAmount))
                params.Add(New SqlParameter("@fromAmountFiat", fiatAmount))
                'params.Add(New SqlParameter("@toAmount", Math.Round(ethBalance, 8)))
                'params.Add(New SqlParameter("@toAmountFixed", 1))


                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                params.Add(New SqlParameter("@confirmDate", Now))
                params.Add(New SqlParameter("@createBy", DBNull.Value))
                params.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                params.Add(New SqlParameter("@notes", "exchange replenish: " & pair.Key))
                If CheckingWallet.bbAddress <> "" Then
                    params.Add(New SqlParameter("@fromWalletBB", CheckingWallet.bbAddress))
                End If
                Dim bbW = SessionBasket.AppBB(Profile.toAddress, pair.Value.Asset)
                If bbW IsNot Nothing Then
                    params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
                End If
                DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", params.ToArray).ConfigureAwait(False)
                Dim transactionID As Integer = DT.Rows(0).Item("id")


                Dim PrivateInvoice = New GlobalStaffing.Invoice With {.Items = New List(Of GlobalStaffing.InvoiceItem)}

                PrivateInvoice.AddressID = Profile.addressID
                PrivateInvoice.ExchangeFee = 0 'reqParams("hExchangeFee")
                PrivateInvoice.NetworkFee = 0 'reqParams("hNetworkFee")
                Dim newItem As New GlobalStaffing.InvoiceItem
                newItem.Item = Profile.Name
                newItem.Price = fiatAmount
                newItem.Qty = 1
                newItem.Description = ""
                PrivateInvoice.Items.Add(newItem)

                Await PrivateInvoice.SaveAsync(CN, CustomerID, 1, transactionID).ConfigureAwait(False)
            Next

            Return True
        Finally
            SubTask.Exit()
        End Try

    End Function
End Class
