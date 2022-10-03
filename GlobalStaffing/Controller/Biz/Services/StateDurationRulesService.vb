Option Strict On
Imports System.Data.SqlClient
Imports System.Threading
Imports System.Threading.Tasks
Imports GlobalStaffingCrypto.Core
Imports Soss.Client

Namespace Biz.Services
    Public Class StateDurationRulesService
        Inherits BaseService

        Private _data As List(Of StateDurationCheckRule)
        Private _loadDate As DateTime
        Private _cacheTimeout As TimeSpan = TimeSpan.FromMinutes(10)
        Private _waiter As SemaphoreSlim = New SemaphoreSlim(1, 1)

        Public Async Function GetAllItems() As Task(Of List(Of StateDurationCheckRule))
            Dim items = Await LoadItems().ConfigureAwait(False)
            Return items
        End Function

        Private Async Function LoadItems(Optional forceReload As Boolean = False) As Task(Of List(Of StateDurationCheckRule))
            If _loadDate + _cacheTimeout > DateTime.Now AndAlso Not forceReload Then
                Return _data
            End If

            Using Await _waiter.UseWaitAsync().ConfigureAwait(False)
                If _loadDate + _cacheTimeout > DateTime.Now AndAlso Not forceReload Then
                    Return _data
                End If

                _data = Await LoadItemsImp().ConfigureAwait(False)
                _loadDate = DateTime.Now
            End Using
            Return _data
        End Function

        Private Function LoadItemsImp() As Task(Of List(Of StateDurationCheckRule))
            Return DB.ExecuteListAsync(Of StateDurationCheckRule)(CN, "spGetStateDurationCheckRules")
        End Function

    End Class
End Namespace
