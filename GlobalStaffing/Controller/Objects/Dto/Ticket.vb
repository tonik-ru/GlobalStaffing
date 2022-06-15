Public Class Ticket
    Public Property platform As eTicketPlatform
    Public Property closeBy As String
    Public Property closeDate As DateTime
    Public Property createDate As DateTime
    Public Property statusName As String
    Public Property id As Integer
    Public Property impactName As String
    Public Property lastUpdateDate As DateTime
    Public Property customValue1 As String
    Public Property customValue2 As String
    Public Property customValue3 As String
    Public Property customValue4 As String
    Public Property customValue5 As String
    Public Property customValue6 As String
    Public Property summary As String
    Public Property boardID As Integer
    Public Property taskID As Integer
    Public Property prioirtyID As Integer
    Public Property isClosed As Boolean

    Public Property loadTimeStamp As DateTime

    Public Property notes As New List(Of TicketNote)
    Public Property attachments As New List(Of TicketAttachment)

    Public Property assetID As Integer 'write Only for NFT asset
    Public Property status As eStatus



    Public Sub New()
    End Sub

    Friend Sub New(ByVal R As DataRow, platform As eTicketPlatform)
        Me.platform = platform
        Me.id = R.Item("id")
        If Common.ConvertNumeric(R.Item("closeBy")) > 0 Then
            Me.closeBy = Common.ConvertString(R.Item("closeByName"))
            Me.closeDate = Common.ConvertDate(R.Item("closeDate")) 'dataset automatically adjust to local time ConvertToLocal(ConvertToUtcFromServer(ConvertDate(R.Item("closeDate"))))
        End If
        Me.createDate = Common.ConvertDate(R.Item("createDate"))
        Me.statusName = R.Item("statusName").ToString
        Me.impactName = R.Item("impactName").ToString
        Me.prioirtyID = Common.ConvertInteger(R.Item("priorityID"))
        Me.lastUpdateDate = Common.ConvertDate(R.Item("lastUpdateDate"))
        Me.summary = R.Item("summary").ToString()

        Me.boardID = R.Item("serviceBoardID")
        Me.taskID = Common.ConvertInteger(R.Item("serviceBoardTaskID"))

        Me.customValue1 = Common.ConvertString(R.Item("CustomValue1"))
        Me.customValue2 = Common.ConvertString(R.Item("CustomValue2"))
        Me.customValue3 = Common.ConvertString(R.Item("CustomValue3"))
        Me.customValue4 = Common.ConvertString(R.Item("CustomValue4"))
        Me.customValue5 = Common.ConvertString(R.Item("CustomValue5"))
        Me.customValue6 = Common.ConvertString(R.Item("CustomValue6"))

        If R.Table.DataSet.Tables.Contains("LoadTime") Then
            _loadTimeStamp = R.Table.DataSet.Tables("LoadTime").Rows(0).Item(0)
        Else
            _loadTimeStamp = Now
        End If

        notes = R.GetChildRows("Notes").Where(Function(x) x("type") = 1 Or x("type") = 3).Select(Function(x) New TicketNote(x)).ToList
        attachments = R.GetChildRows("Attachments").Select(Function(x) New TicketAttachment(x)).ToList
    End Sub

    Friend Sub New(T As Zammad.Client.Resources.Combined.FullTicket, platform As eTicketPlatform)
        Dim attachments As New List(Of Zammad.Client.Resources.TicketAttachment)

        Me.platform = platform
        Me.id = T.Id
        If T.CloseAt.HasValue Then
            Me.closeBy = "system"
            Me.closeDate = T.CloseAt.Value.UtcDateTime.ToLocalTime
        End If
        Me.createDate = T.CreatedAt.Value.UtcDateTime.ToLocalTime
        Me.statusName = T.StateId
        Me.summary = T.Title
        Me.boardID = T.GroupId
        Me.notes = T.Articles.Skip(1).Select(Function(x)
                                                 attachments.AddRange(x.Attachments)

                                                 Return New TicketNote() With {
                                                   .createBy = x.CreatedBy,
                                                   .createDate = x.CreatedAt.Value.UtcDateTime.ToLocalTime,
                                                   .note = x.Body,
                                                   .subject = x.Subject,
                                                   .type = 3,
                                                   .id = x.Id}
                                             End Function).ToList
        Me.attachments = attachments.Select(Function(x) New TicketAttachment With {.id = x.Id,
                                                                        .filename = x.Filename,
                                                                        .data = x.Data,
                                                                        .name = x.Filename}).ToList
    End Sub
End Class
