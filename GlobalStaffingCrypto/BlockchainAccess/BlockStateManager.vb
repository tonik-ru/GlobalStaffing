Option Strict On
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto.Core

Namespace BlockchainAccess
    Public Class BlockStateManager
        Private blockDates As Dictionary(Of Integer, DateTime) = New Dictionary(Of Integer, Date)()
        Private blockRemoveDates As Dictionary(Of Integer, DateTime) = New Dictionary(Of Integer, Date)()
        Private blockDatesLock As New SemaphoreSlim(1, 1)

        Private chainAccessor As IBlockchainAccess

        Public Sub New(chainAccessor As IBlockchainAccess)
            Me.chainAccessor = chainAccessor
        End Sub

        Public Async Function GetBlockDateAsync(blockNumber As Integer) As Task(Of Date)
            Dim dt As Date
            Using (Await blockDatesLock.UseWaitAsync())
                If Not blockDates.TryGetValue(blockNumber, dt) Then
                    Dim ts = Await chainAccessor.GetBlockTimestamp(blockNumber)
                    dt = TimeZoneInfo.ConvertTime(ts, TimeZoneInfo.Utc, TimeZoneInfo.Local)
                    blockDates(blockNumber) = dt
                End If
                blockRemoveDates(blockNumber) = DateTime.Now.AddDays(3)
                Return dt
            End Using
        End Function

        Public Async Sub RegisterBlockTimestamp(blockNumber As Integer, timestamp As DateTime)
            Using Await blockDatesLock.UseWaitAsync()
                blockDates(blockNumber) = TimeZoneInfo.ConvertTime(timestamp, TimeZoneInfo.Utc, TimeZoneInfo.Local)
                blockRemoveDates(blockNumber) = DateTime.Now.AddDays(3)
            End Using
        End Sub

        Public Function FindStartBlock(startDate As Date) As Task(Of BigInteger)
            Return FindStartBlock(startDate, BigInteger.Zero)
        End Function

        Private Async Function FindStartBlock(startDate As Date, startBlock As BigInteger) As Task(Of BigInteger)
            Dim latest As BigInteger = Await chainAccessor.GetLastBlockAsync().ConfigureAwait(False)

            Dim lo As BigInteger = startBlock
            Dim hi As BigInteger = latest - 1
            If blockDates.Count > 0 Then
                Using Await blockDatesLock.UseWaitAsync()
                    For Each item In blockDates
                        If item.Value < startDate Then
                            If lo < item.Key Then
                                lo = item.Key + 1
                            End If
                        ElseIf item.Value > startDate Then
                            If hi > item.Key Then
                                hi = item.Key - 1
                            End If
                        Else
                            Return item.Key
                        End If
                    Next
                End Using
            End If
            While lo < hi
                Dim pos As BigInteger = lo + ((hi - lo) >> 1)
                Dim dt = Await GetBlockDateAsync(CInt(pos))
                If dt > startDate Then
                    hi = pos - 1
                ElseIf dt < startDate Then
                    lo = pos + 1
                Else
                    lo = pos
                    hi = pos
                End If
            End While
            Return lo
        End Function
    End Class
End Namespace