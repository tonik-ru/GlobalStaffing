<AttributeUsage(AttributeTargets.Class)>
Public Class WorkingPeriodAttribute
    Inherits Attribute

    Public ReadOnly Property Period As Long

    Public Sub New(seconds As Double)
        Me.Period = CLng(Stopwatch.Frequency * seconds)
    End Sub
End Class
