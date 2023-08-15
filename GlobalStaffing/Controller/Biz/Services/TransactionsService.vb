Imports GlobalStaffing.DbAccess
Imports Soss.Client
Imports System.CodeDom
Imports System.Data.SqlClient
Imports System.Threading
Imports System.Threading.Tasks


Namespace Biz.Services
    Public Class TransactionsService
        Inherits BaseService

        Public Shared ReadOnly Property latestTransactionIDKey
            Get
                Return "LatestTransactionID"
            End Get
        End Property


        Public Async Function GetTransactionById(id As Integer, customerId As Integer) As Task(Of Transaction)
            Dim pl = ParametersList.Create("id", id).Add("customerID", customerId).Add("type", -1)
            Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactions", pl).ConfigureAwait(False)
            Dim tx = ds.Tables(0).Select().Select(Function(x) New Transaction(CN, x)).FirstOrDefault()
            Return tx
        End Function

        Private Shared cacheLock As New SemaphoreSlim(1, 1)

        Private Async Function UpdateTransactionIDAsync(dt As DataTable) As Task
            Await cacheLock.WaitAsync().ConfigureAwait(False)
            Try
                Dim lID = If(cache.Retrieve(latestTransactionIDKey, False), 0)
                Dim nID = CInt(dt.Rows(0)("id"))
                If nID > CInt(lID) Then
                    cache.Insert(latestTransactionIDKey, nID, New CreatePolicy(TimeSpan.FromDays(1)), True, False)
                End If
            Finally
                cacheLock.Release()
            End Try
        End Function
        Private Sub UpdateTransactionID(dt As DataTable)
            cacheLock.Wait()
            Try
                Dim lID = If(cache.Retrieve(latestTransactionIDKey, False), 0)
                Dim nID = CInt(dt.Rows(0)("id"))
                If nID > CInt(lID) Then
                    cache.Insert(latestTransactionIDKey, nID, New CreatePolicy(TimeSpan.FromDays(1)), True, False)
                End If
            Finally
                cacheLock.Release()
            End Try
        End Sub
        Public Async Function SaveTransactionDTAsync(pList As IEnumerable(Of SqlParameter), Optional IgnoreHackCheck As Boolean = True) As Task(Of DataTable)
            Return Await SaveTransactionDTAsync(Nothing, pList, IgnoreHackCheck).ConfigureAwait(False)
        End Function

        Public Async Function SaveTransactionDTAsync(T As Transaction, pList As IEnumerable(Of SqlParameter), Optional IgnoreHackCheck As Boolean = True) As Task(Of DataTable)
            If Not IgnoreHackCheck Then
                DB.HackSafe(pList.ToArray())
            End If
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spSaveTransaction", pList.ToArray()).ConfigureAwait(False)
            Dim paramID = pList.FirstOrDefault(Function(x) {"id", "@id"}.Contains(x.ParameterName.ToLower()))
            If dt.Rows.Count > 0 AndAlso (paramID Is Nothing OrElse paramID.Value <= 0) Then
                Await UpdateTransactionIDAsync(dt).ConfigureAwait(False)
            End If
            If T IsNot Nothing Then
                T.Update(dt.Rows(0))
            End If
            Return dt
        End Function

        Public Function SaveTransactionDT(pList As IEnumerable(Of SqlParameter), Optional IgnoreHackCheck As Boolean = True) As DataTable
            Return SaveTransactionDT(Nothing, pList, IgnoreHackCheck)
        End Function
        Public Function SaveTransactionDT(T As Transaction, pList As IEnumerable(Of SqlParameter), Optional IgnoreHackCheck As Boolean = True) As DataTable
            If Not IgnoreHackCheck Then
                DB.HackSafe(pList.ToArray())
            End If
            Dim dt = DB.ExecuteDTV2(CN, "spSaveTransaction", pList.ToArray())
            Dim paramID = pList.FirstOrDefault(Function(x) {"id", "@id"}.Contains(x.ParameterName.ToLower()))
            If dt.Rows.Count > 0 AndAlso (paramID Is Nothing OrElse paramID.Value <= 0) Then
                UpdateTransactionID(dt)
            End If
            If T IsNot Nothing Then
                T.Update(dt.Rows(0))
            End If
            Return dt
        End Function

        Public ReadOnly Property LatestTransactionID As Integer
            Get
                Dim lID = If(cache.Retrieve(latestTransactionIDKey, False), 0)
                Return lID
            End Get
        End Property

    End Class
End Namespace
