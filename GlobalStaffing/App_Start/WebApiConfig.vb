Option Strict On
Imports System.Web.Http
Imports System.Web.Http.Cors
Imports System.Web.Http.ExceptionHandling
Imports GlobalStaffing.Controller.ErrorHandler

Public Module WebApiConfig
    Public Sub RegisterApiConfig(config As HttpConfiguration)
        config.Services.Add(GetType(IExceptionLogger), New CommonExceptionLogger())
        config.Services.Replace(GetType(IExceptionHandler), New CommonExceptionHandler())

        Dim cors = New EnableCorsAttribute("http://localhost:3000,https://localhost:44339,http://localhost:44339,http://10.0.2.2:5001,http://127.0.0.1:5555,http://localhost:5555,http://localhost:5001,https://www.globaltest.com,http://www.globaltest.com", "*", "*")
        cors.SupportsCredentials = True
        config.EnableCors(cors)
    End Sub
End Module
