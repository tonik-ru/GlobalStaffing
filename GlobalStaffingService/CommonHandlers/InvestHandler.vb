Imports CoinChangeApi.Model
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services

<WorkingPeriod(30, 600)>
Public Class InvestHandler
    Inherits CommonHandlerBase
    Protected runningTask As Task
    Protected Shadows lastRun As Long
    Protected lOffers As New List(Of InvestOffer)
    Protected Svc As Invest
    Protected DB As InvestService
    Protected lProviders As List(Of Integer)
    Private Shared lastException As Exception


    Protected Overrides Async Function RunAsync() As Task
        Dim tm = (Stopwatch.GetTimestamp() - lastRun) / Stopwatch.Frequency
        If tm >= 300 Then ' start task every 5 minutes if previous task was finished
            If runningTask Is Nothing OrElse runningTask.IsCanceled OrElse runningTask.IsCompleted OrElse runningTask.IsFaulted Then
                lastRun = Stopwatch.GetTimestamp()
                runningTask = Task.Run(Async Sub() Await ProcessTasks().ConfigureAwait(False))
            End If
        End If
    End Function

    Private Async Function ProcessTasks() As Task
        Try
            Init()
            Await UpdateOffers().ConfigureAwait(False)
            Await UpdateRunningInvestments().ConfigureAwait(False)
        Catch ex As Exception
            If lastException Is Nothing OrElse lastException.Message <> ex.Message Then
                lastException = ex
                Logger.Log("InvestHandler.ProcessTasks", ex)
            End If
        End Try
    End Function

    Private Sub Init()
        If Svc IsNot Nothing Then Return
        Svc = New Invest()
        lProviders = Svc.GetProviders().ToList()
        DB = Biz.Services.ServiceFactory.GetInvestService()
    End Sub

    Private Async Function UpdateOffers() As Task
        Dim tasks As New List(Of Task(Of IList(Of InvestOffer)))
        If lOffers.Count = 0 Then
            Dim DT = Await DB.GetInvestOfferAsync().ConfigureAwait(False)
            lOffers.AddRange(DT.Select().Select(Function(x) New InvestOffer(x)))
        End If
        For Each P In lProviders
            tasks.Add(Task.Run(Async Function() Await Svc.GetOffersAsync(P).ConfigureAwait(False)))
        Next
        Dim results = (Await Task.WhenAll(tasks).ConfigureAwait(False)).ToList()
        Dim OffersToRemove As New List(Of Integer)
        For Each Offer In lOffers
            Dim O As InvestOffer = Nothing
            If results.FirstOrDefault(Function(x) x.FirstOrDefault(Function(y)
                                                                       If y.ProviderID = Offer.ProviderID AndAlso
                                                                        y.PoolKey = Offer.PoolKey Then
                                                                           O = y
                                                                           Return True
                                                                       End If
                                                                       Return False
                                                                   End Function) IsNot Nothing) IsNot Nothing Then
                Offer.Name = O.Name
                Offer.Network = O.Network
                Offer.Protocol = O.Protocol
                Offer.FeeTier = O.FeeTier
                Offer.TVL = O.TVL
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
        lOffers.RemoveAll(Function(x) OffersToRemove.Contains(x.ID))
        For Each lst In results
            For Each Offer In lst
                If lOffers.FirstOrDefault(Function(x) x.ProviderID = Offer.ProviderID AndAlso x.PoolKey = Offer.PoolKey) Is Nothing Then
                    Offer.ID = 0
                    Dim DT = Await DB.SaveInvestOfferAsync(Offer).ConfigureAwait(False)
                    If DT.Rows.Count > 0 Then
                        Offer.ID = CInt(DT.Rows(0)("id"))
                        lOffers.Add(Offer)
                    End If
                End If
            Next Offer
        Next lst
    End Function

    Private Async Function UpdateRunningInvestments() As Task
        Dim DS = Await DB.GetCurrentInvestmentsAsync().ConfigureAwait(False)
        Dim lInv = DS.Tables(0).Select().Select(Function(x) New Investment(x))
        Dim lPos = DS.Tables(1).Select().Select(Function(x) New InvestPosition(x))
        Dim lBal = DS.Tables(2).Select().Select(Function(x) New InvestBalance(x))

        For Each inv In lInv
            Dim pos = lPos.Where(Function(x) x.InvestID = inv.ID)
            Dim bal = lBal.FirstOrDefault(Function(x) x.InvestID = inv.ID)
            Await UpdateInvestment(inv, pos, bal).ConfigureAwait(False)
        Next
    End Function

    Private Async Function UpdateInvestment(inv As Investment, pos As IEnumerable(Of InvestPosition), bal As InvestBalance) As Task
        If bal Is Nothing OrElse bal.CreateDate.Date < Today AndAlso Now.TimeOfDay > TimeSpan.FromHours(1) Then
            Dim newBal = Await Svc.GetBalanceAsync(inv.ProviderID, inv.ProviderAccountID).ConfigureAwait(False)
            newBal.ID = 0
            Dim DT = Await DB.SaveInvestBalanceAsync(newBal).ConfigureAwait(False)
            'If DT.Rows.Count > 0 Then
            '    newBal.ID = CInt(DT.Rows(0)("id"))
            'End If
        End If

        Dim newPos = Await Svc.GetPositionAsync(inv.ProviderID, inv.ProviderAccountID).ConfigureAwait(False)
        For Each P In newPos
            Dim oldP = pos.FirstOrDefault(Function(x) x.InvestID = inv.ID AndAlso x.CoinCode = P.CoinCode AndAlso x.Network = P.Network)
            If oldP IsNot Nothing Then
                P.ID = oldP.ID
            End If
            Dim DT = Await DB.SaveInvestPositionAsync(P).ConfigureAwait(False)
            'If DT.Rows.Count > 0 Then
            '    P.ID = CInt(DT.Rows(0)("id"))
            'End If
        Next
    End Function
End Class
