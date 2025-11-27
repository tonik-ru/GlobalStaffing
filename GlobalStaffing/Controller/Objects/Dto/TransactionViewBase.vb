Public Class TransactionViewBase
    Implements IComparer(Of TransactionViewBase)
    Implements IComparable(Of TransactionViewBase)

    Public Property id As Integer
    Public Property customerID As Integer 'filled separately
    Public Property type As eTransactionType
    Public Property createDate As DateTime
    Public Property name As String
    Public Property fromAccountID As Integer
    Public Property fromAccountName As String
    Public Property toAccountName As String
    Public Property toAccountID As Integer
    Public Property description As String
    Public Property outgoing As Boolean
    Public Property confirmStatus As eTransactionStatus
    Public Property confirmDate As Date
    Public Property lastError As String
    Public Property fromAmountFiat As Decimal
    Public Property toAmountFiat As Decimal
    Public Property fromCoinCode As String
    Public Property toCoinCode As String
    Public Property toAmount As Decimal
    Public Property fromAmount As Decimal
    Public Property lastErrorSeverity As Integer
    Public Property processState As Integer
    Public Property processStateText As String
    Public Property displayName As String
    Public Property displayAmountFiat As Decimal
    Public Property cancelling As Boolean
    Public Property completting As Boolean


    Public Shared InfoErrors As String() = {"waiting", "in-progress", "cancelled by", "Requesting more gas"}
    Public Shared WarnErrors As String() = {"not enough", "Preparing reserves", "Gas Price is", "Transfer amount exceeds", "may take up", "Account already has pending tasks", "above allowed threshold", "Exchange limit"}

    Public Sub New()

    End Sub
    Public Sub New(R As DataRow)
        Me.New(R, Nothing)
    End Sub
    Public Sub New(R As DataRow, reqAcc As Account)
        id = GlobalStaffing.Common.ConvertInteger(R("id"))
        type = GlobalStaffing.Common.ConvertInteger(R("type"))
        fromCoinCode = GlobalStaffing.Common.ConvertString(R("fromCoinCode")).Replace("BB", "")
        toCoinCode = GlobalStaffing.Common.ConvertString(R("toCoinCode")).Replace("BB", "")
        fromAmount = GlobalStaffing.Common.ConvertDecimal(R("fromAmount"))
        fromAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("fromAmountFiat"))
        toAmount = GlobalStaffing.Common.ConvertDecimal(R("toAmount"))
        toAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("toAmountFiat"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        confirmStatus = GlobalStaffing.Common.ConvertInteger(R("confirmStatus"))
        confirmDate = GlobalStaffing.Common.ConvertDate(R("confirmDate"))
        fromAccountName = R("fromAccountName").ToString
        fromAccountID = GlobalStaffing.Common.ConvertInteger(R("fromAccountID"))
        toAccountName = R("toAccountName").ToString
        toAccountID = GlobalStaffing.Common.ConvertInteger(R("toAccountID"))

        If R.Table.Columns.Contains("name") Then
            name = GlobalStaffing.Common.ConvertString(R("name"))
        Else
            name = ""
        End If
        description = R("description").ToString
        If Common.ConvertDate(R("lastErrorDate")) >= Common.ConvertDate(R("confirmDate")) AndAlso confirmStatus <> eTransactionStatus.Complete AndAlso confirmStatus >= eTransactionStatus.Pending Then
            Dim falsePositive As Boolean = False

            If R("lastError").ToString = "Balance error" AndAlso Common.ConvertDate(R("lastErrorDate")).AddMinutes(8) > Now Then
                falsePositive = True
            End If

            If Not falsePositive Then
                lastError = Left(R("lastError").ToString, 200)

                If InfoErrors.FirstOrDefault(Function(x) InStr(lastError, x, CompareMethod.Text) > 0) IsNot Nothing Then
                    lastErrorSeverity = 1
                ElseIf WarnErrors.FirstOrDefault(Function(x) InStr(lastError, x, CompareMethod.Text) > 0) IsNot Nothing Then
                    lastErrorSeverity = 2
                Else
                    lastErrorSeverity = 3
                End If
            End If
        End If

        Select Case type
            Case 2, 3, 4, 5, 6, 10
                If R("fromAccountName").ToString <> "" Then
                    outgoing = True
                End If
            Case 9
                If reqAcc IsNot Nothing AndAlso reqAcc.GroupID = Common.ConvertInteger(R("fromGroupID")) Then
                    outgoing = True
                End If
        End Select

        Dim finished As Boolean = (confirmStatus = eTransactionStatus.Complete OrElse confirmStatus = eTransactionStatus.Cancelled)
        Dim State As GlobalStaffingCrypto.ExchangeTaskState = Val(R("exchangeState").ToString)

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
        ElseIf confirmStatus = eTransactionStatus.mpcSign Then
            processState = 0
            processStateText = "Waiting Signature"
        ElseIf confirmStatus = eTransactionStatus.AdminConfirmation Then
            processState = 0
            processStateText = "Waiting Admin Confirmation"
            'ElseIf confirmStatus = eTransactionStatus.Pending AndAlso R("gasStatus") <> eTransactionStatus.Complete Then
            '    processState = 0
            '    processStateText = "Waiting for Gas Station"
            'ElseIf confirmStatus = eTransactionStatus.Pending AndAlso R("feeStatus") <> eTransactionStatus.Complete AndAlso R("feeStatus") <> eTransactionStatus.Unknown Then
            '    processState = 0
            '    processStateText = "Refilling Escrow Account"
        ElseIf confirmStatus = eTransactionStatus.Processing Then
            processState = 50
            processStateText = "Transferring"
        Else 'processing
            Select Case State
                Case GlobalStaffingCrypto.ExchangeTaskState.New, ExchangeTaskState.ColdStorageSigning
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

        If description <> name Then
            displayName = $"{name} {description}"
        Else
            displayName = name
        End If

        If outgoing Then
            displayAmountFiat = fromAmountFiat * -1
        Else
            displayAmountFiat = toAmountFiat
        End If

        cancelling = (Common.ConvertInteger(R("cancelBy")) > 0 AndAlso Not finished)
        completting = (confirmStatus = eTransactionStatus.Processing OrElse confirmStatus = eTransactionStatus.SentToDestination)
    End Sub


    Public Function Compare(x As TransactionViewBase, y As TransactionViewBase) As Integer Implements IComparer(Of TransactionViewBase).Compare
        If x.lastErrorSeverity > y.lastErrorSeverity Then
            Return -1
        ElseIf x.lastErrorSeverity < y.lastErrorSeverity Then
            Return 1
        Else
            Return 0
        End If
    End Function

    Public Function CompareTo(other As TransactionViewBase) As Integer Implements IComparable(Of TransactionViewBase).CompareTo
        If Me.lastErrorSeverity > other.lastErrorSeverity Then
            Return -1
        ElseIf Me.lastErrorSeverity < other.lastErrorSeverity Then
            Return 1
        Else
            Return 0
        End If
    End Function
End Class
