Imports System.Data.SqlClient

<Serializable()>
Public Class MerchantSettings
    Public CustomerID As Integer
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
    Public ccExpDt As DateTime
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
        ccExpDt = Common.ConvertDate(R("ccExpDt"))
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

    Public Function Save(CN As SqlConnection) As Boolean
        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@customerID", CustomerID))
        params.Add(New SqlParameter("@refundPaySteps", RefundPaySteps))
        params.Add(New SqlParameter("@feePaySteps", FeePaySteps))
        params.Add(New SqlParameter("@chargeBackPaySteps", ChargeBackPaySteps))
        params.Add(New SqlParameter("@minReserveD", MinReserveD))
        params.Add(New SqlParameter("@minReserveP", MinReserveP))
        params.Add(New SqlParameter("@daysHold", DaysHold))
        params.Add(New SqlParameter("@creditLocalSwipeFee", CreditLocalSwipeFee))
        params.Add(New SqlParameter("@creditInterSwipeFee", CreditInterSwipeFee))
        params.Add(New SqlParameter("@debitLocalSwipeFee", DebitLocalSwipeFee))
        params.Add(New SqlParameter("@debitInterSwiteFee", DebitInterSwiteFee))
        params.Add(New SqlParameter("@cardKeyedFee", CardKeyedFee))
        params.Add(New SqlParameter("@applePayLocalFee", ApplePayLocalFee))
        params.Add(New SqlParameter("@applePayInterFee", ApplePayInterFee))
        params.Add(New SqlParameter("@transactionFee", TransactionFee))
        params.Add(New SqlParameter("@minMonthlyFee", MinMonthlyFee))
        params.Add(New SqlParameter("@chargeBackFee", ChargeBackFee))
        params.Add(New SqlParameter("@retrievalFee", RetrievalFee))
        params.Add(New SqlParameter("@firstName", FirstName))
        params.Add(New SqlParameter("@lastName", LastName))
        params.Add(New SqlParameter("@address1", Address1))
        params.Add(New SqlParameter("@address2", Address2))
        params.Add(New SqlParameter("@city", City))
        params.Add(New SqlParameter("@state", State))
        params.Add(New SqlParameter("@postalCode", PostalCode))
        params.Add(New SqlParameter("@countryCode", CountryCode))
        params.Add(New SqlParameter("@phone", Phone))
        params.Add(New SqlParameter("@ccLast4", ccLast4))
        If ccExpDt > #1/1/2000# Then params.Add(New SqlParameter("@ccExpDt", ccExpDt))
        params.Add(New SqlParameter("@cc", ccID))
        params.Add(New SqlParameter("@creditLocalSwipeFeeCost", CreditLocalSwipeFeeCost))
        params.Add(New SqlParameter("@creditInterSwipeFeeCost", CreditInterSwipeFeeCost))
        params.Add(New SqlParameter("@debitLocalSwipeFeeCost", DebitLocalSwipeFeeCost))
        params.Add(New SqlParameter("@debitInterSwiteFeeCost", DebitInterSwiteFeeCost))
        params.Add(New SqlParameter("@cardKeyedFeeCost", CardKeyedFeeCost))
        params.Add(New SqlParameter("@applePayLocalFeeCost", ApplePayLocalFeeCost))
        params.Add(New SqlParameter("@applePayInterFeeCost", ApplePayInterFeeCost))
        params.Add(New SqlParameter("@transactionFeeCost", TransactionFeeCost))
        params.Add(New SqlParameter("@minMonthlyFeeCost", MinMonthlyFeeCost))
        params.Add(New SqlParameter("@chargeBackFeeCost", ChargeBackFeeCost))
        params.Add(New SqlParameter("@retrievalFeeCost", RetrievalFeeCost))
        params.Add(New SqlParameter("@creditLocalSwipeFeePartner", CreditLocalSwipeFeePartner))
        params.Add(New SqlParameter("@creditInterSwipeFeePartner", CreditInterSwipeFeePartner))
        params.Add(New SqlParameter("@debitLocalSwipeFeePartner", DebitLocalSwipeFeePartner))
        params.Add(New SqlParameter("@debitInterSwiteFeePartner", DebitInterSwiteFeePartner))
        params.Add(New SqlParameter("@cardKeyedFeePartner", CardKeyedFeePartner))
        params.Add(New SqlParameter("@applePayLocalFeePartner", ApplePayLocalFeePartner))
        params.Add(New SqlParameter("@applePayInterFeePartner", ApplePayInterFeePartner))
        params.Add(New SqlParameter("@transactionFeePartner", TransactionFeePartner))
        params.Add(New SqlParameter("@minMonthlyFeePartner", MinMonthlyFeePartner))
        params.Add(New SqlParameter("@chargeBackFeePartner", ChargeBackFeePartner))
        params.Add(New SqlParameter("@retrievalFeePartner", RetrievalFeePartner))

        Dim DT = DB.ExecuteDT(CN, "spSaveMerchatSettings", params.ToArray)

        Return True
    End Function
End Class
