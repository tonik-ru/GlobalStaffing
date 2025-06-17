Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Runtime.CompilerServices
Imports System.Threading.Tasks

Public Class Investment
    Implements IInvestment

    Public Property ID As Integer Implements IInvestment.ID

    Public Property CustomerID As Integer Implements IInvestment.CustomerID

    Public Property AppGroupID As Integer Implements IInvestment.AppGroupID

    Public Property ProviderID As Integer Implements IInvestment.ProviderID

    Public Property OfferID As Integer Implements IInvestment.OfferID

    Public Property ProviderAccountID As String Implements IInvestment.ProviderAccountID

    Public Property CreateDate As Date Implements IInvestment.CreateDate

    Public Property CreateBy As Integer Implements IInvestment.CreateBy

    Public Property Status As Integer Implements IInvestment.Status

    Public Sub New(R As DataRow)
        Init(R)
    End Sub
    Public Sub Init(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        CustomerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        AppGroupID = GlobalStaffing.Common.ConvertInteger(R("appGroupID"))
        ProviderID = GlobalStaffing.Common.ConvertInteger(R("providerID"))
        OfferID = GlobalStaffing.Common.ConvertInteger(R("offerID"))
        ProviderAccountID = GlobalStaffing.Common.ConvertString(R("providerAccountID"))
        CreateDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        CreateBy = GlobalStaffing.Common.ConvertInteger(R("createBy"))
        Status = GlobalStaffing.Common.ConvertInteger(R("status"))
    End Sub

    Public Function GetBalances(Optional fromDate As Date = #1/1/0001 12:00:00 AM#, Optional toDate As Date = #1/1/0001 12:00:00 AM#, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As IList(Of IInvestBalance) Implements IInvestment.GetBalanceLog
        Return GetBalancesAsync(fromDate, toDate, CallerFilename, CallerLineNum, CallerName).GetAwaiter().GetResult()
    End Function

    Public Async Function GetBalancesAsync(Optional fromDate As Date = #1/1/0001 12:00:00 AM#, Optional toDate As Date = #1/1/0001 12:00:00 AM#, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of IList(Of IInvestBalance))
        Return Await Biz.Services.ServiceFactory.GetInvestService().GetBalancesAsync(CustomerID, ID, fromDate, toDate, CallerFilename, CallerLineNum, CallerName).ConfigureAwait(False)
    End Function

    Public Function GetPositions(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As IList(Of IInvestPosition) Implements IInvestment.GetPositions
        Return GetPositionsAsync(CallerFilename, CallerLineNum, CallerName).GetAwaiter().GetResult()
    End Function

    Public Async Function GetPositionsAsync(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of IList(Of IInvestPosition))
        Return Await Biz.Services.ServiceFactory.GetInvestService().GetPositionsAsync(CustomerID, ID, CallerFilename, CallerLineNum, CallerName).ConfigureAwait(False)
    End Function

    Public Function GetTransferLog(Optional fromDate As Date = #1/1/0001 12:00:00 AM#, Optional toDate As Date = #1/1/0001 12:00:00 AM#, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As IList(Of IInvestTransfer) Implements IInvestment.GetTransferLog
        Return GetTransferLogAsync(fromDate, toDate, CallerFilename, CallerLineNum, CallerName).GetAwaiter().GetResult()
    End Function

    Public Async Function GetTransferLogAsync(Optional fromDate As Date = #1/1/0001 12:00:00 AM#, Optional toDate As Date = #1/1/0001 12:00:00 AM#, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of IList(Of IInvestTransfer))
        Return Await Biz.Services.ServiceFactory.GetInvestService().GetTransferLogAsync(CustomerID, ID, fromDate, toDate, CallerFilename, CallerLineNum, CallerName).ConfigureAwait(False)
    End Function

    Public Function Save(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Integer Implements IInvestment.Save
        Return SaveAsync(CallerFilename, CallerLineNum, CallerName).GetAwaiter().GetResult()
    End Function
    Public Async Function SaveAsync(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of Integer)
        Dim DT = Await Biz.Services.ServiceFactory.GetInvestService().SaveInvestmentAsync(Me, CallerFilename, CallerLineNum, CallerName).ConfigureAwait(False)
        If DT.Rows.Count = 0 Then
            Throw New Exception($"Saving Investment the record not found, ID:{ID}")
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
