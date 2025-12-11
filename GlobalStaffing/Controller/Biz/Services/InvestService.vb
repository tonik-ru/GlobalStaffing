Imports System.Data.SqlClient
Imports System.Runtime.CompilerServices
Imports System.Threading.Tasks
Imports OfficeOpenXml.LoadFunctions

Namespace Biz.Services
    Public Class InvestService
        Inherits BaseService

        Public Async Function GetBalancesAsync(Optional customerID As Integer = 0, Optional investID As Integer = 0, Optional fromDate As Date = #1/1/0001 12:00:00 AM#, Optional toDate As Date = #1/1/0001 12:00:00 AM#, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of IList(Of InvestBalance))
            Dim params As New List(Of SqlParameter)
            If fromDate > #1/1/2000# Then
                params.Add(New SqlParameter("@fromDt", fromDate))
            End If
            If toDate > #1/1/2000# Then
                params.Add(New SqlParameter("@toDt", toDate))
            End If
            If customerID > 0 Then params.Add(New SqlParameter("@customerID", customerID))
            If investID > 0 Then params.Add(New SqlParameter("@investID", investID))
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteListAsync(Of InvestBalance)(CN, "spGetInvestBalance", params.ToArray, placeTag).ConfigureAwait(False)
        End Function

        Public Async Function GetPositionsAsync(customerID As Integer, Optional investID As Integer = 0, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of IList(Of InvestPosition))
            Dim params As New List(Of SqlParameter) From {
                New SqlParameter("@customerID", customerID)
            }
            If investID > 0 Then params.Add(New SqlParameter("@investID", investID))
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteListAsync(Of InvestPosition)(CN, "spGetInvestPosition", params.ToArray, placeTag).ConfigureAwait(False)
        End Function

        Public Async Function GetInvestBookAsync(customerID As Integer, Optional investID As Integer = 0, Optional fromDate As Date = #1/1/0001 12:00:00 AM#, Optional toDate As Date = #1/1/0001 12:00:00 AM#, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of IList(Of InvestTransfer))
            Dim params As New List(Of SqlParameter)
            If fromDate > #1/1/2000# Then
                params.Add(New SqlParameter("@fromDt", fromDate))
            End If
            If toDate > #1/1/2000# Then
                params.Add(New SqlParameter("@toDt", toDate))
            End If
            params.Add(New SqlParameter("@customerID", customerID))
            If investID > 0 Then params.Add(New SqlParameter("@investID", investID))
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteListAsync(Of InvestTransfer)(CN, "spGetInvestBook", params.ToArray, placeTag).ConfigureAwait(False)
        End Function

        Public Async Function SaveInvestBalanceAsync(R As InvestBalance, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of DataTable)
            Dim params As New List(Of SqlParameter) From {
                New SqlParameter("@id", R.ID),
                New SqlParameter("@investID", R.InvestID),
                New SqlParameter("@principalRunningBalanceCoin", R.PrincipalRunningBalanceCoin),
                New SqlParameter("@principalRunningBalanceFiat", R.PrincipalRunningBalanceFiat),
                New SqlParameter("@earnBalanceCoin", R.EarnBalanceCoin),
                New SqlParameter("@earnBalanceFiat", R.EarnBalanceFiat)
                }
            If R.PrincipalBalanceCoin >= 0 Then
                params.Add(New SqlParameter("@principalBalanceCoin", R.PrincipalBalanceCoin))
            End If
            If R.PrincipalBalanceFiat >= 0 Then
                params.Add(New SqlParameter("@principalBalanceFiat", R.PrincipalBalanceFiat))
            End If
            If R.TotalDeposits >= 0 Then
                params.Add(New SqlParameter("@deposits", R.TotalDeposits))
            End If
            If R.TotalWithdrawals >= 0 Then
                params.Add(New SqlParameter("@withdrawals", R.TotalWithdrawals))
            End If

            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spSaveInvestBalance", params.ToArray(), placeTag).ConfigureAwait(False)
        End Function

        Public Async Function GetInvestmentAsync(customerID As Integer, Optional investID As Integer = 0, Optional includeCompleted As Boolean = False, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of DataTable)
            Dim params As New List(Of SqlParameter) From {
                New SqlParameter("@customerID", customerID),
                New SqlParameter("@investID", investID),
                New SqlParameter("@includeCompleted", If(investID > 0 OrElse includeCompleted, 1, 0))
                }
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spGetInvestment", params.ToArray(), placeTag).ConfigureAwait(False)
        End Function

        Public Async Function GetCurrentInvestmentsAsync(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of DataSet)
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteDSAsyncV2(CN, "spGetInvestment", {}, placeTag).ConfigureAwait(False)
        End Function

        Public Async Function SaveInvestmentAsync(R As Investment, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of DataTable)
            Dim params As New List(Of SqlParameter) From {
                New SqlParameter("@id", R.ID),
                New SqlParameter("@customerID", R.CustomerID),
                New SqlParameter("@transactionID", R.TransactionID),
                New SqlParameter("@appID", R.AppID),
                New SqlParameter("@providerID", R.ProviderID),
                New SqlParameter("@offerID", R.OfferID),
                New SqlParameter("@providerAccountID", R.ProviderAccountID),
                New SqlParameter("@createBy", R.CreateBy),
                New SqlParameter("@status", R.Status),
                New SqlParameter("@expectedTx", R.ExpectedTransactionsCount)
                }
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spSaveInvestment", params.ToArray(), placeTag).ConfigureAwait(False)
        End Function

        Public Async Function SaveInvestOfferAsync(R As InvestOffer, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of DataTable)
            Dim params As New List(Of SqlParameter) From {
                New SqlParameter("@id", R.ID),
                New SqlParameter("@providerID", R.ProviderID),
                New SqlParameter("@poolKey", R.PoolKey)
            }
            If R.APY > 99999 Then
                R.APY = 99999
            End If

            If String.IsNullOrEmpty(R.PoolKey) = False Then
                params.AddRange({
                New SqlParameter("@name", R.Name),
                New SqlParameter("@network", R.Network),
                New SqlParameter("@protocol", R.Protocol),
                New SqlParameter("@feeTier", R.FeeTier),
                New SqlParameter("@tvl", Math.Round(R.TVL, 2)),
                New SqlParameter("@apy", R.APY),
                New SqlParameter("@rewardAPY", R.RewardAPY),
                New SqlParameter("@vol1", R.Vol1),
                New SqlParameter("@vol30", R.Vol30),
                New SqlParameter("@coinCode1", R.CoinCode1),
                New SqlParameter("@coinCode2", R.CoinCode2)
            })
            End If
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spSaveInvestOffer", params.ToArray(), placeTag).ConfigureAwait(False)
        End Function

        Public Async Function GetInvestOfferAsync(Optional providerID As Integer = 0, Optional poolKey As String = "", Optional includeDeleted As Boolean = False, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of DataTable)
            Dim params As New List(Of SqlParameter) From {
                New SqlParameter("@includeDeleted", If(includeDeleted, 1, 0))
                }
            If providerID > 0 Then params.Add(New SqlParameter("@providerID", providerID))
            If String.IsNullOrEmpty(poolKey) = False Then params.Add(New SqlParameter("@poolKey", poolKey))
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spGetInvestOffer", params.ToArray(), placeTag).ConfigureAwait(False)
        End Function
        Public Async Function SaveInvestPositionAsync(R As InvestPosition, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of DataTable)
            Dim params As New List(Of SqlParameter) From {
                New SqlParameter("@id", R.ID),
                New SqlParameter("@investID", R.InvestID),
                New SqlParameter("@coinCode", R.CoinCode),
                New SqlParameter("@network", R.Network),
                New SqlParameter("@balance", R.Balance),
                New SqlParameter("@earned", R.Earned)
            }
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spSaveInvestPosition", params.ToArray(), placeTag).ConfigureAwait(False)
        End Function

        Public Async Function SaveInvestBookAsync(R As InvestTransfer, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of DataTable)
            Dim params As New List(Of SqlParameter) From {
                New SqlParameter("@id", R.ID),
                New SqlParameter("@dt", R.Dt),
                New SqlParameter("@investID", R.InvestID),
                New SqlParameter("@transactionID", R.TransactionID),
                New SqlParameter("@direction", R.Direction),
                New SqlParameter("@coinCode", R.CoinCode),
                New SqlParameter("@network", R.Network),
                New SqlParameter("@amount", R.Amount),
                New SqlParameter("@amountFiat", R.AmountFiat)
                }
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spSaveInvestBook", params.ToArray(), placeTag).ConfigureAwait(False)
        End Function

    End Class
End Namespace

