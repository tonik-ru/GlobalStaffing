Imports Zammad.Client
Imports Zammad.Client.Core
Imports Zammad.Client.Resources

Public Class Zammad
    Private account As ZammadAccount = ZammadAccount.CreateBearerAccount("https://zammad-staging.wattum.pro", "zuCfVdwEkF0eArSGmunTa7Q_l0t_AUQfq58kgD85PdQ")

    Private Sub ButtonCreateTicket_Click(sender As Object, e As EventArgs) Handles ButtonCreateTicket.Click
        Try
            Dim groupClient = account.CreateGroupClient()
            Dim ticketClient = account.CreateTicketClient()
            Dim userClient = account.CreateUserClient()

            Dim groups = groupClient.GetGroupList()

            Dim page As Integer = 1
            Dim count As Integer = 200
            Dim users = userClient.GetUserList(page, count)
            Dim u = users.FirstOrDefault(Function(x) x.Email = "test@wattum.io")
            If u Is Nothing Then
                userClient.CreateUser(New User() With {.Email = "test@wattum.io", .Active = True, .FirstName = "bba", .LastName = "bba"})
            End If
            Dim ticket = New Ticket With
            {
                .Title = "test ticket",
                .CustomerId = u.Id,
                .GroupId = groups(0).Id
            }
            Dim ticketArticle = New TicketArticle With
            {
                .Body = "BBA Test ticket",
                .Subject = "BBA Test ticket",
                .Type = "note",
                .Internal = False
            }

            Dim createdTicket = ticketClient.CreateTicket(ticket, ticketArticle)
            Dim test = ""
        Catch ex As ZammadException
            Dim excMsg = ex.GetResponseContentAsString
        Catch ex As Exception
            Dim excMsg = ex.Message
        End Try


    End Sub

    Private Sub ButtonGetTickets_Click(sender As Object, e As EventArgs) Handles ButtonGetTickets.Click
        Try
            'specify customer
            account.UseOnBehalfOf("test@wattum.io")

            Dim fluentClient = account.CreateFluentClient()

            Dim fullTicketsByDate = fluentClient.GetFullTickets(Now.AddDays(-3), Now, 30)
            Dim fullTicketsByStatus = fluentClient.GetFullTickets(TicketStatus.Closed, 30)
            Dim fullTicketsByStatusAndDate = fluentClient.GetFullTickets(Now.AddDays(-3), Now, TicketStatus.Open, 30)
            Dim fullTicketsByQuery = fluentClient.GetFullTickets("article_count:[3 TO 3]", 30)
            Dim x = fluentClient.GetFullTickets("state.name:(open OR new)", 1000)
            Dim y = fluentClient.GetFullTickets("id:146", 1000)
            Dim updateTicket = fluentClient.UpdateTicketStatus(144, TicketStatus.Open)

            Dim ticketClient = account.CreateTicketClient()

            Dim tickets = ticketClient.GetTicketList()

            Dim ticketId As Integer = 218
            ticketClient.CreateTicketArticle(New TicketArticle With {
                .Body = "still issue",
                .Subject = "still issue",
                .Type = "note",
                .Internal = False,
                .TicketId = 146
            })
            Dim ticket = ticketClient.GetTicketArticleListForTicket(ticketId)
            Debug.Print(ticket.ToString)

            Dim uClient = account.CreateUserClient
            Dim uList = uClient.GetUserList
            uList = uClient.SearchUser("email.keyword:'xishnik19@yahoo.com'", 2000)
        Catch ex As ZammadException
            Dim excMsg = ex.GetResponseContentAsString
        Catch ex As Exception
            Dim excMsg = ex.Message
        End Try
    End Sub
End Class