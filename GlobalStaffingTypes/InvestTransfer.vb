Imports System.Runtime.CompilerServices

Public Class InvestTransfer

    Public Property ID As Integer

    Public Property Dt As Date

    Public Property InvestID As Integer

    Public Property TransactionID As Integer

    Public Property Direction As eInvestDirection

    Public Property CoinCode As String

    Public Property Network As String

    Public Property Amount As Decimal

    Public Property AmountFiat As Decimal
    Public Sub New()

    End Sub
    Public Sub New(R As DataRow)
        Init(R)
    End Sub
    Public Sub Init(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        Dt = GlobalStaffing.Common.ConvertDate(R("dt"))
        InvestID = GlobalStaffing.Common.ConvertInteger(R("investID"))
        TransactionID = GlobalStaffing.Common.ConvertInteger(R("transactionID"))
        Direction = GlobalStaffing.Common.ConvertByte(R("direction"))
        CoinCode = GlobalStaffing.Common.ConvertString(R("coinCode"))
        Network = GlobalStaffing.Common.ConvertString(R("network"))
        Amount = GlobalStaffing.Common.ConvertDecimal(R("amount"))
        AmountFiat = GlobalStaffing.Common.ConvertDecimal(R("amountFiat"))
    End Sub

End Class

Public Enum eInvestDirection As Byte
    Deposit = 1
    Withdrowal = 2
End Enum