Public Enum eTransactionStatus As Integer
    mpcSign = -2
    AdminConfirmation = -1
    Unknown = 0
    Pending = 1
    Complete = 2
    Cancelled = 3
    Processing = 4
    ProcessingInt = 5
    Step6 = 6
    Step7 = 7
    SentToDestination = 8
    bbBurn = 9
    RolledBackIncoming = 10
End Enum
