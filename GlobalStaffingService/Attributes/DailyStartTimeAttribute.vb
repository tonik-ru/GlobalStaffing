<AttributeUsage(AttributeTargets.Class)>
Public Class DailyStartTimeAttribute
    Inherits Attribute

    Public startTime As TimeSpan
    Public ReadOnly Property maxRunTime As TimeSpan

    Public Sub New(startTime As String, Optional maxRunTime As Double = 180)
        Me.startTime = DateTime.Parse(startTime, Globalization.CultureInfo.GetCultureInfo("en-US")).TimeOfDay
        Me.maxRunTime = TimeSpan.FromSeconds(maxRunTime)
    End Sub
End Class
