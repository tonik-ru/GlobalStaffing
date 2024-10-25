Option Strict On

Imports System.CodeDom
Imports System.Data.SqlClient
Imports System.Web.Compilation
Imports GlobalStaffing
Imports GlobalStaffing.Biz.Services
Imports GlobalStaffing.Biz.Services.Accounting
Imports GlobalStaffing.DbAccess
Imports GlobalStaffing.Nft
Imports GlobalStaffingCrypto
Imports GlobalStaffingService.Dto
Imports Org.BouncyCastle.Asn1
Imports Org.BouncyCastle.Ocsp
Imports PoolWithdrawal.Model

<WorkingPeriod(60, 360)>
Public Class NftIncomeHandler
    Inherits CommonHandlerBase

    Private nftService As Biz.Services.Nft.NftTokenService = ServiceFactory.GetNftTokenService()
    Protected accountingService As AccountingService
    Private _msgService As MessagesService
    Private _cache As NamedCache

    Public Sub New()
        accountingService = New AccountingService()
        _msgService = ServiceFactory.GetMessagesService()
        _cache = ServiceFactory.GetJsonCache()
    End Sub

    Protected Overrides Async Function RunAsync() As Task
        Await GetPoolDeposits().ConfigureAwait(False)

        Await ProcessNftIncomes(eNftIncomeStatus.Pending, AddressOf ProcessPendingIncome).ConfigureAwait(False)
        Await ProcessNftIncomes(eNftIncomeStatus.Distribution, AddressOf ProcessDistribution).ConfigureAwait(False)
        Await ProcessNftIncomes(eNftIncomeStatus.AwaitingConfirmation, AddressOf ProcessDistributionConfirmation).ConfigureAwait(False)
    End Function

    Private Async Function ProcessNftIncomes(status As eNftIncomeStatus, processor As Func(Of NftIncome, Task)) As Task
        Dim tasks = Await nftService.FindNftIncomeByStatus(status).ConfigureAwait(False)

        For Each t In tasks
            Try
                Await processor(t).ConfigureAwait(False)
            Catch ex As Exception
                Logger.Log("NftIncomeHandler.ProcessIncome", ex)
            End Try
        Next
    End Function

    Private Async Function ProcessPendingIncome(t As NftIncome) As Task
        Logger.Info("NftIncomeHandler", $"Processing NftIncome Id: {t.Id}")

        Dim nft = Await nftService.GetNftTokenById(t.TokenId).ConfigureAwait(False)

        Dim distribution = Await GlobalStaffingCrypto.Crypto.GetNftDistribution(nft.TokenId.Value).ConfigureAwait(False)

        Dim strDistr = String.Join($"{Environment.NewLine}{vbTab}", distribution.Balances.Select(Function(x) $"{x.Address} : {x.Balance}"))
        Logger.Info($"NftIncomeHandler", $"NftIncome Id: {t.Id}{Environment.NewLine}{vbTab}{strDistr}")

        Dim lstDistr = New List(Of NftIncomeDistribution)()

        Dim amountCoinLeft = t.AmountCoin
        Dim amountFiatLeft = t.AmountFiat

        'DONT TAKE ANYTHING BEHIND THE SCENE
        'Dim ownerAmountCoin = 0D
        'Dim ownerAmountFiat = 0D
        'If t.ServiceFeePercent > 0 Then
        '    ownerAmountCoin = t.AmountCoin * CDec(t.ServiceFeePercent) / 100D
        '    ownerAmountFiat = t.AmountFiat * CDec(t.ServiceFeePercent) / 100D

        '    Dim m = SessionBasket.NFTMapping(Nothing, Nothing, t.TokenId).FirstOrDefault()

        '    lstDistr.Add(New NftIncomeDistribution With
        '    {
        '        .NftIncomeId = t.Id,
        '        .Address = t.ServiceAddress,
        '        .Shares = 0,
        '        .AmountCoin = ownerAmountCoin,
        '        .AmountFiat = ownerAmountFiat,
        '        .Status = eNftIncomeDistributionStatus.Pending,
        '        .CustomerId = t.ServiceCustomerId.Value,
        '        .CustomerAppID = m.serviceAppID
        '    })
        '    amountCoinLeft -= ownerAmountCoin
        '    amountFiatLeft -= ownerAmountFiat
        'End If

        Dim sharesLeft = 100
        Dim amountCoinToDistribute = amountCoinLeft
        Dim amountFiatToDistribute = amountFiatLeft
        For Each b In distribution.Balances
            If sharesLeft < b.Balance Then
                Throw New ApplicationException($"Incorrect Nft token distribution. NftIncome Id: {t.Id}")
            End If

            Dim shares = CInt(Math.Min(sharesLeft, b.Balance))
            Dim amountCoin = If(sharesLeft <= shares, amountCoinLeft, amountCoinToDistribute * shares / 100D)
            Dim amountFiat = If(sharesLeft <= shares, amountFiatLeft, amountFiatToDistribute * shares / 100D)
            amountCoinLeft -= amountCoin
            amountFiatLeft -= amountFiat
            sharesLeft -= shares

            Dim customerId = 0
            Dim customerAppId = 0
            Dim m = SessionBasket.NFTMapping(Nothing, b.Address, 0).FirstOrDefault()
            If m IsNot Nothing Then
                Dim h = m.holders.FirstOrDefault(Function(x) String.Compare(x.customerAddress, b.Address, True) = 0)
                customerId = If(h Is Nothing, 0, h.customerCustomerID)
                customerAppId = h.customerAppID
            End If

            lstDistr.Add(New NftIncomeDistribution With
            {
                .NftIncomeId = t.Id,
                .Address = b.Address,
                .Shares = CInt(b.Balance),
                .AmountCoin = amountCoin,
                .AmountFiat = amountFiat,
                .Status = eNftIncomeDistributionStatus.Pending,
                .CustomerId = customerId,
                .CustomerAppID = customerAppId
            })
        Next

        Await ServiceFactory.GetNftTokenService().InsertIncomeDistributionsBatch(t.Id, CInt(distribution.BlockNumber), eNftIncomeStatus.Distribution, lstDistr)
    End Function

    Private Async Function ProcessDistribution(t As NftIncome) As Task
        Dim ts = ServiceFactory.GetEtherTokenService()

        'EtherTokenId already contains id of BB coin.
        'Dim etherToken = Await ts.GetById(t.EtherTokenId)


        For Each d In t.Distributions
            If d.Status <> eNftIncomeDistributionStatus.Pending Then Continue For

            'Dim m = SessionBasket.NFTMapping(Nothing, d.Address, 0).FirstOrDefault()

            'Dim bbCoinTo = CoinList.FindCoin(etherToken.CoinCode, etherToken.Network)
            'Dim txId = $"Nft_BB_{d.Id}"

            'Dim pl = ParametersList.Create("txID", txId) _
            '    .Add("opCode", eBBOpCode.Mint)

            'Dim books = Await DB.ExecuteListAsync(Of BBCoinBook)(CN, "spGetBBCoinBook", pl.ToArray).ConfigureAwait(False)
            'Dim bbBookId = books.FirstOrDefault()?.Id

            'If books.Count = 0 Then
            '    Logger.Info("NftIncomeHandler", $"Minting tokens to {d.Address}, Amount: {d.AmountCoin} {etherToken.CoinCode}")
            '    Dim taskID = Await GlobalStaffingCrypto.Crypto.MintCoin(bbCoinTo, d.Address, d.AmountCoin, txId).ConfigureAwait(False)
            '    pl = ParametersList.Create("id", -1) _
            '    .Add("opCode", eBBOpCode.Mint) _
            '    .Add("coinCode", bbCoinTo.CoinCode) _
            '    .Add("address", d.Address) _
            '    .Add("amount", d.AmountCoin) _
            '    .Add("taskID", taskID) _
            '    .Add("txID", txId) _
            '    .Add("confirmStatus", eTransactionStatus.Processing) _
            '    .Add("parentTransactionID", t.TransactionId) _
            '    .Add("customerID", d.CustomerId)

            '    bbBookId = Await DB.ExecuteScalarAsync(Of Integer)(CN, "spSaveBBCoinBook", pl.ToArray).ConfigureAwait(False)

            '    Dim h = m.holders.FirstOrDefault(Function(x) String.Compare(x.customerAddress, d.Address, True) = 0)
            '    Await accountingService.AccountingMintCoin(bbBookId.Value, d.AmountFiat, etherToken.CoinCode, d.AmountCoin, CreateWallet(h.customerAppID, d.Address), d.CustomerId)
            'End If
            '
            'pl = ParametersList.Create("id", d.Id) _
            '    .Add("status", eNftIncomeDistributionStatus.TransactionCreated) _
            '    .Add("BbBookId", bbBookId.Value)
            'Await DB.ExecuteDTAsync(CN, "spSaveNftIncomeDistribution", pl.ToArray).ConfigureAwait(False)

            Dim pl = ParametersList.Create("nftIncomeDistributionId", d.Id)
            Await DB.ExecuteNonQueryAsync(CN, "spCreateTransactionForNftIncomeDistribution", pl.ToArray()).ConfigureAwait(False)
        Next

        Dim pl2 = ParametersList.Create("id", t.Id) _
            .Add("status", eNftIncomeStatus.AwaitingConfirmation)
        Await DB.ExecuteNonQueryAsync(CN, "spSaveNftIncome", pl2.ToArray()).ConfigureAwait(False)

        Logger.Info("NftIncomeHandler", $"All mint tasks created for NftIncome Id: {t.Id}")
    End Function

    Private Async Function ProcessDistributionConfirmation(t As NftIncome) As Task
        Dim m = SessionBasket.NFTMapping(Nothing, Nothing, t.TokenId).FirstOrDefault()

        For Each d In t.Distributions
            If d.Status <> eNftIncomeDistributionStatus.TransactionCreated Then Continue For

            'Dim transferTx = Await FindTransactionById(d.TransactionId.Value, -1)
            If d.TxConfirmStatus = eTransactionStatus.Complete Then
                Logger.Info("NftIncomeHandler", $"Transfer task confirmed. NftIncome Id: {t.Id}, DistributionId: {d.Id}, TransactionId: {d.TransactionId}")
                Dim pl = ParametersList.Create("id", d.Id) _
                .Add("status", eNftIncomeDistributionStatus.Complete)
                Await DB.ExecuteDTAsync(CN, "spSaveNftIncomeDistribution", pl.ToArray).ConfigureAwait(False)
            ElseIf d.TxConfirmStatus = eTransactionStatus.Cancelled Then
                'TODO: add some code here. maybe we should repeat transaction
            End If
        Next

        If t.Distributions.All(Function(x) x.Status = eNftIncomeDistributionStatus.Complete) Then
            Dim pl2 = ParametersList.Create("id", t.Id) _
                .Add("status", eNftIncomeStatus.Complete)
            Await DB.ExecuteNonQueryAsync(CN, "spSaveNftIncome", pl2.ToArray()).ConfigureAwait(False)

            Logger.Info("NftIncomeHandler", $"NftIncome Id:{t.Id} processed. All distributions confirmed")
        End If
    End Function

    Private Async Function ProcessDistributionConfirmation_old_with_bbbook(t As NftIncome) As Task
        For Each d In t.Distributions
            If d.Status <> eNftIncomeDistributionStatus.TransactionCreated Then Continue For

            Dim pl = ParametersList.Create("id", d.BbBookId)
            Dim r = Await DB.ExecuteListAsync(Of BBCoinBook)(CN, "spGetBBCoinBook", pl.ToArray()).ConfigureAwait(False)
            Dim bbBook = r.FirstOrDefault()

            If bbBook.ConfirmStatus = eTransactionStatus.Complete Then
                d.Status = eNftIncomeDistributionStatus.Complete

                Logger.Info("NftIncomeHandler", $"Mint task confirmed. NftIncome Id: {t.Id}, DistributionId: {d.Id}, BookId: {d.BbBookId}")

                pl = ParametersList.Create("id", d.Id) _
                    .Add("status", eNftIncomeDistributionStatus.Complete)
                Await DB.ExecuteDTAsync(CN, "spSaveNftIncomeDistribution", pl.ToArray).ConfigureAwait(False)
            End If
        Next

        If t.Distributions.All(Function(x) x.Status = eNftIncomeDistributionStatus.Complete) Then
            Dim pl2 = ParametersList.Create("id", t.Id) _
                .Add("status", eNftIncomeStatus.Complete)
            Await DB.ExecuteNonQueryAsync(CN, "spSaveNftIncome", pl2.ToArray()).ConfigureAwait(False)

            Logger.Info("NftIncomeHandler", $"NftIncome Id:{t.Id} processed. All distributions confirmed")
        End If
    End Function

    Private Async Function FindTransactionById(id As Integer, customerId As Integer) As Task(Of Transaction)
        Dim ds = Await DB.ExecuteDSAsyncV2(CN, "spGetTransactions", ParametersList.Create("id", id).Add("customerID", customerId).Add("type", -1).ToArray()).ConfigureAwait(False)
        Dim tx = ds.Tables(0).Select().Select(Function(x) New Transaction(CN, x)).FirstOrDefault()
        Return tx
    End Function

    Private Function CreateWallet(appId As Integer, bbAddress As String) As CustomerAccount
        Return New CustomerAccount With
            {
                .appID = appId,
                .App = New CustomerApp With
                {
                    .bbWallet = bbAddress
                }
            }
    End Function

    Private Async Function GetPoolDeposits() As Task
        Dim runID = Logger.newID()
        Dim st = ExecutionTimeLogger.Start()
        Await ExecutionTimeLogger.Stop($"NftIncomeHandler.GetPoolDeposits.{runID} started", st).ConfigureAwait(False)
        Dim DS = SessionBasket.LoadNFTs(0, 0, 0, False, False, False, GetNFTAssetInput.eSearchType.Any, "", Nothing, GetNFTAssetInput.eLogicalOperator.None, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, GetNFTAssetInput.eLock.None, AccountNFTAsset.eTaskState.None, 0)

        Dim nfts = DS.Tables("nft").Select("").Select(Function(x) New AccountNFT(x, "USD", False)).ToList

        Dim DT = Await DB.ExecuteDTAsync(CN, "spGetLatestPoolDeposits", Nothing)

        'recordd new deposits
        For Each N In nfts '.Where(Function(x) {171, 176, 179, 180, 184, 186, 187}.Contains(x.id) = False).ToArray()
            Try
                Dim row = DT.Select($"nftid={N.id}").FirstOrDefault
                Dim startDt As DateTime = #1/1/2024#
                Dim dt2 = GlobalStaffing.Common.ConvertDate(row?("notConfirmDate")) ' the latest unconfirmed date within week
                If row IsNot Nothing Then
                    Dim dt1 = GlobalStaffing.Common.ConvertDate(row("confirmDate"))
                    If dt1 > dt2 Then
                        If N.harvestList.Count > 1 Then
                            startDt = dt1.AddHours(-6) 'in case one pool is later then another
                        Else
                            startDt = dt1.AddSeconds(30)
                        End If
                    ElseIf dt2 > startDt Then
                        startDt = dt2.AddHours(-1)
                    End If
                End If

                Dim poolData As List(Of PoolWithdrawalData) = Nothing
                Try
                    poolData = (Await PoolWithdrawal.PoolWithdrawalService.GetPoolWithdrawalAsync(N.harvestList, Logger, startDt).ConfigureAwait(False)).Pools
                Finally
                    ExecutionTimeLogger.Stop($"NftIncomeHandler.GetPoolWithdrawalAsync.{runID}{If(poolData Is Nothing, "(interrupted/failed)", "")} {N.name} id={N.id}", st).ConfigureAwait(False).GetAwaiter().GetResult()
                End Try
                For Each P In poolData
                    For Each W In P.WithdrawalItems
                        Select Case W.Coin.ToUpper
                            Case "KDA" : W.TxId &= ":0"
                            Case "ZIL", "ETC" : W.TxId = "0x" & W.TxId
                        End Select

                        Dim pList As New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@nftID", N.id))
                        pList.Add(New SqlParameter("@poolTypeID", P.PoolType))
                        pList.Add(New SqlParameter("@createDate", W.Date))
                        pList.Add(New SqlParameter("@coinCode", W.Coin))
                        pList.Add(New SqlParameter("@coinAmount", W.Amount))
                        pList.Add(New SqlParameter("@toAddress", W.ToAddress))
                        pList.Add(New SqlParameter("@txID", W.TxId))
                        If Not String.IsNullOrEmpty(W.FromAddress) Then
                            pList.Add(New SqlParameter("@fromAddress", W.FromAddress))
                            pList.Add(New SqlParameter("@confirmations", W.Confirmations))
                        End If

                        Await DB.ExecuteNonQueryAsync(CN, "spSavePoolDeposit", pList.ToArray()).ConfigureAwait(False)
                    Next
                Next

                ' update uncorfirmed transactions
                If dt2 <> DateTime.MinValue Then ' it will contain data if unconfirmed transactions in the last 7 days
                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@nftID", N.id))
                    pList.Add(New SqlParameter("@uncorfirmed", 1))
                    pList.Add(New SqlParameter("@fromDate", Date.Today.AddDays(-7))) ' we will receive the latest unconfirmed trxs values within a week, but we will also be able to process them sequentially if we use the t2 variable.

                    Dim dtUncorfirmed = Await DB.ExecuteDTAsync(CN, "spGetPoolDeposit", pList.ToArray()).ConfigureAwait(False)

                    Dim uncorfirmedTrs = dtUncorfirmed.Select().Select(Function(x)
                                                                           Return New PoolWithdrawal.Model.PoolWithdrawalItem With {
                                                                           .TxId = GlobalStaffing.Common.ConvertString(x("txID")),
                                                                           .Coin = GlobalStaffing.Common.ConvertString(x("coinCode"))
                                                                           }
                                                                       End Function).ToList()

                    Await PoolWithdrawal.PoolWithdrawalService.FillWithBlockchain(uncorfirmedTrs, Logger).ConfigureAwait(False)

                    For Each item In uncorfirmedTrs.Where(Function(x) x.Confirmations <> 0)
                        pList.Clear()
                        pList.Add(New SqlParameter("@nftID", N.id))
                        pList.Add(New SqlParameter("@txID", item.TxId))
                        If Not String.IsNullOrEmpty(item.FromAddress) Then
                            pList.Add(New SqlParameter("@fromAddress", item.FromAddress))
                        End If
                        pList.Add(New SqlParameter("@confirmations", item.Confirmations))

                        Await DB.ExecuteNonQueryAsync(CN, "spSavePoolDeposit", pList.ToArray()).ConfigureAwait(False)
                    Next
                End If

                Await Task.Delay(500).ConfigureAwait(False)
            Catch ex As Exception
                Logger.Log("NftIncomeHandler", $"Error saving pool deposit: {N.id} -  {ex.ToString }")
            End Try
            InLoopTime = Now
        Next

        'check if pool didn't delay deposit
        For Each R As DataRow In DT.Rows
            Dim lastDeposit = GlobalStaffing.Common.ConvertDate(R("confirmDate"))
            Dim avgDelay = GlobalStaffing.Common.ConvertInteger(R("avgDeposit"))
            Dim nftID = GlobalStaffing.Common.ConvertInteger(R("nftID"))
            Dim lastDepositProcessed = GlobalStaffing.Common.ConvertDate(R("lastDepositProcessed"))
            Dim notificationChatID = R("notificationChatID").ToString

            If lastDeposit < Today.AddDays(-5) OrElse avgDelay < 240 OrElse notificationChatID = "" Then
                Continue For
            End If

            Dim msg = ""

            If lastDeposit.AddMinutes(avgDelay * 1.4) < Now Then
                msg = $"Pool deposit is delayed or missing - Last successful deposit: {lastDeposit}.  Package: {nftID}"
            ElseIf lastDeposit.AddMinutes(60) < Now AndAlso lastDepositProcessed < #1/1/2024# Then
                msg = $"Pool deposit detected but not processed.  Package: {nftID}"
            End If

            If msg <> "" Then
                Dim lastNotification = GetLastNotification(nftID)

                Dim notificationsCount = 0
                Dim lastNotificationDate = DateTime.MinValue
                If lastNotification IsNot Nothing Then
                    notificationsCount = lastNotification.Count
                    lastNotificationDate = lastNotification.LastDt
                End If

                Dim ts = TimeSpan.FromHours(24)
                Dim nextMinDate = lastNotificationDate.Add(ts)

                If DateTime.Now <= nextMinDate Then Continue For

                If lastNotification Is Nothing Then
                    lastNotification = New DurationNotification With
                    {
                        .TransactionId = nftID
                    }
                End If

                AddNotification(lastNotification)

                _msgService.EnqueueMessage(notificationChatID, msg)
            End If

        Next
        Await ExecutionTimeLogger.Stop($"NftIncomeHandler.GetPoolDeposits.{runID} finished", st).ConfigureAwait(False)
    End Function

    Private Sub AddNotification(dn As DurationNotification)
        Dim key = $"nih_{dn.TransactionId}"
        dn.Count += 1
        dn.LastDt = DateTime.Now
        _cache.Insert(key, dn, New CreatePolicy(TimeSpan.FromHours(72), True), True, False)
    End Sub

    Private Function GetLastNotification(id As Integer) As DurationNotification
        Dim key = $"nih_{id}"
        Return DirectCast(_cache.Get(key), DurationNotification)
    End Function
End Class
