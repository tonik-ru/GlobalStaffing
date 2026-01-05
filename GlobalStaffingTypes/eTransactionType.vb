Public Enum eTransactionType As Integer
    Unknown = 0
    Incoming = 1
    ServiceFee = 2
    ServiceTax = 3
    ExchangeFee = 4
    Vendor = 5
    VendorAutoPay = 6
    Reserved_NonTaxable = 7
    Refund = 8
    Transfer = 9
    ServiceReplenish = 10
    Consolidation = 11
    ForwardIncoming = 12
    AccountClosing = 13
    SystemHidden = 14
End Enum
