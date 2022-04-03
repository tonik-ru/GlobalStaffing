Public Class InvoiceCurrency
    Implements IComparer(Of InvoiceCurrency)
    Implements IComparer
    Implements IComparable

    Public Property coinCode As String
    Public Property network As String
    Public Property networkName As String
    Public Property expireInSeconds As Integer
    Public Property depositAddress As String
    Public Property amount As Decimal
    Public Property amountFormatted As Decimal
    Public Property amountFiat As Decimal
    Public Property amountFiatFormatted As String
    Public Property isDefault As Boolean

    Public Overrides Function ToString() As String
        Return coinCode & " " & " " & network & " - " & amountFormatted
    End Function

    Public Function Compare(x As InvoiceCurrency, y As InvoiceCurrency) As Integer Implements IComparer(Of InvoiceCurrency).Compare
        If x.isDefault AndAlso Not y.isDefault Then
            Return -1
        ElseIf Not x.isDefault AndAlso y.isDefault Then
            Return 1
        Else
            Return String.Compare(x.network, y.network)
        End If
    End Function

    Public Function Compare(x As Object, y As Object) As Integer Implements IComparer.Compare
        If CType(x, InvoiceCurrency).isDefault AndAlso Not CType(y, InvoiceCurrency).isDefault Then
            Return -1
        ElseIf Not CType(x, InvoiceCurrency).isDefault AndAlso CType(y, InvoiceCurrency).isDefault Then
            Return 1
        Else
            Return String.Compare(CType(x, InvoiceCurrency).network, CType(y, InvoiceCurrency).network)
        End If
    End Function

    Public Function CompareTo(obj As Object) As Integer Implements IComparable.CompareTo
        If Me.isDefault AndAlso Not CType(obj, InvoiceCurrency).isDefault Then
            Return -1
        ElseIf Not Me.isDefault AndAlso CType(obj, InvoiceCurrency).isDefault Then
            Return 1
        Else
            Return String.Compare(Me.network, CType(obj, InvoiceCurrency).network)
        End If
    End Function
End Class
