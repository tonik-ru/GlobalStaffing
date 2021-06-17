
Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<WorkingPeriod(900)>
Public Class ReserveHandler
    Inherits CommonHandlerBase

    Private Shared _EthReplenishment As EthReplenishment
    Private Shared _MasterAccount As GlobalStaffing.Account
    Private Shared _MasterCustomer As GlobalStaffing.Customer
    Private Shared Coins As List(Of CryptoCoin)

    Protected Overrides Async Function RunAsync() As Task
        'Return


        Try
            ReservePools = Await GlobalStaffing.ReservePoolMgr.LoadAsync.ConfigureAwait(False)

            For Each P In ReservePools
                Dim Pool As GlobalStaffing.ReservePool = Await GlobalStaffing.ReservePoolMgr.ReservePoolAsync(P.ID, "").ConfigureAwait(False)

                For Each W In Pool.Wallets
                    Dim coin = CoinList.FirstOrDefault(Function(x) x.CoinCode.ToLower = W.coinCode.ToLower)
                    Dim newBalance As Decimal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                    'Dim newPending As Decimal
                    If newBalance <> W.WalletBalance Then
                        'Using CN
                        '    Dim DT As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("@walletID", W.ID)}).ConfigureAwait(False)
                        '    Dim Wallet As New GlobalStaffing.ReserveWallet(DT.Rows(0))
                        '    newPending = DT.Rows(0).Item("pendingBalance")
                        'End Using

                        Await GlobalStaffing.ReservePoolMgr.SetWalletBalance(W, newBalance).ConfigureAwait(False)
                    End If

                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", W.ID))
                    pList.Add(New SqlParameter("@balance", W.WalletBalance))
                    pList.Add(New SqlParameter("@balanceLastcheck", Now))

                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pList.ToArray).ConfigureAwait(False)
                Next

                If P.ReserveUSDC - P.AvailableReserve("USDC") > 1000 Then
                    Dim PP = ReservePools.FirstOrDefault(Function(X) X.ID = Pool.ID)
                    Dim W As ReserveWallet = PP.Wallets.Where(Function(x) x.coinCode = "USDC").OrderByDescending(Function(x) x.WalletBalance).First
                    Await ReplenishReserve(P.ReserveUSDC - P.AvailableReserve("USDC"), W.ReplenishProfileID, W.address, "USDC").ConfigureAwait(False)
                End If
                If P.ReserveUSDT - P.AvailableReserve("USDT") > 1000 Then
                    Dim PP = ReservePools.FirstOrDefault(Function(X) X.ID = Pool.ID)
                    Dim W As ReserveWallet = PP.Wallets.Where(Function(x) x.coinCode = "USDT").OrderByDescending(Function(x) x.WalletBalance).First
                    Await ReplenishReserve(P.ReserveUSDT - P.AvailableReserve("USDT"), W.ReplenishProfileID, W.address, "USDT").ConfigureAwait(False)
                End If

                Dim dollars As Decimal = CoinRates.GetAmountFromCoinAsync("ETH", "USD", Pool.AvailableReserve("ETH")).GetAwaiter.GetResult
                If P.ReserveETH - dollars > 1000 Then
                    Dim PP = ReservePools.FirstOrDefault(Function(X) X.ID = Pool.ID)
                    Dim W As ReserveWallet = PP.Wallets.Where(Function(x) x.coinCode = "ETH").OrderByDescending(Function(x) x.WalletBalance).First
                    Await ReplenishReserve(P.ReserveETH - dollars, W.ReplenishProfileID, W.address, "ETH").ConfigureAwait(False)
                End If

                dollars = CoinRates.GetAmountFromCoinAsync("BTC", "USD", Pool.AvailableReserve("BTC")).GetAwaiter.GetResult
                If P.ReserveBTC - dollars > 1000 Then
                    Dim PP = ReservePools.FirstOrDefault(Function(X) X.ID = Pool.ID)
                    Dim W As ReserveWallet = PP.Wallets.Where(Function(x) x.coinCode = "BTC").OrderByDescending(Function(x) x.WalletBalance).First
                    Await ReplenishReserve(P.ReserveBTC - dollars, W.ReplenishProfileID, W.address, "BTC").ConfigureAwait(False)
                End If
            Next


        Catch ex As Exception
            Logger.Log("ReserveHandler.RunAsync", ex)
        End Try
    End Function

    Public ReadOnly Property EthReplenishment As EthReplenishment
        Get
            If _EthReplenishment Is Nothing Then
                _EthReplenishment = New EthReplenishment
                _EthReplenishment.AmountFiat = ConfigurationManager.AppSettings.Item("EthReplenishmentAmount")
                _EthReplenishment.LowLimit = ConfigurationManager.AppSettings.Item("EthReplenishmentLowLimit")
                _EthReplenishment.FromAddress = ConfigurationManager.AppSettings.Item("EthReplenishmentFromAddress")
                _EthReplenishment.PrivateKey = ConfigurationManager.AppSettings.Item("EthReplenishmentPrivateKey")
            End If

            Return _EthReplenishment
        End Get
    End Property
    Public Async Function MasterAccount() As Task(Of GlobalStaffing.Account)
        If _MasterAccount Is Nothing Then
            Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0), New SqlParameter("@masterOnly", 1)}).ConfigureAwait(False)
            DS.Relations.Add(New DataRelation("CustomerCoins", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("customerID")))
            DS.Relations.Add(New DataRelation("CustomerAccounts", DS.Tables(0).Columns("id"), DS.Tables(2).Columns("customerID")))

            Dim R As DataRow = DS.Tables(0).Rows(0)

            _MasterCustomer = New GlobalStaffing.Customer(R, R.GetChildRows("CustomerCoins"), R.GetChildRows("CustomerAccounts"))
            Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb")}).ToList()

            _MasterAccount = _MasterCustomer.EntryWallet
            _MasterAccount.Address = R("entryWallet").ToString
        End If
        Return _MasterAccount
    End Function

    Private Async Function ReplenishReserve(AmountFiat As Decimal, ProfileID As Integer, ToAddress As String, ToCoinCode As String) As Task(Of Boolean)
        Dim Account As Account = Await MasterAccount.ConfigureAwait(False)

        Dim DT = (Await SessionBasket.ProfilesForCustomerAsync(_MasterCustomer.ID)).Tables(0)
        Dim rows As DataRow() = DT.Select("id=" & ProfileID)
        Dim Profile = New DestinationProfile(rows(0))

        Dim coin As CryptoCoin = Coins.FirstOrDefault(Function(x) x.CoinCode.ToLower = Account.CoinCode.ToLower)
        Dim bal As Decimal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(Account.Address, coin).ConfigureAwait(False))
        bal = bal / CDec(Math.Pow(10, coin.Decimals))

        If AmountFiat > bal Then
            Return False
        End If
        Await ReplenishmentHandler.ReplenishGasIfNeeded(Nothing, 0, 0, 0, EthReplenishment, Account.Address, "USD", New Numerics.BigInteger(0 * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))), Account.CoinCode, "", True).ConfigureAwait(False)

        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", -1))
        pList.Add(New SqlParameter("@customerID", _MasterCustomer.ID))
        pList.Add(New SqlParameter("@fromWallet", _MasterAccount.Address))
        pList.Add(New SqlParameter("@toWallet", ToAddress))
        pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
        pList.Add(New SqlParameter("@toCoinCode", ToCoinCode))
        pList.Add(New SqlParameter("@fromAmount", AmountFiat))
        pList.Add(New SqlParameter("@fromAmountFixed", 1))
        pList.Add(New SqlParameter("@toAmount", 0))
        pList.Add(New SqlParameter("@type", eTransactionType.Vendor))
        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
        pList.Add(New SqlParameter("@confirmDate", Now))
        pList.Add(New SqlParameter("@destinationProfileID", Profile.ID))
        pList.Add(New SqlParameter("@createBy", DBNull.Value))
        pList.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Fast))

        DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
        Dim tID = CInt(dt.Rows(0)("id"))

        Dim PublicInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
        Dim PrivateInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}
        Dim SalesInvoice = New Invoice With {.Items = New List(Of InvoiceItem)}

        PrivateInvoice.AddressID = Profile.addressID
        PrivateInvoice.ExchangeFee = 0
        PrivateInvoice.NetworkFee = 0
        Dim newItem As New InvoiceItem
        newItem.Item = Profile.Name
        newItem.Price = AmountFiat
        newItem.Qty = 1
        newItem.Description = ""
        PrivateInvoice.Items.Add(newItem)


        PublicInvoice.AddressID = Profile.publicAddressID
        PublicInvoice.ExchangeFee = 0
        PublicInvoice.NetworkFee = 0
        newItem = New InvoiceItem
        newItem.Item = Profile.Name
        newItem.Price = AmountFiat
        newItem.Qty = 1
        newItem.Description = ""
        PublicInvoice.Items.Add(newItem)


        SalesInvoice.AddressID = Profile.publicAddressID
        SalesInvoice.ExchangeFee = 0
        SalesInvoice.NetworkFee = 0
        newItem = New InvoiceItem
        newItem.Item = Profile.Name
        newItem.Price = AmountFiat
        newItem.Qty = 1
        newItem.Description = ""
        SalesInvoice.Items.Add(newItem)

        PrivateInvoice.Save(CN, 1, tID, _MasterCustomer.ID)
        If _MasterCustomer.HasPublicInvoice Then
            PublicInvoice.Save(CN, 2, tID, _MasterCustomer.ID)
            SalesInvoice.Save(CN, 3, tID, _MasterCustomer.ID)
        End If

        Return True
    End Function

    Public Shared ReservePools As List(Of GlobalStaffing.ReservePool)
End Class
