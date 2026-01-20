Imports WyreApi.Model

Public Class TransactionView1
    Inherits TransactionViewBase

    Public Property scheduleID As Integer
    Public Property profileID As Integer
    Public Property fromAddress As String
    Public Property toAddress As String
    Public Property fromAmountCoinPrice As Decimal
    Public Property txID As String
    Public Property createByName As String
    Public Property typeName As String
    Public Property notes As String
    Public Property externalPrivateInvoiceID As Integer
    Public Property externalPrivateInvoiceDetails As Boolean
    Public Property invoice As String
    Public Property po As String
    Public Property transactionSpeed As eTransferSpeed
    Public Property allowedSlippage As Decimal
    Public Property allowedFiatLoss As Decimal
    Public Property allowedRetries As Integer
    Public Property maxAmountOverride As Boolean
    Public Property profileType As Integer
    Public Property estimateCoinAmount As Decimal
    Public Property exchangeProviderType As eExchangeProviderType
    Public Property exchangeTicketID As Integer
    Public Property WithdrawInvoiceID As String
    Public Property exchangePauseReason As Integer
    Public Property estimateFee As Decimal
    Public Property network As String
    Public Property reserveCount As Integer
    Public Property reserveWallet As String
    Public Property reserveTx As String
    Public Property cancelBy As Integer
    'Public Property Details As List(Of TransactionDetail)
    Public Property fromWalletBB As String
    Public Property toWalletBB As String
    Public Property txIDBB As String
    Public Property confirmStatusBB As eTransactionStatus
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

    Public Property etaText As String
    Public Property allowCancel As Boolean
    Public Property allowExpedite As Boolean
    Public Property allowChangeSource As Boolean
    Public Property allowSlippage As Boolean
    Public Property inputNeeded As Boolean
    Public Property inputResetNeeded As Boolean
    Public Property blockchainURL As String
    Public Property sourceBlockchainURL As String
    Public Property destinationBlockchainURL As String
    Public Property txBlockchainURL As String
    Public Property approvals As List(Of DataItem)

    Public Sub New()
    End Sub

    Public Sub New(ActiveCustomer As Customer, R As DataRow, reqAcc As Account)
        MyBase.New(R, reqAcc)

        scheduleID = GlobalStaffing.Common.ConvertInteger(R("scheduleID"))
        profileID = GlobalStaffing.Common.ConvertInteger(R("destinationProfileID"))
        fromAddress = GlobalStaffing.Common.ConvertString(R("fromWallet"))
        toAddress = GlobalStaffing.Common.ConvertString(R("toWallet"))
        txID = GlobalStaffing.Common.ConvertString(R("txID"))
        createByName = Common.ConvertString(R("createByName"))
        If createByName = "" Then
            createByName = "System"
        End If
        notes = GlobalStaffing.Common.ConvertString(R("notes"))
        'If confirmStatus = eTransactionStatus.Complete Then
        externalPrivateInvoiceID = GlobalStaffing.Common.ConvertInteger(R("externalPrivateInvoiceID"))
        externalPrivateInvoiceDetails = GlobalStaffing.Common.ConvertBoolean(R("groupNameExists"))
        'End If
        invoice = GlobalStaffing.Common.ConvertString(R("invoice"))
        po = GlobalStaffing.Common.ConvertString(R("po"))
        transactionSpeed = GlobalStaffing.Common.ConvertInteger(R("transactionSpeeed"))
        allowedSlippage = GlobalStaffing.Common.ConvertDecimal(R("allowedSlippage"))
        allowedFiatLoss = GlobalStaffing.Common.ConvertDecimal(R("allowedFiatLoss"))
        allowedRetries = GlobalStaffing.Common.ConvertInteger(R("allowedRetries"))
        maxAmountOverride = GlobalStaffing.Common.ConvertBoolean(R("maxAmountOverride"))
        If R.Table.Columns.Contains("profileType") Then
            profileType = GlobalStaffing.Common.ConvertInteger(R("profileType"))
        End If
        exchangeProviderType = GlobalStaffing.Common.ConvertInteger(R("exchangeProviderType"))
        exchangeTicketID = GlobalStaffing.Common.ConvertInteger(R("exchangeTicketID"))
        WithdrawInvoiceID = GlobalStaffing.Common.ConvertString(R("withdrawInvoiceID"))
        estimateCoinAmount = GlobalStaffing.Common.ConvertDecimal(R("estimateCoinAmount"))
        exchangePauseReason = GlobalStaffing.Common.ConvertInteger(R("exchangePauseReason"))
        estimateFee = Common.ConvertDecimal(R("estimateFee"))
        network = Common.ConvertString(R("network"))
        If R.Table.Columns.Contains("reserveCount") Then
            reserveCount = Common.ConvertInteger(R("reserveCount"))
            reserveWallet = R("reserveWallet").ToString
            reserveTx = R("reserveTx").ToString
        End If
        cancelBy = Common.ConvertInteger(R("cancelBy"))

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


        'Details = R.GetChildRows("Details").Select(Function(x) New TransactionDetail(R("customerID"), Me.transactionSpeed, x)).OrderBy(Function(x) x.id).ToList

        fromWalletBB = Common.ConvertString(R("fromWalletBB"))
        toWalletBB = Common.ConvertString(R("toWalletBB"))
        txIDBB = Common.ConvertString(R("txIDBB"))
        confirmStatusBB = GlobalStaffing.Common.ConvertInteger(R("confirmStatusBB"))

        feeStatus = Common.ConvertInteger(R("feeStatus"))
        gasStatus = Common.ConvertInteger(R("gasStatus"))

        Dim W As Account
        W = ActiveCustomer.Accounts.FindAccount(fromAddress, fromCoinCode)
        If W Is Nothing Then
            W = ActiveCustomer.Accounts.FindAccount(toAddress, toCoinCode)
        End If
        If W IsNot Nothing Then
            Account = New Account.AccountView1(W)
        End If


        allowCancel = True
        Select Case confirmStatus
            Case eTransactionStatus.Complete, eTransactionStatus.Cancelled
                allowCancel = False
            Case eTransactionStatus.SentToDestination, eTransactionStatus.bbBurn, eTransactionStatus.Processing
                allowCancel = False
            Case eTransactionStatus.Step6, eTransactionStatus.Step7
                If R("toCoinCode").ToString.ToUpper <> "USDC" Then 'only USDC refunds accepted, or not started DeFi
                    If exchangeProviderType = eExchangeProviderType.Defi AndAlso lastError <> "" Then
                        allowCancel = (cancelBy = 0)
                    Else
                        allowCancel = False
                    End If
                End If
            Case eTransactionStatus.AdminConfirmation, eTransactionStatus.mpcSign
                allowCancel = True
            Case Else
                allowCancel = cancelBy = 0 AndAlso SessionBasket.publicTransactionTypeIDs.Contains(type) AndAlso reserveCount = 0 And type <> eTransactionType.VendorAutoPay
        End Select

        allowExpedite = transactionSpeed <> eTransferSpeed.Immediate AndAlso cancelBy = 0
        Select Case confirmStatus
            Case eTransactionStatus.Complete, eTransactionStatus.Cancelled
                allowExpedite = False
            Case eTransactionStatus.SentToDestination, eTransactionStatus.bbBurn, eTransactionStatus.AdminConfirmation, eTransactionStatus.mpcSign
                allowExpedite = False
        End Select

        allowSlippage = (exchangeProviderType = eExchangeProviderType.Defi AndAlso (confirmStatus = eTransactionStatus.Step6 OrElse confirmStatus = eTransactionStatus.Step7))

        If confirmStatus <> eTransactionStatus.Cancelled Then 'not cancelled
            inputNeeded = Common.ConvertInteger(R("profileType")) = 4 AndAlso Val(R("exchangePauseReason").ToString) <> 0 AndAlso R("withdrawInvoiceID").ToString = ""
            inputResetNeeded = Common.ConvertInteger(R("profileType")) = 4 AndAlso Val(R("exchangePauseReason").ToString) <> 0 AndAlso R("withdrawInvoiceID").ToString <> "" AndAlso R("lastError").ToString <> ""
        End If

        allowChangeSource = Common.ConvertDate(R("createDate")) > Now OrElse (confirmStatus = eTransactionStatus.Pending AndAlso lastError <> "")

        If fromCoinCode <> ActiveCustomer.coinCode AndAlso fromCoinCode <> ActiveCustomer.fiatCode AndAlso fromAmount > 0 Then
            fromAmountCoinPrice = Math.Round(fromAmountFiat / fromAmount, 2)
        End If

        If fromCoinCode.ToUpper.StartsWith("BB") AndAlso toCoinCode.ToUpper.StartsWith("BB") Then
            sourceBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.Internal, 0, "BB", fromCoinCode, "", fromAddress, fromAddress)
            destinationBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.Internal, 0, "BB", toCoinCode, "", toAddress, toAddress)
            blockchainURL = $"https://explorer.zephyrmining.com:4000/tx/{txIDBB}/token-transfers"
        ElseIf fromWalletBB <> "" AndAlso toWalletBB <> "" Then
            sourceBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.Internal, 0, network, fromCoinCode, "bb", fromWalletBB, fromWalletBB)
            destinationBlockchainURL = restCommon.BlockchainURL(GlobalStaffing.Account.eBlockChain.Internal, 0, network, fromCoinCode, "bb", toWalletBB, toWalletBB)
            blockchainURL = $"https://explorer.zephyrmining.com:4000/tx/{txIDBB}/token-transfers"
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

        If toCoinCode.ToUpper.StartsWith("BB") = False AndAlso toWalletBB = "" Then
            txBlockchainURL = restCommon.TxBlockChainURL(network, txID)
        End If


        Select Case type
            Case eTransactionType.Incoming
                typeName = "Income"
            Case eTransactionType.ServiceReplenish
                typeName = "Gas Replenish"
            Case eTransactionType.Vendor, eTransactionType.VendorAutoPay
                typeName = "Payment"
            Case Else
                typeName = [Enum].GetName(GetType(eTransactionType), type)
        End Select


        Dim dtApr = R.Table.DataSet.Tables.Item("Approval")
        If dtApr IsNot Nothing AndAlso dtApr.Rows.Count > 0 Then
            Dim rApr = dtApr.Rows(0)
            If rApr("approveBy1Date").ToString <> "" Then
                approvals = New List(Of DataItem)

                Dim U As DataRow
                If rApr("approveBy1aID").ToString <> "" Then
                    U = SessionBasket.Users.Tables("User").Select($"id={rApr("approveBy1aID").ToString}").FirstOrDefault
                ElseIf rApr("approveBy1bID").ToString <> "" Then
                    U = SessionBasket.Users.Tables("User").Select($"id={rApr("approveBy1bID").ToString}").FirstOrDefault
                ElseIf rApr("approveBy1cID").ToString <> "" Then
                    U = SessionBasket.Users.Tables("User").Select($"id={rApr("approveBy1cID").ToString}").FirstOrDefault
                End If
                If U IsNot Nothing Then
                    approvals.Add(New DataItem() With {.ID = U("id").ToString, .Value = $"{U("fname").ToString} {U("lname").ToString}", .Value2 = rApr("approveBy1Date").ToString})
                Else
                    approvals.Add(New DataItem() With {.ID = rApr("uID").ToString, .Value = rApr("uName").ToString, .Value2 = rApr("approveBy1Date").ToString})
                End If
            End If
            If rApr("approveBy2Date").ToString <> "" Then
                Dim U As DataRow
                If rApr("approveBy2aID").ToString <> "" Then
                    U = SessionBasket.Users.Tables("User").Select($"id={rApr("approveBy2aID").ToString}").FirstOrDefault
                ElseIf rApr("approveBy2bID").ToString <> "" Then
                    U = SessionBasket.Users.Tables("User").Select($"id={rApr("approveBy2bID").ToString}").FirstOrDefault
                ElseIf rApr("approveBy2cID").ToString <> "" Then
                    U = SessionBasket.Users.Tables("User").Select($"id={rApr("approveBy2cID").ToString}").FirstOrDefault
                End If
                If U IsNot Nothing Then
                    approvals.Add(New DataItem() With {.ID = U("id").ToString, .Value = $"{U("fname").ToString} {U("lname").ToString}", .Value2 = rApr("approveBy2Date").ToString})
                Else
                    approvals.Add(New DataItem() With {.ID = "unknown", .Value = $"{U("fname").ToString} {U("lname").ToString}", .Value2 = rApr("approveBy2Date").ToString})
                End If
            End If
            If rApr("approveBy3Date").ToString <> "" Then
                Dim U = SessionBasket.Users.Tables("User").Select($"id={rApr("approveBy3ID").ToString}").FirstOrDefault
                If U IsNot Nothing Then
                    approvals.Add(New DataItem() With {.ID = U("id").ToString, .Value = $"{U("fname").ToString} {U("lname").ToString}", .Value2 = rApr("approveBy3Date").ToString})
                Else
                    approvals.Add(New DataItem() With {.ID = "unknown", .Value = $"{U("fname").ToString} {U("lname").ToString}", .Value2 = rApr("approveBy3Date").ToString})
                End If
            End If
            If rApr("approveBy4Date").ToString <> "" Then
                Dim U = SessionBasket.Users.Tables("User").Select($"id={rApr("approveBy4ID").ToString}").FirstOrDefault
                If U IsNot Nothing Then
                    approvals.Add(New DataItem() With {.ID = U("id").ToString, .Value = $"{U("fname").ToString} {U("lname").ToString}", .Value2 = rApr("approveBy4Date").ToString})
                Else
                    approvals.Add(New DataItem() With {.ID = "unknown", .Value = $"{U("fname").ToString} {U("lname").ToString}", .Value2 = rApr("approveBy4Date").ToString})
                End If
            End If
            If rApr("approveBy5Date").ToString <> "" Then
                Dim U = SessionBasket.Users.Tables("User").Select($"id={rApr("approveBy5ID").ToString}").FirstOrDefault
                If U IsNot Nothing Then
                    approvals.Add(New DataItem() With {.ID = U("id").ToString, .Value = $"{U("fname").ToString} {U("lname").ToString}", .Value2 = rApr("approveBy5Date").ToString})
                Else
                    approvals.Add(New DataItem() With {.ID = "unknown", .Value = $"{U("fname").ToString} {U("lname").ToString}", .Value2 = rApr("approveBy5Date").ToString})
                End If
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
