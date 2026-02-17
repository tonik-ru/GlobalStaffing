Option Strict On
Imports System.Configuration
Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffingCrypto
Imports GlobalStaffingService
Imports GlobalStaffingCrypto.Core
Imports System.Threading

'<DailyStartTime("2 am")>
<WorkingPeriod(300)>
Public Class ReplenishmentHandler
    Inherits HandlerBase

    Shared Property ethcoin As New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .ContractAddress = "", .isBBNetwork = False, .Network = "ETH"}
    Shared Property bbethcoin As New CryptoCoin With {.CoinCode = "ETH", .Decimals = 18, .ContractAddress = "", .isBBNetwork = True, .Network = "BB"}

    Dim exchangeReplenishTime As DateTime = DateTime.MinValue

    Shared sendLock As New Threading.SemaphoreSlim(1, 1)

    'Private Shared _replenishments As Dictionary(Of String, EthReplenishment)
    'Private Shared _initDone As Boolean
    'Private Shared _initLock As SemaphoreSlim = New SemaphoreSlim(1, 1)

    Shared ReadOnly Property EthReplenishment(ThemeURL As String) As Replenishment
        Get
            Return GetReplenishmentForNetwork(ThemeURL, CryptoCoin.NetworkEth, eReplenishmentType.Regular)
        End Get
    End Property

    Private Shared Function BuildReplKey(network As String, replType As eReplenishmentType) As String
        Return $"{network}_{replType}"
    End Function

    'Public Shared Async Function InitReplenishments() As Task
    'If _initDone Then Return

    'Using Await _initLock.UseWaitAsync().ConfigureAwait(False)
    '    If _initDone Then Return

    '    _replenishments = New Dictionary(Of String, EthReplenishment)()

    '    Dim ethReplenishment = New EthReplenishment()
    '    ethReplenishment.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("EthReplenishmentAmount"))
    '    ethReplenishment.LowLimit = CDec(ConfigurationManager.AppSettings.Item("EthReplenishmentLowLimit"))
    '    ethReplenishment.FromAddress = ConfigurationManager.AppSettings.Item("EthReplenishmentFromAddress")
    '    ethReplenishment.PrivateKeyID = ConfigurationManager.AppSettings.Item("EthReplenishmentPrivateKeyID")
    '    ethReplenishment.PrivateKey = Await GlobalStaffing.Common.GetVaultStringAsync(ethReplenishment.PrivateKeyID).ConfigureAwait(False)
    '    _replenishments(BuildReplKey(CryptoCoin.NetworkEth, eReplenishmentType.Regular)) = ethReplenishment

    '    Dim intermediateEthReplenishment = New EthReplenishment()
    '    intermediateEthReplenishment.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("IntermediateReplenishmentAmount"))
    '    intermediateEthReplenishment.LowLimit = CDec(ConfigurationManager.AppSettings.Item("IntermediateReplenishmentLowLimit"))
    '    intermediateEthReplenishment.FromAddress = ConfigurationManager.AppSettings.Item("IntermediateReplenishmentFromAddress")
    '    intermediateEthReplenishment.PrivateKeyID = ConfigurationManager.AppSettings.Item("IntermediateReplenishmentPrivateKeyID")
    '    intermediateEthReplenishment.PrivateKey = Await GlobalStaffing.Common.GetVaultStringAsync(intermediateEthReplenishment.PrivateKeyID).ConfigureAwait(False)
    '    _replenishments(BuildReplKey(CryptoCoin.NetworkEth, eReplenishmentType.Intermediate)) = intermediateEthReplenishment

    '    Dim refundReplenishment = New EthReplenishment()
    '    refundReplenishment.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("RefundReplenishmentAmount"))
    '    refundReplenishment.LowLimit = CDec(ConfigurationManager.AppSettings.Item("RefundReplenishmentLowLimit"))
    '    refundReplenishment.FromAddress = ConfigurationManager.AppSettings.Item("RefundReplenishmentFromAddress")
    '    refundReplenishment.PrivateKeyID = ConfigurationManager.AppSettings.Item("RefundReplenishmentPrivateKeyID")
    '    refundReplenishment.PrivateKey = Await GlobalStaffing.Common.GetVaultStringAsync(refundReplenishment.PrivateKeyID).ConfigureAwait(False)
    '    _replenishments(BuildReplKey(CryptoCoin.NetworkEth, eReplenishmentType.Refund)) = refundReplenishment

    '    Try
    '        Dim trxReplenishment = New EthReplenishment()
    '        trxReplenishment.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("TrxReplenishmentAmount"))
    '        trxReplenishment.LowLimit = CDec(ConfigurationManager.AppSettings.Item("TrxReplenishmentLowLimit"))
    '        trxReplenishment.FromAddress = ConfigurationManager.AppSettings.Item("TrxReplenishmentFromAddress")
    '        trxReplenishment.PrivateKeyID = ConfigurationManager.AppSettings.Item("TrxReplenishmentPrivateKeyID")
    '        trxReplenishment.PrivateKey = Await GlobalStaffing.Common.GetVaultStringAsync(trxReplenishment.PrivateKeyID).ConfigureAwait(False)
    '        _replenishments(BuildReplKey(CryptoCoin.NetworkTron, eReplenishmentType.Regular)) = trxReplenishment

    '        _replenishments(BuildReplKey(CryptoCoin.NetworkTron, eReplenishmentType.Intermediate)) = trxReplenishment.Clone()
    '        _replenishments(BuildReplKey(CryptoCoin.NetworkTron, eReplenishmentType.Refund)) = trxReplenishment.Clone()
    '    Catch
    '    End Try
    '    _initDone = True
    'End Using
    'End Function

    Public Shared Function GetReplenishmentForNetwork(themeURL As String, network As String, replType As eReplenishmentType) As Replenishment
        Dim repl As Replenishment = Nothing
        If network = CryptoCoin.NetworkBB Then network = CryptoCoin.NetworkEth

        Dim Theme = SessionBasket.CurrentTheme(themeURL)
        Select Case replType
            Case eReplenishmentType.Regular
                If {CryptoCoin.NetworkEth, CryptoCoin.NetworkArbitrum}.Contains(network) AndAlso Theme.ethReplenishKey <> "" Then
                    repl = New Replenishment(Theme, network, replType)
                ElseIf network = CryptoCoin.NetworkTron AndAlso Theme.trxReplenishKey <> "" Then
                    repl = New Replenishment(Theme, network, replType)
                End If
            Case eReplenishmentType.Refund
                If Theme.ethRefundReplenishKey <> "" Then
                    repl = New Replenishment(Theme, network, replType)
                End If
            Case eReplenishmentType.Intermediate
                If Theme.ethInterReplenishKey <> "" Then
                    repl = New Replenishment(Theme, network, replType)
                End If
            Case eReplenishmentType.Reserve
                If Theme.ethReplenishKeyReserve <> "" Then
                    repl = New Replenishment(Theme, network, replType)
                End If

        End Select

        Return repl
    End Function

    Public Shared Function GetReplenishment(themeURL As String, coin As CryptoCoin, Optional replType As eReplenishmentType = eReplenishmentType.Regular) As Replenishment
        Return GetReplenishmentForNetwork(themeURL, coin.Network, replType)
    End Function

    Protected Overrides Async Function RunAsync() As Task
        SubTask.Enter("RunAsync")
        Try

            Dim Theme = SessionBasket.CurrentTheme(Me.Customer.themeURL)

            Dim cID As Integer = Theme.masterCustomerID
            If CustomerID = cID Then
                Dim pID = Theme.ethReplenishProfileId
                Await TryCheckRegularGasWallet(Me.Customer.themeURL, CryptoCoin.NetworkEth, pID).ConfigureAwait(False)
                If Theme.trxReplenishProfileId > 0 Then
                    Await TryCheckRegularGasWallet(Me.Customer.themeURL, CryptoCoin.NetworkTron, Theme.trxReplenishProfileId).ConfigureAwait(False)
                End If
                If CustomerID = cID Then ' повторяем условие, чтобы убрать из области видимости переменные
                    Dim p = Await ReservePoolMgr.LoadReservePoolByIdAsync(reserveID).ConfigureAwait(False)
                    Dim W = p.Wallets.FirstOrDefault(Function(x) x.DeFi AndAlso x.coinCode.ToLower = "eth" AndAlso x.network.ToLower = "eth")
                    If W IsNot Nothing Then
                        Dim gasCoin = CoinList.FindCoin(W.coinCode, W.network)
                        Await CheckGasWallet(W.address, Theme.ethReplenishProfileId, gasCoin).ConfigureAwait(False)
                    End If
                End If
                'replenish OKX intermediate wallets if OKX is using instead of Binance
                Dim sysExchange = Await PendingTransactionHandler.GetSystemExchangeID().ConfigureAwait(False)
                If sysExchange = ExchangeService.Exchange.OKX OrElse sysExchange = ExchangeService.Exchange.GateIo Then
                    Dim p = Await ReservePoolMgr.LoadReservePoolByIdAsync(ReservePoolMgr.GetOKXPoolID()).ConfigureAwait(False)
                    Dim ReplenishableNetworks = {"eth", "trx"}
                    ' take those wallets for selected
                    ' networks(because only that networks contains not-native coins which needs additional gas)
                    ' and since we are using same wallets for every coin of the network so to select
                    ' the wallet once just select native coin only
                    Dim wl = p.Wallets.Where(Function(x) ReplenishableNetworks.Contains(x.network.ToLower) AndAlso CoinList.FindCoin(x.coinCode, x.network)?.NativeCoinCode.ToLower = x.coinCode).ToList
                    For Each W In wl
                        Dim gasCoin = CoinList.FindCoin(W.coinCode, W.network)
                        pID = 0
                        Select Case W.network.ToLower
                            Case "eth"
                                pID = Theme.ethReplenishProfileId
                            Case "trx"
                                pID = Theme.trxReplenishProfileId
                        End Select
                        If pID > 0 Then
                            Await CheckGasWallet(W.address, pID, gasCoin).ConfigureAwait(False)
                        End If
                    Next
                End If
            End If


            For Each App In Apps.Where(Function(x) x.autoReplinish = True AndAlso x.Network = "ETH" AndAlso x.bankName <> "ETH" AndAlso x.exchangeID = ExchangeService.Exchange.None AndAlso x.cardExternalID = "" AndAlso x.secretKeyID <> "" AndAlso x.bbSecretKeyID = "")
                If Service1.isPaused(CustomerID) Then Return
                Dim ethamount As Decimal = 0
                Dim gasCoin As CryptoCoin = ethcoin
                Dim address As String = App.bankID
                If Not String.IsNullOrEmpty(App.bbWallet) Then
                    gasCoin = bbethcoin
                    address = App.bbWallet
                End If
                Dim replenishAmount As Decimal = GlobalStaffing.SessionBasket.ReplenishmentNeeded(gasCoin, 1, address)

                Dim multiplierCoinCode = "USDC"
                Dim gasMultiplier = GasMgr.GetGasMultiplier(multiplierCoinCode, gasCoin.Network)
                Dim feeRate = Await GasMgr.GetGasPriceForNetwork(gasCoin, eTransferSpeed.Immediate).ConfigureAwait(False)
                Dim coinNeededAmount = feeRate * gasMultiplier * 2 * 3 / CDec(Math.Pow(10, gasCoin.Decimals))

                Dim coinBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(address, gasCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, gasCoin.Decimals))

                If coinNeededAmount > coinBalance Then
                    Dim wait As Boolean = True 'wait in order to record fees
                    Await ReplenishGasIfNeeded(Me.Customer.themeURL, Nothing, 0, 0, 0, If(gasCoin.isbbEthBlockchain, HandlerBase.GetReplenishmentConfig(eReplenishmentType.Regular, C:=Nothing), HandlerBase.GetReplenishmentConfig(eReplenishmentType.Regular, Customer, App)), address, FiatCode, New Numerics.BigInteger(ethamount * CDec(Math.Pow(10, ethcoin.Decimals))), gasCoin, "", wait).ConfigureAwait(False)
                End If
            Next


            If isIntermediateReplenishmentAvailable(Me.Customer.themeURL) Then
                Dim pID As Integer = Theme.ethInterReplenishProfileId
                'check if intermidiate wallet needs to be refilled
                If CustomerID = cID Then

                    Dim intRepl = GetReplenishmentForNetwork(Me.Customer.themeURL, CryptoCoin.NetworkEth, eReplenishmentType.Intermediate)
                    Await CheckGasWallet(intRepl.FromAddress, pID, ethcoin).ConfigureAwait(False)
                End If

                Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(1, 1).ConfigureAwait(False)
                If pool.MasterCustomerId = CustomerID Then
                    pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(ReservePoolMgr.GetDeFiPoolId()).ConfigureAwait(False)
                    For Each W In pool.Wallets
                        Dim coin = CoinList.FindCoin(W.coinCode, W.network)
                        If coin.isEthBlockchain OrElse coin.isTronBlockchain Then
                            Dim gasCoin = CoinList.FindCoin(coin.NativeCoinCode, coin.Network)
                            Await CheckGasWallet(W.address, pID, gasCoin)
                        End If
                    Next
                End If

                'Dim reader = New AppSettingsReader()
                'cID = CInt(reader.GetValue("ExchangeReserveReplinishFromCustomer", GetType(Integer)))
                'If CustomerID = cID Then
                '    Dim pID As Integer = CInt(reader.GetValue("ExchangeReserveReplinishFromProfile", GetType(Integer)))
                '    Await CheckExchangeReserve(pID).ConfigureAwait(False)
                'End If
            End If

        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log("ReplenishmentHandler.RunAsync", ex)
            End If
        End Try
        SubTask.Exit()
    End Function

    Public Shared ReadOnly Property isIntermediateReplenishmentAvailable(themeURL As String) As Boolean
        Get
            Dim repl = GetReplenishmentForNetwork(themeURL, CryptoCoin.NetworkEth, eReplenishmentType.Intermediate)
            Return repl IsNot Nothing AndAlso repl.AmountFiat > 0 AndAlso repl.LowLimit > 0 AndAlso Not String.IsNullOrEmpty(repl.FromAddress) AndAlso Not String.IsNullOrEmpty(repl.PrivateKey)
        End Get
    End Property

    Public Shared Async Function ReplenishBBGasIfNeeded(ThemeURL As String, T As GlobalStaffing.Transaction, tiID As Integer, trID As Integer, iID As Integer, replenishmentConfig As ReplenishmentConfig, toAddress As String, FiatCode As String, reserve As Numerics.BigInteger, coinCode As String, originalToAddress As String, Optional WaitComplete As Boolean = False) As Task(Of String)
        If coinCode.ToLower.StartsWith("bb") = False Then Return Nothing
        ' hardcoded replenishment for bb eth
        Dim bbLowLimit = 0.0001D
        Dim replenishmentAmount = 0.0005D

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim replenishment = If(replenishmentConfig.Replenishment, GetReplenishmentForNetwork(ThemeURL, CryptoCoin.NetworkBB, replenishmentConfig.ReplenishmentType))
        Dim intReplenishment = GetReplenishmentForNetwork(ThemeURL, CryptoCoin.NetworkBB, eReplenishmentType.Intermediate)

        Dim ethBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(toAddress, bbethcoin).ConfigureAwait(False) - reserve) / CDec(Math.Pow(10, bbethcoin.Decimals))
        If ethBalance < bbLowLimit Then
            If originalToAddress.ToLower <> replenishment.FromAddress.ToLower AndAlso originalToAddress.ToLower <> intReplenishment.FromAddress.ToLower Then
                Dim replBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(replenishment.FromAddress, bbethcoin).ConfigureAwait(False)) / CDec(Math.Pow(10, bbethcoin.Decimals))
                If replBalance < 0.001 Then
                    'Await Logger.SendEmailNotificationAsync("Insufficient Gas", $"Need to replenish eth for replenishment source {replenishment.FromAddress}")
                    Throw New Exception($"Need to replenish BB gas for replenishment source {replenishment.FromAddress}")
                End If
            End If
            If T Is Nothing Then
                T = New GlobalStaffing.Transaction With {.id = 0, .Details = New List(Of GlobalStaffing.TransactionDetail)}
            End If

            Dim result As TransferEvent = Nothing
            Await sendLock.WaitAsync.ConfigureAwait(False)
            Try
                result = Await PendingTransactionHandler.SendAsync(CN, T, tiID, trID, iID, replenishment.FromAddress, replenishment.PrivateKey, Nothing, replenishment.PrivateKeyId, Nothing, toAddress, bbethcoin, replenishmentAmount * CDec(Math.Pow(10, bbethcoin.Decimals)), If(T Is Nothing, "fast", Nothing), Nothing, True).ConfigureAwait(False)
                If result Is Nothing OrElse result.LastError IsNot Nothing OrElse String.IsNullOrEmpty(result.TxID) Then
                    Throw New Exception("Got error on gas replenishment attempt", result?.LastError)
                End If
            Finally
                sendLock.Release()
            End Try

            Dim start = Now
            Do
                Dim receipt = Await PendingTransactionHandler.WaitReceipt(CN, result.TxID, T, tiID, trID, iID, replenishment.FromAddress, replenishment.PrivateKey, Nothing, toAddress, bbethcoin, replenishmentAmount * CDec(Math.Pow(10, bbethcoin.Decimals)), True, "").ConfigureAwait(False)
                If receipt = GlobalStaffing.eTransactionStatus.Complete Then
                    Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas)
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Complete, detail).ConfigureAwait(False)

                    ' This commented block of code will add fees for BB blockchain gas replenishment

                    'Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(result.TxID, ethcoin).ConfigureAwait(False)
                    'Dim gasUsedFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("eth", FiatCode, details.gasUsedEth).ConfigureAwait(False)
                    'If gasUsedFiat <> 0 Then
                    '    Await PendingTransactionHandler.InsertTransactionFeeAsync(detail.customerID, T.id, 0, -gasUsedFiat, -gasUsedFiat, GlobalStaffing.eTransactrionFeeType.Gas, result.TxID, 0, 0).ConfigureAwait(False)
                    'End If

                    Return result.TxID
                ElseIf receipt = GlobalStaffing.eTransactionStatus.Cancelled Then
                    Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas)
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Pending, detail).ConfigureAwait(False)

                    Return Nothing
                End If
            Loop While WaitComplete AndAlso start.AddMinutes(10) > Now

            Return Nothing
        Else
            If T IsNot Nothing AndAlso T.Details IsNot Nothing Then
                Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas)
                If detail IsNot Nothing AndAlso Not String.IsNullOrEmpty(detail.txID) Then
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Complete, detail).ConfigureAwait(False)
                End If
            End If
            Return "skip"
        End If
    End Function

    'Public Shared Async Function ReplenishGasIfNeeded(PrioritySources As List(Of ReplenishmentSource), ThemeURL As String, T As GlobalStaffing.Transaction, tiID As Integer, trID As Integer, iID As Integer, replenishmentConfig As ReplenishmentConfig, toAddress As String, FiatCode As String, reserve As Numerics.BigInteger, coin As CryptoCoin, originalToAddress As String, WaitComplete As Boolean, Apps As List(Of CustomerApp)) As Task(Of String)
    '    Dim config As ReplenishmentConfig = replenishmentConfig
    '    If Apps IsNot Nothing Then
    '        Dim toApp As CustomerApp = Apps.FirstOrDefault(Function(x) x.bankID.ToLower = toAddress.ToLower AndAlso x.Network.ToLower = coin.Network.ToLower AndAlso x.bankName.ToLower = coin.CoinCode.ToLower)
    '        If toApp IsNot Nothing AndAlso toApp.ReplenishAppID > 0 Then
    '            Dim A As CustomerApp = Apps.FirstOrDefault(Function(x) x.ID = toApp.ReplenishAppID)
    '            If A IsNot Nothing Then
    '                Dim amountFiat As Decimal = 0
    '                Dim lowLimit As Decimal = 0
    '                If replenishmentConfig.Replenishment IsNot Nothing Then
    '                    amountFiat = replenishmentConfig.Replenishment.AmountFiat
    '                    lowLimit = replenishmentConfig.Replenishment.LowLimit
    '                End If
    '                config = New ReplenishmentConfig With {
    '                    .AllowNativeCoinReplenishment = replenishmentConfig.AllowNativeCoinReplenishment,
    '                    .ReplenishmentType = replenishmentConfig.ReplenishmentType,
    '                    .Replenishment = New Replenishment(A, amountFiat, lowLimit)
    '                }
    '            End If
    '        End If
    '    End If
    '    Return Await ReplenishGasIfNeededInternal(ThemeURL, T, tiID, trID, iID, config, toAddress, FiatCode, reserve, coin, originalToAddress, WaitComplete).ConfigureAwait(False)
    'End Function

    Public Shared Async Function ReplenishGasIfNeeded(ThemeURL As String, T As GlobalStaffing.Transaction, tiID As Integer, trID As Integer, iID As Integer, replenishmentConfig As ReplenishmentConfig, toAddress As String, FiatCode As String, reserve As Numerics.BigInteger, coin As CryptoCoin, originalToAddress As String, Optional WaitComplete As Boolean = False) As Task(Of String)
        If coin.isbbEthBlockchain Then
            Return Await ReplenishBBGasIfNeeded(ThemeURL, T, tiID, trID, iID, replenishmentConfig, toAddress, FiatCode, reserve, coin.CoinCode, originalToAddress, WaitComplete).ConfigureAwait(False)
        End If

        'we replenish native (ETH, TRX) only for intermediate wallets
        If coin.IsNative AndAlso Not replenishmentConfig.AllowNativeCoinReplenishment Then Return Nothing

        If replenishmentConfig.PrioritySources Is Nothing Then replenishmentConfig.PrioritySources = New List(Of ReplenishmentSource)

        Dim replenishment = If(replenishmentConfig.Replenishment, GetReplenishment(ThemeURL, coin, replenishmentConfig.ReplenishmentType))
        If (replenishment Is Nothing OrElse String.IsNullOrEmpty(replenishment.PrivateKey)) AndAlso replenishmentConfig.PrioritySources.Count = 0 Then
            Throw New ApplicationException($"{replenishmentConfig.ReplenishmentType} is not available for {coin}")
            'Return Nothing
        End If
        If replenishment Is Nothing Then
            replenishment = New Replenishment(Nothing, coin.Network, replenishmentConfig.ReplenishmentType) With {.LowLimit = 10}
        End If

        If replenishmentConfig.AllowSystemReplenishmentSource Then
            replenishmentConfig.PrioritySources.Add(New ReplenishmentSource With {.Address = replenishment.FromAddress, .PrivateKeyID = replenishment.PrivateKeyId, .Network = replenishment.Network})
        End If

        If replenishmentConfig.PrioritySources.Where(Function(x) x.Network = coin.Network).Count = 0 Then
            Throw New Exception("No sources to replenish gas")
        End If

        'If Not coin.isEthBlockchain OrElse (coin.CoinCode.ToLower = "eth" AndAlso replenishment IsNot PendingTransactionHandler.IntermediateReplenishment) Then Return Nothing
        Dim replCoin = Await CryptoCoinService.Instance.GetNativeCoinAsync(coin)

        Dim fiatBalance As Decimal = 0
        If replenishment.LowLimit > 0 Then
            Dim coinBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(toAddress, replCoin).ConfigureAwait(False) - reserve) / CDec(Math.Pow(10, replCoin.Decimals))
            fiatBalance = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(replCoin.CoinCode, FiatCode, coinBalance).ConfigureAwait(False)
        End If
        Dim CN = Biz.DbConnectionFactory.CreateConnection()

        If T Is Nothing Then
            T = New GlobalStaffing.Transaction With {.id = 0, .Details = New List(Of GlobalStaffing.TransactionDetail), .transactionSpeed = GlobalStaffing.eTransferSpeed.Auto}
        End If

        Dim urgent = GlobalStaffing.GasMgr.NetworkFeeV2(coin, T.transactionSpeed)
        Dim lowLimit = GlobalStaffing.GasMgr.NetworkFeeV2(coin, GlobalStaffing.eTransferSpeed.Fast) 'If(T.transactionSpeed >= GlobalStaffing.eTransferSpeed.Urgent, GlobalStaffing.GasMgr.NetworkFeeV2(coin, GlobalStaffing.eTransferSpeed.Urgent), replenishment.LowLimit)
        If replenishmentConfig.ReplenishmentType <> eReplenishmentType.Intermediate Then
            lowLimit = urgent
        End If
        Dim amountFiat = lowLimit * 2 'If(T.transactionSpeed >= GlobalStaffing.eTransferSpeed.Urgent, lowLimit * 2, replenishment.AmountFiat)

        If originalToAddress.StartsWith("invest:") Then
            lowLimit *= 6
            amountFiat *= 3
        ElseIf T.exchangeProviderType = eExchangeProviderType.Defi AndAlso (T.fromCoinCode.ToLower <> T.toCoinCode.ToLower OrElse T.fromNetwork.ToLower <> T.Network.ToLower) Then
            lowLimit *= 3
            amountFiat *= 2
        ElseIf originalToAddress.StartsWith("DebitCard:") Then
            lowLimit *= 2
            amountFiat *= 2
        End If
        Dim sourceLowBalance As Boolean = False

        If lowLimit <= 0 OrElse fiatBalance < lowLimit Then
            Dim amount = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(replCoin.CoinCode, FiatCode, amountFiat).ConfigureAwait(False)
            'Dim intRepl = GetReplenishmentForNetwork(ThemeURL, coin.Network, eReplenishmentType.Intermediate)
            'If intRepl IsNot Nothing AndAlso Not String.IsNullOrEmpty(replenishment.FromAddress) AndAlso originalToAddress.ToLower <> replenishment.FromAddress.ToLower AndAlso Not String.IsNullOrEmpty(intRepl.FromAddress) AndAlso originalToAddress.ToLower <> intRepl.FromAddress.ToLower Then
            Dim baseFiatAmount = If(replCoin.isTronBlockchain(), 20, 200)
            Dim src As ReplenishmentSource
            Dim replBalance As Decimal
            For Each src In replenishmentConfig.PrioritySources.Where(Function(x) x.Network = replCoin.Network AndAlso x.Address.ToLower <> toAddress.ToLower)
                replBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(src.Address, replCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, replCoin.Decimals))
                fiatBalance = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(replCoin.CoinCode, FiatCode, replBalance).ConfigureAwait(False)
                If replBalance >= amount Then Exit For
                src = Nothing
            Next
            If src Is Nothing Then
                Throw New Exception("Failed to replenish gas.  No available sources.")
                'Throw New Exception($"Insufficient balance for every replenishment sources: {String.Join("", "", replenishmentConfig.PrioritySources.Where(Function(x) x.Network = replCoin.Network).Select(Function(x) x.Address))}")
            End If
            'If fiatBalance < If(replenishment.FromAddress.ToLower = intRepl.FromAddress.ToLower() AndAlso replCoin.isEthBlockchain(), baseFiatAmount * 2, baseFiatAmount) Then
            If src.Address.ToLower = replenishment.FromAddress?.ToLower AndAlso fiatBalance < baseFiatAmount Then
                sourceLowBalance = True
                '    'Await Logger.SendEmailNotificationAsync("Insufficient Gas", $"Need To replenish eth For replenishment source {replenishment.FromAddress}")
                '    If replBalance < amount Then
                '        Throw New Exception($"Insufficient balance For replenishment source {replenishment.FromAddress}")
                '    End If
            End If
            'End If
            'If String.IsNullOrEmpty(replenishment?.FromAddress) OrElse String.IsNullOrEmpty(replenishment?.PrivateKey) Then Return Nothing
            Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionLastErrorAsync(T, "Waiting For Gas Station").ConfigureAwait(False)
            T.errorDelaySeconds = 0
            Dim result As TransferEvent = Nothing
            Using Await sendLock.UseWaitAsync().ConfigureAwait(False)
                Logger.Info("ReplenishmentHandler.ReplenishGasIfNeeded.TrySend", $"replCoin={replCoin}, lowLimit = {lowLimit}, amountFiat = {amountFiat}, fiatBalance = {fiatBalance}, amount = {amount}, replBalance = {replBalance}, from = {src.Address}, to={toAddress}", True)
                result = Await PendingTransactionHandler.SendAsync(CN, T, tiID, trID, iID, src.Address, src.PrivateKey, Nothing, src.PrivateKeyID, Nothing, toAddress, replCoin, amount * CDec(Math.Pow(10, replCoin.Decimals)), If(T Is Nothing, "fast", Nothing), Nothing, True).ConfigureAwait(False)
                If result Is Nothing OrElse result.LastError IsNot Nothing OrElse String.IsNullOrEmpty(result.TxID) Then
                    Logger.Info("ReplenishmentHandler.ReplenishGasIfNeeded.SendFailed", $"replCoin={replCoin}, lowLimit = {lowLimit}, amountFiat = {amountFiat}, fiatBalance = {fiatBalance}, amount = {amount}, replBalance = {replBalance}, from = {src.Address}, to={toAddress}, reason = {result?.LastError.ToString()}", True)
                    Throw New Exception("Got Error on gas replenishment attempt", result?.LastError)
                End If
                Logger.Info("ReplenishmentHandler.ReplenishGasIfNeeded.Sent", $"replCoin={replCoin}, lowLimit = {lowLimit}, amountFiat = {amountFiat}, fiatBalance = {fiatBalance}, amount = {amount}, replBalance = {replBalance}, from = {src.Address}, to={toAddress}", True)
            End Using
            If sourceLowBalance Then
                Logger.Log("ReplenishmentHandler.ReplenishGasIfNeeded", $"Need to replenish gas for replenishment source {replenishment.FromAddress}")
            End If
            Dim start = Now
            Do
                Dim receipt = Await PendingTransactionHandler.WaitReceipt(CN, result.TxID, T, tiID, trID, iID, replenishment.FromAddress, replenishment.PrivateKey, Nothing, toAddress, replCoin, amount * CDec(Math.Pow(10, replCoin.Decimals)), True, "").ConfigureAwait(False)
                If receipt = GlobalStaffing.eTransactionStatus.Complete Then
                    'Dim details = Await GlobalStaffingCrypto.Crypto.GetTransactionDetailsAsync(result.TxID, replCoin).ConfigureAwait(False)
                    'Dim gasUsedFiat As Decimal = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(replCoin.CoinCode, FiatCode, details.gasUsedEth).ConfigureAwait(False)

                    Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas)
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Complete, detail).ConfigureAwait(False)

                    If detail IsNot Nothing AndAlso detail.GasFiat <> 0 AndAlso detail.fromWallet.ToLower = replenishment?.FromAddress?.ToLower Then
                        Try
                            Dim filed = -(detail.GasUsed * SessionBasket.GasReplenishSpendingUnitPrice(replCoin.CoinCode, replCoin.Network) + detail.GasFiat) - If(replenishmentConfig.ReplenishmentType <> eReplenishmentType.Reserve, amountFiat, 0)
                            Await PendingTransactionHandler.InsertTransactionFeeAsync(detail.customerID, T.id, 0, -detail.GasFiat - amountFiat, filed, GlobalStaffing.eTransactrionFeeType.Gas, result.TxID, 0, 0).ConfigureAwait(False)
                        Catch ex As Exception
                            Logger.Log("Replenish", ex)
                            Throw
                        End Try
                    End If

                    Return result.TxID
                ElseIf receipt = GlobalStaffing.eTransactionStatus.Cancelled Then
                    Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas)
                    Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Pending, detail).ConfigureAwait(False)

                    Return Nothing
                End If
            Loop While WaitComplete AndAlso start.AddMinutes(10) > Now

            Return Nothing
        Else
            If T IsNot Nothing AndAlso T.Details IsNot Nothing Then
                Dim detail = T.Details?.LastOrDefault(Function(x) x.transactionID = T.id AndAlso x.intermediateID = tiID AndAlso x.reserveID = trID AndAlso x.investID = iID AndAlso x.isGas AndAlso x.fromCoinCode.ToLower = T.fromCoinCode.ToLower)
                Await PendingTransactionHandler.SaveTransactionDetailStatus(CN, GlobalStaffing.eTransactionStatus.Complete, detail).ConfigureAwait(False)
            End If
            Return "skip"
        End If
    End Function

    Protected Async Function TryCheckRegularGasWallet(themeURL As String, network As String, sourceProfileId As Integer) As Task
        Try
            Dim repl = GetReplenishmentForNetwork(themeURL, network, eReplenishmentType.Regular)
            If repl Is Nothing Then Return

            Dim gasCoin = CryptoCoinService.Instance.GetNativeCoinForNetwork(network)
            If gasCoin Is Nothing Then Return

            Await CheckGasWallet(repl.FromAddress, sourceProfileId, gasCoin).ConfigureAwait(False)

            Dim replReserve = GetReplenishmentForNetwork(themeURL, network, eReplenishmentType.Reserve)
            If replReserve Is Nothing Then Return
            Await CheckGasWallet(replReserve.FromAddress, sourceProfileId, gasCoin).ConfigureAwait(False)

        Catch ex As Exception
            If Not isDisposed Then
                Logger.Log($"ReplenishmentHandler.TryCheckGasWallet Network {network}", ex)
            End If
        End Try
    End Function

    Private Async Function CheckGasWallet(TargetAddress As String, SourceProfileID As Integer, gasCoin As CryptoCoin) As Task(Of Boolean)
        SubTask.Enter("CheckGasWallet")
        Try
            If exchangeReplenishTime > DateTime.MinValue AndAlso exchangeReplenishTime.AddMinutes(20) > Now Then
                Return False
            End If

            ' GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast") - gas price for next block
            ' 75000 - gas limit for usdc transaction
            ' 2 - double in the replenishment code
            ' 10 - require funds for 10 transactions
            ' 1.0E+18 - convert from wei to ETH amount
            Dim multiplierCoinCode = If(gasCoin.isTronBlockchain(), "USDT", "USDC")
            Dim gasMultiplier = GasMgr.GetGasMultiplier(multiplierCoinCode, gasCoin.Network)
            Dim feeRate = Await GasMgr.GetGasPriceForNetwork(gasCoin, eTransferSpeed.Fast).ConfigureAwait(False)
            Dim coinNeededAmount = feeRate * gasMultiplier * 2 * 10 / CDec(Math.Pow(10, gasCoin.Decimals))
            'Dim ethNeededAmount = CDec(GlobalStaffingCrypto.Crypto.RecommendedGasPrice("fast") * 75000 * 2 * 10) / CDec(1.0E+18)

            Dim coinBalance = CDec(Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(TargetAddress, gasCoin).ConfigureAwait(False)) / CDec(Math.Pow(10, gasCoin.Decimals))


            If coinBalance < coinNeededAmount / 2 Then
                Dim DT As DataTable
                Dim params As New List(Of SqlParameter)
                params.Add(New SqlParameter("@customerID", CustomerID))
                params.Add(New SqlParameter("@type", -1))
                params.Add(New SqlParameter("@fromDt", Now.AddHours(-3)))
                params.Add(New SqlParameter("@toWallet", TargetAddress))
                DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", params.ToArray).ConfigureAwait(False)

                If DT.Select("confirmStatus in (1, 4, 5, 6, 7, 8)").Count > 0 Then
                    'another replenish transaction already in progress
                    Return True
                End If

                Dim fiatAmount = Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync(gasCoin.CoinCode, FiatCode, coinNeededAmount).ConfigureAwait(False)

                ' replenish for 1000 or more with stepping by 100 or 500+ if critical level reached
                Dim fiatAmountToCharge = Math.Max(1000, Math.Ceiling(fiatAmount / 100) * 100) '1000
                If gasCoin.isTronBlockchain() Then
                    fiatAmountToCharge = Math.Max(100, Math.Ceiling(fiatAmount / 10) * 10)
                End If

                Dim avail = GlobalStaffing.SessionBasket.AvailableFunds(CustomerID, CheckingWallet.address, "USDC").availableCoin
                If avail < fiatAmountToCharge Then
                    Dim minCoinBalance = coinNeededAmount / 10 * 3 'at least for 2 transactions
                    If coinBalance < minCoinBalance Then 'critical level reached
                        If avail > 500 Then
                            fiatAmountToCharge = Math.Floor(avail - 10)  'emergency funding with whatever available
                        Else
                            Throw New Exception("Not enough funds in " & Customer.Name & " to replenish Gas Wallet")
                        End If
                    Else
                        'wait until enough money to fund for 10 transactions or critical level reached
                        Return True
                    End If
                End If

                coinBalance = Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(gasCoin.CoinCode, FiatCode, fiatAmountToCharge)

                Dim dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
                Dim Profile = dsProfiles.Tables(0).Select("id = " & SourceProfileID).Select(Function(x) New GlobalStaffing.DestinationProfile(x)).First


                Dim client = New ExchangeService.TokensExchangeServiceClient
                Dim res = Await client.GetEstimatedFinishDateAsync(fiatAmountToCharge, ExchangeService.ExchangeUrgency.Level1).ConfigureAwait(False)

                'Dim coin = Coins.FindCoin(CheckingWallet.CoinCode, CheckingWallet.network)
                'Dim fromAccount As New GlobalStaffing.Account With {.Type = CheckingWallet.typeID, .AppID = CheckingWallet.appID}
                'Dim estimatedFee = GlobalStaffing.SessionBasket.GetTransferFee(Customer, fromAccount, Nothing, Profile.ID, "", coin, coinBalance, gasCoin, gasCoin, fiatAmountToCharge, False, GlobalStaffing.eTransferSpeed.Auto, eTransferDirection.Sending, False, False, eExchangeProviderType.SystemExchange, 0, 0, 0).FirstOrDefault(Function(x) x.Choosen)

                'Dim span As New TimeSpan(res.Ticks)
                'span = span.Subtract(New TimeSpan(Now.Ticks))



                'Dim reserveAmount As GlobalStaffing.DataItem = GlobalStaffing.ReservePoolMgr.CalculateReserveAmount(fiatAmountToCharge,
                '                                                                         "USD",
                '                                                                         estimatedFee,
                '                                                                         Profile.Type,
                '                                                                         GlobalStaffing.eTransactionType.Vendor,
                '                                                                         Profile.toAddress,
                '                                                                         CheckingWallet.CoinCode,
                '                                                                         "ETH",
                '                                                                         Profile.Anonymous,
                '                                                                         Profile.withdrawExchangeID)

                'If reserveAmount.Value > 0 Then
                '    Dim ress As List(Of GlobalStaffing.ReserveAmount) = Await GlobalStaffing.ReservePoolMgr.GetReserve(CustomerID, reserveID, reserveAmount.ID, reserveAmount.Value, reserveAmount.Value3, True, 0).ConfigureAwait(False)

                '    If ress Is Nothing Then
                '        Throw New Exception("Not enough reserve to replenish gas wallet.")
                '    End If
                'End If


                params.Clear()
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", 0))
                params.Add(New SqlParameter("@customerID", CustomerID))
                params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor)) 'vendor
                params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                params.Add(New SqlParameter("@fromWallet", CheckingWallet.address))
                params.Add(New SqlParameter("@toWallet", TargetAddress))
                params.Add(New SqlParameter("@fromCoinCode", CheckingWallet.CoinCode))
                params.Add(New SqlParameter("@toCoinCode", gasCoin.CoinCode))

                params.Add(New SqlParameter("@fromAmountFiat", fiatAmountToCharge))
                'params.Add(New SqlParameter("@toAmount", Math.Round(ethBalance, 8)))
                'params.Add(New SqlParameter("@toAmountFixed", 1))
                params.Add(New SqlParameter("@fromNetwork", CheckingWallet.network))
                params.Add(New SqlParameter("@network", gasCoin.Network))


                params.Add(New SqlParameter("@fromAmount", Await GlobalStaffing.CoinRates.ConvertAmountAsync("USD", CheckingWallet.CoinCode, fiatAmountToCharge).ConfigureAwait(False))) 'TODO: coin conversion
                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                params.Add(New SqlParameter("@confirmDate", Now))
                params.Add(New SqlParameter("@createBy", DBNull.Value))
                params.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Immediate))

                'params.Add(New SqlParameter("@timeToComplete", span.Ticks))
                'params.Add(New SqlParameter("@estimateFee", estimatedFee.SendingFee))
                params.Add(New SqlParameter("@notes", "gas replenish: " & TargetAddress))
                If CheckingWallet.bbAddress <> "" Then
                    params.Add(New SqlParameter("@fromWalletBB", CheckingWallet.bbAddress))
                End If
                Dim bbW = SessionBasket.AppBB(Profile.toAddress, gasCoin.CoinCode)
                If bbW IsNot Nothing Then
                    params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
                End If
                DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(params).ConfigureAwait(False)
                Dim transactionID As Integer = CInt(DT.Rows(0).Item("id"))

                'Dim reserves As List(Of GlobalStaffing.ReserveAmount) = GlobalStaffing.ReservePoolMgr.ReserveLock(CustomerID, reserveID)
                'If reserves IsNot Nothing Then
                '    Await GlobalStaffing.ReservePoolMgr.SaveReserveLock(CustomerID, transactionID, reserves).ConfigureAwait(False)
                '    GlobalStaffing.ReservePoolMgr.ReserveLock(CustomerID, 0) = Nothing
                'End If


                Dim PrivateInvoice = New GlobalStaffing.Invoice With {.items = New List(Of GlobalStaffing.InvoiceItem)}

                PrivateInvoice.addressID = Profile.addressID
                PrivateInvoice.exchangeFee = 0 'reqParams("hExchangeFee")
                PrivateInvoice.networkFee = 0 'reqParams("hNetworkFee")
                Dim newItem As New GlobalStaffing.InvoiceItem
                newItem.item = Profile.Name
                newItem.price = fiatAmountToCharge
                newItem.qty = 1
                newItem.description = ""
                PrivateInvoice.items.Add(newItem)

                Await PrivateInvoice.SaveAsync(CN, CustomerID, 1, transactionID).ConfigureAwait(False)

                Await Task.Delay(2000).ConfigureAwait(False)
                exchangeReplenishTime = Now
            End If

            Return True
        Finally
            SubTask.Exit()
        End Try

    End Function

    Private Async Function CheckExchangeReserve(SourceProfileID As Integer) As Task(Of Boolean)
        SubTask.Enter("CheckExchangeReserve")
        Try

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)

            Dim DT As DataTable
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", CustomerID))
            params.Add(New SqlParameter("@type", -1))
            params.Add(New SqlParameter("@fromDt", Now.AddDays(-1)))
            params.Add(New SqlParameter("@profileID", SourceProfileID))
            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetTransactions", params.ToArray).ConfigureAwait(False)

            If DT.Select("confirmStatus in (1,4,5,6,7,8)").Count > 0 Then
                'another replenish transaction already in progress
                Return True
            ElseIf DT.Select("confirmStatus = 2 and createDate > '" & Now.AddMinutes(-30) & "'").Count > 0 Then
                'another replenishment finished but binance might not reflect the new balance yet
                Return True
            End If

            Dim fromCoin As CryptoCoin = Coins.FindCoin(CheckingWallet.CoinCode, CheckingWallet.network)


            params.Clear()
            params.Add(New SqlParameter("@customerID", CustomerID))
            DT = Await GlobalStaffing.DB.ExecuteDTAsync(CN, "spGetReserveExchanges", params.ToArray).ConfigureAwait(False)

            Dim subjects As New Dictionary(Of String, ExchangeService.BalanceInfo)
            Dim dsProfiles As DataSet = Nothing
            Dim Profile As GlobalStaffing.DestinationProfile = Nothing

            Dim fiatAmount As Decimal = 1500

            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim accounts As ExchangeService.BalanceAccountInfo() = client.ListBinanceBalances(True).Accounts
            For Each A As ExchangeService.BalanceAccountInfo In accounts
                Dim affected As Boolean = False
                For Each B In A.Balances
                    Select Case B.Asset
                        Case "USDC" ', "USDT", "ETH", "BTC"
                            If subjects.ContainsKey(A.ApiKey) = False AndAlso B.BalanceUSD < fiatAmount Then
                                subjects.Add(A.ApiKey, B)
                                affected = True
                            End If
                    End Select
                Next
                If Not affected Then
                    subjects.Add(A.ApiKey, Nothing)
                End If
            Next

            For Each R As DataRow In DT.Rows
                If subjects.ContainsKey(CStr(R("apiKey"))) = False Then
                    Dim res As ExchangeService.GetBalancesResult

                    Try
                        Dim secretKey As String = GlobalStaffing.Common.GetVaultStringAsync(CStr(R("secretKeyID"))).GetAwaiter().GetResult()

                        res = client.GetBalances(New ExchangeService.GetBalancesRequest _
                                        With {.Exchange = ExchangeService.Exchange.Binance,
                                                .ExchangeApi = New ExchangeService.ExchangeApi With {.ApiKey = CStr(R("apiKey")), .ApiSecret = secretKey, .Email = "replenishHandler"},
                                                .Proxy = New ExchangeService.ProxyAccount With {.RawData = R("proxy").ToString},
                                                .ResolveDepositAddress = True
                                        })

                        Dim affected As Boolean = False
                        For Each B In res.Balances
                            Select Case B.Asset
                                Case "USDC" ', "USDT", "ETH", "BTC"
                                    If subjects.ContainsKey(CStr(R("apiKey"))) = False AndAlso B.BalanceUSD < fiatAmount Then
                                        If String.IsNullOrEmpty(B.DepositAddress) Then
                                            Throw New Exception($"Failed to get Exchange Deposit Address for API key: {R("apiKey")}")
                                        End If
                                        subjects.Add(CStr(R("apiKey")), B)
                                        affected = True
                                    End If
                            End Select
                        Next
                        If Not affected Then
                            subjects.Add(CStr(R("apiKey")), Nothing)
                        End If
                    Catch ex As Exception
                        Logger.Log("ReplenishmentHandler.CheckExchangeReserve", $"Failed to get balance - {R("apiKey")} - " & ex.ToString)
                    End Try
                End If
            Next

            Dim availableBalance = GlobalStaffing.SessionBasket.AvailableFunds(CustomerID, CheckingWallet.address, CheckingWallet.CoinCode).availableFiat

            For Each pair In subjects
                If pair.Value Is Nothing Then
                    Continue For
                End If

                If dsProfiles Is Nothing Then
                    dsProfiles = Await GlobalStaffing.SessionBasket.ProfilesForCustomerAsync(CustomerID).ConfigureAwait(False)
                    Profile = dsProfiles.Tables(0).Select("id = " & SourceProfileID).Select(Function(x) New GlobalStaffing.DestinationProfile(x)).FirstOrDefault
                End If

                availableBalance -= fiatAmount

                If availableBalance < 1 Then
                    Logger.Log("ReplenishmentHandler.CheckExchangeReserve", "Failed to to replenish. Not enough funds to send. Exchange - " & pair.Value.Account & ". wallet: " & pair.Value.DepositAddress)
                    Exit For
                End If

                params.Clear()
                params = New List(Of SqlParameter)
                params.Add(New SqlParameter("@id", 0))
                params.Add(New SqlParameter("@customerID", CustomerID))
                params.Add(New SqlParameter("@type", GlobalStaffing.eTransactionType.Vendor)) 'vendor
                params.Add(New SqlParameter("@destinationProfileID", Profile.ID))
                params.Add(New SqlParameter("@fromWallet", CheckingWallet.address))
                params.Add(New SqlParameter("@toWallet", pair.Value.DepositAddress))
                params.Add(New SqlParameter("@fromCoinCode", CheckingWallet.CoinCode))
                params.Add(New SqlParameter("@toCoinCode", pair.Value.Asset))

                params.Add(New SqlParameter("@fromAmount", fiatAmount))
                params.Add(New SqlParameter("@fromAmountFiat", fiatAmount))
                'params.Add(New SqlParameter("@toAmount", Math.Round(ethBalance, 8)))
                'params.Add(New SqlParameter("@toAmountFixed", 1))


                params.Add(New SqlParameter("@confirmStatus", eTransactionStatus.Pending))
                params.Add(New SqlParameter("@confirmDate", Now))
                params.Add(New SqlParameter("@createBy", DBNull.Value))
                params.Add(New SqlParameter("@transactionSpeeed", GlobalStaffing.eTransferSpeed.Auto))
                params.Add(New SqlParameter("@notes", "exchange replenish: " & pair.Key))
                If CheckingWallet.bbAddress <> "" Then
                    params.Add(New SqlParameter("@fromWalletBB", CheckingWallet.bbAddress))
                End If
                Dim bbW = SessionBasket.AppBB(Profile.toAddress, pair.Value.Asset)
                If bbW IsNot Nothing Then
                    params.Add(New SqlParameter("@toWalletBB", bbW.BBaddress))
                End If
                params.Add(New SqlParameter("@fromNetwork", CheckingWallet.network))
                params.Add(New SqlParameter("@network", "ETH"))

                DT = Await Biz.Services.ServiceFactory.GetTransactionsService().SaveTransactionDTAsync(params).ConfigureAwait(False)
                Dim transactionID As Integer = CInt(DT.Rows(0).Item("id"))


                Dim PrivateInvoice = New GlobalStaffing.Invoice With {.items = New List(Of GlobalStaffing.InvoiceItem)}

                PrivateInvoice.addressID = Profile.addressID
                PrivateInvoice.exchangeFee = 0 'reqParams("hExchangeFee")
                PrivateInvoice.networkFee = 0 'reqParams("hNetworkFee")
                Dim newItem As New GlobalStaffing.InvoiceItem
                newItem.item = Profile.Name
                newItem.price = fiatAmount
                newItem.qty = 1
                newItem.description = ""
                PrivateInvoice.items.Add(newItem)

                Await PrivateInvoice.SaveAsync(CN, CustomerID, 1, transactionID).ConfigureAwait(False)
            Next

            Return True
        Finally
            SubTask.Exit()
        End Try

    End Function

    Public Shared Function IsReplenishmentAvailable(themeURL As String, coin As CryptoCoin) As Boolean
        Dim repl = GetReplenishmentForNetwork(themeURL, coin.Network, eReplenishmentType.Regular)
        Return repl IsNot Nothing

        'Dim ets = Biz.Services.ServiceFactory.GetEtherTokenService()
        'Dim t = Await ets.ResolveEtherTokenAsync(coin.CoinCode, coin.Network).ConfigureAwait(False)
        'Return t.IsGasRequired
    End Function

    Public Shared Function IsReplenishmentAvailable(themeURL As String, network As String, replType As eReplenishmentType) As Task(Of Boolean)
        Dim repl = GetReplenishmentForNetwork(themeURL, network, eReplenishmentType.Regular)
        Return Task.FromResult(repl IsNot Nothing)
    End Function

End Class

Public Class Replenishment
    Public Property AmountFiat As Decimal
    Public Property LowLimit As Decimal
    Public Property FromAddress As String
    Public Property PrivateKeyId As String
    Public Property PrivateKey As String
    Public Property CustomerId As Integer
    'Public Property ProfileId As Integer

    Public Property Type As eReplenishmentType
    Public Property Network As String
    Public Property ThemeId As Integer

    Public Sub New(T As Replenishment)
        Type = T.Type
        Network = T.Network
        CustomerId = T.CustomerId
        ThemeId = T.ThemeId
        AmountFiat = T.AmountFiat
        LowLimit = T.LowLimit
        FromAddress = T.FromAddress
        PrivateKeyId = T.PrivateKeyId
        PrivateKey = T.PrivateKey
        'ProfileId = T.ProfileId
    End Sub

    Public Sub New(A As CustomerApp, amountFiat As Decimal, lowLimit As Decimal)
        Type = eReplenishmentType.Customer
        Network = A.Network
        CustomerId = A.customerID
        ThemeId = 0
        Select Case Network.ToLower
            Case CryptoCoin.NetworkEth.ToLower
                Me.AmountFiat = If(amountFiat > 0, amountFiat, CDec(ConfigurationManager.AppSettings.Item("EthReplenishmentAmount")))
                Me.LowLimit = If(lowLimit > 0, lowLimit, CDec(ConfigurationManager.AppSettings.Item("EthReplenishmentLowLimit")))
            Case CryptoCoin.NetworkTron.ToLower
                Me.AmountFiat = If(amountFiat > 0, amountFiat, CDec(ConfigurationManager.AppSettings.Item("TrxReplenishmentAmount")))
                Me.LowLimit = If(lowLimit > 0, lowLimit, CDec(ConfigurationManager.AppSettings.Item("TrxReplenishmentLowLimit")))
            Case CryptoCoin.NetworkArbitrum.ToLower
                Me.AmountFiat = If(amountFiat > 0, amountFiat, CDec(ConfigurationManager.AppSettings.Item("ArbReplenishmentAmount")))
                Me.LowLimit = If(lowLimit > 0, lowLimit, CDec(ConfigurationManager.AppSettings.Item("ArbReplenishmentLowLimit")))
        End Select
        FromAddress = A.bankID
        PrivateKeyId = A.secretKeyID
        PrivateKey = A.SecretKey
    End Sub

    Public Sub New(Theme As GlobalStaffing.Theme, Network As String, Type As eReplenishmentType)
        Me.Type = Type
        Me.Network = Network
        Me.CustomerId = If(Theme IsNot Nothing, Theme.masterCustomerID, 33)
        Me.ThemeId = If(Theme IsNot Nothing, Theme.ID, 0)

        If Network = CryptoCoin.NetworkEth OrElse Network = CryptoCoin.NetworkArbitrum Then
            Select Case Type
                Case eReplenishmentType.Regular

                    If Network = CryptoCoin.NetworkEth Then
                        Me.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("EthReplenishmentAmount"))
                        Me.LowLimit = CDec(ConfigurationManager.AppSettings.Item("EthReplenishmentLowLimit"))
                    ElseIf Network = CryptoCoin.NetworkArbitrum Then
                        Me.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("ArbReplenishmentAmount"))
                        Me.LowLimit = CDec(ConfigurationManager.AppSettings.Item("ArbReplenishmentLowLimit"))
                    End If

                    Me.FromAddress = Theme?.ethReplenishAddress
                    Me.PrivateKeyId = Theme?.ethReplenishKeyID
                    Me.PrivateKey = Theme?.ethReplenishKey

                    'Me.ProfileId = Theme.ethReplenishProfileId
                Case eReplenishmentType.Intermediate
                    Me.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("IntermediateReplenishmentAmount"))
                    Me.LowLimit = CDec(ConfigurationManager.AppSettings.Item("IntermediateReplenishmentLowLimit"))
                    Me.FromAddress = Theme?.ethInterReplenishAddress
                    Me.PrivateKeyId = Theme?.ethInterReplenishKeyID
                    Me.PrivateKey = Theme?.ethInterReplenishKey
                    'Me.ProfileId = Theme.ethInterReplenishProfileId
                Case eReplenishmentType.Refund
                    Me.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("RefundReplenishmentAmount"))
                    Me.LowLimit = CDec(ConfigurationManager.AppSettings.Item("RefundReplenishmentLowLimit"))
                    Me.FromAddress = Theme?.ethRefundReplenishAddress
                    Me.PrivateKeyId = Theme?.ethRefundReplenishKeyID
                    Me.PrivateKey = Theme?.ethRefundReplenishKey
                Case eReplenishmentType.Reserve
                    Me.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("EthReplenishmentAmount"))
                    Me.LowLimit = CDec(ConfigurationManager.AppSettings.Item("EthReplenishmentLowLimit"))
                    Me.FromAddress = Theme?.ethReplenishAddressReserve
                    Me.PrivateKeyId = Theme?.ethReplenishKeyIDReserve
                    Me.PrivateKey = Theme?.ethReplenishKeyReserve
            End Select
        ElseIf Network = CryptoCoin.NetworkTron Then
            Me.AmountFiat = CDec(ConfigurationManager.AppSettings.Item("TrxReplenishmentAmount"))
            Me.LowLimit = CDec(ConfigurationManager.AppSettings.Item("TrxReplenishmentLowLimit"))
            Me.FromAddress = Theme?.trxReplenishAddress
            Me.PrivateKeyId = Theme?.trxReplenishKeyID
            Me.PrivateKey = Theme?.trxReplenishKey
            'Me.ProfileId = Theme.trxReplenishProfileId
        End If

    End Sub

End Class

Public Class ReplenishmentSource
    Public Property Address As String
    Public Property PrivateKeyID As String
    Public ReadOnly Property PrivateKey As String
        Get
            Return GlobalStaffing.Common.GetVaultStringAsync(PrivateKeyID).GetAwaiter().GetResult()
        End Get
    End Property
    Public Property Network As String
End Class

Public Class ReplenishmentConfig
    Public Property ReplenishmentType As eReplenishmentType
    Public Property AllowNativeCoinReplenishment As Boolean
    Public Property Replenishment As Replenishment
    Public Property AllowSystemReplenishmentSource As Boolean
    Public Property PrioritySources As List(Of ReplenishmentSource)
End Class
