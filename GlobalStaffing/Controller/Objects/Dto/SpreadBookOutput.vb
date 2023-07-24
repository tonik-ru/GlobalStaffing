Public Class SpreadBookOutput
    Public Property assets As List(Of SpreadBookCoin)
    Public Property history As List(Of SpreadBookEntry)
End Class

Public Class SpreadBookCoin
    Public Property coinCode As String
    Public Property coinAmount As Decimal
    Public Property fiatAmount As Decimal
End Class

Public Class SpreadBookEntry
    Inherits SpreadBookCoin
    Public Property createDate As DateTime
    Public Property type As Integer
End Class