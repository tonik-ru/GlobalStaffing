Public Class ExchangeTaskResult
    Public Property TaskID As Integer
    Public Property EstimatedFinishDate As Date
    Public Property PercentDone As Double
    Public Property txID As String
    Public Property outTxID As String
    Public Property Amount As Decimal
    Public Property SentAmount As Decimal
    Public Property ExchangeAmount As Decimal
    Public Property LeftAmount As Decimal
    Public Property LockedAmount As Decimal
    Public Property ProcessedAmount As Decimal
    Public Property WithdrawDate As Date?
    Public Property WithdrawCurrency As String
    Public Property WithdrawData As String
    Public Property Status As ExchangeTaskStatus
    Public Property State As ExchangeTaskState
    Public Property LastError As String
    Public Property ResumeWaitFor As Integer
End Class
