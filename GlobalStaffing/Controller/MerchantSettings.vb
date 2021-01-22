<Serializable()>
Public Class MerchantSettings
    Public RefundPaySteps As eMerchantFeeRule
    Public FeePaySteps As eMerchantFeeRule
    Public ChargeBackPaySteps As eMerchantFeeRule
    Public MinReserveD As Decimal
    Public MinReserveP As Decimal
    Public DaysHold As Integer
    Public CreditLocalSwipeFee As Decimal
    Public CreditInterSwipeFee As Decimal
    Public DebitLocalSwipeFee As Decimal
    Public DebitInterSwiteFee As Decimal
    Public CardKeyedFee As Decimal
    Public ApplePayLocalFee As Decimal
    Public ApplePayInterFee As Decimal
    Public TransactionFee As Decimal
    Public MinMonthlyFee As Decimal
    Public ChargeBackFee As Decimal
    Public RetrievalFee As Decimal
    Public FirstName As String
    Public LastName As String
    Public Address1 As String
    Public Address2 As String
    Public City As String
    Public State As String
    Public PostalCode As String
    Public CountryCode As String
    Public Phone As String
    Public ccLast4 As String
    Public ccExpDt As String
    Public ccID As String
    Public CreditLocalSwipeFeeCost As Decimal
    Public CreditInterSwipeFeeCost As Decimal
    Public DebitLocalSwipeFeeCost As Decimal
    Public DebitInterSwiteFeeCost As Decimal
    Public CardKeyedFeeCost As Decimal
    Public ApplePayLocalFeeCost As Decimal
    Public ApplePayInterFeeCost As Decimal
    Public TransactionFeeCost As Decimal
    Public MinMonthlyFeeCost As Decimal
    Public ChargeBackFeeCost As Decimal
    Public RetrievalFeeCost As Decimal
    Public CreditLocalSwipeFeePartner As Decimal
    Public CreditInterSwipeFeePartner As Decimal
    Public DebitLocalSwipeFeePartner As Decimal
    Public DebitInterSwiteFeePartner As Decimal
    Public CardKeyedFeePartner As Decimal
    Public ApplePayLocalFeePartner As Decimal
    Public ApplePayInterFeePartner As Decimal
    Public TransactionFeePartner As Decimal
    Public MinMonthlyFeePartner As Decimal
    Public ChargeBackFeePartner As Decimal
    Public RetrievalFeePartner As Decimal

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        RefundPaySteps = Val(R("RefundPaySteps").ToString)
        FeePaySteps = Val(R("FeePaySteps").ToString)
        ChargeBackPaySteps = Val(R("ChargeBackPaySteps").ToString)
        MinReserveD = Val(R("MinReserveD").ToString)
        MinReserveP = Val(R("MinReserveP").ToString)
        DaysHold = Val(R("DaysHold").ToString)
        CreditLocalSwipeFee = Val(R("CreditLocalSwipeFee").ToString)
        CreditInterSwipeFee = Val(R("CreditInterSwipeFee").ToString)
        DebitLocalSwipeFee = Val(R("DebitLocalSwipeFee").ToString)
        DebitInterSwiteFee = Val(R("DebitInterSwiteFee").ToString)
        CardKeyedFee = Val(R("CardKeyedFee").ToString)
        ApplePayLocalFee = Val(R("ApplePayLocalFee").ToString)
        ApplePayInterFee = Val(R("ApplePayInterFee").ToString)
        TransactionFee = Val(R("TransactionFee").ToString)
        MinMonthlyFee = Val(R("MinMonthlyFee").ToString)
        ChargeBackFee = Val(R("ChargeBackFee").ToString)
        RetrievalFee = Val(R("RetrievalFee").ToString)
        FirstName = R("FirstName").ToString
        LastName = R("LastName").ToString
        Address1 = R("Address1").ToString
        Address2 = R("Address2").ToString
        City = R("City").ToString
        State = R("State").ToString
        PostalCode = R("PostalCode").ToString
        CountryCode = R("CountryCode").ToString
        Phone = R("Phone").ToString
        ccLast4 = R("ccLast4").ToString
        ccExpDt = R("ccExpDt").ToString
        ccID = R("cc").ToString
        CreditLocalSwipeFeeCost = Val(R("CreditLocalSwipeFeeCost").ToString)
        CreditInterSwipeFeeCost = Val(R("CreditInterSwipeFeeCost").ToString)
        DebitLocalSwipeFeeCost = Val(R("DebitLocalSwipeFeeCost").ToString)
        DebitInterSwiteFeeCost = Val(R("DebitInterSwiteFeeCost").ToString)
        CardKeyedFeeCost = Val(R("CardKeyedFeeCost").ToString)
        ApplePayLocalFeeCost = Val(R("ApplePayLocalFeeCost").ToString)
        ApplePayInterFeeCost = Val(R("ApplePayInterFeeCost").ToString)
        TransactionFeeCost = Val(R("TransactionFeeCost").ToString)
        MinMonthlyFeeCost = Val(R("MinMonthlyFeeCost").ToString)
        ChargeBackFeeCost = Val(R("ChargeBackFeeCost").ToString)
        RetrievalFeeCost = Val(R("RetrievalFeeCost").ToString)
        CreditLocalSwipeFeePartner = Val(R("CreditLocalSwipeFeePartner").ToString)
        CreditInterSwipeFeePartner = Val(R("CreditInterSwipeFeePartner").ToString)
        DebitLocalSwipeFeePartner = Val(R("DebitLocalSwipeFeePartner").ToString)
        DebitInterSwiteFeePartner = Val(R("DebitInterSwiteFeePartner").ToString)
        CardKeyedFeePartner = Val(R("CardKeyedFeePartner").ToString)
        ApplePayLocalFeePartner = Val(R("ApplePayLocalFeePartner").ToString)
        ApplePayInterFeePartner = Val(R("ApplePayInterFeePartner").ToString)
        TransactionFeePartner = Val(R("TransactionFeePartner").ToString)
        MinMonthlyFeePartner = Val(R("MinMonthlyFeePartner").ToString)
        ChargeBackFeePartner = Val(R("ChargeBackFeePartner").ToString)
        RetrievalFeePartner = Val(R("RetrievalFeePartner").ToString)
    End Sub
End Class
