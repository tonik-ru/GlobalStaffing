Imports GlobalStaffing

Public Class FeeInfo
    Implements IComparable
    Implements IComparable(Of FeeInfo)

    Public Property SendingFee As Decimal
    Public Property ReceivingFee As Decimal
    Public Property Type As eFeeType
    Public Property Network As String
    Public Property toAddress As String

    Public Property FiatSendingFee As Decimal
    Public Property FiatReceivingFee As Decimal

    Public Property Choosen As Boolean
    Public Property FeeDetails As SortedDictionary(Of String, Decimal)

    Public Property InputAmount As Decimal
    Public Property OutputAmount As Decimal

    Public Function CompareTo(obj As Object) As Integer Implements IComparable.CompareTo
        Return CompareTo(DirectCast(obj, FeeInfo))
    End Function

    Public Function CompareTo(other As FeeInfo) As Integer Implements IComparable(Of FeeInfo).CompareTo
        If Me.Choosen AndAlso other.Choosen = False Then
            Return -1
        ElseIf Me.Choosen = False AndAlso other.Choosen Then
            Return 1
        ElseIf FiatSendingFee + FiatReceivingFee < other.FiatSendingFee + other.FiatReceivingFee Then
            Return -1
        ElseIf FiatSendingFee + FiatReceivingFee > other.FiatSendingFee + other.FiatReceivingFee Then
            Return 1
        Else
            Return String.Compare(Me.Network, other.Network)
        End If
    End Function
End Class
