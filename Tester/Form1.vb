Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

Public Class Form1
    Private Async Sub btnTest_Click(sender As Object, e As EventArgs) Handles btnTest.Click
        txtRate.Text = Await Global.GlobalStaffing.CoinRates.GetRateCoinMarketCapAsync(txtFrom.Text, txtTo.Text)
    End Sub

    Private Sub btnTest2_Click(sender As Object, e As EventArgs) Handles btnTest2.Click
        Dim Log = New System.Text.StringBuilder
        Log.AppendLine("Starting test async")
        Dim t = Task.Run(Async Function() As Task
                             Await TestRunAsync(Log)
                         End Function)
        t.ContinueWith(Sub(x)
                           Log.AppendLine("Finished test async")
                           MsgBox(Log.ToString())
                       End Sub)
    End Sub

    Private Async Function TestRunAsync(Log As Text.StringBuilder) As Task
        Try
            Log.AppendLine("starting get customers")

            Dim CN As New SqlConnection("Data Source=.\SQLEXPRESS;Initial Catalog=globalStaffing;User ID=sa;Password=sce")
            Dim ds As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", New SqlParameter() {New SqlParameter("@getAll", 1)})
            ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
            Log.AppendLine("get customers completed")

            Dim tasks = ds.Tables(0).Select.Select(Function(x) TestRunAsync(x, Log))
            Log.AppendLine("waiting for completetion inner tasks")
            Await Task.WhenAll(tasks)
            Log.AppendLine("TestRunAsync done")
        Catch ex As Exception
            Log.AppendLine("TestRunAsync Exception: " + ex.ToString())
        End Try

    End Function

    Private Async Function TestRunAsync(R As DataRow, Log As Text.StringBuilder) As Task
        Try
            Log.AppendLine("starting with single customer")
            Dim CustomerID = GlobalStaffing.Common.ConvertInteger(R("id"))
            Dim incomingAddress = GlobalStaffing.Common.ConvertString(R("entryWallet"))
            Dim coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = GlobalStaffing.Common.ConvertInteger(Row("decimals"), -1)}).ToList()
            Dim StartDate = GlobalStaffing.Common.ConvertDate(R("startDate"))
            If String.IsNullOrEmpty(incomingAddress) Then
                Log.AppendLine($"CusomerID={CustomerID} skipped due to empty address")
            Else
                Dim trans = Await Crypto.GetNewTransactionsAsync(incomingAddress, coins, StartDate)
                Log.AppendLine($"CusomerID={CustomerID} got {trans.Count()} new transaction(s)")
            End If
            Log.AppendLine("finished with single customer")
        Catch ex As Exception
            Log.AppendLine("TestRunAsync(R) Exception: " + ex.ToString())
        End Try
    End Function
End Class
