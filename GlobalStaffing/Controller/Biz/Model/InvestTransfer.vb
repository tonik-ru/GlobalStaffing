Imports System.Runtime.CompilerServices

Public Class InvestTransfer
    Implements IInvestTransfer

    Public Property ID As Integer Implements IInvestTransfer.ID

    Public Property Dt As Date Implements IInvestTransfer.Dt

    Public Property InvestID As Integer Implements IInvestTransfer.InvestID

    Public Property TransactionID As Integer Implements IInvestTransfer.TransactionID

    Public Property Direction As eInvestDirection Implements IInvestTransfer.Direction

    Public Property CoinCode As String Implements IInvestTransfer.CoinCode

    Public Property Network As String Implements IInvestTransfer.Network

    Public Property Amount As Decimal Implements IInvestTransfer.Amount

    Public Property AmountFiat As Decimal Implements IInvestTransfer.AmountFiat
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

    Public Function Save(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Integer Implements IInvestTransfer.Save
        Return SaveAsync(CallerFilename, CallerLineNum, CallerName).GetAwaiter().GetResult()
    End Function
    Public Async Function SaveAsync(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Threading.Tasks.Task(Of Integer)
        Dim DT = Await Biz.Services.ServiceFactory.GetInvestService().SaveInvestTransferLogAsync(Me, CallerFilename, CallerLineNum, CallerName).ConfigureAwait(False)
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