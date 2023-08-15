Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingService

<WorkingPeriod(600)>
Public Class ScheduleHandler
    Inherits HandlerBase

    Private Property Profiles As List(Of DestinationProfile)

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        If Customer.ActiveStatus <> Customer.eActiveStatus.Active Then Return
        Try
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetSchedules", {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
            If DT.Rows.Count > 0 Then
                'Dim dtProfiles = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetProfiles", {New SqlParameter("@customerID", CustomerID)}).ConfigureAwait(False)
                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
                Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList
                For Each R As DataRow In DT.Select("id>0") ' execute one by one, not simultaneously
                    If Service1.isPaused(CustomerID) Then Return
                    Await ProcessScheduleAsync(New Schedule(R)).ConfigureAwait(False)
                Next
            End If
        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("ScheduleHandler.RunAsync", ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function ProcessScheduleAsync(S As Schedule) As Task
        SubTask.Enter("ProcessScheduleAsync")
        Try
            If S.NextTransaction <= Now Then
                Dim P = Profiles.FirstOrDefault(Function(x) x.ID = S.ProfileID)
                If P IsNot Nothing Then
                    Dim fromCoin As CryptoCoin = Nothing
                    Dim wFrom = Customer.EntryWallet
                    If Not String.IsNullOrEmpty(Wfrom.bbCoinCode) Then
                        fromCoin = Coins.FindCoin(Wfrom.bbCoinCode, "BB")
                    Else
                        fromCoin = Coins.FindCoin(Wfrom.CoinCode, Wfrom.network)
                    End If
                    If fromCoin Is Nothing Then Return
                    Dim balance As Decimal = 0
                    Dim B = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(IncomingAddress, fromCoin).ConfigureAwait(False)
                    balance = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromCoin.CoinCode, FiatCode, CDec(B) / CDec(Math.Pow(10, fromCoin.Decimals))).ConfigureAwait(False)

                    If P.Type = eDestinationProfileType.Wallet Then
                    End If
                    'If coin.Decimals < 0 Then
                    '    Await GlobalStaffingCrypto.Crypto.GetCoinDecimalsAsync(coin)
                    'End If

                    If balance >= S.Amount Then
                        Dim estimatedFee As Decimal = Math.Max(10, S.Amount * 0.01)
                        'Dim reserveAmount As DataItem = ReservePoolMgr.CalculateReserveAmount(S.Amount,
                        '                                                             FiatCode,
                        '                                                             estimatedFee,
                        '                                                             P.Type,
                        '                                                             eTransactionType.Vendor,
                        '                                                             P.toAddress,
                        '                                                             S.CoinCode,
                        '                                                             P.toCoinCode,
                        '                                                             True, 'make sure input reserve will be used
                        '                                                             P.withdrawExchangeID)





                        Dim pList As New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@id", -1))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@destinationProfileID", S.ProfileID))
                        pList.Add(New SqlParameter("@fromWallet", IncomingAddress))
                        pList.Add(New SqlParameter("@toWallet", P.toAddress))
                        pList.Add(New SqlParameter("@fromCoinCode", S.CoinCode))
                        pList.Add(New SqlParameter("@toCoinCode", P.toCoinCode))
                        pList.Add(New SqlParameter("@fromAmountFiat", S.Amount))
                        pList.Add(New SqlParameter("@fromAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(S.CoinCode, Customer.fiatCode, S.Amount).GetAwaiter.GetResult))
                        pList.Add(New SqlParameter("@toAmountFiat", S.Amount))
                        pList.Add(New SqlParameter("@toAmount", GlobalStaffing.CoinRates.GetAmountFromFiatAsync(P.toCoinCode, Customer.fiatCode, S.Amount).GetAwaiter.GetResult))
                        pList.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor))
                        pList.Add(New SqlParameter("@scheduleID", S.ScheduleID))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Unknown))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        pList.Add(New SqlParameter("@clonePrivateInvoiceID", S.PrivateInvoiceID))
                        pList.Add(New SqlParameter("@clonePublicInvoiceID", S.PublicInvoiceID))
                        pList.Add(New SqlParameter("@estimateFee", estimatedFee))
                        pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                        pList.Add(New SqlParameter("@fromNetwork", CheckingWallet.network))
                        pList.Add(New SqlParameter("@network", S.Network))
                        If wFrom.IsBB Then
                            pList.Add(New SqlParameter("@fromWalletBB", wFrom.bbWallet))
                        End If
                        Dim bbW = Await WalletPoolMgr.bbWallet(P.toAddress, P.toCoinCode).ConfigureAwait(False)
                        If bbW IsNot Nothing Then
                            pList.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
                        End If
                        Dim dt As DataTable = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                        Dim txID As Integer = dt.Rows(0)("id")

                        'If reserveAmount.Value > 0 Then
                        '    Dim ress As List(Of GlobalStaffing.ReserveAmount) = Await ReservePoolMgr.GetReserve(CustomerID, reserveID, reserveAmount.ID, reserveAmount.Value, reserveAmount.Value, True, txID).ConfigureAwait(False)

                        '    If ress Is Nothing Then
                        '        Throw New Exception("Not enough reserve to cover full invoice balance")
                        '    End If
                        '    'ReservePoolMgr.ResetPool(reserveID)
                        'End If

                        pList.Clear()
                        pList.Add(New SqlParameter("@id", txID))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)


                        Await Task.Delay(5000).ConfigureAwait(False) 'make sure transactions will not have exact the same date if there are more than one schedule waiting to be executed


                        'Dim bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(IncomingAddress, coin)
                        'Dim balance As Decimal = CDec(bal) / CDec(Math.Pow(10, coin.Decimals))
                        'Dim ethBalance As Decimal
                        'If coin.CoinCode <> "eth" Then
                        '    bal = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(IncomingAddress, ethcoin)
                        '    ethBalance = CDec(bal) / CDec(Math.Pow(10, ethcoin.Decimals))
                        'Else
                        '    ethBalance = balance
                        'End If
                        'Dim amount = S.Amount
                        'Dim estimateFee = CDec((Await GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(P.toAddress, coin, amount).ConfigureAwait(False)))
                        'If coin.CoinCode = "eth" Then
                        '    amount += estimateFee
                        'End If
                        'If balance >= amount AndAlso ethBalance >= estimateFee Then

                        'End If
                    End If
                End If
            End If
        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("ScheduleHandler.ProcessScheduleAsync", ex)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Friend Class Schedule

        Public Sub New(R As DataRow)
            ScheduleID = GlobalStaffing.Common.ConvertInteger(R("id"))
            CreateDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
            ProfileID = GlobalStaffing.Common.ConvertInteger(R("destinationProfileID"))
            StartDate = GlobalStaffing.Common.ConvertDate(R("startDate"))
            Interval = GlobalStaffing.Common.ConvertInteger(R("interval"))
            CoinCode = GlobalStaffing.Common.ConvertString(R("coinCode"))
            Network = GlobalStaffing.Common.ConvertString(R("network"))
            Amount = GlobalStaffing.Common.ConvertDecimal(R("amount"))
            ProfileType = GlobalStaffing.Common.ConvertInteger(R("type"))
            LastTransaction = GlobalStaffing.Common.ConvertDate(R("lastTransaction"))
            NextTransaction = GlobalStaffing.Common.ConvertDate(R("nextTransaction"))

            PublicInvoiceID = GlobalStaffing.Common.ConvertInteger(R("PublicInvoiceID"))
            PrivateInvoiceID = GlobalStaffing.Common.ConvertInteger(R("PrivateInvoiceID"))
        End Sub

        Public Property ScheduleID As Integer
        Public Property CreateDate As Date
        Public Property ProfileID As Integer
        Public Property StartDate As Date
        Public Property Interval As Integer
        Public Property CoinCode As String
        Public Property Network As String
        Public Property Amount As Decimal
        Public Property ProfileType As Integer
        Public Property LastTransaction As Date
        Public Property NextTransaction As Date

        Public Property PublicInvoiceID As Integer
        Public Property PrivateInvoiceID As Integer
    End Class
End Class
