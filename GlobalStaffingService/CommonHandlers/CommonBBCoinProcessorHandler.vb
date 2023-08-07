Option Strict On
Imports System.Data.SqlClient
Imports System.Threading
Imports GlobalStaffing
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.ExchangeService
Imports NBitcoin

<WorkingPeriod(30)>
Public Class CommonBBCoinProcessorHandler
    Inherits CommonHandlerBase

    Protected Overrides Async Function RunAsync() As Task
        'Return
        Try
            Await DoPending()
        Catch ex As Exception
            Logger.Log("CommonBBCoinProcessorHandler.RunAsync.DoPending", ex)
        End Try
        Try
            Await DoProcessing()
        Catch ex As Exception
            Logger.Log("CommonBBCoinProcessorHandler.RunAsync.DoProcessing", ex)
        End Try
    End Function

    Private Async Function DoProcessing() As Task
        Dim bbCoinBooks = Await GetBBCoinBookRows(eTransactionStatus.Processing)
        For Each bbCoinBook In bbCoinBooks
            Dim pl = ParametersList.Create("id", bbCoinBook.Id)
            Try
                If bbCoinBook.OpCode = 1 Then
                    Dim tr As MintTokensResult = Await GlobalStaffingCrypto.Crypto.GetMintTokensTaskResult(bbCoinBook.TaskID.Value)
                    If tr.IsFinished Then
                        pl.Add("confirmStatus", If(tr.IsSuccessful, eTransactionStatus.Complete, eTransactionStatus.Cancelled))
                        pl.Add("opTxId", tr.TxId)
                    Else
                        Continue For
                    End If
                ElseIf bbCoinBook.OpCode = 2 Then
                    Dim tr As BurnTokensResult = Await GlobalStaffingCrypto.Crypto.GetBurnTokensTaskResult(bbCoinBook.TaskID.Value)
                    If tr.IsFinished Then
                        pl.Add("confirmStatus", If(tr.IsSuccessful, eTransactionStatus.Complete, eTransactionStatus.Cancelled))
                        pl.Add("opTxId", tr.TxId)
                    Else
                        Continue For
                    End If
                End If

                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pl.ToArray)
            Catch ex As Exception
                Continue For
            End Try
        Next
    End Function

    Private Async Function GetBBCoinBookRows(status As eTransactionStatus) As Task(Of List(Of BBCoinBook))
        Dim pl = ParametersList.Create("status", status)
        Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetBBCoinBook", pl.ToArray)
        Return dt.Select.Select(Function(x) New BBCoinBook(x)).ToList
    End Function

    Private Async Function DoPending() As Task
        Dim bbCoinBooks = Await GetBBCoinBookRows(eTransactionStatus.Pending)

        For Each bbCoinBook In bbCoinBooks
            Dim coinList = Await GlobalStaffingService.CommonHandlerBase.GetCoinList()
            Dim bbC = coinList.FindCoin(bbCoinBook.CoinCode, "BB")
            Dim taskID As Integer

            Try
                If bbCoinBook.OpCode = 1 Then
                    taskID = Await GlobalStaffingCrypto.Crypto.MintCoin(bbC, bbCoinBook.Address, CDec(bbCoinBook.Amount), bbCoinBook.RequestID)
                ElseIf bbCoinBook.OpCode = 2 Then
                    taskID = Await GlobalStaffingCrypto.Crypto.BurnCoin(bbC, bbCoinBook.Address, CDec(bbCoinBook.Amount), bbCoinBook.RequestID)
                End If

                Dim pl = ParametersList.Create("id", bbCoinBook.Id) _
                    .Add("taskID", taskID) _
                    .Add("confirmStatus", eTransactionStatus.Processing)

                Dim DTmint = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveBBCoinBook", pl.ToArray).ConfigureAwait(False)
            Catch ex As Exception
                Continue For
            End Try
        Next
    End Function
End Class
