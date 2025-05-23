Imports System.IO
Imports System.Net.Http
Imports System.Threading
Imports System.Web.Http.Filters
Imports System.Web.Http.Results
Imports System.Windows.Input
Imports GlobalStaffing.Core.CacheManager
Imports Microsoft.VisualBasic.ApplicationServices
Imports Org.BouncyCastle.Utilities
Imports Soss.Client

Public Class AuthAttributeBase
    Inherits Attribute

    Public Enum eLevel
        Good = 0
        Suspicious = 1
        Bad = 2
        Rogue = 3
    End Enum

    Public Function ProcessUnathorizedRequest(context As HttpAuthenticationContext, level As eLevel, methodName As String) As Boolean
        Dim ipAddress As String
        Dim user As String = "no user"
        Dim customer As String = "no account"
        Dim origin As String
        Dim agent As String
        Dim ret As Boolean = True
        Try
            ipAddress = SessionBasket.CurrentVisitor.IPAddress
            If String.IsNullOrEmpty(ipAddress) Then
                context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(System.Net.HttpStatusCode.NotFound, "Invalid Header"))
                ret = False
            Else
                If SessionBasket.CurrentVisitor IsNot Nothing Then
                    If SessionBasket.CurrentVisitor.isActiveCustomerReady Then
                        customer = SessionBasket.CurrentVisitor.ActiveCustomer.Name
                    End If
                    If SessionBasket.CurrentVisitor.User IsNot Nothing Then
                        user = SessionBasket.CurrentVisitor.User.Username
                    End If
                End If
            End If
        Catch ex As Exception
            ipAddress = Web.HttpContext.Current.Request.ServerVariables("HTTP_CF_CONNECTING_IP")
            If String.IsNullOrEmpty(ipAddress) Then
                ipAddress = Web.HttpContext.Current.Request.ServerVariables("HTTP_X_FORWARDED_FOR")
                If String.IsNullOrEmpty(ipAddress) Then
                    ipAddress = Web.HttpContext.Current.Request.ServerVariables("REMOTE_ADDR")
                End If
            End If

            If String.IsNullOrEmpty(ipAddress) Then
                context.ErrorResult = New ResponseMessageResult(context.Request.CreateErrorResponse(System.Net.HttpStatusCode.NotFound, "Invalid Header"))
                ret = False
            End If
        End Try

        If ret AndAlso level = eLevel.Suspicious Then
            Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
            Dim key = $"suspect{ipAddress}"
            Dim lock = $"lock-{key}"
            cache.UseLock(lock, 2, 500)
            Dim hits = TryCast(cache.Retrieve(key, False), List(Of DateTime))
            If hits Is Nothing Then
                hits = New List(Of DateTime)
            Else
                hits = hits.TakeWhile(Function(x) x.AddMinutes(20) > Now).ToList
            End If
            hits.Add(Now)
            cache.Insert(key, hits, New CreatePolicy(60, True), True, False)
            cache.Remove(lock)

            If hits.Count > 10 Then
                level = eLevel.Bad
            End If
        End If

        If level = eLevel.Bad OrElse level = eLevel.Rogue Then
            SessionBasket.SetIPBlock(ipAddress, 1000, $"access level {level},{Now} [{methodName}]")
        End If

        If ret OrElse level > eLevel.Good Then
            If Web.HttpContext.Current.Request.Headers("referrer") <> "" Then
                origin = Web.HttpContext.Current.Request.Headers("referrer")
            Else
                origin = Web.HttpContext.Current.Request.ServerVariables("HTTP_ORIGIN")
            End If
            agent = Web.HttpContext.Current.Request.UserAgent

            'remove bad code
            Dim log = $"{Now.ToString }{vbTab}{level.ToString}{vbTab}{methodName}{vbTab}{ipAddress}{vbTab}{user}{vbTab}{customer}{vbTab}{origin}{vbTab}{GetPayload()}{vbTab}{agent}{vbCrLf }"
            For i = 1 To 3
                Try
                    System.IO.File.AppendAllText($"c:\log\requests-{DateTime.Now:yyyy-MM-dd}.txt", log)
                    Exit For
                Catch ex As Exception
                    Thread.Sleep(100)
                End Try
            Next
        End If

        Return ret
    End Function

    Private Function GetPayload() As String
        Dim reader = New StreamReader(HttpContext.Current.Request.InputStream)
        reader.BaseStream.Seek(0, SeekOrigin.Begin)
        Dim payload = reader.ReadToEnd
        Return payload
    End Function
End Class
