Public Class FeeAmount
    Public Amount As Decimal
    Public Type As eFeeType

    Public Sub Add(Amount As FeeAmount)
        If Me.Type = eFeeType.None Then
            Me.Type = Amount.Type
        End If

        Me.Amount += Amount.Amount
    End Sub
End Class
