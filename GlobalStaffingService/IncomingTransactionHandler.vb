Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

Public Class IncomingTransactionHandler
    Public Shared Async Function RunAsync() As Task
        Try
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim ds As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0)})
            'ds.Tables(0).TableName = "Customers"
            'ds.Tables(1).TableName = "Coins"
            ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))

            Dim tasks = ds.Tables(0).Select.Select(Function(x) RunAsync(x))
            Await Task.WhenAll(tasks)

            'Parallel.ForEach(ds.Tables(0).Select, Sub(R As DataRow) Run(R))

        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler", ex)
        End Try
    End Function

    Private Sub New()

    End Sub

    Property CustomerID As Integer
    'Property Name As String
    Property IncomingAddress As String
    Property PrivateKeyID As String
    Property PrivateKey As String
    Property ServiceAddress As String
    Property ServiceFee As Decimal
    Property TaxFee As Decimal
    Property FiatCode As String
    Property StartDate As Date
    Property Coins As List(Of CryptoCoin)
    Property CN As SqlConnection

    Private Shared Async Function RunAsync(R As DataRow) As Task
        Try
            Dim instance As New IncomingTransactionHandler()

            instance.CustomerID = GlobalStaffing.Common.ConvertInteger(R("id"))
            'instance.Name = GlobalStaffing.Common.ConvertString(R("name"))
            instance.IncomingAddress = GlobalStaffing.Common.ConvertString(R("entryWallet"))
            instance.PrivateKeyID = GlobalStaffing.Common.ConvertString(R("privateKeyID"))
            instance.PrivateKey = GetPrivateKey(instance.PrivateKeyID)
            instance.ServiceAddress = GlobalStaffing.Common.ConvertString(R("serviceWallet"))
            instance.ServiceFee = GlobalStaffing.Common.ConvertDecimal(R("serviceFee"))
            instance.TaxFee = GlobalStaffing.Common.ConvertDecimal(R("taxFee"))
            instance.FiatCode = GlobalStaffing.Common.ConvertString(R("fiatCode"))
            instance.StartDate = GlobalStaffing.Common.ConvertDate(R("startDate"))
            instance.Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = GlobalStaffing.Common.ConvertDecimal(Row("decimals"))}).ToList()
            instance.CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Await instance.GetNewTransactionsAsync()
        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler", ex)
        End Try
    End Function

    Private Async Function GetNewTransactionsAsync() As Task
        Try
            If StartDate > Now Then Return
            Dim trans = Await Crypto.GetNewTransactionsAsync(IncomingAddress, Coins, StartDate.ToUniversalTime)

            For Each T In trans
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", -1))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@fromWallet", T.From))
                pList.Add(New SqlParameter("@toWallet", T.To))
                pList.Add(New SqlParameter("@coinCode", T.Coin.CoinCode))
                pList.Add(New SqlParameter("@amount", CDec(T.Amount / Math.Pow(10, T.Coin.Decimals))))
                pList.Add(New SqlParameter("@amountFiat", Await GlobalStaffing.CoinRates.GetRateCoinMarketCapAsync(T.Coin.CoinCode, FiatCode)))
                pList.Add(New SqlParameter("@txID", T.TxID))
                'pList.Add(New SqlParameter("@confirmStatus", -1))
                'pList.Add(New SqlParameter("@confirmDate", -1))
                'pList.Add(New SqlParameter("@createBy", -1))
                'pList.Add(New SqlParameter("@notes", -1))
                Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spInsertIncomingTransaction", pList.ToArray())
                Dim newID = dt.Rows(0)("id")
                Dim oldID = dt.Rows(0)("oldID")
                If Not Convert.IsDBNull(newID) AndAlso Not Convert.IsDBNull(oldID) AndAlso CInt(newID) <> CInt(oldID) Then
                    If ServiceFee > 0 Then
                        Await CreateServiceFeeTransactionAsync(T)
                    End If
                    If TaxFee > 0 Then
                        Await CreateTaxFeeTransactionAsync(T)
                    End If
                End If
            Next

        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler.GetNewTransactions", ex)
        End Try
    End Function

    Private Async Function CreateServiceFeeTransactionAsync(ev As TransferEvent) As Task
        Try
            Dim amount As Decimal = ev.Amount * ServiceFee / 100D
            Dim t = Await Crypto.SendAsync(IncomingAddress, PrivateKey, ServiceAddress, ev.Coin, amount)

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@fromWallet", t.From))
            pList.Add(New SqlParameter("@toWallet", t.To))
            pList.Add(New SqlParameter("@coinCode", t.Coin.CoinCode))
            pList.Add(New SqlParameter("@amount", CDec(t.Amount / Math.Pow(10, t.Coin.Decimals))))
            pList.Add(New SqlParameter("@amountFiat", GlobalStaffing.CoinRates.GetRateCoinMarketCap(t.Coin.CoinCode, FiatCode)))
            pList.Add(New SqlParameter("@txID", t.TxID))
            pList.Add(New SqlParameter("@type", 2))
            'pList.Add(New SqlParameter("@confirmStatus", -1))
            'pList.Add(New SqlParameter("@confirmDate", -1))
            'pList.Add(New SqlParameter("@createBy", -1))
            'pList.Add(New SqlParameter("@notes", -1))
            Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray())
        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler.CreateServiceFeeTransaction", ex)
        End Try
    End Function

    Private Async Function CreateTaxFeeTransactionAsync(ev As TransferEvent) As Task
        Try
            Dim amount As Decimal = ev.Amount * TaxFee / 100D
            Dim t = Await Crypto.SendAsync(IncomingAddress, PrivateKey, ServiceAddress, ev.Coin, amount)

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@fromWallet", t.From))
            pList.Add(New SqlParameter("@toWallet", t.To))
            pList.Add(New SqlParameter("@coinCode", t.Coin.CoinCode))
            pList.Add(New SqlParameter("@amount", CDec(t.Amount / Math.Pow(10, t.Coin.Decimals))))
            pList.Add(New SqlParameter("@amountFiat", Await GlobalStaffing.CoinRates.GetRateCoinMarketCapAsync(t.Coin.CoinCode, FiatCode)))
            pList.Add(New SqlParameter("@txID", t.TxID))
            pList.Add(New SqlParameter("@type", 3))
            'pList.Add(New SqlParameter("@confirmStatus", -1))
            'pList.Add(New SqlParameter("@confirmDate", -1))
            'pList.Add(New SqlParameter("@createBy", -1))
            'pList.Add(New SqlParameter("@notes", -1))
            Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray())
        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler.CreateTaxFeeTransaction", ex)
        End Try
    End Function

    Private Shared Function GetPrivateKey(privateKeyID As String) As String
        'TODO Get from Vault
        Return privateKeyID
    End Function
End Class
