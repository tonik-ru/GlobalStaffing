Public Class Ticket
    Implements IComparable(Of Ticket)

    Public Property platform As eTicketPlatform
    Public Property closeBy As String
    Public Property closeDate As DateTime
    Public Property createBy As String
    Public Property createDate As DateTime
    Public Property statusName As String
    Public Property id As Integer
    Public Property platformID As Integer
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
    Public Property projectID As Integer
    Public Property priorityID As Integer
    Public Property isClosed As Boolean

    Public Property loadTimeStamp As DateTime

    Public Property notes As New List(Of TicketNote)
    Public Property attachments As New List(Of TicketAttachment)

    Public Property assetID As Integer 'NFT asset
    Public Property status As eStatus



    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        Me.platform = R("platformID")
        Me.id = R.Item("id")
        Me.platformID = Val(R("taskID").ToString)
        Me.closeDate = Common.ConvertDate(R.Item("closeDate"))
        If closeDate > #1/1/2000# Then
            closeBy = "system"
            isClosed = True
        End If
        Me.summary = R.Item("summary").ToString()
        Me.assetID = Val(R("assetID").ToString)
        Me.boardID = Val(R("departmentID").ToString)
        Me.taskID = Val(R("taskID").ToString)
        Me.projectID = Val(R("projectID").ToString)
        Me.createDate = Common.ConvertDate(R.Item("createDate"))
        Me.statusName = Val(R("lastStatus").ToString)
        Me.lastUpdateDate = Common.ConvertDate(R.Item("lastupdateDate"))

        If lastUpdateDate = DateTime.MinValue Then lastUpdateDate = createDate
    End Sub


    Friend Sub New(ByVal R As DataRow, platform As eTicketPlatform)
        Me.platform = platform
        Me.platformID = R.Item("id")
        If Common.ConvertNumeric(R.Item("closeBy")) > 0 Then
            Me.closeBy = Common.ConvertString(R.Item("closeByName"))
            Me.closeDate = Common.ConvertDate(R.Item("closeDate")) 'dataset automatically adjust to local time ConvertToLocal(ConvertToUtcFromServer(ConvertDate(R.Item("closeDate"))))
            Me.isClosed = True
        End If
        Me.createDate = Common.ConvertDate(R.Item("createDate"))
        Me.statusName = R.Item("statusName").ToString
        Me.impactName = R.Item("impactName").ToString
        Me.priorityID = Common.ConvertInteger(R.Item("priorityID"))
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
        'STATUSES
        'Case 1
        'Case 2 :  // "open";
        'Case 3 :  //  "pending reminder";
        'Case 4 :  // "closed";
        'Case 5 :  // "merged";
        'Case 6 :  // "removed";
        'Case 7 :  // "pending close";

        Dim attachments As New List(Of TicketAttachment)
        Me.platform = platform
        Me.platformID = T.Id
        If T.CloseAt.HasValue Then
            Me.closeBy = "system"
            Me.closeDate = T.CloseAt.Value.UtcDateTime.ToLocalTime
        End If
        Me.createDate = T.CreatedAt.Value.UtcDateTime.ToLocalTime
        Me.lastUpdateDate = T.UpdatedAt.Value.UtcDateTime.ToLocalTime
        Select Case T.StateId
            Case 1, 2, 3
                Me.statusName = 1 'new
            Case 4
                Me.statusName = 4 'closed
                Me.isClosed = True
            Case 5, 7
                Me.statusName = 2 'in progress
        End Select
        Me.summary = T.Title
        Me.boardID = T.GroupId

        Me.notes = T.Articles.Skip(1).Select(Function(x)
                                                 Return New TicketNote() With {
                                                   .createBy = x.Sender, 'x.CreatedBy
                                                   .createDate = x.CreatedAt.Value.UtcDateTime.ToLocalTime,
                                                   .note = x.Body,
                                                   .subject = x.Subject,
                                                   .type = 3,
                                                   .id = x.Id}
                                             End Function).ToList

        T.Articles.Where(Function(x) x.Attachments?.Count > 0).ToList.ForEach(Sub(x)
                                                                                  attachments.AddRange(x.Attachments.Select(Function(z) New TicketAttachment With {
                                                                                    .id = z.Id,
                                                                                    .filename = z.Filename,
                                                                                    .data = z.Data,
                                                                                    .createDate = x.CreatedAt.Value.UtcDateTime.ToLocalTime,
                                                                                    .name = z.Filename}))
                                                                              End Sub)

        Me.attachments = attachments
    End Sub

    Public Function CompareTo(other As Ticket) As Integer Implements IComparable(Of Ticket).CompareTo
        If Me.statusName <> "4" AndAlso other.statusName = "4" Then
            Return -1
        ElseIf Me.statusName = "4" AndAlso other.statusName <> "4" Then
            Return 1
        Else
            Return DateTime.Compare(Me.lastUpdateDate, other.lastUpdateDate)
        End If
    End Function
End Class
