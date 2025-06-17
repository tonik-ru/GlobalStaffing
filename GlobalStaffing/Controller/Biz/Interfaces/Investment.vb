Imports System.Runtime.CompilerServices

Public Interface IInvestment
	Property ID As Integer
	Property CustomerID As Integer
	Property AppGroupID As Integer
	Property ProviderID As Integer
	Property OfferID As Integer
	Property ProviderAccountID As String
	Property CreateDate As DateTime
	Property CreateBy As Integer
	Property Status As Integer
	Function Save(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Integer
	Function GetBalanceLog(Optional fromDate As DateTime = Nothing, Optional toDate As DateTime = Nothing, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As IList(Of IInvestBalance)
	Function GetPositions(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As IList(Of IInvestPosition)
	Function GetTransferLog(Optional fromDate As DateTime = Nothing, Optional toDate As DateTime = Nothing, <CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As IList(Of IInvestTransfer)
End Interface
