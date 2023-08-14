Public Class ObjectMapper
    Public Shared Function Stringify(obj As Object) As String
        Return Newtonsoft.Json.JsonConvert.SerializeObject(obj)
    End Function

    Public Shared Function RestoreFromString(Of T)(value As String) As T
        Return Newtonsoft.Json.JsonConvert.DeserializeObject(Of T)(value)
    End Function
End Class
