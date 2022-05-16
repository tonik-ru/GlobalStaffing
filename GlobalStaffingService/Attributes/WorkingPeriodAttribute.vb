<AttributeUsage(AttributeTargets.Class)>
Public Class WorkingPeriodAttribute
    Inherits Attribute

    Public ReadOnly Property Period As Long
    Public ReadOnly Property maxRunTime As TimeSpan

    Public Sub New(seconds As Double, Optional maxRunTime As Double = 180)
        Me.Period = CLng(Stopwatch.Frequency * seconds)
        Me.maxRunTime = TimeSpan.FromSeconds(maxRunTime)
    End Sub
End Class
