
Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<DailyStartTime("1 am")>
Public Class CommissionHandler
    Inherits CommonHandlerBase

    Private Shared _EthReplenishment As EthReplenishment
    Private Shared _MasterAccount As GlobalStaffing.Account
    Private Shared _MasterCustomer As GlobalStaffing.Customer

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim Account As Account = Await MasterAccount.ConfigureAwait(False)

            Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCommission", New SqlParameter() {New SqlParameter("@forPayout", 1), New SqlParameter("@sourceWallet", Account.Address)}).ConfigureAwait(False)
            For Each R As DataRow In DS.Tables(0).Rows
                Dim tID As Integer = GlobalStaffing.Common.ConvertInteger(R("payoutTransactionID"))

                If tID = 0 Then
                    Dim dt As DataTable

                    If R("incomeProfileID").ToString = "" Then 'create commission income profile
                        Dim params As New List(Of SqlParameter)
                        params = New List(Of SqlParameter)
                        params.Add(New SqlParameter("@id", -1))
                        params.Add(New SqlParameter("@versionStamp", 0))
                        params.Add(New SqlParameter("@customerID", R("customerID")))
                        params.Add(New SqlParameter("@addressID", R("incomeAddessID")))
                        params.Add(New SqlParameter("@publicAddressID", R("incomePublicAddressID")))
                        params.Add(New SqlParameter("@type", 1))
                        params.Add(New SqlParameter("@name", "Commission"))
                        params.Add(New SqlParameter("@destinationWallet", R("bankID")))
                        params.Add(New SqlParameter("@createBy", DBNull.Value))
                        params.Add(New SqlParameter("@toCoinCode", "USDC"))
                        params.Add(New SqlParameter("@fiatLimit7day", 0))
                        params.Add(New SqlParameter("@fiatLimit30day", 0))
                        params.Add(New SqlParameter("@locked", 1))
                        params.Add(New SqlParameter("@incomingWallet", Account.Address))
                        params.Add(New SqlParameter("@anonymousType", 0))
                        dt = Await DB.ExecuteDTAsync(CN, "spSaveProfile", params.ToArray).ConfigureAwait(False)
                    End If

                    Dim coin = CoinList.FindCoin(Account.CoinCode, Account.Network)

                    Await ReplenishmentHandler.ReplenishGasIfNeeded(Nothing, 0, 0, 0, EthReplenishment, Account.Address, "USD", New Numerics.BigInteger(0 * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))), coin, "", True).ConfigureAwait(False)

                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@id", -1))
                    pList.Add(New SqlParameter("@customerID", _MasterCustomer.ID))
                    pList.Add(New SqlParameter("@fromWallet", _MasterAccount.Address))
                    pList.Add(New SqlParameter("@toWallet", R("bankID")))
                    pList.Add(New SqlParameter("@fromCoinCode", Account.CoinCode))
                    pList.Add(New SqlParameter("@toCoinCode", Account.CoinCode))
                    pList.Add(New SqlParameter("@fromAmount", R("amount")))
                    pList.Add(New SqlParameter("@fromAmountFixed", 1))
                    pList.Add(New SqlParameter("@toAmount", 0))
                    pList.Add(New SqlParameter("@type", eTransactionType.Vendor))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    pList.Add(New SqlParameter("@destinationProfileID", DS.Tables(1).Rows(0).Item("id")))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@transactionSpeeed", eTransferSpeed.Normal))
                    If _MasterAccount.IsBB Then
                        pList.Add(New SqlParameter("@fromWalletBB", _MasterAccount.bbWallet))
                    End If
                    If R("bbWallet").ToString <> "" Then
                        pList.Add(New SqlParameter("@toWalletBB", R("bbWallet").ToString))
                    End If
                    dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
                    tID = CInt(dt.Rows(0)("id"))

                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCommission", New SqlParameter() {New SqlParameter("@ids", R("ids")), New SqlParameter("payoutTransactionID", tID)}).ConfigureAwait(False)
                    Await Task.Delay(2000).ConfigureAwait(False)
                End If

                While True
                    Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", _MasterCustomer.ID), New SqlParameter("@type", -1), New SqlParameter("@id", tID)}).ConfigureAwait(False)
                    If DT.Rows.Count > 0 Then
                        Dim currentTransaction = New Transaction(CN, DT.Rows(0))
                        If currentTransaction.confirmStatus = eTransactionStatus.Complete Then
                            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveCommission", New SqlParameter() {New SqlParameter("@ids", R("ids")), New SqlParameter("@status", 2)}).ConfigureAwait(False)
                        ElseIf currentTransaction.confirmStatus = eTransactionStatus.Cancelled Then
                            Throw New Exception("Transaction ID " & currentTransaction.id & " cancelled.  Commission IDs affected: " & R("ids"))
                        Else
                            Await Task.Delay(30000).ConfigureAwait(False)
                        End If
                    Else
                        Exit While
                    End If
                End While

            Next
        Catch ex As Exception
            Logger.Log("CommissionHandler.RunAsync", ex)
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
            'Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals")))}).ToList()

            _MasterAccount = _MasterCustomer.EntryWallet
            _MasterAccount.Address = R("entryWallet").ToString
        End If
        Return _MasterAccount
    End Function
End Class
