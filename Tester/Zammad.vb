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

            Dim ticket = New Ticket With
            {
                .Title = "Some ticket",
                .CustomerId = users(115).Id,
                .GroupId = groups(0).Id
            }
            Dim ticketArticle = New TicketArticle With
            {
                .Body = "Some Body",
                .Subject = "Some Subject",
                .Type = "note",
                .Internal = True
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
            'account.UseOnBehalfOf("someEmail@gmail.com")

            Dim fluentClient = account.CreateFluentClient()

            Dim fullTicketsByDate = fluentClient.GetFullTickets(Now.AddDays(-3), Now, 30)
            Dim fullTicketsByStatus = fluentClient.GetFullTickets(TicketStatus.Closed, 30)
            Dim fullTicketsByStatusAndDate = fluentClient.GetFullTickets(Now.AddDays(-3), Now, TicketStatus.Open, 30)
            Dim fullTicketsByQuery = fluentClient.GetFullTickets("article_count:[3 TO 3]", 30)

            Dim updateTicket = fluentClient.UpdateTicketStatus(144, TicketStatus.Open)

            Dim ticketClient = account.CreateTicketClient()

            Dim tickets = ticketClient.GetTicketList()

            Dim ticketId As Integer = 143
            Dim ticket = ticketClient.GetTicketArticleListForTicket(ticketId)
            Debug.Print(ticket.ToString)
        Catch ex As ZammadException
            Dim excMsg = ex.GetResponseContentAsString
        Catch ex As Exception
            Dim excMsg = ex.Message
        End Try
    End Sub
End Class