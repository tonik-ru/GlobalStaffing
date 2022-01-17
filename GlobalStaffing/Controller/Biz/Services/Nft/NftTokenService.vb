Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffing.DbAccess
Imports GlobalStaffing.Nft

Namespace Biz.Services.Nft
    Public Class NftTokenService
        Inherits BaseService

        Public Async Function HandleIncomingTransaction(tx As Transaction, app As CustomerApp) As Task
            Dim pl = ParametersList.Create("transactionId", tx.id) _
                .Add("nftContractTokenId", 3) _
                .Add("amountFiat", tx.toAmountFiat) _
                .Add("amountCoin", tx.toAmount) _
                .Add("tokenOwnerPercent", 10.0) _
                .Add("tokenOwnerAddress", "0x0") _
                .Add("appId", app.ID) _
                .Add("status", eNftIncomeStatus.Pending)

            Dim id = Await DB.ExecuteScalarAsync(Of Integer)(CN, "spSaveNftIncome", pl.ToArray()).ConfigureAwait(False)
        End Function

        Public Function InsertIncomeDistributionsBatch(nftIncomeId As Integer, blockNumber As Integer, item As List(Of NftIncomeDistribution)) As Task
            Return InsertIncomeDistributionsBatch(nftIncomeId, blockNumber, item.ToArray())
        End Function

        Public Function InsertIncomeDistributionsBatch(nftIncomeId As Integer, blockNumber As Integer, ParamArray items As NftIncomeDistribution()) As Task
            If items.Length = 0 Then Return Task.FromResult(True)

            Dim strParam = Newtonsoft.Json.JsonConvert.SerializeObject(items)
            Dim pl = ParametersList.Create("nftIncomeId", nftIncomeId) _
                .Add("json", strParam) _
                .Add("nftIncomeStatus", eNftIncomeStatus.Distribution) _
                .Add("blockNumber", blockNumber)

            Return DB.ExecuteNonQueryAsync(CN, "spSaveNftIncomeDistributionBatch", pl.ToArray())
        End Function
    End Class
End Namespace