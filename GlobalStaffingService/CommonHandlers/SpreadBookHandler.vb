Option Strict On
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto

<WorkingPeriod(300)>
Public Class SpreadBookHandler
    Inherits CommonHandlerBase

    Private ReceivingCustomerId As Integer = 151
    Private ReceivingBBwallet As String = "0x79f17E9A35c5e8F981aAd7639c2840CaAb550FA0"

    Protected Overrides Async Function RunAsync() As Task
        Try
            Dim DS As DataSet
            DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetSpreadBook", Nothing).ConfigureAwait(False)

            Dim incomes = DS.Tables(0).Select.Select(Function(x)
                                                         Return New income With {.coinAmount = CDec(x("coinAmount")),
                                                                                .coinCode = x("coinCode").ToString,
                                                                                .exchangeAccountID = CInt(x("exchangeAccountID")),
                                                                                .themeID = CInt(x("themeID"))}
                                                     End Function).ToList

            For Each i In incomes
                i.usdAmount = Await GlobalStaffing.CoinRates.ConvertAmountAsync(i.coinCode, "USD", i.coinAmount)
                If i.usdAmount > 50 Then
                    Await ProcessStep1(i)
                End If
            Next

            incomes.AddRange(DS.Tables(1).Select.Select(Function(x)
                                                            Return New income With {.coinAmount = CDec(x("coinAmount")),
                                                                                .coinCode = x("coinCode").ToString,
                                                                                .exchangeAccountID = CInt(x("exchangeAccountID")),
                                                                                .themeID = CInt(x("themeID")),
                                                                                .withdrawID = CInt(x("id"))}
                                                        End Function).ToList)
            For Each i In incomes
                If i.withdrawID > 0 AndAlso i.exchangeTaskID = 0 Then
                    Await ProcessStep2(i)
                End If
            Next


            incomes.AddRange(DS.Tables(1).Select.Select(Function(x)
                                                            Return New income With {.coinAmount = CDec(x("coinAmount")),
                                                                                .coinCode = x("coinCode").ToString,
                                                                                .exchangeAccountID = CInt(x("exchangeAccountID")),
                                                                                .themeID = CInt(x("themeID")),
                                                                                .withdrawID = CInt(x("id")),
                                                                                .exchangeTaskID = CInt(x("exchangeTaskID")),
                                                                                .bbBookID = CInt(x("bbBookID"))}
                                                        End Function).ToList)
            For Each i In incomes
                Await ProcessStep3(i)
            Next

        Catch ex As AggregateException
            For Each e In ex.InnerExceptions
                Logger.Log("SpreadBookHandler.RunAsync", e)
            Next
        Catch ex As Exception
            Logger.Log("SpreadBookHandler.RunAsync", ex)
        End Try
    End Function

    Private Async Function ProcessStep1(I As income) As Task(Of Boolean)
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@entryType", 2))
        pList.Add(New SqlParameter("@transactionID", DBNull.Value))
        pList.Add(New SqlParameter("@coinCode", I.coinCode))
        pList.Add(New SqlParameter("@coinAmount", I.coinAmount * -1))
        pList.Add(New SqlParameter("@fiatAmount", I.usdAmount))
        pList.Add(New SqlParameter("@exchangeAccountID", I.exchangeAccountID))
        pList.Add(New SqlParameter("@exchangeTaskID", DBNull.Value))
        pList.Add(New SqlParameter("@themeID", I.themeID))
        pList.Add(New SqlParameter("@currentStatus", eTransactionStatus.Unknown))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pList.ToArray)

        I.withdrawID = CInt(DT.Rows(0).Item("id"))

        Return True
    End Function

    Private Async Function ProcessStep2(I As income) As Task(Of Boolean)
        Dim bbCoin = CoinList.FindCoin(I.coinCode, "BB")
        I.exchangeTaskID = Await GlobalStaffingCrypto.Crypto.MintCoin(bbCoin, ReceivingBBwallet, I.coinAmount, "SpreadMint-" & I.withdrawID)

        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", I.withdrawID))
        pList.Add(New SqlParameter("@currentStatus", eTransactionStatus.Processing))
        pList.Add(New SqlParameter("@exchangeTaskID", I.exchangeTaskID))
        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pList.ToArray)


        pList.Clear()
        pList.Add(New SqlParameter("@id", -1L))
        pList.Add(New SqlParameter("@customerID", ReceivingCustomerId))
        pList.Add(New SqlParameter("@opCode", 1)) 'eBBOpCode.Mint
        pList.Add(New SqlParameter("@coinCode", bbCoin.CoinCode))
        pList.Add(New SqlParameter("@address", ReceivingBBwallet))
        pList.Add(New SqlParameter("@amount", I.coinAmount))
        pList.Add(New SqlParameter("@taskID", I.exchangeTaskID))
        pList.Add(New SqlParameter("@txID", "Spread mint"))
        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray)
        I.bbBookID = CInt(DT.Rows(0)("id"))

        Return True
    End Function

    Private Async Function ProcessStep3(I As income) As Task(Of Boolean)
        Dim resp = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(I.exchangeTaskID)

        If resp.IsFinished Then
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", I.bbBookID))
            pList.Add(New SqlParameter("@confirmStatus", If(resp.IsSuccessful, eTransactionStatus.Complete, eTransactionStatus.Cancelled)))
            pList.Add(New SqlParameter("@opTxId", resp.TxId))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pList.ToArray)

            pList.Clear()
            pList.Add(New SqlParameter("@id", I.withdrawID))
            pList.Add(New SqlParameter("@currentStatus", If(resp.IsSuccessful, eTransactionStatus.Complete, eTransactionStatus.Cancelled)))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveSpreadBook", pList.ToArray)
        End If

        Return True
    End Function

    Private Class income
        Public Property exchangeAccountID As Integer
        Public Property themeID As Integer
        Public Property coinAmount As Decimal
        Public Property coinCode As String
        Public Property usdAmount As Decimal

        Public Property withdrawID As Integer
        Public Property exchangeTaskID As Integer
        Public Property bbBookID As Integer
    End Class
End Class

