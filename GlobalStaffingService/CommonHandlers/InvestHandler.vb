Imports System.Threading
Imports CoinChangeApi.Model
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffingCrypto.ExchangeService

<WorkingPeriod(10, 600)>
Public Class InvestHandler
    Inherits CommonHandlerBase
    Protected runningTask As Task
    Protected Shared lastTime As Long
    Protected Shared lOffers As New List(Of GlobalStaffing.InvestOffer)
    Protected Shared Svc As Invest
    Protected Shared DB As InvestService
    Protected Shared lProviders As List(Of Integer)
    Private Shared lastException As Exception
    Private Shared syncObject As New SemaphoreSlim(1, 1)


    Protected Overrides Async Function RunAsync() As Task
        Dim tm = (Stopwatch.GetTimestamp() - lastTime) / Stopwatch.Frequency
        If tm >= 300 Then ' start task every 5 minutes if previous task was finished
            If runningTask Is Nothing OrElse runningTask.IsCanceled OrElse runningTask.IsCompleted OrElse runningTask.IsFaulted Then
                lastTime = Stopwatch.GetTimestamp()
                runningTask = Task.Run(Async Sub() Await ProcessTasks().ConfigureAwait(False))
            End If
        End If
    End Function

    Private Async Function ProcessTasks() As Task
        If Not Await syncObject.WaitAsync(100).ConfigureAwait(False) Then Return
        Try
            Init()
            Await UpdateOffers().ConfigureAwait(False)
            Await UpdateRunningInvestments().ConfigureAwait(False)
        Catch ex As Exception
            If lastException Is Nothing OrElse lastException.Message <> ex.Message Then
                lastException = ex
                Logger.Log("InvestHandler.ProcessTasks", ex)
            End If
        Finally
            syncObject.Release()
        End Try
    End Function

    Private Shared Sub Init()
        If Svc IsNot Nothing Then Return
        Svc = New Invest()
        lProviders = Svc.GetProviders().ToList()
        DB = Biz.Services.ServiceFactory.GetInvestService()
    End Sub

    Private Shared Async Function UpdateOffers() As Task
        Try

            Dim tasks As New List(Of Task(Of IList(Of GlobalStaffing.InvestOffer)))
            Dim newOffers = New List(Of GlobalStaffing.InvestOffer)
            If lOffers.Count = 0 Then
                Dim DT = Await DB.GetInvestOfferAsync().ConfigureAwait(False)
                newOffers.AddRange(DT.Select().Select(Function(x) New GlobalStaffing.InvestOffer(x)))
                lOffers.AddRange(newOffers)
            Else
                newOffers.AddRange(lOffers)
            End If
            For Each P In lProviders
                tasks.Add(Task.Run(Async Function() Await Svc.GetOffersAsync(P).ConfigureAwait(False)))
            Next
            Dim results = (Await Task.WhenAll(tasks).ConfigureAwait(False)).ToList()
            Dim OffersToRemove As New List(Of Integer)
            For Each Offer In newOffers
                Dim O As GlobalStaffing.InvestOffer = Nothing
                If results.FirstOrDefault(Function(x) x.FirstOrDefault(Function(y)
                                                                           If y.ProviderID = Offer.ProviderID AndAlso
                                                                        y.PoolKey = Offer.PoolKey Then
                                                                               O = y
                                                                               Return True
                                                                           End If
                                                                           Return False
                                                                       End Function) IsNot Nothing) IsNot Nothing Then
                    If O.APY > 99999 Then
                        O.APY = 99999
                    End If
                    Offer.Name = O.Name
                    Offer.Network = O.Network
                    Offer.Protocol = O.Protocol
                    Offer.FeeTier = O.FeeTier
                    Offer.TVL = Math.Round(O.TVL, 2)
                    Offer.APY = O.APY
                    Offer.RewardAPY = O.RewardAPY
                    Offer.Vol1 = O.Vol1
                    Offer.Vol30 = O.Vol30
                    Offer.CoinCode1 = O.CoinCode1
                    Offer.CoinCode2 = O.CoinCode2
                Else
                    'Offer not found - mark deleted
                    OffersToRemove.Add(Offer.ID)
                    Offer.ProviderID = 0
                    Offer.PoolKey = ""
                End If
                Dim DT = Await DB.SaveInvestOfferAsync(Offer).ConfigureAwait(False)
                If DT.Rows.Count > 0 Then
                    Offer.Init(DT.Rows(0))
                End If
            Next
            newOffers.RemoveAll(Function(x) OffersToRemove.Contains(x.ID))
            For Each lst In results
                For Each Offer In lst
                    If newOffers.FirstOrDefault(Function(x) x.ProviderID = Offer.ProviderID AndAlso x.PoolKey = Offer.PoolKey) Is Nothing Then
                        Offer.ID = 0
                        Dim DT = Await DB.SaveInvestOfferAsync(Offer).ConfigureAwait(False)
                        If DT.Rows.Count > 0 Then
                            Offer.ID = CInt(DT.Rows(0)("id"))
                            newOffers.Add(Offer)
                        End If
                    End If
                Next Offer
            Next lst
            lOffers = newOffers
            SessionBasket.GetInvestOffers = Nothing
        Catch ex As Exception
            If lastException Is Nothing OrElse lastException.Message <> ex.Message Then
                lastException = ex
                Logger.Log("InvestHandler.ProcessTasks", ex)
            End If
        End Try
    End Function

    Private Async Function UpdateRunningInvestments() As Task
        Dim DS = Await DB.GetCurrentInvestmentsAsync().ConfigureAwait(False)
        Dim lInv = DS.Tables(0).Select().Select(Function(x) New Investment(x))
        Dim lPos = DS.Tables(1).Select().Select(Function(x) New InvestPosition(x))
        Dim lBal = DS.Tables(2).Select().Select(Function(x) New InvestBalance(x))

        For Each inv In lInv.Where(Function(x) x.Status = 2)
            Dim pos = lPos.Where(Function(x) x.InvestID = inv.ID)
            Dim bal = lBal.FirstOrDefault(Function(x) x.InvestID = inv.ID)
            Try
                Await UpdateInvestment(inv, pos, bal, False).ConfigureAwait(False)
            Catch ex As Exception
                Logger.Log($"InvestHandler.UpdateInvestment ({inv.ID})", ex)
            End Try
        Next
    End Function

    Private Shared Async Function UpdateInvestment(inv As Investment, pos As IEnumerable(Of InvestPosition), bal As InvestBalance, forceBalances As Boolean) As Task
        'If bal Is Nothing OrElse bal.CreateDate.Date < Today AndAlso Now.TimeOfDay > TimeSpan.FromHours(1) Then
        '    Dim newBal = Await Svc.GetBalanceAsync(inv.ProviderID, inv.ProviderAccountID).ConfigureAwait(False)
        '    newBal.ID = 0
        '    Dim DT = Await DB.SaveInvestBalanceAsync(newBal).ConfigureAwait(False)
        '    'If DT.Rows.Count > 0 Then
        '    '    newBal.ID = CInt(DT.Rows(0)("id"))
        '    'End If
        'End If
        Dim cust = CachedCustomers.FirstOrDefault(Function(x) x.ID = inv.CustomerID)
        If cust Is Nothing Then Throw New Exception($"Customer not found in cache: {inv.CustomerID}")
        Dim app = cust.Apps.FirstOrDefault(Function(x) x.ID = inv.AppID)
        If app Is Nothing Then Throw New Exception($"Customer App not found in cache for appID: {inv.AppID}")
        Dim coinCode = app.bankName

        Dim newPos = Await Svc.GetPositionAsync(inv.ProviderID, inv.ProviderAccountID).ConfigureAwait(False)
        For Each P In newPos
            Dim oldP = pos.FirstOrDefault(Function(x) x.InvestID = inv.ID AndAlso x.CoinCode = P.CoinCode AndAlso x.Network = P.Network)
            If oldP IsNot Nothing Then
                P.ID = oldP.ID
            End If
            P.InvestID = inv.ID
            If (inv.ProviderID = 2 OrElse inv.ProviderID = 3) AndAlso newPos.Count = 1 AndAlso bal IsNot Nothing AndAlso Await CoinRates.CanConvert(coinCode, P.CoinCode).ConfigureAwait(False) Then
                'может работать неправильно, если несколько коинов. общий баланс это не тоже самое, что баланс отдельного коина
                Dim b = Await CoinRates.ConvertAmountAsync(coinCode, P.CoinCode, bal.TotalDeposits - bal.TotalWithdrawals).ConfigureAwait(False)
                If P.Balance > b Then
                    P.Earned = P.Balance - b
                    P.Balance = b
                End If
            End If
            Dim DT = Await DB.SaveInvestPositionAsync(P).ConfigureAwait(False)
            'If DT.Rows.Count > 0 Then
            '    P.ID = CInt(DT.Rows(0)("id"))
            'End If
        Next
        If forceBalances OrElse bal Is Nothing OrElse (bal.CreateDate.Date.AddHours((bal.CreateDate.Hour / 6 + 1) * 6) < Now) Then
            If bal Is Nothing Then
                bal = New InvestBalance With {
                    .ID = 0,
                    .CreateDate = Today,
                    .InvestID = inv.ID,
                    .EarnBalanceCoin = 0,
                    .EarnBalanceFiat = 0,
                    .PrincipalBalanceCoin = 0,
                    .PrincipalBalanceFiat = 0,
                    .PrincipalRunningBalanceCoin = 0,
                    .PrincipalRunningBalanceFiat = 0,
                    .TotalDeposits = 0,
                    .TotalWithdrawals = 0
                    }
            End If

            Dim newBal As New InvestBalance With {
                    .ID = If(forceBalances AndAlso bal IsNot Nothing, bal.ID, 0),
                    .CreateDate = Today,
                    .InvestID = inv.ID,
                    .EarnBalanceCoin = newPos.Sum(Function(x) CoinRates.ConvertAmountAsync(x.CoinCode, coinCode, x.Earned).GetAwaiter().GetResult()),
                    .EarnBalanceFiat = 0,
                    .PrincipalBalanceCoin = -1,
                    .PrincipalBalanceFiat = -1,
                    .PrincipalRunningBalanceCoin = newPos.Sum(Function(x) CoinRates.ConvertAmountAsync(x.CoinCode, coinCode, x.Balance).GetAwaiter().GetResult()),
                    .PrincipalRunningBalanceFiat = 0,
                    .TotalDeposits = -1,
                    .TotalWithdrawals = -1
                }
            newBal.EarnBalanceFiat = Await CoinRates.ConvertAmountAsync(coinCode, cust.fiatCode, newBal.EarnBalanceCoin).ConfigureAwait(False)
            newBal.PrincipalRunningBalanceFiat = Await CoinRates.ConvertAmountAsync(coinCode, cust.fiatCode, newBal.PrincipalRunningBalanceCoin).ConfigureAwait(False)
            Await DB.SaveInvestBalanceAsync(newBal).ConfigureAwait(False)
        End If
        SessionBasket.GetInvest(inv.CustomerID) = Nothing
    End Function

    Public Shared Async Function UpdateBalances(inv As Investment) As Task
        If DB Is Nothing Then Init()
        Dim pos = Await DB.GetPositionsAsync(inv.CustomerID, inv.ID).ConfigureAwait(False)
        Dim bal = Await DB.GetBalancesAsync(inv.CustomerID, inv.ID).ConfigureAwait(False)
        Await UpdateInvestment(inv, pos, bal.LastOrDefault, True).ConfigureAwait(False)
    End Function

    Public Shared Async Function FindOffer(poolKey As String) As Task(Of GlobalStaffing.InvestOffer)
        If lOffers.Count = 0 Then
            If DB Is Nothing Then Init()
            Dim retry As Boolean
            Dim tryCount = 5
            Do
                retry = False
                Try
                    Dim DT = Await DB.GetInvestOfferAsync().ConfigureAwait(False)
                    lOffers.AddRange(DT.Select().Select(Function(x) New GlobalStaffing.InvestOffer(x)))
                Catch ex As Exception
                    If ex.Message.IndexOf("Please retry") >= 0 Then
                        retry = True
                        tryCount -= 1
                    End If
                End Try
            Loop While (retry AndAlso tryCount > 0)

        End If
        Dim res = lOffers.FirstOrDefault(Function(x) x.PoolKey.ToLower() = poolKey.ToLower())
        'If res Is Nothing Then
        '    Logger.Info("InvestHandler.FindOffer", $"PoolKey {poolKey} not found in the list :{vbCrLf}{String.Join(vbCrLf, lOffers.Select(Function(x) x.PoolKey))}")
        'End If
        Return res
    End Function
    Public Shared Async Function FindInvest(customerID As Integer, providerAccountID As String) As Task(Of GlobalStaffing.Investment)
        Dim dt = Await DB.GetInvestmentAsync(customerID).ConfigureAwait(False)
        Dim rows = dt.Select($"providerAccountID='{providerAccountID}'")
        If rows.Length = 0 Then Return Nothing
        Return New Investment(rows(0))
    End Function
End Class
