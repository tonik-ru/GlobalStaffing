Imports System.Data.SqlClient
Imports System.Net
Imports System.Net.Http
Imports Asana.Api.Models.DTO
Imports Soss.Client

Public Class restTickets
    Private Shared sceProjectID As Integer = 1  'support
    Private Shared sceUrl As String = "https://api.shoppingcartelite.com/master/api/sceapi/"
    Private Shared zammadAccessURL As String = "https://zammad-prod.wattum.pro"
    Private Shared zammadAccessKey As String = "HFoItCTq8quBfJ3dmYI5ygSVuiNZzdxG35Y6Fu95t4GKriKKjG-QoDGYSWCLuxLX"
    'Private Shared zammadAccessURL As String = "https://zammad-staging.wattum.pro"
    'Private Shared zammadAccessKey As String = "zuCfVdwEkF0eArSGmunTa7Q_l0t_AUQfq58kgD85PdQ"

    Private Shared Function sceClient() As WebClient
        'shoppingcartelite - import/update customers
        'Dim apiKey As String = "p3xopepgzeqyflnmhh4z4t"
        'Dim apiSecret As String = "gqukmdxb5gr3l4bnikwnum"
        'Dim apiAccess As String = "/orfCtSZa9I9KIx8YrjObeNcIGcsXDPaMRvhC/SmNmA="

        'bba
        Dim apiKey As String = "braioy13roneyrqof4ia0e"
        Dim apiSecret As String = "ixi4ccqaxjptj3px35dhew"
        Dim apiAccess As String = "nDTl2TBReoZkgLLbwctMbQ=="

        'local cart
        'Dim apiKey As String = "2white5av1udyejpu3b1ro"
        'Dim apiSecret As String = "epffpfnk15hfjsak1fqz43"
        'Dim apiAccess As String = "AkEyTozRJ8D7SQ+HXNoWpg=="

        Dim wc As New WebClient()
        wc.Headers.Add("sce-auth", apiKey & ":" & apiAccess & ":" & apiSecret & ":")
        wc.Headers(HttpRequestHeader.ContentType) = "application/json"

        Return wc
    End Function

    Public Shared Function GetTicketBoards(Request As HttpRequestMessage) As HttpResponseMessage
        Dim DS As DataSet

        Dim key As String = "ticketBoards"
        Dim cache As NamedCache = CacheFactory.GetCache(SessionBasket.CacheName)
        DS = TryCast(cache.Retrieve(key, False), DataSet)

        If DS Is Nothing Then
            Try
                Dim r2 = sceClient.UploadString(sceUrl & "GetTicketServiceBoards", "")
                DS = Newtonsoft.Json.JsonConvert.DeserializeObject(r2, GetType(DataSet))

                'relationships were lost :(
                DS.Relations.Add(New DataRelation("Tasks", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("serviceBoardID")))
                DS.Relations.Add(New DataRelation("Users", DS.Tables(0).Columns("id"), DS.Tables(2).Columns("serviceBoardID")))
            Catch ex As WebException
                Dim errText = New IO.StreamReader(ex.Response.GetResponseStream()).ReadToEnd()
                Throw New Exception(errText)
            End Try

            Dim DT = DS.Tables.Add("zammad")
            DT.Columns.Add(New DataColumn("id", GetType(Integer)))
            DT.Columns.Add(New DataColumn("name", GetType(String)))
            DT.Columns.Add(New DataColumn("note", GetType(String)))
            Dim zammadAccess = Zammad.Client.ZammadAccount.CreateBearerAccount(zammadAccessURL, zammadAccessKey)
            Dim groupClient As Zammad.Client.GroupClient = zammadAccess.CreateGroupClient()
            For Each G In groupClient.GetGroupList()
                If Not G.Active Then Continue For

                Dim R As DataRow = DT.NewRow
                R("id") = G.Id
                R("name") = G.Name
                R("note") = G.Note
                DT.Rows.Add(R)
            Next
            DS.Tables.Add()

            cache.Insert(key, DS, New CreatePolicy(1440, True), True, False)
        End If

        Dim list = DS.Tables(0).Select.Select(Function(x) New TicketBoard(x, eTicketPlatform.SCE)).ToList

        If DS.Tables("zammad").Rows.Count > 0 Then
            Dim zammadBoard = New TicketBoard With {.id = -1,
                                                .name = "zammad",
                                                .platform = eTicketPlatform.Zammad,
                                                .tasks = New Generic.List(Of LookupItem)}
            zammadBoard.tasks = DS.Tables("zammad").Select.Select(Function(x) New LookupItem With {.ID = x("id"), .Value = x("name").ToString}).ToList
            list.Add(zammadBoard)
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(list), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function GetTickets(Request As HttpRequestMessage, req As GetTicketsInput) As HttpResponseMessage
        Dim ActiveUser = SessionBasket.CurrentVisitor.User

        Dim list As New List(Of Ticket)

        If req.liveSearch Then

            If req.platformId = eTicketPlatform.None OrElse req.platformId = eTicketPlatform.SCE Then
                Dim sceList As sceAccount()
                Dim sceA As sceAccount = Nothing
                Dim sceC As sceContact = Nothing
                Try
                    Dim r = New With {
                    .EmailAddress = ActiveUser.Email,
                    .IncludeCustomFields = False
                }
                    Dim r2 = sceClient.UploadString(sceUrl & "AccountSearch", Newtonsoft.Json.JsonConvert.SerializeObject(r))
                    sceList = Newtonsoft.Json.JsonConvert.DeserializeObject(r2, GetType(sceAccount()))
                    If sceList.Count > 0 Then
                        sceA = sceList.First
                        sceC = sceA.Contacts.First
                    End If
                Catch ex As WebException
                    Dim errText = New IO.StreamReader(ex.Response.GetResponseStream()).ReadToEnd()
                    Throw New Exception(errText)
                End Try

                If sceC IsNot Nothing Then
                    Dim r = New With {
                        .ProjectID = sceProjectID,
                        .ReportedFrom = Today.AddMonths(-1),
                        .AccountIDs = New Integer() {sceA.ID},
                        .ContactIDs = New Integer() {sceC.ID},
                        .TicketID = req.Id
                    }

                    Dim DS As DataSet
                    Try
                        Dim r2 = sceClient.UploadString(sceUrl & "GetTickets", Newtonsoft.Json.JsonConvert.SerializeObject(r))
                        DS = Newtonsoft.Json.JsonConvert.DeserializeObject(r2, GetType(DataSet))
                        If DS.Tables("Notes").Columns.Count > 0 Then
                            DS.Relations.Add(New DataRelation("Notes", DS.Tables("Ticket").Columns("id"), DS.Tables("Notes").Columns("ticketID")))
                        End If
                        If DS.Tables("Attachments").Columns.Count > 0 Then
                            DS.Relations.Add(New DataRelation("Attachments", DS.Tables("Ticket").Columns("id"), DS.Tables("Attachments").Columns("ticketID")))
                        End If

                    Catch ex As WebException
                        Dim errText = New IO.StreamReader(ex.Response.GetResponseStream()).ReadToEnd()
                        Throw New Exception(errText)
                    End Try

                    list.AddRange(DS.Tables(0).Select.Select(Function(x)
                                                                 Dim out = New Ticket(x, eTicketPlatform.SCE)
                                                                 out.id = req.taskId
                                                                 Return out
                                                             End Function))
                End If
            End If

            If req.platformId = eTicketPlatform.None OrElse req.platformId = eTicketPlatform.Zammad Then
                Dim zammadAccess = Zammad.Client.ZammadAccount.CreateBearerAccount(zammadAccessURL, zammadAccessKey)
                zammadAccess.UseOnBehalfOf(ActiveUser.Email)
                Dim fluentClient As Zammad.Client.FluentClient = zammadAccess.CreateFluentClient()
                Dim tlist As List(Of Zammad.Client.Resources.Combined.FullTicket) = Nothing
                If req.Id > 0 Then
                    tlist = fluentClient.GetFullTickets(req.Id)
                Else
                    tlist = fluentClient.GetFullTickets(Now.AddMonths(-1), Now, 1000)
                End If
                list.AddRange(tlist.Select(Function(x)
                                               Dim out = New Ticket(x, eTicketPlatform.Zammad)
                                               out.id = req.taskId
                                               Return out
                                           End Function))
            End If
        Else
            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            Dim DT = DB.ExecuteDT(CN, "spGetCustomerNftAssetTask", params.ToArray)

            list = DT.Select("platformID in (2,3)").Select(Function(x) New Ticket(x)).ToList
        End If
        list.Sort()

        'fluentClient.GetFullTickets($"created_at:[{Now.AddMonths(-6):yyyy-MM-dd} TO {Now:yyyy-MM-dd}] AND state.name:(open OR new)", 1000)


        'Dim ticketClient As Zammad.Client.TicketClient = zammadAccess.CreateTicketClient()
        'Dim sList = ticketClient.GetTicketStateList
        'Dim zList = ticketClient.SearchTicket($"state.name:new", 20)
        'zList = ticketClient.GetTicketList
        'Dim uClient As Zammad.Client.UserClient = zammadAccess.CreateUserClient
        'Dim uList = uClient.GetUserList
        'uList = uClient.SearchUser("email.keyword:'xishnik19@yahoo.com'", 2000)

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(list), Encoding.UTF8, "application/json")
        Return res
    End Function

    Public Shared Function AddTicket(Request As HttpRequestMessage, ticket As Ticket) As HttpResponseMessage
        Dim ActiveUser = SessionBasket.CurrentVisitor.User

        If ticket.status <> eStatus.Existing AndAlso ticket.status <> eStatus.Updated AndAlso ticket.status <> eStatus.NewAdded Then
            Throw New Exception("Status is not supported")
        End If
        If ticket.platform = eTicketPlatform.None Then
            Throw New Exception("Platform is not supported")
        End If

        Dim ticketId As Integer = 0
        Dim id As Integer = -1
        Dim projectID As String = ""
        Dim deptID As Integer = 0
        Dim url As String = ""

        If ticket.id > 0 Then id = ticket.id

        If ticket.platform = eTicketPlatform.SCE Then
            Dim sceList As sceAccount()
            Dim sceA As sceAccount
            Dim sceC As sceContact
            Try
                Dim r = New With {
                .EmailAddress = ActiveUser.Email,
                .IncludeCustomFields = False
            }
                Dim r2 = sceClient.UploadString(sceUrl & "AccountSearch", Newtonsoft.Json.JsonConvert.SerializeObject(r))
                sceList = Newtonsoft.Json.JsonConvert.DeserializeObject(r2, GetType(sceAccount()))
            Catch ex As WebException
                Dim errText = New IO.StreamReader(ex.Response.GetResponseStream()).ReadToEnd()
                Throw New Exception(errText)
            End Try

            If sceList.Count > 0 Then
                sceA = sceList(0)
                sceC = sceA.Contacts.FirstOrDefault(Function(x) x.ID = sceA.PrimaryContactID)
            Else
                Dim newC = New sceContact With {.ID = -1,
                                        .Email = ActiveUser.Email,
                                        .FirstName = ActiveUser.Fname,
                                        .LastName = ActiveUser.Lname,
                                        .Password = "guestCheckout!",
                                        .IsActive = True,
                                        .Phone1 = ActiveUser.Mobile,
                                        .Phone1Country = ActiveUser.MobileCountryCode
                }
                Dim newA = New sceAccount With {.ID = -1,
                                        .IsActive = True,
                                        .AccountPhone1 = newC.Phone1,
                                        .AccountPhone1Country = newC.Phone1Country,
                                        .Company = newC.Email,
                                        .Contacts = New sceContact() {newC},
                                        .PrimaryContactID = newC.ID
                                        }


                Try
                    Dim r = New With {
                    .Account = newA
                    }
                    Dim r2 = sceClient.UploadString(sceUrl & "SaveAccount", Newtonsoft.Json.JsonConvert.SerializeObject(r))
                    sceA = Newtonsoft.Json.JsonConvert.DeserializeObject(r2, GetType(sceAccount))
                Catch ex As WebException
                    Dim errText = New IO.StreamReader(ex.Response.GetResponseStream()).ReadToEnd()
                    Throw New Exception(errText)
                End Try

                sceC = sceA.Contacts.First
            End If

            Dim newT As New sceTicket With {.ID = ticket.platformID,
                                        .status = ticket.status,
                                        .Summary = ticket.summary,
                                        .AccountID = sceA.ID,
                                        .ContactID = sceC.ID,
                                        .BoardID = ticket.boardID,
                                        .TaskID = ticket.taskID,
                                        .StatusID = If(ticket.isClosed, 4, 1),
                                        .PriorityID = ticket.priorityID, ' 3 medium 1-5 (1 is critical)
                                        .ProjectID = sceProjectID,
                                        .SourceID = 1,
                                        .Attachments = ticket.attachments.Select(Function(x) New sceAttachment With {.id = x.id,
                                                                                .filename = x.filename,
                                                                                .name = x.name,
                                                                                .notes = x.notes,
                                                                                .data = Convert.FromBase64String(x.data)}).ToArray, ' send a blob
                                        .Notes = ticket.notes.Select(Function(x) New sceTicketNote With {.id = x.id,
                                                                                                             .note = x.note,
                                                                                                             .subject = x.subject,
                                                                                                             .type = If(x.type = 0, 3, x.type),
                                                                                                             .TaskID = 0}).ToArray
                                        }


            Dim sceT As sceTicket
            Try
                Dim r = New With {
                    .Ticket = newT
                }
                Dim r2 = sceClient.UploadString(sceUrl & "AddTicket", Newtonsoft.Json.JsonConvert.SerializeObject(r))
                sceT = Newtonsoft.Json.JsonConvert.DeserializeObject(r2, GetType(sceTicket))
                ticketId = sceT.ID
                projectID = sceT.ProjectID
                deptID = sceT.TaskID
                url = $"sce-{ticketId}"
            Catch ex As WebException
                Dim errText = New IO.StreamReader(ex.Response.GetResponseStream()).ReadToEnd()
                Throw New Exception(errText)
            End Try
        ElseIf ticket.platform = eTicketPlatform.Zammad Then
            Dim zammadAccess = Zammad.Client.ZammadAccount.CreateBearerAccount(zammadAccessURL, zammadAccessKey)

            Dim ticketClient = zammadAccess.CreateTicketClient()
            If ticket.id > 0 Then
                For Each n In ticket.notes.Where(Function(x) x.id <= 0)
                    Dim ticketArticle = New Zammad.Client.Resources.TicketArticle With
                    {
                        .Body = n.note,
                        .Subject = Left(n.note, 200),
                        .Type = "note",
                        .Internal = False,
                        .TicketId = ticket.platformID,
                        .Sender = "Customer"
                    }

                    If ticket.attachments IsNot Nothing AndAlso ticket.attachments.Count > 0 Then
                        ticketArticle.Attachments = ticket.attachments.Select(Function(x) New Zammad.Client.Resources.TicketAttachment With {
                                                                                                    .Filename = x.filename,
                                                                                                    .Data = x.data,
                                                                                                    .MimeType = "image/jpeg"}).ToList
                        ticket.attachments.Clear() 'only add attachment to first article
                    End If

                    Dim createdArticle = ticketClient.CreateTicketArticle(ticketArticle)
                Next

                If ticket.isClosed Then
                    Dim fluentClient As Zammad.Client.FluentClient = zammadAccess.CreateFluentClient()
                    fluentClient.UpdateTicketStatus(ticket.platformID, 4)
                    ticketId = ticket.id
                    url = $"{zammadAccessURL}/#ticket/zoom/{ticketId}"
                End If
            Else
                Dim userClient = zammadAccess.CreateUserClient()

                Dim page As Integer = 1
                Dim count As Integer = 200
                Dim users = userClient.GetUserList(page, count)
                Dim u = users.FirstOrDefault(Function(x) x.Email = ActiveUser.Email)
                If u Is Nothing Then
                    u = userClient.CreateUser(New Zammad.Client.Resources.User() With {.Email = ActiveUser.Email, .Active = True, .FirstName = ActiveUser.Fname, .LastName = ActiveUser.Lname})
                End If

                Dim T = New Zammad.Client.Resources.Ticket With
                {
                    .Title = Left(ticket.summary, 200),
                    .CustomerId = u.Id,
                    .GroupId = ticket.boardID
                }
                Dim ticketArticle = New Zammad.Client.Resources.TicketArticle With
                {
                    .Body = ticket.summary,
                    .Subject = Left(ticket.summary, 200),
                    .Type = "note",
                    .Internal = False
                }

                If ticket.attachments IsNot Nothing AndAlso ticket.attachments.Count > 0 Then
                    ticketArticle.Attachments = ticket.attachments.Select(Function(x) New Zammad.Client.Resources.TicketAttachment With {
                                                                                                    .Filename = x.filename,
                                                                                                    .Data = x.data,
                                                                                                    .MimeType = "image/jpeg"}).ToList
                End If

                Dim createdTicket = ticketClient.CreateTicket(T, ticketArticle)

                If ticket.notes IsNot Nothing AndAlso ticket.notes.Count > 0 Then
                    For Each n In ticket.notes.Where(Function(x) x.id <= 0)
                        Dim ticketCustomerData = New Zammad.Client.Resources.TicketArticle With
                        {
                            .Body = n.note,
                            .Subject = Left(n.note, 200),
                            .Type = "note",
                            .Internal = True,
                            .TicketId = createdTicket.Id,
                            .Sender = "Customer"
                        }
                        Dim createdArticle = ticketClient.CreateTicketArticle(ticketCustomerData)
                    Next
                End If
                ticketId = createdTicket.Id
                projectID = createdTicket.Number
                deptID = ticket.boardID
                url = $"{zammadAccessURL}/#ticket/zoom/{ticketId}"
            End If
        End If

        If ticketId > 0 Then
            Dim params As List(Of SqlParameter)
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", id))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            If ticket.assetID > 0 Then params.Add(New SqlParameter("@assetID", ticket.assetID))
            params.Add(New SqlParameter("@departmentID", deptID))
            params.Add(New SqlParameter("@projectID", projectID))
            params.Add(New SqlParameter("@taskID", ticketId))
            params.Add(New SqlParameter("@createBy", ActiveUser.ID))
            params.Add(New SqlParameter("@url", ""))
            params.Add(New SqlParameter("@title", Left(ticket.summary, 500)))
            params.Add(New SqlParameter("@platformID", ticket.platform))
            If ticket.isClosed Then
                params.Add(New SqlParameter("@closeBy", 1))
            Else
                params.Add(New SqlParameter("@statusId", 1))
            End If

            Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
            Dim DT = DB.ExecuteDT(CN, "spSaveHelpDeskTasks", params.ToArray)

            If id < 0 Then
                SessionBasket.NFTs(False, 0) = Nothing
            End If
        End If

        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(ticketId, Encoding.UTF8, "application/json")
        Return res

    End Function


    Public Shared Function GetAsanaProjectData(Request As HttpRequestMessage) As HttpResponseMessage
        Dim output = SessionBasket.AsanaProjectData.Select(Function(x) New asanaTeamView(x)).ToList
        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function
    Public Shared Function SaveAsanaTask(Request As HttpRequestMessage, req As SaveAsanaTaskInput)
        Dim ActiveCustomer = SessionBasket.CurrentVisitor.ActiveCustomer
        Dim ActiveUser = SessionBasket.CurrentVisitor.User
        Dim output As New SaveAsanaTaskResult With {.tasks = New List(Of SaveAsanaTaskResult.task)}

        Dim asana = New Asana.Api.AsanaApiClient("1/1202280228011780:cbfd734f9ba5d2e5a8ec8429b992328f")
        Dim fields = New Dictionary(Of String, String)
        If req.fields?.Count > 0 Then
            For Each f In req.fields
                fields.Add(f.ID, f.Value)
            Next
        End If

        Dim CN As New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DS = SessionBasket.LoadNFTs(0, ActiveCustomer.ID, 0, False, False, False, GetNFTAssetInput.eSearchType.Any, "", Nothing, GetNFTAssetInput.eLogicalOperator.None, Nothing, Nothing, Nothing, Nothing, req.assetIDs, Nothing, GetNFTAssetInput.eLock.None, AccountNFTAsset.eTaskState.None, 0)
        For Each id In req.assetIDs
            Dim A = DS.Tables("details").Select("assetID=" & id).Select(Function(x) New AccountNFTAsset(x, True)).FirstOrDefault

            Dim body = $"S/N: {A.serialNumber}{vbCrLf}Worker: {A.internalName}{vbCrLf}Address: {A.address}{If(req.description <> "", vbCrLf & req.description, "")}"

            Dim task = asana.CreateTask(New AsanaRequest(Of PushAsanaTask) With {.data = New PushAsanaTask() With {
                                                                    .approval_status = "pending",
                                                                    .assignee = req.userID,
                                                                    .name = req.title,
                                                                    .notes = body,
                                                                    .custom_fields = fields,
                                                                    .due_at = req.dueDate.ToUniversalTime,
                                                                    .projects = New String() {req.projectID}
                        }})


            Dim params As List(Of SqlParameter)
            params = New List(Of SqlParameter)
            params.Add(New SqlParameter("@id", -1))
            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
            params.Add(New SqlParameter("@assetID", A.id))
            params.Add(New SqlParameter("@departmentID", req.departmentID))
            params.Add(New SqlParameter("@projectID", req.projectID))
            params.Add(New SqlParameter("@taskID", task.Data.gid))
            params.Add(New SqlParameter("@createBy", ActiveUser.ID))
            params.Add(New SqlParameter("@url", task.Data.permalink_url))
            params.Add(New SqlParameter("@title", req.title))
            params.Add(New SqlParameter("@platformID", eTicketPlatform.Asana))
            params.Add(New SqlParameter("@statusId", 1))
            Dim DT = DB.ExecuteDT(CN, "spSaveHelpDeskTasks", params.ToArray)

            output.tasks.Add(New SaveAsanaTaskResult.task With {.id = task.Data.gid, .url = task.Data.permalink_url})
        Next


        Dim res As HttpResponseMessage = Request.CreateResponse(Net.HttpStatusCode.OK)
        res.Content = New StringContent(Newtonsoft.Json.JsonConvert.SerializeObject(output), Encoding.UTF8, "application/json")
        Return res
    End Function




    Public Class sceAccount
        Public Company As String = ""
        Public CreateDate As DateTime
        Public Fax As String = ""
        Public FaxCountry As String = ""
        Public ID As Integer
        Public PrimaryContactID As Integer
        Public TypeID As Integer

        Public AccountPhone1 As String = ""
        Public AccountPhone2 As String = ""
        Public AccountPhone1Country As String = ""
        Public AccountPhone2Country As String = ""
        Public Title As String = ""
        Public Website As String = ""
        Public AvailableNet As Double
        Public PastDueBalance As Double
        Public NotYetDueBalance As Double
        Public Availablecredit As Double
        Public WdLevelID As Integer

        Public IsActive As Boolean 'for insert
        Public OriginalID As Integer 'for insert

        Public Contacts As sceContact()
    End Class
    Public Class sceContact
        Public ID As Integer
        Public Email As String = ""
        Public Email2 As String = ""
        Public Email3 As String = ""
        Public FirstName As String = ""
        Public Prefix As String = ""
        Public Suffix As String = ""
        Public MiddleName As String = ""
        Public LastName As String = ""
        Public Phone1 As String = ""
        Public Phone1Country As String = ""
        Public Phone2 As String = ""
        Public Phone2Country As String = ""
        Public Phone3 As String = ""
        Public Phone3Country As String = ""
        Public DOB As DateTime
        Public Gender As String = ""

        Public Password As String 'for insert
        Public IsActive As Boolean 'for insert
        Public OriginalID As Integer 'for insert

    End Class
    Public Class sceTicket
        Public ID As Integer
        Public Summary As String
        Public BoardID As Integer
        Public TaskID As Integer
        Public AccountID As Integer
        Public ContactID As Integer
        Public StatusID As Integer

        Public ProjectID As Integer
        Public TagID As Integer
        Public ImpactID As Integer
        Public PriorityID As Integer

        Public SourceID As Integer
        Public Deadline As DateTime
        Public HighlightColor As String
        Public Probability As Integer
        Public Score As Integer
        Public ScoreLock As Boolean
        Public CustomValue1 As String
        Public CustomValue2 As String
        Public CustomValue3 As String
        Public CustomValue4 As String
        Public CustomValue5 As String
        Public CustomValue6 As String

        Public Attachments As sceAttachment()
        Public Notes As sceTicketNote()

        Public OriginalID As Integer

        Public status As Integer 'sce eStatus
    End Class
    Public Class sceAttachment
        Public id As Integer
        Public filename As String
        Public name As String
        Public notes As String

        Public data As Byte()
    End Class
    Public Class sceTicketNote
        Public id As Integer
        Public note As String
        Public subject As String
        Public type As Integer
        Public TaskID As Integer
    End Class
End Class
