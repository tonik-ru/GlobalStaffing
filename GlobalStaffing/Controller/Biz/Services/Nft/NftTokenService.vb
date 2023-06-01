Option Strict On
Imports System.Threading.Tasks
Imports GlobalStaffing.DbAccess
Imports GlobalStaffing.Nft

Namespace Biz.Services.Nft
    Public Class NftTokenService
        Inherits BaseService

        Public Function InsertIncomeDistributionsBatch(nftIncomeId As Integer, blockNumber As Integer, status As eNftIncomeStatus, item As List(Of NftIncomeDistribution)) As Task
            Return InsertIncomeDistributionsBatch(nftIncomeId, blockNumber, status, item.ToArray())
        End Function

        Public Function InsertIncomeDistributionsBatch(nftIncomeId As Integer, blockNumber As Integer, status As eNftIncomeStatus, ParamArray items As NftIncomeDistribution()) As Task
            If items.Length = 0 Then Return Task.FromResult(True)

            Dim strParam = Newtonsoft.Json.JsonConvert.SerializeObject(items)
            Dim pl = ParametersList.Create("nftIncomeId", nftIncomeId) _
                .Add("json", strParam) _
                .Add("nftIncomeStatus", status) _
                .Add("blockNumber", blockNumber)

            Return DB.ExecuteNonQueryAsync(CN, "spSaveNftIncomeDistributionBatch", pl.ToArray())
        End Function

        Public Async Function GetNftTokenById(id As Integer) As Task(Of CustomerNft)
            Dim pl = ParametersList.Create("id", id)
            Dim dsNFT = Await DB.ExecuteDSAsyncV2(CN, "spGetNFT", pl.ToArray).ConfigureAwait(False)
            dsNFT.Tables(0).TableName = "nft"
            dsNFT.Tables(1).TableName = "deposits"
            dsNFT.Tables(2).TableName = "details"
            dsNFT.Tables(3).TableName = "customer"

            dsNFT.Relations.Add(New DataRelation("deposits", dsNFT.Tables("nft").Columns("id"), dsNFT.Tables("deposits").Columns("nftid")))

            Dim res = dsNFT.Tables(0).Select().Select(Function(x) New CustomerNft(x)).FirstOrDefault()
            Return res
        End Function

        Public Function FindNftIncomeByStatus(status As eNftIncomeStatus) As Task(Of List(Of NftIncome))
            Return FindNftIncome(Nothing, Nothing, status)
        End Function

        Public Async Function FindNftIncome(id As Integer?, transactionId As Integer?, status As eNftIncomeStatus?) As Task(Of List(Of NftIncome))
            Dim pl = ParametersList.Create("id", id) _
                .Add("status", status) _
                .Add("transactionId", transactionId)

            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spFindNftIncome", pl.ToArray())
            ds.Relations.Add("Distributions", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("nftIncomeId"))

            Return ds.Tables(0).Select().Select(Function(x) New NftIncome(x)).ToList()
        End Function
    End Class
End Namespace