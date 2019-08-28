<AttributeUsage(AttributeTargets.Class)>
Public Class DailyStartTimeAttribute
    Inherits Attribute

    Public startTime As TimeSpan

    Public Sub New(startTime As String)
        Me.startTime = DateTime.Parse(startTime, Globalization.CultureInfo.GetCultureInfo("en-US")).TimeOfDay
    End Sub
End Class
