Option Strict On
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<DailyStartTime("7 am")>
Public Class SpreadBookHandler
    Inherits CommonHandlerBase

    Private ReceivingCustomerId As Integer = 151
    Private ReceivingBBwallet As String = "0x79f17E9A35c5e8F981aAd7639c2840CaAb550FA0"

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim DS As DataSet

            DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetSpreadBook", Nothing).ConfigureAwait(False)
            Dim tasks = DS.Tables(0).Select().Select(Function(r) Task.Run(Async Sub()
                                                                              Await DoTask(DS, r)
                                                                          End Sub)).ToList()
            Await Task.WhenAll(tasks)
        Catch ex As AggregateException
            For Each e In ex.InnerExceptions
                Logger.Log("SpreadBookHandler.RunAsync", e)
            Next
        Catch ex As Exception
            Logger.Log("SpreadBookHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function DoTask(DS As DataSet, r As DataRow) As Task
        Dim subjects = DS.Tables(1).Select($"coinCode='{r("coinCode")}' and exchangeAccountID='{r("exchangeAccountID")}' and themeID='{r("themeID")}'").
                    Select(Function(x) New record With {.id = CInt(x("id")), .coinAmount = CDec(x("coinAmount")), .coinCode = x("coinCode").ToString}).
                    ToList
        Dim sum = subjects.Sum(Function(x) x.coinAmount)
        Dim sumUSD = Await GlobalStaffing.CoinRates.ConvertAmountAsync(r("coinCode").ToString, "USD", sum)
        Dim ids = Join(subjects.Select(Function(x) x.id.ToString).ToArray, ",")

        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@entryType", 2))
        pList.Add(New SqlParameter("@affectedIDs", ids))
        pList.Add(New SqlParameter("@transactionID", DBNull.Value))
        pList.Add(New SqlParameter("@coinCode", r("coinCode")))
        pList.Add(New SqlParameter("@coinAmount", sum * -1))
        pList.Add(New SqlParameter("@fiatAmount", sumUSD))
        pList.Add(New SqlParameter("@exchangeAccountID", r("exchangeAccountID")))
        pList.Add(New SqlParameter("@exchangeTaskID", DBNull.Value))
        pList.Add(New SqlParameter("@themeID", r("themeID")))
        pList.Add(New SqlParameter("@currentStatus", eTransactionStatus.Unknown))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pList.ToArray)

        Dim withdrawID = CInt(DT.Rows(0).Item("id"))

        Dim bbCoin = CoinList.FindCoin(r("coinCode").ToString, "BB")
        Dim mintTaskID = Await GlobalStaffingCrypto.Crypto.MintCoin(bbCoin, ReceivingBBwallet, sum, "SpreadMint-" & withdrawID)

        pList.Clear()
        pList.Add(New SqlParameter("@id", withdrawID))
        pList.Add(New SqlParameter("@currentStatus", eTransactionStatus.Processing))
        pList.Add(New SqlParameter("@exchangeTaskID", mintTaskID))
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pList.ToArray)


        pList.Clear()
        pList.Add(New SqlParameter("@id", -1L))
        pList.Add(New SqlParameter("@customerID", ReceivingCustomerId))
        pList.Add(New SqlParameter("@opCode", 1)) 'eBBOpCode.Mint
        pList.Add(New SqlParameter("@coinCode", bbCoin.CoinCode))
        pList.Add(New SqlParameter("@address", ReceivingBBwallet))
        pList.Add(New SqlParameter("@amount", sum))
        pList.Add(New SqlParameter("@taskID", mintTaskID))
        pList.Add(New SqlParameter("@txID", "Spread mint"))
        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
        DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray)
        Dim bbBookId As Integer = CInt(DT.Rows(0)("id"))

        Dim resp As ExchangeService.MintTokensResult = Nothing
        Dim complete As Boolean = False
        For i = 1 To 10
            Await Task.Delay(3000)
            resp = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(mintTaskID)
            If resp.IsFinished Then
                pList.Clear()
                pList.Add(New SqlParameter("@id", bbBookId))
                pList.Add(New SqlParameter("@confirmStatus", If(resp.IsSuccessful, eTransactionStatus.Complete, eTransactionStatus.Cancelled)))
                pList.Add(New SqlParameter("@opTxId", resp.TxId))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray)

                pList.Clear()
                pList.Add(New SqlParameter("@id", withdrawID))
                pList.Add(New SqlParameter("@currentStatus", If(resp.IsSuccessful, eTransactionStatus.Complete, eTransactionStatus.Cancelled)))
                pList.Add(New SqlParameter("@exchangeTaskID", mintTaskID))
                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pList.ToArray)

                complete = True
                Exit For
            End If
        Next

        If Not complete Then
            Throw New Exception($"Spread Mint didn't complete in time: withdrawID: {withdrawID} / bbBookId: {bbBookId}")
        End If

    End Function

    Private Class record
        Public Property id As Integer
        Public Property coinAmount As Decimal
        Public Property coinCode As String
    End Class
End Class

