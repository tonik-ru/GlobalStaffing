Public Enum eTransactionPath
    Unknown = 0                   ' not identified (getting this is an error)
    BBSameBaseCoin                ' from bb wallet to external wallet with coin having same bbcoin mapping
    SameCoin                      ' from any wallet (bb or not) to same coin wallet (bb or not)
    BBExchangedOnReserve          ' from bb wallet to external wallet with different coin using coin reserves
    ExchangedOnService            ' from any wallet to any external wallet with exchange or not or sendwyre or bitpay or any path through Step 6
    Intermediate                  ' from any wallet through intermediate wallet and then through step 6
    InvestingDeposit              ' from primary to investing wallet  
    InvestingWithdrawal           ' from investing wallet to primary
    Refund                        ' refund made on blockchain
    FakeRefund                    ' virtual refund not executed actually on blockchain
    BBBurn                        ' just burn bb coin
    Invest
End Enum
