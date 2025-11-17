Imports System.Numerics
Imports GlobalStaffingCrypto.ExchangeService

Public Class ExchangeTaskResult
    Public Property ExecutionTime As TimeSpan
    Public Property TaskID As Integer
    Public Property EstimatedFinishDate As Date
    Public Property PercentDone As Double
    Public ReadOnly Property txID As String
        Get
            Dim ret = Withdrawals?.LastOrDefault()?.TxId
            If String.IsNullOrEmpty(ret) Then
                ret = outTxID
            End If
            Return ret
        End Get
    End Property
    Public Property outTxID As String
    Public Property Amount As Decimal
    Public Property SentAmount As Decimal
    Public ReadOnly Property ExchangeAmount As Decimal
        Get
            Dim ret = Withdrawals?.LastOrDefault?.Amount
            If ret Is Nothing OrElse Not ret.HasValue Then Return 0
            Return ret
        End Get
    End Property
    Public Property LeftAmount As Decimal
    Public Property LockedAmount As Decimal
    Public Property ProcessedAmount As Decimal
    Public ReadOnly Property WithdrawDate As Date?
        Get
            Return Withdrawals?.LastOrDefault()?.Date
        End Get
    End Property
    Public ReadOnly Property WithdrawCurrency As String
        Get
            Return Withdrawals?.LastOrDefault()?.CurrencyCode
        End Get
    End Property
    Public ReadOnly Property WithdrawData As String
        Get
            Return Withdrawals?.LastOrDefault()?.Data
        End Get
    End Property
    Public Property Status As ExchangeTaskStatus
    Public Property State As ExchangeTaskState
    Public Property LastError As String
    Public Property ResumeWaitFor As Integer
    Public Property Withdrawals As List(Of WithdrawalInfo)
    Public Property Transactions As List(Of TransactionInfo)
    Public Property Fees As List(Of ExchangeService.Fee)
    Public Property PurchasedGiftCard As String
    Public Property SentToDestination As Boolean
    Public Property DepositAddress As String

    Public Property OriginalStatus As ExchangeService.ExchangeTaskStatus

    Public Property OutputAmountUSDC As Decimal
    Public Property OutputAmount As Decimal
    Public Property OutputCoin As String
    Public Property InvestTaskResult As InvestTaskInfo
    Public Property ExpectedActions As List(Of TxKeyDataInfo)

    Public Class WithdrawalInfo
        Public Property AddressTag As String
        Public Property Amount As Decimal
        Public Property CurrencyCode As String
        Public Property Data As String
        Public Property [Date] As Date
        Public Property TxId As String
        Public Property Status As WithdrawStatus
        Public Property ToAddress As String

        Public Enum WithdrawStatus As Integer
            EmailSent = 0
            Cancelled = 1
            AwaitingApproval = 2
            Rejected = 3
            Processing = 4
            Failure = 5
            Completed = 6
        End Enum
    End Class

    Public Class TransactionInfo
        Public Property Amount As Decimal
        Public Property [Date] As Date
        Public Property FromAddress As String
        Public Property FromAddressTag As String
        Public Property ToAddress As String
        Public Property ToAddressTag As String
        Public Property TxId As String
        Public Property RawTx As String
        Public Property GroupID As String
        Public Property FromCoinCode As String
        Public Property Network As String
        Public Property GasPrice As BigInteger
        Public Property GasLimit As BigInteger
        Public Property LastError As String
        Public Property Description As String
        Public Property Nonce As Integer
        Public Property SentAmount As Decimal
        Public Property AwaitingSignature As Boolean
    End Class

    Public Class InvestTaskInfo
        Public Property ExpectedTransactionsCount As Integer
        Public Property InvestId As String
        Public Property ExpectedActions As List(Of TxKeyDataInfoDto)
        Public Property FromAmount As Decimal
        Public Property ToAmount As Decimal
    End Class

    Public Class TxKeyDataInfo
        Public Property TxKey As String
        Public Property InfoDataStr As String
    End Class
End Class
