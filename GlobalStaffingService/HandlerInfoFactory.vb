Imports GlobalStaffingService.Model

Public Class HandlerInfoFactory
    Public Shared Function CreateHandlerInfo(t As Type) As HandlerInfo
        Dim maxRunTime = TimeSpan.FromSeconds(180)
        Dim period As Long = (Stopwatch.Frequency * 15L)
        Dim startTime As TimeSpan? = Nothing

        Dim strtTimeArray As DailyStartTimeAttribute() = t.GetCustomAttributes(GetType(DailyStartTimeAttribute), True)
        If strtTimeArray.Length > 0 Then
            maxRunTime = strtTimeArray(0).maxRunTime
            startTime = strtTimeArray(0).startTime
        Else
            Dim attrArray As WorkingPeriodAttribute() = t.GetCustomAttributes(GetType(WorkingPeriodAttribute), True)
            If attrArray.Length > 0 Then
                maxRunTime = attrArray(0).maxRunTime
                period = attrArray(0).Period
            End If
        End If

        Dim hi = New HandlerInfo With {.Type = t, .MaxRunTime = maxRunTime, .Period = period, .DailyStartTime = startTime}

        Return hi
    End Function

End Class
