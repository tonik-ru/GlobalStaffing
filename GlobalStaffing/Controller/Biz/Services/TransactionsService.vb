Option Strict On
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto.Core
Imports Soss.Client
Imports System.CodeDom
Imports System.Data.SqlClient
Imports System.Runtime.CompilerServices
Imports System.Threading
Imports System.Threading.Tasks


Namespace Biz.Services

    Public Class TransactionsService
        Inherits BaseService

        Const latestTransactionIDKey As String = "LatestTransactionID"

        Public Async Function GetTransactionById(id As Integer, customerId As Integer) As Task(Of Transaction)
            Dim pl = ParametersList.Create("id", id).Add("customerID", customerId).Add("type", -1)
            Dim txs = Await FindTransactionsImp(pl).ConfigureAwait(False)
            Return txs.FirstOrDefault()
        End Function

        Public Async Function FindTransactionsByParentId(parentId As Integer) As Task(Of List(Of Transaction))
            Dim pl = ParametersList.Create("parentTransactionID", parentId) _
                .Add("customerID", -1) _
                .Add("type", -1) _
                .Add("@includeRefunds", 1)

            Dim txs = Await FindTransactionsImp(pl).ConfigureAwait(False)
            Return txs
        End Function

        Private Async Function FindTransactionsImp(pl As SqlParameter()) As Task(Of List(Of Transaction))
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactions", pl).ConfigureAwait(False)
            ds.Relations.Add(New DataRelation("Details", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("transactionID")))
            Dim txs = ds.Tables(0).Select().Select(Function(x) New Transaction(CN, x)).ToList()
            Return txs
        End Function

        Private Shared cacheLock As New SemaphoreSlim(1, 1)

        Private Async Function UpdateTransactionIDAsync(dt As DataTable) As Task
            Using Await cacheLock.UseWaitAsync().ConfigureAwait(False)
                UpdateTransactionIDImp(dt)
            End Using
        End Function

        Private Sub UpdateTransactionID(dt As DataTable)
            Using cacheLock.UseWait()
                UpdateTransactionIDImp(dt)
            End Using
        End Sub

        Private Sub UpdateTransactionIDImp(dt As DataTable)
            Dim lID = If(cache.Retrieve(latestTransactionIDKey, False), 0)
            Dim nID = CInt(dt.Rows(0)("id"))
            If nID > CInt(lID) Then
                cache.Insert(latestTransactionIDKey, nID, New CreatePolicy(TimeSpan.FromDays(1)), True, False)
            End If
        End Sub

        Public Async Function SaveTransactionDTAsync(pList As IEnumerable(Of SqlParameter), Optional IgnoreHackCheck As Boolean = True, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of DataTable)
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Return Await SaveTransactionAsync(Nothing, pList, IgnoreHackCheck, placeTag).ConfigureAwait(False)
        End Function

        Public Async Function SaveTransactionAsync(T As Transaction, pList As IEnumerable(Of SqlParameter), Optional IgnoreHackCheck As Boolean = True, Optional placeTag As String = Nothing, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of DataTable)
            If Not IgnoreHackCheck Then
                DB.HackSafe(pList.ToArray())
            End If
            If T IsNot Nothing Then
                Dim le = pList.FirstOrDefault(Function(x) x.ParameterName = "@lastError")
                If le IsNot Nothing Then
                    T.errorDelaySeconds = errorDelay(le.Value.ToString())
                End If
                Dim row As DataRow = T.dt.Select($"id={T.id}").FirstOrDefault()
                If row IsNot Nothing AndAlso pList.Count < 7 AndAlso
                    pList.ParameterExistsAndEqual("id", T.id) AndAlso
                    pList.ParameterExistsAndEqual("customerID", T.CustomerID) AndAlso
                    pList.ParameterExistsAndEqual("createBy", DBNull.Value) AndAlso
                    pList.ParameterExistsAndLess("confirmDate", GlobalStaffing.Common.ConvertDate(row("confirmDate")).AddMinutes(2)) AndAlso
                    (pList.Count = 4 OrElse pList.ParameterExistsAndEqual("confirmStatus", row("confirmStatus"))) AndAlso
                    (pList.Count = 5 OrElse pList.ParameterExistsAndEqual("txID", row("txID")) OrElse pList.ParameterExistsAndEqual("lastError", row("lastError"))) Then
                    ' Now exit without saving. All data is the same as on start current step. we will save every 2 minutes only
                    Dim retDT As New DataTable
                    retDT.Columns.Add("id", GetType(Integer))
                    retDT.Columns.Add("txID", GetType(String))
                    retDT.Columns.Add("fromAmount", GetType(Decimal))
                    retDT.Rows.Add(T.id, T.txID, T.fromAmount)
                    Return retDT
                End If
            End If

            If placeTag Is Nothing Then
                'Dim st As New Diagnostics.StackTrace(True)
                'Dim f = st.GetFrame(1)
                'Dim fname = IO.Path.GetFileName(f.GetFileName())
                'Dim lineNum = f.GetFileLineNumber()
                'Dim method = f.GetMethod().Name
                'placeTag = fname & ":" & lineNum.ToString() & " in " & method
                placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            End If

            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spSaveTransaction", pList.ToArray(), placeTag).ConfigureAwait(False)
            If ds.Tables.Count > 1 Then
                ds.Relations.Add(New DataRelation("Details", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("transactionID")))
                Dim paramID = pList.FirstOrDefault(Function(x) {"id", "@id"}.Contains(x.ParameterName.ToLower()))
                If ds.Tables(0).Rows.Count > 0 AndAlso (paramID Is Nothing OrElse CInt(paramID.Value) <= 0) Then
                    Await UpdateTransactionIDAsync(ds.Tables(0)).ConfigureAwait(False)
                End If
                If T IsNot Nothing Then
                    T.Update(ds.Tables(0).Rows(0))
                End If
            End If
            Return ds.Tables(0)
        End Function


        Public Function SaveTransactionDT(pList As IEnumerable(Of SqlParameter), Optional IgnoreHackCheck As Boolean = True) As DataTable
            Return SaveTransactionDT(Nothing, pList, IgnoreHackCheck)
        End Function

        Public Function SaveTransactionDT(T As Transaction, pList As IEnumerable(Of SqlParameter), Optional IgnoreHackCheck As Boolean = True) As DataTable
            If Not IgnoreHackCheck Then
                DB.HackSafe(pList.ToArray())
            End If
            Dim ds = DB.ExecuteDS(CN, "spSaveTransaction", pList.ToArray())
            ds.Relations.Add(New DataRelation("Details", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("transactionID")))
            Dim paramID = pList.FirstOrDefault(Function(x) {"id", "@id"}.Contains(x.ParameterName.ToLower()))
            If ds.Tables(0).Rows.Count > 0 AndAlso (paramID Is Nothing OrElse CInt(paramID.Value) <= 0) Then
                UpdateTransactionID(ds.Tables(0))
            End If
            If T IsNot Nothing Then
                Dim p = pList.FirstOrDefault(Function(x) x.ParameterName = "@lastError")
                If p IsNot Nothing Then
                    T.errorDelaySeconds = errorDelay(p.Value.ToString)
                End If
                T.Update(ds.Tables(0).Rows(0))
            End If
            Return ds.Tables(0)
        End Function

        Public Async Function SaveTransactionLastErrorAsync(T As Transaction, errText As String, Optional state As ExchangeTaskState = ExchangeTaskState.[New], Optional exchangeTicketId As Integer = 0, Optional placeTag As String = Nothing, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of Boolean)
            If T.id <= 0 Then Return False
            If errText <> "" AndAlso T.LastError = errText Then
                T.errorDelaySeconds = errorDelay(errText) * 2
                Return False
            End If

            Dim pList As New List(Of SqlParameter) From {
                New SqlParameter("@id", T.id),
                New SqlParameter("@customerID", T.CustomerID),
                New SqlParameter("@createBy", DBNull.Value),
                New SqlParameter("@lastError", errText),
                New SqlParameter("@saveLevel", 2)
                }
            If state <> ExchangeTaskState.New Then
                pList.Add(New SqlParameter("@exchangeState", state))
            End If
            If exchangeTicketId > 0 Then pList.Add(New SqlParameter("@exchangeTicketID", exchangeTicketId))
            If String.IsNullOrEmpty(placeTag) Then placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Dim DT = Await DB.ExecuteDTAsyncV2(CN, "spSaveTransaction", pList.ToArray(), placeTag).ConfigureAwait(False)
            T.LastError = errText
            T.versionStamp = GlobalStaffing.Common.ConvertLong(DT.Rows(0)("versionStamp"))

            T.errorDelaySeconds = errorDelay(errText)

            Return True
        End Function

        Public Async Function SaveTransactionExchangeStateAsync(T As Transaction, state As ExchangeTaskState, exchangeTicketId As Integer) As Task(Of Boolean)
            If T.ExchangeState = state Then
                Return False
            End If

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", T.CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@exchangeState", state))
            If exchangeTicketId > 0 Then pList.Add(New SqlParameter("@exchangeTicketID", exchangeTicketId))
            pList.Add(New SqlParameter("@saveLevel", 3))
            Dim DT = Await DB.ExecuteDTAsyncV2(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)

            T.ExchangeState = state
            T.ExchangeStateDate = Now
            T.versionStamp = GlobalStaffing.Common.ConvertLong(DT.Rows(0)("versionStamp"))

            Return True
        End Function

        Public Async Function SaveTransactionInvestIDAsync(T As Transaction, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task
            If T.investID = 0 Then Return
            Dim pList As New List(Of SqlParameter) From {
                New SqlParameter("@id", T.id),
                New SqlParameter("@customerID", T.CustomerID),
                New SqlParameter("@createBy", DBNull.Value),
                New SqlParameter("@confirmStatus", T.confirmStatus),
                New SqlParameter("@confirmDate", Now),
                New SqlParameter("@investID", T.investID)
                }
            Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
            Dim DT = Await DB.ExecuteDTAsyncV2(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
            Await SaveTransactionAsync(T, pList, True, placeTag).ConfigureAwait(False)

        End Function


        Public Function errorDelay(errText As String) As Integer
            If errText.Contains("above allowed threshold") Then
                Return 30
            ElseIf errText.StartsWith("Not enough money to cover the fee") Then
                Return 60
            ElseIf errText.IndexOf("Not enough available funds") >= 0 OrElse errText.IndexOf("Insufficient balance") >= 0 Then
                Return 180
            ElseIf errText.Contains("Transfer amount exceeds balance") Then
                Return 180
            ElseIf errText.ToLower.Contains("exception") Then
                Return 60
            ElseIf errText.Contains("Account already has pending tasks") Then
                Return 10
            Else
                Return 0
            End If
        End Function

        Public Async Function isIntermediateWalletBusy(address As String) As Task(Of Boolean)
            Dim DT = Await DB.ExecuteDTAsyncV2(CN, "spCheckIntermediateWalletIsBusy", {New SqlParameter("@wallet", address)}).ConfigureAwait(False)
            Return CInt(DT.Rows(0)(0)) > 0
        End Function

        Public ReadOnly Property LatestTransactionID As Integer
            Get
                Dim lID = If(cache.Retrieve(latestTransactionIDKey, False), 0)
                Return CInt(lID)
            End Get
        End Property

        Public Async Function FindCustomerPendingTransactions(customerID As Integer, type As eTransactionType) As Task(Of List(Of Transaction))
            Dim pl = ParametersList.Create("@customerID", customerID) _
                .Add("@type", type) _
                .Add("@status", -1) _
                .Add("@includeRefunds", 1)

            Dim txs = Await FindTransactionsImp(pl).ConfigureAwait(False)
            Return txs
        End Function

    End Class
    Public Module extIEnumerableOfSqlParameter
        <Extension()>
        Public Function ParameterExistsAndEqual(L As IEnumerable(Of SqlParameter), name As String, value As Object) As Boolean
            Dim p = L.FirstOrDefault(Function(x) x.ParameterName = name OrElse x.ParameterName = $"@{name}")
            If p Is Nothing Then Return False
            If Convert.IsDBNull(p.Value) AndAlso Convert.IsDBNull(value) Then Return True
            If Convert.IsDBNull(p.Value) = False AndAlso Convert.IsDBNull(value) = False Then
                Select Case p.DbType
                    Case DbType.Int16, DbType.Int32, DbType.Int64, DbType.Byte, DbType.SByte, DbType.UInt16, DbType.UInt32, DbType.UInt64
                        If CLng(p.Value) = CLng(value) Then Return True
                    Case DbType.AnsiString, DbType.AnsiStringFixedLength, DbType.String, DbType.StringFixedLength, DbType.Xml
                        If p.Value.ToString.Equals(value.ToString, StringComparison.InvariantCultureIgnoreCase) Then Return True
                    Case Else
                        'add more if you need another types
                End Select
            End If
            Return False
        End Function

        <Extension()>
        Public Function ParameterExistsAndLess(L As IEnumerable(Of SqlParameter), name As String, value As Object) As Boolean
            Dim p = L.FirstOrDefault(Function(x) x.ParameterName = name OrElse x.ParameterName = $"@{name}")
            If p Is Nothing Then Return False
            If Convert.IsDBNull(p.Value) AndAlso Convert.IsDBNull(value) Then Return True
            If Convert.IsDBNull(p.Value) = False AndAlso Convert.IsDBNull(value) = False Then
                Select Case p.DbType
                    Case DbType.Date, DbType.Time, DbType.DateTime, DbType.DateTime2, DbType.DateTimeOffset
                        If CDate(p.Value) < CDate(value) Then Return True
                    Case Else
                        'add more if you need another types
                End Select
            End If
            Return False
        End Function
    End Module
End Namespace
