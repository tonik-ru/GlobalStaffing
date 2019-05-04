Imports Soss.Client

<Serializable()>
Public Class SessionBasket
    Const CacheName As String = "globalStaffing"
    Const visitorCacheHours As Integer = 12

    Public Shared Function CurrentVisitor() As Visitor
        Dim V As Visitor = Visitor

        If V.IsDirty Then
            Visitor = V
        End If

        Return V
    End Function

    Public Shared Property WaitingURL() As String
        Get
            Dim _waitingURL As String = CType(Web.HttpContext.Current.Items("_waitingURL"), String)

            If _waitingURL <> "" Then
                Return _waitingURL
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Try
                Dim Context As Web.HttpContext = Web.HttpContext.Current
                Dim sessionID As String = Context.Session.SessionID
                _waitingURL = cache("url" & sessionID).ToString
            Catch ex As Exception
                Return ""
            End Try

            Web.HttpContext.Current.Items("_waitingURL") = _waitingURL
            Return _waitingURL
        End Get
        Set(ByVal value As String)
            Dim Context As Web.HttpContext = Web.HttpContext.Current
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim sessionID As String = Context.Session.SessionID

            If value IsNot Nothing AndAlso value <> "" Then
                cache.Insert("url" & sessionID, value, New CreatePolicy(60, True), True, False)
            Else
                If cache.Contains("url" & sessionID) Then
                    cache.Remove("url" & sessionID)
                End If
            End If
            Web.HttpContext.Current.Items("_waitingURL") = value
        End Set
    End Property

    Public Shared Property Visitor() As Visitor
        Get
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            Dim Context As Web.HttpContext = Web.HttpContext.Current
            Dim sessionID As String = Context.Session.SessionID

            If Context.Items.Contains("vistor" & sessionID) Then
                Return CType(Context.Items("vistor" & sessionID), Visitor)
            End If

            Dim V As Visitor = CType(cache("vistor" & sessionID), Visitor)

            If V Is Nothing Then
                'check cookies for old session ID
                Dim C As Web.HttpCookie = Context.Request.Cookies("visitorSession")
                If C IsNot Nothing Then
                    Dim recDt As DateTime
                    Try
                        recDt = CDate(C.Item("rec"))
                    Catch ex As Exception
                        recDt = DateTime.MinValue
                    End Try

                    If recDt.AddHours(visitorCacheHours) > Now Then
                        V = CType(cache("vistor" & C.Item("s")), Visitor)
                    End If

                    If C.Item("s") <> sessionID Then
                        cache.Remove("vistor" & C.Item("s"))
                        If V IsNot Nothing Then
                            V.SessionID = sessionID
                            V.IsDirty = True
                        End If
                    End If
                End If
            End If

            If V Is Nothing Then
                V = New Visitor()

                If String.IsNullOrEmpty(Context.Request.ServerVariables("HTTP_REFERER")) = False Then
                    V.CameFrom = Context.Request.ServerVariables("HTTP_REFERER")
                Else
                    V.CameFrom = ""
                End If
                V.CameTo = Context.Request.QueryString.ToString
            End If

            Context.Items("vistor" & sessionID) = V
            Return V
        End Get
        Set(ByVal value As Visitor)
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim Context As Web.HttpContext = Web.HttpContext.Current
            Dim sessionID As String = Context.Session.SessionID

            If value IsNot Nothing Then
                If value.IsDirty Then
                    value.IsDirty = False

                    If value.IsLoggedIn Then
                        Dim C As Web.HttpCookie = Context.Request.Cookies("visitorSession")
                        If C Is Nothing OrElse C.Item("rec") Is Nothing Then
                            C = New Web.HttpCookie("visitorSession")
                            C.Item("rec") = Now.ToString
                            C.Item("s") = sessionID
                            C.Expires = Now.AddHours(visitorCacheHours)
                            Context.Response.Cookies.Add(C)
                        Else
                            C.Item("rec") = Now.ToString
                            C.Item("s") = sessionID
                            C.Expires = Now.AddHours(visitorCacheHours)
                            Try
                                Context.Response.Cookies.Remove("visitorSession")
                            Catch ex As Exception
                            End Try
                            Context.Response.Cookies.Add(C)
                        End If
                    Else
                        Try
                            Context.Response.Cookies.Remove("visitorSession")
                        Catch ex As Exception
                        End Try
                        Context.Response.Cookies("visitorSession").Expires = Now.AddDays(-1)
                    End If
                    If value.IsLoggedIn Then
                        cache.Insert("vistor" & sessionID, value, New CreatePolicy(visitorCacheHours * 60, False, ObjectPreemptionPriority.NotRemovable, Nothing, True), True, False)
                    Else
                        cache.Insert("vistor" & sessionID, value, New CreatePolicy(45, False, ObjectPreemptionPriority.NotRemovable, Nothing, True), True, False)
                    End If
                End If
            Else
                If cache.Contains("vistor" & sessionID) Then
                    cache.Remove("vistor" & sessionID)
                End If
                Try
                    Context.Response.Cookies.Remove("visitorSession")
                Catch ex As Exception
                End Try
                Context.Response.Cookies("visitorSession").Expires = Now.AddDays(-1)
            End If

            Context.Items("vistor" & sessionID) = value
        End Set
    End Property


End Class
