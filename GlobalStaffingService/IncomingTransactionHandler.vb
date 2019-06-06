Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

Public Class IncomingTransactionHandler
    Public Shared Sub Run()
        Try
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim ds As DataSet = GlobalStaffing.DB.ExecuteDS(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 0)})
            'ds.Tables(0).TableName = "Customers"
            'ds.Tables(1).TableName = "Coins"
            ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
            Parallel.ForEach(ds.Tables(0).Select, Sub(R As DataRow) Run(R))

        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler", ex)
        End Try
    End Sub

    Private Shared Sub Run(R As DataRow)
        Dim id As Integer = GlobalStaffing.Common.ConvertInteger(R("id"))
        Dim name As String = GlobalStaffing.Common.ConvertString(R("name"))
        Dim incomingAddress As String = GlobalStaffing.Common.ConvertString(R("entryWallet"))
        Dim privateKeyID As String = GlobalStaffing.Common.ConvertString(R("privateKeyID"))
        Dim privateKey As String = GetPrivateKey(privateKeyID)
        Dim serviceAddress As String = GlobalStaffing.Common.ConvertString(R("serviceWallet"))
        Dim serviceFee As Decimal = GlobalStaffing.Common.ConvertDecimal(R("serviceFee"))
        Dim taxFee As Decimal = GlobalStaffing.Common.ConvertDecimal(R("taxFee"))
        Dim fiatCode As String = GlobalStaffing.Common.ConvertString(R("fiatCode"))
        Dim startDate As Date = GlobalStaffing.Common.ConvertDate(R("startDate"))
        Dim Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(R("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(R("contractAddress"))}).ToList()
        Dim trans = Crypto.GetNewTransactions(incomingAddress, privateKey, Coins, startDate)

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        For Each T In trans
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", id))
            pList.Add(New SqlParameter("@fromWallet", T.From))
            pList.Add(New SqlParameter("@toWallet", T.To))
            pList.Add(New SqlParameter("@coinCode", T.Coin.CoinCode))
            pList.Add(New SqlParameter("@amount", T.Amount))
            pList.Add(New SqlParameter("@amountFiat", GlobalStaffing.CounRates.GetRateCoinMarketCap(T.Coin.CoinCode, fiatCode)))
            pList.Add(New SqlParameter("@txID", T.TxID))
            'pList.Add(New SqlParameter("@confirmStatus", -1))
            'pList.Add(New SqlParameter("@confirmDate", -1))
            'pList.Add(New SqlParameter("@createBy", -1))
            'pList.Add(New SqlParameter("@notes", -1))
            Dim dt As DataTable = GlobalStaffing.DB.ExecuteDT(CN, "spInsertIncomingTransaction", pList.ToArray())
            If serviceFee > 0 Then
                CreateServiceFeeTransaction(id, incomingAddress, privateKey, serviceAddress, serviceFee, T)
            End If
            If taxFee > 0 Then
                CreateTaxFeeTransaction(id, incomingAddress, privateKey, serviceAddress, serviceFee, T)
            End If
        Next

    End Sub

    Private Shared Sub CreateTaxFeeTransaction(id As Integer, incomingAddress As String, privateKey As String, serviceAddress As String, serviceFee As Decimal, t As TransferEvent)
        Throw New NotImplementedException()
    End Sub

    Private Shared Sub CreateServiceFeeTransaction(id As Integer, incomingAddress As String, privateKey As String, serviceAddress As String, serviceFee As Decimal, t As TransferEvent)
        Throw New NotImplementedException()
    End Sub

    Private Shared Function GetPrivateKey(privateKeyID As String) As String
        'TODO Get from Vault
        Return privateKeyID
    End Function
End Class
