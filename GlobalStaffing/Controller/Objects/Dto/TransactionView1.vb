Public Class TransactionView1
    Public Property ID As Integer
    Public Property scheduleID As Integer
    Public Property profileID As Integer
    Public Property fromAddress As String
    Public Property toAddress As String
    Public Property fromCoinCode As String
    Public Property toCoinCode As String
    Public Property fromAmount As Decimal
    Public Property fromAmountFiat As Decimal
    Public Property fromAmountCoinPrice As Decimal
    Public Property toAmount As Decimal
    Public Property toAmountFiat As Decimal
    Public Property txID As String
    Public Property confirmStatus As eTransactionStatus
    Public Property confirmDate As Date
    Public Property type As eTransactionType
    Public Property createDate As Date
    Public Property createByName As String
    Public Property notes As String
    Public Property externalPrivateInvoiceID As Integer
    Public Property externalPrivateInvoiceDetails As Boolean
    Public Property name As String
    Public Property description As String
    Public Property invoice As String
    Public Property po As String
    Public Property transactionSpeed As eTransferSpeed
    Public Property allowedSlippage As Decimal
    Public Property allowedFiatLoss As Decimal
    Public Property allowedRetries As Integer
    Public Property maxAmountOverride As Boolean
    Public Property profileType As Integer
    Public Property exchangeProviderType As eExchangeProviderType
    Public Property exchangeTicketID As Integer
    Public Property WithdrawInvoiceID As String
    Public Property exchangePauseReason As Integer
    Public Property estimateFee As Decimal
    Public Property network As String
    Public Property reserveCount As Integer
    Public Property cancelBy As Integer
    Public Property Details As List(Of TransactionDetail)
    Public Property fromWalletBB As String
    Public Property toWalletBB As String
    Public Property txIDBB As String
    Public Property confirmStatusBB As eTransactionStatus
    Public Property lastError As String
    Public Property lastErrorSeverity As Integer
    Public Property detailError As String
    Public Property withdrawBankName As String
    Public Property exchangeData As String
    Public Property timeToComplete As Long
    Public Property withdrawExchangeID As Integer
    Public Property agreement As String
    Public Property subTotal As Decimal
    Public Property runningBalance As Decimal
    Public Property toGroupID As Integer
    Public Property fromGroupID As Integer

    Public Property feeStatus As eTransactionStatus
    Public Property gasStatus As eTransactionStatus

    Public Property Account As Account.AccountView1

    Public Property processState As Integer
    Public Property processStateText As String
    Public Property etaText As String
    Public Property allowCancel As Boolean
    Public Property allowExpedite As Boolean
    Public Property allowChangeSource As Boolean
    Public Property inputNeeded As Boolean
    Public Property inputResetNeeded As Boolean
    Public Property outgoing As Boolean
    Public Property debit As Boolean
    Public Property blockchainURL As String
    Public Property sourceBlockchainURL As String
    Public Property destinationBlockchainURL As String

    Public Sub New()
    End Sub

    Public Shared InfoErrors As String() = {"waiting", "in-progress", "cancelled by", "Requesting more gas"}
    Public Shared WarnErrors As String() = {"not enough", "Preparing reserves", "Gas Price is", "Transfer amount exceeds", "may take up"}


    Public Sub New(ActiveCustomer As Customer, R As DataRow, reqAcc As Account)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        scheduleID = GlobalStaffing.Common.ConvertInteger(R("scheduleID"))
        profileID = GlobalStaffing.Common.ConvertInteger(R("destinationProfileID"))
        fromAddress = GlobalStaffing.Common.ConvertString(R("fromWallet"))
        toAddress = GlobalStaffing.Common.ConvertString(R("toWallet"))
        fromCoinCode = GlobalStaffing.Common.ConvertString(R("fromCoinCode")).Replace("BB", "")
        toCoinCode = GlobalStaffing.Common.ConvertString(R("toCoinCode")).Replace("BB", "")
        fromAmount = GlobalStaffing.Common.ConvertDecimal(R("fromAmount"))
        fromAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("fromAmountFiat"))
        toAmount = GlobalStaffing.Common.ConvertDecimal(R("toAmount"))
        toAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("toAmountFiat"))
        txID = GlobalStaffing.Common.ConvertString(R("txID"))
        confirmStatus = GlobalStaffing.Common.ConvertInteger(R("confirmStatus"))
        confirmDate = GlobalStaffing.Common.ConvertDate(R("confirmDate"))
        type = GlobalStaffing.Common.ConvertInteger(R("type"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        createByName = Common.ConvertString(R("createByName"))
        If createByName = "" Then
            createByName = "System"
        End If
        notes = GlobalStaffing.Common.ConvertString(R("notes"))
        'If confirmStatus = eTransactionStatus.Complete Then
        externalPrivateInvoiceID = GlobalStaffing.Common.ConvertInteger(R("externalPrivateInvoiceID"))
        externalPrivateInvoiceDetails = GlobalStaffing.Common.ConvertBoolean(R("groupNameExists"))
        'End If
        If R.Table.Columns.Contains("name") Then
            name = GlobalStaffing.Common.ConvertString(R("name"))
        End If
        description = R("description").ToString
        invoice = GlobalStaffing.Common.ConvertString(R("invoice"))
        po = GlobalStaffing.Common.ConvertString(R("po"))
        transactionSpeed = GlobalStaffing.Common.ConvertInteger(R("transactionSpeeed"))
        allowedSlippage = GlobalStaffing.Common.ConvertDecimal(R("allowedSlippage"))
        allowedFiatLoss = GlobalStaffing.Common.ConvertDecimal(R("allowedFiatLoss"))
        allowedRetries =GlobalStaffing.Common.ConvertInteger(R("allowedRetries"))
        maxAmountOverride = GlobalStaffing.Common.ConvertBoolean(R("maxAmountOverride"))
        If R.Table.Columns.Contains("profileType") Then
            profileType = GlobalStaffing.Common.ConvertInteger(R("profileType"))
        End If
        exchangeProviderType = GlobalStaffing.Common.ConvertInteger(R("exchangeProviderType"))
        exchangeTicketID = GlobalStaffing.Common.ConvertInteger(R("exchangeTicketID"))
        WithdrawInvoiceID = GlobalStaffing.Common.ConvertString(R("withdrawInvoiceID"))
        exchangePauseReason = GlobalStaffing.Common.ConvertInteger(R("exchangePauseReason"))
        estimateFee = Common.ConvertDecimal(R("estimateFee"))
        network = Common.ConvertString(R("network"))
        If R.Table.Columns.Contains("reserveCount") Then
            reserveCount = Common.ConvertInteger(R("reserveCount"))
        End If
        cancelBy = Common.ConvertInteger(R("cancelBy"))
        If Common.ConvertDate(R("lastErrorDate")) > Common.ConvertDate(R("confirmDate")) AndAlso confirmStatus <> eTransactionStatus.Complete AndAlso confirmStatus <> eTransactionStatus.Cancelled Then
            lastError = Left(R("lastError").ToString, 200)

            If InfoErrors.FirstOrDefault(Function(x) InStr(lastError, x, CompareMethod.Text) > 0) IsNot Nothing Then
                lastErrorSeverity = 1
            ElseIf WarnErrors.FirstOrDefault(Function(x) InStr(lastError, x, CompareMethod.Text) > 0) IsNot Nothing Then
                lastErrorSeverity = 2
            Else
                lastErrorSeverity = 3
            End If
        End If
        detailError = Left(R("detailError").ToString, 200)
        withdrawBankName = R("withdrawBankName").ToString
        exchangeData = R("exchangeData").ToString
        Select Case confirmStatus
            Case eTransactionStatus.Complete
                If confirmDate > createDate Then
                    timeToComplete = confirmDate.Subtract(createDate).Ticks
                Else
                    timeToComplete = 0
                End If
            Case eTransactionStatus.Cancelled
                timeToComplete = 0
            Case Else
                timeToComplete = Val(R("timeToComplete").ToString)
        End Select
        withdrawExchangeID = Common.ConvertInteger(R("withdrawExchangeID"))
        agreement = R("agreement").ToString
        subTotal = Common.ConvertDecimal(R("subtotal"))
        runningBalance = Common.ConvertDecimal(R("runningBalance"))
        toGroupID = Common.ConvertInteger(R("toGroupID"))
        fromGroupID = Common.ConvertInteger(R("fromGroupID"))


        Details = R.GetChildRows("Details").Select(Function(x) New TransactionDetail(R("customerID"), Me.transactionSpeed, x)).OrderBy(Function(x) x.id).ToList

        fromWalletBB = Common.ConvertString(R("fromWalletBB"))
        toWalletBB = Common.ConvertString(R("toWalletBB"))
        txIDBB = Common.ConvertString(R("txIDBB"))
        confirmStatusBB = GlobalStaffing.Common.ConvertInteger(R("confirmStatusBB"))

        feeStatus = Common.ConvertInteger(R("feeStatus"))
        gasStatus = Common.ConvertInteger(R("gasStatus"))

        Dim W As Account
        If R("type") = 8 Then 'refund
            W = ActiveCustomer.EntryWallet
        Else
            W = ActiveCustomer.Accounts.FindAccount(fromAddress, fromCoinCode)
            If W Is Nothing Then
                W = ActiveCustomer.Accounts.FindAccount(toAddress, toCoinCode)
            ElseIf R("type") <> 1 Then
                outgoing = True
            End If
        End If
        If W IsNot Nothing Then
            Account = New Account.AccountView1(W)
        End If

        If reqAcc IsNot Nothing Then
            If fromGroupID = reqAcc.GroupID Then
                debit = True
            Else
                debit = False
            End If
        Else
            debit = True
        End If

        Dim State As GlobalStaffingCrypto.ExchangeTaskState = Val(R("exchangeState").ToString)
        Dim finished As Boolean = False

        allowCancel = True
        Select Case confirmStatus
            Case eTransactionStatus.Complete, eTransactionStatus.Cancelled
                finished = True
                allowCancel = False
            Case eTransactionStatus.SentToDestination, eTransactionStatus.bbBurn, eTransactionStatus.Processing
                allowCancel = False
            Case eTransactionStatus.Step6, eTransactionStatus.Step7
                If R("toCoinCode").ToString.ToUpper <> "USDC" Then 'only USDC refunds accepted, or not started DeFi
                    If exchangeProviderType = eExchangeProviderType.Defi AndAlso lastError <> "" Then
                        allowCancel = True
                    Else
                        allowCancel = False
                    End If
                End If
            Case Else
                allowCancel = cancelBy = 0 AndAlso SessionBasket.publicTransactionTypeIDs.Contains(type) AndAlso reserveCount = 0 And type <> eTransactionType.VendorAutoPay
        End Select

        allowExpedite = transactionSpeed <> eTransferSpeed.Immediate AndAlso cancelBy = 0
        Select Case confirmStatus
            Case eTransactionStatus.Complete, eTransactionStatus.Cancelled
                allowExpedite = False
            Case eTransactionStatus.SentToDestination, eTransactionStatus.bbBurn, eTransactionStatus.AdminConfirmation
                allowExpedite = False
        End Select

        If confirmStatus <> eTransactionStatus.Cancelled Then 'not cancelled
            inputNeeded = R("profileType") = 4 AndAlso Val(R("exchangePauseReason").ToString) <> 0 AndAlso R("withdrawInvoiceID").ToString = ""
            inputResetNeeded = R("profileType") = 4 AndAlso Val(R("exchangePauseReason").ToString) <> 0 AndAlso R("withdrawInvoiceID").ToString <> "" AndAlso R("lastError").ToString <> ""
        End If

        allowChangeSource = Common.ConvertDate(R("createDate")) > Now OrElse (confirmStatus = eTransactionStatus.Pending AndAlso lastError <> "")

        If Common.ConvertDate(R("createDate")) > Now Then
            processState = 0
            processStateText = "Scheduled"
        ElseIf Common.ConvertInteger(R("cancelBy")) > 0 AndAlso Not finished Then
            processState = 0
            processStateText = "Cancelling"
        ElseIf confirmStatus = eTransactionStatus.Cancelled Then
            processState = 100
            processStateText = "Cancelled"
        ElseIf confirmStatus = eTransactionStatus.Complete Then
            processState = 100
            processStateText = "Complete"
        ElseIf confirmStatus = eTransactionStatus.AdminConfirmation Then
            processState = 0
            processStateText = "Waiting Admin Confirmation"
        ElseIf confirmStatus = eTransactionStatus.Pending AndAlso R("gasStatus") <> eTransactionStatus.Complete Then
            processState = 0
            processStateText = "Waiting for Gas Station"
        ElseIf confirmStatus = eTransactionStatus.Pending AndAlso R("feeStatus") <> eTransactionStatus.Complete AndAlso R("feeStatus") <> eTransactionStatus.Unknown Then
            processState = 0
            processStateText = "Refilling Escrow Account"
        ElseIf confirmStatus = eTransactionStatus.Processing Then
            processState = 50
            processStateText = "Transferring"
        Else 'processing
            Select Case State
                Case GlobalStaffingCrypto.ExchangeTaskState.New
                    processState = 2
                    If Common.ConvertInteger(R("confirmStatusBB")) = 4 Then
                        processStateText = "Transfer Started"
                    Else
                        processStateText = "Preparing"
                    End If
                Case ExchangeTaskState.NewV2, ExchangeTaskState.NewDirect
                    processState = 5
                    processStateText = "Transfer Started"
                Case GlobalStaffingCrypto.ExchangeTaskState.PreparingIntermediate
                    processState = 10
                    processStateText = "Preparing Wallet"
                Case GlobalStaffingCrypto.ExchangeTaskState.PreparingDone
                    processState = 15
                    processStateText = "Preparing Transfer"
                Case GlobalStaffingCrypto.ExchangeTaskState.ReadyForWalletTransfer
                    processState = 20
                    processStateText = "Transferring to Wallet"
                Case GlobalStaffingCrypto.ExchangeTaskState.PrepareReserve
                    processState = 25
                    processStateText = "Preparing Reserve"
                Case GlobalStaffingCrypto.ExchangeTaskState.TransferingBB
                    processState = 26
                    processStateText = "Internal Transfer"
                Case GlobalStaffingCrypto.ExchangeTaskState.TransferingReserve
                    processState = 27
                    processStateText = "Transferring Reserve"
                Case GlobalStaffingCrypto.ExchangeTaskState.BurnBB
                    processState = 30
                    processStateText = "Transferring to Exchange"
                Case GlobalStaffingCrypto.ExchangeTaskState.ExchangeTaskCreate, GlobalStaffingCrypto.ExchangeTaskState.GotExchangeTask
                    processState = 35
                    processStateText = "Internal Ledger sync"
                Case GlobalStaffingCrypto.ExchangeTaskState.MoneySentFromWallet
                    processState = 30
                    processStateText = "Confirming Transfer"
                Case GlobalStaffingCrypto.ExchangeTaskState.MoneySentFromWalletNetConfirmed
                    processState = 40
                    processStateText = "Transferring to Exchange"
                Case GlobalStaffingCrypto.ExchangeTaskState.MoneyArrivedToExchange
                    processState = 50
                    processStateText = "Exchanging"
                Case GlobalStaffingCrypto.ExchangeTaskState.ExchangeDone, GlobalStaffingCrypto.ExchangeTaskState.ReadyForWithdrawal
                    processState = 60
                    processStateText = "Withdrawing from Exchange"
                Case GlobalStaffingCrypto.ExchangeTaskState.WitdrawnFromExchange, GlobalStaffingCrypto.ExchangeTaskState.AwaitingConsolidation, GlobalStaffingCrypto.ExchangeTaskState.AwaitingMoneyAtBankWithdrawalExchange
                    processState = 70
                    processStateText = "Withdrawing from Exchange"
                Case GlobalStaffingCrypto.ExchangeTaskState.MoneyArrivedToBankWithdrawalExchange
                    processState = 80
                    processStateText = "Waiting to Withdraw to Bank"
                Case GlobalStaffingCrypto.ExchangeTaskState.ExchangeDoneOnBankWithdrawalExchange, GlobalStaffingCrypto.ExchangeTaskState.WithdrawalToBankCreated
                    processState = 90
                    processStateText = "Withdrawing to Bank"
                Case ExchangeTaskState.AwaitingBankConfirmation, ExchangeTaskState.AwaitingDefiConfirmation, ExchangeTaskState.AwaitingFees
                    processState = 92
                    processStateText = "Confirming Transfer"
                Case GlobalStaffingCrypto.ExchangeTaskState.Complete
                    processState = 95
                    processStateText = "Completing Transfer"
                Case GlobalStaffingCrypto.ExchangeTaskState.FinalSendingFromImmediate
                    processState = 95
                    processStateText = "Completing Transfer"
                Case GlobalStaffingCrypto.ExchangeTaskState.Cancelled
                    processState = 0
                    processStateText = "Cancelled"
                Case Else
                    processState = 0
                    processStateText = "unknown"
            End Select
        End If

        If fromCoinCode <> ActiveCustomer.coinCode AndAlso fromCoinCode <> ActiveCustomer.fiatCode AndAlso fromAmount > 0 Then
            fromAmountCoinPrice = Math.Round(fromAmountFiat / fromAmount, 2)
        End If

        If fromCoinCode.ToUpper.StartsWith("BB") AndAlso toCoinCode.ToUpper.StartsWith("BB") Then
            sourceBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.Internal, 0, "BB", fromCoinCode, "", fromAddress, fromAddress)
            destinationBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.Internal, 0, "BB", toCoinCode, "", toAddress, toAddress)
            blockchainURL = $"https://explorer.chimpion.io/tx/{txIDBB}/token-transfers"
        ElseIf fromWalletBB <> "" AndAlso toWalletBB <> "" Then
            sourceBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.Internal, 0, network, fromCoinCode, "bb", fromWalletBB, fromWalletBB)
            destinationBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.Internal, 0, network, fromCoinCode, "bb", toWalletBB, toWalletBB)
            blockchainURL = $"https://explorer.chimpion.io/tx/{txIDBB}/token-transfers"
        Else
            If fromWalletBB <> "" Then
                sourceBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.Internal, 0, Common.ConvertString(R("fromNetwork")), fromCoinCode, "bb", fromWalletBB, fromWalletBB)
            Else
                sourceBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.External, 0, Common.ConvertString(R("fromNetwork")), fromCoinCode, "", fromAddress, "")
            End If
            If toAddress <> "" Then
                If toWalletBB <> "" Then
                    destinationBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.Internal, 0, network, toCoinCode, "bb", toWalletBB, toWalletBB)
                Else
                    destinationBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.External, 0, network, toCoinCode, "", toAddress, "")
                End If

                Select Case network
                    Case "BTC"
                        blockchainURL = $"https://www.blockchain.com/btc/tx/{txID}"
                    Case "ETH"
                        blockchainURL = $"https://etherscan.io/tx/{txID}"
                    Case "TRX"
                        blockchainURL = $"https://tronscan.org/#/transaction/{txID}"
                    Case "KDA"
                        If InStr(10, txID, ":") > 0 Then
                            blockchainURL = $"https://explorer.chainweb.com/mainnet/txdetail/{Left(txID, InStr(10, txID, ":") - 1)}"
                        Else
                            blockchainURL = ""
                        End If

                End Select
            Else
                blockchainURL = $"https://dash.sendwyre.com/track/{txID}"
            End If
        End If




        'externalPublicInvoiceID = GlobalStaffing.Common.ConvertInteger(R("externalPublicInvoiceID"))
        'externalSalesInvoiceID = GlobalStaffing.Common.ConvertInteger(R("externalSalesInvoiceID"))
        'internalInvoiceID = GlobalStaffing.Common.ConvertInteger(R("internalInvoiceID"))
        'reserveProfileID = Common.ConvertInteger(R("reserveProfileID"))
        'reserveAmount = Common.ConvertDecimal(R("reserveAmount"))
        'If R.Table.Columns.Contains("additionalReserve") Then
        '    additionalReserve = Common.ConvertDecimal(R("additionalReserve"))
        'End If
        'lostTxID = GlobalStaffing.Common.ConvertString(R("lostTxID"))
        'sendTxDate = GlobalStaffing.Common.ConvertDate(R("sendTxDate"))
        'If sendTxDate < #1/1/2000# Then
        '    sendTxDate = createDate
        'End If
        'refundTxID = GlobalStaffing.Common.ConvertString(R("refundTxID"))
    End Sub
End Class
