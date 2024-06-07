Public Interface ILogger
    Sub Info(where As String, err As String, Optional skipTelegram As Boolean = False)
    Sub Info(where As String, err As String, id As String, Optional skipTelegram As Boolean = False)
End Interface
