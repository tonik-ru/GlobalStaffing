Imports System.Runtime.CompilerServices

Public Class InvestBalance

    Public Property ID As Integer

    Public Property InvestID As Integer

    Public Property PrincipalBalanceCoin As Decimal

    Public Property PrincipalBalanceFiat As Decimal

    Public Property TotalDeposits As Decimal

    Public Property TotalDepositsFiat As Decimal

    Public Property TotalWithdrawals As Decimal

    Public Property TotalWithdrawalsFiat As Decimal

    Public Property PrincipalRunningBalanceCoin As Decimal

    Public Property PrincipalRunningBalanceFiat As Decimal

    Public Property EarnBalanceCoin As Decimal

    Public Property EarnBalanceFiat As Decimal

    Public Property CreateDate As Date

    Public Sub New()

    End Sub

    Public Sub New(R As DataRow)
        Init(R)
    End Sub
    Public Sub Init(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        InvestID = GlobalStaffing.Common.ConvertInteger(R("investID"))
        PrincipalBalanceCoin = GlobalStaffing.Common.ConvertDecimal(R("principalBalanceCoin"))
        PrincipalBalanceFiat = GlobalStaffing.Common.ConvertDecimal(R("principalBalanceFiat"))
        TotalDeposits = GlobalStaffing.Common.ConvertDecimal(R("deposits"))
        TotalDepositsFiat = GlobalStaffing.Common.ConvertDecimal(R("depositsFiat"))
        TotalWithdrawals = GlobalStaffing.Common.ConvertDecimal(R("withdrawals"))
        TotalWithdrawalsFiat = GlobalStaffing.Common.ConvertDecimal(R("withdrawalsFiat"))
        PrincipalRunningBalanceCoin = GlobalStaffing.Common.ConvertDecimal(R("principalRunningBalanceCoin"))
        PrincipalRunningBalanceFiat = GlobalStaffing.Common.ConvertDecimal(R("principalRunningBalanceFiat"))
        EarnBalanceCoin = GlobalStaffing.Common.ConvertDecimal(R("earnBalanceCoin"))
        EarnBalanceFiat = GlobalStaffing.Common.ConvertDecimal(R("earnBalanceFiat"))
        CreateDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
    End Sub

End Class
