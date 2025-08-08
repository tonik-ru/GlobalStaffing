Public Class Transaction
    Private _id As Integer

    Public dt As DataTable

    Public Sub New()
        RestartMpcThroughIntermediate = False
        Hanged = False
    End Sub
    Public Sub New(CN As SqlClient.SqlConnection, R As DataRow)
        Update(R)
        Hanged = False
        RestartMpcThroughIntermediate = False
        ActivityDetected = confirmDate
    End Sub

    Public Sub Update(R As DataRow)
        Dim newStamp = GlobalStaffing.Common.ConvertLong(R("versionStamp"))
        If newStamp <= versionStamp Then Return
        versionStamp = newStamp
        dt = R.Table
        id = GlobalStaffing.Common.ConvertInteger(R("id"))
        CustomerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        notificationChatID = R("notificationChatID").ToString
        CustomerName = R("CustomerName").ToString
        ScheduleID = GlobalStaffing.Common.ConvertInteger(R("scheduleID"))
        ParentTxID = GlobalStaffing.Common.ConvertInteger(R("parentTransactionID"))
        profileID = GlobalStaffing.Common.ConvertInteger(R("destinationProfileID"))
        fromAddress = GlobalStaffing.Common.ConvertString(R("fromWallet"))
        toAddress = GlobalStaffing.Common.ConvertString(R("toWallet"))
        fromCoinCode = GlobalStaffing.Common.ConvertString(R("fromCoinCode"))
        toCoinCode = GlobalStaffing.Common.ConvertString(R("toCoinCode"))
        fromAmount = GlobalStaffing.Common.ConvertDecimal(R("fromAmount"))
        fromAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("fromAmountFiat"))
        fromAmountFixed = GlobalStaffing.Common.ConvertBoolean(R("fromAmountFixed"))
        toAmount = GlobalStaffing.Common.ConvertDecimal(R("toAmount"))
        toAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("toAmountFiat"))
        toAmountFixed = GlobalStaffing.Common.ConvertBoolean(R("toAmountFixed"))
        txID = GlobalStaffing.Common.ConvertString(R("txID"))
        confirmStatus = GlobalStaffing.Common.ConvertInteger(R("confirmStatus"))
        confirmDate = GlobalStaffing.Common.ConvertDate(R("confirmDate"))
        type = GlobalStaffing.Common.ConvertInteger(R("type"))
        createDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        notes = GlobalStaffing.Common.ConvertString(R("notes"))
        externalPrivateInvoiceID = GlobalStaffing.Common.ConvertInteger(R("externalPrivateInvoiceID"))
        externalPublicInvoiceID = GlobalStaffing.Common.ConvertInteger(R("externalPublicInvoiceID"))
        externalSalesInvoiceID = GlobalStaffing.Common.ConvertInteger(R("externalSalesInvoiceID"))
        internalInvoiceID = GlobalStaffing.Common.ConvertInteger(R("internalInvoiceID"))
        If R.Table.Columns.Contains("name") Then
            name = GlobalStaffing.Common.ConvertString(R("name"))
        End If
        invoice = GlobalStaffing.Common.ConvertString(R("invoice"))
        po = GlobalStaffing.Common.ConvertString(R("po"))
        transactionSpeed = GlobalStaffing.Common.ConvertInteger(R("transactionSpeeed"))
        allowedSlippage = GlobalStaffing.Common.ConvertDecimal(R("allowedSlippage"))
        allowedFiatLoss = GlobalStaffing.Common.ConvertDecimal(R("allowedFiatLoss"))
        allowedRetries = GlobalStaffing.Common.ConvertInteger(R("allowedRetries"))
        maxAmountOverride = GlobalStaffing.Common.ConvertBoolean(R("maxAmountOverride"))
        If R.Table.Columns.Contains("profileType") Then
            ProfileType = GlobalStaffing.Common.ConvertInteger(R("profileType"))
        End If
        replenishAmountFiat = GlobalStaffing.Common.ConvertDecimal(R("replenishAmountFiat"))
        exchangeTicketID = GlobalStaffing.Common.ConvertInteger(R("exchangeTicketID"))
        agreementID = GlobalStaffing.Common.ConvertInteger(R("agreementID"))
        'If R.Table.Columns.Contains("networkID") Then
        'NetworkTransactionID = GlobalStaffing.Common.ConvertInteger(R("networkID"))
        'End If
        WithdrawInvoiceID = GlobalStaffing.Common.ConvertString(R("withdrawInvoiceID"))
        exchangePauseReason = GlobalStaffing.Common.ConvertInteger(R("exchangePauseReason"))
        refundTxID = GlobalStaffing.Common.ConvertString(R("refundTxID"))
        'txAfter = GlobalStaffing.Common.ConvertDecimal(R("txAfter"))
        reserveProfileID = Common.ConvertInteger(R("reserveProfileID"))
        reserveAmount = Common.ConvertDecimal(R("reserveAmount"))
        estimateFee = Common.ConvertDecimal(R("estimateFee"))
        Network = Common.ConvertString(R("network"))
        fromNetwork = Common.ConvertString(R("fromNetwork"))
        'If R.Table.Columns.Contains("additionalReserve") Then
        '    additionalReserve = Common.ConvertDecimal(R("additionalReserve"))
        'End If
        If R.Table.Columns.Contains("reserveCount") Then
            reserveCount = Common.ConvertInteger(R("reserveCount"))
        End If
        createBy = Common.ConvertInteger(R("createBy"))
        cancelBy = Common.ConvertInteger(R("cancelBy"))
        lostTxID = GlobalStaffing.Common.ConvertString(R("lostTxID"))
        sendTxDate = GlobalStaffing.Common.ConvertDate(R("sendTxDate"))
        If sendTxDate < #1/1/2000# Then
            sendTxDate = createDate
        End If
        If R.Table.Columns.Contains("activeTransactions") Then
            ActiveTransactions = 0 'Common.ConvertInteger(R("activeTransactions"))
        End If
        'inv = Nothing
        'If externalPrivateInvoiceID > 0 AndAlso CN IsNot Nothing Then
        '    inv = New GlobalStaffing.InvoiceBase()
        '    inv.Load(CN, externalPrivateInvoiceID, 0)
        'End If

        Details = R.GetChildRows("Details").Select(Function(x) New TransactionDetail(R("customerID"), Me.transactionSpeed, x)).OrderBy(Function(x) x.id).ToList

        fromWalletBB = Common.ConvertString(R("fromWalletBB"))
        toWalletBB = Common.ConvertString(R("toWalletBB"))
        txIDBB = Common.ConvertString(R("txIDBB"))
        confirmStatusBB = GlobalStaffing.Common.ConvertInteger(R("confirmStatusBB"))

        feeStatus = Common.ConvertInteger(R("feeStatus"))
        gasStatus = Common.ConvertInteger(R("gasStatus"))

        ExchangeState = CType(Common.ConvertInteger(R("exchangeState")), GlobalStaffingCrypto.ExchangeTaskState)
        ExchangeStateDate = Common.ConvertDate(R("exchangeStateDate"))
        LastError = Common.ConvertString(R("lastError"))
        ThemeId = Common.ConvertInteger(R("themeId"))
        exchangeProviderType = CType(Common.ConvertInteger(R("exchangeProviderType")), eExchangeProviderType)
        exchangeProviderAppID = Common.ConvertInteger(R("exchangeProviderAppID"))
        estimateCoinAmount = Common.ConvertDecimal(R("estimateCoinAmount"))
        If R.Table.Columns.Contains("investID") Then
            investID = Common.ConvertInteger(R("investID"))
        End If
    End Sub

    Public RestartMpcThroughIntermediate As Boolean
    Public Property CustomerID As Integer
    Public Property notificationChatID As String
    Public Property CustomerName As String

    Public Property SystemFee As Decimal

    Public Property id As Integer
        Get
            Return _id
        End Get
        Set(value As Integer)
            If _id > 0 AndAlso _id <> value Then
                Throw New Exception("ID of " & _id & " cannot be changed to " & value)
            Else
                _id = value
            End If
        End Set
    End Property

    Public Property errorDelaySeconds As Integer
    Public Property ScheduleID As Integer
    Public Property ParentTxID As Integer
    Public Property profileID As Integer
    Public Property fromAddress As String
    Public Property toAddress As String
    Public Property fromCoinCode As String
    Public Property toCoinCode As String
    Public Property fromAmount As Decimal
    Public Property fromAmountFiat As Decimal
    Public Property fromAmountFixed As Boolean
    Public Property toAmount As Decimal
    Public Property toAmountFiat As Decimal
    Public Property toAmountFixed As Boolean
    Public Property txID As String
    Public Property confirmStatus As eTransactionStatus
    Public Property confirmDate As Date
    Public Property type As eTransactionType
    Public Property createDate As Date
    Public Property notes As String
    Public Property externalPrivateInvoiceID As Integer
    Public Property externalPublicInvoiceID As Integer
    Public Property externalSalesInvoiceID As Integer
    Public Property internalInvoiceID As Integer
    Public Property name As String
    Public Property invoice As String
    Public Property po As String
    Public Property transactionSpeed As eTransferSpeed
    Public Property allowedSlippage As Decimal
    Public Property allowedFiatLoss As Decimal
    Public Property allowedRetries As Integer
    Public Property maxAmountOverride As Boolean
    Public Property ProfileType As eDestinationProfileType
    Public Property replenishAmountFiat As Decimal
    'Public Property inv As InvoiceBase
    Public Property exchangeTicketID As Integer
    Public Property agreementID As Integer
    Public Property NetworkTransactionID As Integer
    Public Property WithdrawInvoiceID As String
    Public Property exchangePauseReason As Integer
    Public Property refundTxID As String
    Public Property txAfter As Decimal
    Public Property reserveProfileID As Integer
    Public Property reserveAmount As Decimal
    Public Property estimateFee As Decimal
    Public Property Network As String
    Public Property fromNetwork As String
    'Public Property additionalReserve As Decimal
    Public Property reserveCount As Integer
    Public Property createBy As Integer
    Public Property cancelBy As Integer
    Public Property lostTxID As String
    Public Property ActiveTransactions As Integer
    Public Property sendTxDate As Date
    Public Property Details As List(Of TransactionDetail)
    Public Property fromWalletBB As String
    Public Property toWalletBB As String
    Public Property txIDBB As String
    Public Property confirmStatusBB As eTransactionStatus

    Public Property feeStatus As eTransactionStatus
    Public Property gasStatus As eTransactionStatus
    Public Property ExchangeState As GlobalStaffingCrypto.ExchangeTaskState
    Public Property ExchangeStateDate As DateTime
    Public Property LastError As String
    Public Property ThemeId As Integer
    Public Property exchangeProviderType As eExchangeProviderType
    Public Property exchangeProviderAppID As Integer
    Public Property estimateCoinAmount As Decimal
    Public Property versionStamp As Long
    Public Property fromWallet As CustomerAccount

    Public Property IntermediateInfo As IntermediateInfo
    Public Property Outdated As Boolean
    Public Property Hanged As Boolean
    Public Property ActivityDetected As Date

    Public ReadOnly Property isDefi As Boolean
        Get
            Return exchangeProviderType = eExchangeProviderType.Defi
        End Get
    End Property

    Public Property investID As Integer

    Public Overrides Function ToString() As String
        Return id.ToString & " " & fromAmount
    End Function
End Class
