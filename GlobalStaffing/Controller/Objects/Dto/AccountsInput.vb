Public Class AccountsInput
    Public Property all As Boolean
    Public Property dashboard As Boolean


    Public Property pinned As eChoice
    Public Property exposure As eChoice
    Public Property ownership As eChoice
    Public Property coins As List(Of String)
    Public Property balanceOperator As Integer  ' 1-<  2->  3-=
    Public Property balanceAmount As Decimal
End Class
