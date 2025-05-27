Public Class AccountsInput
    Public Property includeBalance As eChoice


    Public Property pinned As eChoice
    Public Property exposure As eChoice
    Public Property ownership As eChoice
    Public Property coins As List(Of String)
    Public Property balanceOperator As Integer  ' 1-<  2->  3-=
    Public Property balanceAmount As Decimal
    Public Property accountIDs As List(Of Integer)
End Class
