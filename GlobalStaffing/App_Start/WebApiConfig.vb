Option Strict On
Imports System.Web.Http
Imports System.Web.Http.Cors
Imports System.Web.Http.ExceptionHandling
Imports GlobalStaffing.Controller.ErrorHandler

Public Module WebApiConfig
    Public Sub RegisterApiConfig(config As HttpConfiguration, RootPath As String)
        config.Services.Add(GetType(IExceptionLogger), New CommonExceptionLogger())
        config.Services.Replace(GetType(IExceptionHandler), New CommonExceptionHandler())

        Dim jsonData = IO.File.ReadAllText($"{RootPath}domains.json")
        Dim domains = Newtonsoft.Json.JsonConvert.DeserializeObject(Of List(Of Domain))(jsonData)

        'Dim domains As List(Of String) = New List(Of String) From {
        '    "http://localhost:3000",
        '    "https://localhost:44339",
        '    "http://localhost:44339",
        '    "http://10.0.2.2:5001",
        '    "http://127.0.0.1:5555",
        '    "http://localhost:5555",
        '    "https://globaltest.com",
        '    "http://localhost:5001"
        '}
        Dim allowedDomains = domains.Select(Function(x) x.domain).ToArray
        Dim cors = New EnableCorsAttribute(String.Join(",", allowedDomains), "*", "*")
        cors.SupportsCredentials = True
        config.EnableCors(cors)
    End Sub

    Public Class Domain
        Public Property id As Integer
        Public Property domain As String
        Public Property name As String
        Public Property api As String
        Public Property cf As String
    End Class
End Module


