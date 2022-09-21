Public Enum ExchangeTaskState As Byte
    [New] = 0
    NewV2 = 1
    NewDirect = 2
    PreparingIntermediate = 5
    PreparingDone = 7
    ReadyForWalletTransfer = 10
    PrepareReserve = 12
    TransferingBB = 13
    TransferingReserve = 14
    BurnBB = 15
    ExchangeTaskCreate = 17
    GotExchangeTask = 18
    MoneySentFromWallet = 20
    MoneySentFromWalletNetConfirmed = 25
    MoneyArrivedToExchange = 30
    ExchangeDone = 40
    ReadyForWithdrawal = 45
    WitdrawnFromExchange = 50
    AwaitingConsolidation = 55
    AwaitingMoneyAtBankWithdrawalExchange = 57
    MoneyArrivedToBankWithdrawalExchange = 60
    ExchangeDoneOnBankWithdrawalExchange = 65
    WithdrawalToBankCreated = 70
    Complete = 90
    FinalSendingFromImmediate = 95
    Cancelled = 100
End Enum
