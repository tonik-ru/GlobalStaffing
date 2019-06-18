Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto

Public Class IncomingTransactionHandler
    Inherits HandlerBase

    Protected Overrides Async Function RunAsync() As Task
        Try
            If StartDate > Now Then Return
            Dim trans = Await Crypto.GetNewTransactionsAsync(IncomingAddress, Coins, StartDate.ToUniversalTime)

            For Each T In trans
                Dim CoinAmount As Decimal = CDec(T.Amount) / CDec(Math.Pow(10, T.Coin.Decimals))
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", -1))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@fromWallet", T.From))
                pList.Add(New SqlParameter("@toWallet", T.To))
                pList.Add(New SqlParameter("@coinCode", T.Coin.CoinCode))
                pList.Add(New SqlParameter("@amount", CoinAmount))
                pList.Add(New SqlParameter("@amountFiat", Await GlobalStaffing.CoinRates.GetRateCoinMarketCapAsync(T.Coin.CoinCode, FiatCode).ConfigureAwait(False) * CoinAmount))
                'pList.Add(New SqlParameter("@type", 1))
                pList.Add(New SqlParameter("@txID", T.TxID))
                pList.Add(New SqlParameter("@confirmStatus", 2))
                pList.Add(New SqlParameter("@confirmDate", Now)) 'TODO get latest block date (ask Nick)
                pList.Add(New SqlParameter("@createBy", 0))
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
            Logger.Log("IncomingTransactionHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function CreateServiceFeeTransactionAsync(ev As TransferEvent) As Task
        Try
            Dim amount As Decimal = ev.Amount * ServiceFee / 100D
            Dim t = Await Crypto.SendAsync(IncomingAddress, PrivateKey, ServiceAddress, ev.Coin, amount)

            Dim CoinAmount As Decimal = CDec(t.Amount) / CDec(Math.Pow(10, t.Coin.Decimals))
            Dim FiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetRateCoinMarketCapAsync(t.Coin.CoinCode, FiatCode).ConfigureAwait(False) * CoinAmount

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@fromWallet", t.From))
            pList.Add(New SqlParameter("@toWallet", t.To))
            pList.Add(New SqlParameter("@coinCode", t.Coin.CoinCode))
            pList.Add(New SqlParameter("@amount", CoinAmount))
            pList.Add(New SqlParameter("@amountFiat", FiatAmount))
            pList.Add(New SqlParameter("@txID", t.TxID))
            pList.Add(New SqlParameter("@type", 2))
            pList.Add(New SqlParameter("@confirmStatus", 2))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@createBy", 0))
            'pList.Add(New SqlParameter("@notes", $"Service fee {ServiceFee}%"))
            Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray())
            Dim txID As Integer = dt.Rows(0)("id")

            Dim invoice As New GlobalStaffing.Invoice() With {
                .ID = -1,
                .Items = New List(Of GlobalStaffing.InvoiceItem),
                .Discount = 0,
                .ExchangeFee = 0,
                .NetworkFee = 0,
                .Tax = 0,
                .Shipping = 0,
                .Memo = "",
                .InvoiceType = 1}
            invoice.Items.Add(New GlobalStaffing.InvoiceItem() With {
                .ID = -1,
                .Item = "Service fee",
                .Description = "",
                .Price = FiatAmount,
                .Qty = 1})
            invoice.Save(CN, txID)
        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler.CreateServiceFeeTransaction", ex)
        End Try
    End Function

    Private Async Function CreateTaxFeeTransactionAsync(ev As TransferEvent) As Task
        Try
            Dim amount As Decimal = ev.Amount * TaxFee / 100D
            Dim t = Await Crypto.SendAsync(IncomingAddress, PrivateKey, ServiceAddress, ev.Coin, amount)

            Dim CoinAmount As Decimal = CDec(t.Amount) / CDec(Math.Pow(10, t.Coin.Decimals))
            Dim FiatAmount As Decimal = Await GlobalStaffing.CoinRates.GetRateCoinMarketCapAsync(t.Coin.CoinCode, FiatCode).ConfigureAwait(False) * CoinAmount

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@fromWallet", t.From))
            pList.Add(New SqlParameter("@toWallet", t.To))
            pList.Add(New SqlParameter("@coinCode", t.Coin.CoinCode))
            pList.Add(New SqlParameter("@amount", CoinAmount))
            pList.Add(New SqlParameter("@amountFiat", FiatAmount))
            pList.Add(New SqlParameter("@txID", t.TxID))
            pList.Add(New SqlParameter("@type", 3))
            pList.Add(New SqlParameter("@confirmStatus", 2))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@createBy", 0))
            'pList.Add(New SqlParameter("@notes", -1))
            Dim dt As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransaction", pList.ToArray())
            Dim txID As Integer = dt.Rows(0)("id")

            Dim invoice As New GlobalStaffing.Invoice() With {
                .ID = -1,
                .Items = New List(Of GlobalStaffing.InvoiceItem),
                .Discount = 0,
                .ExchangeFee = 0,
                .NetworkFee = 0,
                .Tax = 0,
                .Shipping = 0,
                .Memo = "",
                .InvoiceType = 1}
            invoice.Items.Add(New GlobalStaffing.InvoiceItem() With {
                .ID = -1,
                .Item = "Tax fee",
                .Description = "",
                .Price = FiatAmount,
                .Qty = 1})
            invoice.Save(CN, txID)
        Catch ex As Exception
            Logger.Log("IncomingTransactionHandler.CreateTaxFeeTransaction", ex)
        End Try
    End Function

End Class
