Imports System.Runtime.CompilerServices

Public Interface IInvestPosition
    Property ID As Integer
    Property InvestID As Integer
    Property CoinCode As String
    Property Network As String
    Property Balance As Decimal
    Property Earned As Decimal
    Property UpdateDate As DateTime
    Function Save(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Integer
End Interface
