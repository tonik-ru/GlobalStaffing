Namespace Nft
    Public Enum eNftIncomeStatus
        Unknown = 0
        Pending = 10
        Distribution = 20
        AwaitingConfirmation = 30
        Cancelled = 90
        Complete = 100
    End Enum

    Public Enum eNftIncomeDistributionStatus
        Unknown = 0
        Pending = 10
        TransactionCreated = 20
        Failed = 40
        Cancelled = 90
        Complete = 100
    End Enum
End Namespace