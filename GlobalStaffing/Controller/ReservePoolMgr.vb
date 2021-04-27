Imports System.Data.SqlClient
Imports Soss.Client

Public Class ReservePoolMgr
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

    <Obsolete("no more reserves", False)>
    Public Shared Async Function LoadAsync() As Threading.Tasks.Task(Of List(Of GlobalStaffing.ReservePool))
        Dim output As List(Of GlobalStaffing.ReservePool) = Nothing

        Dim ds As DataSet = Await DB.ExecuteDSAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("@customerID", -1)}).ConfigureAwait(False)
        ds.Relations.Add("Wallets", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("reserveID"))
        output = ds.Tables(0).Select().Select(Function(x) New GlobalStaffing.ReservePool(x)).ToList

        Return output
    End Function

    <Obsolete("no more reserves", False)>
    Public Shared Async Function ReservePoolAsync(ID As Integer, CoinCode As String) As Threading.Tasks.Task(Of GlobalStaffing.ReservePool)
        Dim output As GlobalStaffing.ReservePool = Nothing

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        Dim retryPull As Boolean = False

        Try
            cache.Insert("lockReserve-" & ID, sharedLock, New CreatePolicy(1), False, False)

            Dim querySpec As FilterCollection = New FilterCollection()
            querySpec(0) = New IndexValue(ID)
            If CoinCode <> "" Then
                querySpec(1) = New IndexValue(CoinCode.ToLower)
            End If
            querySpec.MatchOptions = MatchOptions.MatchAll

            output = New ReservePool With {.ID = ID}
            Dim result As ICollection = cache.Query(querySpec)
            For Each key As CachedObjectId In result
                output.Wallets.Add(CType(key.Value, ReserveWallet))
            Next

            If output.Wallets.Count = 0 Then
                Using CN
                    Dim ds As DataSet = Await DB.ExecuteDSAsync(CN, "spGetReservePool", New SqlParameter() {New SqlParameter("@customerID", -1), New SqlParameter("@poolID", ID)}).ConfigureAwait(False)
                    ds.Relations.Add("Wallets", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("reserveID"))
                    output = ds.Tables(0).Select().Select(Function(x) New GlobalStaffing.ReservePool(x)).FirstOrDefault
                End Using

                For Each W As ReserveWallet In output.Wallets
                    CacheWallet(W)
                Next
            End If

        Catch ex As Soss.Client.ObjectExistsException
            retryPull = True
        Catch ex As Exception
            Throw New Exception("Error getting ReservePool", ex)
        Finally
            If Not retryPull Then
                cache.Remove("lockReserve-" & ID)
            End If
        End Try

        If retryPull Then
            Await Threading.Tasks.Task.Delay(5000).ConfigureAwait(False)
            Return Await ReservePoolAsync(ID, CoinCode).ConfigureAwait(False)
        Else
            Return output
        End If

    End Function

    Public Shared Sub CacheWallet(W As ReserveWallet)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        Dim key As String = "reserveWallet-" & W.reserveID & "-" & W.ID

        cache.Insert(key, W, New CreatePolicy(1440, False), True, False)

        Dim metadata As New ObjectMetadata()
        metadata.IndexCollection(0) = New IndexValue(W.reserveID)
        metadata.IndexCollection(1) = New IndexValue(W.coinCode.ToLower)
        cache.SetMetadata(key, metadata, True)
    End Sub
    Public Shared Async Function SetWalletBalance(W As ReserveWallet, NewBalance As Decimal) As Threading.Tasks.Task(Of Boolean)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        Dim retryPull As Boolean = False

        Try
            cache.Insert("lockReserve-" & W.reserveID, sharedLock, New CreatePolicy(1), False, False)

            W.WalletBalance = NewBalance

            CacheWallet(W)
        Catch ex As Soss.Client.ObjectExistsException
            retryPull = True
        Catch ex As Exception
            Throw New Exception("Error SetWalletBalance", ex)
        Finally
            If Not retryPull Then
                cache.Remove("lockReserve-" & W.reserveID)
            End If
        End Try

        If retryPull Then
            Await Threading.Tasks.Task.Delay(5000)
            Await SetWalletBalance(W, NewBalance)
        End If

        Return True

    End Function

    <Obsolete("no more reserves", False)>
    Public Shared Function GetReserve(CoinCode As String, Amount As Decimal, MinAmount As Decimal, LockAmount As Boolean, ParentTransactionID As Integer) As List(Of ReserveAmount)
        Dim reserves As List(Of GlobalStaffing.ReserveAmount) = GetReserve(SessionBasket.CurrentVisitor.ActiveCustomer.ID,
                                                                                    SessionBasket.CurrentVisitor.ActiveCustomer.ReserveID, CoinCode, Amount, MinAmount, True, 0).GetAwaiter.GetResult

        Return reserves
    End Function

    <Obsolete("no more reserves", False)>
    Public Shared Async Function GetReserve(CustomerID As Integer, PoolID As Integer, CoinCode As String, Amount As Decimal, MinAmount As Decimal, LockAmount As Boolean, ParentTransactionID As Integer) As Threading.Tasks.Task(Of List(Of ReserveAmount))
        Dim pool As ReservePool = Await ReservePoolAsync(PoolID, CoinCode).ConfigureAwait(False)
        Dim output As New List(Of ReserveAmount)

        If ParentTransactionID > 0 Then
            LockAmount = True
        End If

        output = Await CollectFunds(CoinCode, Amount, LockAmount, pool).ConfigureAwait(False)
        If output Is Nothing Then
            output = Await CollectFunds(CoinCode, MinAmount, LockAmount, pool).ConfigureAwait(False)
        End If
        If output Is Nothing Then
            Return Nothing
        End If


        If ParentTransactionID > 0 Then
            Await SaveReserveLock(CustomerID, ParentTransactionID, output).ConfigureAwait(False)
        ElseIf LockAmount Then
            ReserveLock(CustomerID, 0) = output
        End If

        Return output
    End Function

    Private Shared Async Function CollectFunds(CoinCode As String, Amount As Decimal, LockAmount As Boolean, pool As ReservePool, Optional StackLevel As Integer = 1) As Threading.Tasks.Task(Of List(Of ReserveAmount))
        Dim output As New List(Of ReserveAmount)
        Dim collectedAmount As Decimal = 0
        Dim retryPull As Boolean = False

        Try
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            cache.Insert("lockReserve-" & pool.ID, sharedLock, New CreatePolicy(1), False, False)

            Try
                Dim z = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = CoinCode.ToLower AndAlso x.Balance >= Amount)
                If z Is Nothing Then
                    For Each w As ReserveWallet In pool.Wallets.Where(Function(x) x.coinCode.ToLower = CoinCode.ToLower AndAlso x.Balance > 0).OrderBy(Function(x) x.Balance)
                        If collectedAmount + w.Balance > Amount Then
                            Dim needed As Decimal = Amount - collectedAmount
                            collectedAmount += needed
                            output.Add(New ReserveAmount With {.Amount = needed, .Wallet = w})
                            If LockAmount Then
                                w.PendingBalance += needed
                            End If
                        Else
                            collectedAmount += w.Balance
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
                    Else
                        If LockAmount Then
                            For Each A As ReserveAmount In output
                                CacheWallet(A.Wallet)
                            Next
                        End If
                    End If
                Else
                    If LockAmount Then
                        z.PendingBalance += Amount
                        CacheWallet(z)
                    End If

                    output.Add(New ReserveAmount With {.Amount = Amount, .Wallet = z})
                End If
            Catch ex As Exception
                Throw New Exception("CollectFunds Error", ex)
            Finally
                cache.Remove("lockReserve-" & pool.ID)
            End Try
        Catch ex As Soss.Client.ObjectExistsException
            retryPull = True
        Catch ex As Exception
            Throw
        End Try

        If retryPull Then
            If StackLevel > 80 Then
                Throw New Exception("CollectFunds unsuccessful after 80 tries")
            End If

            Await Threading.Tasks.Task.Delay(5000)
            Return Await CollectFunds(CoinCode, Amount, LockAmount, pool, StackLevel + 1).ConfigureAwait(False)
        Else
            Return output
        End If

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
        InputEstimateFee = 4
    End Enum
    Public Shared ReadOnly Property ReserveType(ProfileType As eDestinationProfileType, TransactionType As eTransactionType, ToAddress As String, FromCoinCode As String, ToCoinCode As String, Anonymous As eAnonymousType, WithdrawExchangeID As Integer) As eReserveType
        Get
            Return eReserveType.None


            Dim isSkipReserve As Boolean = (ProfileType = eDestinationProfileType.Wallet OrElse ToAddress.StartsWith("card:") OrElse ToAddress.StartsWith("DebitCard:")) _
                                            AndAlso String.Compare(FromCoinCode, ToCoinCode, True) = 0 _
                                            AndAlso Anonymous = eAnonymousType.None


            If isSkipReserve Then
                If ToAddress.StartsWith("card:Mastercard") Then
                    Return eReserveType.InputEstimateFee
                Else
                    Return eReserveType.NoReserve
                End If
            ElseIf Anonymous = eAnonymousType.None AndAlso WithdrawExchangeID > 0 Then
                Return eReserveType.InputEstimateFee
            ElseIf Anonymous <> eAnonymousType.None OrElse TransactionType = eTransactionType.Transfer OrElse WithdrawExchangeID > 0 OrElse ToCoinCode.ToLower = "btc" Then
                Return eReserveType.Input
            Else
                Return eReserveType.Output
            End If
        End Get
    End Property

    <Obsolete("no more reserves", False)>
    Public Shared Function CalculateReserveAmount(FiatAmount As Decimal, FiatCode As String, Fees As Decimal, ProfileType As eDestinationProfileType, TransactionType As eTransactionType, ToAddress As String, FromCoinCode As String, ToCoinCode As String, Anonymous As eAnonymousType, WithdrawExchangeID As Integer) As DataItem

        'Dim isSkipReserve As Boolean = (ProfileType = eDestinationProfileType.BitPay OrElse ToAddress.StartsWith("card:") OrElse ToAddress.StartsWith("DebitCard:")) AndAlso String.Compare(FromCoinCode, ToCoinCode, True) = 0 AndAlso Not Anonymous

        Dim type As eReserveType = ReserveType(ProfileType, TransactionType, ToAddress, FromCoinCode, ToCoinCode, Anonymous, WithdrawExchangeID)
        Select Case type
            Case eReserveType.NoReserve
                Return New DataItem With {.ID = FromCoinCode, .Value = 0, .Value2 = 0, .Value3 = type.ToString}
            Case eReserveType.InputEstimateFee
                Dim reserveAmount As Decimal = Fees
                Dim reserveAmountCoin = GlobalStaffing.CoinRates.GetAmountFromFiatAsync(FromCoinCode, FiatCode, reserveAmount).GetAwaiter.GetResult

                Dim coin = New CryptoCoin With {.CoinCode = FromCoinCode}
                If coin.isStableCoin Then
                    reserveAmountCoin = Math.Ceiling(reserveAmountCoin)
                End If

                Return New DataItem With {.ID = FromCoinCode, .Value = reserveAmountCoin, .Value2 = reserveAmount, .Value3 = reserveAmountCoin, .Value4 = type.ToString}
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

    <Obsolete("no more reserves", False)>
    Public Shared Function SaveReserveLock(ParentTransactionID As Integer, Amounts As List(Of ReserveAmount)) As List(Of ReserveAmount)
        Return SaveReserveLock(SessionBasket.CurrentVisitor.ActiveCustomer.ID,
                                ParentTransactionID,
                                Amounts).GetAwaiter.GetResult
    End Function

    <Obsolete("no more reserves", False)>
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
            Dim DT = Await rt.SaveAsync(CN).ConfigureAwait(False)
        Next

        Return Amounts
    End Function

    <Obsolete("no more reserves", False)>
    Public Shared Property ReserveLock(CustomerID As Integer, PoolID As Integer) As List(Of ReserveAmount)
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

                Dim metadata As New ObjectMetadata()
                metadata.IndexCollection(0) = New IndexValue(PoolID)
                cache.SetMetadata(key, metadata, True)
            End If
        End Set
    End Property

End Class
