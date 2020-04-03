Imports System.Data.SqlClient
Imports Soss.Client

Public Class ReservePoolMgr
    Private Shared lock As New Threading.SemaphoreSlim(1, 1)
    Private Shared sharedLock As New Object
    Public Const CacheName As String = "globalStaffing"


    Const AnonymousReserve As Decimal = 0.005
    Const OutputReserve As Decimal = 0.04
    Const MinOutputReserve As Decimal = 0.02

    Public Shared ReadOnly Property CN As SqlConnection
        Get
            Return New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
        End Get
    End Property


    Public Shared Async Function LoadAsync() As Threading.Tasks.Task(Of List(Of GlobalStaffing.ReservePool))
        Dim output As List(Of GlobalStaffing.ReservePool) = Nothing

        Await lock.WaitAsync().ConfigureAwait(False)
        Try

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim key As String = "ReservePools"

            Dim doPoll As Boolean = False
            Try

                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Using CN
                        Dim ds As DataSet = Await DB.ExecuteDSAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("customerID", -1)}).ConfigureAwait(False)
                        ds.Relations.Add("Wallets", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("reserveID"))
                        output = ds.Tables(0).Select().Select(Function(x) New GlobalStaffing.ReservePool(x)).ToList
                    End Using

                    For Each Pool As GlobalStaffing.ReservePool In output
                        cache.Insert(key & Pool.ID, Pool, New CreatePolicy(20, True), True, False)
                    Next

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                doPoll = True
            Catch ex As Exception
                Throw New Exception("Error getting ReservePools", ex)
            End Try
            If doPoll Then output = TryCast(Await PollForCachedObjAsync(key), List(Of GlobalStaffing.ReservePool)) 'this needs to be enhanced to collect all pools into list

            Return output

        Finally
            lock.Release()
        End Try
    End Function

    Public Shared Async Function ReservePoolAsync(ID As Integer) As Threading.Tasks.Task(Of GlobalStaffing.ReservePool)
        Dim output As GlobalStaffing.ReservePool = Nothing

        Await lock.WaitAsync().ConfigureAwait(False)
        Try

            Dim key As String = "ReservePools" & ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = TryCast(cache.Retrieve(key, False), GlobalStaffing.ReservePool)

            If output Is Nothing Then
                Dim doPoll As Boolean = False
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Using CN
                            Dim ds As DataSet = Await DB.ExecuteDSAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("customerID", -1), New SqlParameter("poolID", ID)}).ConfigureAwait(False)
                            ds.Relations.Add("Wallets", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("reserveID"))
                            output = ds.Tables(0).Select().Select(Function(x) New GlobalStaffing.ReservePool(x)).FirstOrDefault
                        End Using

                        cache.Insert(key, output, New CreatePolicy(20, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    doPoll = True
                Catch ex As Exception
                    Throw New Exception("Error getting ReservePools", ex)
                End Try
                If doPoll Then output = TryCast(Await PollForCachedObjAsync(key), GlobalStaffing.ReservePool)
            End If

            Return output

        Finally
            lock.Release()
        End Try
    End Function

    Public Shared Sub ResetPool(ID As Integer)
        SetPool(ID, Nothing)
    End Sub
    Public Shared Sub SetPool(ID As Integer, Pool As ReservePool)
        Dim key As String = "ReservePools" & ID
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        If Pool Is Nothing Then
            cache.Remove(key)
        Else
            cache.Insert(key, Pool, New CreatePolicy(20, True), True, False)
        End If
    End Sub


    Public Shared Function GetReserve(CoinCode As String, Amount As Decimal, MinAmount As Decimal, LockAmount As Boolean, ParentTransactionID As Integer) As List(Of ReserveAmount)
        Dim reserves As List(Of GlobalStaffing.ReserveAmount) = GetReserve(SessionBasket.CurrentVisitor.ActiveCustomer.ID,
                                                                                    SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID, CoinCode, Amount, MinAmount, True, 0).GetAwaiter.GetResult

        Return reserves
    End Function

    Public Shared Async Function GetReserve(CustomerID As Integer, PoolID As Integer, CoinCode As String, Amount As Decimal, MinAmount As Decimal, LockAmount As Boolean, ParentTransactionID As Integer) As Threading.Tasks.Task(Of List(Of ReserveAmount))
        Dim pool As ReservePool = Await ReservePoolAsync(PoolID).ConfigureAwait(False)
        Dim output As New List(Of ReserveAmount)

        If ParentTransactionID > 0 Then
            LockAmount = True
        End If


        Await lock.WaitAsync().ConfigureAwait(False)
        Try
            output = CollectFunds(CoinCode, Amount, LockAmount, pool)
            If output Is Nothing Then
                output = CollectFunds(CoinCode, MinAmount, LockAmount, pool)
            End If
            If output Is Nothing Then
                Return Nothing
            End If

            If LockAmount Then
                SetPool(pool.ID, pool)
            End If
        Finally
            lock.Release()
        End Try


        If ParentTransactionID > 0 Then
            Await SaveReserveLock(CustomerID, ParentTransactionID, output).ConfigureAwait(False)
        ElseIf LockAmount Then
            ReserveLock(CustomerID) = output
        End If

        Return output
    End Function

    Private Shared Function CollectFunds(CoinCode As String, Amount As Decimal, LockAmount As Boolean, pool As ReservePool) As List(Of ReserveAmount)
        Dim output As New List(Of ReserveAmount)
        Dim collectedAmount As Decimal = 0

        Dim z = pool.WalletList.FirstOrDefault(Function(x) x.coinCode.ToLower = CoinCode.ToLower AndAlso x.Balance >= Amount)
        If z Is Nothing Then
            For Each w In pool.WalletList.Where(Function(x) x.coinCode.ToLower = CoinCode.ToLower AndAlso x.Balance > 0).OrderBy(Function(x) x.Balance)
                collectedAmount += w.Balance

                If collectedAmount + w.Balance > Amount Then
                    output.Add(New ReserveAmount With {.Amount = Amount - collectedAmount, .Wallet = w})
                    If LockAmount Then
                        w.PendingBalance += Amount - collectedAmount
                    End If
                Else
                    output.Add(New ReserveAmount With {.Amount = w.Balance, .Wallet = w})
                    If LockAmount Then
                        w.PendingBalance += w.Balance
                    End If
                End If

                If collectedAmount >= Amount Then
                    Exit For
                End If
            Next

            If collectedAmount < Amount Then
                If LockAmount Then
                    For Each A As ReserveAmount In output
                        A.Wallet.PendingBalance -= A.Amount
                    Next
                End If
                Return Nothing
            End If
        Else
            If LockAmount Then
                z.PendingBalance += Amount
            End If

            output.Add(New ReserveAmount With {.Amount = Amount, .Wallet = z})
        End If

        Return output
    End Function

    Public Shared Async Function GetReserveTransactions(ParentTransactionID As Integer) As Threading.Tasks.Task(Of List(Of ReserveTransaction))
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@parentTransactionID", ParentTransactionID))
        Dim dt = Await DB.ExecuteDTAsync(CN, "spGetReserveTransaction", pList.ToArray).ConfigureAwait(False)
        pList.Clear()
        Dim txList = dt.Select.Select(Function(x) New ReserveTransaction(x)).ToList

        Return txList
    End Function

    Public Enum eReserveType As Integer
        None = 0
        NoReserve = 1
        Input = 2
        Output = 3
    End Enum
    Public Shared ReadOnly Property ReserveType(ProfileType As eDestinationProfileType, TransactionType As eTransactionType, ToAddress As String, FromCoinCode As String, ToCoinCode As String, Anonymous As Boolean, WithdrawExchangeID As Integer) As eReserveType
        Get
            Dim isSkipReserve As Boolean = (ProfileType = eDestinationProfileType.Wallet OrElse ToAddress.StartsWith("card:") OrElse ToAddress.StartsWith("DebitCard:")) _
                                            AndAlso String.Compare(FromCoinCode, ToCoinCode, True) = 0 _
                                            AndAlso Not Anonymous
            If isSkipReserve Then
                Return eReserveType.NoReserve
            ElseIf Anonymous OrElse TransactionType = eTransactionType.Transfer OrElse WithdrawExchangeID > 0 OrElse ToCoinCode.ToLower = "btc" Then
                Return eReserveType.Input
            Else
                Return eReserveType.Output
            End If
        End Get
    End Property

    Public Shared Function CalculateReserveAmount(FiatAmount As Decimal, FiatCode As String, Fees As Decimal, ProfileType As eDestinationProfileType, TransactionType As eTransactionType, ToAddress As String, FromCoinCode As String, ToCoinCode As String, Anonymous As Boolean, WithdrawExchangeID As Integer) As DataItem

        'Dim isSkipReserve As Boolean = (ProfileType = eDestinationProfileType.BitPay OrElse ToAddress.StartsWith("card:") OrElse ToAddress.StartsWith("DebitCard:")) AndAlso String.Compare(FromCoinCode, ToCoinCode, True) = 0 AndAlso Not Anonymous

        Dim type As eReserveType = ReserveType(ProfileType, TransactionType, ToAddress, FromCoinCode, ToCoinCode, Anonymous, WithdrawExchangeID)
        Select Case type
            Case eReserveType.NoReserve
                Return New DataItem With {.ID = FromCoinCode, .Value = 0, .Value2 = 0, .Value3 = type.ToString}

            Case eReserveType.Input
                Dim reserveAmount As Decimal = FiatAmount * AnonymousReserve + Fees
                If reserveAmount < 10 Then reserveAmount = 10
                Dim reserveAmountCoin = GlobalStaffing.CoinRates.GetAmountFromFiatAsync(FromCoinCode, FiatCode, reserveAmount).GetAwaiter.GetResult

                Dim coin = New CryptoCoin With {.CoinCode = FromCoinCode}
                If coin.isStableCoin Then
                    reserveAmountCoin = Math.Ceiling(reserveAmountCoin)
                End If

                Return New DataItem With {.ID = FromCoinCode, .Value = reserveAmountCoin, .Value2 = reserveAmount, .Value3 = reserveAmountCoin, .Value4 = type.ToString}

            Case eReserveType.Output
                Dim reserveAmount As Decimal = FiatAmount + Math.Max(10, OutputReserve * Fees)
                Dim minReserve As Decimal = FiatAmount * MinOutputReserve

                If reserveAmount < 7 Then
                    reserveAmount = 7
                End If
                If minReserve < 7 Then
                    minReserve = 7
                End If

                Dim reserveAmountCoin = GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ToCoinCode, FiatCode, reserveAmount).GetAwaiter.GetResult
                Dim minReserveAmountCoin = GlobalStaffing.CoinRates.GetAmountFromFiatAsync(ToCoinCode, FiatCode, minReserve).GetAwaiter.GetResult
                Dim coin = New CryptoCoin With {.CoinCode = ToCoinCode}
                If coin.isStableCoin Then
                    reserveAmountCoin = Math.Ceiling(reserveAmountCoin)
                    minReserveAmountCoin = Math.Ceiling(minReserveAmountCoin)
                Else
                    reserveAmountCoin = Math.Round(reserveAmountCoin, 8)
                    minReserveAmountCoin = Math.Round(minReserveAmountCoin, 8)
                End If



                Return New DataItem With {.ID = ToCoinCode, .Value = reserveAmountCoin, .Value2 = reserveAmount, .Value3 = minReserveAmountCoin, .Value4 = type.ToString}

            Case Else
                Return New DataItem With {.ID = FromCoinCode, .Value = 0, .Value2 = 0, .Value3 = 0, .Value4 = type.ToString}
        End Select
    End Function

    Public Shared Function SaveReserveLock(ParentTransactionID As Integer, Amounts As List(Of ReserveAmount)) As List(Of ReserveAmount)
        Return SaveReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID,
                                ParentTransactionID,
                                Amounts).GetAwaiter.GetResult
    End Function

    Public Shared Async Function SaveReserveLock(CustomerID As Integer, ParentTransactionID As Integer, Amounts As List(Of ReserveAmount)) As Threading.Tasks.Task(Of List(Of ReserveAmount))
        For Each A As ReserveAmount In Amounts
            Dim rt As New ReserveTransaction
            rt.customerID = CustomerID
            rt.reserveWalletID = A.Wallet.ID
            rt.parentTransactionID = ParentTransactionID
            rt.fromWallet = A.Wallet.address
            rt.coinCode = A.Wallet.coinCode
            rt.amount = A.Amount
            rt.confirmStatus = eTransactionStatus.Unknown

            A.Transaction = rt
            Await rt.SaveAsync(CN).ConfigureAwait(False)
        Next

        Return Amounts
    End Function


    Public Shared Property ReserveLock(CustomerID As Integer) As List(Of ReserveAmount)
        Get
            Dim key As String = "ReservePoolsLock" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim output As List(Of ReserveAmount)

            output = TryCast(cache.Retrieve(key, False), List(Of ReserveAmount))
            Return output
        End Get
        Set(value As List(Of ReserveAmount))
            Dim key As String = "ReservePoolsLock" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(20, True), True, False)
            End If
        End Set
    End Property

    Public Shared Async Function PollForCachedObjAsync(key As String) As Threading.Tasks.Task(Of Object)
        Const POLLING_ATTEMPTS As Integer = 300
        Const SLEEP_INTERVAL_MS As Integer = 100

        Dim obj As Object = Nothing
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        For i As Integer = 0 To POLLING_ATTEMPTS
            Await Threading.Tasks.Task.Delay(SLEEP_INTERVAL_MS).ConfigureAwait(False)
            obj = cache.Retrieve(key, False)
            If obj IsNot Nothing Then
                Return obj
            End If
        Next

        'Log(Store, "Object Poll Failed. Key:  " & key)

        Return Nothing
    End Function
End Class
