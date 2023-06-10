Public Interface ILogger
    Sub Info(where As String, err As String)
    Sub Info(where As String, err As String, id As String)
End Interface
