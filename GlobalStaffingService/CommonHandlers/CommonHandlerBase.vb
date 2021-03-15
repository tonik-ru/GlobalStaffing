Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing

Public MustInherit Class CommonHandlerBase
    Public Shared Async Function RunAsync(Of T As {CommonHandlerBase, New})() As Task
        Await RunAsync(GetType(T)).ConfigureAwait(False)
    End Function

    Public Shared Async Function RunAsync(T As Type) As Task
        If ExitRequested Then Return
        Dim period As Long = (Stopwatch.Frequency * 15L)
        Dim startTime As TimeSpan? = Nothing
        Dim type As String = T.FullName
        Try
            Dim strtTimeArray As DailyStartTimeAttribute() = T.GetCustomAttributes(GetType(DailyStartTimeAttribute), True)
            If strtTimeArray?.Length > 0 Then
                startTime = strtTimeArray(0).startTime
            Else
                Dim attrArray As WorkingPeriodAttribute() = T.GetCustomAttributes(GetType(WorkingPeriodAttribute), True)
                If attrArray IsNot Nothing AndAlso attrArray.Length > 0 Then
                    period = attrArray(0).Period
                End If
            End If
            Dim timestamp = Stopwatch.GetTimestamp()
            Dim last As Long = 0
            Dim lastDate As Date
            If (startTime.HasValue AndAlso Now.TimeOfDay >= startTime.Value AndAlso (Not LastDateRun.TryGetValue(type, lastDate) OrElse lastDate < Today)) _
                OrElse (Not startTime.HasValue AndAlso (Not LastRun.TryGetValue(type, last) OrElse (last + period) <= timestamp OrElse (last > 0 AndAlso timestamp < 0))) Then

                Dim instance As CommonHandlerBase = Activator.CreateInstance(T)

                'Dim dt = Await DB.ExecuteDTAsync(instance.CN, "spGetCustomerCoinCode", New SqlParameter() {}).ConfigureAwait(False)
                instance.CoinList = Await GetCoinList.ConfigureAwait(False) ' dt.Select.Select(Function(Row) New GlobalStaffingCrypto.CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals")))}).ToList()

                Await instance.RunAsync().ConfigureAwait(False)

                LastRun(type) = Stopwatch.GetTimestamp()
                If startTime.HasValue Then LastDateRun(type) = Now
            End If
        Catch ex As Exception
            Logger.Log(T.Name, ex)
            LastRun(type) = Stopwatch.GetTimestamp() - period / 2
        End Try
    End Function

    Protected Shared ReadOnly Property LastRun As New Dictionary(Of String, Long)
    Protected Shared ReadOnly Property LastDateRun As New Dictionary(Of String, Date)

    Protected Sub New()
        CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
    End Sub

    Protected MustOverride Async Function RunAsync() As Task
    Public Shared ExitRequested As Boolean

    Property CN As SqlConnection
    Property CoinList As List(Of GlobalStaffingCrypto.CryptoCoin)

    Private Shared Coins As List(Of GlobalStaffingCrypto.CryptoCoin) = Nothing
    Private Shared coinLock As New Threading.SemaphoreSlim(1, 1)
    Public Shared Async Function GetCoinList() As Task(Of List(Of GlobalStaffingCrypto.CryptoCoin))
        Await coinLock.WaitAsync().ConfigureAwait(False)

        Try
            If Coins Is Nothing Then
                Dim CN As SqlConnection = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                Dim dt = Await DB.ExecuteDTAsync(CN, "spGetCustomerCoinCode", New SqlParameter() {}).ConfigureAwait(False)
                Coins = dt.Select.Select(Function(Row) New GlobalStaffingCrypto.CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb")}).ToList()
            End If
        Finally
            coinLock.Release()
        End Try

        Return Coins
    End Function

End Class
