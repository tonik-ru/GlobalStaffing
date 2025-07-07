Imports System.Runtime.CompilerServices

Public Class InvestPosition

    Public Property ID As Integer

    Public Property InvestID As Integer

    Public Property CoinCode As String

    Public Property Network As String

    Public Property Balance As Decimal

    Public Property Earned As Decimal

    Public Property UpdateDate As Date

    Public Sub New()

    End Sub

    Public Sub New(R As DataRow)
        Init(R)
    End Sub
    Public Sub Init(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        InvestID = GlobalStaffing.Common.ConvertInteger(R("investID"))
        CoinCode = GlobalStaffing.Common.ConvertString(R("coinCode"))
        Network = GlobalStaffing.Common.ConvertString(R("network"))
        Balance = GlobalStaffing.Common.ConvertDecimal(R("balance"))
        Earned = GlobalStaffing.Common.ConvertDecimal(R("earned"))
        UpdateDate = GlobalStaffing.Common.ConvertDate(R("updateDate"))
    End Sub

End Class
