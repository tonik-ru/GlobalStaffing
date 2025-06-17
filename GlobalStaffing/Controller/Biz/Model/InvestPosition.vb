Imports System.Runtime.CompilerServices

Public Class InvestPosition
    Implements IInvestPosition

    Public Property ID As Integer Implements IInvestPosition.ID

    Public Property InvestID As Integer Implements IInvestPosition.InvestID

    Public Property CoinCode As String Implements IInvestPosition.CoinCode

    Public Property Network As String Implements IInvestPosition.Network

    Public Property Balance As Decimal Implements IInvestPosition.Balance

    Public Property Earned As Decimal Implements IInvestPosition.Earned

    Public Property UpdateDate As Date Implements IInvestPosition.UpdateDate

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

    Public Function Save(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Integer Implements IInvestPosition.Save
        Return SaveAsync(CallerFilename, CallerLineNum, CallerName).GetAwaiter().GetResult()
    End Function
    Public Async Function SaveAsync(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Threading.Tasks.Task(Of Integer)
        Dim DT = Await Biz.Services.ServiceFactory.GetInvestService().SaveInvestPositionAsync(Me, CallerFilename, CallerLineNum, CallerName).ConfigureAwait(False)
        If DT.Rows.Count = 0 Then
            Throw New Exception($"Saving InvestPosition the record not found, ID:{ID}")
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
