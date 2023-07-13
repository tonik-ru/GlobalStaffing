Option Strict On

Public Class ReserveRule
    Public Sub New()

    End Sub

    Public Sub New(R As DataRow)
        Id = Common.ConvertInteger(R("Id"))
        ReserveId = Common.ConvertInteger(R("ReserveId"))
        CoinCode = Common.ConvertString(R("CoinCode"))
        Network = Common.ConvertString(R("Network"))
        TargetBalanceCoin = Common.ConvertDecimal(R("TargetBalanceCoin"))
        Source = CType(If(Common.ConvertInteger(R("source")) = 0, 1, Common.ConvertInteger(R("source"))), eReserveRuleSource)
        DestinationProfileId = R.Field(Of Integer?)("destinationProfileId")

        ConsolidationRules.AddRange(R.GetChildRows("ConsolidationRules").Select(Function(x) New ReserveConsolidationRule(x)))
    End Sub

    Public Property Id As Integer
    Public Property ReserveId As Integer
    Public Property CoinCode As String
    Public Property Network As String
    Public Property TargetBalanceCoin As Decimal
    Public Property Source As eReserveRuleSource
    Public Property DestinationProfileId As Integer?

    Public Property ConsolidationRules As New List(Of ReserveConsolidationRule)
End Class
