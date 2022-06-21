Option Strict On

Namespace Ticker
    Public Class CandleInfo
        Public Property PairId As Integer
        Public Property Symbol As String
        Public Property MaxDate As DateTime?

        Public Sub New(r As DataRow)
            PairId = r.Field(Of Integer)("PairId")
            Symbol = r.Field(Of String)("Symbol")
            MaxDate = r.Field(Of DateTime?)("MaxDate")
        End Sub
    End Class
End Namespace