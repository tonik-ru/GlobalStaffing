Option Strict On

Public Class ReserveConsolidationRule
    Public Sub New()

    End Sub

    Public Sub New(R As DataRow)
        Id = Common.ConvertInteger(R("Id"))
        CustomerReserveRuleId = Common.ConvertInteger(R("CustomerReserveRuleId"))
        BalancePercent = Common.ConvertNumeric(R("BalancePercent"))
        GasPricePercent = Common.ConvertNumeric(R("GasPricePercent"))
        MinAmountCoin = Common.ConvertNumeric(R("MinAmountCoin"))
        ConditionType = CType(Common.ConvertNumeric(R("ConditionType")), eConsolidationConditionType)
    End Sub


    Public Property Id As Integer
    Public Property CustomerReserveRuleId As Integer
    Public Property BalancePercent As Double
    Public Property GasPricePercent As Double
    Public Property MinAmountCoin As Double
    Public Property ConditionType As eConsolidationConditionType
End Class
