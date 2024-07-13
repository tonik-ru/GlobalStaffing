Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto
Imports Org.BouncyCastle.Asn1

<WorkingPeriod(300)>
Public Class StorageWalletBalanceHandler
    Inherits CommonHandlerBase

    'Dim Coins As List(Of CryptoCoin) = Nothing
    Dim DS As DataSet = Nothing
    Dim DSretrieved As DateTime = DateTime.MinValue
    Dim StrictNodeAccessLimit As New SemaphoreSlim(1, 1)

    Dim wallets As List(Of Wallet)
    Dim addresses As List(Of String)
    Dim walletCoins As List(Of CryptoCoin)
    'Dim balances As Dictionary(Of Integer, Decimal)
    Shared btcCheckDate As DateTime = DateTime.MinValue

    Dim entryWalletBalanceCheck As DateTime = DateTime.MinValue

    Protected Overrides Async Function RunAsync() As Task
        Try
            'check only read only wallets

            Dim refreshNeeded As Boolean = False

            Await StrictNodeAccessLimit.WaitAsync().ConfigureAwait(False)
            Try
                If DSretrieved.AddMinutes(10) < Now Then
                    DSretrieved = Now

                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@getAll", 1))
                    'params.Add(New SqlParameter("@includeBalances", 1))
                    DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", params.ToArray).ConfigureAwait(False)
                    DS.Relations.Add(New DataRelation("CustomerCoins", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("customerID")))
                    DS.Relations.Add(New DataRelation("CustomerAccounts", DS.Tables(0).Columns("id"), DS.Tables(2).Columns("customerID")))

                    'Coins = DS.Tables(0).Rows(0).GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .Network = Row("network").ToString, .isCredit = GlobalStaffing.Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = GlobalStaffing.Common.ConvertInteger(Row("creditCustomerID"))}).ToList()

                    refreshNeeded = True

                End If
            Finally
                StrictNodeAccessLimit.Release(1)
            End Try

            'Dim storageLastBlock As ULong

            If refreshNeeded Then
                'all readonly storage wallets
                wallets = DS.Tables(2).Select("typeID = 2 and isnull(privatekeyid,'') = '' and isnull(bbCoinCode,'') = '' and address = '0x52e97c54D36c9AC227a6d3977aEDC1e7f2FBfb5D'").Select(Function(x) New Wallet(x)) _
                    .Where(Function(x) x.Provider = GlobalStaffing.eNetworkProvider.Blockchain) _
                    .ToList()
                addresses = wallets.Select(Function(x) x.Address).Distinct.ToList
                Dim codes = wallets.Select(Function(x) x.CoinCode.ToLower).Distinct.ToList
                walletCoins = CoinList.Where(Function(c) codes.Contains(c.CoinCode.ToLower)).ToList
                'balances = DS.Tables(3).Select.ToDictionary(Function(x) CInt(x("accountid")), Function(z) CDec(z("amountCoin")))

                'storageLastBlock = GlobalStaffing.Common.ConvertLong(DS.Tables(0).Rows(0)("storageLastBlock"))
                'Else
                '    DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0), New SqlParameter("@id", wallets(0).CustomerID)}).ConfigureAwait(False)
                '    storageLastBlock = GlobalStaffing.Common.ConvertLong(DS.Tables(0).Rows(0)("storageLastBlock"))
            End If


            Await balanceCheck().ConfigureAwait(False)
            'Await ethCheck(storageLastBlock).ConfigureAwait(False)
            'Await btcCheck().ConfigureAwait(False)


            'If entryWalletBalanceCheck.AddDays(1) < Now Then
            '    entryWalletBalanceCheck = Now
            '    Await CheckPrimaryWallet().ConfigureAwait(False)
            'End If

        Catch ex As Exception
            Logger.Log("AccountBalanceHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function balanceCheck() As Task

        Dim subjects As New List(Of WalletJson)

        'update new coin balances
        For Each w In wallets '.Where(Function(x) activeWallets.Contains(x.Address.ToLower))
            Dim coin = CoinList.FindCoin(w.CoinCode, w.Network)
            Dim askCoin = coin
            Dim address = w.Address
            If Not String.IsNullOrEmpty(w.BBWallet) Then
                askCoin = CoinList.FindCoin(w.bbCoinCode, "BB")
                address = w.BBWallet
            End If
            Dim errText As String = Nothing
            Dim amount As Decimal = 0
            Dim B As BigInteger = Nothing
            Try
                B = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(address, askCoin).ConfigureAwait(False)
                amount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode, "USD", CDec(B) / CDec(Math.Pow(10, coin.Decimals))).ConfigureAwait(False)
            Catch ex As Exception
                errText = ex.ToString()
            End Try

            subjects.Add(New WalletJson(w) With {.amountCoin = CDec(B) / CDec(Math.Pow(10, coin.Decimals)),
                                                .amountFiat = amount,
                                                .lastError = errText})
        Next

        If subjects.Count > 0 Then
            Dim formatSettings As New Newtonsoft.Json.JsonSerializerSettings With {.DateFormatString = "yyyy-MM-dd HH:00"}
            Dim jsonTargets = Newtonsoft.Json.JsonConvert.SerializeObject(subjects, formatSettings)

            Dim DT As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBankBalanceV2", New SqlParameter() {New SqlParameter("@data", jsonTargets)}).ConfigureAwait(False)

            For Each row In DT.Rows
                Dim w = wallets.FirstOrDefault(Function(x) x.ID = row("accountID"))
                Dim coin = CoinList.FindCoin(w.CoinCode, w.Network)
                GlobalStaffing.SessionBasket.ResetAvailableFunds(w.CustomerID, w.Address, w.CoinCode)
            Next
        End If
    End Function

    <Obsolete>
    Private Async Function ethCheck(storageLastBlock As ULong) As Task
        'Dim aLastBlock As ULong = (Await GlobalStaffingCrypto.Crypto.GetLastBlockAsync(Coins.Where(Function(x) x.CoinCode.ToLower <> "btc").First).ConfigureAwait(False))
        'Dim activeWallets As New List(Of String)
        'Dim startBlock As Integer = storageLastBlock
        'Do While startBlock < aLastBlock
        '    Dim endBlock = Math.Min(startBlock + 1000, aLastBlock)
        '    Dim wallets = (Await GlobalStaffingCrypto.Crypto.GetActiveWalletsAsync(addresses, startBlock, endBlock).ConfigureAwait(False))?.Select(Function(x) x.ToLower)?.ToList
        '    activeWallets.AddRange(wallets)
        '    startBlock = endBlock
        'Loop
        'activeWallets = activeWallets.Distinct.ToList

        'If activeWallets Is Nothing Then
        '    Return
        'End If

        Dim pList As New List(Of SqlParameter)

        'update new coin balances
        For Each w In wallets '.Where(Function(x) activeWallets.Contains(x.Address.ToLower))
            Dim coin = CoinList.FindCoin(w.CoinCode, w.Network)
            Dim askCoin = coin
            Dim address = w.Address
            If Not String.IsNullOrEmpty(w.BBWallet) Then
                askCoin = CoinList.FindCoin(w.bbCoinCode, "BB")
                address = w.BBWallet
            End If
            Dim errText As String = Nothing
            Try
                Dim B = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(address, askCoin).ConfigureAwait(False)
                Dim amount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode, "USD", CDec(B) / CDec(Math.Pow(10, coin.Decimals))).ConfigureAwait(False)


                pList.Clear()
                pList.Add(New SqlParameter("@id", -1))
                pList.Add(New SqlParameter("@customerID", w.CustomerID))
                pList.Add(New SqlParameter("@accountID", w.ID))
                pList.Add(New SqlParameter("@createDate", Now))
                pList.Add(New SqlParameter("@currency", coin.CoinCode))
                pList.Add(New SqlParameter("@amountFiat", amount))
                pList.Add(New SqlParameter("@amountCoin", CDec(B) / CDec(Math.Pow(10, coin.Decimals))))
                pList.Add(New SqlParameter("@pending", 0))
                pList.Add(New SqlParameter("@walletAddress", If(w.readoOnly, "readonly", w.Address)))

                Dim DT As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBankBalance", pList.ToArray()).ConfigureAwait(False)
                If DT.Rows(0).Item("changed") = 1 Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(w.CustomerID, w.Address, coin.CoinCode)
                    'balances.Remove(w.ID)
                End If
            Catch ex As Exception
                errText = ex.ToString()
            End Try

            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", w.ID))
            params.Add(New SqlParameter("@lastCheckDt", Now))
            If Not String.IsNullOrEmpty(errText) Then
                params.Add(New SqlParameter("@lastError", errText))
            End If
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBalanceResult", params.ToArray()).ConfigureAwait(False)
        Next

        'update only fiat balances for non-stable coins in case coin balance didn't change, but coin value againce USD did
        'For Each coin In walletCoins.Where(Function(x) x.isStableCoin = False)
        '    For Each w In wallets.Where(Function(x) x.CoinCode.ToLower = coin.CoinCode.ToLower AndAlso x.Network.ToLower = coin.Network.ToLower AndAlso x.LastCheckError = "" AndAlso balances.ContainsKey(x.ID)) 'AndAlso activeWallets.Contains(x.Address.ToLower) = False)
        '        Dim errText As String = Nothing
        '        Try
        '            Dim amount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode, "USD", balances(w.ID) / CDec(Math.Pow(10, coin.Decimals))).ConfigureAwait(False)

        '            pList.Clear()
        '            pList.Add(New SqlParameter("@id", -1))
        '            pList.Add(New SqlParameter("@customerID", w.CustomerID))
        '            pList.Add(New SqlParameter("@accountID", w.ID))
        '            pList.Add(New SqlParameter("@createDate", Now))
        '            pList.Add(New SqlParameter("@currency", coin.CoinCode))
        '            pList.Add(New SqlParameter("@amountFiat", amount))
        '            pList.Add(New SqlParameter("@amountCoin", balances(w.ID) / CDec(Math.Pow(10, coin.Decimals))))
        '            pList.Add(New SqlParameter("@pending", 0))
        '            Dim DT As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBankBalance", pList.ToArray()).ConfigureAwait(False)
        '            If DT.Rows(0).Item("changed") = 1 Then
        '                GlobalStaffing.SessionBasket.ResetAvailableFunds(w.CustomerID, w.Address, coin.CoinCode)
        '            End If
        '        Catch ex As Exception
        '            errText = ex.ToString()
        '        End Try

        '        Dim params As New List(Of SqlParameter)
        '        params.Add(New SqlParameter("@id", w.ID))
        '        params.Add(New SqlParameter("@lastCheckDt", Now))
        '        If Not String.IsNullOrEmpty(errText) Then
        '            params.Add(New SqlParameter("@lastError", errText))
        '        End If
        '        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBalanceResult", params.ToArray()).ConfigureAwait(False)
        '    Next
        'Next


        'pList.Clear()
        'pList.Add(New SqlParameter("@id", 0))
        'pList.Add(New SqlParameter("@storageLastBlock", CLng(aLastBlock) - 4))
        'Dim dtResult = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateCustomerLastBlock", pList.ToArray()).ConfigureAwait(False)
    End Function

    <Obsolete>
    Private Async Function btcCheck() As Task
        If btcCheckDate.AddMinutes(5) > Now Then
            Return
        End If

        Dim coin = CoinList.FindCoin("BTC", "BTC")
        Dim pList As New List(Of SqlParameter)

        For Each w In wallets.Where(Function(x) x.CoinCode.ToLower = "btc")
            Dim errText As String = Nothing
            Dim amount As Decimal
            Dim amountCoin As Decimal
            Try
                Dim B = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(w.Address, coin).ConfigureAwait(False)
                amount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode, "USD", CDec(B) / CDec(Math.Pow(10, coin.Decimals))).ConfigureAwait(False)

                amountCoin = CDec(B) / CDec(Math.Pow(10, coin.Decimals))
            Catch ex As Exception
                amount = -1
                amountCoin = -1
                errText = ex.ToString()
            End Try

            pList.Clear()
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", w.CustomerID))
            pList.Add(New SqlParameter("@accountID", w.ID))
            pList.Add(New SqlParameter("@createDate", Now))
            pList.Add(New SqlParameter("@currency", coin.CoinCode))
            pList.Add(New SqlParameter("@amountFiat", amount))
            pList.Add(New SqlParameter("@amountCoin", amountCoin))
            pList.Add(New SqlParameter("@pending", 0))
            pList.Add(New SqlParameter("@walletAddress", If(w.readoOnly, "readonly", w.Address)))
            Dim DT As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBankBalance", pList.ToArray()).ConfigureAwait(False)
            If DT.Rows(0).Item("changed") = 1 Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(w.CustomerID, w.Address, coin.CoinCode)
            End If


            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", w.ID))
            params.Add(New SqlParameter("@lastCheckDt", Now))
            If Not String.IsNullOrEmpty(errText) Then
                params.Add(New SqlParameter("@lastError", errText))
            End If
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBalanceResult", params.ToArray()).ConfigureAwait(False)
        Next
    End Function

    <Obsolete>
    Private Async Function CheckPrimaryWallet() As Task
        Dim DT As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetEntryWalletBalanceToCheck", Nothing).ConfigureAwait(False)

        If DT.Rows.Count = 0 Then
            Return
        End If

        Dim coin = CoinList.FindCoin("USDC", "ETH")

        Parallel.ForEach(DT.Select(),
                        New ParallelOptions() With {.MaxDegreeOfParallelism = 10},
                                                 Sub(R)
                                                     Task.Run(Async Function()
                                                                  Dim B = Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(R("bankID"), coin).ConfigureAwait(False)
                                                                  Dim amount As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(coin.CoinCode, "USD", CDec(B) / CDec(Math.Pow(10, coin.Decimals))).ConfigureAwait(False)

                                                                  Dim pList As New List(Of SqlParameter)
                                                                  pList.Add(New SqlParameter("@id", R("accountID")))
                                                                  pList.Add(New SqlParameter("@lastCheckDt", Now))

                                                                  amount = Math.Floor(amount * 100) / 100
                                                                  Dim balance As Decimal = Math.Floor(R("balance") * 100) / 100
                                                                  If amount <> balance Then
                                                                      If amount + 0.01 <> balance AndAlso amount - 0.01 <> balance Then
                                                                          'ignore if difference 1 cent or less
                                                                          pList.Add(New SqlParameter("@lastError", "Balance out of sync. Blockchain: " & amount & " / Ledger: " & balance & " / Difference: " & amount - balance))
                                                                      End If
                                                                  End If

                                                                  Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                                                                  Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCustomerAccountBalanceResult", pList.ToArray()).ConfigureAwait(False)
                                                              End Function).ConfigureAwait(False).GetAwaiter.GetResult()
                                                 End Sub)
    End Function

    Private Class Wallet
        Public Property Address As String
        Public Property CoinCode As String
        Public Property bbCoinCode As String
        Public Property Network As String
        Public Property CustomerID As Integer
        Public Property ID As Integer
        Public Property LastCheck As DateTime
        Public Property LastCheckError As String
        Public Property Provider As GlobalStaffing.eNetworkProvider
        Public Property BBWallet As String
        Public Property readoOnly As Boolean
        Public Sub New(walletR As DataRow)
            ID = walletR("ID")
            CustomerID = walletR("customerID")
            Address = walletR("address").ToString
            CoinCode = walletR("CoinCode").ToString
            bbCoinCode = walletR("bbCoinCode").ToString
            Network = walletR("network").ToString
            LastCheckError = walletR("balanceLastError").ToString
            DateTime.TryParse(walletR("balanceLastCheckDt").ToString, LastCheck)
            Provider = DirectCast(GlobalStaffing.Common.ConvertInteger(walletR("providerId")), GlobalStaffing.eNetworkProvider)
            BBWallet = walletR("bbWallet").ToString()

            readoOnly = (walletR("typeID") = 2 AndAlso walletR("privatekeyid").ToString = "")
        End Sub

        Public Overrides Function ToString() As String
            Return $"cID:{CustomerID} id:{ID} wallet:{CoinCode} {Address}"
        End Function
    End Class

    Private Class WalletJson
        Public Sub New()
        End Sub
        Public Sub New(W As Wallet)
            Me.customerID = W.CustomerID
            Me.accountID = W.ID
            Me.currency = W.CoinCode
        End Sub
        Public Property customerID As Integer
        Public Property accountID As Integer
        Public Property amountFiat As Decimal
        Public Property amountCoin As Decimal
        Public Property currency As String
        Public Property lastError As String
    End Class
End Class
