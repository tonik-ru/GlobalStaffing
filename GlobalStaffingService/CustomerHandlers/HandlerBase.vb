Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffingCrypto
Imports GlobalStaffingService
Imports GlobalStaffing
Imports System.Linq
Imports System.Threading
Imports System.Collections.Concurrent
Imports GlobalStaffingService.Model
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffing.Core

Public MustInherit Class HandlerBase
    Implements IDisposable

    Public Shared Async Function RunAsync(Of T As {HandlerBase, New})() As Task
        Await RunAsync(GetType(T)).ConfigureAwait(False)
    End Function

    Public Shared ExitRequested As Boolean

    Friend Shared runLock As New Threading.SemaphoreSlim(1, 1)
    Friend Shared logGsStartFile As New Logger With {.Prefix = "gsstart"}


    Private Shared HandlerLockLock As New Threading.SemaphoreSlim(1, 1)
    Private Shared HandlerLock As New Dictionary(Of Integer, Threading.SemaphoreSlim)
    Public Shared Logger As New Logger
    Public Shared DebugLogContainer As New ConcurrentBag(Of KeyValuePair(Of Long, String))

    Public Shared Function ReadyToRun(hi As HandlerInfo) As Boolean
        Return False
    End Function
    Public Shared Function DebugLog(Text As String)
        'DebugLogContainer.Add(New KeyValuePair(Of Long, String)(Diagnostics.Stopwatch.GetTimestamp(), Text))
    End Function

    Public Shared Function GetDebugLog() As String
        Return String.Join(vbCrLf, DebugLogContainer.OrderBy(Function(x) x.Key).Select(Function(x) x.Key.ToString() & ": " & x.Value))
    End Function

    Public Shared Async Function CreateHandler(T As Type, CustomerID As Integer) As Task(Of HandlerBase)
        Dim ds As DataSet
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@getAll", 0))
        params.Add(New SqlParameter("@id", CustomerID))
        ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", params.ToArray).ConfigureAwait(False)

        ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
        ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
        ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))

        If ds.Tables(0).Rows.Count > 0 Then
            Dim R As DataRow = ds.Tables(0).Rows(0)
            Dim id As Integer = GlobalStaffing.Common.ConvertInteger(R("id"))
            Dim instance As HandlerBase = Activator.CreateInstance(T)
            instance.StartTime = Now
            instance.EndTime = DateTime.MinValue
            instance.Init(R)
            instance.CoinList = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb"), .Network = Row("network"), .isCredit = GlobalStaffing.Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = GlobalStaffing.Common.ConvertInteger(Row("creditCustomerID")), .isColdStorage = GlobalStaffing.Common.ConvertBoolean(Row("coldStorage"))}).ToList() 'Await CommonHandlerBase.GetCoinList.ConfigureAwait(False)
            Return instance
        End If
        Return Nothing
    End Function

    Public Shared Function RunAsync(T As Type, Optional CustomerID As Integer = 0) As Task
        Dim hi = HandlerInfoFactory.CreateHandlerInfo(T)
        Return RunAsync(hi, CustomerID)
    End Function

    Private Shared Async Function GetCustomerHandlerData(t As Type, customerId As Integer) As Task(Of CustomerHandlerData)
        Dim dataInitAttr As CustomerHandlerDataProviderAttribute() = t.GetCustomAttributes(GetType(CustomerHandlerDataProviderAttribute), True)

        'maybe we should move customerId to GetData()
        'this will force stopping of copy-pasting to Run2Async
        If customerId = 0 AndAlso dataInitAttr.Length = 1 Then
            Return Await dataInitAttr(0).GetData().ConfigureAwait(False)
        End If

        Dim rProv = New RegularCustomerHandlerDataProvider()
        Dim filterBatch = (t.Name <> "PendingTransactionHandler")
        Return Await rProv.GetData(customerId, filterBatch).ConfigureAwait(False)
    End Function

    Public Shared Async Function RunAsync(hi As HandlerInfo, Optional CustomerID As Integer = 0) As Task
        If ExitRequested Then Return
        Dim period = hi.Period
        Dim startTime = hi.DailyStartTime
        Dim type As String = hi.Type.FullName
        Try
            'Await ReplenishmentHandler.InitReplenishments().ConfigureAwait(False)

            Dim timestamp = Stopwatch.GetTimestamp()
            Dim last As Long = 0
            Dim lastDate As Date

            Dim UnscheduledRun As Boolean = ReadyToRun(hi)
            If UnscheduledRun = False Then
                If Not ((startTime.HasValue AndAlso Now.TimeOfDay >= startTime.Value AndAlso (Not LastDateRun.TryGetValue(type, lastDate) OrElse lastDate < Today)) _
                OrElse (Not startTime.HasValue AndAlso (Not LastRun.TryGetValue(type, last) OrElse (last + period) <= timestamp OrElse (last > 0 AndAlso timestamp < 0))) OrElse CustomerID > 0) Then Return
            End If

            Using Await runLock.UseWaitAsync().ConfigureAwait(False)
                logGsStartFile.Info($"start {If(UnscheduledRun, "unscheduled ", "")}", $"{type}")
                'IO.File.AppendAllText("c:\log\gs_taskstart.txt", $"{Now} - start {If(UnscheduledRun, "unscheduled ", "")}- {type}{vbCrLf}")
                'LastRun(type) = Stopwatch.GetTimestamp() 'work started
                'If startTime.HasValue Then LastDateRun(type) = Now
            End Using

            'Dim ds As DataSet
            'Dim params As New List(Of SqlParameter)
            'params.Add(New SqlParameter("@getAll", 0))
            'If CustomerID > 0 Then
            '    params.Add(New SqlParameter("@id", CustomerID))
            'End If

            'ds = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", params.ToArray).ConfigureAwait(False)

            'ds.Relations.Add(New DataRelation("CustomerCoins", ds.Tables(0).Columns("id"), ds.Tables(1).Columns("customerID")))
            'ds.Relations.Add(New DataRelation("CustomerAccounts", ds.Tables(0).Columns("id"), ds.Tables(2).Columns("customerID")))
            'ds.Relations.Add(New DataRelation("LastBlocks", ds.Tables(0).Columns("id"), ds.Tables(4).Columns("customerID")))

            'Dim tasks As List(Of Task)
            'If hi.Type.Name = "PendingTransactionHandler" Then
            '    tasks = ds.Tables(0).Select.Select(Function(x) RunAsync(hi, x)).ToList
            'Else
            '    tasks = ds.Tables(0).Select("isnull(runBatch,0)=0").Select(Function(x) RunAsync(hi, x)).ToList
            'End If

            Dim handlerData = Await GetCustomerHandlerData(hi.Type, CustomerID).ConfigureAwait(False)
            Dim tasks = handlerData.Customers.Select(Function(x) RunAsync(hi, x, handlerData.Data)).ToList()

            'now we start all tasks and do not wait for all of them to finish. Instead, we try to start only customers, that are not in process right now
            'but for now do this only for PendingTransactionHandler
            Dim waitForAllTasks = (hi.Type.Name <> "PendingTransactionHandler")

            If waitForAllTasks Then
                'if we don't use TimeoutAfter here and customer task stuck forever, handler will not be restarted by Service1
                Await Task.WhenAll(tasks).TimeoutAfter(hi.MaxRunTime.TotalMilliseconds).ConfigureAwait(False)
            End If

            Using Await runLock.UseWaitAsync().ConfigureAwait(False)
                Dim elapsed = New TimeSpan(Stopwatch.GetTimestamp() - timestamp)
                logGsStartFile.Info($"stop {If(UnscheduledRun, "unscheduled ", "")}", $"{type}{If(elapsed.TotalSeconds > 1, " " & elapsed.TotalSeconds, "")}")
                'IO.File.AppendAllText("c:\log\gs_taskstart.txt", $"{Now} - stop {If(UnscheduledRun, "unscheduled ", "")}- {type}{If(elapsed.TotalSeconds > 1, " " & elapsed.TotalSeconds, "")}{vbCrLf}")
            End Using

            LastRun(type) = Stopwatch.GetTimestamp()
            If startTime.HasValue Then LastDateRun(type) = Now
            hi.LastRunDate = DateTime.Now
        Catch ex As Exception
            Logger.Log(hi.Type.Name, ex)
            LastRun(type) = Stopwatch.GetTimestamp() - period / 2
            hi.LastRunDate = DateTime.Now - New TimeSpan(period / 2)
        End Try
    End Function

    Protected Shared ReadOnly Property LastRun As New Dictionary(Of String, Long)
    Protected Shared ReadOnly Property LastDateRun As New Dictionary(Of String, Date)

    Public Shared ReadOnly TaskList As New List(Of HandlerBase)
    Public Shared TaskListSync As New SemaphoreSlim(1, 1)

    'Private Shared Async Function RunAsync(Of T As {HandlerBase, New})(R As DataRow) As Task
    '    Await RunAsync(GetType(T), R).ConfigureAwait(False)
    'End Function

    Private Shared Async Function RunAsync(hi As HandlerInfo, R As DataRow, handlerData As Object) As Task
        Try
            Dim id As Integer = GlobalStaffing.Common.ConvertInteger(R("id"))
            If Service1.isPaused(id) Then Return

            Using Await hi.SyncRoot.UseWaitAsync().ConfigureAwait(False)
                If hi.Tasks.Any(Function(x) x.CustomerId = id) Then Return
            End Using

            Service1.IncrementWorkingThreads(id)
            Dim instance As HandlerBase = Nothing
            Dim lastError As Exception = Nothing
            Dim hri As HandlerRunInfo = Nothing
            Try
                instance = Activator.CreateInstance(hi.Type)
                instance.TaskName = hi.Type.Name & " customerid: " & id
                instance.StartTime = Now
                'Await TaskListSync.WaitAsync()
                'Try
                '    TaskList.Add(instance)
                'Finally
                '    TaskListSync.Release()
                'End Try

                hri = New HandlerRunInfo With {.Instance = instance, .TaskName = instance.TaskName, .StartTime = Now, .CustomerId = id}
                Using Await hi.SyncRoot.UseWaitAsync().ConfigureAwait(False)
                    hi.Tasks.Add(hri)
                End Using

                instance.SetHandlerData(handlerData)

                instance.EndTime = DateTime.MinValue
                instance.Init(R)

                If instance.Customer.ActiveStatus = Customer.eActiveStatus.Active Then
                    instance.CoinList = New List(Of CryptoCoin)(instance.Coins) ' Await CommonHandlerBase.GetCoinList.ConfigureAwait(False)
                End If

                Await instance.RunAsync().ConfigureAwait(False)
            Catch e As Exception
                lastError = New Exception("unexpected error, customer:" & id & " - " & e.ToString)
            End Try
            If instance IsNot Nothing Then
                instance.EndTime = Now
                hri.FinishTime = DateTime.Now
            End If

            Service1.DecrementWorkingThreads(id)

            'If hri IsNot Nothing Then
            '    Using Await hi.SyncRoot.UseWaitAsync().ConfigureAwait(False)
            '        hi.Tasks.Remove(hri)
            '    End Using
            '    instance.Dispose()
            'End If

            'If instance IsNot Nothing Then
            '    Await TaskListSync.WaitAsync.ConfigureAwait(False)
            '    Try
            '        TaskList.Remove(instance)
            '    Finally
            '        TaskListSync.Release()
            '    End Try
            '    instance.Dispose()
            'End If

            If lastError IsNot Nothing Then
                Throw lastError
            End If
        Catch ex As Exception
            Logger.Log(hi.Type.Name, ex)
        End Try
    End Function
    Protected Sub New()

    End Sub

    Public Sub Init(R As DataRow)

        CustomerID = GlobalStaffing.Common.ConvertInteger(R("id"))
        IntermediateSegmentID = GlobalStaffing.Common.ConvertInteger(R("IntermediateSegmentID"))
        'Name = GlobalStaffing.Common.ConvertString(R("name"))
        'IncomingAddress = GlobalStaffing.Common.ConvertString(R("entryWallet"))
        'PrivateKeyID = GlobalStaffing.Common.ConvertString(R("privateKeyID"))
        ServiceWallet = GlobalStaffing.Common.ConvertString(R("serviceWallet"))
        FeeServiceWallet = GlobalStaffing.Common.ConvertString(R("feeServiceWallet"))
        serviceKeyID = GlobalStaffing.Common.ConvertString(R("serviceKeyID"))
        ServiceFee = GlobalStaffing.Common.ConvertDecimal(R("serviceFee"))
        TaxFee = GlobalStaffing.Common.ConvertDecimal(R("taxFee"))
        FiatCode = GlobalStaffing.Common.ConvertString(R("fiatCode"))
        StartDate = GlobalStaffing.Common.ConvertDate(R("startDate"))
        'LastBlock = GlobalStaffing.Common.ConvertLong(R("lastBlock"))
        'LastBlockBB = GlobalStaffing.Common.ConvertLong(R("lastBlockBB"))
        'ArchiveLastBlock = GlobalStaffing.Common.ConvertLong(R("archiveLastBlock"))
        apiKey = GlobalStaffing.Common.ConvertString(R("apiKey"))
        secretKeyID = GlobalStaffing.Common.ConvertString(R("secretKeyID"))
        TempWallet = GlobalStaffing.Common.ConvertString(R("tempWallet"))
        tempWalletPrivateKeyID = GlobalStaffing.Common.ConvertString(R("tempWalletPrivateKeyID"))
        'TempWalletLastBlock = GlobalStaffing.Common.ConvertLong(R("tempWalletLastBlock"))
        TempWalletAgreementHook = GlobalStaffing.Common.ConvertString(R("TempWalletAgreementHook"))
        TempWalletRightSignatureAPI = GlobalStaffing.Common.ConvertString(R("tempWalletRightSignatureAPI"))
        SignerName = GlobalStaffing.Common.ConvertString(R("SignerName"))
        SignerEmail = GlobalStaffing.Common.ConvertString(R("SignerEmail"))
        Proxy = GlobalStaffing.Common.ConvertString(R("proxy"))
        ExchangeApiKey = GlobalStaffing.Common.ConvertString(R("exchangeApiKey"))
        exchangeSecretKeyID = GlobalStaffing.Common.ConvertString(R("exchangeSecretKeyID"))
        ExchangeProxy = GlobalStaffing.Common.ConvertString(R("exchangeProxy"))
        ExchangeApiKeyA = GlobalStaffing.Common.ConvertString(R("exchangeApiKeyA"))
        exchangeSecretKeyIDA = GlobalStaffing.Common.ConvertString(R("exchangeSecretKeyIDA"))
        ExchangeProxyA = GlobalStaffing.Common.ConvertString(R("exchangeProxyA"))
        RefundWallet = GlobalStaffing.Common.ConvertString(R("refundWallet"))
        refundWalletPrivateKeyID = GlobalStaffing.Common.ConvertString(R("refundWalletPrivateKeyID"))
        'RefundWalletLastBlock = GlobalStaffing.Common.ConvertLong(R("refundWalletLastBlock"))
        RefundWalletBTC = GlobalStaffing.Common.ConvertString(R("refundWalletBTC"))
        refundWalletBTCPrivateKeyID = GlobalStaffing.Common.ConvertString(R("refundWalletBTCPrivateKeyID"))
        'RefundWalletBTCLastBlock = GlobalStaffing.Common.ConvertLong(R("refundWalletBTCLastBlock"))
        reserveID = GlobalStaffing.Common.ConvertLong(R("reserveID"))
        'ThemeURL = GlobalStaffing.Common.ConvertString(R("themeURL"))
        Customer = New Customer(R, R.GetChildRows("CustomerCoins"), R.GetChildRows("CustomerAccounts"))
        Dim ds = GlobalStaffing.SessionBasket.Plaids(CustomerID)
        Plaids = ds.Tables(1).Select.Select(Function(x) New PlaidAccount(x)).ToList()
        PlaidTokens = ds.Tables(0).Select.Select(Function(x) New PlaidToken(x, Plaids)).ToList()
        Apps = GlobalStaffing.SessionBasket.Apps(CustomerID).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
        Coins = R.GetChildRows("CustomerCoins").Select(Function(Row) New CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb"), .Network = Row("network"), .isCredit = GlobalStaffing.Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = GlobalStaffing.Common.ConvertInteger(Row("creditCustomerID")), .preserveWallet = GlobalStaffing.Common.ConvertString(Row("preserveWallet")), .isColdStorage = GlobalStaffing.Common.ConvertBoolean(Row("coldStorage"))}).ToList()
        Wallets = R.GetChildRows("CustomerAccounts").Select(Function(Row) New CustomerAccount(Row, Apps, Plaids)).ToList()
        If Wallets.Exists(Function(x) x.App Is Nothing AndAlso x.appID > 0) Then
            GlobalStaffing.SessionBasket.Apps(CustomerID) = Nothing
            Apps = GlobalStaffing.SessionBasket.Apps(CustomerID).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
            Wallets = R.GetChildRows("CustomerAccounts").Select(Function(Row) New CustomerAccount(Row, Apps, Plaids)).ToList()
        End If
        Customer.Apps = Apps
        Customer.Wallets = Wallets
        Dim lbRows = R.GetChildRows("LastBlocks")
        LastBlock = GlobalStaffing.Common.ConvertULong(lbRows.FirstOrDefault(Function(x) CInt(x("customerID")) = CustomerID AndAlso x("blockchain").ToString = "ETH")?("storageLastBlock"))
        LastBlockBB = GlobalStaffing.Common.ConvertULong(lbRows.FirstOrDefault(Function(x) CInt(x("customerID")) = CustomerID AndAlso x("blockchain").ToString = "BBETH")?("storageLastBlock"))
        LastBlockBTC = GlobalStaffing.Common.ConvertULong(lbRows.FirstOrDefault(Function(x) CInt(x("customerID")) = CustomerID AndAlso x("blockchain").ToString = "BTC")?("storageLastBlock"))
        ArchiveLastBlock = GlobalStaffing.Common.ConvertULong(lbRows.FirstOrDefault(Function(x) CInt(x("customerID")) = CustomerID AndAlso x("blockchain").ToString = "ETH")?("archiveLastBlock"))
        TempWalletLastBlock = GlobalStaffing.Common.ConvertULong(lbRows.FirstOrDefault(Function(x) CInt(x("customerID")) = CustomerID AndAlso x("blockchain").ToString = "ETH")?("tempWalletLastBlock"))
        RefundWalletLastBlock = GlobalStaffing.Common.ConvertULong(lbRows.FirstOrDefault(Function(x) CInt(x("customerID")) = CustomerID AndAlso x("blockchain").ToString = "ETH")?("refundWalletLastBlock"))
        RefundWalletBTCLastBlock = GlobalStaffing.Common.ConvertULong(lbRows.FirstOrDefault(Function(x) CInt(x("customerID")) = CustomerID AndAlso x("blockchain").ToString = "BTC")?("refundWalletLastBlock"))
        masterUserID = GlobalStaffing.Common.ConvertInteger(R("masterUserID"))

        For Each lbr In lbRows.Where(Function(x) x.Field(Of Integer)("customerId") = CustomerID)
            LastWalletBlocks(lbr.Field(Of String)("blockchain")) = New WalletFullBlockInfo(lbr)
        Next

        SystemFee = GlobalStaffing.Common.ConvertDecimal(R("feeExchangeSpread"))

        GasWallet = GlobalStaffing.Common.ConvertString(R("gasWallet"))
        GasWalletPrivateKeyID = GlobalStaffing.Common.ConvertString(R("GasWalletPrivateKeyID"))
        IncomingGasWallet = GlobalStaffing.Common.ConvertString(R("incomingGasWallet"))
        IncomingGasWalletPrivateKeyID = GlobalStaffing.Common.ConvertString(R("incomingGasWalletPKID"))
    End Sub

    Protected MustOverride Async Function RunAsync() As Task

    Protected Shared Async Function LockTransaction(T As Transaction) As Task(Of Boolean)
        Return Await LockTransaction(T.id).ConfigureAwait(False)
    End Function

    Public Shared Async Function LockTransaction(tID As Integer) As Task(Of Boolean)
        'TODO check with Nick if we need scaleout for this
        If Await LockObj.WaitAsync(200) Then
            Try
                Dim lock As SemaphoreSlim
                If TransactionLocks.ContainsKey(tID) Then
                    lock = TransactionLocks(tID)
                Else
                    lock = New SemaphoreSlim(1, 1)
                    TransactionLocks(tID) = lock
                End If
                Return Await lock.WaitAsync(100).ConfigureAwait(False)
            Finally
                LockObj.Release()
            End Try
        End If
        Return False
    End Function

    Protected Shared Async Function ReleaseTransaction(T As Transaction) As Task
        Await ReleaseTransaction(T.id).ConfigureAwait(False)
    End Function

    Public Shared Async Function ReleaseTransaction(tID As Integer) As Task
        Await LockObj.WaitAsync().ConfigureAwait(False)
        Try
            If TransactionLocks.ContainsKey(tID) Then
                TransactionLocks(tID).Release()
                TransactionLocks.Remove(tID)
            End If
        Finally
            LockObj.Release()
        End Try
    End Function

    Private Shared LockObj As New SemaphoreSlim(1, 1)
    Private Shared TransactionLocks As New Dictionary(Of Integer, SemaphoreSlim)

    Property Customer As Customer
    Property reserveID As Integer
    Property Plaids As List(Of PlaidAccount)
    Property PlaidTokens As List(Of PlaidToken)
    Property CustomerID As Integer
    Property IntermediateSegmentID As Integer
    'Property Name As String
    ReadOnly Property IncomingAddress As String
        Get
            Return CheckingWallet?.address
        End Get
    End Property

    'Private PrivateKeyID As String
    'Private _PrivateKey As String
    Private serviceKeyID As String
    Private _ServiceKey As String

    ReadOnly Property ServiceKey As String
        Get
            If String.IsNullOrEmpty(_ServiceKey) Then
                Try
                    _ServiceKey = GlobalStaffing.Common.GetVaultStringAsync(serviceKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in serviceKeyID column of customer table for record with customerID=" & CustomerID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _ServiceKey
        End Get
    End Property
    ReadOnly Property PrivateKey As String
        Get
            Return CheckingWallet?.PrivateKey
        End Get
    End Property
    ReadOnly Property SignerKey As String
        Get
            Return CheckingWallet?.SignerKey
        End Get
    End Property
    ReadOnly Property PrivateKeyID As String
        Get
            Return CheckingWallet?.PrivateKeyID
        End Get
    End Property
    ReadOnly Property SignerKeyID As String
        Get
            Return CheckingWallet?.SignerKeyID
        End Get
    End Property

    Property masterUserID As Integer
    Property IncomingGasWallet As String
    Protected IncomingGasWalletPrivateKeyID As String
    Private _IncomingGasWalletPrivateKey As String
    ReadOnly Property IncomingGasWalletPrivateKey As String
        Get
            If String.IsNullOrEmpty(_IncomingGasWalletPrivateKey) Then
                Try
                    _IncomingGasWalletPrivateKey = GlobalStaffing.Common.GetVaultStringAsync(IncomingGasWalletPrivateKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in IncomingGasWalletPrivateKeyID column of customer table for record with customerID=" & CustomerID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _IncomingGasWalletPrivateKey
        End Get
    End Property
    Property GasWallet As String
    Protected GasWalletPrivateKeyID As String
    Private _GasWalletPrivateKey As String
    ReadOnly Property GasWalletPrivateKey As String
        Get
            If String.IsNullOrEmpty(_GasWalletPrivateKey) Then
                Try
                    _GasWalletPrivateKey = GlobalStaffing.Common.GetVaultStringAsync(GasWalletPrivateKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in GasWalletPrivateKeyID column of customer table for record with customerID=" & CustomerID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _GasWalletPrivateKey
        End Get
    End Property
    Property TempWallet As String
    Property TempWalletAgreementHook As String
    Property TempWalletRightSignatureAPI As String

    Protected tempWalletPrivateKeyID As String
    Private _TempWalletPrivateKey As String
    ReadOnly Property TempWalletPrivateKey As String
        Get
            If String.IsNullOrEmpty(_TempWalletPrivateKey) Then
                Try
                    _TempWalletPrivateKey = GlobalStaffing.Common.GetVaultStringAsync(tempWalletPrivateKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in tempWalletPrivateKeyID column of customer table for record with customerID=" & CustomerID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _TempWalletPrivateKey
        End Get
    End Property

    Property TempWalletLastBlock As ULong
    Property ArchiveLastBlock As ULong
    Property FeeServiceWallet As String
    Property ServiceWallet As String
    Property ServiceFee As Decimal
    Property TaxFee As Decimal
    Property FiatCode As String
    Public _SystemFee As Decimal
    WriteOnly Property SystemFee As Decimal
        Set(value As Decimal)
            _SystemFee = value
        End Set
    End Property
    Property StartDate As Date
    Property LastBlock As ULong
    Property LastBlockBB As ULong
    Property LastBlockBTC As ULong
    Property apiKey As String

    Property LastWalletBlocks As Dictionary(Of String, WalletFullBlockInfo) = New Dictionary(Of String, WalletFullBlockInfo)(StringComparer.OrdinalIgnoreCase)


    Private secretKeyID As String
    Private _apiSecretKey As String
    ReadOnly Property apiSecretKey As String
        Get
            If String.IsNullOrEmpty(_apiSecretKey) Then
                Try
                    _apiSecretKey = GlobalStaffing.Common.GetVaultStringAsync(secretKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in secretKeyID column of customer table for record with customerID=" & CustomerID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _apiSecretKey
        End Get
    End Property

    Property SignerName As String
    Property SignerEmail As String
    Public Property Apps As List(Of CustomerApp)
    Property Coins As List(Of CryptoCoin)
    Property CoinList As List(Of CryptoCoin)
    Property Wallets As List(Of CustomerAccount)
    Shared Property CN As SqlConnection
    Property Proxy As String

    Property ExchangeApiKey As String
    Private exchangeSecretKeyID As String
    Private _ExchangeSecretKey As String
    ReadOnly Property ExchangeSecretKey As String
        Get
            If String.IsNullOrEmpty(_ExchangeSecretKey) Then
                Try
                    _ExchangeSecretKey = GlobalStaffing.Common.GetVaultStringAsync(exchangeSecretKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in exchangeSecretKeyID column of customer table for record with customerID=" & CustomerID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _ExchangeSecretKey
        End Get
    End Property
    Property ExchangeProxy As String

    Property ExchangeApiKeyA As String
    Private exchangeSecretKeyIDA As String
    Private _ExchangeSecretKeyA As String
    ReadOnly Property ExchangeSecretKeyA As String
        Get
            If String.IsNullOrEmpty(_ExchangeSecretKeyA) Then
                Try
                    _ExchangeSecretKeyA = GlobalStaffing.Common.GetVaultStringAsync(exchangeSecretKeyIDA).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in exchangeSecretKeyID column of customer table for record with customerID=" & CustomerID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _ExchangeSecretKeyA
        End Get
    End Property
    Property ExchangeProxyA As String

    Property RefundWallet As String
    Protected refundWalletPrivateKeyID As String
    Private _RefundWalletPrivateKey As String
    ReadOnly Property RefundWalletPrivateKey As String
        Get
            If String.IsNullOrEmpty(_RefundWalletPrivateKey) Then
                Try
                    _RefundWalletPrivateKey = GlobalStaffing.Common.GetVaultStringAsync(refundWalletPrivateKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in refundWalletPrivateKeyID column of customer table for record with customerID=" & CustomerID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _RefundWalletPrivateKey
        End Get
    End Property

    Property RefundWalletLastBlock As ULong

    Property RefundWalletBTC As String
    Protected refundWalletBTCPrivateKeyID As String
    Private _RefundWalletBTCPrivateKey As String
    ReadOnly Property RefundWalletBTCPrivateKey As String
        Get
            If String.IsNullOrEmpty(_RefundWalletBTCPrivateKey) Then
                Try
                    _RefundWalletBTCPrivateKey = GlobalStaffing.Common.GetVaultStringAsync(refundWalletBTCPrivateKeyID).GetAwaiter().GetResult()
                Catch ex As Security.Cryptography.CryptographicException
                    If ex.Message.IndexOf("Key does not exist") >= 0 Then
                        Throw New Exception("Wrong data in refundWalletBTCPrivateKeyID column of customer table for record with customerID=" & CustomerID.ToString())
                    End If
                    Throw New Exception("Unexpected error.", ex)
                End Try
            End If
            Return _RefundWalletBTCPrivateKey
        End Get
    End Property

    Property RefundWalletBTCLastBlock As ULong

    Public ReadOnly Property CheckingWallet As CustomerAccount
        Get
            Return Wallets?.FirstOrDefault(Function(x) x.typeID = eAccountType.IncomeWallet)
        End Get
    End Property

    Public Shared Async Function GetHandlerLock(CustomerID As Integer) As Task(Of Threading.SemaphoreSlim)
        Await HandlerLockLock.WaitAsync.ConfigureAwait(False)
        Try
            Dim sLock As Threading.SemaphoreSlim = Nothing
            If Not HandlerLock.TryGetValue(CustomerID, sLock) Then
                sLock = New Threading.SemaphoreSlim(1, 1)
                HandlerLock.Add(CustomerID, sLock)
            End If
            Return HandlerLock(CustomerID)

        Finally
            HandlerLockLock.Release()
        End Try
    End Function

    Public Property TaskName As String

    Private _StartTime As Date
    Private _InLoopTime As Date
    Public Property StartTime As Date
        Get
            Return _StartTime
        End Get
        Set(value As Date)
            _StartTime = value
            _InLoopTime = value
        End Set
    End Property
    Public Property InLoopTime As Date
        Get
            Return _InLoopTime
        End Get
        Set(value As Date)
            _InLoopTime = value
        End Set
    End Property
    Public Property EndTime As Date
    Public Property SubTask As New TaskStack

    Private Shared _bbWalletPrivateKey As String
    Private Shared _bbWalletAddress As String

    Public Shared ReadOnly Property bbWalletPrivateKey As String
        Get
            If String.IsNullOrEmpty(_bbWalletPrivateKey) Then
                _bbWalletPrivateKey = ConfigurationManager.AppSettings("bbWalletKey")
            End If
            Return _bbWalletPrivateKey
        End Get
    End Property
    Public Shared ReadOnly Property bbWalletAddress As String
        Get
            If String.IsNullOrEmpty(_bbWalletAddress) Then
                _bbWalletAddress = EthBase.GetWalletAddress(bbWalletPrivateKey)
            End If
            Return _bbWalletAddress
        End Get
    End Property

    Friend Property Profiles As List(Of DestinationProfile)

    Public Class TaskStack
        Public itemList As New List(Of String)
        Public Function Enter(subTask As String) As Integer
            Try
                itemList.Add(subTask)
                Return itemList.Count
            Catch ex As Exception
                IO.File.AppendAllText("c:\log\TaskStatusError.txt", Now & " " & ex.ToString)
                Throw ex
            End Try

        End Function
        Public Sub [Exit]()
            Try
                itemList.RemoveAt(itemList.Count - 1)
            Catch ex As Exception
                IO.File.AppendAllText("c:\log\TaskStatusError.txt", Now & " " & ex.ToString)
                Throw ex
            End Try
        End Sub
        Public Overrides Function ToString() As String
            Try
                Return String.Join(" > ", itemList)
            Catch ex As Exception
                IO.File.AppendAllText("c:\log\TaskStatusError.txt", Now & " " & ex.ToString)
                Throw ex
            End Try
        End Function

    End Class

    Protected Shared Function FindWallet(C As Customer, A As String, coinCode As String, network As String) As CustomerAccount
        If C Is Nothing OrElse String.IsNullOrEmpty(A) Then
            Return Nothing
        End If

        If Not String.IsNullOrEmpty(C.IncomingGasWalletPrivateKeyID) AndAlso
                Not String.IsNullOrEmpty(C.incomingGasWallet) AndAlso
                String.Equals(A, C.incomingGasWallet, StringComparison.InvariantCultureIgnoreCase) Then
            Dim wFrom As New CustomerAccount With {
                    .App = New CustomerApp() With {.bankID = C.incomingGasWallet, .secretKeyID = C.IncomingGasWalletPrivateKeyID, .Network = network, .useIntermediate = eChoice.No},
                    .CoinCode = coinCode,
                    .typeID = eAccountType.StorageWallet,
                    .customerID = C.ID
                    }
            Return wFrom
        End If
        Dim W = C.Wallets.FirstOrDefault(Function(x)
                                             If A.StartsWith("accID:") Then
                                                 Return x.ID = A.Replace("accID:", "")
                                             Else
                                                 Return x.address.ToLower() = A.ToLower() AndAlso x.CoinCode.ToLower() = coinCode.ToLower() AndAlso x.network.ToLower() = network.ToLower()
                                             End If
                                         End Function)
        If W IsNot Nothing Then Return W
        Dim App = C.Apps.SelectMany(Function(x) x.Archives.Where(Function(y) y.bankID.ToLower() = A.ToLower() AndAlso y.bankName.ToLower() = coinCode.ToLower() AndAlso y.Network.ToLower() = network.ToLower())).FirstOrDefault()
        If App Is Nothing Then Return Nothing
        W = C.Wallets.FirstOrDefault(Function(x) x.appGroupID = App.groupID)?.Clone(App)
        Return W

    End Function

    Protected Function FindWallet(address As String, coinCode As String, network As String) As CustomerAccount
        If String.IsNullOrEmpty(address) Then
            Return Nothing
        End If

        SubTask.Enter("FindWallet")
        Try
            If Not String.IsNullOrEmpty(IncomingGasWalletPrivateKeyID) AndAlso
                Not String.IsNullOrEmpty(IncomingGasWallet) AndAlso
                String.Equals(address, IncomingGasWallet, StringComparison.InvariantCultureIgnoreCase) Then
                Dim wFrom As New CustomerAccount With {
                    .App = New CustomerApp() With {.bankID = IncomingGasWallet, .secretKeyID = IncomingGasWalletPrivateKeyID, .Network = network, .useIntermediate = eChoice.No},
                    .CoinCode = coinCode,
                    .typeID = eAccountType.StorageWallet,
                    .customerID = CustomerID
                    }
                Return wFrom
            End If
            Dim W = Wallets.FirstOrDefault(Function(x)
                                               If address.StartsWith("accID:") Then
                                                   Return x.ID = address.Replace("accID:", "")
                                               Else
                                                   Return x.address.ToLower() = address.ToLower() AndAlso x.CoinCode.ToLower() = coinCode.ToLower() AndAlso x.network.ToLower() = network.ToLower()
                                               End If
                                           End Function)
            If W IsNot Nothing Then Return W
            Dim A = Apps.SelectMany(Function(x) x.Archives.Where(Function(y) y.bankID.ToLower() = address.ToLower() AndAlso y.bankName.ToLower() = coinCode.ToLower() AndAlso y.Network.ToLower() = network.ToLower())).FirstOrDefault()
            If A Is Nothing Then Return Nothing
            W = Wallets.FirstOrDefault(Function(x) x.appGroupID = A.groupID)?.Clone(A)
            Return W
        Finally
            SubTask.Exit()
        End Try
    End Function

    Protected Shared Async Function FindFromWalletAsync(C As Customer, t As Transaction) As Task(Of CustomerAccount)
        Dim reservePool = Await ReservePoolMgr.ReservePoolAsync(C.ReserveID, t.fromCoinCode, t.fromNetwork).ConfigureAwait(False)
        Dim w = reservePool.Wallets.Where(Function(x) x.address.ToLower() = t.fromAddress.ToLower()).FirstOrDefault()
        If w Is Nothing AndAlso t.fromNetwork = CryptoCoin.NetworkWyre Then
            Dim acc = Await FindWalletFromWyre(C, t).ConfigureAwait(False)
            Return acc
        End If

        Dim wFrom As CustomerAccount = Nothing

        If w IsNot Nothing Then
            wFrom = New CustomerAccount With
            {
                .App = New CustomerApp() With {.bankID = t.fromAddress, .secretKeyID = w.privateKeyID, .Network = w.network, .useIntermediate = eChoice.No, .ProviderData = w.WalletData},
                .CoinCode = t.fromCoinCode,
                .typeID = eAccountType.StorageWallet,
                .customerID = t.CustomerID
            }
        End If

        If wFrom Is Nothing Then
            Dim rwService = Biz.Services.ServiceFactory.GetReserveWalletService()
            Dim wi = Await rwService.Find(t.fromAddress, t.fromCoinCode, t.fromNetwork)
            If wi IsNot Nothing Then
                wFrom = New CustomerAccount With
                {
                    .App = New CustomerApp() With {.bankID = t.fromAddress, .secretKeyID = wi.PrivateKeyId, .Network = wi.Network, .useIntermediate = eChoice.No},
                    .CoinCode = t.fromCoinCode,
                    .typeID = eAccountType.StorageWallet,
                    .customerID = t.CustomerID
                }
                If wi.ReserveId <> C.ReserveID Then
                    wFrom.customerID = (Await ReservePoolMgr.LoadReservePoolByIdAsync(wi.ReserveId).ConfigureAwait(False)).MasterCustomerId
                End If
            End If
        End If

        Return wFrom
    End Function

    Protected Async Function FindFromWalletAsync(t As Transaction) As Task(Of CustomerAccount)
        Dim reservePool = Await ReservePoolMgr.ReservePoolAsync(Customer.ReserveID, t.fromCoinCode, t.fromNetwork).ConfigureAwait(False)
        Dim w = reservePool.Wallets.Where(Function(x) x.address.ToLower() = t.fromAddress.ToLower()).FirstOrDefault()
        If w Is Nothing AndAlso t.fromNetwork = CryptoCoin.NetworkWyre Then
            Dim acc = Await FindWalletFromWyre(t).ConfigureAwait(False)
            Return acc
        End If

        Dim wFrom As CustomerAccount = Nothing

        If w IsNot Nothing Then
            wFrom = New CustomerAccount With
            {
                .App = New CustomerApp() With {.bankID = t.fromAddress, .secretKeyID = w.privateKeyID, .Network = w.network, .useIntermediate = eChoice.No, .ProviderData = w.WalletData},
                .CoinCode = t.fromCoinCode,
                .typeID = eAccountType.StorageWallet,
                .customerID = t.CustomerID
            }
        End If

        If wFrom Is Nothing Then
            Dim rwService = Biz.Services.ServiceFactory.GetReserveWalletService()
            Dim wi = Await rwService.Find(t.fromAddress, t.fromCoinCode, t.fromNetwork)
            If wi IsNot Nothing Then
                wFrom = New CustomerAccount With
                {
                    .App = New CustomerApp() With {.bankID = t.fromAddress, .secretKeyID = wi.PrivateKeyId, .Network = wi.Network, .useIntermediate = eChoice.No},
                    .CoinCode = t.fromCoinCode,
                    .typeID = eAccountType.StorageWallet,
                    .customerID = t.CustomerID
                }
                If wi.ReserveId <> Customer.ReserveID Then
                    wFrom.customerID = (Await ReservePoolMgr.LoadReservePoolByIdAsync(wi.ReserveId).ConfigureAwait(False)).MasterCustomerId
                End If
            End If
        End If

        Return wFrom
    End Function

    Protected Shared Async Function FindWalletFromWyre(C As Customer, t As Transaction) As Task(Of CustomerAccount)
        Dim wcws = Biz.Services.ServiceFactory.GetWyreCustomerWalletService()
        Dim w = Await wcws.FindWalletByAddress(t.fromAddress)
        If w Is Nothing Then Return Nothing

        'set Network='WYRE', because App has network='ETH'
        Dim wFrom = New CustomerAccount With
        {
            .App = New CustomerApp() With {.bankID = t.fromAddress, .Network = CryptoCoin.NetworkWyre, .useIntermediate = eChoice.No, .Provider = eNetworkProvider.Wyre},
            .CoinCode = t.fromCoinCode,
            .typeID = eAccountType.StorageWallet,
            .Provider = eNetworkProvider.Wyre,
            .customerID = t.CustomerID
        }
        Return wFrom
    End Function

    Protected Async Function FindWalletFromWyre(t As Transaction) As Task(Of CustomerAccount)
        Dim wcws = Biz.Services.ServiceFactory.GetWyreCustomerWalletService()
        Dim w = Await wcws.FindWalletByAddress(t.fromAddress)
        If w Is Nothing Then Return Nothing

        'set Network='WYRE', because App has network='ETH'
        Dim wFrom = New CustomerAccount With
        {
            .App = New CustomerApp() With {.bankID = t.fromAddress, .Network = CryptoCoin.NetworkWyre, .useIntermediate = eChoice.No, .Provider = eNetworkProvider.Wyre},
            .CoinCode = t.fromCoinCode,
            .typeID = eAccountType.StorageWallet,
            .Provider = eNetworkProvider.Wyre,
            .customerID = t.CustomerID
        }
        Return wFrom
    End Function

    Protected Shared Function FindWalletFromInvoice(C As Customer, t As Transaction) As CustomerAccount
        Dim p = C.InvoiceForwardWallets.FirstOrDefault(Function(x) x.walletAddress.ToLower = t.fromAddress.ToLower)
        If p Is Nothing Then Return Nothing

        Dim Wfrom = New CustomerAccount With
        {
            .App = New CustomerApp() With {.bankID = t.fromAddress, .secretKeyID = p.secretKeyID, .Network = p.network, .useIntermediate = eChoice.No},
            .CoinCode = t.fromCoinCode,
            .typeID = eAccountType.StorageWallet
        }
        Return Wfrom
    End Function

    Protected Function FindWalletFromInvoice(t As Transaction) As CustomerAccount
        Dim p = Customer.InvoiceForwardWallets.FirstOrDefault(Function(x) x.walletAddress.ToLower = t.fromAddress.ToLower)
        If p Is Nothing Then Return Nothing

        Dim Wfrom = New CustomerAccount With
        {
            .App = New CustomerApp() With {.bankID = t.fromAddress, .secretKeyID = p.secretKeyID, .Network = p.network, .useIntermediate = eChoice.No},
            .CoinCode = t.fromCoinCode,
            .typeID = eAccountType.StorageWallet
        }
        Return Wfrom
    End Function

    Public Shared Async Function GetTransactionPath(T As Transaction, Customer As Customer) As Task(Of TransactionPath)
        If Customer Is Nothing Then Throw New ArgumentNullException("Customer")
        Dim ret As New TransactionPath
        'Dim cList = CommonHandlerBase.CachedCustomers
        'Dim Customer = cList.FirstOrDefault(Function(x) x.ID = T.CustomerID)

        Dim customerService = Biz.Services.ServiceFactory.GetCustomerService()
        Dim Coins = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)

        Try
            If Customer.Profiles Is Nothing Then
                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(Customer.ID).ConfigureAwait(False)
                Customer.Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList
            End If
            ret.P = Customer.Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
            If ret.P Is Nothing Then
                GlobalStaffing.SessionBasket.ResetProfilesForCustomer(T.CustomerID)
                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(Customer.ID).ConfigureAwait(False)
                Customer.Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList
                ret.P = Customer.Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
            End If
            Dim Wfrom = FindWallet(Customer, T.fromAddress, T.fromCoinCode, T.fromNetwork)
            If Wfrom Is Nothing AndAlso T.type = eTransactionType.Consolidation Then
                Wfrom = FindFromWalletAsync(Customer, T).GetAwaiter().GetResult
            End If
            If Wfrom Is Nothing AndAlso T.type = eTransactionType.ForwardIncoming Then
                Wfrom = FindWalletFromInvoice(Customer, T)
            End If
            If Wfrom Is Nothing AndAlso T.fromAddress.StartsWith("invest:") = False Then
                customerService.ClearCache()
                CommonHandlerBase.CachedCustomers = customerService.GetAll()
                Customer = CommonHandlerBase.CachedCustomers.FirstOrDefault(Function(x) x.ID = T.CustomerID)
                Wfrom = FindWallet(Customer, T.fromAddress, T.fromCoinCode, T.fromNetwork)
                If Wfrom Is Nothing Then
                    Throw New Exception("Customer: " & T.CustomerID & ". From Wallet not found - " & T.fromAddress)
                End If
            End If

            ret.Wfrom = Wfrom
            ret.Wto = FindWallet(Customer, T.toAddress, T.toCoinCode, T.Network)
            Dim fromCoin As CryptoCoin, toCoin As CryptoCoin, reserveCoin As CryptoCoin
            If Wfrom Is Nothing Then
                reserveCoin = Coins.FindCoin(T.fromCoinCode, T.fromNetwork)
                If Not String.IsNullOrEmpty(T.fromWalletBB) Then
                    fromCoin = Coins.FindCoin(reserveCoin.bbCoinCode, "BB")
                Else
                    fromCoin = reserveCoin
                End If
                If fromCoin Is Nothing Then
                    Throw New Exception("Customer: " & T.CustomerID & ". From Coin was not found")
                End If
            Else
                If Not String.IsNullOrEmpty(Wfrom.bbCoinCode) Then
                    fromCoin = Coins.FindCoin(Wfrom.bbCoinCode, "BB")
                    reserveCoin = Coins.FindCoin(Wfrom.CoinCode, Wfrom.network)
                Else
                    fromCoin = Coins.FindCoin(Wfrom.CoinCode, Wfrom.network)
                    reserveCoin = fromCoin
                End If
                If fromCoin Is Nothing AndAlso Wfrom.typeID = eAccountType.Exchange AndAlso Wfrom.App.exchangeID = ExchangeService.Exchange.SendWyre Then
                    fromCoin = Coins.FindCoin("USDC", "ETH")
                ElseIf fromCoin Is Nothing Then
                    Throw New Exception("Customer: " & T.CustomerID & ". From Coin was not found")
                End If
            End If

            ret.fromCoin = fromCoin

            ret.isSameReservePool = True

            Dim wal = Await WalletPoolMgr.bbWallet(T.toAddress, T.toCoinCode).ConfigureAwait(False)
            If wal IsNot Nothing Then
                toCoin = Coins.FindCoin(wal.BBcoinCode, "BB")
                If toCoin Is Nothing Then ' if no BB support on this account then execute on regular blockchain
                    toCoin = Coins.FindCoin(T.toCoinCode, T.Network)
                    If toCoin Is Nothing Then
                        toCoin = New CryptoCoin With {.CoinCode = T.toCoinCode, .Network = T.Network}
                    End If
                End If
                Dim toCustomer = Await customerService.GetById(wal.CustomerID).ConfigureAwait(False)
                'ret.isSameReservePool = (ReservePoolMgr.IsWyreReserveNeeded(Wfrom?.App) = ReservePoolMgr.IsWyreReserveNeeded(toCustomer) AndAlso Customer.ReserveID = toCustomer.ReserveID)
                ret.isSameReservePool = Customer.ReserveID = toCustomer.ReserveID
            Else
                toCoin = Coins.FindCoin(T.toCoinCode, T.Network)
                If toCoin Is Nothing Then
                    toCoin = New CryptoCoin With {.CoinCode = T.toCoinCode, .Network = T.Network}
                End If
                ret.isSameReservePool = True
            End If

            'for consolidation we use direct WYRE transaction, like ETH does. network will be WYRE
            'but for user transactions force TokensExchange
            Dim isSameCoinTransfer = (T.fromCoinCode = T.toCoinCode AndAlso T.fromNetwork = T.Network) OrElse (toCoin.CoinCode.ToLower = fromCoin.bbCoinCode.ToLower)
            Dim forceExchange = (Wfrom?.Provider = eNetworkProvider.Wyre AndAlso Not T.type = eTransactionType.Consolidation _
                AndAlso (Not isSameCoinTransfer Or Not ret.isSameReservePool))

            ret.toCoin = toCoin
            Dim Anonymous = ret.P.Anonymous
            If T.toAddress.StartsWith("invest:") OrElse T.fromAddress.StartsWith("invest:") Then
                ret.Path = eTransactionPath.Invest
            ElseIf T.type = eTransactionType.VendorAutoPay AndAlso
            String.Equals(T.txID, "n/a", StringComparison.InvariantCultureIgnoreCase) AndAlso
            T.toAddress = "Burn" Then
                ret.Path = eTransactionPath.BBBurn
            ElseIf T.type = eTransactionType.Refund Then
                If String.Equals(T.txID, "n/a", StringComparison.InvariantCultureIgnoreCase) Then
                    ret.Path = eTransactionPath.FakeRefund
                Else
                    ret.Path = eTransactionPath.Refund
                End If
            ElseIf T.type = eTransactionType.ServiceReplenish AndAlso fromCoin.CoinCode.ToLower = toCoin.CoinCode.ToLower AndAlso T.Network.ToLower = T.fromNetwork.ToLower Then
                ret.Path = eTransactionPath.SameCoin
                Anonymous = eAnonymousType.None
            ElseIf Wfrom?.typeID = eAccountType.InterestWalet Then
                ret.Path = eTransactionPath.InvestingWithdrawal
            ElseIf ret.Wto?.typeID = eAccountType.InterestWalet Then
                ret.Path = eTransactionPath.InvestingDeposit
            ElseIf Wfrom?.IsWalletSource AndAlso (ret.Wto Is Nothing OrElse ret.Wto.IsWalletSource) AndAlso Not String.IsNullOrEmpty(T.toAddress) AndAlso
                toCoin.Network.ToLower <> "sol" AndAlso
                ((fromCoin.isbbEthBlockchain AndAlso toCoin.bbCoinCode.ToLower = fromCoin.CoinCode.ToLower) OrElse (Not ret.isSameReservePool AndAlso fromCoin.isbbEthBlockchain() AndAlso fromCoin.CoinCode.ToLower() = toCoin.CoinCode.ToLower())) AndAlso
                Anonymous = eAnonymousType.None AndAlso
                ret.P.exchangeSplit <= 1 AndAlso
                (ret.P.Type = eDestinationProfileType.Wallet OrElse (ret.P.Type = eDestinationProfileType.Withdraw AndAlso ret.P.withdrawAppID = 0)) AndAlso
                Not forceExchange AndAlso
                T.fromNetwork.ToLower = T.Network.ToLower Then
                ret.Path = eTransactionPath.BBSameBaseCoin
            ElseIf (Wfrom?.isCredit OrElse Wfrom?.IsWalletSource AndAlso
                ((T.fromCoinCode.ToLower = T.toCoinCode.ToLower AndAlso T.fromNetwork.ToLower = T.Network.ToLower) OrElse (toCoin.CoinCode.ToLower = fromCoin.bbCoinCode.ToLower AndAlso T.fromNetwork.ToLower = T.Network.ToLower)) AndAlso
                Anonymous = eAnonymousType.None AndAlso
                (ret.P.Type = eDestinationProfileType.Wallet OrElse (ret.P.Type = eDestinationProfileType.Withdraw AndAlso ret.P.withdrawAppID = 0)) AndAlso
                ret.P.exchangeSplit <= 1 AndAlso
                (ret.Wto Is Nothing OrElse ret.Wto.IsWalletSource)) AndAlso
                Not forceExchange Then
                ret.Path = eTransactionPath.SameCoin
            ElseIf (
                T.exchangeProviderType <> eExchangeProviderType.Defi OrElse
                (
                    String.IsNullOrEmpty(T.fromWalletBB) AndAlso ' option to use Wfrom.bbAddress instead of T.fromWalletBB
                    T.transactionSpeed > eTransferSpeed.Urgent
                ) OrElse
                (
                    (Not String.IsNullOrEmpty(Wfrom?.bbAddress) OrElse Not Wfrom.App.autoReplinish) AndAlso
                    reserveCoin.IsNative
                ) OrElse
                (
                    Not String.IsNullOrEmpty(Wfrom.App.ColdStorageID)
                )
                ) AndAlso
                    (T.exchangeProviderType <> eExchangeProviderType.Defi OrElse Wfrom.App.autoReplinish) AndAlso
                    ret.P.Type <> eDestinationProfileType.SpritzBill AndAlso
                    ret.P.Type <> eDestinationProfileType.SpritzBank AndAlso
                    ret.P.Type <> eDestinationProfileType.SpritzCard AndAlso
                    (
                        Wfrom.typeID = eAccountType.Exchange OrElse
                        Not String.IsNullOrEmpty(T.fromWalletBB) OrElse
                        (Anonymous = eAnonymousType.None AndAlso Wfrom.App.useIntermediate = eChoice.No) OrElse
                        (Wfrom.App.useIntermediate = eChoice.Auto AndAlso Anonymous = eAnonymousType.None) OrElse
                        T.type = eTransactionType.Transfer OrElse
                        T.type = eTransactionType.Consolidation
                    ) Then
                'ElseIf T.exchangeProviderType <> eExchangeProviderType.Defi AndAlso
                '    P.Type <> eDestinationProfileType.SpritzBill AndAlso P.Type <> eDestinationProfileType.SpritzBank AndAlso P.Type <> eDestinationProfileType.SpritzCard AndAlso
                '    (Wfrom.typeID = eAccountType.Exchange OrElse
                '    Not String.IsNullOrEmpty(T.fromWalletBB) OrElse
                '    (Anonymous = eAnonymousType.None AndAlso Wfrom.App.useIntermediate = eChoice.No) OrElse
                '    (Wfrom.App.useIntermediate = eChoice.Auto AndAlso Anonymous = eAnonymousType.None) OrElse
                '    T.type = eTransactionType.Transfer OrElse T.type = eTransactionType.Consolidation) Then
                If Not String.IsNullOrEmpty(T.fromWalletBB) AndAlso Not String.IsNullOrEmpty(T.toAddress) AndAlso ret.P.Type = eDestinationProfileType.Wallet AndAlso
                    Anonymous <> eAnonymousType.Monero AndAlso T.exchangeTicketID = 0 Then
                    ret.Path = eTransactionPath.BBExchangedOnReserve
                Else
                    ret.Path = eTransactionPath.ExchangedOnService
                End If
            Else
                ret.Path = eTransactionPath.Intermediate
            End If
        Catch ex As Exception
            ret.Path = eTransactionPath.Unknown
        End Try
        Return ret
    End Function

    Public Overridable Sub SetHandlerData(data As Object)

    End Sub

    Public Shared Function GetReplenishmentConfig(replType As eReplenishmentType, Optional C As Customer = Nothing, Optional W As CustomerApp = Nothing) As ReplenishmentConfig
        Dim cfg = New ReplenishmentConfig With {
            .ReplenishmentType = replType,
            .AllowNativeCoinReplenishment = replType = eReplenishmentType.Intermediate,
            .AllowSystemReplenishmentSource = If(C Is Nothing, True, C.allowGasReplenish),
            .PrioritySources = New List(Of ReplenishmentSource)
        }
        If W IsNot Nothing AndAlso W.ReplenishAppID > 0 Then
            Dim A = C.Apps.FirstOrDefault(Function(x) x.ID = W.ReplenishAppID)
            If A IsNot Nothing Then
                cfg.PrioritySources.Add(New ReplenishmentSource With {.Address = A.bankID, .PrivateKeyID = A.secretKeyID, .Network = A.Network})
            End If
        End If
        If C IsNot Nothing AndAlso Not String.IsNullOrEmpty(C.GasWalletPrivateKeyID) Then
            cfg.PrioritySources.Add(New ReplenishmentSource With {.Address = C.GasWallet, .PrivateKeyID = C.GasWalletPrivateKeyID, .Network = "ETH"})
        End If
        Return cfg
    End Function
    Public Shared Function GetReplenishmentConfig(replType As eReplenishmentType, Optional cRow As DataRow = Nothing, Optional W As CustomerApp = Nothing) As ReplenishmentConfig
        Dim cfg = New ReplenishmentConfig With {
            .ReplenishmentType = replType,
            .AllowNativeCoinReplenishment = replType = eReplenishmentType.Intermediate,
            .AllowSystemReplenishmentSource = If(cRow Is Nothing, True, cRow("allowGasReplenish")),
            .PrioritySources = New List(Of ReplenishmentSource)
        }
        If W IsNot Nothing AndAlso W.ReplenishAppID > 0 Then
            Dim aRow = SessionBasket.Apps(cRow("ID")).Select($"id={W.ReplenishAppID}").FirstOrDefault()
            If aRow IsNot Nothing Then
                cfg.PrioritySources.Add(New ReplenishmentSource With {.Address = aRow("bankID"), .PrivateKeyID = aRow("secretKeyID"), .Network = aRow("Network")})
            End If
        End If
        If cRow IsNot Nothing AndAlso Not String.IsNullOrEmpty(cRow("GasWalletPrivateKeyID")) Then
            cfg.PrioritySources.Add(New ReplenishmentSource With {.Address = cRow("GasWallet"), .PrivateKeyID = cRow("GasWalletPrivateKeyID"), .Network = "ETH"})
        End If
        Return cfg
    End Function

    Public Function GetReplenishmentConfig(replType As eReplenishmentType, wallet As CustomerAccount) As ReplenishmentConfig
        Dim cfg = New ReplenishmentConfig With {
            .ReplenishmentType = replType,
            .AllowNativeCoinReplenishment = replType = eReplenishmentType.Intermediate,
            .AllowSystemReplenishmentSource = Customer.allowGasReplenish,
            .PrioritySources = New List(Of ReplenishmentSource)
        }
        If wallet IsNot Nothing AndAlso wallet.App IsNot Nothing AndAlso wallet.App.ReplenishAppID > 0 Then
            Dim A = Apps.FirstOrDefault(Function(x) x.ID = wallet.App.ReplenishAppID)
            If A IsNot Nothing Then
                cfg.PrioritySources.Add(New ReplenishmentSource With {.Address = A.bankID, .PrivateKeyID = A.secretKeyID, .Network = A.Network})
            End If
        End If
        If Not String.IsNullOrEmpty(GasWalletPrivateKeyID) Then
            cfg.PrioritySources.Add(New ReplenishmentSource With {.Address = GasWallet, .PrivateKeyID = GasWalletPrivateKeyID, .Network = "ETH"})
        End If
        Return cfg
    End Function
#Region "IDisposable Support"
    Private disposedValue As Boolean ' To detect redundant calls


    Public ReadOnly Property isDisposed As Boolean
        Get
            Return disposedValue
        End Get
    End Property

    ' IDisposable
    Protected Overridable Sub Dispose(disposing As Boolean)
        If Not disposedValue Then
            If disposing Then
                ' TODO: dispose managed state (managed objects).
            End If

            Customer = Nothing
            Plaids = Nothing
            PlaidTokens = Nothing
            Apps = Nothing
            Coins = Nothing
            CoinList = Nothing
            Wallets = Nothing

            'If CN IsNot Nothing AndAlso CN.State = ConnectionState.Open Then
            '    CN.Close()
            'End If
            'CN?.Dispose()
        End If
        disposedValue = True
    End Sub

    ' This code added by Visual Basic to correctly implement the disposable pattern.
    Public Sub Dispose() Implements IDisposable.Dispose
        ' Do not change this code.  Put cleanup code in Dispose(disposing As Boolean) above.
        Dispose(True)
        ' TODO: uncomment the following line if Finalize() is overridden above.
        ' GC.SuppressFinalize(Me)
    End Sub
#End Region

End Class
