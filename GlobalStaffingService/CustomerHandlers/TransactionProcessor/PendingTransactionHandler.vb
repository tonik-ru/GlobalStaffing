Imports System.Configuration
Imports System.Data.SqlClient
Imports System.IO
Imports System.Numerics
Imports System.Runtime.CompilerServices
Imports System.Text.RegularExpressions
Imports GlobalStaffing
Imports GlobalStaffing.Biz
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Biz.Services.Accounting
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.EthDTO
Imports GlobalStaffingCrypto.extListOfCryptoCoin
Imports GlobalStaffingCrypto.Models
Imports HtmlAgilityPack
Imports NBitcoin.Scripting.OutputDescriptor
Imports Nethereum.RPC.Eth.Filters
Imports Nethereum.Util
Imports Org.BouncyCastle.Ocsp

Public Class PendingTransactionHandlerDataProviderAttribute
    Inherits CustomerHandlerDataProviderAttribute

    Public Overrides Async Function GetData() As Task(Of CustomerHandlerData)
        Dim CN = DbConnectionFactory.CreateConnection()
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@customerID", -1))
        pList.Add(New SqlParameter("@type", -1))
        pList.Add(New SqlParameter("@status", -1))
        Dim DS As DataSet = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray).ConfigureAwait(False)
        DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
        Dim customerIDs As String = String.Join(",", DS.Tables(0).Select().Select(Function(x) x("customerID").ToString()).Distinct())
        pList.Clear()
        pList.Add(New SqlParameter("@getAll", 0))
        pList.Add(New SqlParameter("@ids", customerIDs))
        Dim dsCust = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetCustomers", pList.ToArray).ConfigureAwait(False)
        dsCust.Relations.Add(New DataRelation("CustomerCoins", dsCust.Tables(0).Columns("id"), dsCust.Tables(1).Columns("customerID")))
        dsCust.Relations.Add(New DataRelation("CustomerAccounts", dsCust.Tables(0).Columns("id"), dsCust.Tables(2).Columns("customerID")))
        dsCust.Relations.Add(New DataRelation("LastBlocks", dsCust.Tables(0).Columns("id"), dsCust.Tables(4).Columns("customerID")))

        Return New CustomerHandlerData With
        {
            .Customers = dsCust.Tables(0).Select.ToList(),
            .Data = DS
        }
    End Function
End Class

<ObsoleteHandlerAttribute("CommonPendingTransactionHandler is calling instead")>
<WorkingPeriodAttribute(15.0)>
<PendingTransactionHandlerDataProviderAttribute>
Public Class PendingTransactionHandler
    Inherits HandlerBase

    Private handlerInitData As DataSet
    Private Shared GateIoProxy As String

    Public Overrides Sub SetHandlerData(data As Object)
        handlerInitData = DirectCast(data, DataSet)
    End Sub

    Shared Sub New()
        Dim reader = New AppSettingsReader()
        EthGasPriceForClearGas = reader.GetValue("EthGasPriceForClearGas", GetType(Decimal))
        Try
            GateIoProxy = reader.GetValue("GateIoProxy", GetType(String))
        Catch ex As InvalidOperationException
            GateIoProxy = "http://45.91.171.52:3128"
        End Try
        Rnd = New Random
        Rnd.Next()
        Rnd.Next()
        Dim Cache = CacheFactory.GetCache(SessionBasket.CacheName)
        If Cache.Keys.Count > 0 Then
            Dim keysToRemove As New List(Of String)
            For Each key As CachedObjectId In Cache.Keys
                If key.GetStringKey().StartsWith("lockWallet: ") Then
                    keysToRemove.Add(key.GetStringKey())
                End If
            Next
            If keysToRemove.Count > 0 Then
                keysToRemove.ForEach(Sub(x) Cache.Remove(x))
            End If
        End If
    End Sub

    Public Sub New()
        ars = ServiceFactory.GetAccountingRegisterService()
        aps = ServiceFactory.GetAccountingPlanService()
        cs = ServiceFactory.GetCoinService()
        accountingService = New AccountingService()
        customerService = ServiceFactory.GetCustomerService()
        wcws = ServiceFactory.GetWyreCustomerWalletService()
        custAppService = ServiceFactory.GetCustomerAppService()
    End Sub

    Const ReplenishmentReserve As Decimal = 0.0015

    Protected aps As AccountingPlanService
    Protected ars As AccountingRegisterService
    Protected cs As CoinService
    Protected customerService As CustomerService
    Protected wcws As WyreCustomerWalletService
    Protected custAppService As CustomerAppService
    'Private Shared intermediateProfileIdForWyre As Integer
    Property accountingService As AccountingService
    Private walletsInProgress As New Dictionary(Of String, Integer)
    Shared Property Rnd As Random

    Shared Property ethcoin As New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .ContractAddress = "", .Network = "ETH"}

    Public Shared Property ReserveReplenishment As ReplenishmentConfig = New ReplenishmentConfig With {.ReplenishmentType = eReplenishmentType.Reserve}
    Public Shared Property EthReplenishment As ReplenishmentConfig = New ReplenishmentConfig With {.ReplenishmentType = eReplenishmentType.Regular}
    Public Shared Property IntermediateReplenishment As ReplenishmentConfig = New ReplenishmentConfig With {.ReplenishmentType = eReplenishmentType.Intermediate, .AllowNativeCoinReplenishment = True}
    Public Shared Property RefundReplenishment As ReplenishmentConfig = New ReplenishmentConfig With {.ReplenishmentType = eReplenishmentType.Refund}
    Public Shared Property EthGasPriceForClearGas As Decimal

    Public Shared Function IsEthReplenishmentAvailable(themeURL As String, coin As CryptoCoin) As Boolean
        Dim repl = ReplenishmentHandler.GetReplenishment(themeURL, coin, eReplenishmentType.Regular)
        Return repl IsNot Nothing AndAlso repl.AmountFiat > 0 AndAlso repl.LowLimit > 0 AndAlso Not String.IsNullOrEmpty(repl.FromAddress) AndAlso Not String.IsNullOrEmpty(repl.PrivateKey)
    End Function

    'Public Shared ReadOnly Property isEthReplenishmentAvailable As Boolean
    '    Get
    '        Throw New NotImplementedException()
    '        'Return EthReplenishment.AmountFiat > 0 AndAlso EthReplenishment.LowLimit > 0 AndAlso Not String.IsNullOrEmpty(EthReplenishment.FromAddress) AndAlso Not String.IsNullOrEmpty(EthReplenishment.PrivateKey)
    '    End Get
    'End Property

    'Public Shared ReadOnly Property isIntermediateReplenishmentAvailable As Boolean
    '    Get
    '        'Return IntermediateReplenishment.AmountFiat > 0 AndAlso IntermediateReplenishment.LowLimit > 0 AndAlso Not String.IsNullOrEmpty(IntermediateReplenishment.FromAddress) AndAlso Not String.IsNullOrEmpty(IntermediateReplenishment.PrivateKey)
    '    End Get
    'End Property

    Public Async Function RunTransactionAsync(T As Transaction) As Task
        SubTask.Enter("RunTransactionAsync")
        Try
            Dim lastException As Exception = Nothing
            Dim DeferTask As Task = Nothing
            'If Not GasPriceHandler.GasPriceReady Then Return
            If T.type = eTransactionType.Refund OrElse T.Outdated Then
                CommonPendingTransactionHandler.RemoveTransaction(T.id)
                Return
            End If
            If T.SystemFee = 0 Then T.SystemFee = Await GetSystemFee(T).ConfigureAwait(False)
            Dim skipDelay As Boolean = True
            Try
                Dim DeferTaskStart As Long = 0
                While {eTransactionStatus.AdminConfirmation,
                    eTransactionStatus.mpcSign,
                    eTransactionStatus.Pending,
                    eTransactionStatus.Processing,
                    eTransactionStatus.ProcessingInt,
                    eTransactionStatus.Step6,
                    eTransactionStatus.Step7,
                    eTransactionStatus.SentToDestination,
                    eTransactionStatus.bbBurn}.Contains(T.confirmStatus)
                    Dim StepSt = ExecutionTimeLogger.Start()

                    If Await checkAbortTransaction(T).ConfigureAwait(False) Then
                        Await ExecutionTimeLogger.Stop($"Removing transaction ({T.id})", StepSt).ConfigureAwait(False)
                        CommonPendingTransactionHandler.RemoveTransaction(T.id)
                        Return
                    End If
                    If Not skipDelay Then Await Task.Delay(500).ConfigureAwait(False)
                    skipDelay = False

                    'If Service1.isTransactionPaused(T.id) Then Continue While

                    If DeferTask?.IsCompleted = False Then GoTo ContinueWhile
                    If DeferTask IsNot Nothing Then
                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.DeferTaskFinished({T.id})", DeferTaskStart).ConfigureAwait(False)
                    End If
                    DeferTask = Nothing
                    T.errorDelaySeconds = 0

                    Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
                    Profiles = dsProfiles.Tables(0).Select.Select(Function(x) New DestinationProfile(x)).ToList

                    Dim txs = Await CommonPendingTransactionHandler.GetCustomerTransactions(CustomerID).ConfigureAwait(False)

                    If T.confirmStatus = eTransactionStatus.Pending AndAlso T.type <> eTransactionType.ServiceReplenish AndAlso Not AllowToProceed(txs) Then GoTo ContinueWhile

                    If (T.confirmStatus = eTransactionStatus.Pending OrElse
                    T.confirmStatus = eTransactionStatus.Step6) AndAlso
                    Not Await CheckTransactionQueue(T, txs.OrderBy(Function(x) x.id).ToList()).ConfigureAwait(False) Then GoTo ContinueWhile

                    If T.fromAmount = -100 Then
                        Dim txWait = txs.FirstOrDefault(Function(x)
                                                            Return x.fromAddress.ToLower = T.fromAddress.ToLower AndAlso
                                                        x.id < T.id AndAlso
                                                        x.fromCoinCode.ToLower = T.fromCoinCode.ToLower AndAlso
                                                        x.fromNetwork.ToLower = T.fromNetwork.ToLower AndAlso
                                                        x.confirmStatus <> eTransactionStatus.Cancelled AndAlso
                                                        x.confirmStatus <> eTransactionStatus.Complete AndAlso
                                                        x.confirmStatus <> eTransactionStatus.SentToDestination AndAlso
                                                        T.type <> eTransactionType.ServiceReplenish
                                                        End Function)
                        If txWait IsNot Nothing Then
                            Await SaveErrorInTransaction(T, $"Waiting in queue for transaction {txWait.id}")
                            GoTo ContinueWhile
                        End If
                    End If
                    If Not Await AllowProceed(T, txs).ConfigureAwait(False) Then
                        'step1 additional message
                        If T.confirmStatus = eTransactionStatus.Pending Then
                            Dim msg = "UVE: Current Account Status or other in-progress transactions is restricting transaction to complete"
                            If T.LastError <> msg Then
                                Await SaveErrorInTransaction(T, msg)
                            End If
                        End If
                        GoTo ContinueWhile
                    End If
                    lastException = Nothing
                    If Await LockTransaction(T).ConfigureAwait(False) Then
                        Try
                            Dim result As Boolean = True
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.ChecksBeforeStep({T.id})", StepSt).ConfigureAwait(False)
                            Dim stp = T.confirmStatus
                            If isInvestTransaction(T) Then
                                result = Await DispatchInvestTransaction(T, stp).ConfigureAwait(False)
                            Else
                                result = Await DispatchNormalTransaction(T, stp).ConfigureAwait(False)
                            End If
                            If result = False Then
                                MarkTransactionForQueue(T)
                            End If
                            If T.confirmStatus = eTransactionStatus.Cancelled Then
                                Await CleanUpOnCancel(T).ConfigureAwait(False)
                            End If
                            If T.confirmStatus <> stp Then
                                T.ActivityDetected = Now
                                skipDelay = True
                            End If
                        Catch ex As WalletLockedException
                            lastException = ex
                        Catch ex As WaitOperationException

                        Catch ex As NotSignedYetException

                        Catch ex As SigningAbortedException
                            Logger.Info("PendingTransactionHandler.RunTransactionAsync", $"SigningAbortedException({T.id})", True)
                            AbortSigningTransaction(T.id).GetAwaiter().GetResult()
                            SaveLastError(T, ex).GetAwaiter.GetResult()
                            SessionBasket.GetTransactionForSign(T.CustomerID) = Nothing
                        Catch ex As Exception
                            If ex.Message.Contains("Sending Fees") Then
                                Return
                            ElseIf ex.ToString.Contains("There was no endpoint listening at") Then
                                Logger.Log("PendingTransactionHandler.RunTransactionAsync", ex)
                            ElseIf ex.ToString.Contains("UVE:Cancelled Transaction cannot be changed") OrElse
                                ex.ToString.Contains("UVE:Completed Transaction cannot be changed") Then
                                CommonPendingTransactionHandler.NeedRefresh(T.id) = True
                            Else
                                If Not isDisposed Then
                                    Logger.Log("PendingTransactionHandler.RunTransactionAsync", New Exception("error on processing transaction " & T.id, ex))
                                End If
                            End If
                            lastException = ex
                        Finally
                            ReleaseTransaction(T).GetAwaiter().GetResult()
                        End Try
                        If lastException IsNot Nothing Then
                            Dim errText = lastException.Message
                            If errText.Contains("Persistent error exist") OrElse errText.Contains("in SendAsync") Then
                                errText = lastException.InnerException.Message
                            End If
                            Await SaveErrorInTransaction(T, errText)
                            lastException = Nothing
                        End If
                    End If
                    If T.errorDelaySeconds > 0 Then
                        skipDelay = False
                        DeferTask = Task.Delay(T.errorDelaySeconds * 1000)
                        Await ExecutionTimeLogger.Log($"TransactionProcessor.DeferTaskStart({T.errorDelaySeconds},{T.id})", TimeSpan.Zero).ConfigureAwait(False)
                        DeferTaskStart = ExecutionTimeLogger.Start
                    End If
ContinueWhile:
                    If T.createDate.AddDays(2) < Now AndAlso T.ActivityDetected.AddMinutes(5) < Now AndAlso T.confirmDate.AddMinutes(5) < Now AndAlso Not T.Hanged Then
                        T.Hanged = True
                        Await ExecutionTimeLogger.Log($"TransactionProcessor.HangedTransactionDetected({T.id})", TimeSpan.Zero).ConfigureAwait(False)
                        Exit While
                    End If
                    If T.Hanged Then
                        If T.ActivityDetected.AddMinutes(5) >= Now Then
                            T.Hanged = False
                            Await ExecutionTimeLogger.Log($"TransactionProcessor.HangedTransactionActivated({T.id})", TimeSpan.Zero).ConfigureAwait(False)
                        End If
                        Exit While
                    End If
                End While

            Catch ex As Exception
                If Not isDisposed Then
                    Logger.Log("PendingTransactionHandler.RunTransactionAsync", New Exception("error on processing transaction " & T?.id, ex))
                End If
                lastException = ex
            End Try
            If lastException IsNot Nothing AndAlso T IsNot Nothing Then
                Await SaveLastError(T, lastException)
            End If
        Finally
            Try
                Select Case T.confirmStatus
                    Case eTransactionStatus.Cancelled, eTransactionStatus.Complete ', eTransactionStatus.AdminConfirmation, eTransactionStatus.mpcSign
                        CommonPendingTransactionHandler.RemoveTransaction(T.id)
                End Select
            Catch
            End Try
            SubTask.Exit()
        End Try
    End Function

    Private Async Function DispatchNormalTransaction(T As Transaction, stp As eTransactionStatus) As Task(Of Boolean)
        Dim result As Boolean = True
        Dim st = ExecutionTimeLogger.Start()
        Select Case stp
            Case 9
                Await ProcessStep9(T).ConfigureAwait(False)
            Case 8
                Await ProcessStep8(T).ConfigureAwait(False)
            Case 7
                Await ProcessStep7(T).ConfigureAwait(False)
            Case 6
                result = Await ProcessStep6(T).ConfigureAwait(False)
            Case 5
                result = Await ProcessStep5(T).ConfigureAwait(False)
            Case 4
                result = Await ProcessStep4(T).ConfigureAwait(False)
            Case 1
                Await ProcessStep1(T).ConfigureAwait(False)
                If T.confirmStatus = eTransactionStatus.Pending Then
                    result = False
                End If
        End Select
        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step{CInt(stp)}({T.id}){If(T.confirmStatus <> stp, " next step:" & T.confirmStatus, "")}", st)
        Return result
    End Function

    Private Async Function GetSystemFee(T As Transaction) As Task(Of Decimal)
        Dim path = Await GetTransactionPath(T, Customer).ConfigureAwait(False)
        If path.fromCoin.isStableCoin AndAlso path.toCoin.isStableCoin AndAlso T.fromNetwork.ToLower = T.Network.ToLower Then
            Return 0
        Else
            Return _SystemFee
        End If
    End Function

    Private Async Function checkAbortTransaction(T As Transaction) As Task(Of Boolean)

        If ExitRequested Then
            Await ExecutionTimeLogger.Log($"Service stopping", TimeSpan.Zero).ConfigureAwait(False)
            Return True
        End If

        If CommonPendingTransactionHandler.NeedRefresh(T.id) Then
            CommonPendingTransactionHandler.NeedRefresh(T.id) = False
            Await ExecutionTimeLogger.Log($"NeedRefresh {T.id}", TimeSpan.Zero).ConfigureAwait(False)
            SessionBasket.IsNewTransactionWaiting = True
            Return True
        End If
        If Service1.isPaused(CustomerID) Then
            Await ExecutionTimeLogger.Log($"Customer has paused cID: {CustomerID} ({T.id})", TimeSpan.Zero).ConfigureAwait(False)
            Return True
        End If

        If Service1.isHandlerPaused("GlobalStaffingService.CommonPendingTransactionHandler") Then
            Await ExecutionTimeLogger.Log($"Handler has paused cID: {CustomerID} ({T.id})", TimeSpan.Zero).ConfigureAwait(False)
            Return True
        End If

        If CommonPendingTransactionHandler.isTransactionPaused(T.id) Then
            Await ExecutionTimeLogger.Log($"Transaction has paused tID: {T.id}", TimeSpan.Zero).ConfigureAwait(False)
            Return True
        End If

        If T.ExchangeState = ExchangeTaskState.ColdStorageAwaitingRestart Then
            Await ExecutionTimeLogger.Log($"ColdStorageAwaitingRestart ({T.id})", TimeSpan.Zero).ConfigureAwait(False)
            Return True
        End If

        If CommonPendingTransactionHandler.RunningTransactions.Contains(T.id) = False Then
            Await ExecutionTimeLogger.Log($"Transaction missed in running list tID: {T.id}", TimeSpan.Zero).ConfigureAwait(False)
            Return True
        End If

        If T.Outdated Then
            Await ExecutionTimeLogger.Log($"Transaction is outdated: {T.id}", TimeSpan.Zero).ConfigureAwait(False)
            Return True
        End If

        Return False
    End Function

    Private Async Function CheckTransactionQueue(R As DataRow) As Task(Of Boolean)
        Dim key As String = (R("fromWallet").ToString & "-" & R("fromNetwork").ToString).ToLower
        If walletsInProgress.ContainsKey(key) Then
            Dim T As New Transaction With {.id = CInt(R("id")), .CustomerID = CustomerID}
            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, $"Waiting in queue for transaction {walletsInProgress(key)}").ConfigureAwait(False)
            Return False
        Else
            Return True
        End If
    End Function
    Private Async Function CheckTransactionQueue(T As Transaction, txs As List(Of Transaction)) As Task(Of Boolean)
        Dim tx = txs.FirstOrDefault(Function(x) x.id < T.id AndAlso
                       T.fromAddress.ToLower = x.fromAddress.ToLower AndAlso
                       T.fromNetwork.ToLower = x.fromNetwork.ToLower AndAlso
                       T.fromCoinCode.ToLower = x.fromCoinCode.ToLower AndAlso
                       x.confirmStatus <> eTransactionStatus.Complete AndAlso
                       x.confirmStatus <> eTransactionStatus.Cancelled AndAlso
                       x.confirmStatus <> eTransactionStatus.SentToDestination AndAlso
                       T.type <> eTransactionType.ServiceReplenish)
        If tx IsNot Nothing Then
            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, $"Waiting in queue for transaction {tx.id}").ConfigureAwait(False)
            Return False
        Else
            Return True
        End If
        'Dim key As String = (T.fromAddress & "-" & T.fromNetwork).ToLower
        'If walletsInProgress.ContainsKey(key) AndAlso walletsInProgress(key) <> T.id Then
        '    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, $"Waiting in queue for transaction {walletsInProgress(key)}").ConfigureAwait(False)
        '    Return False
        'Else
        '    Return True
        'End If
    End Function

    Private Sub MarkTransactionForQueue(T As Transaction)
        If T.confirmStatus <> eTransactionStatus.Complete AndAlso T.confirmStatus <> eTransactionStatus.Cancelled Then
            Dim key = (T.fromAddress & "-" & T.fromNetwork).ToLower
            walletsInProgress(key) = T.id
        End If
    End Sub

    Protected Overrides Function RunAsync() As Task

    End Function

    Friend Async Function SaveLastError(currentTransaction As Transaction, lastException As Exception) As Task(Of Boolean)

        Dim pList As New List(Of SqlParameter)

        If lastException.ToString.Contains("TES: Validation errors") Then 'crypto.exchange can throw validation error
            pList.Add(New SqlParameter("@exchangeTicketID", -2)) 'treat as cancel, because Exchange rejected to accept
            pList.Add(New SqlParameter("@lastError", lastException.Message))
        ElseIf lastException.ToString.Contains("UVE:") Then
            pList.Add(New SqlParameter("@lastError", lastException.Message))
        Else
            pList.Add(New SqlParameter("@lastError", "Unexpected error: " & lastException.Message))
        End If

        Try
            pList.Add(New SqlParameter("@id", currentTransaction.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            Dim dt = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(currentTransaction, pList).ConfigureAwait(False)
        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("PendingTransactionHandler.RunAsync.ExceptionHandler", ex)
            End If
        End Try

        Return True
    End Function

    Friend Async Function AllowProceed(T As GlobalStaffing.Transaction, txList As List(Of GlobalStaffing.Transaction), Optional CheckAutoPay As Boolean = True) As Task(Of Boolean)
        Dim output = Customer.ActiveStatus = Customer.eActiveStatus.Active OrElse
            (Customer.ActiveStatus = Customer.eActiveStatus.ViewOnly AndAlso
                (T.type = eTransactionType.ServiceReplenish OrElse
                 T.type = eTransactionType.ServiceFee OrElse
                 T.type = eTransactionType.ServiceTax OrElse
                 T.type = eTransactionType.VendorAutoPay OrElse
                 T.type = eTransactionType.AccountClosing))

        If output = True AndAlso T.confirmStatus = eTransactionStatus.Pending Then
            If CheckAutoPay AndAlso Not (T.type = eTransactionType.ServiceReplenish OrElse
                 T.type = eTransactionType.ServiceFee OrElse
                 T.type = eTransactionType.ServiceTax OrElse
                 T.type = eTransactionType.VendorAutoPay OrElse
                 T.type = eTransactionType.AccountClosing) Then

                If txList.Exists(Function(x) x.type = eTransactionType.VendorAutoPay AndAlso x.fromCoinCode.ToLower = T.fromCoinCode.ToLower AndAlso x.fromNetwork.ToLower = T.fromNetwork.ToLower AndAlso x.fromAddress.ToLower = T.fromAddress.ToLower) Then
                    If Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.toAddress.ToLower AndAlso String.IsNullOrEmpty(x.bbAddress) = False) Is Nothing Then
                        output = False
                    End If
                End If
            End If
        End If

        Return output
    End Function

    Friend Async Function AllowProceed(T As Transaction, Optional DS As DataSet = Nothing, Optional CheckAutoPay As Boolean = True) As Task(Of Boolean)
        Dim output = Customer.ActiveStatus = Customer.eActiveStatus.Active OrElse
            (Customer.ActiveStatus = Customer.eActiveStatus.ViewOnly AndAlso
                (T.type = eTransactionType.ServiceReplenish OrElse
                 T.type = eTransactionType.ServiceFee OrElse
                 T.type = eTransactionType.ServiceTax OrElse
                 T.type = eTransactionType.VendorAutoPay OrElse
                 T.type = eTransactionType.AccountClosing))

        If output = True AndAlso T.confirmStatus = eTransactionStatus.Pending Then
            If CheckAutoPay AndAlso Not (T.type = eTransactionType.ServiceReplenish OrElse
                 T.type = eTransactionType.ServiceFee OrElse
                 T.type = eTransactionType.ServiceTax OrElse
                 T.type = eTransactionType.VendorAutoPay OrElse
                 T.type = eTransactionType.AccountClosing) Then

                If DS Is Nothing Then
                    DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", 6), New SqlParameter("@status", -1)}).ConfigureAwait(False)
                End If
                If DS.Tables(0).Select($"customerID={CustomerID} and type=6 and fromCoinCode='{T.fromCoinCode}' and fromNetwork='{T.fromNetwork}' and fromWallet='{T.fromAddress}'").Length > 0 Then
                    If Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.toAddress.ToLower AndAlso String.IsNullOrEmpty(x.bbAddress) = False) Is Nothing Then
                        output = False
                    End If
                End If
            End If
        End If

        Return output
    End Function

    Friend Shared Function AllowToProceed(tList As List(Of Transaction)) As Boolean
        Dim txs = tList.Where(Function(x) x.type = eTransactionType.ServiceReplenish).ToArray
        If txs.Count > 0 Then
            For Each tx In txs
                If tx.Details.Count > 0 Then
                    Return False
                End If
            Next
        End If
        Return True
    End Function

    <Obsolete("Use new version for List(Of Transaction)")>
    Friend Shared Async Function AllowToProceed(CN As SqlConnection, CustomerID As Integer, Optional DS As DataSet = Nothing) As Task(Of Boolean)
        If DS Is Nothing Then
            DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", 10), New SqlParameter("@status", -1)}).ConfigureAwait(False)
            DS.Relations.Add(New DataRelation("Details", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("transactionID")))
        End If
        Dim Rows = DS.Tables(0).Select("customerID=" + CustomerID.ToString() + " and type=10")
        If Rows.Length > 0 Then
            For Each R As DataRow In Rows
                If R.GetChildRows("Details").Count > 0 Then
                    Return False
                End If
            Next
        End If
        Return True
    End Function

    Public Shared Async Function WaitReceipt(CN As SqlConnection, txID As String, T As Transaction, tiID As Integer, trID As Integer, iID As Integer, fromAddress As String, privateKey As String, signerKey As String, toAddress As String, coin As CryptoCoin, amount As Decimal, isGas As Boolean, groupID As String) As Task(Of eTransactionStatus)
        Dim detail As TransactionDetail = T?.Details.LastOrDefault(Function(x)
                                                                       Return String.Compare(x.fromWallet, fromAddress, True) = 0 AndAlso
                                                                          String.Compare(x.toWallet, toAddress, True) = 0 AndAlso
                                                                          x.intermediateID = tiID AndAlso
                                                                          x.reserveID = trID AndAlso
                                                                          x.investID = iID AndAlso
                                                                          (x.isGas = isGas OrElse x.fromAmount = amount)
                                                                   End Function)

        If String.IsNullOrEmpty(txID) Then
            txID = If(detail IsNot Nothing, detail.txID, txID)
        End If
        Dim TE As New TransferEvent(coin, txID) With {.RawTx = detail?.rawTx}
        Dim start = Now
        Dim pk As String = Nothing
        If detail IsNot Nothing Then
            pk = Await GlobalStaffing.Common.GetVaultStringAsync(detail.privateKeyID).ConfigureAwait(False)
        End If
        Dim receipt = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, pk, coin, 1, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)
        While receipt.Status = eTransactionStatus.Processing
            If ExitRequested Then Throw New Exception("transaction status still 'processing'")
            If (Now - start).TotalMinutes < 2 Then
                Await Task.Delay(2000).ConfigureAwait(False)
            Else
                'txID = Await AdjustGasPriceAsync(CN, txID, T, tiID, trID, iID, fromAddress, privateKey, signerKey, toAddress, coin, amount, isGas, groupID)
                start = Now

                Return eTransactionStatus.Processing
            End If
            receipt = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, pk, coin, 1, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)
        End While

        If receipt.Status = eTransactionStatus.Cancelled Then
            detail = T.Details.FirstOrDefault(Function(x) String.Compare(x.txID, txID, True) = 0)
            If detail IsNot Nothing AndAlso detail.id > 0 Then
                Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, eTransactionStatus.Pending, detail).ConfigureAwait(False)
                T.Details.Remove(detail)
            End If
        ElseIf receipt.Status = eTransactionStatus.Complete Then
            detail = T.Details.FirstOrDefault(Function(x) String.Compare(x.txID, txID, True) = 0)
            If detail IsNot Nothing AndAlso detail.id > 0 Then
                Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, eTransactionStatus.Complete, detail).ConfigureAwait(False)
            End If
        End If

        Return receipt.Status
    End Function

    Public Shared Async Function SendAsync(CN As SqlConnection, T As Transaction, tiID As Integer, trID As Integer, iID As Integer, fromAddress As String, privateKey As String, signerKey As String, privateKeyID As String, signerKeyID As String, toAddress As String, coin As CryptoCoin, amount As Decimal, gasSpeed As String, possibleTxID As String, isGas As Boolean, Optional WaitComplete As Boolean = False, Optional groupID As String = Nothing, Optional gasAmount As BigInteger = Nothing, Optional allowDecreaseAmount As Boolean = False, Optional dontSend As Boolean = False) As Task(Of TransferEvent)
        Dim st As Long = ExecutionTimeLogger.Start()
        Dim mrs = ServiceFactory.GetMpcRequestsService()

        If String.IsNullOrEmpty(toAddress) Then
            Return New TransferEvent(New Exception("Error in SendAsync: toAddress is empty"))
        End If
        amount = Math.Floor(amount)
        If amount <= 0 Then
            Return New TransferEvent(New Exception("Zero amount transaction"))
        End If

        Dim detID = 0
        Dim te As TransferEvent = Nothing

        Dim lockKey = "lockWallet: " & fromAddress.ToLower
        Dim Cache = CacheFactory.GetCache(SessionBasket.CacheName)
        Dim Inserted As Boolean = False
        Try
            Cache.Insert(lockKey, T.id, New CreatePolicy(1440), False, False)
            Inserted = True
        Catch ex As Exception
        End Try
        If Not Inserted Then
            Dim lockedID = Cache.Retrieve(lockKey, False)
            If lockedID IsNot Nothing AndAlso CInt(lockedID) <> T.id Then Throw New WalletLockedException("Wallet locked by another transaction")
            If lockedID Is Nothing Then Cache.Insert(lockKey, T.id, New CreatePolicy(1440), False, False)
        End If
        Await ExecutionTimeLogger.Stop($"SendAsync.CP1({T.id})", st).ConfigureAwait(False)
        Try

            Dim detail As TransactionDetail = T?.Details.OrderBy(Function(x) x.id).LastOrDefault(Function(x)
                                                                                                     Return String.Compare(x.fromWallet, fromAddress, True) = 0 AndAlso
                                                                              String.Compare(x.toWallet, toAddress, True) = 0 AndAlso
                                                                              x.intermediateID = tiID AndAlso
                                                                              x.reserveID = trID AndAlso
                                                                              x.investID = iID AndAlso
                                                                              (x.Status Is Nothing OrElse x.Status) AndAlso
                                                                              (x.isGas = isGas OrElse x.fromAmount = amount) AndAlso
                                                                              x.fromCoinCode.ToLower = coin.CoinCode.ToLower AndAlso
                                                                              x.Network.ToLower = coin.Network.ToLower AndAlso
                                                                              (String.IsNullOrEmpty(x.groupID) AndAlso String.IsNullOrEmpty(groupID) OrElse x.groupID = groupID)
                                                                                                 End Function)
            If T.investID > 0 AndAlso detail Is Nothing Then
                Logger.Info($"SendAsync({T.id}) investID:{T.investID} groupID:{groupID} detail not found",
                            If(String.Join(vbCrLf, T?.Details.Select(Function(x) $"{x.id} {x.fromWallet} {x.toWallet} {x.intermediateID} {x.reserveID} {x.investID} {If(x.Status, "<null>")} {x.isGas} {x.fromAmount} {x.fromCoinCode} {x.Network} {x.groupID} {x.nonce} {x.SignStatus}")), ""))
            End If

            Dim nonceToLow As Boolean = False

            If detail IsNot Nothing Then
                Await ExecutionTimeLogger.Stop($"SendAsync.CP1.OldDetailFound({T.id})", st).ConfigureAwait(False)
                If detail.txID <> "" Then
                    te = Await GlobalStaffingCrypto.Crypto.GetTransactionByHash(coin, detail.txID, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)
                    If te Is Nothing AndAlso coin.isTronBlockchain Then
                        If detail.dt.AddMinutes(2) > Now Then
                            Throw New Exception("Tron blockchain is not ready")
                        Else
                            Return New TransferEvent(New Exception("Tron blockchain is not ready"))
                        End If
                    End If
                End If

                If te Is Nothing Then
                    Await ExecutionTimeLogger.Stop($"SendAsync.CP1.TxNotFound({T.id})", st).ConfigureAwait(False)
                    te = New TransferEvent(coin, detail.txID) With {
                            .Amount = detail.fromAmount,
                            .From = detail.fromWallet,
                            .GasLimit = detail.gasLimit,
                            .GasPrice = detail.gasPrice,
                            .Nonce = If(detail.nonce > 0, detail.nonce, Nothing),
                            .RawTx = detail.rawTx,
                            .[To] = detail.toWallet,
                            .SignStatus = detail.SignStatus,
                            .TransactionId = T.id,
                            .IsColdStorage = T.fromWallet?.App.ColdStorageID <> "",
                            .Description = detail.lastError
                        }
                    detID = detail.id

                    Dim dtDetails As DataTable = Nothing

                    If (T.investID = 0 OrElse isGas) AndAlso te.SignStatus = eSignTransactionStatus.FullSigned AndAlso ((coin.isBtcBlockchain = False AndAlso String.IsNullOrEmpty(te.RawTx)) OrElse (coin.isBtcBlockchain AndAlso (te.RawBtcTx Is Nothing)) OrElse (te.IsColdStorage = False AndAlso te.GasPrice > If(coin.isBtcBlockchain, GlobalStaffingCrypto.Crypto.RecommendedFeeRate(gasSpeed), GlobalStaffingCrypto.Crypto.RecommendedGasPrice(gasSpeed)))) Then
                        Await ExecutionTimeLogger.Stop($"SendAsync.CP1.PrepareSendAsync({T.id})", st).ConfigureAwait(False)
                        te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(te.From, privateKey, signerKey, te.To, coin, te.Amount, gasSpeed, possibleTxID, If(detail.nonce > 0, New Nethereum.Hex.HexTypes.HexBigInteger(te.Nonce), Nothing), If(gasAmount > 0, New Nethereum.Hex.HexTypes.HexBigInteger(gasAmount), Nothing), CryptoExtDataHelper.CreateExtData(T), allowDecreaseAmount).ConfigureAwait(False)
                        If te.LastError IsNot Nothing Then
                            Await ExecutionTimeLogger.Stop($"SendAsync.CP1.PrepareSendAsyncFailed({T.id})", st).ConfigureAwait(False)
                            If te.LastError.Message.IndexOf("Not enough funds") > -1 Then
                                Throw te.LastError
                            End If
                            Return te
                        End If
                        'TODO ask Nick about acceptable window when alowed to decrease amount for fee
                        If (Not allowDecreaseAmount AndAlso amount <> te.Amount) OrElse (allowDecreaseAmount AndAlso (amount < te.Amount OrElse amount * 0.95D > te.Amount)) Then
                            Throw New Exception("SendAsync - Amount: " & amount & " is not equal " & te.Amount)
                        End If
                        Dim pDetail As New List(Of SqlParameter)
                        pDetail.Add(New SqlParameter("@transactionID", T.id))
                        If tiID > 0 Then pDetail.Add(New SqlParameter("@intermediateID", tiID))
                        If trID > 0 Then pDetail.Add(New SqlParameter("@reserveID", trID))
                        If iID > 0 Then pDetail.Add(New SqlParameter("@investID", iID))
                        pDetail.Add(New SqlParameter("@txID", te.TxID))
                        If String.IsNullOrEmpty(te.RawTx) = False Then
                            pDetail.Add(New SqlParameter("@rawTx", te.RawTx))
                        ElseIf te.RawBtcTx IsNot Nothing Then
                            pDetail.Add(New SqlParameter("@rawTx", te.RawBtcTx.ToHex()))
                        End If
                        pDetail.Add(New SqlParameter("@fromWallet", te.From))
                        pDetail.Add(New SqlParameter("@toWallet", te.To))
                        pDetail.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                        pDetail.Add(New SqlParameter("@fromAmount", te.Amount))
                        pDetail.Add(New SqlParameter("@gasLimit", CDec(te.GasLimit)))
                        pDetail.Add(New SqlParameter("@gasPrice", CDec(te.GasPrice)))
                        pDetail.Add(New SqlParameter("@nonce", CDec(te.Nonce)))
                        pDetail.Add(New SqlParameter("@isGas", If(isGas, 1, 0)))
                        pDetail.Add(New SqlParameter("@pkID", privateKeyID))
                        pDetail.Add(New SqlParameter("@skID", signerKeyID))
                        pDetail.Add(New SqlParameter("@network", coin.Network))
                        pDetail.Add(New SqlParameter("@allowDecrease", allowDecreaseAmount))
                        pDetail.Add(New SqlParameter("@signStatus", te.SignStatus))
                        If String.IsNullOrEmpty(groupID) = False Then pDetail.Add(New SqlParameter("@groupID", groupID))
                        Await ExecutionTimeLogger.Stop($"SendAsync.CP1.spSaveTransactionDetail({T.id})", st).ConfigureAwait(False)
                        dtDetails = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pDetail.ToArray).ConfigureAwait(False)

                        Dim det = New TransactionDetail(dtDetails.Rows(0))
                        detID = det.id

                        If T.Details Is Nothing Then T.Details = New List(Of TransactionDetail)
                        T.Details.Add(det)
                    End If
                    If te.SignStatus <> eSignTransactionStatus.FullSigned Then
                        Await ExecutionTimeLogger.Stop($"SendAsync.CP1.NeedToSign({T.id})", st).ConfigureAwait(False)
                        Try
                            If T.fromWallet IsNot Nothing AndAlso Not isGas Then
                                te.IsColdStorage = (T.fromWallet.App.ColdStorageID <> "")
                            End If

                            If te.IsColdStorage Then
                                te.GroupID = groupID
                                PopulateMPCSigningData(T, te)
                                Await ExecutionTimeLogger.Stop($"SendAsync.CP1.WisColdStorage({T.id})", st).ConfigureAwait(False)
                            End If
                            Await ExecutionTimeLogger.Stop($"SendAsync.CP1.CallSign({T.id})", st).ConfigureAwait(False)
                            te = Await GlobalStaffingCrypto.Crypto.SignTransaction(coin, privateKey, te).ConfigureAwait(False)
                            Await ExecutionTimeLogger.Stop($"SendAsync.CP1.SignSuccess({T.id})", st).ConfigureAwait(False)
                            Dim pDetail As New List(Of SqlParameter)
                            pDetail.Add(New SqlParameter("@id", detID))
                            If String.IsNullOrEmpty(te.RawTx) = False Then
                                pDetail.Add(New SqlParameter("@rawTx", te.RawTx))
                            ElseIf te.RawBtcTx IsNot Nothing Then
                                pDetail.Add(New SqlParameter("@rawTx", te.RawBtcTx.ToHex()))
                            End If
                            pDetail.Add(New SqlParameter("@signStatus", te.SignStatus))
                            pDetail.Add(New SqlParameter("@txID", te.TxID))
                            Await ExecutionTimeLogger.Stop($"SendAsync.CP1.spSaveTransactionDetail2({T.id})", st).ConfigureAwait(False)
                            dtDetails = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pDetail.ToArray).ConfigureAwait(False)

                            If String.IsNullOrEmpty(te.RawTx) = False Then
                                detail.rawTx = te.RawTx
                            ElseIf te.RawBtcTx IsNot Nothing Then
                                detail.rawTx = te.RawBtcTx.ToHex()
                            End If
                            detail.txID = te.TxID
                            detail.SignStatus = te.SignStatus
                        Catch ex As NotSignedYetException
                            ExecutionTimeLogger.Stop($"SendAsync.CP1.NotSignedYetException({T.id})", st).ConfigureAwait(False).GetAwaiter().GetResult()
                            If ex.MpcSignatureData IsNot Nothing Then
                                mrs.RegisterTxSigningRequest(ex.MpcSignatureData)
                            End If
                            Throw
                        Catch ex As Exception
                            ExecutionTimeLogger.Stop($"SendAsync.CP1.Exception({T.id})", st).ConfigureAwait(False).GetAwaiter().GetResult()
                            Throw
                        End Try
                    End If


                    If te.SignStatus = eSignTransactionStatus.FullSigned AndAlso Not dontSend Then
                        Try
                            Await ExecutionTimeLogger.Stop($"SendAsync.CP1.SendTransaction({T.id})", st).ConfigureAwait(False)
                            te = Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, privateKey, te, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)
                        Catch ex As Exception
                            If ex.ToString.IndexOf("nonce too low") > -1 OrElse ex.Message = "dust" Then
                                nonceToLow = True
                            Else
                                Throw
                            End If
                        End Try
                    Else
                        Throw New NotSignedYetException
                    End If
                End If
            End If

            If T.investID > 0 AndAlso nonceToLow Then
                'TODO something
            End If

            If (T.investID = 0 OrElse isGas) AndAlso (detail Is Nothing OrElse nonceToLow) Then
                Await ExecutionTimeLogger.Stop($"SendAsync.CP2({T.id})", st).ConfigureAwait(False)
                If groupID = "fundbinance" AndAlso (T Is Nothing OrElse T.id <= 0) Then
                    Throw New Exception("Transaction ID missing")
                End If
                Dim bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(fromAddress, coin, 0, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False))
                If bal < amount Then
                    Return New TransferEvent(New Exception("Insufficient balance"))
                End If
                Await ExecutionTimeLogger.Stop($"SendAsync.CP2.PrepareSendAsync({T.id})", st).ConfigureAwait(False)
                te = Await GlobalStaffingCrypto.Crypto.PrepareSendAsync(fromAddress, privateKey, signerKey, toAddress, coin, amount, gasSpeed, possibleTxID, Nothing, If(gasAmount > 0, New Nethereum.Hex.HexTypes.HexBigInteger(gasAmount), Nothing), CryptoExtDataHelper.CreateExtData(T), allowDecreaseAmount).ConfigureAwait(False)
                If te.LastError IsNot Nothing Then
                    If te.LastError.Message.IndexOf("Not enough funds") > -1 Then
                        Throw te.LastError
                    End If
                    Return te
                End If
                'TODO ask Nick about acceptable window when alowed to decrease amount for fee
                If (Not allowDecreaseAmount AndAlso amount <> te.Amount) Then 'OrElse (allowDecreaseAmount AndAlso (amount < te.Amount OrElse amount * 0.95D > te.Amount)) Then
                    Throw New Exception("SendAsync - Amount: " & amount & " is not equal " & te.Amount)
                End If

                If coin.isEthBlockchain Then
                    bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(fromAddress, ethcoin, 0, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False))
                    If bal < CDec(te.GasLimit * te.GasPrice) Then
                        Return New TransferEvent(New Exception("Insufficient gas balance"))
                    End If
                End If

                If T IsNot Nothing AndAlso T.id > 0 Then
                    Dim pDetail As New List(Of SqlParameter)
                    pDetail.Add(New SqlParameter("@transactionID", T.id))
                    If tiID > 0 Then pDetail.Add(New SqlParameter("@intermediateID", tiID))
                    If trID > 0 Then pDetail.Add(New SqlParameter("@reserveID", trID))
                    If iID > 0 Then pDetail.Add(New SqlParameter("@investID", iID))
                    pDetail.Add(New SqlParameter("@txID", te.TxID))
                    If String.IsNullOrEmpty(te.RawTx) = False Then
                        pDetail.Add(New SqlParameter("@rawTx", te.RawTx))
                    ElseIf te.RawBtcTx IsNot Nothing Then
                        pDetail.Add(New SqlParameter("@rawTx", "n/a"))
                    End If
                    pDetail.Add(New SqlParameter("@fromWallet", fromAddress))
                    pDetail.Add(New SqlParameter("@toWallet", toAddress))
                    pDetail.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                    pDetail.Add(New SqlParameter("@fromAmount", If(te.Amount > 0, te.Amount, amount)))
                    pDetail.Add(New SqlParameter("@gasLimit", CDec(te.GasLimit)))
                    pDetail.Add(New SqlParameter("@gasPrice", CDec(te.GasPrice)))
                    pDetail.Add(New SqlParameter("@nonce", CDec(te.Nonce)))
                    pDetail.Add(New SqlParameter("@isGas", If(isGas, 1, 0)))
                    pDetail.Add(New SqlParameter("@pkID", privateKeyID))
                    pDetail.Add(New SqlParameter("@skID", signerKeyID))
                    pDetail.Add(New SqlParameter("@network", coin.Network))
                    pDetail.Add(New SqlParameter("@allowDecrease", allowDecreaseAmount))
                    pDetail.Add(New SqlParameter("@signStatus", te.SignStatus))
                    If String.IsNullOrEmpty(groupID) = False Then pDetail.Add(New SqlParameter("@groupID", groupID))
                    Await ExecutionTimeLogger.Stop($"SendAsync.CP2.spSaveTransactionDetail({T.id})", st).ConfigureAwait(False)
                    Dim dtDetails = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pDetail.ToArray).ConfigureAwait(False)
                    detID = GlobalStaffing.Common.ConvertInteger(dtDetails.Rows(0)("id"))

                    If T.Details Is Nothing Then T.Details = New List(Of TransactionDetail)
                    T.Details.Add(New TransactionDetail(dtDetails.Rows(0)))
                Else
                    If T Is Nothing Then
                        T = New Transaction With {.id = 0, .Details = New List(Of GlobalStaffing.TransactionDetail)}
                    End If
                    If T.Details Is Nothing Then T.Details = New List(Of TransactionDetail)


                    If String.IsNullOrEmpty(groupID) = False Then
                        Dim pDetail As New List(Of SqlParameter)
                        If T?.id > 0 Then
                            pDetail.Add(New SqlParameter("@transactionID", T.id))
                        Else
                            pDetail.Add(New SqlParameter("@transactionID", DBNull.Value))
                        End If
                        If tiID > 0 Then pDetail.Add(New SqlParameter("@intermediateID", tiID))
                        If trID > 0 Then pDetail.Add(New SqlParameter("@reserveID", trID))
                        If iID > 0 Then pDetail.Add(New SqlParameter("@investID", iID))
                        pDetail.Add(New SqlParameter("@txID", te.TxID))
                        If String.IsNullOrEmpty(te.RawTx) = False Then
                            pDetail.Add(New SqlParameter("@rawTx", te.RawTx))
                        ElseIf te.RawBtcTx IsNot Nothing Then
                            pDetail.Add(New SqlParameter("@rawTx", ""))
                        End If
                        pDetail.Add(New SqlParameter("@fromWallet", fromAddress))
                        pDetail.Add(New SqlParameter("@toWallet", toAddress))
                        pDetail.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                        pDetail.Add(New SqlParameter("@fromAmount", If(te.Amount > 0, te.Amount, amount)))
                        pDetail.Add(New SqlParameter("@gasLimit", CDec(te.GasLimit)))
                        pDetail.Add(New SqlParameter("@gasPrice", CDec(te.GasPrice)))
                        pDetail.Add(New SqlParameter("@nonce", CDec(te.Nonce)))
                        pDetail.Add(New SqlParameter("@isGas", If(isGas, 1, 0)))
                        pDetail.Add(New SqlParameter("@groupID", groupID))
                        pDetail.Add(New SqlParameter("@pkID", privateKeyID))
                        pDetail.Add(New SqlParameter("@skID", signerKeyID))
                        pDetail.Add(New SqlParameter("@network", coin.Network))
                        pDetail.Add(New SqlParameter("@allowDecrease", allowDecreaseAmount))
                        pDetail.Add(New SqlParameter("@signStatus", te.SignStatus))
                        Await ExecutionTimeLogger.Stop($"SendAsync.CP2.spSaveTransactionDetail2({T.id})", st).ConfigureAwait(False)
                        Dim dtDetails = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pDetail.ToArray).ConfigureAwait(False)
                        detID = GlobalStaffing.Common.ConvertInteger(dtDetails.Rows(0)("id"))
                        T.Details.Add(New TransactionDetail(dtDetails.Rows(0)))
                    Else
                        Throw New Exception("sendAsync without detail is not supported")

                        'T.Details.Add(New TransactionDetail With {.fromWallet = te.From,
                        '                                  .toWallet = te.To,
                        '                                  .fromAmount = If(te.Amount > 0, te.Amount, amount),
                        '                                  .gasLimit = te.GasLimit,
                        '                                  .gasPrice = te.GasPrice,
                        '                                  .nonce = te.Nonce,
                        '                                  .rawTx = te.RawTx,
                        '                                  .txID = te.TxID,
                        '                                  .Network = coin.Network,
                        '                                  .ThemeId = T.ThemeId})
                    End If
                End If

                If te.SignStatus <> eSignTransactionStatus.FullSigned AndAlso detID > 0 Then
                    Await ExecutionTimeLogger.Stop($"SendAsync.CP2.NeedToSign({T.id})", st).ConfigureAwait(False)
                    Try
                        If T.fromWallet IsNot Nothing AndAlso Not isGas Then
                            te.IsColdStorage = (T.fromWallet.App.ColdStorageID <> "")
                        End If

                        If te.IsColdStorage Then
                            te.GroupID = groupID
                            PopulateMPCSigningData(T, te)
                            te.TransactionId = T.id
                            Await ExecutionTimeLogger.Stop($"SendAsync.CP2.WisColdStorage({T.id})", st).ConfigureAwait(False)
                        End If
                        Await ExecutionTimeLogger.Stop($"SendAsync.CP2.CallSign({T.id})", st).ConfigureAwait(False)
                        te = Await GlobalStaffingCrypto.Crypto.SignTransaction(coin, privateKey, te).ConfigureAwait(False)
                        Await ExecutionTimeLogger.Stop($"SendAsync.CP2.SignSuccess({T.id})", st).ConfigureAwait(False)
                        Dim pDetail As New List(Of SqlParameter)
                        pDetail.Add(New SqlParameter("@id", detID))
                        If String.IsNullOrEmpty(te.RawTx) = False Then
                            pDetail.Add(New SqlParameter("@rawTx", te.RawTx))
                        ElseIf te.RawBtcTx IsNot Nothing Then
                            pDetail.Add(New SqlParameter("@rawTx", te.RawBtcTx.ToHex()))
                        End If
                        pDetail.Add(New SqlParameter("@signStatus", te.SignStatus))
                        pDetail.Add(New SqlParameter("@txID", te.TxID))
                        Await ExecutionTimeLogger.Stop($"SendAsync.CP2.spSaveTransactionDetail3({T.id})", st).ConfigureAwait(False)
                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pDetail.ToArray).ConfigureAwait(False)
                        Dim td = T.Details.FirstOrDefault(Function(x) x.id = detID)
                        If td IsNot Nothing Then
                            td.SignStatus = te.SignStatus
                            td.rawTx = If(te.RawTx, If(te.RawBtcTx?.ToHex(), td.rawTx))
                            td.txID = te.TxID
                        End If
                    Catch ex As NotSignedYetException
                        ExecutionTimeLogger.Stop($"SendAsync.CP2.NotSignedYetException({T.id})", st).ConfigureAwait(False).GetAwaiter().GetResult()
                        If ex.MpcSignatureData IsNot Nothing Then
                            mrs.RegisterTxSigningRequest(ex.MpcSignatureData)
                        End If
                        Throw
                    Catch ex As Exception
                        ExecutionTimeLogger.Stop($"SendAsync.CP2.Exception({T.id})", st).ConfigureAwait(False).GetAwaiter().GetResult()
                        Throw
                    End Try
                End If
                If te.SignStatus = eSignTransactionStatus.FullSigned Then
                    If Not dontSend Then
                        Await ExecutionTimeLogger.Stop($"SendAsync.CP2.SendTransaction({T.id})", st).ConfigureAwait(False)
                        te = Await GlobalStaffingCrypto.Crypto.SendTransaction(coin, privateKey, te, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)
                    End If
                Else
                    Throw New NotSignedYetException
                End If

            End If
        Finally
            Cache.Remove(lockKey)
        End Try

        If WaitComplete AndAlso Not dontSend Then
            Await ExecutionTimeLogger.Stop($"SendAsync.CP1.WaitComplete({T.id})", st).ConfigureAwait(False)
            Dim res As GlobalStaffing.eTransactionStatus
            Do
                res = Await PendingTransactionHandler.WaitReceipt(CN, te.TxID, T, tiID, trID, iID, fromAddress, privateKey, signerKey, toAddress, coin, amount, False, groupID).ConfigureAwait(False)
                If res = GlobalStaffing.eTransactionStatus.Cancelled Then
                    'TODO: load new details for the transactions and find the one executed if any
                    Dim dtDetails = Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spGetTransactionDetails", New SqlParameter() {New SqlParameter("@txID", te.TxID)}).ConfigureAwait(False)
                    Dim Details = dtDetails.Select().Select(Function(x) New TransactionDetail(x))
                    For Each D In Details
                        If Not String.IsNullOrEmpty(D.txID) Then
                            te.TxID = D.txID
                            res = (Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(te, privateKey, coin, 2, CryptoExtDataHelper.CreateExtData(T)).ConfigureAwait(False)).Status
                            If res <> GlobalStaffing.eTransactionStatus.Cancelled Then
                                Exit For
                            End If
                        End If
                    Next
                End If
                If res = GlobalStaffing.eTransactionStatus.Cancelled Then
                    Throw New Exception("Cancelled transaction on waiting in SendAsync txID:" & te.TxID)
                End If
            Loop While res = GlobalStaffing.eTransactionStatus.Processing
        End If

        Return te
    End Function

    Private Shared Function IsErrorAboutBalance(cancelingReason As String) As Boolean
        Return cancelingReason.IndexOf("balance", StringComparison.InvariantCultureIgnoreCase) >= 0 _
            OrElse cancelingReason.IndexOf("amount", StringComparison.InvariantCultureIgnoreCase) >= 0
    End Function

    Private Function IsDeferredCancel(t As Transaction) As Boolean
        Return t.createDate.AddHours(1) < Now
    End Function

    Private Async Function SaveErrorInTransaction(t As Transaction, errorText As String, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task
        Dim placeTag = $"{IO.Path.GetFileName(CallerFilename)}:{CallerLineNum} in {CallerName}"
        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(t, errorText, placeTag:=placeTag).ConfigureAwait(False)
    End Function

    Private Async Function CancelPendingTransaction(t As Transaction, p As DestinationProfile, wFrom As CustomerAccount, wTo As CustomerAccount, errorText As String, Optional forceCancel As Boolean = False) As Task(Of eTransactionStatus)
        If t.type = eTransactionType.VendorAutoPay OrElse (Not forceCancel AndAlso IsDeferredCancel(t)) Then
            Await SaveErrorInTransaction(t, errorText)
            Return t.confirmStatus
        Else
            Dim pl = ParametersList.Create("id", t.id) _
                .Add("customerID", CustomerID) _
                .Add("createBy", DBNull.Value) _
                .Add("lastError", errorText) _
                .Add("confirmStatus", eTransactionStatus.Cancelled) _
                .Add("confirmDate", Now)

            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(t, pl.ToArray).ConfigureAwait(False)
            t.confirmStatus = eTransactionStatus.Cancelled
            Await FakeRefund(t).ConfigureAwait(False)
            GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, t.fromAddress, t.fromCoinCode)
            Try
                GlobalStaffing.Notifications.SendPaymentStatusNotification(Customer.themeURL, CustomerID, t.type, p?.ID, wFrom?.appGroupID, wTo?.appGroupID, t.fromAmountFiat, eTransactionStatus.Cancelled)
            Catch ex As Exception
                Logger.Log("PendingTransactionHandler.runAsync ProcessStep1 customerID: " & CustomerID & " / tID: " & t.id, ex)
            End Try

            Return t.confirmStatus
        End If
    End Function

    Private Sub DebugTrace(T As Transaction)
        If T.type <> eTransactionType.Consolidation Then Return
        Dim s As New Diagnostics.StackTrace(True)
        Dim f = s.GetFrame(1)
        Logger.Info(f.GetMethod().ReflectedType.FullName + " line: " + f.GetFileLineNumber().ToString(), "DebugTrace - " + T.id.ToString)
    End Sub

    Protected Friend Async Function ProcessStep1(T As Transaction) As Task(Of Boolean)
        SubTask.Enter("ProcessStep1")
        'DebugTrace(T)
        Dim stStep1 = ExecutionTimeLogger.Start()
        Dim newConfirmStatus As eTransactionStatus = eTransactionStatus.Pending
        Dim cancelingReason As String = Nothing
        Dim themeURL As String = Customer.themeURL
        Dim tPath = Await GetTransactionPath(T, Customer).ConfigureAwait(False)
        Try
#Region "Search wallets and profile"
#Region "Search for walletsInProgress and profile"

            Dim pList As New List(Of SqlParameter)
            Dim st = ExecutionTimeLogger.Start()
            Dim Wfrom = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
            Dim Wto = FindWallet(T.toAddress, T.toCoinCode, T.Network)
            Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)

            If Wfrom IsNot Nothing Then T.fromWallet = Wfrom


            Dim fromCoin As CryptoCoin, toCoin As CryptoCoin
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.SearchWallets({T.id})", st).ConfigureAwait(False)
            'or maybe we should use FindFromWalletAsync for any consolidation wallet?
            'it's not OK to have InternalUse account here
#End Region
#Region "Search for wallet for Consolidation"

            If T.type = eTransactionType.Consolidation Then
                st = ExecutionTimeLogger.Start()
                Wfrom = Await FindFromWalletAsync(T).ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.Consolidation.SearchWallets({T.id})", st).ConfigureAwait(False)
                If Wfrom.customerID <> CustomerID Then
                    st = ExecutionTimeLogger.Start()
                    themeURL = (Await ServiceFactory.GetCustomerService().GetById(Wfrom.customerID).ConfigureAwait(False)).themeURL
                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.Consolidation.LoadCustomer({T.id})", st).ConfigureAwait(False)
                End If
            End If
#End Region
#Region "Search for wallet for forwarding transaction"
            If Wfrom Is Nothing AndAlso T.type = eTransactionType.ForwardIncoming Then
                st = ExecutionTimeLogger.Start()
                Wfrom = FindWalletFromInvoice(T)
                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.ForwardIncoming.SearchWallets({T.id})", st).ConfigureAwait(False)
            End If
#End Region
            If Wfrom Is Nothing Then
                Throw New Exception("Customer: " & CustomerID & ". From Wallet not found - " & T.fromAddress)
            End If
#End Region
#Region "Check allowances"
            If Await CheckAllowances(T, tPath, Wfrom, Wto, P).ConfigureAwait(False) = False Then Return False
#End Region
#Region "Check for balance error"
            st = ExecutionTimeLogger.Start()
            If Wfrom.appID > 0 AndAlso Not String.IsNullOrEmpty(Wfrom.bbAddress) AndAlso String.IsNullOrEmpty(T.txIDBB) AndAlso Await CheckBalanceIssues(Wfrom).ConfigureAwait(False) Then
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, $"Balance error").ConfigureAwait(False)
                Return False
            End If
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CheckBalanceIssues({T.id})", st).ConfigureAwait(False)
#End Region
#Region "Search for coins"
            st = ExecutionTimeLogger.Start()
            fromCoin = Await GetFromCoin(Wfrom).ConfigureAwait(False)

            If fromCoin.isbbEthBlockchain = False AndAlso GasMgr.IsGasPriceReady(fromCoin.Network) = False Then
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "Gas price not ready").ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.GasPriceNotReady({T.id})", st).ConfigureAwait(False)
                Return True
            End If
            Dim isSameReservePool = True
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.SearchCoins({T.id})", st).ConfigureAwait(False)
            st = ExecutionTimeLogger.Start()
            Dim wal = Await WalletPoolMgr.bbWallet(T.toAddress, T.toCoinCode).ConfigureAwait(False)
            toCoin = GetToCoin(T, wal)

            If wal IsNot Nothing Then
                Dim toCustomer = Await customerService.GetById(wal.CustomerID).ConfigureAwait(False)
                isSameReservePool = (ReservePoolMgr.IsWyreReserveNeeded(Wfrom.App) = ReservePoolMgr.IsWyreReserveNeeded(toCustomer) AndAlso Customer.ReserveID = toCustomer.ReserveID)
            End If
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.ifToAddressIsBB({T.id})", st).ConfigureAwait(False)
#End Region
            'for consolidation we use direct WYRE transaction, like ETH does. network will be WYRE
            'but for user transactions force TokensExchange
#Region "Calculate flags for execution path"
            Dim isSameCoinTransfer = (T.fromCoinCode = T.toCoinCode AndAlso T.fromNetwork = T.Network) OrElse (toCoin.CoinCode.ToLower = fromCoin.bbCoinCode.ToLower)
            Dim forceExchange = (Wfrom.Provider = eNetworkProvider.Wyre AndAlso Not T.type = eTransactionType.Consolidation _
                AndAlso (Not isSameCoinTransfer OrElse Not isSameReservePool OrElse wal Is Nothing))
#End Region
#Region "Check if transaction has reserve transactions and processed them to avoid restarting completed transactions"
            st = ExecutionTimeLogger.Start()
            Dim rtList = Await ReservePoolMgr.GetReserveTransactions(T.id).ConfigureAwait(False)
            If rtList.Where(Function(x) x.confirmStatus = eTransactionStatus.Complete OrElse x.confirmStatus = eTransactionStatus.Processing).Count = 0 AndAlso T.cancelBy > 0 And T.type <> eTransactionType.VendorAutoPay Then
                cancelingReason = "cancelled by user"
                newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason, True).ConfigureAwait(False)
                Return False
            End If
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.GetReserveTransactions({T.id})", st).ConfigureAwait(False)
#End Region
#Region "Check if credit coins sent to credit wallets and disable if not"
            If fromCoin.isCredit AndAlso (
                fromCoin.CoinCode.ToLower <> toCoin.CoinCode.ToLower OrElse
                Not Wto?.IsWalletSource OrElse
                Not Wto?.isCredit) Then
                cancelingReason = "Credit coin may be transferred to Credit Wallet only"
                newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason, True).ConfigureAwait(False)
                Return False
            End If
#End Region

            If P Is Nothing Then
                Throw New Exception("Profile wasn't found")
            End If
            Dim Anonymous As eAnonymousType = P.Anonymous
            If T.type = eTransactionType.ServiceReplenish Then
                Anonymous = eAnonymousType.None
            End If

            If newConfirmStatus <> eTransactionStatus.Cancelled Then
#Region "Calculate amount based on execution path"
                st = ExecutionTimeLogger.Start()
                'Calculate amount
                Dim amount As Decimal = Await CalcAmount(T, fromCoin, toCoin).ConfigureAwait(False)

                If amount < -100 OrElse amount = 0 Then
                    cancelingReason = "Zero amount transactions cannot be processed"
                    newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason).ConfigureAwait(False)
                    Return True
                End If
                If T.ScheduleID > 0 Then
                    Dim availableBalance As Decimal
                    availableBalance = CDec(Await GetBalanceAsync(Wfrom, fromCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, fromCoin.Decimals))
                    If amount > availableBalance Then
                        cancelingReason = "Not enough balance to complete the transaction"
                        newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason).ConfigureAwait(False)
                        Return False
                    End If
                End If
                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CalculateAmounts({T.id})", st).ConfigureAwait(False)
#End Region
#Region "Estimate fee for transaction"
                If newConfirmStatus <> eTransactionStatus.Cancelled AndAlso amount > -100 AndAlso (Wfrom.typeID = eAccountType.IncomeWallet OrElse Wfrom.typeID = eAccountType.StorageWallet) _
                        AndAlso String.IsNullOrEmpty(T.fromWalletBB) AndAlso fromCoin.IsNative Then
                    Dim speed As String
                    Select Case T.transactionSpeed
                        Case eTransferSpeed.Safe
                            speed = "safeLow"
                        Case eTransferSpeed.Normal
                            speed = "average"
                        Case eTransferSpeed.Fast
                            speed = "fast"
                        Case eTransferSpeed.Urgent, eTransferSpeed.Immediate
                            speed = "fastest"
                        Case Else
                            speed = Nothing
                    End Select
                    'st = ExecutionTimeLogger.Start()
                    'Dim networkFee As Decimal
                    'If fromCoin.isBtcBlockchain Then
                    '    networkFee = Await Bitcoin.EstimateFeeAsync(Wfrom.PrivateKey, Nothing, amount * CDec(Math.Pow(10, fromCoin.Decimals)), speed).ConfigureAwait(False) 'got random address from explorer just for calculation
                    '    networkFee = Await CoinRates.GetAmountFromCoinAsync("btc", FiatCode, networkFee / CDec(Math.Pow(10, fromCoin.Decimals))).ConfigureAwait(False)
                    'Else
                    '    networkFee = GasMgr.NetworkFeeV2(fromCoin, T.transactionSpeed)
                    'End If
                    'Dim awail = Await CoinRates.GetAmountFromCoinAsync(fromCoin.CoinCode, FiatCode, CDec(Await GetBalanceAsync(Wfrom, fromCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, fromCoin.Decimals))).ConfigureAwait(False)
                    ''If T.fromAmountFixed = False AndAlso (T.fromAmountFiat + networkFee * 1.5) > awail Then
                    ''    cancelingReason = $"Not enough balance to complete the transaction with network fee: {networkFee}, available: {awail}"
                    ''    Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason)
                    ''    Return False
                    ''End If
                    'Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.EstimateFees({T.id})", st).ConfigureAwait(False)
                End If
#End Region
                If newConfirmStatus <> eTransactionStatus.Cancelled Then
#Region "Check fee account and initiate replenishment if needed"
                    Dim feeFailed As Boolean = False

                    If fromCoin.isEthBlockchain AndAlso T.transactionSpeed <> eTransferSpeed.Urgent AndAlso T.transactionSpeed <> eTransferSpeed.Immediate _
                    AndAlso String.IsNullOrEmpty(T.fromWalletBB) Then
                        st = ExecutionTimeLogger.Start()
                        Dim gasprice = GasMgr.NetworkFeeV2(fromCoin, eTransferSpeed.Fast)
                        If gasprice > ConfigurationManager.AppSettings.Item("EthGasMaxCost") Then
                            pList.Add(New SqlParameter("@lastError", $"Gas Price ({gasprice}) is above allowed threshold of {ConfigurationManager.AppSettings.Item("EthGasMaxCost")}. Waiting for gas price to go down. Expedite transaction to pay current gas fee"))
                            feeFailed = True
                        End If
                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.EstimateFees2({T.id})", st).ConfigureAwait(False)
                    End If
                    If Not feeFailed AndAlso T.feeStatus = eTransactionStatus.Unknown AndAlso Customer.RunBatch = False AndAlso T.type <> eTransactionType.ServiceReplenish AndAlso fromCoin.isCredit = False Then
                        st = ExecutionTimeLogger.Start()
                        Dim Theme = SessionBasket.CurrentTheme(themeURL)
                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CurrentTheme({T.id})", st).ConfigureAwait(False)
                        Dim cID = Theme.masterCustomerID
                        Dim skipChecking = False
                        If T.type = eTransactionType.AccountClosing Then
                            Dim s As New CustomerClosingService()
                            Dim closing = Await s.FindClosingsByCustomer(T.CustomerID).ConfigureAwait(False)
                            If closing IsNot Nothing AndAlso closing.FirstOrDefault IsNot Nothing AndAlso closing.FirstOrDefault.CreatedByUserId = 0 Then
                                skipChecking = True
                            End If
                        End If
                        'if transaction was started before then we will skip checking fee funds and funding fee account
                        If Not String.IsNullOrEmpty(T.txIDBB) OrElse Not String.IsNullOrEmpty(T.txID) OrElse T.exchangeTicketID > 0 Then
                            skipChecking = True
                        End If
                        If T.CustomerID <> cID AndAlso skipChecking = False Then 'skip check if sending from master account. example: replenishing fees
                            Dim amountFiat As Decimal = 0 '  amount is already part of waitingTransactions sum '' If(T.fromAddress = IncomingAddress, T.fromAmountFiat, 0)
                            st = ExecutionTimeLogger.Start()
                            Dim cf = SessionBasket.CheckFeeFunds(Customer, T.estimateFee, amountFiat, 0, 0)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CheckFeeFunds({T.id})", st).ConfigureAwait(False)
                            Select Case cf("result")
                                Case "fail"
                                    If Wto IsNot Nothing AndAlso Wfrom IsNot Nothing AndAlso
                                    Wto.typeID = eAccountType.IncomeWallet AndAlso
                                    (Wfrom.typeID = eAccountType.StorageWallet OrElse Wfrom.typeID = eAccountType.InterestWalet OrElse Wfrom.typeID = eAccountType.Exchange) Then

                                        'let it go negaive if funding primary account
                                    ElseIf T.type = eTransactionType.ServiceReplenish Then
                                        'let it go negative if manually replenishing fee account
                                    ElseIf T.type = eTransactionType.Consolidation Then
                                        'don't care if we send 100% (for consolidation)
                                    ElseIf T.type = eTransactionType.VendorAutoPay OrElse T.type = eTransactionType.AccountClosing Then
                                        'let it go negative if we cannot cancel auto transactions
                                    Else
                                        pList.Add(New SqlParameter("@lastError", "Not enough money to cover the fee amount"))
                                        feeFailed = True
                                    End If
                                Case "confirm", "success"
                                    If CDec(cf("needed")) > 0 Then
                                        Dim needToCancel As Boolean = False
                                        st = ExecutionTimeLogger.Start()
                                        Try
                                            Await SendFee(T, CDec(cf("needed"))).ConfigureAwait(False)
                                        Catch ex As Exception
                                            If ex.Message = "Not enough balance to replenish gas account" Then
                                                needToCancel = True
                                            End If
                                        End Try
                                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.SendFee({T.id})", st).ConfigureAwait(False)
                                        If needToCancel Then
                                            newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, "Not enough balance to replenish gas account").ConfigureAwait(False)
                                            Return False
                                        End If
                                        Throw New Exception("Sending Fees")
                                    End If
                            End Select
                        End If
                    End If
#End Region
                    If Not feeFailed Then

                        Dim gasSpeed As String = T.transactionSpeed.ToString.ToLower
                        Dim gasAmount As BigInteger = Nothing
                        Dim originalFromAmount As Decimal = T.fromAmount
#Region "Real amount calculation in case of percent amount"
                        If amount < 0 AndAlso (Wfrom.typeID = eAccountType.IncomeWallet OrElse Wfrom.typeID = eAccountType.StorageWallet OrElse Wfrom.typeID = eAccountType.InterestWalet) Then
                            Dim balance As Decimal
                            st = ExecutionTimeLogger.Start()
                            If Wfrom.typeID <> eAccountType.InterestWalet Then 'means Income or Storage we should get balance, but Interest we use balance from DB
                                balance = fromCoin.AmountToDecimal(Await GetBalanceAsync(Wfrom, fromCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, fromCoin.Decimals))
                            Else
                                Dim dtBalance = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetInvestBalances", New SqlParameter() {New SqlParameter("customerID", CustomerID)}).ConfigureAwait(False)
                                Dim rows = dtBalance.Select("accountID=" & Wfrom.appID)
                                If rows.Length > 0 Then
                                    balance = GlobalStaffing.Common.ConvertDecimal(rows("balance"))
                                Else
                                    balance = 0
                                End If
                            End If
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.GetBalanceForDust({T.id})", st).ConfigureAwait(False)
                            If balance > 0 Then
                                Dim origBalance = balance
                                Dim estimatedGas = 0D
                                If amount = -100 AndAlso fromCoin.IsNative Then
                                    Dim maxGasSpeed As String = "fastest"
                                    'TODO: include case when fromcoin is bbbtc or bbeth
                                    Dim pk = Wfrom.PrivateKey
                                    Dim rcoin As CryptoCoin = fromCoin
                                    If fromCoin.isbbEthBlockchain Then
                                        st = ExecutionTimeLogger.Start()
                                        Try
                                            Dim bp As New BBTransactionProcessor(Customer, T, reserveID, "", FiatCode, balance, False)
                                            Dim RT = Await bp.GetOrCreateRT().ConfigureAwait(False)
                                            If RT.reserveWalletID > 0 Then
                                                Dim rw = Await ReservePoolMgr.GetReserveWalletAsync(RT.reserveWalletID).ConfigureAwait(False)
                                                pk = rw.PrivateKey
                                            End If
                                            rcoin = bp.rCoin
                                        Catch ex As ReserveNotReadyException
                                            Return False
                                        End Try
                                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.GetReserveWalletPK({T.id})", st).ConfigureAwait(False)
                                    End If
                                    st = ExecutionTimeLogger.Start()
                                    Dim gas = CDec(Await GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(pk, Nothing, rcoin, balance * CDec(Math.Pow(10, rcoin.Decimals)), maxGasSpeed, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False))
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.EstimateFee3({T.id})", st).ConfigureAwait(False)
                                    Dim netFromCoin = Coins.FindCoin(Wfrom.CoinCode, Wfrom.network)
                                    Dim feeRates = GlobalStaffingCrypto.Crypto.GetRecommendedFeeRates(netFromCoin, CryptoExtDataHelper.CreateExtData(Customer))
                                    Dim speed = If(T.transactionSpeed < eTransferSpeed.Urgent, "fast", "fastest")
                                    Dim gasPrice = feeRates(If(feeRates.ContainsKey("fast"), speed, speed + netFromCoin.Network))
                                    gasSpeed = $"Special{T.id}"
                                    feeRates(gasSpeed) = gasPrice
                                    'estimatedGas = 2 * gas / CDec(Math.Pow(10, fromCoin.Decimals))
                                    estimatedGas = gas / CDec(Math.Pow(10, fromCoin.Decimals))
                                    balance -= estimatedGas
                                    gasAmount = gas
                                End If
                                amount = balance * amount / -100D
                                T.fromAmount = amount
                                T.fromAmountFiat = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False), 2)
                                pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                                If (amount < 0 OrElse T.fromAmountFiat < 2) AndAlso T.type <> eTransactionType.VendorAutoPay Then
                                    If originalFromAmount = -100 AndAlso T.createBy = 0 Then
                                        Logger.Info("Step1.spDeleteTransaction", $"id: {T.id}, balance:{origBalance}, estimatedGas:{estimatedGas}, amount: {amount}, T.fromAmountFiat:{T.fromAmountFiat}")
                                        st = ExecutionTimeLogger.Start()
                                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spDeleteTransaction", {New SqlParameter("@id", T.id)}).ConfigureAwait(False)
                                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.spDeleteTransaction({T.id})", st).ConfigureAwait(False)
                                        CommonPendingTransactionHandler.NeedRefresh(T.id) = True
                                        Return True
                                    End If
                                    If amount < 0 Then
                                        cancelingReason = "Not enough balance to cover gas for transaction"
                                    Else
                                        cancelingReason = "To few amount for automatic dust"
                                    End If
                                    newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason).ConfigureAwait(False)
                                    Return False
                                End If
                            Else
                                pList.Add(New SqlParameter("@id", T.id))
                                pList.Add(New SqlParameter("@customerID", CustomerID))
                                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                                pList.Add(New SqlParameter("@confirmDate", Now))
                                pList.Add(New SqlParameter("@fromAmount", 0))
                                pList.Add(New SqlParameter("@fromAmountFiat", 0))
                                pList.Add(New SqlParameter("@toAmount", 0))
                                pList.Add(New SqlParameter("@toAmountFiat", 0))

                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
                                T.confirmStatus = eTransactionStatus.Complete
                                Return True
                                'newConfirmStatus = eTransactionStatus.Cancelled
                            End If
                        End If
#End Region

                        If T.transactionSpeed = eTransferSpeed.Immediate Then
                            Dim netFromCoin = Coins.FindCoin(Wfrom.CoinCode, Wfrom.network)
                            Dim feeRates = GlobalStaffingCrypto.Crypto.GetRecommendedFeeRates(netFromCoin, CryptoExtDataHelper.CreateExtData(Customer))
                            gasSpeed = $"Special{T.id}"
                            feeRates(gasSpeed) = feeRates(If({"btc", "bbbtc"}.Contains(fromCoin.CoinCode.ToLower), "fastestBTC", "fastest"))
                        End If
#Region "Special processing for invest transactions"
                        If Wfrom?.typeID = eAccountType.InterestWalet AndAlso (Wto Is Nothing OrElse (Wto.typeID <> eAccountType.IncomeWallet AndAlso Wto.typeID <> eAccountType.StorageWallet)) Then
                            cancelingReason = "Transfer Destination must be Checking or Saving Wallet."
                            newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason, True).ConfigureAwait(False)
                            Return False
                        End If
                        If T.type = eTransactionType.Transfer AndAlso newConfirmStatus <> eTransactionStatus.Cancelled AndAlso (Wfrom.typeID = GlobalStaffing.eAccountType.InterestWalet OrElse Wto?.typeID = GlobalStaffing.eAccountType.InterestWalet) Then
                            If Wfrom.typeID = GlobalStaffing.eAccountType.InterestWalet Then
                                If Wto.typeID <> GlobalStaffing.eAccountType.IncomeWallet AndAlso Wto.typeID <> GlobalStaffing.eAccountType.StorageWallet Then
                                    cancelingReason = "Transfer Destination must be Checking or Saving Wallet."
                                    newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason, True).ConfigureAwait(False)
                                    Return False
                                Else
                                    If Wfrom.App.InvestTypeID = eInvestAccountType.Unknown Then
                                        cancelingReason = "Interest account not found."
                                        newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason, True).ConfigureAwait(False)
                                        Return False
                                    Else
                                        Dim pl As New List(Of SqlParameter)
                                        pl.Add(New SqlParameter("@customerID", CustomerID))
                                        pl.Add(New SqlParameter("@type", eInvestTransactionType.Withdrawal)) ' from interestWallet to IncomeWallet
                                        pl.Add(New SqlParameter("@parentTransactionID", T.id))
                                        Dim iaDT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetInvestTransaction", pl.ToArray).ConfigureAwait(False)
                                        If iaDT.Rows.Count > 0 Then
                                            newConfirmStatus = eTransactionStatus.Processing
                                        Else
                                            Await InsertInvestTransaction(T, Wfrom, eInvestTransactionType.Withdrawal).ConfigureAwait(False) ' withdrawal
                                            newConfirmStatus = eTransactionStatus.Processing
                                        End If
                                    End If
                                End If
                            ElseIf Wto.typeID = GlobalStaffing.eAccountType.InterestWalet Then
                                If Wfrom.typeID <> GlobalStaffing.eAccountType.IncomeWallet AndAlso Wfrom.typeID <> GlobalStaffing.eAccountType.StorageWallet Then
                                    cancelingReason = "Transfer Source must be Checking or Saving Wallet." ' not sure about skiping and reason TEXT
                                    newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason, True).ConfigureAwait(False)
                                    Return False
                                Else
                                    If Wto.App.InvestTypeID = eInvestAccountType.Unknown Then
                                        cancelingReason = "Interest account not found." ' not sure about skiping and reason TEXT
                                        newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason, True).ConfigureAwait(False)
                                        Return False
                                    Else
                                        Dim pl As New List(Of SqlParameter)
                                        pl.Add(New SqlParameter("@customerID", CustomerID))
                                        pl.Add(New SqlParameter("@type", eInvestTransactionType.Deposit)) ' to interestWallet from IncomeWallet
                                        pl.Add(New SqlParameter("@parentTransactionID", T.id))
                                        Dim iaDT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetInvestTransaction", pl.ToArray).ConfigureAwait(False)
                                        If iaDT.Rows.Count > 0 Then
                                            newConfirmStatus = eTransactionStatus.Processing
                                        Else
                                            Await InsertInvestTransaction(T, Wto, eInvestTransactionType.Deposit).ConfigureAwait(False) ' withdrawal
                                            newConfirmStatus = eTransactionStatus.Processing
                                        End If
                                    End If
                                End If
                            End If
                            pList.Add(New SqlParameter("@id", T.id))
                            pList.Add(New SqlParameter("@customerID", CustomerID))
                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                            If pList.FirstOrDefault(Function(x) x.ParameterName = "@fromAmount") Is Nothing Then pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                            pList.RemoveAll(Function(x) x.ParameterName = "@fromAmountFiat")
                            pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))

                            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)

                            If newConfirmStatus = eTransactionStatus.Cancelled OrElse newConfirmStatus = eTransactionStatus.Complete Then
                                Try
                                    If newConfirmStatus = eTransactionStatus.Cancelled Then Await FakeRefund(T).ConfigureAwait(False)
                                    If SkipNotification(T) = False Then
                                        GlobalStaffing.Notifications.SendPaymentStatusNotification(Customer.themeURL, CustomerID, T.type, P?.ID, Wfrom?.appGroupID, Wto?.appGroupID, T.fromAmountFiat, newConfirmStatus)
                                    End If
                                Catch ex As Exception
                                    Logger.Log("PendingTransactionHandler.runAsync ProcessStep1 customerID: " & CustomerID & " / tID: " & T.id, ex)
                                End Try
                            End If
                            Return True

                        End If
#End Region
#Region "Step1 processing"
                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CheckPoint1({T.id})", stStep1).ConfigureAwait(False)
                        'send from reserves without conversion (to outside or to a different pool)
                        If tPath.Path = eTransactionPath.BBSameBaseCoin OrElse tPath.Path = eTransactionPath.BBBurn Then
#Region "Send from BB wallet using reserve to non-BB wallet"
                            st = ExecutionTimeLogger.Start()
                            Dim bal = CDec(Await GetBalanceAsync(Wfrom, fromCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, fromCoin.Decimals))
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP1.GetBalance({T.id})", st).ConfigureAwait(False)
                            If bal < amount Then
                                cancelingReason = "Not enough balance to complete transaction. Required: " & amount
                                newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason).ConfigureAwait(False)
                                Return False
                            End If
                            st = ExecutionTimeLogger.Start()
                            Dim bp As New BBTransactionProcessor(Customer, T, reserveID, T.toAddress, FiatCode, amount)
                            Dim status = Await bp.Process(originalFromAmount = -100).ConfigureAwait(False)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP1.BBProcess({T.id})", st).ConfigureAwait(False)
                            If originalFromAmount < 0 OrElse T.toAmount <> amount OrElse T.fromAmount <> amount Then
                                If pList.FirstOrDefault(Function(x) x.ParameterName = "@fromAmount") Is Nothing Then pList.Add(New SqlParameter("@fromAmount", amount))
                                If pList.FirstOrDefault(Function(x) x.ParameterName = "@toAmount") Is Nothing Then pList.Add(New SqlParameter("@toAmount", amount)) ' same coin. set toAmount to be sure it's equal to transaction amount
                            End If
                            newConfirmStatus = eTransactionStatus.bbBurn
                            If status = eTransactionStatus.Complete Then
                            ElseIf status = eTransactionStatus.Cancelled Then
                                cancelingReason = If(String.IsNullOrWhiteSpace(bp.LastError), "Unexpected error", bp.LastError) ' clarify error text
                                newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason).ConfigureAwait(False)
                                ' do we have to process cancel refund and also we can force cancelation
                                'newConfirmStatus = eTransactionStatus.Cancelled ' not clear what is going on at all
                                If T.confirmStatus = eTransactionStatus.Cancelled Then
                                    Await bp.CancelRefund().ConfigureAwait(False)
                                End If
                                Return False
                            End If
#End Region
                            'simple SendAsync
                        ElseIf tPath.Path = eTransactionPath.SameCoin Then
#Region "Send simple transaction (means no exchanges or intermediate, just simple transfer from one wallet to another in the same network)"
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CheckPoint2({T.id})", stStep1).ConfigureAwait(False)
                            If SessionBasket.TransactionCancelPending(T.id) Then
                                cancelingReason = "cancelled by user"
                                newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason, True).ConfigureAwait(False)
                                Return False
                            Else
                                T.fromAmount = amount
                                T.toAmount = amount
                                amount = Math.Ceiling(amount * CDec(Math.Pow(10, fromCoin.Decimals)))
                                Dim te As TransferEvent
                                If fromCoin.isbbEthBlockchain AndAlso fromCoin.isCredit = False Then
                                    st = ExecutionTimeLogger.Start()
                                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, HandlerBase.GetReplenishmentConfig(eReplenishmentType.Regular, C:=Nothing), T.fromWalletBB, FiatCode, 0, fromCoin, T.toAddress, True).ConfigureAwait(False)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP2.GasReplenishment({T.id})", st).ConfigureAwait(False)
                                    st = ExecutionTimeLogger.Start()
                                    te = Await SendAsync(CN, T, 0, 0, 0, T.fromWalletBB, Wfrom.PrivateKeyBB, Nothing, Wfrom.bbPrivateKeyID, Nothing, T.toWalletBB, fromCoin, amount, gasSpeed, T.lostTxID, False, False, Nothing, gasAmount, originalFromAmount = -100).ConfigureAwait(False)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP2.SendBB({T.id})", st).ConfigureAwait(False)
                                Else
                                    Dim reserve As Decimal = 0
                                    Dim sendAmount = amount
                                    If T.fromAmountFixed AndAlso fromCoin.IsNative AndAlso originalFromAmount > -100 Then
                                        st = ExecutionTimeLogger.Start()
                                        Dim gas = CDec(Await GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(Wfrom.PrivateKey, T.toAddress, fromCoin, amount, gasSpeed, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False))
                                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP2.EstimateFee({T.id})", st).ConfigureAwait(False)
                                        sendAmount -= Math.Round(gas * 1.2D)
                                    End If
                                    If fromCoin.IsNative = False Then
                                        st = ExecutionTimeLogger.Start()
                                        Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, If(T.type <> eTransactionType.Consolidation, GetReplenishmentConfig(eReplenishmentType.Regular, Wfrom), HandlerBase.GetReplenishmentConfig(eReplenishmentType.Reserve, C:=Nothing)), T.fromAddress, FiatCode, reserve, fromCoin, T.toAddress, True).ConfigureAwait(False)
                                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP2.GasReplenishment2({T.id})", st).ConfigureAwait(False)
                                    End If
                                    st = ExecutionTimeLogger.Start()
                                    te = Await SendAsync(CN, T, 0, 0, 0, T.fromAddress, Wfrom.PrivateKey, Wfrom.SignerKey, Wfrom.PrivateKeyID, Wfrom.SignerKeyID, T.toAddress, fromCoin, sendAmount, gasSpeed, T.lostTxID, False, False, Nothing, gasAmount, fromCoin.IsNative AndAlso (originalFromAmount = -100 OrElse T.fromAmountFixed OrElse Not T.toAmountFixed)).ConfigureAwait(False)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP2.SendAsync({T.id})", st).ConfigureAwait(False)
                                End If

                                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                                    If Not String.IsNullOrEmpty(te?.TxID) Then
                                        Await SavePossibleTxID(T, te.TxID).ConfigureAwait(False)
                                    End If
                                    Dim bal = CDec(Await GetBalanceAsync(Wfrom, fromCoin).ConfigureAwait(False))
                                    If bal < amount OrElse (te?.LastError IsNot Nothing AndAlso te.LastError.ToString().IndexOf("Not enough funds") >= 0) Then
                                        cancelingReason = "Not enough balance to complete transaction. Required: " & amount / CDec(Math.Pow(10, fromCoin.Decimals))
                                        newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason).ConfigureAwait(False)
                                        Return False
                                    End If
                                    If te?.LastError IsNot Nothing AndAlso te.LastError.Message.IndexOf("toAddress") >= 0 Then
                                        cancelingReason = te.LastError.Message
                                        Dim deferCancel = IsErrorAboutBalance(cancelingReason)
                                        newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason, Not deferCancel).ConfigureAwait(False)
                                        Return False
                                    End If
                                    Throw New Exception("Error on process transaction wallet/wallet in SendAsync", te?.LastError)
                                End If
                                If fromCoin.isbbEthBlockchain Then
                                    T.txIDBB = te.TxID
                                    pList.Add(New SqlParameter("@txIDBB", T.txIDBB))
                                    pList.Add(New SqlParameter("@txID", T.txIDBB))
                                    pList.Add(New SqlParameter("@confirmStatusBB", eTransactionStatus.Processing))
                                Else
                                    T.txID = te.TxID
                                    pList.Add(New SqlParameter("@txID", T.txID))
                                End If
                                If te.Amount > 0 Then
                                    amount = te.Amount
                                    T.fromAmount = te.Amount / CDec(Math.Pow(10, fromCoin.Decimals))
                                    T.toAmount = T.fromAmount
                                Else
                                    If T.toAmountFixed OrElse T.type > eTransactionType.ExchangeFee Then
                                        T.fromAmount = amount / CDec(Math.Pow(10, fromCoin.Decimals))
                                    End If
                                    If Not T.toAmountFixed Then
                                        T.toAmount = T.fromAmount
                                    End If
                                End If
                                T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.toAmount).ConfigureAwait(False)
                                If pList.FirstOrDefault(Function(x) x.ParameterName = "@fromAmount") Is Nothing Then pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                                pList.RemoveAll(Function(x) x.ParameterName = "@fromAmountFiat")
                                pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                                pList.Add(New SqlParameter("@toAmount", T.toAmount))
                                pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                                pList.Add(New SqlParameter("@sendTxDate", Now))
                                st = ExecutionTimeLogger.Start()
                                Await AccountingStep1(T, fromCoin, Wfrom).ConfigureAwait(False)
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP2.AccountingStep1({T.id})", st).ConfigureAwait(False)
                                newConfirmStatus = eTransactionStatus.Processing
                            End If
#End Region
                            'Send coins to destination wallet
                        ElseIf (tPath.Path = eTransactionPath.ExchangedOnService OrElse tPath.Path = eTransactionPath.BBExchangedOnReserve) AndAlso Not T.RestartMpcThroughIntermediate Then
#Region "Send with exchange (through Binance, immediate non-BB DeFi or using 'free' reserves)"
                            'OrElse Wfrom.typeID <> eAccountType.IncomeWallet)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CheckPoint3({T.id})", stStep1).ConfigureAwait(False)
                            Dim sourceCoin = Coins.FindCoin(T.fromCoinCode, T.fromNetwork)
                            Dim rCoin = Coins.FindCoin(T.toCoinCode, T.Network)
                            T.toAmount = If(T.toAmountFixed, T.toAmount, Await GlobalStaffing.CoinRates.ConvertAmountAsync(T.fromCoinCode, T.toCoinCode, T.fromAmount).ConfigureAwait(False))
                            T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, T.toAmount).ConfigureAwait(False)
                            st = ExecutionTimeLogger.Start()
                            'Dim customer = Await customerService.GetById(Wfrom.customerID)
                            'Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP3.LoadCustomer({T.id})", st).ConfigureAwait(False)
                            Dim enough = eReserveAvailability.NotAvailable
                            If Me.Customer.allowLevel2 AndAlso rCoin IsNot Nothing Then
                                st = ExecutionTimeLogger.Start()
                                enough = Await ReservePoolMgr.ReserveAvailable(reserveID, rCoin, T.toAmount, sourceCoin, Me.Customer).ConfigureAwait(False)
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP3.ReserveAvailable({T.id})", st).ConfigureAwait(False)
                            End If

                            If Not String.IsNullOrEmpty(T.fromWalletBB) AndAlso Not String.IsNullOrEmpty(T.toAddress) AndAlso
                                P.Type = eDestinationProfileType.Wallet AndAlso Anonymous <> eAnonymousType.Monero AndAlso
                                (enough = eReserveAvailability.AvailableInSingleWallet OrElse enough = eReserveAvailability.AvailableWithConsolidation AndAlso T.transactionSpeed < eTransferSpeed.Urgent) AndAlso
                                Wfrom.Provider = eNetworkProvider.Blockchain Then
#Region "Send with exchange using 'free' reserves"
                                st = ExecutionTimeLogger.Start()
                                Try
                                    Dim bp As New BBTransactionProcessor(Customer, T, reserveID, T.toAddress, FiatCode)
                                    Dim status = Await bp.Process(originalFromAmount = -100).ConfigureAwait(False)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP3.BBProcess({T.id})", st).ConfigureAwait(False)
                                    pList.RemoveAll(Function(x) x.ParameterName = "@fromAmount")
                                    pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                                    pList.RemoveAll(Function(x) x.ParameterName = "@fromAmountFiat")
                                    pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                                    pList.Add(New SqlParameter("@toAmount", T.toAmount))
                                    pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                                    If status = eTransactionStatus.Cancelled Then
                                        cancelingReason = If(String.IsNullOrWhiteSpace(bp.LastError), "Unexpected error", bp.LastError)
                                        'cancelingReason = "Process returned cancel status" ' the same logic as above and call bb.cancelrefund
                                        newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason).ConfigureAwait(False)
                                        If T.confirmStatus = eTransactionStatus.Cancelled Then
                                            Await bp.CancelRefund().ConfigureAwait(False)
                                        End If
                                        Return False
                                    Else
                                        newConfirmStatus = eTransactionStatus.bbBurn
                                    End If
                                Catch ex As WalletLockedException
                                    ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP3.BBProcess.WalletLocked({T.id})", st).ConfigureAwait(False).GetAwaiter().GetResult()
                                    Return False
                                Catch ex As ReserveNotReadyException
                                    Return False
                                Catch ex As NotSignedYetException
                                    Return False
                                Catch ex As Exception
                                    If ex.Message.IndexOf("Not enough available funds") >= 0 OrElse ex.Message.IndexOf("Insufficient balance") >= 0 Then
                                        pList.Add(New SqlParameter("@id", T.id))
                                        pList.Add(New SqlParameter("@customerID", CustomerID))
                                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                        pList.Add(New SqlParameter("@lastError", ex.Message))
                                        Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False).GetAwaiter().GetResult()
                                        Return False
                                    Else
                                        Throw New Exception("BBProcessor error", ex)
                                    End If
                                End Try
#End Region
                            Else
#Region "Send with exchange using DeFi or Binance (more specific defined on step6)"
                                If T.exchangeProviderType = eExchangeProviderType.Defi Then
                                    st = ExecutionTimeLogger.Start()
                                    'here is: T.transactionSpeed = eTransferSpeed.Immediate, take fee from gas account
                                    Dim feeAmount As Decimal = T.fromAmountFiat * T.SystemFee / 100D
                                    Await InsertTransactionFeeAsync(T.id, 0, -feeAmount, -feeAmount, eTransactrionFeeType.Transaction, "", 0)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP3.InsertTransactionFeeAsync({T.id})", st).ConfigureAwait(False)
                                End If
                                If originalFromAmount <> -100 AndAlso fromCoin.CoinCode.ToLower <> "eth" AndAlso Not fromCoin.isBtcBlockchain Then 'step6 will recalculate again
                                    If gasAmount > 0 Then
                                        Dim detail As TransactionDetail = T?.Details.LastOrDefault(Function(x)
                                                                                                       Return String.Compare(x.fromWallet, T.fromAddress, True) = 0 AndAlso
                                                                      String.Compare(x.toWallet, T.toAddress, True) = 0 AndAlso
                                                                      x.intermediateID = 0 AndAlso
                                                                      x.reserveID = 0 AndAlso
                                                                      x.investID = 0 AndAlso
                                                                      (x.isGas = False OrElse x.fromAmount = amount)
                                                                                                   End Function)

                                        Dim pDetail As New List(Of SqlParameter)
                                        If detail IsNot Nothing Then
                                            pDetail.Add(New SqlParameter("@id", detail.id))
                                        End If
                                        pDetail.Add(New SqlParameter("@transactionID", T.id))
                                        pDetail.Add(New SqlParameter("@rawTx", ""))
                                        pDetail.Add(New SqlParameter("@fromWallet", T.fromAddress))
                                        pDetail.Add(New SqlParameter("@toWallet", T.toAddress)) ' TODO посмотреть чтобы toWallet был записан для binance на 6 шаге
                                        pDetail.Add(New SqlParameter("@fromCoinCode", T.fromCoinCode))
                                        pDetail.Add(New SqlParameter("@fromAmount", amount * CDec(Math.Pow(10, fromCoin.Decimals))))
                                        pDetail.Add(New SqlParameter("@gasLimit", CDec(gasAmount)))
                                        pDetail.Add(New SqlParameter("@gasPrice", CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice(gasSpeed))))
                                        pDetail.Add(New SqlParameter("@nonce", 0))
                                        pDetail.Add(New SqlParameter("@isGas", 0))
                                        pDetail.Add(New SqlParameter("@pkID", PrivateKeyID))
                                        pDetail.Add(New SqlParameter("@skID", SignerKeyID))
                                        pDetail.Add(New SqlParameter("@groupID", "fundbinance"))
                                        pDetail.Add(New SqlParameter("@network", fromCoin.Network))
                                        pDetail.Add(New SqlParameter("@allowDecrease", 0))
                                        st = ExecutionTimeLogger.Start()
                                        Dim dtDetails = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pDetail.ToArray).ConfigureAwait(False)
                                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP3.spSaveTransactionDetail({T.id})", st).ConfigureAwait(False)
                                    End If
                                End If

                                newConfirmStatus = eTransactionStatus.Step6
                                If originalFromAmount <> -100 AndAlso Not fromCoin.IsNative Then 'step6 will recalculate again
                                    If pList.FirstOrDefault(Function(x) x.ParameterName = "@fromAmount") Is Nothing Then pList.Add(New SqlParameter("@fromAmount", amount))
                                    pList.RemoveAll(Function(x) x.ParameterName = "@fromAmountFiat")
                                    pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                                End If
                                If originalFromAmount < 0 Then T.fromAmount = originalFromAmount
                                pList.Add(New SqlParameter("@toAmount", T.toAmount))
                                pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                            End If
#End Region
#End Region
                        ElseIf tPath.Path = eTransactionPath.Intermediate Then 'If T.inv IsNot Nothing OrElse T.type = eTransactionType.Transfer Then
#Region "Send using intermediate routes including any DeFi (except immediate non-BB DeFi) or Spritz"

                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CheckPoint4({T.id})", stStep1).ConfigureAwait(False)
                            Dim iCoin As CryptoCoin = fromCoin
                            If fromCoin.isbbEthBlockchain Then
                                iCoin = CoinList.FirstOrDefault(Function(x) x.isbbEthBlockchain = False AndAlso x.bbCoinCode.ToLower = fromCoin.CoinCode.ToLower)
                            End If
                            'Prepare intermediate wallet
                            Dim info As IntermediateInfo = Await FindIntermediateProfile(T).ConfigureAwait(False)
                            If info.it Is Nothing Then
                                If T.exchangeProviderType = eExchangeProviderType.Defi OrElse
                                    P.Type = eDestinationProfileType.SpritzBill OrElse P.Type = eDestinationProfileType.SpritzBank OrElse P.Type = eDestinationProfileType.SpritzCard Then
                                    st = ExecutionTimeLogger.Start()
                                    Dim feeAmount = Await ApplySystemFee(T, fromCoin, toCoin, False).ConfigureAwait(False)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.ApplySystemFee({T.id})", st).ConfigureAwait(False)
                                    st = ExecutionTimeLogger.Start()
                                    info = Await PrepareDeFi(T, iCoin, amount - feeAmount, Wfrom).ConfigureAwait(False)
                                    'T.IntermediateInfo = info
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.PrepareDeFi({T.id})", st).ConfigureAwait(False)
                                    If info Is Nothing Then
                                        Return True
                                    End If
                                Else
                                    st = ExecutionTimeLogger.Start()
                                    info = Await PrepareIntermediate(T, iCoin, P, amount).ConfigureAwait(False)
                                    'T.IntermediateInfo = info
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.PrepareIntermediate({T.id})", st).ConfigureAwait(False)
                                    If info Is Nothing Then
                                        Return True
                                    End If
                                    info.wallet = New ReserveWallet With {.address = If(iCoin.isBtcBlockchain, info.ip.entryWalletBTC, info.ip.entryWallet)}
                                End If
                            End If
                            If fromCoin.isbbEthBlockchain Then
                                st = ExecutionTimeLogger.Start()
                                Dim bp As New BBTransactionProcessor(Customer, T, reserveID, info.wallet.address, FiatCode, amount, False)
                                Dim status = Await bp.Process(originalFromAmount = -100).ConfigureAwait(False)
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.BBProcess({T.id})", st).ConfigureAwait(False)
                                If status = eTransactionStatus.Cancelled Then
                                    cancelingReason = If(String.IsNullOrWhiteSpace(bp.LastError), "Unexpected error", bp.LastError)
                                    'cancelingReason = "Process returned cancel status" ' the same logic as above and call bb.cancelrefund
                                    newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason).ConfigureAwait(False)
                                    If T.confirmStatus = eTransactionStatus.Cancelled Then
                                        Await bp.CancelRefund().ConfigureAwait(False)
                                    End If
                                    Dim params As New List(Of SqlParameter) From {
                                            New SqlParameter("@customerID", CustomerID),
                                            New SqlParameter("@id", info.it.ID),
                                            New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled)
                                        }
                                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", params.ToArray).ConfigureAwait(False)
                                    Return False
                                ElseIf status = eTransactionStatus.Complete Then
                                    newConfirmStatus = eTransactionStatus.ProcessingInt
                                    Dim params As New List(Of SqlParameter)
                                    params.Add(New SqlParameter("@customerID", CustomerID))
                                    params.Add(New SqlParameter("@txID", bp.RT.txID))
                                    params.Add(New SqlParameter("@id", info.it.ID))
                                    st = ExecutionTimeLogger.Start()
                                    Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", params.ToArray).ConfigureAwait(False)
                                    T.IntermediateInfo = Nothing
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.spSaveIntermediateTransaction({T.id})", st).ConfigureAwait(False)
                                    pList.Add(New SqlParameter("@id", T.id))
                                    pList.Add(New SqlParameter("@customerID", CustomerID))
                                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                                    pList.Add(New SqlParameter("@confirmDate", Now))
                                    st = ExecutionTimeLogger.Start()
                                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.spSaveTransaction({T.id})", st).ConfigureAwait(False)
                                    Return True
                                Else
                                    If info.it.confirmStatus <> eTransactionStatus.Processing AndAlso bp.RT?.confirmStatus = eTransactionStatus.Processing Then
                                        Dim params As New List(Of SqlParameter) From {
                                            New SqlParameter("@customerID", CustomerID),
                                            New SqlParameter("@txID", bp.RT?.txID),
                                            New SqlParameter("@id", info.it.ID),
                                            New SqlParameter("@confirmStatus", eTransactionStatus.Processing)
                                        }
                                        st = ExecutionTimeLogger.Start()
                                        Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", params.ToArray).ConfigureAwait(False)
                                        T.IntermediateInfo = Nothing
                                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.spSaveIntermediateTransaction2({T.id})", st).ConfigureAwait(False)
                                    End If
                                    Return True
                                End If
                            End If

                            If SessionBasket.TransactionCancelPending(T.id) Then
                                cancelingReason = "cancelled by user" ' probably needs bbprocessor
                                newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason, True).ConfigureAwait(False)
                                If fromCoin.isbbEthBlockchain Then
                                    Await RefundBB(Me.Customer.themeURL, T, amount, fromCoin, FiatCode).ConfigureAwait(False)
                                End If
                                Return False
                            ElseIf newConfirmStatus <> eTransactionStatus.Cancelled Then
                                amount = Math.Ceiling(amount * CDec(Math.Pow(10, fromCoin.Decimals)))
                                'Send coins to intermediate wallet
                                Dim reserve As Decimal = 0
                                Dim sendAmount = amount
                                If T.fromAmountFixed AndAlso fromCoin.IsNative AndAlso originalFromAmount > -100 Then
                                    st = ExecutionTimeLogger.Start()
                                    Dim gas = CDec(Await GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(Wfrom.PrivateKey, info.wallet.address, fromCoin, amount, gasSpeed, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False))
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.EstimateFee({T.id})", st).ConfigureAwait(False)
                                    sendAmount -= gas * 1.2D
                                End If
                                If fromCoin.IsNative = False Then
                                    st = ExecutionTimeLogger.Start()
                                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0,
                                                                                             If(Not String.IsNullOrEmpty(Wfrom.PrivateKey) AndAlso
                                                                                             T.type <> eTransactionType.Consolidation,
                                                                                             GetReplenishmentConfig(eReplenishmentType.Regular, Wfrom),
                                                                                             HandlerBase.GetReplenishmentConfig(eReplenishmentType.Reserve, C:=Nothing)),
                                                                                             T.fromAddress, FiatCode, reserve, fromCoin, T.toAddress, True).ConfigureAwait(False)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.ReplenishGas({T.id})", st).ConfigureAwait(False)
                                End If
                                st = ExecutionTimeLogger.Start()
                                Dim te = Await SendAsync(CN, T, info.it.ID, 0, 0, T.fromAddress, Wfrom.PrivateKey, Wfrom.SignerKey, Wfrom.PrivateKeyID, Wfrom.SignerKeyID, info.wallet.address, fromCoin, sendAmount, gasSpeed, T.lostTxID, False, False, Nothing, gasAmount, fromCoin.IsNative AndAlso (originalFromAmount = -100 OrElse T.fromAmountFixed OrElse Not T.toAmountFixed)).ConfigureAwait(False)
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.SendAsync({T.id})", st).ConfigureAwait(False)

                                If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                                    If Not String.IsNullOrEmpty(te?.TxID) Then
                                        Await SavePossibleTxID(T, te.TxID).ConfigureAwait(False)
                                    End If
                                    Dim bal = CDec(Await GetBalanceAsync(Wfrom, fromCoin).ConfigureAwait(False))
                                    If bal < amount Then
                                        cancelingReason = "Balance is not enough"
                                        newConfirmStatus = Await CancelPendingTransaction(T, P, Wfrom, Wto, cancelingReason).ConfigureAwait(False)
                                        Return False
                                    Else
                                        If fromCoin.CoinCode.ToLower = "btc" AndAlso te?.LastError.ToString.IndexOf("Not enough funds to cover") >= 0 AndAlso T.createDate.AddHours(1) > Now Then
                                            Dim match = Text.RegularExpressions.Regex.Match(te.LastError.ToString, "amount (?<amount>[\d\.]+)")

                                            pList.Clear()
                                            pList.Add(New SqlParameter("@id", T.id))
                                            pList.Add(New SqlParameter("@customerID", CustomerID))
                                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                            pList.Add(New SqlParameter("@confirmDate", Now))
                                            If match IsNot Nothing AndAlso match.Success Then
                                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, $"Not enough funds. {match.Value}").ConfigureAwait(False)
                                            Else
                                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, $"Not enough funds.").ConfigureAwait(False)
                                            End If
                                            Return True
                                        End If
                                    End If
                                    Throw New Exception("Error on process transaction wallet/binance in SendAsync", te?.LastError)
                                End If
                                newConfirmStatus = eTransactionStatus.ProcessingInt
                                T.txID = te.TxID
                                If te.Amount > 0 Then
                                    If pList.FirstOrDefault(Function(x) x.ParameterName = "@fromAmount") Is Nothing Then pList.Add(New SqlParameter("@fromAmount", te.Amount / CDec(Math.Pow(10, fromCoin.Decimals))))
                                Else
                                    If pList.FirstOrDefault(Function(x) x.ParameterName = "@fromAmount") Is Nothing Then pList.Add(New SqlParameter("@fromAmount", amount / CDec(Math.Pow(10, fromCoin.Decimals))))
                                End If
                                pList.RemoveAll(Function(x) x.ParameterName = "@fromAmountFiat")
                                pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                                pList.Add(New SqlParameter("@txID", T.txID))
                                pList.Add(New SqlParameter("@sendTxDate", Now))


                                Dim params As New List(Of SqlParameter) From {
                                New SqlParameter("@customerID", CustomerID),
                                New SqlParameter("@txID", T.txID),
                                New SqlParameter("@id", info.it.ID),
                                New SqlParameter("@amount", sendAmount / CDec(Math.Pow(10, fromCoin.Decimals)))}
                                st = ExecutionTimeLogger.Start()
                                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", params.ToArray).ConfigureAwait(False)
                                T.IntermediateInfo = Nothing
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.spSaveIntermediateTransaction3({T.id})", st).ConfigureAwait(False)
                                If fromCoin.isbbEthBlockchain = False Then
                                    st = ExecutionTimeLogger.Start()
                                    Await AccountingStep1(T, fromCoin, Wfrom).ConfigureAwait(False)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.CP4.AccountingStep1({T.id})", st).ConfigureAwait(False)
                                End If
                            End If
#End Region
                        Else
                            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, $"Unexpected transaction path: {tPath.Path}").ConfigureAwait(False)
                            Return False
                        End If
#End Region
                    End If
                End If
            End If
#Region "Update transaction state after step1"
            'update transaction in db
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            st = ExecutionTimeLogger.Start()
            Dim DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step1.spSaveTransaction({T.id})", st).ConfigureAwait(False)
#End Region
#Region "Cleanup in case cancelling transaction"
            If newConfirmStatus = eTransactionStatus.Cancelled Then
                Await FakeRefund(T).ConfigureAwait(False)
                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.fromAddress, T.fromCoinCode)
                If String.IsNullOrEmpty(T.toAddress) = False Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.toAddress, T.toCoinCode)
                End If
                GlobalStaffing.Notifications.SendPaymentStatusNotification(Customer.themeURL, CustomerID, T.type, P?.ID, Wfrom?.appGroupID, Wto?.appGroupID, T.fromAmountFiat, newConfirmStatus)
            End If
#End Region
            Return (newConfirmStatus = eTransactionStatus.Cancelled OrElse newConfirmStatus = eTransactionStatus.Pending)
        Finally
            Try
                T.confirmStatus = newConfirmStatus
            Catch
            End Try
            SubTask.Exit()
        End Try
    End Function

    Private Async Function CalcAmount(T As Transaction, fromCoin As CryptoCoin, toCoin As CryptoCoin) As Task(Of Decimal)
        Dim amount = T.fromAmount ' especially if fromAmountFixed is true

        If T.type = eTransactionType.VendorAutoPay AndAlso T.fromAmountFiat > 0 AndAlso (T.fromCoinCode.ToLower <> T.toCoinCode.ToLower OrElse T.fromNetwork.ToLower <> T.Network.ToLower) Then 'recalcuate coin based on fiat invoice
            amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, T.fromAmountFiat).ConfigureAwait(False)
            If fromCoin.isStableCoin Then amount = Math.Ceiling(amount * 100) / 100
            If T.fromAmount <> amount Then
                T.fromAmount = amount
                'pList.Add(New SqlParameter("@fromAmount", amount))
            End If
        ElseIf amount >= 0 OrElse amount < -100 Then
            If T.toAmountFixed Then
                T.fromAmountFiat = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, T.toAmount).ConfigureAwait(False), 2)
            End If
            If T.toAmountFixed AndAlso toCoin.CoinCode.ToLower = fromCoin.CoinCode.ToLower Then
                amount = T.toAmount
            ElseIf Not T.fromAmountFixed AndAlso T.toAmountFixed AndAlso T.type > eTransactionType.ExchangeFee Then
                amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(T.fromCoinCode, FiatCode, T.fromAmountFiat).ConfigureAwait(False)
                If fromCoin.isStableCoin Then amount = Math.Ceiling(amount * 100) / 100
            Else
                T.fromAmountFiat = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False), 2)
            End If
        End If
        Return amount
    End Function

    Private Function GetToCoin(T As Transaction, wal As BBwallet) As CryptoCoin
        Dim toCoin As CryptoCoin
        If wal IsNot Nothing Then
            toCoin = Coins.FindCoin(wal.BBcoinCode, "BB")
            If toCoin Is Nothing Then ' if no BB support on this account then execute on regular blockchain
                toCoin = Coins.FindCoin(T.toCoinCode, T.Network)
                If toCoin Is Nothing Then
                    toCoin = New CryptoCoin With {.CoinCode = T.toCoinCode, .Network = T.Network}
                End If
            End If
            If String.IsNullOrEmpty(T.toWalletBB) Then
                T.toWalletBB = wal.BBaddress
            End If
        Else
            toCoin = Coins.FindCoin(T.toCoinCode, T.Network)
            If toCoin Is Nothing Then
                toCoin = New CryptoCoin With {.CoinCode = T.toCoinCode, .Network = T.Network, .bbCoinCode = ""}
            End If
        End If
        Return toCoin
    End Function

    Private Async Function GetFromCoin(Wfrom As CustomerAccount) As Task(Of CryptoCoin)
        Dim fromCoin As CryptoCoin

        If Not String.IsNullOrEmpty(Wfrom.bbCoinCode) Then
            fromCoin = Coins.FindCoin(Wfrom.bbCoinCode, "BB")
            ' let coins to be moved from archive. find coin from full list if customer doesn't have access to the coin now 
            If fromCoin Is Nothing AndAlso Wfrom.App.archiveDate > #1/1/2000# Then
                Dim cl = Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)
                fromCoin = cl.FindCoin(Wfrom.bbCoinCode, "BB")
            End If
        Else
            fromCoin = Coins.FindCoin(Wfrom.CoinCode, Wfrom.network)
        End If
        If fromCoin Is Nothing AndAlso Wfrom.typeID = eAccountType.Exchange AndAlso Wfrom.App.exchangeID = ExchangeService.Exchange.SendWyre Then
            fromCoin = Coins.FindCoin("USDC", "ETH")
        ElseIf fromCoin Is Nothing Then
            Throw New Exception("Customer: " & CustomerID & ". From Coin was not found")
        End If

        Return fromCoin
    End Function

    Private Async Function CheckAllowances(T As Transaction, tPath As TransactionPath, Wfrom As CustomerAccount, Wto As CustomerAccount, P As DestinationProfile) As Task(Of Boolean)
        If Customer.allowHotWallet = False AndAlso String.IsNullOrEmpty(Wfrom.App.ColdStorageID) AndAlso Wfrom.address.ToLower <> Customer.IncomingGasWallet.ToLower Then
            Await CancelPendingTransaction(T, P, Wfrom, Wto, "Hot wallets not allowed", True).ConfigureAwait(False)
            Return False
        End If
        If Customer.allowHotWallet = False AndAlso tPath.Path = eTransactionPath.Intermediate Then
            If Wfrom.App.ColdStorageID <> "" Then
                Await CancelPendingTransaction(T, P, Wfrom, Wto, "Source Wallet is not DeFi Optimized. Swap requires intermediate wallet. Hot wallets restricted", True).ConfigureAwait(False)
            Else
                Await CancelPendingTransaction(T, P, Wfrom, Wto, "Swap requires intermediate wallet. Hot wallets restricted", True).ConfigureAwait(False)
            End If
            Return False
        End If
        If Customer.allowSystemExchange = False AndAlso tPath.Path = eTransactionPath.ExchangedOnService AndAlso T.exchangeProviderType = eExchangeProviderType.SystemExchange Then
            Await CancelPendingTransaction(T, P, Wfrom, Wto, "Swap requires using system exchange service. System exchange restricted", True).ConfigureAwait(False)
            Return False
        End If

        'If tPath.Path = eTransactionPath.Intermediate AndAlso String.IsNullOrEmpty(Wfrom.App.IntermediatePKID) Then
        '    Await CancelPendingTransaction(T, P, Wfrom, Wto, "Need to use intermediate but the wallet not set", True).ConfigureAwait(False)
        'End If
        If Customer.allowLevel2 = False Then
            If String.IsNullOrEmpty(T.fromWalletBB) = False OrElse
                    {
                    eTransactionPath.BBBurn,
                    eTransactionPath.BBExchangedOnReserve,
                    eTransactionPath.BBSameBaseCoin}.Contains(tPath.Path) Then
                Await CancelPendingTransaction(T, P, Wfrom, Wto, "Reserves not allowed", True).ConfigureAwait(False)
                Return False
            End If
        End If
        Return True
    End Function

    Private Async Function isExchangeServiceFree(T As Transaction, ei As ExchangeService.ExchangeAccountAuth) As Task(Of Boolean)
        Dim am = Await GlobalStaffingCrypto.Crypto.GetExchangeServiceMaximumAmount(ei).ConfigureAwait(False)
        Dim fiat = Await CoinRates.ConvertAmountAsync(T.fromCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False)
        Return am >= fiat
    End Function

    Public Async Function ApplySystemFee(T As Transaction, fromCoin As CryptoCoin, toCoin As CryptoCoin, Optional isDeFiPoolSpread As Boolean = False) As Task(Of Decimal)
        Dim coinAmount As Decimal
        Dim coinCode As String
        'Check if fee applicable
        If T.SystemFee = 0 OrElse T.fromCoinCode.ToLower = T.toCoinCode.ToLower Then Return 0
        'Check if fee applied already
        Dim DT = Await DB.ExecuteDTAsyncV2(CN, "spGetSpreads", {New SqlParameter("@transactionID", T.id)}).ConfigureAwait(False)
        If DT.Rows.Count > 0 Then
            coinAmount = GlobalStaffing.Common.ConvertDecimal(DT.Rows(0)("coinAmount"))
            Return coinAmount
        End If
        'fee not applied yet

        Dim pList As New List(Of SqlParameter) From
            {
                New SqlParameter("@id", T.id),
                New SqlParameter("@customerID", T.CustomerID),
                New SqlParameter("@createBy", DBNull.Value)
            }

        If T.toAmountFixed Then
            coinAmount = Math.Round(T.fromAmount * T.SystemFee / 100D, fromCoin.Decimals)
            coinCode = T.fromCoinCode

            T.fromAmount += coinAmount
            T.fromAmountFiat = Await CoinRates.ConvertAmountAsync(fromCoin.CoinCode, FiatCode, T.fromAmount).ConfigureAwait(False)
            pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
            pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
        Else
            coinAmount = Math.Round(T.fromAmount * T.SystemFee / 100D, fromCoin.Decimals)
            coinCode = T.fromCoinCode

            T.toAmount = Math.Round(Await CoinRates.ConvertAmountAsync(fromCoin.CoinCode, toCoin.CoinCode, T.fromAmount - coinAmount).ConfigureAwait(False), toCoin.Decimals)
            T.toAmountFiat = Await CoinRates.ConvertAmountAsync(T.toCoinCode, FiatCode, T.toAmount).ConfigureAwait(False)
            pList.Add(New SqlParameter("@toAmount", T.toAmount))
            pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
            'If T.exchangeProviderType = eExchangeProviderType.Defi AndAlso T.transactionSpeed < eTransferSpeed.Immediate Then
            '    coinAmount = Math.Round(T.fromAmount * SystemFee / 100D, fromCoin.Decimals)
            '    coinCode = T.fromCoinCode
            'End If
        End If

        pList.Add(New SqlParameter("@confirmDate", Now))

        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)

        Dim coinFiat = Await CoinRates.ConvertAmountAsync(coinCode, FiatCode, coinAmount).ConfigureAwait(False)
        Await PendingTransactionHandler.InsertTransactionFeeDetailsAsync(0, T, Customer.ReserveID, 0, {New ExchangeService.Fee() With {
                                                .AmountCoin = coinAmount,
                                                .AmountUSD = coinFiat,
                                                .Coin = coinCode,
                                                .ExchangeAccountId = 0,
                                                .FeeType = ExchangeService.FeeType.TESSystem}}, isDeFiPoolSpread:=isDeFiPoolSpread, isBB:=String.IsNullOrEmpty(T.fromWalletBB)).ConfigureAwait(False)

        Return coinAmount
    End Function

    Private Async Function PrepareDeFi(T As Transaction, iCoin As CryptoCoin, outputAmount As Decimal, wFrom As CustomerAccount) As Task(Of IntermediateInfo)
        SubTask.Enter("PrepareDeFi")
        Try
            Dim pl As New List(Of SqlParameter)
            Dim w As ReserveWallet
            If wFrom Is Nothing OrElse wFrom.App Is Nothing Then Throw New ArgumentException("wFrom should be populated")
            If String.IsNullOrEmpty(wFrom.App.IntermediatePKID) = False Then
                w = New ReserveWallet With {
                    .address = wFrom.App.IntermediateWallet,
                    .coinCode = wFrom.CoinCode,
                    .DeFi = True,
                    .ID = 0,
                    .network = wFrom.network,
                    .privateKeyID = wFrom.App.IntermediatePKID,
                    .reserveID = 0
                }
            Else
                'Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(reserveID).ConfigureAwait(False)
                'w = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = iCoin.CoinCode.ToLower AndAlso x.network.ToLower = iCoin.Network.ToLower AndAlso x.DeFi)
                'If w Is Nothing Then
                '    pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(ReservePoolMgr.GetDeFiPoolId()).ConfigureAwait(False)
                '    w = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = iCoin.CoinCode.ToLower AndAlso x.network.ToLower = iCoin.Network.ToLower AndAlso x.Preferred > 0)
                'End If
                'If w Is Nothing Then
                '    Dim wInfo = Await GlobalStaffingCrypto.Crypto.CreateWallet(iCoin).ConfigureAwait(False)
                '    If wInfo Is Nothing Then Throw New Exception("No wallet for DeFi")
                '    Dim key = Await GlobalStaffing.Common.SaveVaultStringAsync(wInfo.privateKey).ConfigureAwait(False)

                '    pl.AddRange({
                '    New SqlParameter("id", -1),
                '    New SqlParameter("reserveID", reserveID),
                '    New SqlParameter("address", wInfo.address),
                '    New SqlParameter("privateKeyID", key.EncodedKey),
                '    New SqlParameter("coinCode", iCoin.CoinCode),
                '    New SqlParameter("network", iCoin.Network),
                '    New SqlParameter("defi", 1)
                '    })
                '    Await DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pl.ToArray()).ConfigureAwait(False)
                '    ReservePoolMgr.ClearPoolCache(reserveID)
                '    pool = Await ReservePoolMgr.LoadReservePoolByIdNoCacheAsync(reserveID).ConfigureAwait(False)
                '    w = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = iCoin.CoinCode.ToLower AndAlso x.network.ToLower = iCoin.Network.ToLower AndAlso x.DeFi)
                '    If w Is Nothing Then Throw New Exception("Reserve wallet not found")
                'End If
                Dim wInfo = Await GlobalStaffingCrypto.Crypto.CreateWallet(iCoin).ConfigureAwait(False)
                If wInfo Is Nothing Then Throw New Exception("No wallet for DeFi")
                Dim key = Await GlobalStaffing.Common.SaveVaultStringAsync(wInfo.privateKey).ConfigureAwait(False)
                pl.AddRange({
                New SqlParameter("id", wFrom.App.ID),
                New SqlParameter("customerID", wFrom.App.customerID),
                New SqlParameter("groupID", wFrom.App.groupID),
                New SqlParameter("intermediateWallet", wInfo.address),
                New SqlParameter("intermediatePKID", key.EncodedKey)
                })
                Await DB.ExecuteDTAsync(CN, "spSaveCustomerApp", pl.ToArray()).ConfigureAwait(False)
                SessionBasket.Apps(wFrom.customerID) = Nothing
                wFrom.App.IntermediateWallet = wInfo.address
                wFrom.App.IntermediatePKID = key.EncodedKey
                w = New ReserveWallet With {
                    .address = wFrom.App.IntermediateWallet,
                    .coinCode = wFrom.CoinCode,
                    .DeFi = True,
                    .ID = 0,
                    .network = wFrom.network,
                    .privateKeyID = wFrom.App.IntermediatePKID,
                    .reserveID = 0
                }
            End If
            pl.Clear()
            pl.AddRange({
                New SqlParameter("@id", -1),
                New SqlParameter("@transactionType", IntermediateTransaction.eIntermediateTransactionType.DeFi),
                New SqlParameter("@customerID", CustomerID),
                New SqlParameter("@parentTransactionID", T.id),
                New SqlParameter("@intermediateWallet", w.address),
                New SqlParameter("@dt", Now),
                New SqlParameter("@amount", outputAmount),
                New SqlParameter("@confirmStatus", eTransactionStatus.Pending)
                })
            Dim dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pl.ToArray).ConfigureAwait(False)
            T.IntermediateInfo.wallet = w
            Return New IntermediateInfo() With {.wallet = w, .it = New IntermediateTransaction With {.ID = dtit.Rows(0)("id")}}
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function CheckBalanceIssues(W As CustomerAccount) As Task(Of Boolean)
        Dim dt = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spCheckBalanceIsGood", {New SqlParameter("@appID", W.appID)}).ConfigureAwait(False)
        Return dt.Select($"appID={W.appID} and isGood=0").Length > 0
    End Function

    Private Async Function SavePossibleTxID(T As Transaction, txID As String) As Task
        SubTask.Enter("SavePossibleTxID")
        Try

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@possibleTxID", txID))

            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function PrepareIntermediateForExchangeAsync(T As Transaction, interWallets As List(Of GlobalStaffingCrypto.WalletAccount), exchangeSplit As Integer, toCoin As CryptoCoin, Optional useTempMovementWallet As Boolean = False) As Task
        SubTask.Enter("PrepareIntermediateForExchangeAsync")
        Try
            If Customer.allowHotWallet = False Then Return
            'commented out by Pavel. Let Anton replenish gas if he uses intermediate wallet
            'Dim checkSubjects As New List(Of String)
            For i As Integer = 0 To exchangeSplit - 1
                Dim ip As IntermediateProfile = Nothing
                If useTempMovementWallet OrElse T.ProfileType = eDestinationProfileType.BitPay OrElse T.ProfileType = eDestinationProfileType.BitRefill OrElse T.ProfileType = eDestinationProfileType.SpritzBill Then
                    If ConfigurationManager.AppSettings.Item("TempMovementWalletAddress") = "" Then
                        Throw New Exception("TempMovementWalletAddress was not defined")
                    End If
                    ip = New IntermediateProfile
                    ip.SetWallet(ConfigurationManager.AppSettings.Item("TempMovementWalletAddress"), ConfigurationManager.AppSettings.Item("TempMovementWalletPrivateKey"), "")
                Else
                    ip = Await SelectIntermediate().ConfigureAwait(False)
                End If

                If (Not toCoin.isBtcBlockchain AndAlso String.IsNullOrEmpty(ip.entryWallet)) OrElse (toCoin.isBtcBlockchain AndAlso String.IsNullOrEmpty(ip.entryWalletBTC)) Then
                    Await CreateWallet(ip, toCoin).ConfigureAwait(False)
                End If

                If Not toCoin.isBtcBlockchain Then
                    'commented out by Pavel. Let Anton replenish gas if he uses intermediate wallet
                    'Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(T, 0, 0, 0, IntermediateReplenishment, ip.entryWallet, FiatCode, 0, toCoin, "").ConfigureAwait(False)
                    interWallets.Add(New WalletAccount() With {.privateKey = ip.privateKey, .Tag = ip.ID.ToString})
                    'If id IsNot Nothing AndAlso id <> "skip" Then
                    '    checkSubjects.Add(ip.entryWallet)
                    'End If
                Else
                    interWallets.Add(New WalletAccount() With {.privateKey = ip.privateKeyBTC, .Tag = ip.ID.ToString})
                End If
            Next

            'Do While checkSubjects.Count > 0
            '    Dim detail As TransactionDetail = T?.Details.LastOrDefault(Function(x)
            '                                                                   Return String.Compare(x.fromWallet, IntermediateReplenishment.FromAddress, True) = 0 AndAlso
            '                                                              String.Compare(x.toWallet, checkSubjects(0), True) = 0 AndAlso
            '                                                              x.intermediateID = 0 AndAlso
            '                                                              x.reserveID = 0 AndAlso
            '                                                              x.isGas = True
            '                                                               End Function)

            '    Dim receipt = Await PendingTransactionHandler.WaitReceipt(CN, "", T, 0, 0, 0, IntermediateReplenishment.FromAddress, IntermediateReplenishment.PrivateKey, Nothing, detail.toWallet, ethcoin, detail.fromAmount, True, "").ConfigureAwait(False)
            '    If receipt = eTransactionStatus.Complete Then
            '        checkSubjects.RemoveAt(0)
            '    ElseIf receipt = eTransactionStatus.Cancelled Then
            '        Throw New Exception("Error replenishing IntermediateForExchange - wallet: " & detail.toWallet & " txID: " & detail.txID)
            '    End If
            'Loop
        Finally
            SubTask.Exit()
        End Try
    End Function
    Private Async Function PrepareIntermediateForOKXAsync(T As Transaction, interWallets As List(Of GlobalStaffingCrypto.WalletAccount), toCoin As CryptoCoin) As Task
        SubTask.Enter("PrepareIntermediateForOKXAsync")
        Try
            If Customer.allowHotWallet = False Then Return
            Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(ReservePoolMgr.GetOKXPoolID()).ConfigureAwait(False)
            Dim W = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = toCoin.CoinCode.ToLower AndAlso x.network.ToLower = toCoin.Network.ToLower AndAlso x.Preferred > 0)
            If W Is Nothing Then Throw New Exception($"No OKX wallet for {toCoin.CoinCode}({toCoin.Network})")
            interWallets.Add(New WalletAccount() With {.privateKey = W.PrivateKey, .Tag = "OKX" & W.ID.ToString, .coin = toCoin})
            If Customer.allowGasReplenish AndAlso toCoin.IsNative = False Then
                Await ReplenishmentHandler.ReplenishGasIfNeeded(Customer.themeURL, T, 0, 0, 0, HandlerBase.GetReplenishmentConfig(eReplenishmentType.Intermediate, C:=Nothing), W.address, FiatCode, 0, toCoin, T.toAddress, False).ConfigureAwait(False)
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function CreateWallet(ip As IntermediateProfile, coin As CryptoCoin) As Task
        SubTask.Enter("CreateWallet")
        Try
            If (coin.isBtcBlockchain AndAlso String.IsNullOrEmpty(ip.entryWalletBTC)) OrElse (Not coin.isBtcBlockchain AndAlso String.IsNullOrEmpty(ip.entryWallet)) Then
                Dim wallet As GlobalStaffing.WalletBasket = Await GlobalStaffing.WalletPoolMgr.GetWalletsAsync(coin).ConfigureAwait(False)
                If coin.isBtcBlockchain Then
                    ip.SetWalletBTC(wallet.Address, wallet.Wallet.privateKey, wallet.EncodedKey)
                Else
                    ip.SetWallet(wallet.Address, wallet.Wallet.privateKey, wallet.EncodedKey)
                End If
            End If

            If (coin.isBtcBlockchain AndAlso String.IsNullOrEmpty(ip.entryWalletBTC)) OrElse (Not coin.isBtcBlockchain AndAlso String.IsNullOrEmpty(ip.entryWallet)) Then
                Throw New Exception("Cannot to create a wallet on intermediate profile")
            End If

            Dim pLst As New List(Of SqlParameter)
            pLst.Add(New SqlParameter("@id", ip.ID))
            If coin.isBtcBlockchain Then
                pLst.Add(New SqlParameter("@entryWalletBTC", ip.entryWalletBTC))
                pLst.Add(New SqlParameter("@privateKeyIDBTC", ip.privateKeyIDBTC))
            Else
                pLst.Add(New SqlParameter("@entryWallet", ip.entryWallet))
                pLst.Add(New SqlParameter("@privateKeyID", ip.privateKeyID))
            End If
            Dim dtIP = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spUpdateIntermediateProfile", pLst.ToArray).ConfigureAwait(False)
            If dtIP.Rows.Count = 0 Then
                Throw New Exception("Cannot update intermediate profile")
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function PrepareIntermediate(T As Transaction, fromCoin As CryptoCoin, P As DestinationProfile, outputAmount As Decimal) As Task(Of IntermediateInfo)
        SubTask.Enter("PrepareIntermediate")
        Try


            Dim ip As IntermediateProfile = Nothing
            Dim dtit = Await GetIntermediateTransaction(T.id).ConfigureAwait(False)
            If dtit.Rows.Count > 0 Then
                Dim dtip = Await GetIntermediateProfile(GlobalStaffing.Common.ConvertInteger(dtit.Rows(0)("intermediateProfileID"))).ConfigureAwait(False)
                If dtip.Rows.Count > 0 Then
                    ip = New IntermediateProfile(dtip.Rows(0))
                End If
            End If
            If ip Is Nothing Then ip = Await SelectIntermediate().ConfigureAwait(False) 'TODO ensure btc address also checked for last date used when filter profiles before selecting from long unused
            Dim pLst As New List(Of SqlParameter)
            pLst.Add(New SqlParameter("@id", T.id))
            pLst.Add(New SqlParameter("@exchangeState", ExchangeTaskState.PreparingIntermediate))
            pLst.Add(New SqlParameter("@customerID", CustomerID))
            pLst.Add(New SqlParameter("@createBy", DBNull.Value))
            pLst.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            pLst.Add(New SqlParameter("@confirmDate", Now))
            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pLst).ConfigureAwait(False)
            If (fromCoin.isBtcBlockchain AndAlso String.IsNullOrEmpty(ip.entryWalletBTC)) OrElse
            (Not fromCoin.isBtcBlockchain AndAlso String.IsNullOrEmpty(ip.entryWallet)) Then
                Await CreateWallet(ip, fromCoin)
            End If
            Dim reserve As Decimal = 0
            If fromCoin.CoinCode.ToLower = "eth" Then
                reserve = outputAmount
            End If
            If dtit.Rows.Count = 0 Then
                pLst.Clear()
                pLst.Add(New SqlParameter("@id", -1))
                pLst.Add(New SqlParameter("@transactionType", IntermediateTransaction.eIntermediateTransactionType.Starting))
                pLst.Add(New SqlParameter("@customerID", CustomerID))
                pLst.Add(New SqlParameter("@destinationProfileID", P.ID))
                pLst.Add(New SqlParameter("@intermediateProfileID", ip.ID))
                pLst.Add(New SqlParameter("@parentTransactionID", T.id))
                pLst.Add(New SqlParameter("@dt", Now))
                pLst.Add(New SqlParameter("@amount", outputAmount))
                pLst.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending)) 'pending transaction status
                pLst.Add(New SqlParameter("@intermediateWallet", If(fromCoin.isBtcBlockchain, ip.entryWalletBTC, ip.entryWallet)))
                dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pLst.ToArray).ConfigureAwait(False)
                If dtit.Rows.Count = 0 Then
                    Throw New Exception(" Cannot save intermediate transaction")
                End If
            End If
            ' commented out : do replenishment exatly when we need to send out the coins, now is wrong time to do this
            'If fromCoinCode.ToLower <> "btc" Then
            '    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(T, dtit.Rows(0)("id"), 0, 0, IntermediateReplenishment, ip.entryWallet, FiatCode, reserve * CDec(Math.Pow(10, ethcoin.Decimals)), fromCoinCode, P.toAddress).ConfigureAwait(False)
            '    If String.IsNullOrEmpty(id) Then
            '        Return Nothing
            '    End If
            'End If
            pLst.Clear()
            pLst.Add(New SqlParameter("@id", T.id))
            pLst.Add(New SqlParameter("@exchangeState", ExchangeTaskState.PreparingDone))
            pLst.Add(New SqlParameter("@customerID", CustomerID))
            pLst.Add(New SqlParameter("@createBy", DBNull.Value))
            pLst.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            pLst.Add(New SqlParameter("@confirmDate", Now))
            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pLst).ConfigureAwait(False)

            Return New IntermediateInfo With {.ip = ip,
                                        .it = New IntermediateTransaction With {.ID = dtit.Rows(0)("id")}}
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function SelectIntermediate() As Task(Of IntermediateProfile)
        SubTask.Enter("SelectIntermediate")
        Try
            Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetRandomIntermediateProfile", New SqlParameter() {New SqlParameter("@customerID", CustomerID)})
            If DT.Rows.Count = 0 Then
                Throw New Exception("There is no intermediate profile available")
            End If
            Return New IntermediateProfile(DT.Rows(0))
        Finally
            SubTask.Exit()
        End Try
    End Function


    Protected Friend Async Function ProcessStep4(T As Transaction) As Task(Of Boolean)
        SubTask.Enter("ProcessStep4")
        Try
            'check wallet/wallet completion
            Dim pList As New List(Of SqlParameter)
#Region "Search wallets"
            Dim transactionStatusResult As GlobalStaffingCrypto.Crypto.TransactionStatusResult = Nothing

            Dim newConfirmStatus As eTransactionStatus = eTransactionStatus.Processing
            Dim resetCache As Boolean = False
            Dim Wfrom = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
            Dim Wto = FindWallet(T.toAddress, T.toCoinCode, T.Network)

            If Wfrom IsNot Nothing Then T.fromWallet = Wfrom

            If Wfrom Is Nothing AndAlso T.type = eTransactionType.Consolidation Then
                Wfrom = Await FindFromWalletAsync(T).ConfigureAwait(False)
            End If
            If Wfrom Is Nothing AndAlso T.type = eTransactionType.ForwardIncoming Then
                Wfrom = FindWalletFromInvoice(T)
            End If
#End Region
#Region "Search coins"
            Dim fromCoin As CryptoCoin
            If Not String.IsNullOrEmpty(Wfrom.bbCoinCode) Then
                fromCoin = Coins.FindCoin(Wfrom.bbCoinCode, "BB")
            Else
                fromCoin = Coins.FindCoin(Wfrom.CoinCode, Wfrom.network)
            End If
            If fromCoin Is Nothing AndAlso Wfrom.typeID = eAccountType.Exchange AndAlso Wfrom.App.exchangeID = ExchangeService.Exchange.SendWyre Then
                fromCoin = Coins.FindCoin("USDC", "ETH")
            ElseIf fromCoin Is Nothing Then
                Throw New Exception("From Coin was not found")
            End If

            Dim wal = Await WalletPoolMgr.bbWallet(T.toAddress, T.toCoinCode).ConfigureAwait(False)
            Dim code = If(wal IsNot Nothing, wal.BBcoinCode, T.toCoinCode)
            Dim toCoin As CryptoCoin = Coins.FindCoin(code, If(wal IsNot Nothing, "BB", T.Network))
            If Not fromCoin.isbbEthBlockchain AndAlso toCoin?.isbbEthBlockchain Then
                toCoin = Nothing
            End If

            If toCoin Is Nothing Then
                toCoin = Coins.FindCoin(T.toCoinCode, T.Network) 'in case of BB and customer don't have BB activated
            End If
#End Region
#Region "Find details for completed transaction if exists"
            Dim completedLst = T.Details.Where(Function(x) x.isGas = False AndAlso (x.Status.HasValue = False OrElse x.Status = True) AndAlso x.fromCoinCode.ToLower = toCoin.CoinCode.ToLower).ToList
            If completedLst.Count > 1 Then
                completedLst.ForEach(Async Sub(x)
                                         Dim teTest = Await GlobalStaffingCrypto.Crypto.GetTransactionByHash(toCoin, x.txID, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                                         If teTest IsNot Nothing AndAlso teTest.BlockNumber > 0 Then
                                             x.Status = 2
                                         Else
                                             x.Status = 1
                                             Await SaveTransactionDetailStatus(CN, eTransactionStatus.Cancelled, x).ConfigureAwait(False)
                                         End If
                                     End Sub)
            End If
            Dim detail = completedLst.LastOrDefault(Function(x) x.isGas = False AndAlso (x.Status.HasValue = False OrElse x.Status = True) AndAlso x.fromCoinCode.ToLower = toCoin.CoinCode.ToLower)
#End Region

            Dim TE As New TransferEvent(toCoin, If(toCoin.isbbEthBlockchain, If(String.IsNullOrEmpty(T.txIDBB), T.txID, T.txIDBB), T.txID)) With {.RawTx = detail?.rawTx, .[To] = T.toAddress}
            Dim feeAmount As Decimal = 0
            Dim iaDT As DataTable = Nothing
#Region "Invest transactions procesing"
            If Wto IsNot Nothing AndAlso Wfrom IsNot Nothing AndAlso (Wto.typeID = GlobalStaffing.eAccountType.InterestWalet OrElse Wfrom.typeID = GlobalStaffing.eAccountType.InterestWalet) Then
                'interest account
                Dim pl As New List(Of SqlParameter)
                pl.Add(New SqlParameter("@customerID", CustomerID))
                pl.Add(New SqlParameter("@type", If(Wto.typeID = eAccountType.InterestWalet, eInvestTransactionType.Deposit, eInvestTransactionType.Withdrawal)))
                pl.Add(New SqlParameter("@parentTransactionID", T.id))
                iaDT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetInvestTransaction", pl.ToArray).ConfigureAwait(False)
                If iaDT.Rows.Count > 0 Then
                    If iaDT.Rows(0)("typeID") = eInvestTransactionType.Deposit Then
                        If iaDT.Rows(0)("confirmStatus") = eTransactionStatus.Complete Then
                            'forceTransfer = True ' coins now got from interest market into our interest account and ready to transfer. continue with transfer
                            If fromCoin.isbbEthBlockchain Then
                                Dim bb = New BBTransactionProcessor(Customer, T, reserveID, T.toAddress, FiatCode, T.fromAmount, True)
                                bb.RT.confirmStatus = eTransactionStatus.Complete
                                Await bb.RT.SaveAsync(CN).ConfigureAwait(False)
                                Dim status = Await bb.Process().ConfigureAwait(False)
                                If status = eTransactionStatus.Cancelled Then
                                    Await SaveErrorInTransaction(T, If(String.IsNullOrWhiteSpace(bb.LastError), "Unexpected error", bb.LastError))
                                End If
                                If status <> eTransactionStatus.Complete Then
                                    Return True
                                End If
                            End If

                            newConfirmStatus = eTransactionStatus.Complete
                            T.txID = iaDT.Rows(0)("txID").ToString()
                            TE.TxID = T.txID
                            pList.Add(New SqlParameter("@txID", T.txID))

                        ElseIf iaDT.Rows(0)("confirmStatus") = eTransactionStatus.Cancelled Then
                            pList.Add(New SqlParameter("@lastError", "Interest transaction cancelled."))
                            If fromCoin.isbbEthBlockchain Then
                                Dim bb = New BBTransactionProcessor(Customer, T, reserveID, T.toAddress, FiatCode, T.fromAmount, True)
                                Await bb.CancelRefund().ConfigureAwait(False)
                            End If
                            newConfirmStatus = eTransactionStatus.Cancelled
                        End If
                    Else  'withdrawal
                        If iaDT.Rows(0)("confirmStatus") = eTransactionStatus.Complete Then
                            'forceTransfer = True ' coins now got from interest market into our interest account and ready to transfer. continue with transfer
                            T.txID = iaDT.Rows(0)("txID").ToString()
                            TE.TxID = T.txID
                            TE.To = iaDT.Rows(0)("toWallet").ToString()
                            T.toAmount = iaDT.Rows(0)("withdrawAmount")
                            T.toAmountFiat = iaDT.Rows(0)("withdrawAmountFiat")
                            pList.Add(New SqlParameter("@txID", T.txID))
                            pList.Add(New SqlParameter("@toAmount", T.toAmount))
                            pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                            newConfirmStatus = eTransactionStatus.Complete

                        ElseIf iaDT.Rows(0)("confirmStatus") = eTransactionStatus.Cancelled Then
                            pList.Add(New SqlParameter("@lastError", "Interest transaction cancelled."))
                            newConfirmStatus = eTransactionStatus.Cancelled
                        End If
                    End If

                End If
#End Region
#Region "Direct transactions processing"
            Else
                Dim pk As String = Nothing
                If Not String.IsNullOrEmpty(detail?.privateKeyID) Then
                    pk = Await GlobalStaffing.Common.GetVaultStringAsync(detail.privateKeyID).ConfigureAwait(False)
                End If
                Dim confNeeded = If(T.type = eTransactionType.Consolidation OrElse TE.Coin.isDogeBlockchain, 1, -1)
                transactionStatusResult = Await GetTransactionStatusAsync(T, TE.TxID, pk, TE.Coin, confNeeded, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                newConfirmStatus = transactionStatusResult.Status
                If T.type = eTransactionType.VendorAutoPay AndAlso newConfirmStatus = eTransactionStatus.Cancelled Then
                    Dim d = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(TE.TxID, TE.Coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                    If d.blockNum > 0 AndAlso d.ConfirmStatus = eTransactionStatus.Cancelled Then
                        If TE.Coin.isBBNetwork Then
                            Await SaveTransactionDetailStatus(CN, eTransactionStatus.Cancelled, detail).ConfigureAwait(False)
                            newConfirmStatus = eTransactionStatus.Pending
                        Else
                            newConfirmStatus = eTransactionStatus.Processing
                            pList.Add(New SqlParameter("@lastError", "Cannot cancel this transaction. Need manual restart"))
                        End If
                    End If
                End If
            End If
#End Region
#Region "Find executed transaction in case it executed on adjuster"
            If newConfirmStatus = eTransactionStatus.Unknown OrElse newConfirmStatus = eTransactionStatus.Processing OrElse newConfirmStatus = eTransactionStatus.Cancelled Then
                Dim adjuster = New AdjustTransactionHandler
                adjuster.CoinList = Await CommonHandlerBase.GetCoinList.ConfigureAwait(False)
                detail = Await adjuster.FindExecutedTransaction(detail, T.Details).ConfigureAwait(False)
                If detail IsNot Nothing Then
                    pList.Add(New SqlParameter("@txID", detail.txID))
                    ' next line checks if we need to wait till adjuster issue next transaction when we see cancelled previous transaction or just cancel our transaction
                    If GlobalStaffingCrypto.Crypto.GetWaitAdjustCancelled(TE.Coin, CryptoExtDataHelper.CreateExtData(Customer)) AndAlso newConfirmStatus = eTransactionStatus.Cancelled Then newConfirmStatus = eTransactionStatus.Processing
                End If
                If newConfirmStatus <> eTransactionStatus.Cancelled Then newConfirmStatus = eTransactionStatus.Processing
            End If
#End Region
#Region "Mint coins if completed and destination is the same customer and BB wallet"
            If newConfirmStatus <> eTransactionStatus.Processing AndAlso newConfirmStatus <> eTransactionStatus.Pending Then
                If newConfirmStatus = eTransactionStatus.Complete AndAlso wal IsNot Nothing AndAlso wal.CustomerID = CustomerID AndAlso Not fromCoin.isbbEthBlockchain Then
                    Dim bbC = Coins.FindCoin(code, "BB")

                    Logger.Info("Step4 completed " & T.id.ToString, String.Join(", ", "requested mint BB: " & T.txID, wal.BBaddress, T.toAmount, bbC.CoinCode, bbC.Network))

                    Dim requestID = (TE.TxID & ":" & TE.To).ToLower
                    Dim bbRow = Await BBCoinProcessor.RequestMintCoin(requestID, CustomerID, bbC.CoinCode, wal.BBaddress, T.toAmount, T.txID, T.id)

                    Dim tmpWTo = If(Wto, New CustomerAccount With {.App = New CustomerApp With {.bbWallet = wal.BBaddress}})
                    Await AccountingMintCoin(bbRow, T.fromAmountFiat, bbC.CoinCode, T.toAmount, tmpWTo).ConfigureAwait(False)
                    'Else
                    '    Logger.Info("Step4 completed " & T.id.ToString, String.Join(", ", "skipped mint BB: " & newConfirmStatus, If(wal IsNot Nothing, "wal exists", "wal is null"), CustomerID, If(wal IsNot Nothing, wal.CustomerID, 0), fromCoin.CoinCode, fromCoin.Network))
                End If
                If detail IsNot Nothing Then
                    Await SaveTransactionDetailStatus(CN, newConfirmStatus, detail)
                End If
            End If
#End Region

            If T.fromCoinCode = T.toCoinCode OrElse fromCoin.bbCoinCode.ToLower = toCoin.CoinCode.ToLower Then
#Region "Actions for completed transactions"

                If T.type <> eTransactionType.ServiceFee AndAlso T.type <> eTransactionType.ServiceTax AndAlso newConfirmStatus = eTransactionStatus.Complete Then
                    Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(TE.TxID, TE.Coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
#Region "Calculate amounts"
                    If TE.Coin.IsNative Then
                        T.fromAmount = TE.Coin.AmountToDecimal(details.amount) / CDec(Math.Pow(10, TE.Coin.Decimals)) + FeeHelper.GetGasAmount(details, TE.Coin)
                        T.fromAmountFiat = Await CoinRates.ConvertAmountAsync(T.fromCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False)
                        pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                        pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                    ElseIf iaDT Is Nothing OrElse iaDT.Rows.Count = 0 OrElse iaDT.Rows(0)("typeID") = eInvestTransactionType.Deposit Then
#Region "Insert fees for transactions"
                        Dim gasUsedFiat As Decimal = Await FeeHelper.GetGasFiat(details, TE.Coin, FiatCode).ConfigureAwait(False)

                        feeAmount = Customer.TotalFee(Customer.eFee.Wallet, gasUsedFiat, T.fromAmountFiat).Amount
                        If T.type = eTransactionType.ServiceReplenish Then
                            Await InsertTransactionFeeAsync(T.id, 0, T.fromAmountFiat, T.fromAmountFiat - gasUsedFiat, eTransactrionFeeType.Gas, T.txID, 0).ConfigureAwait(False)
                            SessionBasket.AvailableFeeFunds(CustomerID) = Nothing
                            'ElseIf gasUsedFiat <> 0 OrElse feeAmount <> 0 Then
                            '    Await InsertTransactionFeeAsync(T.id, 0, -gasUsedFiat, feeAmount * -1, eTransactrionFeeType.Transaction, T.txID, 0).ConfigureAwait(False)
                        End If
#End Region
                    End If
                    resetCache = True
                    If pList.FirstOrDefault(Function(x) x.ParameterName = "@toAmount") Is Nothing Then
                        T.toAmount = TE.Coin.AmountToDecimal(details.amount) / CDec(Math.Pow(10, TE.Coin.Decimals))
                        T.toAmountFiat = Await CoinRates.ConvertAmountAsync(T.toCoinCode, FiatCode, T.toAmount).ConfigureAwait(False)
                        pList.Add(New SqlParameter("@toAmount", T.toAmount))
                        pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                    End If
#End Region
                ElseIf T.type = eTransactionType.ServiceFee AndAlso newConfirmStatus = eTransactionStatus.Complete Then
                    resetCache = True
                End If
#Region "Update completed transaction"
                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                If toCoin.isbbEthBlockchain Then
                    pList.Add(New SqlParameter("@txIDBB", TE.TxID))
                    pList.Add(New SqlParameter("@confirmStatusBB", newConfirmStatus))
                End If
                pList.Add(New SqlParameter("@confirmDate", Now))
                If newConfirmStatus = eTransactionStatus.Unknown Then
                    pList.Add(New SqlParameter("@lastError", "Unknown status. Transaction aborted"))
                ElseIf transactionStatusResult?.Status = eTransactionStatus.Processing Then
                    pList.Add(New SqlParameter("@lastError", $"Waiting: confirmations ({transactionStatusResult.ConfirmationCount} of {transactionStatusResult.neededConfirmations})"))
                End If
                'If T.type = eTransactionType.Transfer AndAlso newConfirmStatus = eTransactionStatus.Complete Then
                '    Dim toWallet = Wallets.FirstOrDefault(Function(x) x.address.ToLower = T.toAddress.ToLower AndAlso x.typeID = GlobalStaffing.eAccountType.InterestWalet)
                '    If toWallet IsNot Nothing Then
                '        Await InsertInvestTransaction(T, toWallet, eInvestTransactionType.Deposit).ConfigureAwait(False) ' deposit
                '    End If
                'End If
                Dim DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
#End Region
#Region "Remove gas from the wallet if this setting is active"
                If fromCoin.isEthBlockchain AndAlso (newConfirmStatus = eTransactionStatus.Complete OrElse newConfirmStatus = eTransactionStatus.Cancelled) AndAlso T.ActiveTransactions = 1 Then 'clear gas
                    Dim fromWallet = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
                    If fromWallet IsNot Nothing AndAlso (fromWallet.App.clearGas = eChoice.Yes OrElse fromWallet.App.clearGas = eChoice.Auto AndAlso CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice(Nothing)) <= EthGasPriceForClearGas) Then
                        Dim gasTxID = Await SendGasToReserve(ReplenishmentHandler.GetReplenishment(Me.Customer.themeURL, fromCoin), fromWallet.address, fromWallet.PrivateKey, fromWallet.SignerKey, fromWallet.PrivateKeyID, fromWallet.SignerKeyID, T.fromCoinCode, CustomerID, CN).ConfigureAwait(False)
                        If gasTxID <> "" AndAlso fromWallet.App.clearGas = eChoice.Yes Then
                            Dim gasUsedFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice(Nothing)) * GasMgr.GetGasMultiplier("ETH", "ETH")).ConfigureAwait(False)
                            Await InsertTransactionFeeAsync(T.id, 0, -gasUsedFiat, Customer.TotalFee(Customer.eFee.Wallet, gasUsedFiat, T.fromAmountFiat).Amount * -1, eTransactrionFeeType.Transaction, gasTxID, 0).ConfigureAwait(False)
                        End If
                    End If
                End If
#End Region
#Region "Actions for failed transactions"
                If newConfirmStatus = eTransactionStatus.Cancelled AndAlso T.confirmStatus <> eTransactionStatus.Cancelled Then
                    resetCache = True
                    If T.type = eTransactionType.VendorAutoPay Then
                        pList.Clear()
                        pList.Add(New SqlParameter("@id", T.ParentTxID))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                        pList.Add(New SqlParameter("@confirmDate", Now))
                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                    Else
                        If T.ParentTxID > 0 AndAlso T.type = eTransactionType.ServiceReplenish Then
                            Dim tempT As New Transaction With {.id = T.ParentTxID, .CustomerID = T.CustomerID}
                            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(tempT, "Fee replenishment transaction failed").ConfigureAwait(False)
                        End If
                        Await FakeRefund(T).ConfigureAwait(False)
                    End If
                End If
#End Region
            Else
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "Unreachable code location").ConfigureAwait(False)
            End If
#End Region
            If newConfirmStatus = eTransactionStatus.Complete Then
                Await AccountingStep4(T, fromCoin, Wfrom, feeAmount)
                Await CreateKdaFinalization(T)
            End If
#Region "Send transaction notification"

            If newConfirmStatus = eTransactionStatus.Cancelled OrElse newConfirmStatus = eTransactionStatus.Complete Then
                Try
                    If T.type <> eTransactionType.VendorAutoPay AndAlso SkipNotification(T) = False Then
                        Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
                        GlobalStaffing.Notifications.SendPaymentStatusNotification(Customer.themeURL, CustomerID, T.type, P?.ID, Wfrom?.appGroupID, Wto?.appGroupID, T.fromAmountFiat, newConfirmStatus)
                    End If
                Catch ex As Exception
                    Logger.Log("PendingTransactionHandler.runAsync ProcessStep4 customerID: " & CustomerID & " / tID: " & T.id, ex)
                End Try
            End If
#End Region
#Region "Clear cached balances to update actual values"
            If resetCache Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.fromAddress, T.fromCoinCode)
                If String.IsNullOrEmpty(T.toAddress) = False Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.toAddress, T.toCoinCode)
                End If
                If T.type = eTransactionType.ServiceFee OrElse T.type = eTransactionType.ServiceReplenish Then
                    GlobalStaffing.SessionBasket.AvailableFeeFunds(CustomerID) = Nothing
                End If
            End If
#End Region
            Return (newConfirmStatus = eTransactionStatus.Complete)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function GetTransactionStatusAsync(T As Transaction, txID As String, pk As String, coin As CryptoCoin, confNeeded As Integer, extData As ExtData) As Task(Of GlobalStaffingCrypto.Crypto.TransactionStatusResult)
        Dim detail = T.Details.FirstOrDefault(Function(x) x.txID = txID)
        Dim TE = New TransferEvent(coin, txID) With {.RawTx = detail?.rawTx, .[To] = detail?.toWallet}
        Dim status = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, pk, coin, confNeeded, extData).ConfigureAwait(False)
        If status.Status <> eTransactionStatus.Cancelled Then Return status
        Dim det = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(TE.TxID, TE.Coin, extData).ConfigureAwait(False)
        If det.blockNum > 0 AndAlso det.ConfirmStatus = eTransactionStatus.Cancelled Then Return status
        Return New GlobalStaffingCrypto.Crypto.TransactionStatusResult(eTransactionStatus.Unknown, confNeeded)
        'For Each D In T.Details.Where(Function(x) x.txID.ToLower <> txID.ToLower AndAlso x.Network.ToLower = detail.Network.ToLower AndAlso x.fromWallet.ToLower = detail.fromWallet.ToLower AndAlso x.toWallet.ToLower = detail.toWallet.ToLower AndAlso x.fromCoinCode = detail.fromCoinCode).ToList
        '    TE = New TransferEvent(coin, D.txID) With {.RawTx = D.rawTx, .[To] = D.toWallet}
        '    Dim status2 = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, pk, coin, confNeeded, extData).ConfigureAwait(False)
        '    If status2.Status <> eTransactionStatus.Cancelled Then Return status2
        'Next
        Return status
    End Function

    Public Shared Async Function SaveTransactionDetailStatus(CN As SqlConnection, newConfirmStatus As eTransactionStatus, detail As TransactionDetail) As Task
        If detail IsNot Nothing And newConfirmStatus > eTransactionStatus.Unknown Then
            Dim pDetail As New List(Of SqlParameter)

            If newConfirmStatus = eTransactionStatus.Complete Then
                Dim coin = (Await CommonHandlerBase.GetCoinList().ConfigureAwait(False)).FirstOrDefault(Function(x) x.CoinCode.ToLower = detail.fromCoinCode.ToLower AndAlso x.Network.ToLower() = detail.Network.ToLower())
                If coin Is Nothing AndAlso detail.fromCoinCode.ToLower = "eth" AndAlso detail.Network.ToLower = "bb" Then
                    coin = bbEth.bbethcoin
                End If

                Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(detail.txID, coin, CryptoExtDataHelper.CreateExtData(detail)).ConfigureAwait(False)
                If details Is Nothing Then
                    Return
                End If

                If detail.Network.ToLower <> "bb" Then
                    Dim gasUsed = FeeHelper.GetGasAmount(details, coin)
                    Dim gasCoinCode = If(details.GasCoinCode, coin.NativeCoinCode)
                    Dim gasUsedFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(gasCoinCode, detail.FiatCode, gasUsed).ConfigureAwait(False)
                    detail.GasFiat = gasUsedFiat
                    detail.GasUsed = gasUsed
                    pDetail.Add(New SqlParameter("@gasUsed", gasUsed))
                    pDetail.Add(New SqlParameter("@gasFiat", gasUsedFiat))
                End If
                detail.BlockNumber = CULng(details.blockNum)
            End If

            pDetail.Add(New SqlParameter("@txID", detail.txID))
            pDetail.Add(New SqlParameter("@id", detail.id))
            pDetail.Add(New SqlParameter("@status", If(newConfirmStatus = eTransactionStatus.Cancelled, eTransactionStatus.Pending, eTransactionStatus.Complete)))
            If detail.BlockNumber > 0 Then pDetail.Add(New SqlParameter("@blockNumber", CLng(detail.BlockNumber)))
            pDetail.Add(New SqlParameter("@updateOnly", 1))

            Dim dtDetails = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveTransactionDetail", pDetail.ToArray).ConfigureAwait(False)

            If newConfirmStatus = eTransactionStatus.Complete Then detail.Status = True
            If newConfirmStatus = eTransactionStatus.Cancelled Then detail.Status = False
        End If
    End Function

    Private Async Function GetIntermediateTransaction(transactionID As Integer) As Task(Of DataTable)
        SubTask.Enter("GetIntermediateTransaction")
        Try
            Return Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateTransaction", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@parentTransactionID", transactionID), New SqlParameter("@getall", 1)}).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function GetIntermediateProfile(profileID As Integer) As Task(Of DataTable)
        SubTask.Enter("GetIntermediateProfile")
        Try
            Return Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateProfile", New SqlParameter() {New SqlParameter("@id", profileID)}).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function GetIntermediateProfileObject(profileID As Integer) As Task(Of IntermediateProfile)
        Dim dt = Await GetIntermediateProfile(profileID).ConfigureAwait(False)
        Return New IntermediateProfile(dt.Rows(0))
    End Function

    Protected Friend Async Function ProcessStep5(T As Transaction) As Task(Of Boolean)
        SubTask.Enter("ProcessStep5")
        Try
            Dim transactionStatusResult As GlobalStaffingCrypto.Crypto.TransactionStatusResult = Nothing
            Dim Wfrom = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
            Dim Wto = FindWallet(T.toAddress, T.toCoinCode, T.Network)

            If Wfrom IsNot Nothing Then T.fromWallet = Wfrom

            'intermidiate ready.  start collecting reserves
            Dim resetCache As Boolean = False
            Dim coin = Coins.FindCoin(T.fromCoinCode, Wfrom.network)
            If coin.isbbEthBlockchain Then
                coin = Coins.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = coin.CoinCode.ToLower)
            End If
            Dim pList As New List(Of SqlParameter)
            Dim info = Await FindIntermediateProfile(T).ConfigureAwait(False)

            Dim details = T.Details.LastOrDefault(Function(x) x.isGas = False AndAlso (x.Status.HasValue = False OrElse x.Status = True))
            Dim TE As New TransferEvent(coin, If(details IsNot Nothing, details.txID, info.it.txID)) With {.RawTx = details?.rawTx}
            Dim pk As String = Nothing
            If Not String.IsNullOrEmpty(details?.privateKeyID) Then
                pk = Await GlobalStaffing.Common.GetVaultStringAsync(details.privateKeyID).ConfigureAwait(False)
            End If

            Dim newConfirmStatus As eTransactionStatus
            transactionStatusResult = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, pk, coin, 1, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            newConfirmStatus = transactionStatusResult.Status
            Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)

            If newConfirmStatus = eTransactionStatus.Unknown OrElse newConfirmStatus = eTransactionStatus.Cancelled Then
                Dim adjuster = New AdjustTransactionHandler
                adjuster.CoinList = Await CommonHandlerBase.GetCoinList.ConfigureAwait(False)
                details = Await adjuster.FindExecutedTransaction(details, T.Details).ConfigureAwait(False)
                If details IsNot Nothing Then
                    TE = New TransferEvent(coin, details.txID) With {.RawTx = details.rawTx}
                    If Not String.IsNullOrEmpty(details?.privateKeyID) Then
                        pk = Await GlobalStaffing.Common.GetVaultStringAsync(details.privateKeyID).ConfigureAwait(False)
                    End If
                    transactionStatusResult = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, pk, coin, 1, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                    newConfirmStatus = transactionStatusResult.Status
                End If
            End If

            If newConfirmStatus <> eTransactionStatus.Processing Then
                Dim detail = T.Details.LastOrDefault(Function(x) String.Compare(x.txID, TE.TxID, True) = 0)
                If detail Is Nothing Then

                End If
                Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, If(newConfirmStatus = eTransactionStatus.Cancelled, eTransactionStatus.Pending, eTransactionStatus.Complete), detail).ConfigureAwait(False)
            End If

            Dim skipFakeRefund As Boolean = False

            If newConfirmStatus = eTransactionStatus.Processing Then
                Await SaveErrorInTransaction(T, $"Waiting: intermediate confirmations ({transactionStatusResult.ConfirmationCount} of {transactionStatusResult.neededConfirmations})").ConfigureAwait(False)
                newConfirmStatus = eTransactionStatus.ProcessingInt
            ElseIf newConfirmStatus = eTransactionStatus.Cancelled Then
                'fake refund will be done later
            ElseIf newConfirmStatus = eTransactionStatus.Complete Then
                resetCache = True
                Dim txdetails = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(TE.TxID, coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                Dim gasUsedFiat As Decimal = Await FeeHelper.GetGasFiat(txdetails, coin, FiatCode).ConfigureAwait(False)
                Dim intermediateAmount = coin.AmountToDecimal(txdetails.amount) / CDec(Math.Pow(10, coin.Decimals))

                If coin.IsNative Then
                    T.fromAmount = intermediateAmount + FeeHelper.GetGasAmount(txdetails, coin)
                    pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                    'Else
                    '    Await InsertTransactionFeeAsync(T.id, 0, -gasUsedFiat, -gasUsedFiat, eTransactrionFeeType.Transaction, TE.TxID, 0).ConfigureAwait(False)
                End If

                If (T.cancelBy > 0 OrElse SessionBasket.TransactionCancelPending(T.id)) AndAlso info IsNot Nothing Then
                    If info.ip IsNot Nothing Then
                        Await Refund(T, coin, info.ip).ConfigureAwait(False)
                    Else
                        Await Refund(T, coin, info.wallet, intermediateAmount).ConfigureAwait(False)
                    End If
                    pList.Add(New SqlParameter("@lastError", "Transaction was cancelled by user"))
                    newConfirmStatus = eTransactionStatus.Cancelled
                    skipFakeRefund = True
                Else
                    If info?.it IsNot Nothing AndAlso (info?.ip IsNot Nothing OrElse info.it.TransactionType = IntermediateTransaction.eIntermediateTransactionType.DeFi) Then

                        Dim pLst As New List(Of SqlParameter)
                        pLst.Add(New SqlParameter("@customerID", CustomerID))
                        pLst.Add(New SqlParameter("@id", info.it.ID))
                        pLst.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                        Dim dtsave = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pLst.ToArray).ConfigureAwait(False)
                        T.IntermediateInfo.it.confirmStatus = eTransactionStatus.Complete
                    End If
                    newConfirmStatus = eTransactionStatus.Step6
                End If
            Else
                Throw New Exception("unexpected transaction status: " & newConfirmStatus & ". id:" & T.id)
            End If

            If newConfirmStatus = eTransactionStatus.Complete Then
                Throw New Exception("unexpected Complete status, step5. id:" & T.id)
            End If

            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            Dim DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
            If newConfirmStatus = eTransactionStatus.Cancelled AndAlso skipFakeRefund = False Then
                Await FakeRefund(T).ConfigureAwait(False)
                resetCache = True
            End If

            If newConfirmStatus = eTransactionStatus.Cancelled Then
                Try
                    GlobalStaffing.Notifications.SendPaymentStatusNotification(Customer.themeURL, CustomerID, T.type, P?.ID, Wfrom?.appGroupID, Wto?.appGroupID, T.fromAmountFiat, newConfirmStatus)
                Catch ex As Exception
                    Logger.Log("PendingTransactionHandler.runAsync ProcessStep5 customerID: " & CustomerID & " / tID: " & T.id, ex)
                End Try
            End If

            If resetCache Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.fromAddress, T.fromCoinCode)
                If String.IsNullOrEmpty(T.toAddress) = False Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.toAddress, T.toCoinCode)
                End If
            End If
            Return (newConfirmStatus = eTransactionStatus.Step6)
        Finally
            SubTask.Exit()
        End Try
    End Function


    Public Async Function Refund(T As Transaction, coin As CryptoCoin, rw As ReserveWallet, Optional refundAmount As Decimal = 0) As Task
        SubTask.Enter("Refund")
        Try
            Dim tList = Await Biz.Services.ServiceFactory.GetTransactionsService().FindTransactionsByParentId(T.id).ConfigureAwait(False)
            Dim existingTx = tList.FirstOrDefault(Function(x) x.type = eTransactionType.Refund AndAlso x.ParentTxID = T.id)
            If existingTx IsNot Nothing Then Return

            Dim refundAddress As String
            If Not String.IsNullOrEmpty(T.fromWalletBB) Then
                Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(reserveID).ConfigureAwait(False)
                refundAddress = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = coin.CoinCode.ToLower AndAlso
                                             x.network.ToLower = coin.Network.ToLower AndAlso
                                             x.Preferred > 0)?.address
            Else
                Dim info = Await FindIntermediateProfile(T).ConfigureAwait(False)
                Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(info.it.txID, coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                refundAddress = details.From
            End If
            If String.IsNullOrEmpty(refundAddress) Then Return ' we maybe need manual refund here
            If refundAmount = 0 Then refundAmount = T.fromAmount

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@fromWallet", rw.address))
            pList.Add(New SqlParameter("@toWallet", T.fromAddress))
            pList.Add(New SqlParameter("@fromCoinCode", T.toCoinCode))
            pList.Add(New SqlParameter("@toCoinCode", coin.CoinCode))
            pList.Add(New SqlParameter("@fromAmount", T.toAmount))
            pList.Add(New SqlParameter("@toAmount", T.fromAmount))
            pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
            pList.Add(New SqlParameter("@toAmountFiat", T.fromAmountFiat))
            pList.Add(New SqlParameter("@type", eTransactionType.Refund))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Unknown))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@parentTransactionID", T.id))
            pList.Add(New SqlParameter("@destinationProfileID", T.profileID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@fromNetwork", T.Network))
            pList.Add(New SqlParameter("@network", coin.Network))

            Dim dt As DataTable = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
            ClearAnnouncementCache(CustomerID)

            GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.fromAddress, T.fromCoinCode)
            If String.IsNullOrEmpty(T.toAddress) = False Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.toAddress, T.toCoinCode)
            End If

            Dim tID = CInt(dt.Rows(0)("id"))
            If tID > 0 Then
                Dim txID = dt.Rows(0)("txID").ToString
                If txID = "" Then
                    If Not String.IsNullOrEmpty(T.txIDBB) AndAlso T.confirmStatusBB = eTransactionStatus.Complete Then
                        Dim bbCoin = Coins.FindCoin(coin.bbCoinCode, "BB")
                        If bbCoin IsNot Nothing Then
                            Dim W = Wallets.FirstOrDefault(Function(x) x.address = T.fromAddress)
                            Dim mintAddress = If(W IsNot Nothing, W.bbAddress, T.fromWalletBB)

                            Dim requestID = "RefundBB" & tID
                            Await BBCoinProcessor.RequestMintCoin(requestID, T.CustomerID, bbCoin.CoinCode, mintAddress, T.fromAmount, T.txID, tID)
                        End If
                    End If
                    Dim rT As New Transaction With {.id = tID, .Details = New List(Of TransactionDetail)}
                    Await ReplenishmentHandler.ReplenishGasIfNeeded(Customer.themeURL, T, 0, 0, 0, GetReplenishmentConfig(eReplenishmentType.Intermediate, wallet:=Nothing), rw.address, FiatCode, 0, coin, rw.address, True).ConfigureAwait(False)
                    Dim te = Await SendAsync(CN, rT, 0, 0, 0, rw.address, rw.PrivateKey, Nothing, rw.privateKeyID, Nothing, refundAddress, coin, refundAmount * CDec(Math.Pow(10, coin.Decimals)), Nothing, Nothing, False).ConfigureAwait(False)
                    If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on Refund in SendAsync", te?.LastError)

                    If Not String.IsNullOrEmpty(te.TxID) Then
                        pList.Clear()
                        pList.Add(New SqlParameter("@id", dt.Rows(0).Item("id")))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@txID", te.TxID))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                        pList.Add(New SqlParameter("@confirmDate", Now))

                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                    End If
                Else
                    Throw New Exception("Error on Refund - Transaction stuck id: " & tID & " txID: " & txID)
                End If
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Async Function Refund(T As Transaction, coin As CryptoCoin, ip As IntermediateProfile) As Task
        SubTask.Enter("Refund")
        Try
            Dim tList = Await Biz.Services.ServiceFactory.GetTransactionsService().FindTransactionsByParentId(T.id).ConfigureAwait(False)
            Dim existingTx = tList.FirstOrDefault(Function(x) x.type = eTransactionType.Refund AndAlso x.ParentTxID = T.id)
            If existingTx IsNot Nothing Then Return

            Dim refundAddress As String = T.fromAddress
            If IncomingAddress.ToLower = refundAddress.ToLower AndAlso (ServiceFee > 0 OrElse TaxFee > 0) Then
                If coin.isEthBlockchain Then
                    refundAddress = RefundWallet
                End If
            End If
            'If ip IsNot Nothing AndAlso ((coin.isEthBlockchain AndAlso Not String.IsNullOrEmpty(RefundWallet) AndAlso GlobalStaffing.Common.isValidCoinAddress(coin.CoinCode, RefundWallet)) OrElse (coin.isBtcBlockchain AndAlso Not String.IsNullOrEmpty(RefundWalletBTC) AndAlso GlobalStaffing.Common.isValidCoinAddress(coin.CoinCode, RefundWalletBTC))) Then
            If ip IsNot Nothing AndAlso ((coin.isEthBlockchain AndAlso Not String.IsNullOrEmpty(refundAddress) AndAlso GlobalStaffing.Common.isValidCoinAddress(coin.CoinCode, refundAddress)) OrElse coin.isBtcBlockchain) Then
                Dim pList As New List(Of SqlParameter)
                pList.Add(New SqlParameter("@id", -1))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@fromWallet", If(coin.isBtcBlockchain, ip.entryWalletBTC, ip.entryWallet)))
                pList.Add(New SqlParameter("@toWallet", refundAddress))
                pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
                pList.Add(New SqlParameter("@toCoinCode", coin.CoinCode))
                pList.Add(New SqlParameter("@fromAmount", T.toAmount))
                pList.Add(New SqlParameter("@toAmount", T.fromAmount))
                pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                pList.Add(New SqlParameter("@toAmountFiat", T.fromAmountFiat))
                'pList.Add(New SqlParameter("@txID", t.TxID))
                pList.Add(New SqlParameter("@type", eTransactionType.Refund))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Unknown))
                pList.Add(New SqlParameter("@confirmDate", Now))
                pList.Add(New SqlParameter("@parentTransactionID", T.id))
                pList.Add(New SqlParameter("@destinationProfileID", T.profileID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@fromNetwork", coin.Network))
                pList.Add(New SqlParameter("@network", coin.Network))

                Dim dt As DataTable = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                ClearAnnouncementCache(CustomerID)
                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.fromAddress, T.fromCoinCode)
                If String.IsNullOrEmpty(T.toAddress) = False Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.toAddress, T.toCoinCode)
                End If

                Dim tID = CInt(dt.Rows(0)("id"))
                If tID > 0 Then
                    Dim txID = dt.Rows(0)("txID").ToString
                    If txID = "" Then
                        If Not String.IsNullOrEmpty(T.txIDBB) AndAlso T.confirmStatusBB = eTransactionStatus.Complete Then
                            Dim bbCoin = Coins.FindCoin(coin.bbCoinCode, "BB")
                            If bbCoin IsNot Nothing Then
                                Dim W = Wallets.FirstOrDefault(Function(x) x.address = T.fromAddress)
                                Dim mintAddress = If(W IsNot Nothing, W.bbAddress, T.fromWalletBB)

                                Dim requestID = "RefundBB" & T.id
                                Await BBCoinProcessor.RequestMintCoin(requestID, T.CustomerID, bbCoin.CoinCode, mintAddress, T.fromAmount, T.txID, T.id)
                            End If
                        End If
                        Dim rT As New Transaction With {.id = tID, .Details = New List(Of TransactionDetail)}
                        Await ReplenishmentHandler.ReplenishGasIfNeeded(Customer.themeURL, T, 0, 0, 0, GetReplenishmentConfig(eReplenishmentType.Intermediate, wallet:=Nothing), If(coin.isBtcBlockchain, ip.entryWalletBTC, ip.entryWallet), FiatCode, 0, coin, If(coin.isBtcBlockchain, ip.entryWalletBTC, ip.entryWallet), True).ConfigureAwait(False)
                        Dim te = Await SendAsync(CN, rT, 0, 0, 0, If(coin.isBtcBlockchain, ip.entryWalletBTC, ip.entryWallet), If(coin.isBtcBlockchain, ip.privateKeyBTC, ip.privateKey), Nothing, If(coin.isBtcBlockchain, ip.privateKeyIDBTC, ip.privateKeyID), Nothing, refundAddress, coin, T.fromAmount * CDec(Math.Pow(10, coin.Decimals)), Nothing, Nothing, False).ConfigureAwait(False)
                        If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on Refund in SendAsync", te?.LastError)

                        If Not String.IsNullOrEmpty(te.TxID) Then
                            pList.Clear()
                            pList.Add(New SqlParameter("@id", dt.Rows(0).Item("id")))
                            pList.Add(New SqlParameter("@customerID", CustomerID))
                            pList.Add(New SqlParameter("@txID", te.TxID))
                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Unknown))
                            pList.Add(New SqlParameter("@confirmDate", Now))

                            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                        End If
                    Else
                        Throw New Exception("Error on Refund - Transaction stuck id: " & tID & " txID: " & txID)
                    End If
                End If
            End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Shared Sub ClearAnnouncementCache(CustomerID As Integer)

        'SubTask.Enter("ClearAnnouncementCache")
        Try
            Dim key As String = "AnnouncedRefund" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(GlobalStaffing.SessionBasket.CacheName)
            cache.Remove(key)
        Finally
            'SubTask.Exit()
        End Try
    End Sub

    Private Async Function InsertInvestTransaction(T As Transaction, Wallet As CustomerAccount, typeID As eInvestTransactionType) As Task
        SubTask.Enter("InsertInvestTransaction")
        Try
            Dim pList As New List(Of SqlParameter)
            Dim depositFrom = Wallet.address

            If typeID = eInvestTransactionType.Deposit AndAlso Not String.IsNullOrEmpty(T.fromWalletBB) Then
                Dim bp As New BBTransactionProcessor(Customer, T, reserveID, T.toAddress, FiatCode, T.fromAmount)
                bp.SendReserves = False
                Dim status = Await bp.Process().ConfigureAwait(False) ' 1) allocate reserves, setup RT, start bb transaction
                For i = 0 To 20 ' waiting up to 10 seconds
                    If status = eTransactionStatus.Processing Then
                        Await Task.Delay(500)
                        status = Await bp.Process().ConfigureAwait(False) ' 2) wait completion bb transaction
                    End If
                Next

                If status = eTransactionStatus.Cancelled Then
                    Await SaveErrorInTransaction(T, If(String.IsNullOrWhiteSpace(bp.LastError), "Unexpected error", bp.LastError))
                End If
                If status <> eTransactionStatus.Complete Then
                    Throw New Exception("Failed to start BB transaction")
                End If
                depositFrom = bp.RT.fromWallet
            End If

            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            'pList.Add(New SqlParameter("@appID", Wallet.appID))
            pList.Add(New SqlParameter("@accountID", Wallet.ID))
            pList.Add(New SqlParameter("@parentTransactionID", T.id))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
            pList.Add(New SqlParameter("@confirmDate", Now))

            pList.Add(New SqlParameter("@typeID", typeID)) ' 1 = deposit to interest account, 2 = withdraw from interest account
            pList.Add(New SqlParameter("@userID", DBNull.Value))
            If typeID = eInvestTransactionType.Deposit Then
                pList.Add(New SqlParameter("@coinCode", T.toCoinCode))
                pList.Add(New SqlParameter("@amount", T.toAmount))
                pList.Add(New SqlParameter("@amountFiat", T.toAmountFiat))
                pList.Add(New SqlParameter("@fromWallet", depositFrom))
                pList.Add(New SqlParameter("@toWallet", Wallet.address))
            ElseIf typeID = eInvestTransactionType.Withdrawal Then
                pList.Add(New SqlParameter("@amount", T.fromAmount))
                pList.Add(New SqlParameter("@amountFiat", T.fromAmountFiat))
                pList.Add(New SqlParameter("@coinCode", T.fromCoinCode))
                pList.Add(New SqlParameter("@fromWallet", Wallet.address))
                Dim toWallet = T.toAddress
                If Not String.IsNullOrEmpty(T.toWalletBB) Then
                    Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(reserveID).ConfigureAwait(False)
                    Dim rwallet = ReservePoolMgr.GetPoolConsolidationWallet(pool, T.toCoinCode, T.Network)
                    If rwallet IsNot Nothing Then
                        toWallet = rwallet.address
                    End If
                End If

                pList.Add(New SqlParameter("@toWallet", toWallet))
            End If
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveInvestTransaction", pList.ToArray()).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Async Function InsertTransactionFeeAsync(transactionID As Integer, userID As Integer, realAmount As Decimal, filedAmount As Decimal, typeID As eTransactrionFeeType, txID As String, taskID As Integer) As Task(Of Integer)
        SubTask.Enter("InsertTransactionFeeAsync")
        Try
            Return Await InsertTransactionFeeAsync(CustomerID, transactionID, userID, realAmount, filedAmount, typeID, txID, taskID, 0).ConfigureAwait(False)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Shared Async Function InsertTransactionFeeAsync(CustomerID As Integer, transactionID As Integer, userID As Integer, realAmount As Decimal, filedAmount As Decimal, typeID As eTransactrionFeeType, txID As String, taskID As Integer, appGroupID As Integer) As Task(Of Integer)
        Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

        Dim pList As New List(Of SqlParameter)
        If transactionID > 0 Then pList.Add(New SqlParameter("@transactionID", transactionID))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        If userID > 0 Then pList.Add(New SqlParameter("@userID", userID))
        pList.Add(New SqlParameter("@amount", Math.Floor(filedAmount * 100) / 100))
        pList.Add(New SqlParameter("@spent", realAmount))
        pList.Add(New SqlParameter("@typeID", typeID))
        If Not String.IsNullOrEmpty(txID) Then pList.Add(New SqlParameter("@txID", txID))
        If taskID > 0 Then pList.Add(New SqlParameter("@taskID", taskID))
        If appGroupID > 0 Then pList.Add(New SqlParameter("@appGroupID", appGroupID))
        Dim DT As DataTable = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spInsertTransactionFee", pList.ToArray).ConfigureAwait(False)

        GlobalStaffing.SessionBasket.AvailableFeeFunds(CustomerID) = Nothing

        Return DT.Rows(0).Item("id")
    End Function

    Friend Shared Async Function InsertTransactionFeeDetailsAsync(feeID As Integer, T As Transaction, ReserveID As Integer, fiatGrossAmount As Decimal, Fees As IEnumerable(Of ExchangeService.Fee), Optional isDeFiPoolSpread As Boolean = False, Optional isBB As Boolean = False) As Task
        If Fees Is Nothing Then
            Return
        End If

        'SubTask.Enter("InsertTransactionFeeDetailsAsync")
        'Try
        Dim list As ExchangeService.Fee()
        Dim CN As SqlConnection = Nothing
        Dim pList As List(Of SqlParameter)


        For Each type As ExchangeService.FeeType In [Enum].GetValues(GetType(ExchangeService.FeeType))
            'for consolidation transactions record all fees even if fee was included into native coin transaction (skip fake negative)
            list = Fees.Where(Function(x) x.FeeType = type AndAlso (T.type <> eTransactionType.Consolidation OrElse x.Coin IsNot Nothing)).ToArray
            If list.Count > 0 Then
                If CN Is Nothing Then
                    CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                End If
                Dim amount As Decimal = list.Sum(Function(x) x.AmountUSD)
                If type = ExchangeService.FeeType.TESSystem Then
                    For Each fee In list
                        Await SaveSpreadBook(T.id, T.exchangeTicketID, T.ThemeId, ReserveID, CN, fee.Coin, fee.AmountCoin, fee.AmountUSD, fee.ExchangeAccountId, If(isBB AndAlso isDeFiPoolSpread, eSpreadBookEntryType.Income, If(isDeFiPoolSpread, eSpreadBookEntryType.DeFiPending, eSpreadBookEntryType.Pending))).ConfigureAwait(False)
                    Next
                Else
                    If type = ExchangeService.FeeType.ReplenishmentWithdrawal Then
                        If fiatGrossAmount >= 3000 Then '3000 is withdrawal trigger set in Anton's service
                            'do nothing 
                        Else
                            amount = amount / 3000 * fiatGrossAmount
                        End If
                        'ElseIf type = ExchangeService.FeeType.Withdrawal AndAlso Direction = eTransferDirection.Sending Then
                        '    Continue For 'sender is not paying for the loss of receiver
                    End If

                End If
                pList = New List(Of SqlParameter)
                pList.Add(New SqlParameter("@feeID", feeID))
                pList.Add(New SqlParameter("@transactionID", T.id))
                pList.Add(New SqlParameter("@customerID", T.CustomerID))
                pList.Add(New SqlParameter("@typeID", CInt(type)))
                pList.Add(New SqlParameter("@amount", -Math.Floor(amount * 10000) / 10000))

                Await GlobalStaffing.DB.ExecuteAsync(CN, "spInsertTransactionFeeDetail", pList.ToArray).ConfigureAwait(False)
            End If
        Next
        'Finally
        '    SubTask.Exit()
        'End Try
    End Function

    Public Shared Async Function SaveSpreadBook(transactionID As Integer, exchangeTaskID As Integer, themeID As Integer, reserveID As Integer, CN As SqlConnection, coin As String, amountCoin As Decimal, amountUsd As Decimal, ExchangeAccountId As Integer, Optional entryType As eSpreadBookEntryType = eSpreadBookEntryType.Pending) As Task
        Dim pList As List(Of SqlParameter) = New List(Of SqlParameter)
        pList.Add(New SqlParameter("@entryType", entryType))
        pList.Add(New SqlParameter("@transactionID", transactionID))
        pList.Add(New SqlParameter("@coinCode", coin))
        pList.Add(New SqlParameter("@coinAmount", amountCoin))
        pList.Add(New SqlParameter("@fiatAmount", amountUsd))
        pList.Add(New SqlParameter("@exchangeAccountID", ExchangeAccountId))
        pList.Add(New SqlParameter("@exchangeTaskID", exchangeTaskID))
        pList.Add(New SqlParameter("@themeID", themeID))
        pList.Add(New SqlParameter("@reserveID", reserveID))
        Await GlobalStaffing.DB.ExecuteAsync(CN, "spSaveSpreadBook", pList.ToArray).ConfigureAwait(False)
    End Function

    Public Shared Async Function FakeRefund(parentID As Integer) As Task
        'SubTask.Enter("FakeRefund(Integer)")
        Try
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@parentTransactionID", parentID))
            Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveFakeRefund", pList.ToArray).ConfigureAwait(False)
        Finally
            'SubTask.Exit()
        End Try
    End Function
    Public Shared Async Function FakeRefund(T As GlobalStaffing.Transaction) As Task
        'SubTask.Enter("FakeRefund(Transaction)")
        Try
            Await FakeRefund(T.id).ConfigureAwait(False)
        Finally
            'SubTask.Exit()
        End Try
    End Function

    'Private Function SelectReserveWallets(fromCoinCode As String, reserveAmount As Decimal, transactionID As Integer) As IEnumerable(Of ReserveWallet)
    '    Dim pool = ReserveHandler.ReservePools.FirstOrDefault(Function(x) x.ID = reserveID)
    '    If pool Is Nothing Then Return Nothing
    '    SyncLock pool
    '        Dim w = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = fromCoinCode.ToLower AndAlso x.Balance = reserveAmount AndAlso (x.LockedFor = 0 OrElse x.LockedFor = transactionID))
    '        If w IsNot Nothing Then
    '            w.LockedFor = transactionID
    '            Return New ReserveWallet() {w}
    '        End If
    '        Dim list As New List(Of ReserveWallet)
    '        Dim amount As Decimal = 0
    '        For Each w In pool.Wallets.Where(Function(x) x.coinCode.ToLower = fromCoinCode.ToLower AndAlso (x.LockedFor = 0 OrElse x.LockedFor = transactionID) AndAlso x.Balance > 0).OrderBy(Function(x) x.Balance)
    '            w.LockedFor = transactionID
    '            list.Add(w)
    '            amount += w.Balance
    '            If amount >= reserveAmount Then Return list
    '        Next

    '    End SyncLock
    '    Return Nothing
    'End Function

    Private Async Function FindIntermediateProfile(T As Transaction) As Task(Of IntermediateInfo)
        SubTask.Enter("FindIntermediateProfile")
        Try
            If (T.IntermediateInfo?.it IsNot Nothing AndAlso T.IntermediateInfo?.wallet IsNot Nothing AndAlso Not String.IsNullOrEmpty(T.IntermediateInfo?.wallet.privateKeyID)) Then ' we believe that intermediate transaction has already be filled in
                Return T.IntermediateInfo
            End If
            Dim ret As New IntermediateInfo
            Dim dtit = Await GetIntermediateTransaction(T.id).ConfigureAwait(False)
            ret.it = Nothing
            Dim dtip As DataTable = Nothing
            ret.ip = Nothing
            ret.wallet = Nothing
            If dtit.Rows.Count > 0 Then
                ret.it = New IntermediateTransaction(dtit.Select().Last)
                If ret.it.TransactionType <> IntermediateTransaction.eIntermediateTransactionType.DeFi Then
                    dtip = Await GetIntermediateProfile(ret.it.intermediateProfileID).ConfigureAwait(False)
                    If dtip.Rows.Count > 0 Then
                        ret.ip = New IntermediateProfile(dtip.Rows(0))
                        ret.wallet = New ReserveWallet() With {.address = If(T.fromCoinCode.ToLower = "btc", ret.ip.entryWalletBTC, ret.ip.entryWallet), .privateKeyID = If(T.fromCoinCode.ToLower = "btc", ret.ip.privateKeyIDBTC, ret.ip.privateKeyID)}
                    Else
                        ret.it.confirmStatus = eTransactionStatus.Cancelled
                    End If
                Else ' DeFi
                    Dim wallet = ret.it.intermediateWallet.ToLower
                    If String.IsNullOrEmpty(wallet) Then
                        Dim det = T.Details.FirstOrDefault(Function(x) x.intermediateID = ret.it.ID AndAlso x.Status = True AndAlso x.fromCoinCode.ToLower = T.fromCoinCode.ToLower AndAlso x.isGas = False)
                        If det Is Nothing Then
                            Dim dtr = Await ReservePoolMgr.GetReserveTransactions(T.id).ConfigureAwait(False)
                            det = T.Details.FirstOrDefault(Function(x) x.reserveID = dtr.Last.id)
                        End If
                        If det IsNot Nothing Then
                            wallet = det.toWallet.ToLower
                        End If
                    End If
                    Dim Wfrom = FindWallet(Customer, T.fromAddress, T.fromCoinCode, T.fromNetwork)
                    If Wfrom IsNot Nothing AndAlso Not String.IsNullOrEmpty(Wfrom.App.IntermediatePKID) AndAlso wallet = Wfrom.App.IntermediateWallet.ToLower Then
                        ret.wallet = New ReserveWallet With {
                            .address = Wfrom.App.IntermediateWallet,
                            .DeFi = True,
                            .coinCode = T.fromCoinCode,
                            .ID = 0,
                            .network = T.fromNetwork,
                            .privateKeyID = Wfrom.App.IntermediatePKID,
                            .reserveID = 0
                        }
                    End If
                    If ret.wallet Is Nothing Then
                        Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(reserveID).ConfigureAwait(False)
                        ret.wallet = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = T.fromCoinCode.ToLower AndAlso x.network.ToLower = T.fromNetwork.ToLower AndAlso If(Not String.IsNullOrEmpty(wallet), x.address.ToLower = wallet, x.DeFi))
                        If ret.wallet Is Nothing Then
                            pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(ReservePoolMgr.GetDeFiPoolId()).ConfigureAwait(False)
                            ret.wallet = pool.Wallets.FirstOrDefault(Function(x) x.coinCode.ToLower = T.fromCoinCode.ToLower AndAlso x.network.ToLower = T.fromNetwork.ToLower AndAlso If(Not String.IsNullOrEmpty(wallet), x.address.ToLower = wallet, True))
                        End If
                    End If
                End If
            End If
            T.IntermediateInfo = ret
            Return ret
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Function ChargeNetworkFee(T As Transaction, fromWallet As CustomerAccount) As Boolean
        Dim Direction As eTransferDirection = IIf(T.toAmountFixed, eTransferDirection.Receiving, eTransferDirection.Sending)
        Dim code = If(Not String.IsNullOrEmpty(fromWallet.bbCoinCode), fromWallet.bbCoinCode, T.fromCoinCode)
        Dim fromCoin As CryptoCoin = Coins.FindCoin(code, If(Not String.IsNullOrEmpty(fromWallet.bbCoinCode), "BB", fromWallet.network))
        Return fromCoin.isbbEthBlockchain OrElse fromCoin.IsNative = False OrElse (fromCoin.IsNative AndAlso Direction = eTransferDirection.Receiving)
    End Function

    Private Async Function TryGetToAddressForWyrePool(toAddress As String, coinCode As String, network As String) As Task(Of String)
        Dim wTo = Await custAppService.FindByAddress(toAddress, coinCode, network).ConfigureAwait(False)
        If wTo Is Nothing Then Return toAddress
        If wTo.Provider <> eNetworkProvider.Wyre Then Return toAddress

        toAddress = Await GlobalStaffingCrypto.Crypto.GetWyreMasterAccDepositAddress(CryptoExtDataHelper.CreateExtData(wTo), wTo.Network).ConfigureAwait(False)
        Return toAddress
    End Function

    Protected Friend Async Function ProcessStep6(T As Transaction) As Task(Of Boolean)
        SubTask.Enter("ProcessStep6")
        Dim stStep6 = ExecutionTimeLogger.Start()
        Try

            'collect all reserves. need to send to exchange
            Dim newConfirmStatus As eTransactionStatus = eTransactionStatus.Step6
            Dim pList As New List(Of SqlParameter)
            Dim cancelingReason As String = Nothing
            Dim themeURL As String = Customer.themeURL
            Dim reservePoolID = reserveID
            Dim Spritz1000 As Boolean = False
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@parentTransactionID", T.id))
            Dim st = ExecutionTimeLogger.Start()
            Dim dt = Await DB.ExecuteDTAsync(CN, "spGetReserveTransaction", pList.ToArray).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.spGetReserveTransaction({T.id})", st).ConfigureAwait(False)
            pList.Clear()

            Dim wFrom = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
            If wFrom IsNot Nothing Then T.fromWallet = wFrom

            If T.type = eTransactionType.Consolidation Then
                wFrom = Await FindFromWalletAsync(T).ConfigureAwait(False)
                If wFrom.customerID <> CustomerID Then
                    Dim C = Await ServiceFactory.GetCustomerService().GetById(wFrom.customerID).ConfigureAwait(False)
                    themeURL = C.themeURL
                    reservePoolID = C.ReserveID
                End If
            End If
            Dim wTo = FindWallet(T.toAddress, T.toCoinCode, T.Network)
            Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)

            If wFrom Is Nothing AndAlso T.type = eTransactionType.ForwardIncoming Then
                wFrom = FindWalletFromInvoice(T)
            End If

            Dim txList = dt.Select.Select(Function(x) New ReserveTransaction(x)).ToList
            st = ExecutionTimeLogger.Start()
            Dim info = Await FindIntermediateProfile(T).ConfigureAwait(False)
            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.FindIntermediateProfile({T.id})", st).ConfigureAwait(False)
            If txList.Where(Function(x) x.confirmStatus = eTransactionStatus.Processing).Count = 0 Then
                If T.cancelBy > 0 OrElse SessionBasket.TransactionCancelPending(T.id) Then
                    If info.it IsNot Nothing AndAlso info.ip IsNot Nothing Then
                        Dim coin = Coins.FindCoin(T.fromCoinCode, T.fromNetwork)
                        Await Refund(T, coin, info.ip).ConfigureAwait(False)
                        Await SendChangeToReserve(info.ip, coin).ConfigureAwait(False)
                    ElseIf info.it IsNot Nothing Then
                        If Not String.IsNullOrEmpty(T.txIDBB) Then
                            Dim bp As New BBTransactionProcessor(Customer, T, reserveID, "", FiatCode, 0, False)
                            If info.wallet IsNot Nothing Then
                                Dim coin = Coins.FindCoin(T.fromCoinCode, T.fromNetwork)
                                Await Refund(T, coin, info.wallet, info.it.amount).ConfigureAwait(False)
                            End If
                            Await bp.CancelRefund().ConfigureAwait(False)
                        ElseIf info.wallet IsNot Nothing Then
                            Dim coin = Coins.FindCoin(T.fromCoinCode, T.fromNetwork)
                            Await Refund(T, coin, info.wallet, info.it.amount).ConfigureAwait(False)
                        End If
                    Else
                        Await FakeRefund(T).ConfigureAwait(False)
                    End If
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.fromAddress, T.fromCoinCode)
                    cancelingReason = "Transaction was cancelled by user"
                    newConfirmStatus = eTransactionStatus.Cancelled
                Else
                    Dim rsrvamnt As Decimal = 0
                    Dim code = If(Not String.IsNullOrEmpty(wFrom.bbCoinCode), wFrom.bbCoinCode, T.fromCoinCode)
                    Dim fromCoin As CryptoCoin = Coins.FindCoin(code, If(Not String.IsNullOrEmpty(wFrom.bbCoinCode), "BB", wFrom.network))
                    Dim originalFromAmount As Decimal = T.fromAmount
                    Dim balance As Decimal
                    If fromCoin.isbbEthBlockchain = False AndAlso GasMgr.IsGasPriceReady(fromCoin.Network) = False Then
                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "Gas price not ready").ConfigureAwait(False)
                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.GasPriceNotReady({T.id})", st).ConfigureAwait(False)
                        Return True
                    End If

                    If (T.fromAmount = -100 OrElse info?.wallet IsNot Nothing) Then
                        st = ExecutionTimeLogger.Start()
                        If info?.wallet IsNot Nothing AndAlso info?.it IsNot Nothing Then
                            balance = info.it.amount
                            If fromCoin.isbbEthBlockchain = False Then
                                Dim DTfee = Await DB.ExecuteDTAsyncV2(CN, "spGetSpreads", {New SqlParameter("@transactionID", T.id)}).ConfigureAwait(False)
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.spGetSpreads({T.id})", st).ConfigureAwait(False)
                                If DTfee.Rows.Count > 0 Then
                                    balance -= DTfee.Select($"coincode='{T.fromCoinCode}'").Sum(Function(x) GlobalStaffing.Common.ConvertDecimal(x("coinAmount")))
                                End If
                            End If
                        Else
                            balance = fromCoin.AmountToDecimal(Await GetBalanceAsync(wFrom, fromCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, fromCoin.Decimals))
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.GetBalanceAsync({T.id})", st).ConfigureAwait(False)
                        End If

                        Dim maxGasSpeed As String = "fastest"
                        Dim gasSpeed As String = Nothing
                        Dim gasAmount As BigInteger = Nothing
                        Dim gasPrice As BigInteger = 0
                        Dim rc As CryptoCoin = Coins.FindCoin(T.fromCoinCode, wFrom.network)
                        If rc.IsNative Then
                            Dim pk = If(info?.wallet IsNot Nothing, info.wallet.PrivateKey, wFrom.PrivateKey)
                            Dim rcoin As CryptoCoin = fromCoin
                            If fromCoin.isbbEthBlockchain Then
                                Dim err As Exception = Nothing
                                Try
                                    st = ExecutionTimeLogger.Start()
                                    Dim bp As New BBTransactionProcessor(Customer, T, reserveID, "", FiatCode, balance, False)
                                    Dim RT = Await bp.GetOrCreateRT().ConfigureAwait(False)
                                    If RT.reserveWalletID > 0 Then
                                        Dim rw = Await ReservePoolMgr.GetReserveWalletAsync(RT.reserveWalletID).ConfigureAwait(False)
                                        pk = rw.PrivateKey
                                    End If
                                    rcoin = bp.rCoin
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.GetReserveWalletPK({T.id})", st).ConfigureAwait(False)
                                Catch ex As ReserveNotReadyException
                                    err = ex
                                End Try
                                If err IsNot Nothing Then
                                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "Preparing reserves...").ConfigureAwait(False)
                                    Return False
                                End If
                            End If
                            st = ExecutionTimeLogger.Start()
                            Dim gas = CDec(Await GlobalStaffingCrypto.Crypto.GetEstimateTransactionFeeAsync(pk, Nothing, rcoin, balance * CDec(Math.Pow(10, rcoin.Decimals)), maxGasSpeed, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False))
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.GetEstimateTransactionFeeAsync({T.id})", st).ConfigureAwait(False)
                            If {"btc", "bbbtc"}.Contains(fromCoin.CoinCode.ToLower) Then
                                balance -= gas / CDec(Math.Pow(10, fromCoin.Decimals))
                                gasAmount = gas
                            ElseIf rcoin.isEthBlockchain OrElse rcoin.isbbEthBlockchain Then 'bbbtc excluded and all other are from eth blockchain on reserves
                                gasPrice = GlobalStaffingCrypto.Crypto.RecommendedGasPrice(maxGasSpeed)
                                balance -= gas / CDec(Math.Pow(10, fromCoin.Decimals))
                                gasSpeed = "Special" & T.id.ToString()
                                GlobalStaffingCrypto.Crypto.RecommendedGasPrice(gasSpeed) = gasPrice
                                gasAmount = gas
                            Else
                                Dim netFromCoin = Coins.FindCoin(wFrom.CoinCode, wFrom.network)
                                gasPrice = GlobalStaffingCrypto.Crypto.GetRecommendedFeeRates(netFromCoin, CryptoExtDataHelper.CreateExtData(Customer))(maxGasSpeed)
                                gasSpeed = $"Special{T.id}"
                                GlobalStaffingCrypto.Crypto.GetRecommendedFeeRates(netFromCoin, CryptoExtDataHelper.CreateExtData(Customer))(gasSpeed) = gasPrice
                                balance -= gas / CDec(Math.Pow(10, fromCoin.Decimals))
                                gasAmount = gas
                            End If
                        End If

                        T.fromAmount = balance '* T.fromAmount / -100D 'T.fromAmount is -100 or intermediate then must use full amount
                        T.fromAmountFiat = Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.fromAmount).ConfigureAwait(False), 2)

                        If gasAmount > 0 Then
                            Dim detail As TransactionDetail = T?.Details.LastOrDefault(Function(x)
                                                                                           Return String.Compare(x.fromWallet, T.fromAddress, True) = 0 AndAlso
                                                                  String.Compare(x.toWallet, T.toAddress, True) = 0 AndAlso
                                                                  x.intermediateID = 0 AndAlso
                                                                  x.reserveID = 0 AndAlso
                                                                  x.investID = 0 AndAlso
                                                                  (x.isGas = False OrElse x.fromAmount = T.fromAmount * CDec(Math.Pow(10, fromCoin.Decimals)))
                                                                                       End Function)
                            If detail Is Nothing Then
                                detail = New TransactionDetail With {.fromAmount = T.fromAmount * CDec(Math.Pow(10, fromCoin.Decimals)),
                                                                  .fromWallet = T.fromAddress,
                                                                  .gasLimit = gasAmount,
                                                                  .gasPrice = gasPrice,
                                                                  .toWallet = T.toAddress,
                                                                  .fromCoinCode = fromCoin.CoinCode,
                                                                  .Network = fromCoin.Network}
                                T.Details.Add(detail)
                            End If
                        End If
                    End If

                    Dim forceMasterWyre = NeedUseWyreForTransaction(T, wFrom)

                    Dim fromAmount = T.fromAmount + rsrvamnt
                    Spritz1000 = T.fromAmountFiat >= SessionBasket.SpritzPolygonThreshold AndAlso (P.Type = eDestinationProfileType.SpritzBank OrElse P.Type = eDestinationProfileType.SpritzBill OrElse P.Type = eDestinationProfileType.SpritzCard)
                    st = ExecutionTimeLogger.Start()
                    Dim wal = Await WalletPoolMgr.bbWallet(T.toAddress, T.toCoinCode).ConfigureAwait(False)
                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.FindBBWallet({T.id})", st).ConfigureAwait(False)
                    code = If(wal IsNot Nothing AndAlso Coins.Exists(Function(x) x.CoinCode.ToLower = wal.BBcoinCode.ToLower), wal.BBcoinCode, T.toCoinCode)
                    Dim toCoin As CryptoCoin = Coins.FindCoin(code, If(wal IsNot Nothing AndAlso Coins.Exists(Function(x) x.CoinCode.ToLower = wal.BBcoinCode.ToLower), "BB", T.Network))
                    Dim bbToCoin As CryptoCoin = Nothing
                    Dim bbFromCoin As CryptoCoin = Nothing
                    If toCoin?.isbbEthBlockchain Then
                        bbToCoin = toCoin
                        toCoin = Coins.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = code.ToLower AndAlso x.Network.ToLower = T.Network.ToLower)
                    End If
                    Dim nominatedCoin = toCoin
                    If toCoin Is Nothing AndAlso {"GBP", "EUR"}.Contains(T.toCoinCode.ToUpper) Then 'TODO maybe to create new FiatCoins as List(Of CryptoCoin)
                        toCoin = fromCoin
                        nominatedCoin = New CryptoCoin With {.CoinCode = T.toCoinCode, .Network = "FIAT"}
                    ElseIf toCoin Is Nothing Then
                        toCoin = New CryptoCoin() With {.CoinCode = T.toCoinCode, .Network = T.Network}
                        nominatedCoin = toCoin
                    End If
                    If fromCoin.isbbEthBlockchain Then
                        bbFromCoin = fromCoin
                    End If

                    Dim toAddress = T.toAddress

                    Dim outputAmount As Decimal
                    If wTo IsNot Nothing AndAlso wTo.typeID = eAccountType.Exchange Then
                        outputAmount = 0
                        toAddress = Nothing
                    ElseIf T.toAmountFixed Then
                        outputAmount = T.toAmount
                        'ElseIf T.fromAmountFixed Then
                        '    If T.fromCoinCode = T.toCoinCode Then
                        '        outputAmount = fromAmount
                        '    Else
                        '        outputAmount = -1
                        '    End If
                        'ElseIf T.fromCoinCode = T.toCoinCode AndAlso fromCoin.isStableCoin Then
                        '    outputAmount = fromAmount
                        '    'ElseIf T.toAmountFiat > 0 Then
                        '    '    outputAmount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(toCoin.CoinCode, FiatCode, T.toAmountFiat).ConfigureAwait(False)
                    ElseIf wFrom.IsWalletSource = False Then
                        outputAmount = fromAmount
                    Else
                        outputAmount = -1
                    End If
                    If toCoin.isStableCoin Then
                        outputAmount = Math.Round(outputAmount, 6)
                    Else
                        outputAmount = Math.Round(outputAmount, 8)
                    End If

                    If bbToCoin IsNot Nothing Then
                        'find reserve for destination address and switch toAddress to that reserve
                        If wTo IsNot Nothing AndAlso wTo.IsWalletSource Then
                            st = ExecutionTimeLogger.Start()
                            Dim pool = Await ReservePoolMgr.ReservePoolAsync(reservePoolID, toCoin.CoinCode, toCoin.Network).ConfigureAwait(False)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.GetReservePool({T.id})", st).ConfigureAwait(False)
                            If pool IsNot Nothing Then
                                Dim wp = pool.Wallets.Where(Function(w) w.Preferred > 0 AndAlso w.coinCode.ToLower = toCoin.CoinCode.ToLower AndAlso w.network.ToLower() = toCoin.Network.ToLower()).OrderByDescending(Function(x) x.WalletBalance).FirstOrDefault()
                                If wp IsNot Nothing Then
                                    toAddress = wp.address
                                End If
                            End If
                        Else
                            st = ExecutionTimeLogger.Start()
                            Dim dtApp = Await DB.ExecuteTextDTAsync(CN, "select top 1 customerID from customerApp where bankID = @a and deleteDate is null", New SqlParameter() {New SqlParameter("@a", T.toAddress)}).ConfigureAwait(False)
                            If dtApp.Rows.Count > 0 Then
                                Dim cust = CInt(dtApp.Rows(0)("customerID"))
                                Dim dtCust = Await DB.ExecuteTextDTAsync(CN, "select reserveID from customer where id=" & cust.ToString(), Nothing).ConfigureAwait(False)
                                If dtCust.Rows.Count > 0 Then
                                    Dim rID = dtCust.Rows(0)("reserveID")
                                    Dim pool = Await ReservePoolMgr.ReservePoolAsync(rID, toCoin.CoinCode, toCoin.Network).ConfigureAwait(False)
                                    If pool IsNot Nothing Then
                                        Dim wp = pool.Wallets.Where(Function(w) w.Preferred > 0 AndAlso w.coinCode.ToLower = toCoin.CoinCode.ToLower AndAlso w.network.ToLower() = toCoin.Network.ToLower()).OrderByDescending(Function(x) x.WalletBalance).FirstOrDefault()
                                        If wp IsNot Nothing Then
                                            toAddress = wp.address
                                        End If
                                    End If
                                End If
                            End If
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.FindToAddress({T.id})", st).ConfigureAwait(False)
                        End If
                        If String.IsNullOrEmpty(T.toWalletBB) Then
                            T.toWalletBB = wal.BBaddress
                            Dim pl As New List(Of SqlParameter) From {
                                New SqlParameter("@id", T.id),
                                New SqlParameter("@customerID", CustomerID),
                                New SqlParameter("@createBy", DBNull.Value),
                                New SqlParameter("@toWalletBB", T.toWalletBB)
                            }
                            Await ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pl).ConfigureAwait(False)
                        End If
                        'if we didn't update toAddress, try resolve master address for wyre
                        'for consolidation we already have correct address
                        'NO MORE WYRE
                        'If toAddress = T.toAddress AndAlso T.type <> eTransactionType.Consolidation Then
                        '    toAddress = Await TryGetToAddressForWyrePool(toAddress, T.toCoinCode, T.Network).ConfigureAwait(False)
                        'End If
                    End If
                    If P.Type = eDestinationProfileType.SpritzBill OrElse P.Type = eDestinationProfileType.SpritzBank OrElse P.Type = eDestinationProfileType.SpritzCard Then
                        toAddress = GlobalStaffing.ObjectMapper.Stringify(New With {.IntegrationKey = ConfigurationManager.AppSettings("SpritzIntegrationKey").ToString(), .ApiKey = P.withdrawApiKey, .AccountId = T.toAddress, .PaymentNote = T.notes})
                    End If

                    Dim fromWallet As WalletAccount
                    If wFrom IsNot Nothing AndAlso wFrom.typeID = eAccountType.Exchange Then
                        fromWallet = Nothing
                        fromAmount = 0
                        'ElseIf (P.Anonymous = eAnonymousType.None AndAlso wFrom.App.useIntermediate = eChoice.No) OrElse (wFrom.App.useIntermediate = eChoice.Auto AndAlso P.Anonymous = eAnonymousType.None) Then
                    ElseIf info.it Is Nothing Then
                        Dim fromCoinCode As String = fromCoin.CoinCode
                        Dim network As String = fromCoin.Network
                        If fromCoin.isbbEthBlockchain Then
                            fromCoin = Coins.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = fromCoinCode.ToLower AndAlso x.Network = wFrom.network)
                            fromCoinCode = fromCoin.CoinCode
                            network = fromCoin.Network
                        End If
                        fromWallet = New WalletAccount With {
                                    .address = T.fromAddress,
                                    .coin = Coins.FindCoin(fromCoinCode, network),
                                    .amount = T.fromAmount,
                                    .privateKey = wFrom.PrivateKey,
                                    .signerKey = wFrom.SignerKey,
                                    .privateKeyID = wFrom.PrivateKeyID,
                                    .signerKeyID = wFrom.SignerKeyID,
                                    .Tag = "fromWallet"
                                    }
                        Dim reserve As Decimal = If(fromCoinCode.ToLower = "eth", T.fromAmount, 0)
                        If Spritz1000 OrElse P.Type = eDestinationProfileType.BitPay OrElse P.Type = eDestinationProfileType.BitRefill OrElse P.Type = eDestinationProfileType.SpritzBill Then
                            reserve += CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fastest")) * 125000
                        End If
                        If bbFromCoin Is Nothing Then
                            st = ExecutionTimeLogger.Start()
                            Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, If(String.IsNullOrEmpty(wFrom.PrivateKeyBB) AndAlso T.type <> eTransactionType.Consolidation, GetReplenishmentConfig(eReplenishmentType.Regular, wFrom), HandlerBase.GetReplenishmentConfig(eReplenishmentType.Reserve, C:=Nothing)), T.fromAddress, FiatCode, reserve, fromCoin, T.toAddress, False).ConfigureAwait(False)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.ReplenishGas({T.id})", st).ConfigureAwait(False)
                            If Not fromCoin.IsNative AndAlso String.IsNullOrEmpty(id) Then
                                Return False
                            End If
                        End If
                    Else
                        Dim fromCoinCode As String = fromCoin.CoinCode
                        If fromCoin.isbbEthBlockchain Then
                            fromCoin = Coins.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = fromCoinCode.ToLower AndAlso x.Network.ToLower = wFrom.network.ToLower)
                            fromCoinCode = fromCoin.CoinCode
                        End If

                        fromWallet = New WalletAccount With {
                                    .address = If(info.wallet IsNot Nothing, info.wallet.address, T.fromAddress),
                                    .coin = Coins.FindCoin(fromCoinCode, fromCoin.Network),
                                    .amount = T.fromAmount,
                                    .privateKey = If(info.wallet IsNot Nothing, info.wallet.PrivateKey, wFrom.PrivateKey),
                                    .privateKeyID = If(info.wallet IsNot Nothing, info.wallet.privateKeyID, wFrom.PrivateKeyID),
                                    .signerKey = If(info.wallet IsNot Nothing, If(String.IsNullOrEmpty(info.wallet.signerKeyID), Nothing, info.wallet.SignerKey), wFrom.SignerKey),
                                    .signerKeyID = If(info.wallet IsNot Nothing, If(String.IsNullOrEmpty(info.wallet.signerKeyID), Nothing, info.wallet.signerKeyID), wFrom.SignerKeyID),
                                    .Tag = "fromWallet"
                                    }
                        Dim reserve As Decimal = If(fromCoinCode.ToLower = "eth", T.fromAmount, 0)
                        If Spritz1000 OrElse P.Type = eDestinationProfileType.BitPay OrElse P.Type = eDestinationProfileType.BitRefill OrElse P.Type = eDestinationProfileType.SpritzBill Then
                            reserve += CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fastest")) * 125000
                        End If
                        st = ExecutionTimeLogger.Start()
                        Dim replConfig = If(info.wallet IsNot Nothing, HandlerBase.GetReplenishmentConfig(eReplenishmentType.Intermediate, C:=Customer), GetReplenishmentConfig(eReplenishmentType.Regular, wFrom))
                        Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, replConfig, fromWallet.address, FiatCode, reserve, fromWallet.coin, T.toAddress, False).ConfigureAwait(False)
                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.ReplenishGas2({T.id})", st).ConfigureAwait(False)
                        If fromCoin.CoinCode.ToLower <> "btc" AndAlso String.IsNullOrEmpty(id) Then
                            Return False
                        End If

                        bbFromCoin = Nothing
                    End If

                    st = ExecutionTimeLogger.Start()
                    Dim systemExchangeID = Await GetSystemExchangeID().ConfigureAwait(False)
                    Dim exchangeID = systemExchangeID
                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.GetSystemExchangeID({T.id})", st).ConfigureAwait(False)
                    Dim withdrawExchangeID As ExchangeService.Exchange = P.withdrawExchangeID

                    Dim ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified
                    If String.IsNullOrEmpty(ExchangeApiKey) AndAlso Not forceMasterWyre Then
                        ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseCarousel
                    End If

                    Dim useSecondExchange As Boolean = False
                    Dim withdrawToBank As Boolean = False
                    If String.IsNullOrEmpty(P.withdrawApiKey) = False Then
                        withdrawToBank = True
                        useSecondExchange = True
                    End If

                    If P.Type = eDestinationProfileType.Withdraw Then
                        exchangeID = P.withdrawExchangeID
                        useSecondExchange = False
                    End If
                    If P.Type = eDestinationProfileType.SpritzBank AndAlso Not Spritz1000 Then
                        useSecondExchange = False
                        exchangeID = eExchangeType.None
                    End If
                    If P.Anonymous = eAnonymousType.None AndAlso (P.Type = eDestinationProfileType.BitPay OrElse P.Type = eDestinationProfileType.BitRefill OrElse P.Type = eDestinationProfileType.SpritzBill) AndAlso fromCoin.CoinCode.ToLower = toCoin.CoinCode.ToLower AndAlso Not forceMasterWyre Then
                        exchangeID = eExchangeType.None
                    End If
                    Dim skipInterWallets As Boolean = False
                    If fromCoin.isKasBlockchain OrElse toCoin.isKasBlockchain OrElse exchangeID = ExchangeService.Exchange.GateIo Then
                        exchangeID = ExchangeService.Exchange.GateIo
                        Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(reserveID).ConfigureAwait(False)
                        skipInterWallets = pool.Wallets.Any(Function(x) x.address.ToLower = toAddress.ToLower AndAlso x.Preferred)
                    End If
                    Dim interWallets As List(Of GlobalStaffingCrypto.WalletAccount) = Nothing
                    If systemExchangeID = ExchangeService.Exchange.OKX OrElse systemExchangeID = ExchangeService.Exchange.GateIo OrElse
                        exchangeID = ExchangeService.Exchange.OKX OrElse exchangeID = ExchangeService.Exchange.GateIo Then
                        If interWallets Is Nothing AndAlso Not skipInterWallets Then
                            interWallets = New List(Of GlobalStaffingCrypto.WalletAccount)
                            st = ExecutionTimeLogger.Start()
                            Await PrepareIntermediateForOKXAsync(T, interWallets, toCoin).ConfigureAwait(False)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.PrepareIntermediateForOKXAsync({T.id})", st).ConfigureAwait(False)
                        End If
                    Else
                        If P.exchangeSplit > 1 Then
                            st = ExecutionTimeLogger.Start()
                            interWallets = New List(Of GlobalStaffingCrypto.WalletAccount)
                            Await PrepareIntermediateForExchangeAsync(T, interWallets, P.exchangeSplit, toCoin, Spritz1000).ConfigureAwait(False)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.PrepareIntermediateForExchangeAsync({T.id})", st).ConfigureAwait(False)
                        End If
                        'only send intermediate wallets if binance is used
                        If interWallets Is Nothing AndAlso exchangeID > eExchangeType.None AndAlso (Spritz1000 OrElse P.Type = eDestinationProfileType.BitPay OrElse P.Type = eDestinationProfileType.BitRefill OrElse P.Type = eDestinationProfileType.SpritzBill) AndAlso (toCoin.isEthBlockchain) Then
                            st = ExecutionTimeLogger.Start()
                            interWallets = New List(Of GlobalStaffingCrypto.WalletAccount)
                            Await PrepareIntermediateForExchangeAsync(T, interWallets, 1, toCoin, Spritz1000).ConfigureAwait(False)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.PrepareIntermediateForExchangeAsync2({T.id})", st).ConfigureAwait(False)
                        End If
                    End If
                    Dim reservesAddress As String = FindReserveForChange(toCoin) 'TODO Create new or find existing reserve wallet for transfer change 
                    Dim reserveWallets As List(Of WalletAccount) = Nothing
                    Dim replenishmentReserveAmountFiat = T.fromAmountFiat * ReplenishmentReserve ' 0.0015
                    If replenishmentReserveAmountFiat < 10 Then replenishmentReserveAmountFiat = 10

                    Dim repl = ReplenishmentHandler.GetReplenishment(themeURL, ethcoin, eReplenishmentType.Intermediate)
                    Dim rWallet As WalletAccount = Nothing
                    If repl IsNot Nothing Then
                        rWallet = New WalletAccount With {
                            .address = repl.FromAddress,
                            .privateKey = repl.PrivateKey,
                            .coin = ethcoin,
                            .Tag = "replenisment",
                            .amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync("eth", FiatCode, replenishmentReserveAmountFiat).ConfigureAwait(False)
                        }
                    End If

                    Dim taskDestination As ExchangeService.TaskDestination = ExchangeService.TaskDestination.Auto
                    Dim cardProvider As ExchangeService.CardProvider = ExchangeService.CardProvider.None
                    If wFrom IsNot Nothing AndAlso wFrom.typeID = eAccountType.Exchange Then
                        taskDestination = ExchangeService.TaskDestination.Wallet
                    ElseIf wTo IsNot Nothing AndAlso wTo.typeID = eAccountType.Exchange Then
                        taskDestination = ExchangeService.TaskDestination.Exchange1
                    ElseIf T.toAddress.StartsWith("DebitCard:") Then
                        taskDestination = ExchangeService.TaskDestination.DebitCard
                        cardProvider = ExchangeService.CardProvider.BitPay
                    ElseIf P.Type = eDestinationProfileType.BitPay Then
                        cardProvider = ExchangeService.CardProvider.BitPay
                    ElseIf P.Type = eDestinationProfileType.BitRefill Then
                        cardProvider = ExchangeService.CardProvider.Bitrefill
                    ElseIf P.Type = eDestinationProfileType.SpritzBill OrElse
                        P.Type = eDestinationProfileType.SpritzBank OrElse
                        P.Type = eDestinationProfileType.SpritzCard Then
                        taskDestination = ExchangeService.TaskDestination.Spritz
                        useSecondExchange = False
                    End If
                    Dim withdrawDelay As TimeSpan = P.exchangeDelay
                    Dim accountID As String = If(CType(P.withdrawExchangeID, ExchangeService.Exchange) = ExchangeService.Exchange.BitPay, T.WithdrawInvoiceID, If(Not String.IsNullOrEmpty(P.withdrawBankID), P.withdrawBankID, Nothing))
                    'If withdrawExchangeID = ExchangeService.Exchange.SendWyreExternal Then
                    '    accountID = Nothing
                    'End If

                    Dim ExchangeInfo1 As ExchangeService.ExchangeAccountAuth = Nothing
                    Dim ExchangeInfo2 As ExchangeService.ExchangeAccountAuth = Nothing
                    Dim withdrawToBankExchangeInfo As ExchangeService.WithdrawToBankInfo = Nothing
                    Dim AnonymousExchangeInfo As ExchangeService.ExchangeAccountAuth = Nothing

                    If withdrawExchangeID > ExchangeService.Exchange.None Then
                        withdrawToBank = True
                        If Not String.IsNullOrEmpty(P.withdrawApiKey) Then

                            ExchangeInfo2 = New ExchangeService.ExchangeAccountAuth With {
                                .Credentials = New ExchangeService.ExchangeApi With {
                                    .ApiKey = P.withdrawApiKey,
                                    .ApiSecret = P.withdrawSecretKey,
                                    .Email = "profile-" & P.ID
                                },
                                .Exchange = withdrawExchangeID,
                                .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                                .Proxy = If(String.IsNullOrEmpty(P.withdrawProxy), Nothing, New ExchangeService.ProxyAccount With {.RawData = P.withdrawProxy})
                            }

                            If withdrawExchangeID = ExchangeService.Exchange.BinanceJE Then
                                taskDestination = ExchangeService.TaskDestination.Exchange2
                                useSecondExchange = True
                            End If
                        End If

                        withdrawToBankExchangeInfo = New ExchangeService.WithdrawToBankInfo With {
                            .BankAccountId = accountID,
                            .SendWyreBankPaymentMethod = Nothing, 'P.BankSettings,  'no more wyre
                            .Note = T.notes
                        }
                    End If

                    If Not String.IsNullOrEmpty(ExchangeApiKey) AndAlso T.exchangeProviderType <> eExchangeProviderType.Defi AndAlso Not forceDeFi(T) AndAlso exchangeID <> eExchangeType.None Then
                        ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                            .Credentials = New ExchangeService.ExchangeApi() With {
                                .ApiKey = ExchangeApiKey,
                                .ApiSecret = ExchangeSecretKey
                            },
                            .Exchange = exchangeID,
                            .ExchangeAccountToUse = ExchangeAccountToUse,
                            .Proxy = If(Not String.IsNullOrEmpty(ExchangeProxy), New ExchangeService.ProxyAccount With {.RawData = ExchangeProxy}, Nothing),
                            .PoolId = reservePoolID
                        }
                    End If

                    If forceMasterWyre Then
                        ExchangeInfo1 = ReservePoolMgr.GetMasterWyreExchangeAcc(themeURL)
                    End If

                    If P.Type = eDestinationProfileType.Withdraw AndAlso withdrawExchangeID <> ExchangeService.Exchange.BinanceJE Then
                        ExchangeInfo1 = ExchangeInfo2
                        ExchangeInfo2 = Nothing
                    ElseIf (P.Type = eDestinationProfileType.BitPay OrElse
                        P.Type = eDestinationProfileType.BitRefill OrElse
                        (Not Spritz1000 AndAlso (P.Type = eDestinationProfileType.SpritzBill OrElse P.Type = eDestinationProfileType.SpritzBank OrElse P.Type = eDestinationProfileType.SpritzCard))) AndAlso
                        fromCoin.CoinCode.ToLower = toCoin.CoinCode.ToLower AndAlso P.Anonymous = eAnonymousType.None AndAlso Not forceMasterWyre Then

                        ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                                            .Exchange = ExchangeService.Exchange.None
                                            }
                    End If

                    If T.exchangeProviderAppID = 0 AndAlso
                        (T.exchangeProviderType = eExchangeProviderType.None OrElse
                        T.exchangeProviderType = eExchangeProviderType.UserExchange OrElse
                            (Not Customer.allowSystemExchange AndAlso
                            T.exchangeProviderType = eExchangeProviderType.SystemExchange)) AndAlso
                            Customer.ExchangeProviderAppID > 0 Then
                        T.exchangeProviderType = eExchangeProviderType.UserExchange
                        T.exchangeProviderAppID = Customer.ExchangeProviderAppID
                    End If
                    If ExchangeInfo1 Is Nothing Then 'OrElse P.Anonymous <> eAnonymousType.None
                        Select Case If(forceDeFi(T), eExchangeProviderType.Defi, T.exchangeProviderType)
                            Case eExchangeProviderType.SystemExchange, eExchangeProviderType.None
                                ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                                    .Exchange = If(exchangeID > ExchangeService.Exchange.None, exchangeID, Await GetSystemExchangeID().ConfigureAwait(False)),
                                    .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseCarousel,
                                    .PoolId = reservePoolID
                                }
                            Case eExchangeProviderType.Defi
                                ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                                    .Exchange = ExchangeService.Exchange.DeFiAuto,
                                    .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseCarousel,
                                    .PoolId = reservePoolID
                                }
                            Case eExchangeProviderType.UserExchange
                                Dim exchApp = Apps.FirstOrDefault(Function(x) x.ID = T.exchangeProviderAppID)
                                If exchApp Is Nothing Then
                                    Throw New Exception("Exchange App is not available")
                                Else
                                    ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                                        .Exchange = exchApp.exchangeID,
                                        .Credentials = New ExchangeService.ExchangeApi() With {
                                            .ApiKey = exchApp.apiKey,
                                            .ApiSecret = exchApp.SecretKey
                                        },
                                        .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                                        .Proxy = If(Not String.IsNullOrEmpty(exchApp.proxy), New ExchangeService.ProxyAccount With {.RawData = exchApp.proxy}, GetDefaultProxy(exchApp))
                                    }
                                End If
                        End Select
                    End If

                    If P.Anonymous = eAnonymousType.Monero AndAlso Not String.IsNullOrEmpty(ExchangeApiKeyA) Then
                        AnonymousExchangeInfo = New ExchangeService.ExchangeAccountAuth With {
                    .Credentials = New ExchangeService.ExchangeApi() With {
                        .ApiKey = ExchangeApiKeyA,
                        .ApiSecret = ExchangeSecretKeyA
                    },
                    .Exchange = exchangeID,
                    .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                    .Proxy = If(Not String.IsNullOrEmpty(ExchangeProxyA), New ExchangeService.ProxyAccount With {.RawData = ExchangeProxyA}, Nothing)
                }
                    End If

                    If wFrom IsNot Nothing AndAlso wFrom.typeID = eAccountType.Exchange Then
                        ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                    .Credentials = New ExchangeService.ExchangeApi With {
                        .ApiKey = wFrom.App.apiKey,
                        .ApiSecret = wFrom.App.SecretKey,
                        .Email = wFrom.App.Tag
                        },
                    .Exchange = wFrom.App.exchangeID,
                    .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                    .Proxy = If(Not String.IsNullOrEmpty(wFrom.App.proxy), New ExchangeService.ProxyAccount With {.RawData = wFrom.App.proxy}, Nothing)
                }
                    ElseIf wTo IsNot Nothing AndAlso wTo.typeID = eAccountType.Exchange Then
                        ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                    .Credentials = New ExchangeService.ExchangeApi With {
                        .ApiKey = wTo.App.apiKey,
                        .ApiSecret = wTo.App.SecretKey,
                        .Email = wTo.App.Tag
                        },
                    .Exchange = wTo.App.exchangeID,
                    .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                    .Proxy = If(Not String.IsNullOrEmpty(wTo.App.proxy), New ExchangeService.ProxyAccount With {.RawData = wTo.App.proxy}, Nothing)
                }
                    End If
                    If wTo IsNot Nothing AndAlso wTo.App.exchangeID = ExchangeService.Exchange.BinanceJE Then
                        useSecondExchange = True
                        ExchangeInfo2 = New ExchangeService.ExchangeAccountAuth With {
                    .Credentials = New ExchangeService.ExchangeApi With {
                        .ApiKey = wTo.App.apiKey,
                        .ApiSecret = wTo.App.SecretKey,
                        .Email = wTo.App.Tag
                        },
                    .Exchange = wTo.App.exchangeID,
                    .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                    .Proxy = If(Not String.IsNullOrEmpty(wTo.App.proxy), New ExchangeService.ProxyAccount With {.RawData = wTo.App.proxy}, Nothing)
                }
                        taskDestination = ExchangeService.TaskDestination.Exchange2
                    End If

                    Dim iwa As ExchangeService.IntermediateWyreAccount = Nothing
                    If Not String.IsNullOrEmpty(P.withdrawUserID) Then
                        iwa = New ExchangeService.IntermediateWyreAccount()
                        iwa.UserId = P.withdrawUserID 'wyreuserid
                    End If
                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CheckPoint1({T.id})", stStep6).ConfigureAwait(False)
                    st = ExecutionTimeLogger.Start()
                    Dim RefundAddress = If(ServiceFee > 0, RefundWallet, T.fromAddress)

                    Dim customerInfo As New CustomerInfo With {
                        .Address = Customer.address1 & If(Not String.IsNullOrEmpty(Customer.address2), vbCrLf & Customer.address2, ""),
                        .City = Customer.city,
                        .CountryCode = Customer.country,
                        .FName = Customer.company,
                        .LName = "N/A"
                        }

                    If ExchangeInfo1.Exchange <> ExchangeService.Exchange.OKX Then
                        Dim masterUserInfo = Await GetMasterUserInfo(Customer).ConfigureAwait(False)
                        customerInfo.FName = masterUserInfo("fname").ToString()
                        customerInfo.LName = masterUserInfo("lname").ToString()
                    End If

                    Dim balanceEnough = (fromWallet Is Nothing OrElse (fromCoin.AmountToDecimal(Await GetBalanceAsync(If(bbFromCoin IsNot Nothing AndAlso info?.it Is Nothing, T.fromWalletBB, fromWallet.address), If(bbFromCoin IsNot Nothing AndAlso info?.it Is Nothing, bbFromCoin, fromCoin)).ConfigureAwait(False)) >= fromAmount * CDec(Math.Pow(10, If(bbFromCoin, fromCoin).Decimals))))
                    If balanceEnough = False AndAlso bbFromCoin IsNot Nothing AndAlso T.Details.FirstOrDefault(Function(x) x.toWallet = bbWalletAddress AndAlso x.fromAmount > 0) IsNot Nothing Then
                        balanceEnough = True
                    End If
                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP1.AvailableBalanceCheck({T.id})", st).ConfigureAwait(False)
                    If SessionBasket.TransactionCancelPending(T.id) OrElse Not balanceEnough Then
                        Dim coin = Coins.FindCoin(T.fromCoinCode, wFrom.network)
                        If T.type <> eTransactionType.VendorAutoPay Then
                            If info?.ip IsNot Nothing Then
                                Await Refund(T, coin, info.ip).ConfigureAwait(False)
                                Await SendChangeToReserve(info.ip, coin).ConfigureAwait(False)
                            Else
                                Await FakeRefund(T).ConfigureAwait(False)
                            End If
                            If reserveWallets IsNot Nothing Then Await SendChangeToReserve(reserveWallets).ConfigureAwait(False)
                            cancelingReason = "Transaction was cancelled before"
                            newConfirmStatus = eTransactionStatus.Cancelled
                        End If

                        If Not balanceEnough Then
                            If pList.Count = 0 AndAlso T.LastError = "Transfer amount exceeds balance" Then
                                T.errorDelaySeconds = 180
                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, T.LastError, ExchangeTaskState.ExchangeTaskCreate).ConfigureAwait(False)
                                Return False
                            End If

                            pList.Add(New SqlParameter("@lastError", "Transfer amount exceeds balance"))
                            If T.type = eTransactionType.VendorAutoPay Then
                                pList.Add(New SqlParameter("@id", T.id))
                                pList.Add(New SqlParameter("@customerID", CustomerID))
                                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Step6))
                                pList.Add(New SqlParameter("@confirmDate", Now))
                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
                            End If
                            Return False
                        End If
                    Else
                        Dim wa As WalletAccount = Nothing
                        If P.Type = eDestinationProfileType.BitPay OrElse
                            P.Type = eDestinationProfileType.BitRefill OrElse
                            (Not Spritz1000 AndAlso
                                (P.Type = eDestinationProfileType.SpritzBill OrElse
                                P.Type = eDestinationProfileType.SpritzBank OrElse
                                P.Type = eDestinationProfileType.SpritzCard)) OrElse
                            forceMasterWyre OrElse
                            (T.fromCoinCode <> T.toCoinCode AndAlso ExchangeInfo1.Exchange = ExchangeService.Exchange.DeFiAuto) OrElse
                            toCoin.CoinCode.ToLower = "xrp" OrElse
                            info?.wallet IsNot Nothing Then
                            wa = fromWallet
                            If ExchangeInfo1.Exchange = ExchangeService.Exchange.DeFiAuto AndAlso
                                String.IsNullOrEmpty(wFrom.App.ColdStorageID) = False AndAlso
                                info?.wallet?.address.ToLower <> wa.address.ToLower Then
                                wa.privateKey = Nothing
                                wa.privateKeyID = Nothing
                                wa.signerKey = Nothing
                                wa.signerKeyID = Nothing
                            End If
                            If toCoin.CoinCode.ToLower = "xrp" Then
                                wa = New WalletAccount With
                                {
                                    .Tag = "exchange",
                                    .address = Nothing
                                }

                            ElseIf forceMasterWyre Then
                                wa = New WalletAccount With
                            {
                                .Tag = "exchange",
                                .address = Await GetWyreWalletForTransaction(T)
                            }
                                iwa = New ExchangeService.IntermediateWyreAccount With {.UserId = FindWyreUserIdForCustomer()}
                            End If
                            If bbFromCoin IsNot Nothing Then
                                st = ExecutionTimeLogger.Start()
                                Dim bp As New BBTransactionProcessor(Customer, T, reserveID, toAddress, FiatCode, fromAmount, False)
                                bp.SendReserves = False
                                'If ExchangeInfo1.Exchange = ExchangeService.Exchange.DeFiAuto Then
                                '    bp.rCoin = fromCoin
                                'End If
                                Dim status = Await bp.Process().ConfigureAwait(False) ' 1) allocate reserves, setup RT, start bb transactuion
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP1.BBProcess({T.id})", st).ConfigureAwait(False)
                                For i = 0 To 20 ' waiting up to 10 seconds
                                    If status = eTransactionStatus.Processing Then
                                        Await Task.Delay(500)
                                        status = Await bp.Process().ConfigureAwait(False) ' 2) wait completion bb transaction
                                    Else
                                        Exit For
                                    End If
                                Next
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP1.BBProcessEnd({T.id})", st).ConfigureAwait(False)
                                If status = eTransactionStatus.Cancelled Then
                                    Await SaveErrorInTransaction(T, If(String.IsNullOrWhiteSpace(bp.LastError), "Unexpected error", bp.LastError))
                                End If
                                If status <> eTransactionStatus.Complete Then
                                    Throw New Exception("Failed to start BB transaction")
                                End If
                                If Not forceMasterWyre AndAlso toCoin.CoinCode.ToLower <> "xrp" AndAlso info?.it Is Nothing Then
                                    wa.address = bp.RT.fromWallet
                                End If
                                wa.amount = bp.RT.amount
                                wa.coin = bp.rCoin
                                wa.privateKeyID = If(bp.RT.reserveWalletID = 0, wa.privateKeyID, bp.ReservePrivateKeyID)
                                wa.privateKey = If(bp.RT.reserveWalletID = 0, wa.privateKey, Await GlobalStaffing.Common.GetVaultStringAsync(bp.ReservePrivateKeyID).ConfigureAwait(False))
                                wa.signerKeyID = If(bp.RT.reserveWalletID = 0, wa.signerKeyID, bp.ReserveSignerKeyID)
                                wa.signerKey = If(bp.RT.reserveWalletID = 0, wa.privateKey, Await GlobalStaffing.Common.GetVaultStringAsync(bp.ReserveSignerKeyID).ConfigureAwait(False))

                                If wa.Tag <> "exchange" AndAlso (wa.coin.Network = "ETH" OrElse wa.coin.Network = "TRX") Then
                                    st = ExecutionTimeLogger.Start()

                                    Dim rCfg = HandlerBase.GetReplenishmentConfig(eReplenishmentType.Reserve, C:=Nothing)
                                    rCfg.Replenishment = New Replenishment(ReplenishmentHandler.GetReplenishment(themeURL, wa.coin, eReplenishmentType.Reserve)) With {
                                            .AmountFiat = Await CoinRates.GetAmountFromCoinAsync(ethcoin.CoinCode, FiatCode, CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fastest")) * 201000D / CDec(Math.Pow(10, ethcoin.Decimals))).ConfigureAwait(False),
                                            .LowLimit = .AmountFiat
                                        }
                                    Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, rCfg, GlobalStaffingCrypto.Crypto.GetWalletAddress(wa.privateKey, wa.coin, CryptoExtDataHelper.CreateExtData(T)), FiatCode, 0, wa.coin, toAddress, True).ConfigureAwait(False)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP1.ReplenishGas({T.id})", st).ConfigureAwait(False)
                                End If
                            End If
                            If P.Type = eDestinationProfileType.BitRefill OrElse
                                P.Type = eDestinationProfileType.SpritzBill OrElse
                                P.Type = eDestinationProfileType.SpritzBank OrElse
                                P.Type = eDestinationProfileType.SpritzCard Then
                                fromAmount = 0
                                outputAmount = wa.amount
                            End If
                        ElseIf wFrom.IsWalletSource = False Then
                            wa = New WalletAccount With {.amount = outputAmount, .coin = toCoin, .Tag = "exchange"}
                        End If
                        Dim res As ExchangeTaskResult = Nothing
                        If T.exchangeTicketID > 0 Then
                            st = ExecutionTimeLogger.Start()
                            res = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(T.exchangeTicketID, ChargeNetworkFee(T, wFrom)).ConfigureAwait(False)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP1.GetExchangeStatusAsync({T.id})", st).ConfigureAwait(False)
                            If res.Status = ExchangeTaskStatus.StatusCompleted Then
                                newConfirmStatus = eTransactionStatus.Step7
                            End If
                        End If
                        If newConfirmStatus <> eTransactionStatus.Step7 AndAlso T.exchangeTicketID > 0 AndAlso String.IsNullOrEmpty(T.fromWallet?.App?.ColdStorageID) Then
                            st = ExecutionTimeLogger.Start()
                            Await GlobalStaffingCrypto.Crypto.CancelTask(T.exchangeTicketID).ConfigureAwait(False)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP1.CancelTask({T.id})", st).ConfigureAwait(False)
                        End If
                        If newConfirmStatus <> eTransactionStatus.Step7 AndAlso (T.exchangeTicketID = 0 OrElse String.IsNullOrEmpty(T.fromWallet?.App?.ColdStorageID)) Then

                            Try
                                Dim taskID As String = "T" + T.id.ToString()
                                'If System.Reflection.Assembly.GetEntryAssembly().GetName().Name = "Tester" Then
                                '    taskID = Nothing
                                'End If
                                Dim feeToApply = T.SystemFee
                                If wa Is Nothing AndAlso bbFromCoin IsNot Nothing Then
                                    st = ExecutionTimeLogger.Start()
                                    Dim bp As New BBTransactionProcessor(Customer, T, reserveID, toAddress, FiatCode, fromAmount, False)
                                    Await bp.ApplySystemFee().ConfigureAwait(False)
                                    Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP1.ApplySystemFee({T.id})", st).ConfigureAwait(False)
                                    If bp.rtAmount < fromAmount Then
                                        If originalFromAmount < 0 Then
                                            T.fromAmount = fromAmount
                                            T.fromAmountFiat = Await CoinRates.ConvertAmountAsync(T.fromCoinCode, FiatCode, fromAmount).ConfigureAwait(False)
                                            pList.RemoveAll(Function(x) x.ParameterName = "@fromAmount" OrElse x.ParameterName = "@fromAmountFiat")
                                            pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                                            pList.Add(New SqlParameter("@fromAmountFiat", T.fromAmountFiat))
                                            originalFromAmount = T.fromAmount
                                        End If
                                        fromAmount = bp.rtAmount
                                        feeToApply = 0
                                    End If
                                End If

                                Dim speed As GlobalStaffingCrypto.ExchangeService.ExchangeUrgency
                                Select Case T.transactionSpeed
                                    Case eTransferSpeed.Safe
                                        speed = ExchangeService.ExchangeUrgency.Level1
                                    Case eTransferSpeed.Normal
                                        speed = ExchangeService.ExchangeUrgency.Level2
                                    Case eTransferSpeed.Fast, eTransferSpeed.Auto
                                        speed = ExchangeService.ExchangeUrgency.Level3
                                    Case eTransferSpeed.Urgent, eTransferSpeed.Immediate
                                        speed = ExchangeService.ExchangeUrgency.Level4
                                End Select
                                st = ExecutionTimeLogger.Start()
                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionExchangeStateAsync(T, ExchangeTaskState.ExchangeTaskCreate, 0).ConfigureAwait(False)
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP1.SaveTransactionExchangeStateAsync({T.id})", st).ConfigureAwait(False)
                                If T.exchangeProviderType <> eExchangeProviderType.Defi AndAlso forceDeFi(T) Then
                                    Dim cfg = Await SessionBasket.GetDefaultDeFiSettings().ConfigureAwait(False)
                                    T.allowedSlippage = cfg.AllowedSlippage
                                    T.allowedRetries = cfg.AllowedRetries
                                End If
                                If bbFromCoin IsNot Nothing Then
                                    Dim refundWallet = Await ReservePoolMgr.GetPreferredPoolWallet(reserveID, T.fromCoinCode, T.fromNetwork).ConfigureAwait(False)
                                    If refundWallet IsNot Nothing Then
                                        RefundAddress = refundWallet.address
                                    End If
                                End If
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CheckPoint2({T.id})", stStep6).ConfigureAwait(False)
                                st = ExecutionTimeLogger.Start()
                                res = Await GlobalStaffingCrypto.Crypto.ExchangeV2(wa, toAddress, fromAmount, outputAmount, CustomerID, fromCoin, toCoin, P.destinationTransactionNote, nominatedCoin, P.Anonymous,
                                    ExchangeInfo1, taskID, P.exchangeSplit, interWallets, reservesAddress, reserveWallets, taskDestination,
                                    speed, withdrawToBank, useSecondExchange, withdrawDelay, ExchangeInfo2, withdrawToBankExchangeInfo, rWallet, AnonymousExchangeInfo, RefundAddress,
                                    fromAmount, If(Spritz1000, "MATIC", T.Network), cardProvider, iwa, feeToApply, T.allowedSlippage, T.allowedRetries, T.maxAmountOverride, T.estimateCoinAmount, customerInfo).ConfigureAwait(False)
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP2.ExchangeV2({T.id})", st).ConfigureAwait(False)
                            Catch ex As Exception
                                If info.it Is Nothing AndAlso Not String.IsNullOrEmpty(wFrom.App?.ColdStorageID) AndAlso ex.ToString.IndexOf("Account already has pending tasks for") > 0 Then
                                    pList.Clear()
                                    pList.Add(New SqlParameter("@id", T.id))
                                    pList.Add(New SqlParameter("@customerID", CustomerID))
                                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                                    pList.Add(New SqlParameter("@confirmDate", Now))
                                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                                    pList.Add(New SqlParameter("@lastError", "Restarted from Step1 due to busy exchange service and MPC transaction")) ' can see this in SQL Audit
                                    T.confirmStatus = eTransactionStatus.Pending
                                    T.RestartMpcThroughIntermediate = True
                                ElseIf ex.ToString.IndexOf("Timestamp for this request is outside of the recvWindow") > 0 Then
                                    'need to retry
                                    Return False
                                ElseIf res IsNot Nothing AndAlso String.IsNullOrEmpty(res.LastError) = False Then
                                    pList.Add(New SqlParameter("@lastError", res.LastError))
                                Else
                                    pList.Add(New SqlParameter("@lastError", ex.Message))
                                End If
                            End Try
                            If T.confirmStatus = eTransactionStatus.Pending Then
                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
                                Return False
                            End If
                        End If

                        If res Is Nothing Then
                            If pList.FirstOrDefault(Function(x) x.ParameterName = "@lastError")?.Value.ToString = T.LastError Then
                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, T.LastError, ExchangeTaskState.ExchangeTaskCreate).ConfigureAwait(False)
                                If T.errorDelaySeconds = 0 Then T.errorDelaySeconds = 60
                                Return True
                            End If

                            pList.Add(New SqlParameter("@id", T.id))
                            pList.Add(New SqlParameter("@customerID", CustomerID))
                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                            pList.Add(New SqlParameter("@confirmDate", Now))
                            'last error possibly added already as parameter
                            If Not String.IsNullOrWhiteSpace(cancelingReason) AndAlso Not pList.Any(Function(x) x.ParameterName = "@lastError") Then
                                pList.Add(New SqlParameter("@lastError", cancelingReason))
                            End If
                            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
                            Return True
                        Else
                            st = ExecutionTimeLogger.Start()
                            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionExchangeStateAsync(T, ExchangeTaskState.GotExchangeTask, res.TaskID).ConfigureAwait(False)
                            Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP2.SaveTransactionExchangeStateAsync({T.id})", st).ConfigureAwait(False)
                            T.exchangeTicketID = res.TaskID
                            pList.Clear()
                        End If

                        If res.Status = ExchangeTaskStatus.StatusCancelled Then
                            If info?.ip IsNot Nothing Then
                                Dim coin = Coins.FindCoin(T.fromCoinCode, wFrom.network)
                                Await Refund(T, coin, info.ip).ConfigureAwait(False)
                                Await SendChangeToReserve(info.ip, coin).ConfigureAwait(False)
                            Else
                                Await FakeRefund(T).ConfigureAwait(False)
                            End If
                            pList.Add(New SqlParameter("@lastError", res.LastError))
                            newConfirmStatus = eTransactionStatus.Cancelled
                        Else
                            If newConfirmStatus <> eTransactionStatus.Step7 Then
                                toAddress = res.DepositAddress
                                If wa Is Nothing AndAlso Not String.IsNullOrEmpty(toAddress) AndAlso wFrom.IsWalletSource Then
                                    If bbFromCoin IsNot Nothing Then
                                        st = ExecutionTimeLogger.Start()
                                        Dim bp As New BBTransactionProcessor(Customer, T, reserveID, toAddress, FiatCode, fromAmount, False)
                                        bp.rtList.Clear()
                                        'bp.RT = Nothing
                                        Dim status = Await bp.Process(originalFromAmount = -100).ConfigureAwait(False)
                                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP2.bbProcess({T.id})", st).ConfigureAwait(False)
                                        If status = eTransactionStatus.Cancelled Then
                                            Await FakeRefund(T).ConfigureAwait(False)
                                            newConfirmStatus = eTransactionStatus.Cancelled
                                            cancelingReason = If(String.IsNullOrWhiteSpace(bp.LastError), "Unexpected error", bp.LastError)
                                            Try
                                                Await GlobalStaffingCrypto.Crypto.CancelTask(res.TaskID).ConfigureAwait(False)
                                            Catch ex As Exception
                                                Logger.Log("CancelTask", ex)
                                            End Try

                                        End If
                                        If originalFromAmount = -100 Then
                                            pList.Add(New SqlParameter("@fromAmount", fromAmount))
                                            pList.Add(New SqlParameter("@fromAmountFiat", Await CoinRates.ConvertAmountAsync(fromCoin.CoinCode, FiatCode, fromAmount)))
                                        End If
                                        newConfirmStatus = eTransactionStatus.Step7
                                    Else
                                        Dim detail As TransactionDetail = T?.Details.LastOrDefault(Function(x)
                                                                                                       Return String.Compare(x.fromWallet, T.fromAddress, True) = 0 AndAlso
                                                          String.Compare(x.toWallet, T.toAddress, True) = 0 AndAlso
                                                          x.intermediateID = 0 AndAlso
                                                          x.reserveID = 0 AndAlso
                                                          x.investID = 0 AndAlso
                                                          (x.isGas = False OrElse x.fromAmount = fromAmount * CDec(Math.Pow(10, fromCoin.Decimals)))
                                                                                                   End Function)
                                        Dim gasLimit As BigInteger = Nothing
                                        Dim gasSpeed As String = Nothing
                                        If detail IsNot Nothing AndAlso fromCoin.CoinCode.ToLower = "eth" Then
                                            gasLimit = detail.gasLimit
                                            gasSpeed = "Special" & T.id
                                            GlobalStaffingCrypto.Crypto.RecommendedGasPrice(gasSpeed) = detail.gasPrice
                                            detail.toWallet = toAddress
                                        ElseIf detail IsNot Nothing AndAlso fromCoin.isBtcBlockchain Then
                                            gasLimit = detail.gasLimit
                                            detail.toWallet = toAddress
                                        End If
                                        If T.transactionSpeed = eTransferSpeed.Immediate Then
                                            If fromWallet.coin.isEthBlockchain Then
                                                Dim gasPrice = CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fastest"))
                                                gasSpeed = "Special" & T.id.ToString()
                                                GlobalStaffingCrypto.Crypto.RecommendedGasPrice(gasSpeed) = gasPrice
                                            ElseIf fromWallet.coin.isBtcBlockchain Then
                                                Dim gasPrice = CDec(GlobalStaffingCrypto.Crypto.RecommendedFeeRate("fastestBTC"))
                                                gasSpeed = "Special" & T.id.ToString()
                                                GlobalStaffingCrypto.Crypto.RecommendedFeeRate(gasSpeed) = gasPrice
                                            Else
                                                Dim netFromCoin = fromWallet.coin
                                                Dim gasPrice = GlobalStaffingCrypto.Crypto.GetRecommendedFeeRates(netFromCoin, CryptoExtDataHelper.CreateExtData(Customer))("fastest")
                                                gasSpeed = $"Special{T.id}"
                                                GlobalStaffingCrypto.Crypto.GetRecommendedFeeRates(netFromCoin, CryptoExtDataHelper.CreateExtData(Customer))(gasSpeed) = gasPrice
                                            End If
                                        End If
                                        st = ExecutionTimeLogger.Start()
                                        Dim te = Await SendAsync(CN, T, 0, 0, 0, fromWallet.address, fromWallet.privateKey, fromWallet.signerKey, fromWallet.privateKeyID, fromWallet.signerKeyID, toAddress, fromWallet.coin, fromAmount * CDec(Math.Pow(10, fromWallet.coin.Decimals)), gasSpeed, Nothing, False, False, "FundExchange", gasLimit, fromWallet.coin.IsNative AndAlso (originalFromAmount = -100 OrElse T.fromAmountFixed OrElse Not T.toAmountFixed)).ConfigureAwait(False)
                                        Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.CP2.SendAsync({T.id})", st).ConfigureAwait(False)
                                        If te Is Nothing OrElse te.LastError IsNot Nothing Then
                                            If info?.ip IsNot Nothing Then
                                                Dim coin = Coins.FindCoin(T.fromCoinCode, wFrom.network)
                                                Await Refund(T, coin, info.ip).ConfigureAwait(False)
                                                Await SendChangeToReserve(info.ip, coin).ConfigureAwait(False)
                                            Else
                                                Await FakeRefund(T).ConfigureAwait(False)
                                            End If
                                            newConfirmStatus = eTransactionStatus.Cancelled
                                            pList.Add(New SqlParameter("@lastError", te.LastError?.ToString()))
                                            Try
                                                Await GlobalStaffingCrypto.Crypto.CancelTask(res.TaskID).ConfigureAwait(False)
                                            Catch ex As Exception
                                                Logger.Log("CancelTask", ex)
                                            End Try
                                        Else
                                            newConfirmStatus = eTransactionStatus.Step7
                                            pList.Add(New SqlParameter("@txID", te.TxID))
                                            If te.Amount > 0 Then
                                                Dim am = te.Amount / CDec(Math.Pow(10, fromWallet.coin.Decimals))
                                                pList.RemoveAll(Function(x) {"@fromAmount", "@fromAmountFiat"}.Contains(x.ParameterName))
                                                pList.Add(New SqlParameter("@fromAmount", am))
                                                pList.Add(New SqlParameter("@fromAmountFiat", Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromWallet.coin.CoinCode, FiatCode, am).ConfigureAwait(False), 2)))
                                            Else
                                                'If originalFromAmount = -100 Then
                                                pList.RemoveAll(Function(x) {"@fromAmount", "@fromAmountFiat"}.Contains(x.ParameterName))
                                                pList.Add(New SqlParameter("@fromAmount", fromAmount))
                                                pList.Add(New SqlParameter("@fromAmountFiat", Math.Round(Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(fromWallet.coin.CoinCode, FiatCode, fromAmount).ConfigureAwait(False), 2)))
                                                'End If
                                            End If
                                        End If
                                    End If
                                Else
                                    newConfirmStatus = eTransactionStatus.Step7
                                End If
                            End If
                            If newConfirmStatus = eTransactionStatus.Step7 Then
                                st = ExecutionTimeLogger.Start()
                                Await AccountingStep6(T, fromCoin, toCoin, wFrom, toAddress).ConfigureAwait(False)
                                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.AccountingStep6({T.id})", st).ConfigureAwait(False)
                            End If
                        End If
                        If outputAmount > 0 Then
                            pList.Add(New SqlParameter("@toAmount", outputAmount))

                            If T.toCoinCode <> "EUR" AndAlso T.toCoinCode <> "GBP" Then
                                Dim fiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, outputAmount).ConfigureAwait(False)
                                pList.Add(New SqlParameter("@toAmountFiat", fiat))
                            End If

                            If T.toAmountFixed Then
                                pList.RemoveAll(Function(x) {"@fromAmount", "@fromAmountFiat"}.Contains(x.ParameterName))
                                pList.Add(New SqlParameter("@fromAmount", If(fromAmount > 0, fromAmount, T.fromAmount)))
                                pList.Add(New SqlParameter("@fromAmountFiat", Await CoinRates.ConvertAmountAsync(fromWallet.coin.CoinCode, FiatCode, If(fromAmount > 0, fromAmount, T.fromAmount)).ConfigureAwait(False)))
                            End If
                        End If
                        If bbFromCoin Is Nothing AndAlso newConfirmStatus = eTransactionStatus.Step7 AndAlso originalFromAmount <> If(fromAmount > 0, fromAmount, T.fromAmount) AndAlso pList.FirstOrDefault(Function(x) x.ParameterName = "@fromAmount") Is Nothing Then
                            pList.Add(New SqlParameter("@fromAmount", If(fromAmount > 0, fromAmount, T.fromAmount)))
                            If pList.FirstOrDefault(Function(x) x.ParameterName = "@fromAmountFiat") Is Nothing Then
                                pList.Add(New SqlParameter("@fromAmountFiat", Await CoinRates.ConvertAmountAsync(fromCoin.CoinCode, FiatCode, fromAmount).ConfigureAwait(False)))
                            End If
                        End If
                    End If
                End If
            End If
            If newConfirmStatus <> eTransactionStatus.Step6 Then

                If newConfirmStatus = eTransactionStatus.Complete Then
                    Throw New Exception("unexpected Complete status, step6. id:" & T.id)
                End If

                If Not String.IsNullOrWhiteSpace(cancelingReason) AndAlso Not pList.Any(Function(x) x.ParameterName = "@lastError") Then
                    pList.Add(New SqlParameter("@lastError", cancelingReason))
                End If
                If info.it IsNot Nothing Then
                    'remove the parameters that change fromAmount because there was an intermediate transaction that is already set correctly fromAmount and the new fromAmount belongs to the intermediate wallet
                    pList.RemoveAll(Function(x) x.ParameterName = "@fromAmount" OrElse x.ParameterName = "@fromAmountFiat")
                End If
                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                pList.Add(New SqlParameter("@confirmDate", Now))
                st = ExecutionTimeLogger.Start()
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
                Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step6.spSaveTransaction({T.id})", st).ConfigureAwait(False)
            End If

            If newConfirmStatus = eTransactionStatus.Cancelled Then
                Try
                    GlobalStaffing.Notifications.SendPaymentStatusNotification(Customer.themeURL, CustomerID, T.type, P?.ID, wFrom?.appGroupID, wTo?.appGroupID, T.fromAmountFiat, newConfirmStatus)
                Catch ex As Exception
                    Logger.Log("PendingTransactionHandler.runAsync ProcessStep6 customerID: " & CustomerID & " / tID: " & T.id, ex)
                End Try
            End If

            Return (newConfirmStatus = eTransactionStatus.Step7)
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function GetMasterUserInfo(customer As Customer) As Task(Of DataRow)
        Dim DS = Await DB.ExecuteDSAsyncV2(CN, "spGetUser", {New SqlParameter("@customerID", customer.ID), New SqlParameter("@userID", customer.MasterUserID)}).ConfigureAwait(False)
        If DS.Tables(0).Rows.Count = 0 Then Throw New Exception("Master user not found")
        Dim R = DS.Tables(0).Rows(0)
        Return R
    End Function

    Private Function forceDeFi(T As Transaction) As Boolean
        Select Case T.exchangeProviderType
            Case eExchangeProviderType.Defi
                Return True
            Case eExchangeProviderType.None
                If Customer.ExchangeProviderAppID > 0 Then Return False
            Case eExchangeProviderType.UserExchange
                Return False
        End Select
        Return If(reserveID = 6, True, False)
    End Function

    Public Shared Async Function GetSystemExchangeID() As Task(Of ExchangeService.Exchange)
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsyncV2(CN, "spGetSystemExchangeID").ConfigureAwait(False)
        Return GlobalStaffing.Common.ConvertInteger(DT.Rows(0)("systemExchangeID"))
    End Function

    Protected Friend Async Function ProcessStep7(T As Transaction) As Task
        SubTask.Enter("ProcessStep7")
        Try

            'waiting for sending coins to destination
            Dim pList As New List(Of SqlParameter)
            Dim cancelingReason As String = Nothing
            Dim themeURL As String = Customer.themeURL
            Dim Wfrom = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
            Dim Wto = FindWallet(T.toAddress, T.toCoinCode, T.Network)
            If Wfrom IsNot Nothing Then T.fromWallet = Wfrom

            If Wfrom Is Nothing AndAlso T.type = eTransactionType.Consolidation Then
                Wfrom = Await FindFromWalletAsync(T).ConfigureAwait(False)
                If Wfrom.customerID <> CustomerID Then
                    themeURL = (Await ServiceFactory.GetCustomerService().GetById(Wfrom.customerID).ConfigureAwait(False)).themeURL
                End If
            End If
            If Wfrom Is Nothing AndAlso T.type = eTransactionType.ForwardIncoming Then
                Wfrom = FindWalletFromInvoice(T)
            End If
            Dim fromCoin = Coins.FindCoin(T.fromCoinCode, Wfrom.network)
            Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
            Dim Spritz1000 = T.fromAmountFiat >= SessionBasket.SpritzPolygonThreshold AndAlso (P.Type = eDestinationProfileType.SpritzBank OrElse P.Type = eDestinationProfileType.SpritzBill OrElse P.Type = eDestinationProfileType.SpritzCard)
            Dim coin = fromCoin
            If coin.isbbEthBlockchain Then
                coin = Coins.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.fromCoinCode.ToLower AndAlso x.Network = Wfrom.network)
            End If
            Dim info = Await FindIntermediateProfile(T).ConfigureAwait(False)
            Dim newConfirmStatus As eTransactionStatus = eTransactionStatus.Step7
            If Wfrom.typeID <> eAccountType.Exchange AndAlso P.Type <> eDestinationProfileType.BitPay AndAlso
                P.Type <> eDestinationProfileType.BitRefill AndAlso (Spritz1000 OrElse (P.Type <> eDestinationProfileType.SpritzBill AndAlso
                P.Type <> eDestinationProfileType.SpritzBank AndAlso P.Type <> eDestinationProfileType.SpritzCard)) AndAlso
                Not ReservePoolMgr.IsWyreReserveNeeded(Wfrom.App) AndAlso
                ((T.fromAddress <> T.toAddress OrElse T.type = eTransactionType.Consolidation) AndAlso (T.fromCoinCode.ToLower = T.toCoinCode.ToLower OrElse T.exchangeProviderType <> eExchangeProviderType.Defi)) AndAlso
                T.toCoinCode.ToLower <> "xrp" AndAlso Not forceDeFi(T) Then
                If Not String.IsNullOrEmpty(Wfrom.bbAddress) Then
                    Dim toAddress = Nothing
                    If T.exchangeTicketID > 0 Then
                        Dim rslt As ExchangeTaskResult = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(T.exchangeTicketID, ChargeNetworkFee(T, Wfrom), 10).ConfigureAwait(False)
                        toAddress = rslt?.DepositAddress
                        If rslt.Status = ExchangeTaskStatus.StatusCancelled Then
                            If T.cancelBy > 0 Then
                                cancelingReason = "cancelled by user"
                            Else
                                cancelingReason = $"cancelled by exchange service {If(Not String.IsNullOrEmpty(rslt.LastError), ":" & rslt.LastError, "")}"
                            End If
                            newConfirmStatus = eTransactionStatus.Cancelled
                        End If
                    End If

                    Dim bp As New BBTransactionProcessor(Customer, T, reserveID, toAddress, FiatCode, 0, False)
                    If GasMgr.IsGasPriceReady(bp.rCoin.Network) = False Then
                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "Gas price not ready").ConfigureAwait(False)
                        'Await ExecutionTimeLogger.Stop($"TransactionProcessor.Step7.GasPriceNotReady({T.id})", st).ConfigureAwait(False)
                        Return
                    End If

                    If newConfirmStatus = eTransactionStatus.Cancelled Then
                        Await bp.CancelRefund(True, True).ConfigureAwait(False)
                    Else
                        If bp.RT Is Nothing OrElse bp.RT.confirmStatus <> eTransactionStatus.Cancelled Then
                            Dim status = Await bp.Process().ConfigureAwait(False)
                            If status = eTransactionStatus.Cancelled Then
                                Await SaveErrorInTransaction(T, If(String.IsNullOrWhiteSpace(bp.LastError), "Unexpected error", bp.LastError))
                                Return
                            ElseIf status = eTransactionStatus.Complete Then
                                T.txID = bp.RT.txID
                            Else
                                Return
                            End If
                        ElseIf bp.RT?.confirmStatus = eTransactionStatus.Complete Then
                            T.txID = bp.RT.txID
                        End If
                    End If
                End If

                If newConfirmStatus <> eTransactionStatus.Cancelled Then
                    Dim completedLst = T.Details.Where(Function(x) x.isGas = False AndAlso (x.Status.HasValue = False OrElse x.Status = True) AndAlso x.intermediateID = 0 AndAlso x.fromCoinCode.ToLower = coin.CoinCode.ToLower AndAlso x.Network.ToLower = coin.Network.ToLower).ToList
                    If completedLst.Count > 1 Then
                        completedLst.ForEach(Async Sub(x)
                                                 Dim teTest = Await GlobalStaffingCrypto.Crypto.GetTransactionByHash(coin, x.txID, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                                                 If teTest IsNot Nothing AndAlso teTest.BlockNumber > 0 Then
                                                     x.Status = True
                                                 Else
                                                     x.Status = False
                                                     Await SaveTransactionDetailStatus(CN, eTransactionStatus.Cancelled, x).ConfigureAwait(False)
                                                 End If
                                             End Sub)
                    End If
                    Dim details = completedLst.LastOrDefault(Function(x) x.isGas = False AndAlso (x.Status.HasValue = False OrElse x.Status = True))
                    Dim TE As New TransferEvent(coin, If(details IsNot Nothing, details.txID, T.txID)) With {.RawTx = details?.rawTx}
                    Dim pk As String = Nothing
                    If Not String.IsNullOrEmpty(details?.privateKeyID) Then
                        pk = Await GlobalStaffing.Common.GetVaultStringAsync(details.privateKeyID).ConfigureAwait(False)
                    End If
                    Dim confNeeded = If(T.type = eTransactionType.Consolidation, 1, 2)
                    Dim tsr = Await GlobalStaffingCrypto.Crypto.GetTransactionStatusAsync(TE, pk, coin, confNeeded, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                    newConfirmStatus = tsr.Status
                    If newConfirmStatus = eTransactionStatus.Unknown OrElse newConfirmStatus = eTransactionStatus.Processing OrElse newConfirmStatus = eTransactionStatus.Cancelled Then
                        Dim adjuster = New AdjustTransactionHandler
                        adjuster.CoinList = Await CommonHandlerBase.GetCoinList.ConfigureAwait(False)
                        details = Await adjuster.FindExecutedTransaction(details, T.Details).ConfigureAwait(False)
                        If details IsNot Nothing Then
                            pList.Add(New SqlParameter("@txID", details.txID))
                            If newConfirmStatus = eTransactionStatus.Cancelled Then newConfirmStatus = eTransactionStatus.Step7
                        End If
                        If newConfirmStatus <> eTransactionStatus.Cancelled Then newConfirmStatus = eTransactionStatus.Step7
                    End If

                    If newConfirmStatus = eTransactionStatus.Processing Then
                        pList.Add(New SqlParameter("@lastError", $"Waiting: exchange confirmations({tsr.ConfirmationCount})"))
                        newConfirmStatus = eTransactionStatus.Step7
                    ElseIf newConfirmStatus = eTransactionStatus.Complete Then
                        Await GlobalStaffingCrypto.Crypto.SetExchangeTaskDepositDetails(T.exchangeTicketID, TE.TxID)
                        newConfirmStatus = eTransactionStatus.SentToDestination
                        Dim txdetails = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(TE.TxID, coin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                        If coin.IsNative AndAlso String.IsNullOrEmpty(Wfrom.bbAddress) Then
                            If info.it Is Nothing Then
                                T.fromAmount += FeeHelper.GetGasAmount(txdetails, coin)
                                pList.Add(New SqlParameter("@fromamount", T.fromAmount))
                            End If
                        Else
                            Dim gasUsedFiat As Decimal = Await FeeHelper.GetGasFiat(txdetails, coin, FiatCode)
                            If T.type = eTransactionType.ServiceReplenish Then
                                Await InsertTransactionFeeAsync(T.id, 0, T.fromAmountFiat, T.fromAmountFiat - gasUsedFiat, eTransactrionFeeType.Gas, TE.TxID, 0).ConfigureAwait(False)
                                SessionBasket.AvailableFeeFunds(CustomerID) = Nothing
                            End If
                        End If
                        Await AccountingStep7(T, fromCoin, Wfrom, txdetails)
                    ElseIf newConfirmStatus = eTransactionStatus.Cancelled Then
                        ' check if Anton really didn't get coins
                        If info.ip IsNot Nothing Then
                            If Customer.allowGasReplenish Then
                                Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, info?.it?.ID, 0, 0, HandlerBase.GetReplenishmentConfig(eReplenishmentType.Intermediate, C:=Nothing), If(coin.isBtcBlockchain, info.ip.entryWalletBTC, info.ip.entryWallet), FiatCode, 0, coin, "", False).ConfigureAwait(False)
                                If coin.CoinCode.ToLower <> "btc" AndAlso String.IsNullOrEmpty(id) Then
                                    Return
                                End If
                            End If

                            Await Refund(T, coin, info.ip).ConfigureAwait(False)
                            Await SendChangeToReserve(info.ip, coin).ConfigureAwait(False)
                        Else
                            Await FakeRefund(T.id).ConfigureAwait(False)
                        End If
                        If T.reserveProfileID <> 0 Then
                            Dim dtip = Await GetIntermediateProfile(T.reserveProfileID).ConfigureAwait(False)
                            If dtip.Rows.Count > 0 Then
                                info.ip = New IntermediateProfile(dtip.Rows(0))
                                Dim reserveCoin = Coins.FindCoin(T.toCoinCode, T.Network)

                                Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, HandlerBase.GetReplenishmentConfig(eReplenishmentType.Intermediate, C:=Nothing), If(coin.isBtcBlockchain, info.ip.entryWalletBTC, info.ip.entryWallet), FiatCode, 0, coin, "", False).ConfigureAwait(False)
                                If coin.CoinCode.ToLower <> "btc" AndAlso String.IsNullOrEmpty(id) Then
                                    Return
                                End If

                                Await SendChangeToReserve(info.ip, reserveCoin).ConfigureAwait(False)
                            End If
                        End If
                        Await GlobalStaffingCrypto.Crypto.CancelTask(T.exchangeTicketID).ConfigureAwait(False)
                    End If

                    If newConfirmStatus <> eTransactionStatus.Step7 Then
                        Dim detail = T.Details.LastOrDefault(Function(x) String.Compare(x.txID, T.txID, True) = 0)
                        Await SaveTransactionDetailStatus(CN, If(newConfirmStatus = eTransactionStatus.Cancelled, eTransactionStatus.Cancelled, eTransactionStatus.Complete), detail).ConfigureAwait(False)
                    End If
                End If
            Else
                Dim clientIsOnline As Boolean = False
                If Not String.IsNullOrEmpty(Wfrom.App.ColdStorageID) Then
                    Dim mrs = ServiceFactory.GetMpcRequestsService()
                    clientIsOnline = mrs.IsClientSignerOnline(T.id)
                End If
                Dim result As ExchangeTaskResult
                If T.exchangeTicketID = -2 Then 'must be cancelled due to validation error during submit
                    result = New ExchangeTaskResult With {.State = ExchangeTaskState.Cancelled}
                Else
                    result = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(T.exchangeTicketID, ChargeNetworkFee(T, Wfrom), 10, clientIsOnline).ConfigureAwait(False)
                End If
                If result.Status = ExchangeTaskStatus.StatusInProgress Then
                    If T.cancelBy > 0 OrElse SessionBasket.TransactionCancelPending(T.id) Then
                        'Await GlobalStaffingCrypto.Crypto.CancelTask(T.exchangeTicketID).ConfigureAwait(False)
                    ElseIf result.ResumeWaitFor = 1 AndAlso T.exchangePauseReason <> 1 AndAlso String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                        pList.Add(New SqlParameter("@exchangePauseReason", result.ResumeWaitFor))
                    ElseIf result.ResumeWaitFor = 1 AndAlso T.exchangePauseReason = 1 AndAlso Not String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                        Await GlobalStaffingCrypto.Crypto.ResumeExchange(T.exchangeTicketID, T.WithdrawInvoiceID).ConfigureAwait(False)
                    ElseIf result.ResumeWaitFor = 0 AndAlso T.exchangePauseReason = 1 AndAlso Not String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                        pList.Add(New SqlParameter("@exchangePauseReason", 0))
                    End If
                    'If T.toAddress.StartsWith("DebitCard:") AndAlso result.LastError = "Not enough gas" Then
                    If (result.LastError = "Not enough gas" OrElse result.LastError = "Insufficient funds to create allowance") AndAlso fromCoin.Network.ToLower = "eth" Then
                        Dim ethamount As Decimal = If(fromCoin.CoinCode.ToLower = "eth", T.fromAmount, 0)
                        Dim fromAddress As String = T.fromAddress
                        Dim replCfg = GetReplenishmentConfig(eReplenishmentType.Regular, Wfrom)
                        If T.type = eTransactionType.Consolidation Then replCfg = HandlerBase.GetReplenishmentConfig(eReplenishmentType.Reserve, C:=Nothing) ' for consolidation use system replenishment source only
                        If Customer.allowGasReplenish AndAlso info?.wallet IsNot Nothing AndAlso (T.exchangeProviderType = eExchangeProviderType.Defi OrElse P.Type = eDestinationProfileType.SpritzBank OrElse P.Type = eDestinationProfileType.SpritzBill OrElse P.Type = eDestinationProfileType.SpritzCard) Then
                            fromAddress = info.wallet.address
                            replCfg = HandlerBase.GetReplenishmentConfig(eReplenishmentType.Intermediate, Customer) ' take gas from app, then from customer, then from system intermediate
                        ElseIf Not String.IsNullOrEmpty(T.fromWalletBB) Then
                            Dim list = Await ReservePoolMgr.GetReserveTransactions(T.id).ConfigureAwait(False)
                            If list.Count = 1 Then
                                fromAddress = list.First.fromWallet
                                replCfg = HandlerBase.GetReplenishmentConfig(eReplenishmentType.Reserve, C:=Nothing) ' for BB reserves use system replenishment source only
                            End If
                        End If
                        If T.Details.FirstOrDefault(Function(x) x.toWallet.ToLower = fromAddress.ToLower AndAlso x.isGas = 1 AndAlso x.Status.HasValue = False) Is Nothing Then
                            Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, replCfg, fromAddress, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, PendingTransactionHandler.ethcoin.Decimals))), fromCoin, T.toAddress, False).ConfigureAwait(False)
                        End If
                        pList.Add(New SqlParameter("@lastError", $"Requesting more gas"))
                    ElseIf result.LastError <> "" Then
                        pList.Add(New SqlParameter("@lastError", result.LastError))
                    End If
                End If
                If result.Transactions?.Any(Function(x) x.AwaitingSignature) Then

                    If Not String.IsNullOrEmpty(result.LastError) AndAlso result.State <> ExchangeTaskState.Complete AndAlso result.State <> ExchangeTaskState.Cancelled Then
                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, result.LastError, result.Status, T.exchangeTicketID).ConfigureAwait(False)
                        'Return
                    End If

                    For Each tx As ExchangeTaskResult.TransactionInfo In result.Transactions.Where(Function(x) x.AwaitingSignature)
                        Dim D = T.Details.FirstOrDefault(Function(x) x.groupID = tx.GroupID)
                        If D Is Nothing Then
                            Dim fc = Coins.FindCoin(tx.FromCoinCode, tx.Network)
                            D = New TransactionDetail With {
                                .id = If(D IsNot Nothing AndAlso tx.RawTx <> D.rawTx, D.id, 0),
                                .transactionID = T.id,
                                .rawTx = tx.RawTx,
                                .fromWallet = tx.FromAddress,
                                .toWallet = tx.ToAddress,
                                .fromCoinCode = tx.FromCoinCode,
                                .fromAmount = tx.Amount * Math.Pow(10, fc.Decimals),
                                .gasLimit = tx.GasLimit,
                                .gasPrice = tx.GasPrice,
                                .nonce = tx.Nonce,
                                .isGas = 0,
                                .groupID = tx.GroupID,
                                .privateKeyID = Wfrom.PrivateKeyID,
                                .signerKeyID = Wfrom.SignerKeyID,
                                .lastError = tx.Description,
                                .Network = tx.Network,
                                .SignStatus = eSignTransactionStatus.NotSigned,
                                .FiatCode = FiatCode
                            }
                            Dim DTl = Await SaveTransactionDetail(D).ConfigureAwait(False)
                            D.id = CInt(DTl.Rows(0)("id"))
                            T.Details.Add(D)
                        End If
                    Next
                    PopulateMPCDetailsForSigningDefi(T, result)
                    T.ExchangeStateDate = Now

                    For Each N In T.Details.Select(Function(x) x.nonce).Distinct.OrderBy(Function(y) y)
                        Dim D = T.Details.Where(Function(x) x.nonce = N AndAlso Not x.isGas AndAlso Val(x.groupID) > 0).OrderByDescending(Function(y) CInt(y.groupID)).FirstOrDefault()
                        If D IsNot Nothing AndAlso String.IsNullOrEmpty(D.txID) AndAlso D.Status Is Nothing Then
                            Dim coinl = Coins.FindCoin(D.fromCoinCode, D.Network)
                            Dim PK = Await GlobalStaffing.Common.GetVaultStringAsync(D.privateKeyID).ConfigureAwait(False)
                            Dim SK = Nothing
                            If Not String.IsNullOrEmpty(D.signerKeyID) Then
                                SK = Await GlobalStaffing.Common.GetVaultStringAsync(D.signerKeyID).ConfigureAwait(False)
                            End If
                            If coinl.IsNative = False Then
                                Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Customer.themeURL, T, 0, 0, 0, GetReplenishmentConfig(eReplenishmentType.Regular, Wfrom), D.fromWallet, FiatCode, 0, coin, T.toAddress, True).ConfigureAwait(False)
                            End If

                            Dim te = Await SendAsync(CN, T, D.intermediateID, D.reserveID, D.investID, D.fromWallet, PK, SK, D.privateKeyID, D.signerKeyID, D.toWallet, coin, D.fromAmount, Nothing, Nothing, D.isGas, False, D.groupID, Nothing, False, dontSend:=False).ConfigureAwait(False)
                            Await GlobalStaffingCrypto.Crypto.SetExchangeTaskDetails(T.exchangeTicketID, D.groupID, te?.TxID, te?.RawTx, te?.LastError?.Message).ConfigureAwait(False)
                            If te?.LastError IsNot Nothing OrElse (te.RawTx.Contains("message") = False AndAlso String.IsNullOrEmpty(te?.TxID)) Then
                                Dim bal = CDec(Await GetBalanceAsync(Wfrom, coinl).ConfigureAwait(False))
                                If bal < D.fromAmount OrElse (te?.LastError IsNot Nothing AndAlso te.LastError.ToString().IndexOf("Not enough funds") >= 0) Then
                                    T.LastError = $"Not enough balance to complete transaction. Required: {D.fromAmount / CDec(Math.Pow(10, coinl.Decimals))}, Awailable: {CDec(bal) / CDec(Math.Pow(10, coinl.Decimals))}"
                                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, T.LastError, exchangeTicketId:=T.exchangeTicketID).ConfigureAwait(False)
                                    Return
                                End If
                                If te?.LastError IsNot Nothing AndAlso te.LastError.Message.IndexOf("toAddress") >= 0 Then
                                    T.LastError = te.LastError.Message
                                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, T.LastError, exchangeTicketId:=T.exchangeTicketID).ConfigureAwait(False)
                                    Return
                                End If
                                Throw New Exception("Error on process MPC transaction in SendAsync", te?.LastError)
                            End If
                        End If
                    Next

                End If
                If P.Anonymous <> eAnonymousType.None AndAlso T.toCoinCode.ToLower <> "btc" Then

                    If info.ip Is Nothing OrElse result.Status = ExchangeTaskStatus.StatusCancelled Then
                        ' this state by Anton means exchange service did not get any coins from source and real refund required if we are using intermediate wallet
                        If T.cancelBy > 0 Then
                            cancelingReason = "cancelled by user"
                        Else
                            cancelingReason = $"cancelled by exchange service {If(Not String.IsNullOrEmpty(result.LastError), ":" & result.LastError, "")}"
                        End If
                        newConfirmStatus = eTransactionStatus.Cancelled
                        'check if anton didn't really take coins
                        If String.IsNullOrEmpty(result.txID) Then
                            If info.ip IsNot Nothing Then
                                If result.Transactions Is Nothing OrElse
                                    (result.Transactions.FirstOrDefault(Function(x) (coin.isBtcBlockchain AndAlso x.FromAddress = info.ip.entryWalletBTC OrElse coin.isEthBlockchain AndAlso x.FromAddress.ToLower = info.ip.entryWallet.ToLower) AndAlso String.IsNullOrEmpty(x.TxId) = False) Is Nothing) Then
                                    Await Refund(T, coin, info.ip).ConfigureAwait(False)
                                    Await SendChangeToReserve(info.ip, coin).ConfigureAwait(False)
                                Else
                                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "The coins have sent to exchange service. Wait for refund").ConfigureAwait(False)
                                End If
                            ElseIf info.it IsNot Nothing Then
                                ' refund defi transaction
                                'check if defi reserve wallet has enough balance 
                                Dim bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(info.wallet.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                                If bal >= info.it.amount Then
                                    Await Refund(T, coin, info.wallet, info.it.amount).ConfigureAwait(False)
                                Else
                                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "The coins have spent from defi wallet. Refund isn't possible").ConfigureAwait(False)
                                End If
                            Else
                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "Missing refund possible. Point #1").ConfigureAwait(False)
                            End If
                        Else
                            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "The coins have sent to exchange service. Wait for refund").ConfigureAwait(False)
                        End If
                    Else
                        If result.SentToDestination AndAlso Not String.IsNullOrEmpty(result.txID) Then
                            newConfirmStatus = eTransactionStatus.SentToDestination
                        End If
                    End If
                Else
                    If result.Status = ExchangeTaskStatus.StatusCancelled Then
                        ' this state by Anton means exchange service did not get any coins from source and real refund required if we are using intermediate wallet
                        If T.cancelBy > 0 Then
                            cancelingReason = "cancelled by user"
                        Else
                            cancelingReason = $"cancelled by exchange service {If(Not String.IsNullOrEmpty(result.LastError), ":" & result.LastError, "")}"
                        End If
                        newConfirmStatus = eTransactionStatus.Cancelled
                        ' check if Anton really didn't get coins
                        If String.IsNullOrEmpty(result.txID) OrElse T.exchangeProviderType = eExchangeProviderType.Defi Then
                            If info.ip IsNot Nothing Then
                                If Customer.allowGasReplenish Then
                                    Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, info?.it?.ID, 0, 0, GetReplenishmentConfig(eReplenishmentType.Intermediate, wallet:=Nothing), If(coin.isBtcBlockchain, info.ip.entryWalletBTC, info.ip.entryWallet), FiatCode, 0, coin, "", False).ConfigureAwait(False)
                                    If coin.CoinCode.ToLower <> "btc" AndAlso String.IsNullOrEmpty(id) Then
                                        Return
                                    End If
                                End If

                                Await Refund(T, coin, info.ip).ConfigureAwait(False)
                                Await SendChangeToReserve(info.ip, coin).ConfigureAwait(False)
                            ElseIf info.it IsNot Nothing Then
                                Dim refundAmount = info.it.amount
                                If fromCoin.IsNative Then
                                    Dim s = result.OriginalStatus.WalletBalanceSettlements.FirstOrDefault(Function(x) x.Wallet.ToLower = info.wallet.address.ToLower AndAlso x.Coin.ToLower = fromCoin.CoinCode.ToLower AndAlso x.Network.ToLower = fromCoin.Network.ToLower)
                                    If s IsNot Nothing Then
                                        refundAmount -= s.Amount
                                    End If
                                End If
                                ' refund defi transaction
                                'check if defi reserve wallet has enough balance 
                                Dim bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(info.wallet.address, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
                                If bal >= refundAmount Then
                                    Await Refund(T, coin, info.wallet, refundAmount).ConfigureAwait(False)
                                Else
                                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "The coins have spent from defi wallet. Refund isn't possible").ConfigureAwait(False)
                                End If

                            ElseIf Not String.IsNullOrEmpty(Wfrom.bbAddress) Then
                                Dim bp As New BBTransactionProcessor(Customer, T, reserveID, Nothing, FiatCode, 0, False)
                                Await bp.CancelRefund(True, True).ConfigureAwait(False)
                            Else
                                Await FakeRefund(T.id).ConfigureAwait(False)
                                If fromCoin.IsNative Then
                                    Dim s = result.OriginalStatus.WalletBalanceSettlements.FirstOrDefault(Function(x) x.Wallet.ToLower = Wfrom.address.ToLower AndAlso x.Coin.ToLower = fromCoin.CoinCode.ToLower AndAlso x.Network.ToLower = fromCoin.Network.ToLower)
                                    If s IsNot Nothing AndAlso s.Amount > 0 Then
                                        'fake refund will refund original amount and we add spent amount of gas to subtract this amount from the wallet 
                                        pList.Add(New SqlParameter("@fromAmount", T.fromAmount + s.Amount))
                                        T.fromAmount += s.Amount
                                    End If
                                End If
                            End If
                            If T.reserveProfileID <> 0 Then
                                Dim dtip = Await GetIntermediateProfile(T.reserveProfileID).ConfigureAwait(False)
                                If dtip.Rows.Count > 0 Then
                                    info.ip = New IntermediateProfile(dtip.Rows(0))
                                    Dim reserveCoin = Coins.FindCoin(T.toCoinCode, T.Network)
                                    If Customer.allowGasReplenish Then
                                        Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(themeURL, T, 0, 0, 0, GetReplenishmentConfig(eReplenishmentType.Intermediate, wallet:=Nothing), If(coin.isBtcBlockchain, info.ip.entryWalletBTC, info.ip.entryWallet), FiatCode, 0, coin, "", False).ConfigureAwait(False)
                                        If coin.CoinCode.ToLower <> "btc" AndAlso String.IsNullOrEmpty(id) Then
                                            Return
                                        End If
                                    End If
                                    Await SendChangeToReserve(info.ip, reserveCoin).ConfigureAwait(False)
                                End If
                            End If
                        Else
                            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "Missing refund possible. Point #2").ConfigureAwait(False)
                        End If
                    ElseIf result.SentToDestination AndAlso Not String.IsNullOrEmpty(result.txID) Then
                        newConfirmStatus = eTransactionStatus.SentToDestination
                    End If
                End If
                If String.IsNullOrEmpty(result.txID) AndAlso (newConfirmStatus = eTransactionStatus.Complete OrElse newConfirmStatus = eTransactionStatus.SentToDestination) Then
                    newConfirmStatus = eTransactionStatus.Step7
                End If
                If newConfirmStatus = eTransactionStatus.Complete OrElse newConfirmStatus = eTransactionStatus.SentToDestination Then
                    If String.IsNullOrEmpty(Wfrom.App.ColdStorageID) = False AndAlso T.exchangeProviderType = eExchangeProviderType.Defi Then
                        MarkMPCDetailsAsFinished(T.id, result)
                    End If

                    newConfirmStatus = eTransactionStatus.SentToDestination
                    If Not String.IsNullOrEmpty(T.txIDBB) AndAlso info?.it Is Nothing Then
                        Dim bp As New BBTransactionProcessor(Customer, T, reserveID, Nothing, FiatCode)
                        If bp.RT.txID <> result.txID Then
                            Await bp.SetReserveTransactionHash(result.txID).ConfigureAwait(False)
                        End If
                        Dim status = Await bp.Process().ConfigureAwait(False)
                        If status <> eTransactionStatus.Complete AndAlso status <> eTransactionStatus.Cancelled Then
                            newConfirmStatus = eTransactionStatus.Step7
                        End If
                        If status = eTransactionStatus.Cancelled Then
                            Await SaveErrorInTransaction(T, If(String.IsNullOrWhiteSpace(bp.LastError), "Unexpected error", bp.LastError))
                            Throw New Exception("Failed to finish reserve and BB transactions")
                        End If
                    End If
                End If
                pList.Add(New SqlParameter("@exchangeState", result.State))
            End If

            If newConfirmStatus = eTransactionStatus.Step7 AndAlso T.cancelBy > 0 Then
                Await GlobalStaffingCrypto.Crypto.CancelTask(T.exchangeTicketID).ConfigureAwait(False)
            End If

            If Not String.IsNullOrEmpty(cancelingReason) AndAlso Not pList.Any(Function(x) x.ParameterName = "@lastError") Then
                pList.Add(New SqlParameter("@lastError", cancelingReason))
            End If
            Dim pErr = pList.FirstOrDefault(Function(x) x.ParameterName = "@lastError")
            If pErr IsNot Nothing AndAlso newConfirmStatus = eTransactionStatus.Step7 Then
                Dim pState = pList.FirstOrDefault(Function(x) x.ParameterName = "@exchangeState")
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, pErr.Value, pState?.Value).ConfigureAwait(False)
                Return
            End If
            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))

            Dim DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)

            If newConfirmStatus = eTransactionStatus.Cancelled OrElse newConfirmStatus = eTransactionStatus.Complete Then
                Try
                    If SkipNotification(T) = False Then
                        GlobalStaffing.Notifications.SendPaymentStatusNotification(Customer.themeURL, CustomerID, T.type, P?.ID, Wfrom?.appGroupID, Wto?.appGroupID, T.fromAmountFiat, newConfirmStatus)
                    End If
                Catch ex As Exception
                    Logger.Log("PendingTransactionHandler.runAsync ProcessStep7 customerID: " & CustomerID & " / tID: " & T.id, ex)
                End Try
            End If

            If newConfirmStatus = eTransactionStatus.SentToDestination AndAlso T.ActiveTransactions = 1 Then
                Dim fromWallet = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
                If fromWallet IsNot Nothing AndAlso (fromWallet.App.clearGas = eChoice.Yes OrElse fromWallet.App.clearGas = eChoice.Auto AndAlso CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice(Nothing)) <= EthGasPriceForClearGas) Then
                    Dim repl = ReplenishmentHandler.GetReplenishmentForNetwork(Me.Customer.themeURL, CryptoCoin.NetworkEth, eReplenishmentType.Regular)
                    Await SendGasToReserve(repl, fromWallet.address, fromWallet.PrivateKey, fromWallet.SignerKey, fromWallet.PrivateKeyID, fromWallet.SignerKeyID, T.fromCoinCode, CustomerID, CN).ConfigureAwait(False)
                End If
            End If

        Finally
            SubTask.Exit()
        End Try
    End Function

    Protected Friend Async Function ProcessStep8(T As Transaction) As Task
        SubTask.Enter("ProcessStep8")
        Try

            'waiting for results from exchange

            'If T.confirmDate.AddMinutes(1) < Now Then
            Dim errText As String = Nothing
            Dim Wfrom = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
            Dim Wto = FindWallet(T.toAddress, T.toCoinCode, T.Network)
            If Wfrom IsNot Nothing Then T.fromWallet = Wfrom

            If Wfrom Is Nothing AndAlso T.type = eTransactionType.Consolidation Then
                Wfrom = Await FindFromWalletAsync(T).ConfigureAwait(False)
            End If
            If Wfrom Is Nothing AndAlso T.type = eTransactionType.ForwardIncoming Then
                Wfrom = FindWalletFromInvoice(T)
            End If
            Dim fromCoin = Coins.FindCoin(T.fromCoinCode, Wfrom.network)
            Dim toCoin = Coins.FindCoin(T.toCoinCode, T.Network)
            If fromCoin.isbbEthBlockchain Then
                fromCoin = Coins.FirstOrDefault(Function(x) x.bbCoinCode.ToLower = T.fromCoinCode.ToLower AndAlso x.Network.ToLower = Wfrom.network.ToLower)
            End If
            Dim result As ExchangeTaskResult
            If T.exchangeTicketID = -2 Then 'must be cancelled due to validation error during submit
                result = New ExchangeTaskResult With {.State = ExchangeTaskState.Cancelled}
            Else
                result = Await GlobalStaffingCrypto.Crypto.GetExchangeStatusAsync(T.exchangeTicketID, ChargeNetworkFee(T, Wfrom), 10).ConfigureAwait(False)
            End If
            Dim cancelingReason As String = Nothing
            Dim newConfirmStatus = eTransactionStatus.SentToDestination
            Dim pList As New List(Of SqlParameter)
            Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
            Dim fromAmount As Decimal = T.fromAmount
            If Not String.IsNullOrEmpty(result.LastError) Then
                If result.LastError.IndexOf("temporarily locked") >= 0 Then
                    errText = "Waiting confirmation from exchange service"
                Else
                    errText = result.LastError
                End If
            End If
            If result.Status = ExchangeTaskStatus.StatusInProgress Then
                'If T.cancelBy > 0 OrElse SessionBasket.TransactionCancelPending(T.id) Then
                '    Await GlobalStaffingCrypto.Crypto.CancelTask(T.exchangeTicketID).ConfigureAwait(False)
                'End If
                If result.ResumeWaitFor = 1 AndAlso T.exchangePauseReason <> 1 AndAlso String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    pList.Add(New SqlParameter("@exchangePauseReason", result.ResumeWaitFor))
                ElseIf result.ResumeWaitFor = 1 AndAlso T.exchangePauseReason = 1 AndAlso Not String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    Await GlobalStaffingCrypto.Crypto.ResumeExchange(T.exchangeTicketID, T.WithdrawInvoiceID).ConfigureAwait(False)
                ElseIf result.ResumeWaitFor = 0 AndAlso T.exchangePauseReason = 1 AndAlso Not String.IsNullOrEmpty(T.WithdrawInvoiceID) Then
                    pList.Add(New SqlParameter("@exchangePauseReason", 0))
                End If
            End If

            Dim Direction As eTransferDirection = IIf(T.toAmountFixed, eTransferDirection.Receiving, eTransferDirection.Sending)

            Dim info = Await FindIntermediateProfile(T).ConfigureAwait(False)
            If P.Anonymous <> eAnonymousType.None AndAlso T.toCoinCode.ToLower <> "btc" Then

                If result.Status = ExchangeTaskStatus.StatusCancelled Then
                    ' this state by Anton means exchange service did not get any coins from source and real refund required if we are using intermediate wallet
                    If T.cancelBy > 0 Then
                        cancelingReason = "cancelled by user"
                    Else
                        cancelingReason = $"cancelled by exchange service {If(Not String.IsNullOrEmpty(result.LastError), ":" & result.LastError, "")}"
                    End If
                    newConfirmStatus = eTransactionStatus.Cancelled
                    'check if anton didn't really take coins
                    If String.IsNullOrEmpty(T.fromWalletBB) = False Then
                        Dim bp As New BBTransactionProcessor(Customer, T, reserveID, Nothing, FiatCode, 0, False)
                        Await bp.CancelRefund(True, True).ConfigureAwait(False)
                    ElseIf String.IsNullOrEmpty(result.txID) Then
                        If info.ip IsNot Nothing Then
                            If result.Transactions IsNot Nothing AndAlso result.Transactions.FirstOrDefault(Function(x) (fromCoin.isBtcBlockchain AndAlso x.FromAddress = info.ip.entryWalletBTC OrElse fromCoin.isEthBlockchain AndAlso x.FromAddress.ToLower = info.ip.entryWallet.ToLower) AndAlso String.IsNullOrEmpty(x.TxId) = False) Is Nothing Then
                                Await Refund(T, fromCoin, info.ip).ConfigureAwait(False)
                                Await SendChangeToReserve(info.ip, fromCoin).ConfigureAwait(False)
                            Else
                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "The coins have sent to exchange service. Wait for refund").ConfigureAwait(False)
                            End If
                        ElseIf info.it IsNot Nothing Then
                            Dim refundAmount = info.it.amount
                            If fromCoin.IsNative Then
                                Dim s = result.OriginalStatus.WalletBalanceSettlements.FirstOrDefault(Function(x) x.Wallet.ToLower = info.wallet.address.ToLower AndAlso x.Coin.ToLower = fromCoin.CoinCode.ToLower AndAlso x.Network.ToLower = fromCoin.Network.ToLower)
                                If s IsNot Nothing Then
                                    refundAmount -= s.Amount
                                End If
                            End If
                            ' refund defi transaction
                            'check if defi reserve wallet has enough balance 
                            Dim bal = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(info.wallet.address, fromCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, fromCoin.Decimals))
                            If bal >= refundAmount Then
                                Await Refund(T, fromCoin, info.wallet, refundAmount).ConfigureAwait(False)
                            Else
                                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "The coins have spent from defi wallet. Refund isn't possible").ConfigureAwait(False)
                            End If
                        Else
                            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "Missing refund possible. Point #3").ConfigureAwait(False)
                        End If
                    Else
                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "The coins have sent to exchange service. Wait for refund").ConfigureAwait(False)
                    End If
                Else
                    If result.Status = ExchangeTaskStatus.StatusCompleted AndAlso Not String.IsNullOrEmpty(result.txID) Then
                        Dim wal = Await WalletPoolMgr.bbWallet(T.toAddress, T.toCoinCode).ConfigureAwait(False)
                        Dim reserveDest = wal IsNot Nothing AndAlso Coins.Exists(Function(x) x.CoinCode.ToLower = wal.BBcoinCode.ToLower)

                        If P.Type = eDestinationProfileType.Wallet AndAlso Not String.IsNullOrEmpty(T.toWalletBB) AndAlso ((Wto IsNot Nothing AndAlso Wto.customerID = CustomerID) OrElse reserveDest) Then
                            Dim bbCoin = Coins.FindCoin(toCoin.bbCoinCode, "BB")
                            Dim requestID = ("T" & T.id.ToString() & ":" & T.toAddress).ToLower
                            Dim bbRow = Await BBCoinProcessor.RequestMintCoin(requestID, CustomerID, bbCoin.CoinCode, T.toWalletBB, result.ExchangeAmount, result.txID, T.id)
                            Try
                                'this is a hack! we need appId here!!! BUT this is app of a different customer
                                Dim tmpWTo = If(Wto, New CustomerAccount With {.App = New CustomerApp With {.bbWallet = T.toWalletBB}})
                                Await AccountingMintCoin(bbRow, T.fromAmountFiat, bbCoin.CoinCode, result.SentAmount, tmpWTo).ConfigureAwait(False)
                            Catch ex As Exception
                                Logger.Info($"Accounting on minting in Step8. T.id: {T.id}", ex.ToString())
                            End Try
                        End If
                        newConfirmStatus = eTransactionStatus.Complete
                        If info.it IsNot Nothing Then
                            Dim pLst As New List(Of SqlParameter)
                            pLst.Add(New SqlParameter("@customerID", CustomerID))
                            pLst.Add(New SqlParameter("@id", info.it.ID))
                            pLst.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                            'pLst.Add(New SqlParameter("@txID", T.txID))  'exchange txIDs
                            Dim dtsave = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pLst.ToArray).ConfigureAwait(False)
                            If dtsave.Rows.Count = 0 Then
                                Throw New Exception(" Cannot save intermediate transaction")
                            End If
                        End If
                        'pList.Add(New SqlParameter("@txID", result.txID))  'exchange txIDs

                        If result.ExchangeAmount > 0 Then
                            If T.toCoinCode <> "EUR" AndAlso T.toCoinCode <> "GBP" Then
                                T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.toCoinCode, FiatCode, result.ExchangeAmount).ConfigureAwait(False)
                                pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                            End If
                            pList.Add(New SqlParameter("@toAmount", result.ExchangeAmount))
                            T.toAmount = result.ExchangeAmount
                        End If
                        If fromCoin.IsNative Then
                            Dim s = result.OriginalStatus.WalletBalanceSettlements.FirstOrDefault(Function(x) x.Wallet.ToLower = Wfrom.address.ToLower AndAlso x.Coin.ToLower = fromCoin.CoinCode.ToLower AndAlso x.Network.ToLower = fromCoin.Network.ToLower)
                            If s IsNot Nothing Then
                                pList.Add(New SqlParameter("@fromAmount", s.Amount))
                                T.fromAmount = s.Amount
                            End If
                        End If
                        pList.Add(New SqlParameter("@withdrawAmount", result.SentAmount))
                        pList.Add(New SqlParameter("@withdrawCurrency", result.WithdrawCurrency))
                        Dim isDebitCard As Boolean = T.toAddress.StartsWith("DebitCard:") OrElse T.toAddress.StartsWith("card:")
                        Dim reserveFiat As Decimal = 0
                        'If T.additionalReserve - T.reserveAmount > 0 Then 'only input reserve should count 
                        '    reserveFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.additionalReserve - T.reserveAmount).ConfigureAwait(False)
                        'End If
                        Dim allowChange = (Not String.IsNullOrEmpty(T.fromWalletBB)) OrElse info?.it IsNot Nothing
                        Dim realFee = SessionBasket.GetTransferFeeWithProfit(Customer, result.Fees, 0, reserveFiat, P.Anonymous, isDebitCard, 0, P.withdrawExchangeID, T.toCoinCode, Direction, allowChange).Amount
                        Dim filedFee = SessionBasket.GetTransferFeeWithProfit(Customer, result.Fees, T.fromAmountFiat, reserveFiat, P.Anonymous, isDebitCard, T.id, P.withdrawExchangeID, T.toCoinCode, Direction, allowChange).Amount
                        'If Direction = eTransferDirection.Sending Then
                        '    filedFee -= realFee
                        '    realFee -= Math.Floor(result.Fees.Sum(Function(x) x.AmountUSD) * 100) / 100
                        'End If
                        If T.SystemFee > 0 AndAlso info.it Is Nothing AndAlso String.IsNullOrEmpty(T.fromWalletBB) Then
                            Dim appliedFee = result.Fees.FirstOrDefault(Function(x) x.FeeType = ExchangeService.FeeType.TESSystem)?.AmountUSD
                            If appliedFee.HasValue = False Then
                                appliedFee = T.fromAmount * T.SystemFee / 100D
                            End If
                            filedFee += appliedFee
                        End If
                        If wal IsNot Nothing Then
                            Await InsertBurnTransaction(T, realFee, result.Fees).ConfigureAwait(False)
                        End If
                        Dim feeID As Integer = Await InsertTransactionFeeAsync(T.id, 0, -realFee, -filedFee, eTransactrionFeeType.Exchange, Nothing, T.exchangeTicketID).ConfigureAwait(False)
                        Await InsertTransactionFeeDetailsAsync(feeID, T, Customer.ReserveID, T.fromAmountFiat, result.Fees).ConfigureAwait(False)

                        'If result.Fees IsNot Nothing Then
                        '    For Each F In result.Fees
                        '        Await InsertTransactionFeeAsync(T.id, 0, -F.AmountUSD, F.FeeType + 1000, Nothing, T.exchangeTicketID).ConfigureAwait(False)
                        '    Next
                        'End If
                        If info.ip IsNot Nothing Then
                            Await SendChangeToReserve(info.ip, fromCoin).ConfigureAwait(False)
                        End If
                        If T.reserveProfileID <> 0 Then
                            Dim dtip = Await GetIntermediateProfile(T.reserveProfileID).ConfigureAwait(False)
                            If dtip.Rows.Count > 0 Then
                                info.ip = New IntermediateProfile(dtip.Rows(0))
                                Dim reserveCoin = Coins.FindCoin(T.toCoinCode, T.Network)
                                Await SendChangeToReserve(info.ip, reserveCoin).ConfigureAwait(False)
                            End If
                        End If
                        Dim filedGasAmount = result.Fees.Where(Function(x) x.FeeType = ExchangeService.FeeType.Network).Select(Function(x) x.AmountUSD).DefaultIfEmpty(0).Sum
                        Await AccountingStep8(T, fromCoin, toCoin, Wfrom, realFee - filedGasAmount, filedFee - filedGasAmount, Wto).ConfigureAwait(False)
                        Try
                            If SkipNotification(T) = False Then
                                GlobalStaffing.Notifications.SendPaymentCompleteNotification(Customer.themeURL, CustomerID, P.Name, FormatCurrency(T.fromAmountFiat))
                            End If
                        Catch ex As Exception
                            Logger.Log("PendingTransactionHandler.runAsync ProcessStep8 customerID: " & CustomerID & " / tID: " & T.id, ex)
                        End Try
                    End If
                End If
            Else
                If result.Status = ExchangeTaskStatus.StatusCancelled Then
                    ' this state by Anton means exchange service did not get any coins from source and real refund required if we are using intermediate wallet
                    If T.cancelBy > 0 Then
                        cancelingReason = "cancelled by user"
                    Else
                        cancelingReason = $"cancelled by exchange service {If(Not String.IsNullOrEmpty(result.LastError), ":" & result.LastError, "")}"
                    End If
                    newConfirmStatus = eTransactionStatus.Cancelled

                    If String.IsNullOrEmpty(T.fromWalletBB) = False Then
                        Dim bp As New BBTransactionProcessor(Customer, T, reserveID, Nothing, FiatCode, 0, False)
                        Await bp.CancelRefund(True, True).ConfigureAwait(False)
                    Else
                        ' write refund transaction with confirmStatus=2
                        Await FakeRefund(T).ConfigureAwait(False)
                    End If
                    pList.Clear()
                    If fromCoin.IsNative Then
                        Dim s = result.OriginalStatus.WalletBalanceSettlements.FirstOrDefault(Function(x) x.Wallet.ToLower = Wfrom.address.ToLower AndAlso x.Coin.ToLower = fromCoin.CoinCode.ToLower AndAlso x.Network.ToLower = fromCoin.Network.ToLower)
                        If s IsNot Nothing AndAlso s.Amount > 0 Then
                            'fake refund will refund original amount and we add spent amount of gas to subtract this amount from the wallet 
                            pList.Add(New SqlParameter("@fromAmount", T.fromAmount + s.Amount))
                            T.fromAmount += s.Amount
                        End If
                    End If

                ElseIf result.Status = ExchangeTaskStatus.StatusCompleted AndAlso (Wto?.typeID = eAccountType.Exchange OrElse Not String.IsNullOrEmpty(result.txID)) Then
                    Dim reserveDest = Await ReservePoolMgr.IsPreferredReserveWalletAddress(result.Withdrawals?.LastOrDefault()?.ToAddress)
                    If String.IsNullOrEmpty(T.toWalletBB) AndAlso Wto IsNot Nothing AndAlso Not String.IsNullOrEmpty(Wto.bbAddress) Then
                        T.toWalletBB = Wto.bbAddress
                    End If
                    If Not String.IsNullOrEmpty(T.toWalletBB) AndAlso ((reserveDest AndAlso T.type <> eTransactionType.Consolidation) OrElse (Wto IsNot Nothing AndAlso Wto.customerID = CustomerID)) Then
                        'Dim taskID As Integer = 0
                        Dim bbCoin = Coins.FindCoin(toCoin.bbCoinCode, "BB")
                        Dim bbAmount As Decimal = 0
                        If result.OutputAmount > 0 Then
                            bbAmount = result.OutputAmount
                        ElseIf result.ExchangeAmount > 0 Then
                            bbAmount = result.ExchangeAmount
                        End If
                        If bbAmount > 0 Then
                            Dim requestID = ("T" & T.id.ToString() & ":" & T.toAddress).ToLower
                            Dim existingBBCoinBook = Await BBCoinProcessor.GetBBCoinBookByRequestID(eBBOpCode.Mint, requestID)
                            If existingBBCoinBook Is Nothing Then
                                Await BBCoinProcessor.RequestMintCoin(requestID, CustomerID, bbCoin.CoinCode, T.toWalletBB, bbAmount, result.txID, T.id)
                                Return
                            End If

                            If Not BBCoinProcessor.IsFinished(existingBBCoinBook) Then
                                Return
                            ElseIf Not BBCoinProcessor.IsSuccessful(existingBBCoinBook) Then
                                pList.Add(New SqlParameter("@lastError", $"Warning! Mint coin failed {bbCoin} amount: {bbAmount}"))
                            End If
                            Try
                                Dim tmpWTo = If(Wto, New CustomerAccount With {.App = New CustomerApp With {.bbWallet = T.toWalletBB}})
                                Await AccountingMintCoin(existingBBCoinBook.Id, T.fromAmountFiat, bbCoin.CoinCode, result.SentAmount, tmpWTo).ConfigureAwait(False)
                            Catch ex As Exception
                                Logger.Info($"Accounting on minting in Step8. T.id: {T.id}", ex.ToString())
                            End Try
                        End If
                    End If
                    newConfirmStatus = eTransactionStatus.Complete
                    If fromCoin.IsNative Then
                        Dim s = result.OriginalStatus.WalletBalanceSettlements.FirstOrDefault(Function(x) x.Wallet.ToLower = Wfrom.address.ToLower AndAlso x.Coin.ToLower = fromCoin.CoinCode.ToLower AndAlso x.Network.ToLower = fromCoin.Network.ToLower)
                        If s IsNot Nothing Then
                            pList.Add(New SqlParameter("@fromAmount", s.Amount))
                            T.fromAmount = s.Amount
                        End If
                    End If
                    If result.OutputAmount > 0 Then
                        If toCoin.isStableCoin Then
                            T.toAmount = Math.Floor(result.OutputAmount * 100) / 100
                        Else
                            T.toAmount = result.OutputAmount
                        End If
                        pList.Add(New SqlParameter("@toAmount", T.toAmount))
                        pList.Add(New SqlParameter("@toAmountFiat", Math.Floor(result.OutputAmountUSDC * 100) / 100))
                    ElseIf result.ExchangeAmount > 0 Then
                        T.toAmountFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(result.WithdrawCurrency, FiatCode, result.ExchangeAmount).ConfigureAwait(False)
                        pList.Add(New SqlParameter("@toAmount", result.ExchangeAmount))
                        pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))
                        T.toAmount = result.ExchangeAmount
                    End If

                    pList.Add(New SqlParameter("@withdrawAmount", result.SentAmount))
                    pList.Add(New SqlParameter("@withdrawCurrency", result.WithdrawCurrency))

                    Dim isDebitCard As Boolean = T.toAddress.StartsWith("DebitCard:") OrElse T.toAddress.StartsWith("card:")
                    Dim reserveFiat As Decimal = 0
                    'If T.additionalReserve - T.reserveAmount > 0 Then 'only input reserve should count 
                    '    reserveFiat = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(T.fromCoinCode, FiatCode, T.additionalReserve - T.reserveAmount).ConfigureAwait(False)
                    'End If

                    Dim allowChange = (Not String.IsNullOrEmpty(T.fromWalletBB)) OrElse info?.it IsNot Nothing
                    Dim realFee = SessionBasket.GetTransferFeeWithProfit(Customer, result.Fees, 0, reserveFiat, P.Anonymous, isDebitCard, 0, P.withdrawExchangeID, T.toCoinCode, Direction, allowChange).Amount
                    Dim filedFee = SessionBasket.GetTransferFeeWithProfit(Customer, result.Fees, T.fromAmountFiat, reserveFiat, P.Anonymous, isDebitCard, T.id, P.withdrawExchangeID, T.toCoinCode, Direction, allowChange).Amount
                    Dim filedGasAmount = result.Fees.Where(Function(x) x.FeeType = ExchangeService.FeeType.Network).Select(Function(x) x.AmountUSD).DefaultIfEmpty(0).Sum
                    If fromCoin.IsNative AndAlso T.exchangeProviderType = eExchangeProviderType.Defi AndAlso String.IsNullOrEmpty(T.fromWalletBB) Then
                        'deduct gas fee for native coins since we didn't pay for it
                        realFee -= filedGasAmount
                        filedFee -= filedGasAmount
                        filedGasAmount = 0
                    End If
                    If T.SystemFee > 0 AndAlso info.it Is Nothing AndAlso String.IsNullOrEmpty(T.fromWalletBB) Then
                        Dim appliedFee = result.Fees.FirstOrDefault(Function(x) x.FeeType = ExchangeService.FeeType.TESSystem)?.AmountUSD
                        If appliedFee.HasValue = False Then
                            appliedFee = T.fromAmount * T.SystemFee / 100D
                        End If
                        filedFee += appliedFee
                    End If

                    If Not String.IsNullOrEmpty(T.fromWalletBB) Then
                        Await InsertBurnTransaction(T, realFee, result.Fees).ConfigureAwait(False)
                    End If
                    Dim feeId As Integer = Await InsertTransactionFeeAsync(T.id, 0, -realFee, -filedFee, eTransactrionFeeType.Exchange, Nothing, T.exchangeTicketID).ConfigureAwait(False)
                    Await InsertTransactionFeeDetailsAsync(feeId, T, Customer.ReserveID, T.fromAmountFiat, result.Fees).ConfigureAwait(False)
                    Await AccountingStep8(T, fromCoin, toCoin, Wfrom, realFee - filedGasAmount, filedFee - filedGasAmount, Wto).ConfigureAwait(False)

                    'Try
                    '    GlobalStaffing.Notifications.SendPaymentCompleteNotification(ThemeURL, CustomerID, P.Name, FormatCurrency(T.fromAmountFiat))
                    'Catch ex As Exception
                    '    Logger.Log("PendingTransactionHandler.runAsync ProcessStep8 customerID: " & CustomerID & " / tID: " & T.id, ex)
                    'End Try
                End If
                If T.type <> eTransactionType.Transfer AndAlso (result.Withdrawals?.Count > 0 OrElse result.Transactions?.Count > 0) Then
                    Dim dtit = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetIntermediateTransaction", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@parentTransactionID", T.id), New SqlParameter("@getAll", 1)}).ConfigureAwait(False)
                    Dim trList = dtit.Select.Select(Function(x) x("txID").ToString())
                    If result.Transactions IsNot Nothing Then
                        For Each tr In result.Transactions
                            If tr.FromAddress = IncomingAddress Then
                                Continue For
                            End If
                            If Val(tr.FromAddressTag) = 0 Then
                                Continue For
                            End If

                            If trList.FirstOrDefault(Function(x) x = tr.TxId) Is Nothing Then
                                Dim pl As New List(Of SqlParameter)
                                pl.Add(New SqlParameter("@id", -1))
                                pl.Add(New SqlParameter("@transactionType", IntermediateTransaction.eIntermediateTransactionType.Destination))
                                pl.Add(New SqlParameter("@customerID", CustomerID))
                                pl.Add(New SqlParameter("@destinationProfileID", T.profileID))
                                pl.Add(New SqlParameter("@intermediateProfileID", Val(tr.FromAddressTag)))
                                pl.Add(New SqlParameter("@parentTransactionID", T.id))
                                pl.Add(New SqlParameter("@intermediateWallet", tr.FromAddress))
                                pl.Add(New SqlParameter("@dt", tr.Date))
                                pl.Add(New SqlParameter("@amount", tr.Amount))
                                pl.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Complete))
                                pl.Add(New SqlParameter("@txID", tr.TxId))
                                Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spSaveIntermediateTransaction", pl.ToArray).ConfigureAwait(False)
                            End If
                        Next
                    End If
                End If
            End If

            If newConfirmStatus = eTransactionStatus.Complete AndAlso T.type = eTransactionType.ServiceReplenish Then
                Dim amount = Await GlobalStaffing.CoinRates.ConvertAmountAsync(T.fromCoinCode, FiatCode, result.SentAmount).ConfigureAwait(False)
                Await InsertTransactionFeeAsync(T.id, 0, amount, amount, eTransactrionFeeType.Gas, T.txID, 0).ConfigureAwait(False)
                SessionBasket.AvailableFeeFunds(CustomerID) = Nothing
            End If

            pList.Add(New SqlParameter("@id", T.id))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@exchangeState", result.State))
            If Not String.IsNullOrEmpty(result.PurchasedGiftCard) Then
                pList.Add(New SqlParameter("@exchangeData", result.PurchasedGiftCard))
            ElseIf Not String.IsNullOrEmpty(result.WithdrawData) Then
                pList.Add(New SqlParameter("@exchangeData", result.WithdrawData))
            End If
            If Not String.IsNullOrEmpty(result.outTxID) Then
                pList.Add(New SqlParameter("@outTxID", result.outTxID))
            End If
            If Not String.IsNullOrEmpty(errText) Then
                pList.Add(New SqlParameter("@lastError", errText))
            ElseIf Not String.IsNullOrEmpty(cancelingReason) AndAlso Not pList.Any(Function(x) x.ParameterName = "@lastError") Then
                pList.Add(New SqlParameter("@lastError", cancelingReason))
            ElseIf String.IsNullOrEmpty(errText) AndAlso T.LastError <> "" Then
                pList.Add(New SqlParameter("@lastError", ""))
            End If
            If Not String.IsNullOrEmpty(result.txID) Then
                pList.Add(New SqlParameter("@txID", result.txID))
            End If


            Dim DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)

            If newConfirmStatus = eTransactionStatus.Cancelled OrElse newConfirmStatus = eTransactionStatus.Complete Then
                Try
                    If SkipNotification(T) = False Then
                        GlobalStaffing.Notifications.SendPaymentStatusNotification(Customer.themeURL, CustomerID, T.type, P?.ID, Wfrom?.appGroupID, Wto?.appGroupID, T.fromAmountFiat, newConfirmStatus)
                    End If
                Catch ex As Exception
                    Logger.Log("PendingTransactionHandler.runAsync ProcessStep8 customerID: " & CustomerID & " / tID: " & T.id, ex)
                End Try

                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.fromAddress, T.fromCoinCode)
                If String.IsNullOrEmpty(T.toAddress) = False Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.toAddress, T.toCoinCode)
                End If
            End If
            'End If
        Finally
            SubTask.Exit()
        End Try
    End Function

    Private Async Function InsertBurnTransaction(T As Transaction, realFee As Decimal, fees As List(Of ExchangeService.Fee)) As Task
        Dim amount = realFee - fees.Where(Function(x) x.FeeType = ExchangeService.FeeType.Network OrElse x.FeeType = ExchangeService.FeeType.TESSystem).Sum(Function(x) x.AmountUSD)
        If amount <= 0 Then Return
        Dim coin As CryptoCoin = Coins.FindCoin(CheckingWallet.CoinCode, CheckingWallet.network)
        If coin Is Nothing Then Return
        Dim bbW = Await WalletPoolMgr.bbWallet(FeeServiceWallet, coin.CoinCode).ConfigureAwait(False)
        If bbW Is Nothing Then Return
        amount = Math.Round(amount, coin.Decimals)
        Dim amountFiat = Await CoinRates.ConvertAmountAsync(coin.CoinCode, FiatCode, amount).ConfigureAwait(False)
        Dim pList As New List(Of SqlParameter) From {
            New SqlParameter("@id", -1),
            New SqlParameter("@customerID", bbW.CustomerID),
            New SqlParameter("@fromWallet", FeeServiceWallet),
            New SqlParameter("@toWallet", "Burn"),
            New SqlParameter("@fromCoinCode", coin.CoinCode),
            New SqlParameter("@toCoinCode", coin.CoinCode),
            New SqlParameter("@fromAmount", amount),
            New SqlParameter("@toAmount", amount),
            New SqlParameter("@fromAmountFiat", amountFiat),
            New SqlParameter("@toAmountFiat", amountFiat),
            New SqlParameter("@network", coin.Network),
            New SqlParameter("@fromNetwork", coin.Network),
            New SqlParameter("@type", eTransactionType.VendorAutoPay),
            New SqlParameter("@confirmStatus", eTransactionStatus.Complete),
            New SqlParameter("@confirmDate", Now),
            New SqlParameter("@createBy", DBNull.Value),
            New SqlParameter("@notes", $"reserve used for #{T.id }"),
            New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto)
        }
        Dim dtT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
        Dim pID = GlobalStaffing.Common.ConvertInteger(dtT.Rows(0)("id"))
        Dim rID = "Fee_" & pID.ToString
        Await BBCoinProcessor.RequestBurnCoin(rID, bbW.CustomerID, bbW.BBcoinCode, bbW.BBaddress, amount, Nothing, pID).ConfigureAwait(False)

    End Function

    Private Function SkipNotification(T As Transaction) As Boolean
        If T.type <> eTransactionType.Consolidation AndAlso T.notes.StartsWith("NFT income distribution") = False Then
            Return False
        Else
            Return True
        End If
    End Function
    Protected Friend Async Function ProcessStep9(T As Transaction) As Task(Of Boolean)
        SubTask.Enter("ProcessStep9") ' waiting for bb burning
        Try
            Dim pList As New List(Of SqlParameter)
            Dim feeAmount As Decimal = 0

            Dim newConfirmStatus As eTransactionStatus = eTransactionStatus.bbBurn
            Dim bb = New BBTransactionProcessor(Customer, T, reserveID, T.toAddress, FiatCode)
            Dim status = Await bb.Process().ConfigureAwait(False)
            If status = eTransactionStatus.Complete Then
                newConfirmStatus = eTransactionStatus.Complete
                If T.type <> eTransactionType.ServiceFee AndAlso T.type <> eTransactionType.ServiceTax Then
                    If bb.RT IsNot Nothing Then
                        Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(bb.RT.txID, bb.rCoin, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                        Dim gasUsed = FeeHelper.GetGasAmount(details, bb.rCoin)
                        Dim gasUsedFiat = 0D
                        T.toAmount = bb.rCoin.AmountToDecimal(details.amount) / CDec(Math.Pow(10, bb.rCoin.Decimals))
                        T.toAmountFiat = Await CoinRates.ConvertAmountAsync(bb.rCoin.CoinCode, FiatCode, T.toAmount).ConfigureAwait(False)
                        pList.Add(New SqlParameter("@toAmount", T.toAmount))
                        pList.Add(New SqlParameter("@toAmountFiat", T.toAmountFiat))

                        'If bb.rCoin.IsNative AndAlso T.fromCoinCode.ToLower = bb.rCoin.CoinCode.ToLower Then
                        '    T.fromAmount += gasUsed
                        '    pList.Add(New SqlParameter("@fromAmount", T.fromAmount))
                        'Else
                        gasUsedFiat = Await FeeHelper.GetGasFiat(details, FiatCode).ConfigureAwait(False)

                        If T.type = eTransactionType.ServiceReplenish Then
                            Await InsertTransactionFeeAsync(T.id, 0, T.fromAmountFiat, T.fromAmountFiat - gasUsedFiat, eTransactrionFeeType.Gas, T.txID, 0).ConfigureAwait(False)
                            SessionBasket.AvailableFeeFunds(CustomerID) = Nothing
                            'ElseIf gasUsedFiat <> 0 Then
                            '    feeAmount = Customer.TotalFee(Customer.eFee.Wallet, gasUsedFiat, T.fromAmountFiat).Amount
                            '    Await InsertTransactionFeeAsync(T.id, 0, -gasUsedFiat, feeAmount * -1, eTransactrionFeeType.Transaction, T.txID, 0).ConfigureAwait(False)
                        End If
                        'End If
                    Else
                        If T.type = eTransactionType.ServiceReplenish Then
                            Await InsertTransactionFeeAsync(T.id, 0, T.toAmountFiat, T.toAmountFiat, eTransactrionFeeType.Gas, T.txID, 0).ConfigureAwait(False)
                            SessionBasket.AvailableFeeFunds(CustomerID) = Nothing
                        End If
                    End If

                ElseIf T.type = eTransactionType.ServiceFee Then
                End If
            ElseIf status = eTransactionStatus.Cancelled Then
                Await bb.CancelRefund().ConfigureAwait(False)
                Dim cancelingReason = If(String.IsNullOrWhiteSpace(bb.LastError), "BB Transaction Process was cancelled", bb.LastError)
                pList.Add(New SqlParameter("@lastError", cancelingReason))
                newConfirmStatus = eTransactionStatus.Cancelled
            End If
            If newConfirmStatus <> eTransactionStatus.bbBurn Then

                pList.Add(New SqlParameter("@id", T.id))
                pList.Add(New SqlParameter("@customerID", T.CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmStatus", newConfirmStatus))
                pList.Add(New SqlParameter("@confirmDate", Now))
                If newConfirmStatus = eTransactionStatus.Unknown Then
                    pList.Add(New SqlParameter("@lastError", "Unknown status. Transaction aborted"))
                End If

                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionAsync(T, pList).ConfigureAwait(False)
            End If
            If newConfirmStatus = eTransactionStatus.Cancelled Then
                Try
                    Dim Wfrom = FindWallet(T.fromAddress, T.fromCoinCode, T.fromNetwork)
                    Dim Wto = FindWallet(T.toAddress, T.toCoinCode, T.Network)
                    Dim P = Profiles.FirstOrDefault(Function(x) x.ID = T.profileID)
                    GlobalStaffing.Notifications.SendPaymentStatusNotification(Customer.themeURL, CustomerID, T.type, P?.ID, Wfrom?.appGroupID, Wto?.appGroupID, T.fromAmountFiat, newConfirmStatus)
                Catch ex As Exception
                    Logger.Log("PendingTransactionHandler.runAsync ProcessStep8 customerID: " & CustomerID & " / tID: " & T.id, ex)
                End Try
            End If

            If newConfirmStatus = eTransactionStatus.Complete OrElse newConfirmStatus = eTransactionStatus.Cancelled Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.fromAddress, T.fromCoinCode)
                If String.IsNullOrEmpty(T.toAddress) = False Then
                    GlobalStaffing.SessionBasket.ResetAvailableFunds(CustomerID, T.toAddress, T.toCoinCode)
                End If

            End If

            Return (newConfirmStatus = eTransactionStatus.Processing)
        Finally
            SubTask.Exit()
        End Try

    End Function

    Public Shared Async Function RefundBB(ThemeURL As String, T As Transaction, amount As Decimal, bbCoin As CryptoCoin, FiatCode As String) As Task
        'SubTask.Enter("Refund")
        Try
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@customerID", T.CustomerID))
            pList.Add(New SqlParameter("@type", eTransactionType.Refund))
            pList.Add(New SqlParameter("@includeRefunds", 1))
            pList.Add(New SqlParameter("@parentTransactionID", T.id))
            Dim DS = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", pList.ToArray).ConfigureAwait(False)
            If DS.Tables(0).Rows.Count > 0 Then Return
            pList.Clear()
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", T.CustomerID))
            pList.Add(New SqlParameter("@fromWallet", T.toAddress))
            pList.Add(New SqlParameter("@toWallet", T.fromAddress))
            pList.Add(New SqlParameter("@fromWalletBB", T.toWalletBB))
            pList.Add(New SqlParameter("@toWalletBB", T.fromWalletBB))
            pList.Add(New SqlParameter("@fromCoinCode", T.toCoinCode))
            pList.Add(New SqlParameter("@toCoinCode", T.fromCoinCode))
            pList.Add(New SqlParameter("@fromAmount", T.toAmount))
            pList.Add(New SqlParameter("@toAmount", T.fromAmount))
            pList.Add(New SqlParameter("@fromAmountFiat", T.toAmountFiat))
            pList.Add(New SqlParameter("@toAmountFiat", T.fromAmountFiat))
            'pList.Add(New SqlParameter("@txID", t.TxID))
            pList.Add(New SqlParameter("@type", eTransactionType.Refund))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Unknown))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@parentTransactionID", T.id))
            pList.Add(New SqlParameter("@destinationProfileID", T.profileID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@fromNetwork", T.Network))
            pList.Add(New SqlParameter("@network", T.fromNetwork))

            Dim dt As DataTable = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
            ClearAnnouncementCache(T.CustomerID)
            GlobalStaffing.SessionBasket.ResetAvailableFunds(T.CustomerID, T.fromAddress, T.fromCoinCode)
            If String.IsNullOrEmpty(T.toAddress) = False Then
                GlobalStaffing.SessionBasket.ResetAvailableFunds(T.CustomerID, T.toAddress, T.toCoinCode)
            End If

            Dim tID = CInt(dt.Rows(0)("id"))
            If tID > 0 Then
                Dim txID = dt.Rows(0)("txID").ToString
                If txID = "" Then
                    Dim rT As New Transaction With {.id = tID, .Details = New List(Of TransactionDetail)}
                    Await ReplenishmentHandler.ReplenishBBGasIfNeeded(ThemeURL, rT, 0, 0, 0, EthReplenishment, bbWalletAddress, FiatCode, 0, T.fromCoinCode, T.toAddress, True).ConfigureAwait(False)
                    Dim te = Await SendAsync(CN, rT, 0, 0, 0, bbWalletAddress, bbWalletPrivateKey, Nothing, Nothing, Nothing, T.fromWalletBB, bbCoin, amount * CDec(Math.Pow(10, bbCoin.Decimals)), Nothing, Nothing, False, False, "refundBB" & T.id)
                    If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on RefundBB in SendAsync", te?.LastError)
                    If Not String.IsNullOrEmpty(te.TxID) Then
                        pList.Clear()
                        pList.Add(New SqlParameter("@id", dt.Rows(0).Item("id")))
                        pList.Add(New SqlParameter("@customerID", T.CustomerID))
                        'pList.Add(New SqlParameter("@txID", te.TxID))
                        pList.Add(New SqlParameter("@txIDBB", te.TxID))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.bbBurn))
                        pList.Add(New SqlParameter("@confirmStatusBB", eTransactionStatus.Processing))
                        pList.Add(New SqlParameter("@confirmDate", Now))

                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                    End If
                Else
                    Throw New Exception("Error on RefundBB - Transaction stuck id: " & tID & " txID: " & txID)
                End If
            End If
        Finally
            'SubTask.Exit()
        End Try
    End Function

    Private Async Function SendChangeToReserve(waList As List(Of WalletAccount)) As Task
        Return

        For Each wa In waList
            Dim reservesAddress As String = FindReserveForChange(wa.coin)

            Dim te = Await SendAsync(CN, Nothing, 0, 0, 0, wa.address, wa.privateKey, Nothing, wa.privateKeyID, Nothing, reservesAddress, wa.coin, wa.amount * CDec(Math.Pow(10, wa.coin.Decimals)), Nothing, Nothing, False, False, "rb:" & wa.address).ConfigureAwait(False)
            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on process change to reserve transaction in SendAsync", te?.LastError)
        Next
    End Function
    Private Async Function SendChangeToReserve(ip As IntermediateProfile, coin As CryptoCoin) As Task
        Return

        Dim reservesAddress As String = FindReserveForChange(coin)
        Dim balance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(If(coin.isBtcBlockchain, ip.entryWalletBTC, ip.entryWallet), coin, 0, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False))
        If coin.CoinCode.ToLower = "eth" Then
            balance -= CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice(Nothing)) * GasMgr.GetGasMultiplier(coin)
        ElseIf Customer.allowGasReplenish AndAlso coin.CoinCode.ToLower <> "btc" AndAlso balance > 0 Then
            Try
                Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Me.Customer.themeURL, Nothing, 0, 0, 0, HandlerBase.GetReplenishmentConfig(eReplenishmentType.Intermediate, C:=Nothing), If(coin.isBtcBlockchain, ip.entryWalletBTC, ip.entryWallet), FiatCode, 0, coin, "", True).ConfigureAwait(False)
                If coin.CoinCode.ToLower <> "btc" AndAlso String.IsNullOrEmpty(id) Then
                    Return
                End If
            Catch ex As Exception
                Throw New Exception("Error replinishing intermediate wallet : " & If(coin.isBtcBlockchain, ip.entryWalletBTC, ip.entryWallet), ex)
            End Try
        End If
        If balance > 0 Then
            Dim te = Await SendAsync(CN, Nothing, 0, 0, 0, If(coin.isBtcBlockchain, ip.entryWalletBTC, ip.entryWallet), If(coin.isBtcBlockchain, ip.privateKeyBTC, ip.privateKey), Nothing, If(coin.isBtcBlockchain, ip.privateKeyIDBTC, ip.privateKeyID), Nothing, reservesAddress, coin, balance, Nothing, Nothing, False, False, "rbi:" & ip.ID).ConfigureAwait(False)
            If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then Throw New Exception("Error on process change to reserve transaction in SendAsync. from: " & ip.entryWallet, te?.LastError)
        End If
    End Function

    Private Function FindReserveForChange(coin As CryptoCoin) As String
        Return Nothing

        Dim pool = ReserveHandler.ReservePools.FirstOrDefault(Function(x) x.ID = reserveID)
        If pool IsNot Nothing Then
            SyncLock pool
                Dim wallets = pool.Wallets.Where(Function(x) x.coinCode.ToLower = coin.CoinCode.ToLower)
                Dim w = wallets.FirstOrDefault(Function(x) x.Balance = 0)
                If w Is Nothing Then
                    If wallets.Count < 10 Then
                        Dim newWallet As GlobalStaffing.WalletBasket = GlobalStaffing.WalletPoolMgr.GetWalletsAsync(coin).GetAwaiter.GetResult
                        'Dim newW = Crypto.CreateWallet(coin.CoinCode)
                        'Dim signerKeyID As String = If(newW.signerKey IsNot Nothing, Common.SaveVaultString(newW.signerKey).EncodedKey, Nothing)

                        w = New ReserveWallet With {
                            .address = newWallet.Address,
                            .WalletBalance = 0,
                            .coinCode = coin.CoinCode,
                            .privateKeyID = newWallet.EncodedKey,
                            .reserveID = reserveID,
                            .signerKeyID = newWallet.EncodedSignKey,
                            .ID = -1
                            }
                        Dim pList As New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@id", w.ID))
                        pList.Add(New SqlParameter("@reserveID", reserveID))
                        pList.Add(New SqlParameter("@address", w.address))
                        pList.Add(New SqlParameter("@privateKeyID", w.privateKeyID))
                        pList.Add(New SqlParameter("@signerKeyID", w.signerKeyID))
                        pList.Add(New SqlParameter("@coinCode", w.coinCode))
                        Dim dt = DB.ExecuteDT(CN, "spSaveCustomerReserveWallet", pList.ToArray)
                        If dt.Rows.Count > 0 Then
                            w.ID = CInt(dt.Rows(0)("id"))
                        Else
                            w = Nothing
                        End If
                    Else
                        Return wallets.OrderBy(Function(x) x.Balance).FirstOrDefault?.address
                    End If
                End If
                Return w?.address
            End SyncLock
        End If
        Throw New Exception($"Reserve pool not found for customerID={CustomerID.ToString()}")
    End Function

    Private Async Function SendFee(T As Transaction, amountFiat As Decimal) As Task(Of Boolean)
        SubTask.Enter("SendFee")
        Try
            Dim txList = Await CommonPendingTransactionHandler.GetCustomerTransactions(CustomerID).ConfigureAwait(False)
            Dim feeReplenishTx = txList.FirstOrDefault(Function(x) x.type = eTransactionType.ServiceReplenish)
            If feeReplenishTx IsNot Nothing AndAlso feeReplenishTx.ParentTxID <> T.id Then Return False
            Dim coin As CryptoCoin = Coins.FindCoin(CheckingWallet.CoinCode, CheckingWallet.network)

            Dim amount = Await CoinRates.GetAmountFromFiatAsync(coin.CoinCode, FiatCode, amountFiat).ConfigureAwait(False)
            If amount = 0 Then Return True
            Dim bal As Decimal
            If Not String.IsNullOrEmpty(CheckingWallet.bbAddress) Then
                Dim bbCoin = Coins.FindCoin(CheckingWallet.bbCoinCode, "BB")
                bal = CDec(Await GetBalanceAsync(CheckingWallet.App.bbWallet, bbCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, bbCoin.Decimals))
            Else
                bal = CDec(Await GetBalanceAsync(IncomingAddress, coin).ConfigureAwait(False)) / CDec(Math.Pow(10, coin.Decimals))
            End If
            If amount > bal Then
                Throw New Exception("Not enough balance to replenish gas account")
            End If

            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@id", -1))
            pList.Add(New SqlParameter("@customerID", CustomerID))
            pList.Add(New SqlParameter("@fromWallet", IncomingAddress))
            pList.Add(New SqlParameter("@toWallet", FeeServiceWallet))
            pList.Add(New SqlParameter("@fromCoinCode", coin.CoinCode))
            pList.Add(New SqlParameter("@toCoinCode", coin.CoinCode))
            pList.Add(New SqlParameter("@fromAmount", amount))
            pList.Add(New SqlParameter("@toAmount", amount))
            pList.Add(New SqlParameter("@fromAmountFiat", amountFiat))
            pList.Add(New SqlParameter("@toAmountFiat", amountFiat))
            pList.Add(New SqlParameter("@network", coin.Network))
            pList.Add(New SqlParameter("@fromNetwork", CheckingWallet.network))
            'pList.Add(New SqlParameter("@txID", t.TxID))
            pList.Add(New SqlParameter("@type", eTransactionType.ServiceReplenish))
            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Unknown))
            pList.Add(New SqlParameter("@confirmDate", Now))
            pList.Add(New SqlParameter("@parentTransactionID", T.id))
            pList.Add(New SqlParameter("@destinationProfileID", T.profileID))
            pList.Add(New SqlParameter("@createBy", DBNull.Value))
            pList.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
            Dim bbW = Await WalletPoolMgr.bbWallet(IncomingAddress, coin.CoinCode).ConfigureAwait(False)
            If bbW IsNot Nothing Then
                pList.Add(New SqlParameter("@fromWalletBB", bbW.BBaddress))
            End If
            bbW = Await WalletPoolMgr.bbWallet(FeeServiceWallet, coin.CoinCode).ConfigureAwait(False)
            If bbW IsNot Nothing Then
                pList.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
            End If
            Dim dtT As DataTable = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
            Dim tID = CInt(dtT.Rows(0)("id"))

            Dim txID = dtT.Rows(0)("txID").ToString
            amount = dtT.Rows(0)("fromAmount").ToString 'in case existing transaction was already there

            Dim fT As Transaction = Nothing
            Dim dsTx = Await GlobalStaffing.DB.ExecuteDSAsync(CN, "spGetTransactions", {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", -1), New SqlParameter("@id", tID)}).ConfigureAwait(False)
            dsTx.Relations.Add(New DataRelation("Details", dsTx.Tables(0).Columns("id"), dsTx.Tables(1).Columns("transactionID")))
            Dim txRows = dsTx.Tables(0).Select()
            'If txRows.Length > 0 Then Await CommonPendingTransactionHandler.InsertTransactions(txRows).ConfigureAwait(False)
            Dim txs = txRows.Select(Function(x) New Transaction(CN, x))
            If txs.Count > 0 Then
                fT = txs.First
            End If
            If txID = "" Then
                If txs.Count > 0 Then 'redundant if
                    If Not String.IsNullOrEmpty(fT.fromWalletBB) AndAlso String.IsNullOrEmpty(fT.toWalletBB) Then
                        Dim bb = New BBTransactionProcessor(Customer, fT, reserveID, fT.toAddress, FiatCode)
                        Await bb.Process().ConfigureAwait(False)
                        pList.Clear()
                        pList.Add(New SqlParameter("@id", tID))
                        pList.Add(New SqlParameter("@customerID", CustomerID))
                        pList.Add(New SqlParameter("@createBy", DBNull.Value))
                        pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.bbBurn))
                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                        'TODO switch to step 9 and complete the transaction then switch to step 4 and let it do finish operations
                        Return False
                    Else
                        Dim toAddress As String, fromAddress As String, pk As String, pkID As String, sk As String, skID As String
                        Dim W = Wallets.FirstOrDefault(Function(x) x.address = fT.fromAddress)
                        coin = Coins.FindCoin(W.CoinCode, W.network)
                        If Not String.IsNullOrEmpty(fT.toWalletBB) AndAlso Not String.IsNullOrEmpty(fT.fromWalletBB) Then
                            toAddress = fT.toWalletBB
                            fromAddress = fT.fromWalletBB
                            pk = W.PrivateKeyBB
                            pkID = W.App.bbSecretKeyID
                            sk = Nothing
                            skID = Nothing
                            coin = Coins.FindCoin(coin.bbCoinCode, "BB")
                        Else
                            toAddress = fT.toAddress
                            fromAddress = fT.fromAddress
                            pk = W.PrivateKey
                            pkID = W.PrivateKeyID
                            sk = W.SignerKey
                            skID = W.SignerKeyID
                        End If

                        Dim id = Await ReplenishmentHandler.ReplenishGasIfNeeded(Me.Customer.themeURL, T, 0, 0, 0, GetReplenishmentConfig(eReplenishmentType.Regular, W), fromAddress, FiatCode, 0, coin, toAddress, False).ConfigureAwait(False)
                        If coin.CoinCode.ToLower <> "btc" AndAlso coin.CoinCode.ToLower <> "eth" AndAlso String.IsNullOrEmpty(id) Then
                            Return False
                        End If

                        Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "Waiting to refill Escrow Account").ConfigureAwait(False)
                        T.errorDelaySeconds = 0

                        IO.File.AppendAllText("c:\log\sendFees.txt", Now & " - customerID: " & CustomerID & " / fromAmount: " & amount & " / transaction: " & T.id & " / tid: " & tID & " sending" & vbCrLf)

                        Dim te = Await SendAsync(CN, fT, 0, 0, 0, fromAddress, pk, sk, pkID, skID, toAddress, coin, amount * CDec(Math.Pow(10, coin.Decimals)), Nothing, Nothing, False).ConfigureAwait(False)

                        IO.File.AppendAllText("c:\log\sendFees.txt", Now & " - customerID: " & CustomerID & " / fromAmount: " & amount & " / transaction: " & T.id & " / tid: " & tID & " / txID: " & te?.TxID & " sent" & vbCrLf)

                        If te?.LastError IsNot Nothing OrElse String.IsNullOrEmpty(te?.TxID) Then
                            pList.Clear()
                            pList.Add(New SqlParameter("@id", tID))
                            pList.Add(New SqlParameter("@customerID", CustomerID))
                            pList.Add(New SqlParameter("@createBy", DBNull.Value))
                            pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Cancelled))
                            pList.Add(New SqlParameter("@fromAmountFiat", 0))
                            pList.Add(New SqlParameter("@toAmountFiat", 0))
                            pList.Add(New SqlParameter("@fromAmount", 0))
                            pList.Add(New SqlParameter("@toAmount", 0))
                            pList.Add(New SqlParameter("@confirmDate", Now))
                            CommonPendingTransactionHandler.RemoveTransaction(tID)
                            If te?.LastError IsNot Nothing Then pList.Add(New SqlParameter("@lastError", te?.LastError.Message))
                            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                            'TODO ask Nick if we need status cancelled notification here
                            Throw New Exception("Error on process fee replenisment transaction in SendAsync", te?.LastError)
                        Else
                            txID = te.TxID
                        End If
                    End If

                    pList.Clear()
                    pList.Add(New SqlParameter("@id", tID))
                    pList.Add(New SqlParameter("@customerID", CustomerID))
                    pList.Add(New SqlParameter("@createBy", DBNull.Value))
                    pList.Add(New SqlParameter("@confirmDate", Now))
                    pList.Add(New SqlParameter("@txID", txID))
                    pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                    pList.Add(New SqlParameter("@fromAmount", amount))
                    pList.Add(New SqlParameter("@toAmount", amount))
                    pList.Add(New SqlParameter("@fromAmountFiat", amountFiat))
                    pList.Add(New SqlParameter("@toAmountFiat", amountFiat))

                    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                    SessionBasket.IsNewTransactionWaiting = True
                End If
            ElseIf fT.confirmStatus = eTransactionStatus.Unknown Then

                pList.Clear()
                pList.Add(New SqlParameter("@id", tID))
                pList.Add(New SqlParameter("@customerID", CustomerID))
                pList.Add(New SqlParameter("@createBy", DBNull.Value))
                pList.Add(New SqlParameter("@confirmDate", Now))
                'pList.Add(New SqlParameter("@txID", te.TxID))
                pList.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Processing))
                Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(pList).ConfigureAwait(False)
                SessionBasket.IsNewTransactionWaiting = True
            End If

            Return False
        Finally
            SubTask.Exit()
        End Try

    End Function

    Public Shared Async Function SendGasToReserve(replenishment As Replenishment, Address As String, privateKey As String, signerKey As String, privateKeyID As String, signerKeyID As String, coinCode As String, CustomerID As Integer, CN As SqlConnection) As Task(Of String)
        If replenishment Is Nothing Then Return Nothing
        If coinCode.ToLower = "btc" Then Return Nothing
        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@fromWallet", Address))
        Dim DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetPendingTransactionsCount", pList.ToArray).ConfigureAwait(False)
        If CInt(DT.Rows(0)("cnt")) = 0 Then
            Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(Address, ethcoin, 0, CryptoExtDataHelper.CreateExtData(replenishment)).ConfigureAwait(False))
            Dim amount = ethBalance - CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast")) * CDec(GlobalStaffing.GasMgr.GetGasMultiplier(ethcoin))
            If amount > 0 Then
                Dim result = Await SendAsync(CN, Nothing, 0, 0, 0, Address, privateKey, signerKey, privateKeyID, signerKeyID, replenishment.FromAddress, ethcoin, amount, Nothing, Nothing, True, False, "cg:" & Address).ConfigureAwait(False)
                Return result.TxID
            End If
        End If
        Return Nothing
    End Function

    Public Async Function GetBalanceAsync(wFrom As CustomerAccount, coin As CryptoCoin) As Task(Of BigInteger)
        Select Case wFrom.App.exchangeID
            Case ExchangeService.Exchange.None
                If coin.isbbEthBlockchain Then
                    Return Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(wFrom.bbAddress, coin, 0, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                Else
                    Return Await GetBalanceAsync(wFrom.address, coin).ConfigureAwait(False)
                End If
            Case Else
                Return Await GlobalStaffingCrypto.Crypto.GetBalancesAsync(wFrom.App.exchangeID, wFrom.App.apiKey, wFrom.App.SecretKey, wFrom.App.Tag, wFrom.App.proxy, coin).ConfigureAwait(False) * CDec(Math.Pow(10, coin.Decimals))
        End Select
    End Function
    Public Async Function GetBalanceAsync(fromAddress As String, coin As CryptoCoin) As Task(Of BigInteger)
        If coin.isbbEthBlockchain Then
            Dim fromW = Await WalletPoolMgr.bbWallet(fromAddress, coin.CoinCode).ConfigureAwait(False)
            If fromW IsNot Nothing Then
                Return Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(fromW.BBaddress, coin, 0, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
            Else
                Dim W = Wallets.FirstOrDefault(Function(x) x.address.ToLower = fromAddress.ToLower AndAlso x.bbCoinCode.ToLower = coin.CoinCode.ToLower)
                If W IsNot Nothing Then
                    Return Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(W.bbAddress, coin, 0, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
                End If
            End If
        End If
        Return Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(fromAddress, coin, 0, CryptoExtDataHelper.CreateExtData(Customer)).ConfigureAwait(False)
    End Function

    Protected Async Function AccountingStep1(T As Transaction, coin As CryptoCoin, Wfrom As CustomerAccount) As Task
        Try
            Await AccountingStep1Imp(T, coin, Wfrom)
        Catch ex As Exception
            Logger.Info($"Accounting. T.id: {T.id}", ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingStep1Imp(T As Transaction, coin As CryptoCoin, Wfrom As CustomerAccount) As Task
        Dim ar = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = T.id,
            .AccountIdDt = aps.GetByCode("3").Id,
            .AccountIdCt = If(coin.isBBNetwork, aps.GetByCode("5").Id, aps.GetByCode("1").Id),
            .CustomerIdDt = CustomerID,
            .CustomerIdCt = CustomerID,
            .AmountFiat = T.fromAmountFiat,
            .CoinIdDt = (Await cs.GetByCodeAsync(coin.CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(coin.CoinCode)).Id,
            .AmountCoinDt = T.fromAmount,
            .AmountCoinCt = T.fromAmount,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = T.toAddress,
            .WalletTypeCt = eWalletType.Application,
            .WalletIdCt = Wfrom.appID,
            .WalletAddressCt = T.fromAddress,
            .TransferReason = eTransferReason.ClientTransaction,
            .RecorderStep = 1
        }

        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(ar).ConfigureAwait(False)
    End Function

    Protected Async Function AccountingStep4(T As Transaction, coin As CryptoCoin, Wfrom As CustomerAccount, feeAmount As Decimal) As Task
        Try
            Await AccountingStep4Imp(T, coin, Wfrom, feeAmount)
        Catch ex As Exception
            Logger.Info($"Accounting. T.id: {T.id}", ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingStep4Imp(T As Transaction, coin As CryptoCoin, Wfrom As CustomerAccount, feeAmount As Decimal) As Task
        ' do not process if this is BB transfer
        If Not String.IsNullOrEmpty(T.fromWalletBB) Then Return
        Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.Transaction, T.id)
        If arMoves.Any(Function(x) x.RecorderStep.HasValue AndAlso x.RecorderStep.Value = 4) Then Return
        Dim armDt3 = arMoves.FirstOrDefault(Function(x) x.AccountIdDt = aps.GetByCode("3").Id)
        Dim armCt1 = arMoves.FirstOrDefault(Function(x) x.AccountIdCt = aps.GetByCode("1").Id)

        Dim docMoves = New List(Of AccountingRegisterItem)()

        'THIS IS THE THING WE MUST CHANGE
        'we didnt add Dt3-Ct1. so add this here
        If T.type = eTransactionType.ServiceReplenish AndAlso armCt1 Is Nothing Then
            Dim ar1 = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.Transaction,
                .RecorderId = T.id,
                .AccountIdDt = aps.GetByCode("3").Id,
                .AccountIdCt = aps.GetByCode("1").Id,
                .CustomerIdDt = CustomerID,
                .CustomerIdCt = CustomerID,
                .AmountFiat = T.fromAmountFiat,
                .CoinIdDt = (Await cs.GetByCodeAsync(coin.CoinCode)).Id,
                .CoinIdCt = (Await cs.GetByCodeAsync(coin.CoinCode)).Id,
                .AmountCoinDt = T.fromAmount,
                .AmountCoinCt = T.fromAmount,
                .WalletTypeDt = Nothing,
                .WalletIdDt = Nothing,
                .WalletAddressDt = T.toAddress,
                .WalletTypeCt = eWalletType.Application,
                .WalletIdCt = Wfrom.appID,
                .WalletAddressCt = T.fromAddress,
                .TransferReason = eTransferReason.ClientTransaction,
                .RecorderStep = 4
            }
            docMoves.Add(ar1)
            armDt3 = ar1
        End If

        Dim ar = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = T.id,
            .AccountIdDt = aps.GetByCode("4").Id,
            .AccountIdCt = aps.GetByCode("3").Id,
            .CustomerIdDt = CustomerID,
            .CustomerIdCt = CustomerID,
            .AmountFiat = T.fromAmountFiat,
            .CoinIdDt = (Await cs.GetByCodeAsync(coin.CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(coin.CoinCode)).Id,
            .AmountCoinDt = T.toAmount,
            .AmountCoinCt = T.fromAmount,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = Nothing,
            .WalletTypeCt = Nothing,
            .WalletIdCt = Nothing,
            .WalletAddressCt = armDt3.WalletAddressDt,
            .TransferReason = eTransferReason.ClientTransaction,
            .RecorderStep = 4
        }
        docMoves.Add(ar)

        Dim td = T.Details.FirstOrDefault(Function(x) x.Status.HasValue AndAlso x.Status.Value = True AndAlso x.isGas = False)

        'for native coin, we already took money. so use 3 for AccountDt
        If td.GasFiat > 0 Then
            ar = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.Transaction,
                .RecorderId = T.id,
                .AccountIdDt = aps.GetByCode("7").Id,
                .AccountIdCt = If(coin.IsNative, aps.GetByCode("3").Id, aps.GetByCode("1").Id),
                .CustomerIdDt = CustomerID,
                .CustomerIdCt = CustomerID,
                .AmountFiat = td.GasFiat,
                .CoinIdDt = Nothing,
                .CoinIdCt = (Await cs.GetByCodeAsync(coin.NativeCoinCode)).Id,
                .AmountCoinDt = 0,
                .AmountCoinCt = td.GasUsed,
                .WalletTypeDt = Nothing,
                .WalletIdDt = Nothing,
                .WalletAddressDt = Nothing,
                .WalletTypeCt = If(coin.IsNative, Nothing, CType(eWalletType.Application, eWalletType?)),
                .WalletIdCt = If(coin.IsNative, Nothing, CType(Wfrom.appID, Integer?)),
                .WalletAddressCt = If(coin.IsNative, armDt3.WalletAddressDt, T.fromAddress),
                .TransferReason = eTransferReason.Gas,
                .RecorderStep = 4
            }
            docMoves.Add(ar)

            Dim ar4 = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.Transaction,
                .RecorderId = T.id,
                .AccountIdDt = aps.GetByCode("8").Id,
                .AccountIdCt = aps.GetByCode("7").Id,
                .CustomerIdDt = T.CustomerID,
                .CustomerIdCt = CustomerID,
                .AmountFiat = td.GasFiat,
                .CoinIdDt = Nothing,
                .CoinIdCt = Nothing,
                .AmountCoinDt = 0,
                .AmountCoinCt = 0,
                .WalletTypeDt = Nothing,
                .WalletIdDt = Nothing,
                .WalletAddressDt = Nothing,
                .WalletTypeCt = Nothing,
                .WalletIdCt = Nothing,
                .WalletAddressCt = Nothing,
                .TransferReason = eTransferReason.Gas,
                .RecorderStep = 4
            }
            docMoves.Add(ar4)
        End If

        If feeAmount > 0 Then
            Dim ar5 = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.Transaction,
                .RecorderId = T.id,
                .AccountIdDt = aps.GetByCode("9").Id,
                .AccountIdCt = aps.GetByCode("8").Id,
                .CustomerIdDt = T.CustomerID,
                .CustomerIdCt = T.CustomerID,
                .AmountFiat = feeAmount,
                .CoinIdDt = Nothing,
                .CoinIdCt = Nothing,
                .AmountCoinDt = 0,
                .AmountCoinCt = 0,
                .WalletTypeDt = Nothing,
                .WalletIdDt = Nothing,
                .WalletAddressDt = Nothing,
                .WalletTypeCt = Nothing,
                .WalletIdCt = Nothing,
                .WalletAddressCt = Nothing,
                .TransferReason = eTransferReason.CustomerFee,
                .RecorderStep = 4
            }
            docMoves.Add(ar5)
        End If

        If T.type = eTransactionType.ServiceReplenish Then
            ar = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.Transaction,
                .RecorderId = T.id,
                .AccountIdDt = aps.GetByCode("8.1").Id,
                .AccountIdCt = aps.GetByCode("9").Id,
                .CustomerIdDt = CustomerID,
                .CustomerIdCt = CustomerID,
                .AmountFiat = T.toAmountFiat,
                .CoinIdDt = (Await cs.GetByCodeAsync(coin.CoinCode)).Id,
                .CoinIdCt = (Await cs.GetByCodeAsync(coin.CoinCode)).Id,
                .AmountCoinDt = 0,
                .AmountCoinCt = 0,
                .WalletTypeDt = Nothing,
                .WalletIdDt = Nothing,
                .WalletAddressDt = Nothing,
                .WalletTypeCt = Nothing,
                .WalletIdCt = Nothing,
                .WalletAddressCt = Nothing,
                .TransferReason = eTransferReason.PreChargedFee,
                .RecorderStep = 4
            }
            docMoves.Add(ar)
        End If

        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(docMoves).ConfigureAwait(False)
    End Function

    Protected Async Function AccountingStep6(T As Transaction, fromCoin As CryptoCoin, toCoin As CryptoCoin, Wfrom As CustomerAccount, depositAddress As String) As Task
        Try
            Await AccountingStep6Imp(T, fromCoin, toCoin, Wfrom, depositAddress)
        Catch ex As Exception
            Logger.Info($"Accounting. T.id: {T.id}", ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingStep6Imp(T As Transaction, fromCoin As CryptoCoin, toCoin As CryptoCoin, Wfrom As CustomerAccount, depositAddress As String) As Task
        ' do not process if this is BB transfer
        If Not String.IsNullOrEmpty(T.fromWalletBB) Then Return

        Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.Transaction, T.id)
        If arMoves.Any(Function(x) x.RecorderStep.HasValue AndAlso x.RecorderStep.Value = 6) Then Return

        Dim docMoves = New List(Of AccountingRegisterItem)()

        Dim ar = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = T.id,
            .AccountIdDt = aps.GetByCode("4").Id,
            .AccountIdCt = aps.GetByCode("6").Id,
            .CustomerIdDt = T.CustomerID,
            .CustomerIdCt = T.CustomerID,
            .AmountFiat = T.fromAmountFiat,
            .CoinIdDt = (Await cs.GetByCodeAsync(toCoin.CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(fromCoin.CoinCode)).Id,
            .AmountCoinDt = T.toAmount,
            .AmountCoinCt = T.fromAmount,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = Nothing,
            .WalletTypeCt = eWalletType.Application,
            .WalletIdCt = Wfrom.appID,
            .WalletAddressCt = T.fromAddress,
            .TransferReason = eTransferReason.ClientTransaction,
            .RecorderStep = 6
        }

        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar).ConfigureAwait(False)
        docMoves.Add(ar)

        Dim ar2 = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = T.id,
            .AccountIdDt = aps.GetByCode("3").Id,
            .AccountIdCt = aps.GetByCode("1").Id,
            .CustomerIdDt = CustomerID,
            .CustomerIdCt = CustomerID,
            .AmountFiat = T.fromAmountFiat,
            .CoinIdDt = (Await cs.GetByCodeAsync(fromCoin.CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(fromCoin.CoinCode)).Id,
            .AmountCoinDt = T.fromAmount,
            .AmountCoinCt = T.fromAmount,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = T.toAddress,
            .WalletTypeCt = eWalletType.Application,
            .WalletIdCt = Wfrom.appID,
            .WalletAddressCt = T.fromAddress,
            .TransferReason = eTransferReason.ClientTransaction,
            .RecorderStep = 6
        }

        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar2).ConfigureAwait(False)
        docMoves.Add(ar2)

        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(docMoves).ConfigureAwait(False)
    End Function

    Protected Async Function AccountingStep7Storno3_1(T As Transaction, arMoves As List(Of AccountingRegisterItem)) As Task(Of AccountingRegisterItem)
        ' actual FromAmount may have changed
        ' in such case, we need to update AmountCt and AmountDt
        'Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.Transaction, T.id)
        Dim arOrig = arMoves.Where(Function(x) x.AccountIdDt = aps.GetByCode("3").Id AndAlso x.AccountIdCt = aps.GetByCode("1").Id).FirstOrDefault()
        If arOrig Is Nothing Then Return Nothing

        Dim stornoAmount = arOrig.AmountCoinCt - T.fromAmount
        Dim stornoAmountFiat = arOrig.AmountFiat - T.fromAmountFiat
        If stornoAmount = 0 Then Return Nothing

        Dim storno = New AccountingRegisterItem With
        {
            .RecorderType = arOrig.RecorderType,
            .RecorderId = arOrig.RecorderId,
            .AccountIdDt = arOrig.AccountIdDt,
            .AccountIdCt = arOrig.AccountIdCt,
            .CustomerIdDt = arOrig.CustomerIdDt,
            .CustomerIdCt = arOrig.CustomerIdCt,
            .AmountFiat = -stornoAmountFiat,
            .CoinIdDt = arOrig.CoinIdDt,
            .CoinIdCt = arOrig.CoinIdCt,
            .AmountCoinDt = -stornoAmount,
            .AmountCoinCt = -stornoAmount,
            .WalletTypeDt = arOrig.WalletTypeDt,
            .WalletIdDt = arOrig.WalletIdDt,
            .WalletAddressDt = arOrig.WalletAddressDt,
            .WalletTypeCt = arOrig.WalletTypeCt,
            .WalletIdCt = arOrig.WalletIdCt,
            .WalletAddressCt = arOrig.WalletAddressCt,
            .TransferReason = arOrig.TransferReason,
            .Comment = "AccountingStep7Storno3_1",
            .RecorderStep = 7
        }
        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(storno).ConfigureAwait(False)
        Return storno
    End Function

    Protected Async Function AccountingStep7(T As Transaction, coin As CryptoCoin, Wfrom As CustomerAccount, td As BlockchainDetail) As Task
        Try
            Await AccountingStep7Imp(T, coin, Wfrom, td)
        Catch ex As Exception
            Logger.Info($"Accounting. T.id: {T.id}", ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingStep7Imp(T As Transaction, coin As CryptoCoin, Wfrom As CustomerAccount, td As BlockchainDetail) As Task
        If Not String.IsNullOrEmpty(T.fromWalletBB) Then Return
        Dim docMoves = New List(Of AccountingRegisterItem)()

        Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.Transaction, T.id)
        If arMoves.Any(Function(x) x.RecorderStep.HasValue AndAlso x.RecorderStep.Value = 7) Then Return
        Dim armDt3 = arMoves.FirstOrDefault(Function(x) x.AccountIdDt = aps.GetByCode("3").Id)

        Dim st = Await AccountingStep7Storno3_1(T, arMoves)
        If st IsNot Nothing Then docMoves.Add(st)

        Dim gasUsed = FeeHelper.GetGasAmount(td, coin)
        Dim gasFiat = Await FeeHelper.GetGasFiat(td, FiatCode).ConfigureAwait(False)

        'for native coin, we already took money. so use 3 for AccountDt
        'and we send to 3 with DestinationAddress, so use T.toAddress
        Dim ar = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = T.id,
            .AccountIdDt = aps.GetByCode("7").Id,
            .AccountIdCt = If(coin.IsNative, aps.GetByCode("3").Id, aps.GetByCode("1").Id),
            .CustomerIdDt = CustomerID,
            .CustomerIdCt = CustomerID,
            .AmountFiat = gasFiat,
            .CoinIdDt = Nothing,
            .CoinIdCt = (Await cs.GetByCodeAsync(coin.NativeCoinCode)).Id,
            .AmountCoinDt = 0,
            .AmountCoinCt = gasUsed,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = Nothing,
            .WalletTypeCt = If(coin.IsNative, Nothing, CType(eWalletType.Application, eWalletType?)),
            .WalletIdCt = If(coin.IsNative, Nothing, CType(Wfrom.appID, Integer?)),
            .WalletAddressCt = If(coin.IsNative, armDt3.WalletAddressDt, T.fromAddress),
            .TransferReason = eTransferReason.Gas,
            .RecorderStep = 7
        }
        docMoves.Add(ar)

        'if we didn't use our own funds, do not charge client
        'so decrease our debt
        Dim gasTxExists = Not coin.IsNative
        If Not gasTxExists Then
            ar = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.Transaction,
                .RecorderId = T.id,
                .AccountIdDt = aps.GetByCode("6").Id,
                .AccountIdCt = aps.GetByCode("7").Id,
                .CustomerIdDt = CustomerID,
                .CustomerIdCt = CustomerID,
                .AmountFiat = gasFiat,
                .CoinIdDt = (Await cs.GetByCodeAsync(coin.CoinCode)).Id,
                .CoinIdCt = Nothing,
                .AmountCoinDt = gasUsed,
                .AmountCoinCt = 0,
                .WalletTypeDt = eWalletType.Application,
                .WalletIdDt = Wfrom.appID,
                .WalletAddressDt = T.fromAddress,
                .WalletTypeCt = Nothing,
                .WalletIdCt = Nothing,
                .WalletAddressCt = Nothing,
                .TransferReason = eTransferReason.Gas,
                .RecorderStep = 7
            }
            docMoves.Add(ar)
        Else
            Dim ar4 = New AccountingRegisterItem With
            {
                .RecorderType = eDocumentType.Transaction,
                .RecorderId = T.id,
                .AccountIdDt = aps.GetByCode("8").Id,
                .AccountIdCt = aps.GetByCode("7").Id,
                .CustomerIdDt = T.CustomerID,
                .CustomerIdCt = CustomerID,
                .AmountFiat = gasFiat,
                .CoinIdDt = Nothing,
                .CoinIdCt = Nothing,
                .AmountCoinDt = 0,
                .AmountCoinCt = 0,
                .WalletTypeDt = Nothing,
                .WalletIdDt = Nothing,
                .WalletAddressDt = Nothing,
                .WalletTypeCt = Nothing,
                .WalletIdCt = Nothing,
                .WalletAddressCt = Nothing,
                .TransferReason = eTransferReason.Gas,
                .RecorderStep = 7
            }
            docMoves.Add(ar4)

            Dim ar5 = New AccountingRegisterItem With
                {
                    .RecorderType = eDocumentType.Transaction,
                    .RecorderId = T.id,
                    .AccountIdDt = aps.GetByCode("9").Id,
                    .AccountIdCt = aps.GetByCode("8").Id,
                    .CustomerIdDt = T.CustomerID,
                    .CustomerIdCt = T.CustomerID,
                    .AmountFiat = gasFiat,
                    .CoinIdDt = Nothing,
                    .CoinIdCt = Nothing,
                    .AmountCoinDt = 0,
                    .AmountCoinCt = 0,
                    .WalletTypeDt = Nothing,
                    .WalletIdDt = Nothing,
                    .WalletAddressDt = Nothing,
                    .WalletTypeCt = Nothing,
                    .WalletIdCt = Nothing,
                    .WalletAddressCt = Nothing,
                    .TransferReason = eTransferReason.CustomerFee,
                    .RecorderStep = 7
                }
            docMoves.Add(ar5)
        End If

        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(docMoves).ConfigureAwait(False)
    End Function

    Protected Async Function AccountingStep8Storno4_6(T As Transaction) As Task(Of AccountingRegisterItem)
        ' actual ToAmount may have changed
        Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.Transaction, T.id)
        Dim ar46 = arMoves.Where(Function(x) x.AccountIdDt = aps.GetByCode("4").Id AndAlso x.AccountIdCt = aps.GetByCode("6").Id).FirstOrDefault()
        If ar46 Is Nothing Then Return Nothing

        Dim stornoAmount = ar46.AmountCoinDt - T.toAmount
        Dim stornoAmountFiat = ar46.AmountFiat - T.toAmountFiat
        If stornoAmount = 0 Then Return Nothing

        Dim storno = New AccountingRegisterItem With
        {
            .RecorderType = ar46.RecorderType,
            .RecorderId = ar46.RecorderId,
            .AccountIdDt = ar46.AccountIdDt,
            .AccountIdCt = ar46.AccountIdCt,
            .CustomerIdDt = ar46.CustomerIdDt,
            .CustomerIdCt = ar46.CustomerIdCt,
            .AmountFiat = -stornoAmountFiat,
            .CoinIdDt = ar46.CoinIdDt,
            .CoinIdCt = ar46.CoinIdCt,
            .AmountCoinDt = -stornoAmount,
            .AmountCoinCt = 0,
            .WalletTypeDt = ar46.WalletTypeDt,
            .WalletIdDt = ar46.WalletIdDt,
            .WalletAddressDt = ar46.WalletAddressDt,
            .WalletTypeCt = ar46.WalletTypeCt,
            .WalletIdCt = ar46.WalletIdCt,
            .WalletAddressCt = ar46.WalletAddressCt,
            .TransferReason = ar46.TransferReason,
            .RecorderStep = 8
        }
        'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(storno).ConfigureAwait(False)
        Return storno
    End Function

    Protected Async Function AccountingStep8(T As Transaction, fromCoin As CryptoCoin, toCoin As CryptoCoin, Wfrom As CustomerAccount, realFee As Decimal, feeAmount As Decimal, Wto As CustomerAccount) As Task
        Try
            Await AccountingStep8Imp(T, fromCoin, toCoin, Wfrom, realFee, feeAmount, Wto)
        Catch ex As Exception
            Logger.Info($"Accounting. T.id: {T.id}", ex.ToString())
        End Try
    End Function

    Protected Async Function AccountingStep8Imp(T As Transaction, fromCoin As CryptoCoin, toCoin As CryptoCoin, Wfrom As CustomerAccount, realFee As Decimal, feeAmount As Decimal, Wto As CustomerAccount) As Task
        'Throw New ApplicationException("FIXME")
        ' FIX ME!!! we should call this function AFTER we update T.ToAmount

        Dim docMoves = New List(Of AccountingRegisterItem)()

        Dim arMoves = Await ars.GetAccountingRegisterMovements(eDocumentType.Transaction, T.id)
        If arMoves.Any(Function(x) x.RecorderStep.HasValue AndAlso x.RecorderStep.Value = 8) Then Return
        Dim armDt3 = arMoves.FirstOrDefault(Function(x) x.AccountIdDt = aps.GetByCode("3").Id)


        ' for BB we also should make this storno
        Dim st = Await AccountingStep8Storno4_6(T)
        If st IsNot Nothing Then docMoves.Add(st)

        If T.exchangeTicketID = 0 Then Return

        Dim dt3FiatSaldo = arMoves.Where(Function(x) x.AccountIdDt = aps.GetByCode("3").Id).Select(Function(x) x.AmountFiat).DefaultIfEmpty().Sum() _
                - arMoves.Where(Function(x) x.AccountIdCt = aps.GetByCode("3").Id).Select(Function(x) x.AmountFiat).DefaultIfEmpty().Sum()
        Dim dt3CoinSaldo = arMoves.Where(Function(x) x.AccountIdDt = aps.GetByCode("3").Id).Select(Function(x) x.AmountCoinDt).DefaultIfEmpty().Sum() _
                - arMoves.Where(Function(x) x.AccountIdCt = aps.GetByCode("3").Id).Select(Function(x) x.AmountCoinCt).DefaultIfEmpty().Sum()

        Dim ar = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = T.id,
            .AccountIdDt = aps.GetByCode("6").Id,
            .AccountIdCt = aps.GetByCode("3").Id,
            .CustomerIdDt = CustomerID,
            .CustomerIdCt = CustomerID,
            .AmountFiat = dt3FiatSaldo,
            .CoinIdDt = (Await cs.GetByCodeAsync(fromCoin.CoinCode)).Id,
            .CoinIdCt = (Await cs.GetByCodeAsync(toCoin.CoinCode)).Id,
            .AmountCoinDt = dt3CoinSaldo,
            .AmountCoinCt = dt3CoinSaldo,
            .WalletTypeDt = eWalletType.Application,
            .WalletIdDt = Wfrom.appID,
            .WalletAddressDt = T.fromAddress,
            .WalletTypeCt = Nothing,
            .WalletIdCt = Nothing,
            .WalletAddressCt = armDt3?.WalletAddressDt,
            .TransferReason = eTransferReason.ClientTransaction,
            .RecorderStep = 8
        }
        docMoves.Add(ar)

        'payed exchange (Binance) commission
        ar = New AccountingRegisterItem With
        {
           .RecorderType = eDocumentType.Transaction,
           .RecorderId = T.id,
           .AccountIdDt = aps.GetByCode("7").Id,
           .AccountIdCt = aps.GetByCode("1.1").Id,
           .CustomerIdDt = T.CustomerID,
           .CustomerIdCt = CustomerID,
           .AmountFiat = realFee,
           .CoinIdDt = Nothing,
           .CoinIdCt = Nothing,
           .AmountCoinDt = 0,
           .AmountCoinCt = 0,
           .WalletTypeDt = Nothing,
           .WalletIdDt = Nothing,
           .WalletAddressDt = Nothing,
           .WalletTypeCt = Nothing,
           .WalletIdCt = Nothing,
           .WalletAddressCt = Nothing,
           .TransferReason = eTransferReason.ExchangeCommission,
           .RecorderStep = 8
        }
        docMoves.Add(ar)

        'rebilled to client
        ar = New AccountingRegisterItem With
        {
           .RecorderType = eDocumentType.Transaction,
           .RecorderId = T.id,
           .AccountIdDt = aps.GetByCode("8").Id,
           .AccountIdCt = aps.GetByCode("7").Id,
           .CustomerIdDt = T.CustomerID,
           .CustomerIdCt = CustomerID,
           .AmountFiat = realFee,
           .CoinIdDt = Nothing,
           .CoinIdCt = Nothing,
           .AmountCoinDt = 0,
           .AmountCoinCt = 0,
           .WalletTypeDt = Nothing,
           .WalletIdDt = Nothing,
           .WalletAddressDt = Nothing,
           .WalletTypeCt = Nothing,
           .WalletIdCt = Nothing,
           .WalletAddressCt = Nothing,
           .TransferReason = eTransferReason.ExchangeCommission,
           .RecorderStep = 8
        }
        docMoves.Add(ar)

        Dim ar5 = New AccountingRegisterItem With
        {
            .RecorderType = eDocumentType.Transaction,
            .RecorderId = T.id,
            .AccountIdDt = aps.GetByCode("9").Id,
            .AccountIdCt = aps.GetByCode("8").Id,
            .CustomerIdDt = T.CustomerID,
            .CustomerIdCt = T.CustomerID,
            .AmountFiat = feeAmount,
            .CoinIdDt = Nothing,
            .CoinIdCt = Nothing,
            .AmountCoinDt = 0,
            .AmountCoinCt = 0,
            .WalletTypeDt = Nothing,
            .WalletIdDt = Nothing,
            .WalletAddressDt = Nothing,
            .WalletTypeCt = Nothing,
            .WalletIdCt = Nothing,
            .WalletAddressCt = Nothing,
            .TransferReason = eTransferReason.CustomerFee,
            .RecorderStep = 8
        }
        docMoves.Add(ar5)

        ''WHY is it here?
        ''this produces duplicate in IncomingTxHandler
        'If Wto IsNot Nothing Then
        '    Dim ar6 = New AccountingRegisterItem With
        '    {
        '        .RecorderType = eDocumentType.Transaction,
        '        .RecorderId = T.id,
        '        .AccountIdDt = aps.GetByCode("1").Id,
        '        .AccountIdCt = aps.GetByCode("4").Id,
        '        .CustomerIdDt = If(String.IsNullOrEmpty(Wto.bbAddress), CustomerID, ReservePoolMgr.GetConsolidationCustomerId()),
        '        .CustomerIdCt = CustomerID,
        '        .AmountFiat = T.toAmountFiat,
        '        .CoinIdDt = (Await cs.GetByCodeAsync(T.toCoinCode)).Id,
        '        .CoinIdCt = (Await cs.GetByCodeAsync(T.toCoinCode)).Id,
        '        .AmountCoinDt = T.toAmount,
        '        .AmountCoinCt = T.toAmount,
        '        .WalletTypeDt = eWalletType.Application,
        '        .WalletIdDt = Wto.appID,
        '        .WalletAddressDt = Wto.address,
        '        .WalletTypeCt = Nothing,
        '        .WalletIdCt = Nothing,
        '        .WalletAddressCt = Nothing,
        '        .TransferReason = eTransferReason.Incoming,
        '        .RecorderStep = 8
        '    }

        '    'Await ServiceFactory.GetAccountingRegisterService().AddMovementAsync(ar6).ConfigureAwait(False)
        '    docMoves.Add(ar6)

        'End If

        Await ServiceFactory.GetAccountingRegisterService().AddMovementsAsync(docMoves).ConfigureAwait(False)
    End Function

    Protected Function AccountingMintCoin(bbRow As Integer, AmountFiat As Decimal, bbCoinCode As String, amount As Decimal, toWallet As CustomerAccount) As Task
        Return accountingService.AccountingMintCoin(bbRow, AmountFiat, bbCoinCode, amount, toWallet, CustomerID)
    End Function

    Protected Function NeedUseWyreForTransaction(t As Transaction, wFrom As CustomerAccount) As Boolean
        Dim useWyreForCustomer = ReservePoolMgr.IsWyreReserveNeeded(Customer)

        Return (useWyreForCustomer AndAlso wFrom.Provider = eNetworkProvider.Wyre) OrElse wFrom.Provider = eNetworkProvider.Wyre
    End Function

    'with enabled consolidation, we can set MASTER as a source address. this will be resolved on TES side
    Protected Function GetWyreWalletForTransaction(t As Transaction) As Task(Of String)
        Return Task.FromResult("MASTER")
        'Dim w = Await wcws.FindWalletByAddress(t.fromAddress)
        'If w Is Nothing Then
        '    Throw New ApplicationException($"Wyre ReserveWallet not found. address {t.fromAddress}")
        'End If
        'Return w.WalletData.Srn
    End Function

    Protected Function FindWyreUserIdForCustomer() As String
        Dim a = Apps.FirstOrDefault(Function(x) Not String.IsNullOrEmpty(x.wyreUserID))
        Return a?.wyreUserID
    End Function

    'Protected Function GetDefaultExchange(t As Transaction, wTo As CustomerAccount) As eExchangeType
    '    Dim wyreCoins = New List(Of CryptoCoin)()
    '    wyreCoins.Add(New CryptoCoin With {.CoinCode = "ETH", .Network = "ETH"})
    '    wyreCoins.Add(New CryptoCoin With {.CoinCode = "USDC", .Network = "ETH"})
    '    wyreCoins.Add(New CryptoCoin With {.CoinCode = "USDT", .Network = "ETH"})
    '    wyreCoins.Add(New CryptoCoin With {.CoinCode = "BTC", .Network = "BTC"})
    '    Dim res = eExchangeType.Binance
    '    If wTo IsNot Nothing AndAlso
    '            ReservePoolMgr.IsWyreReserveNeeded(wTo.App) AndAlso

    '        Then

    '    End If
    'End Function

    'Public Shared Async Function SaveExchangeState(T As Transaction, state As ExchangeTaskState) As Task
    '    If T.ExchangeState = state Then
    '        Return
    '    End If

    '    Dim pList As New List(Of SqlParameter)
    '    pList.Add(New SqlParameter("@id", T.id))
    '    pList.Add(New SqlParameter("@customerID", T.CustomerID))
    '    pList.Add(New SqlParameter("@createBy", DBNull.Value))
    '    pList.Add(New SqlParameter("@exchangeState", state))
    '    pList.Add(New SqlParameter("@saveLevel", 3))
    '    Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(T, pList).ConfigureAwait(False)

    '    T.ExchangeState = state
    'End Function

    Private Async Function CreateKdaFinalization(t As Transaction) As Task
        Dim fromCoin = Coins.FindCoin(t.fromCoinCode, t.fromNetwork)
        Dim toCoin = Coins.FindCoin(t.toCoinCode, t.Network)
        If Not fromCoin.isKdaBlockchain() OrElse Not toCoin.isKdaBlockchain() Then Return
        Dim acFrom = GlobalStaffingCrypto.Crypto.ParseKadenaAddressChain(t.fromAddress)
        Dim acTo = GlobalStaffingCrypto.Crypto.ParseKadenaAddressChain(t.toAddress)
        If acFrom.Chain = GlobalStaffingCrypto.Crypto.DefaultKDAChain.ToString() Then Return

        'we need only transactions where To and From are the same, but on different chains
        'or consolidation (to preferred wallet)
        If Not (t.type = eTransactionType.Consolidation OrElse String.Compare(acFrom.Address, acTo.Address, True) = 0) Then
            Return
        End If

        Dim ts = ServiceFactory.GetTransactionsService()
        Dim fts = ServiceFactory.GetFinalizationTransactionService()

        Dim ftxs = Await fts.FindByParentTransactionId(t.id)
        If ftxs.Any() Then Return

        Dim ft = New FinalizationTransaction With {
            .CoinCode = fromCoin.CoinCode,
            .Network = fromCoin.Network,
            .TxId = t.txID,
            .ParentTransactionId = t.id,
            .Status = eFinalizationTrasactionStatus.Pending
        }

        Await fts.SaveTransaction(ft)

        Logger.Info($"CreateKdaConsolidation", $"Created KDA consolidation. TransactionId: {t.id}, FinalizationId: {ft.Id}")
    End Function

    Private Async Function CleanUpOnCancel(T As Transaction) As Task
        SubTask.Enter("CleanUpOnCancel")
        Try
            If T.confirmStatus <> eTransactionStatus.Cancelled Then Return
            Dim rtList = Await ReservePoolMgr.GetReserveTransactions(T.id).ConfigureAwait(False)
            For Each RT In rtList
                If RT.confirmStatus <> eTransactionStatus.Complete AndAlso RT.confirmStatus <> eTransactionStatus.Cancelled Then
                    RT.confirmStatus = eTransactionStatus.Cancelled
                    Await RT.SaveAsync(CN).ConfigureAwait(False)
                End If
            Next
        Finally
            SubTask.Exit()
        End Try
    End Function

    Public Async Function AbortSigningTransaction(transactionID As Integer) As Task
        ' процедура spSaveMpcSignTransactionStatus сбросит confirmStatus до -2 и exchangeState установит в 201 (ждем перезапуска транзакции через UI)
        Dim dt = Await DB.ExecuteDSAsyncV2(CN, "spSaveMpcSignTransactionStatus", New SqlParameter() {
                                     New SqlParameter("@transactionID", transactionID),
                                     New SqlParameter("@status", 0)}, "PendingTransactionHandler.AbortSigningTransaction").ConfigureAwait(False)
        CommonPendingTransactionHandler.NeedRefresh(transactionID) = True
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        mrs.RemoveTxSigningRequest(transactionID)
        Await ExecutionTimeLogger.Log($"AbortSigningTransaction({transactionID})", TimeSpan.Zero).ConfigureAwait(False)
    End Function

    Private Shared Sub PopulateMPCSigningData(t As Transaction, te As TransferEvent)
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr = mrs.GetTxSigningRequest(t.id)
        Dim ctd = mrs.GetTxSigningRequestChildDetails(t.id)
        te.MpcSignatureData = sr
        te.ChildDetails = ctd
    End Sub
    Private Shared Sub PopulateMPCDetailsForSigningDefi(T As Transaction, R As ExchangeTaskResult)
        Dim ctd = New ChildTxDetails With {.ExpectedTransactionsCount = R.ExpectedActions.Count}
        Dim dDescr = New Dictionary(Of String, String)()
        If R.ExpectedActions?.Count > 0 Then
            ctd.Descriptions = R.ExpectedActions.Select(Function(x) New SignTxInfo With {.Key = x.TxKey, .Description = x.InfoDataStr}).ToList()

            Dim mrs = ServiceFactory.GetMpcRequestsService()
            mrs.RegisterTxSigningRequestChildDetails(T.id, ctd)
        End If

    End Sub
    Private Sub MarkMPCDetailsAsFinished(transactionId As Integer, rslt As ExchangeTaskResult)
        Dim mrs = ServiceFactory.GetMpcRequestsService()
        Dim sr = New MpcSignatureData With {.TransactionId = transactionId, .LastError = rslt?.LastError, .IsFinished = True, .IsSuccess = (rslt IsNot Nothing AndAlso rslt.Status = ExchangeService.ExchangeTaskState.Completed), .MessagesToSign = New List(Of MsgToSign)()}
        mrs.RegisterTxSigningRequest(sr)
    End Sub

    Private Function GetDefaultProxy(A As CustomerApp) As ExchangeService.ProxyAccount
        Select Case A.exchangeID
            Case ExchangeService.Exchange.GateIo
                Return New ExchangeService.ProxyAccount With {.RawData = GateIoProxy}
        End Select

        Return Nothing
    End Function
End Class

'Public Class EthReplenishment
'    Public Property AmountFiat As Decimal
'    Public Property LowLimit As Decimal
'    Public Property FromAddress As String
'    Public Property PrivateKey As String
'    Public Property PrivateKeyID As String

'    Public Function Clone() As EthReplenishment
'        Return DirectCast(Me.MemberwiseClone(), EthReplenishment)
'    End Function
'End Class