Imports System.Runtime.CompilerServices

Public Class InvestBalance
    Implements IInvestBalance

    Public Property ID As Integer Implements IInvestBalance.ID

    Public Property InvestID As Integer Implements IInvestBalance.InvestID

    Public Property PrincipalBalanceCoin As Decimal Implements IInvestBalance.PrincipalBalanceCoin

    Public Property PrincipalBalanceFiat As Decimal Implements IInvestBalance.PrincipalBalanceFiat

    Public Property PrincipalRunningBalanceCoin As Decimal Implements IInvestBalance.PrincipalRunningBalanceCoin

    Public Property PrincipalRunningBalanceFiat As Decimal Implements IInvestBalance.PrincipalRunningBalanceFiat

    Public Property EarnBalanceCoin As Decimal Implements IInvestBalance.EarnBalanceCoin

    Public Property EarnBalanceFiat As Decimal Implements IInvestBalance.EarnBalanceFiat

    Public Property CreateDate As Date Implements IInvestBalance.CreateDate

    Public Sub New(R As DataRow)
        Init(R)
    End Sub
    Public Sub Init(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        InvestID = GlobalStaffing.Common.ConvertInteger(R("investID"))
        PrincipalBalanceCoin = GlobalStaffing.Common.ConvertDecimal(R("principalBalanceCoin"))
        PrincipalBalanceFiat = GlobalStaffing.Common.ConvertDecimal(R("principalBalanceFiat"))
        PrincipalRunningBalanceCoin = GlobalStaffing.Common.ConvertDecimal(R("principalRunningBalanceCoin"))
        PrincipalRunningBalanceFiat = GlobalStaffing.Common.ConvertDecimal(R("principalRunningBalanceFiat"))
        EarnBalanceCoin = GlobalStaffing.Common.ConvertDecimal(R("earnBalanceCoin"))
        EarnBalanceFiat = GlobalStaffing.Common.ConvertDecimal(R("earnBalanceFiat"))
        CreateDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
    End Sub

    Public Function Save(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Integer Implements IInvestBalance.Save
        Return SaveAsync(CallerFilename, CallerLineNum, CallerName).GetAwaiter().GetResult()
    End Function
    Public Async Function SaveAsync(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Threading.Tasks.Task(Of Integer)
        Dim DT = Await Biz.Services.ServiceFactory.GetInvestService().SaveInvestBalanceAsync(Me, CallerFilename, CallerLineNum, CallerName).ConfigureAwait(False)
        If DT.Rows.Count = 0 Then
            Throw New Exception($"Saving InvestBalance the record not found, ID:{ID}")
        End If
        Dim newID = CInt(DT(0)("id"))
        If ID <> newID Then
            ID = newID          ' new record saved
        Else
            Init(DT(0))         ' existing record updated  - sync existing DB data to memory
        End If
        Return newID
    End Function
End Class
