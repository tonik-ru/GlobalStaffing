Option Strict On
Imports System.Web.Http
Imports System.Web.Http.ExceptionHandling
Imports GlobalStaffing.Controller.ErrorHandler

Public Module WebApiConfig
    Public Sub RegisterApiConfig(config As HttpConfiguration)
        config.Services.Add(GetType(IExceptionLogger), New CommonExceptionLogger())
        config.Services.Replace(GetType(IExceptionHandler), New CommonExceptionHandler())
    End Sub
End Module
