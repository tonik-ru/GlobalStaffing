Imports System.Net.Http
Imports Microsoft.VisualBasic.ApplicationServices

Public Class AuthAttributeBase
    Inherits Attribute

    Public Enum eLevel
        Good = 0
        Suspicious = 1
        Bad = 2
        Rogue = 3
    End Enum

    Public Sub ProcessUnathorizedRequest(request As HttpRequestMessage, level As eLevel, methodName As String)
        Dim ipAddress As String
        Dim user As String
        Dim customer As String
        Try
            ipAddress = SessionBasket.CurrentVisitor.IPAddress
            customer = SessionBasket.CurrentVisitor.ActiveCustomer.Name
            user = SessionBasket.CurrentVisitor.User.Username
        Catch ex As Exception
            ipAddress = "no IP"
            user = "no User"
            customer = "no account"
        End Try
        IO.File.AppendAllText("c:\log\requests.txt", $"{Now.ToString }{vbTab}{level.ToString}{vbTab}{methodName}{vbTab}{ipAddress}{vbTab}{user}{vbTab}{customer}{vbCrLf }")

    End Sub
End Class
