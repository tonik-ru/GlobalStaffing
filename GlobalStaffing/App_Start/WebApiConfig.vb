Option Strict On
Imports System.Web.Http
Imports System.Web.Http.Cors
Imports System.Web.Http.ExceptionHandling
Imports GlobalStaffing.Controller.ErrorHandler

Public Module WebApiConfig
    Public Sub RegisterApiConfig(config As HttpConfiguration)
        config.Services.Add(GetType(IExceptionLogger), New CommonExceptionLogger())
        config.Services.Replace(GetType(IExceptionHandler), New CommonExceptionHandler())

        Dim allowedDomains As List(Of String) = New List(Of String) From {
            "http://localhost:3000",
            "https://localhost:44339",
            "http://localhost:44339",
            "http://10.0.2.2:5001",
            "http://127.0.0.1:5555",
            "http://localhost:5555",
            "http://localhost:5001",
            "https://www.globaltest.com",
            "http://www.globaltest.com",
            "https://www.zephyrmining.com",
            "https://account.chimpion.io",
            "https://portal.globalstaffing.io",
            "https://admin.wattumone.com",
            "https://www.ezblockchainapp.com",
            "https://www.adblockchainaccount.com",
            "https://www.hashswaps.com",
            "https://www.coretechminingapp.com",
            "https://dashboard.mintingdome.com",
            "https://api.mintingdome.com"
        }

        Dim cors = New EnableCorsAttribute(String.Join(",", allowedDomains.ToArray()), "*", "*")
        cors.SupportsCredentials = True
        config.EnableCors(cors)
    End Sub
End Module
