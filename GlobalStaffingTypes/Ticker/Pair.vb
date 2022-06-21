Option Strict On

Namespace Ticker
    Public Class Pair
        Public Property Id As Integer
        Public Property Symbol As String

        Public Sub New(r As DataRow)
            Id = r.Field(Of Integer)("Id")
            Symbol = r.Field(Of String)("Symbol")
        End Sub

    End Class
End Namespace