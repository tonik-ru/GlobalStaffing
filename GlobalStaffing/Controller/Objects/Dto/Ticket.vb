Public Class Ticket
    Public Property closeBy As String
    Public Property closeDate As DateTime
    Public Property createDate As DateTime
    Public Property status As String
    Public Property id As Integer
    Public Property impact As String
    Public Property lastUpdateDate As DateTime
    Public Property customValue1 As String
    Public Property customValue2 As String
    Public Property customValue3 As String
    Public Property customValue4 As String
    Public Property customValue5 As String
    Public Property customValue6 As String
    Public Property summary As String
    Public Property loadTimeStamp As DateTime

    Public Property notes As New List(Of TicketNote)


    Public Sub New()
    End Sub

    Friend Sub New(ByVal R As DataRow)
        Me.ID = R.Item("id")
        If Common.ConvertNumeric(R.Item("closeBy")) > 0 Then
            Me.closeBy = Common.ConvertString(R.Item("closeByName"))
            Me.closeDate = Common.ConvertDate(R.Item("closeDate")) 'dataset automatically adjust to local time ConvertToLocal(ConvertToUtcFromServer(ConvertDate(R.Item("closeDate"))))
        End If
        Me.createDate = Common.ConvertDate(R.Item("createDate"))
        Me.status = R.Item("statusName").ToString
        Me.impact = R.Item("impactName").ToString
        Me.LastUpdateDate = Common.ConvertDate(R.Item("lastUpdateDate"))
        Me.Summary = R.Item("summary").ToString()

        Me.CustomValue1 = Common.ConvertString(R.Item("CustomValue1"))
        Me.CustomValue2 = Common.ConvertString(R.Item("CustomValue2"))
        Me.CustomValue3 = Common.ConvertString(R.Item("CustomValue3"))
        Me.CustomValue4 = Common.ConvertString(R.Item("CustomValue4"))
        Me.CustomValue5 = Common.ConvertString(R.Item("CustomValue5"))
        Me.CustomValue6 = Common.ConvertString(R.Item("CustomValue6"))

        If R.Table.DataSet.Tables.Contains("LoadTime") Then
            _loadTimeStamp = R.Table.DataSet.Tables("LoadTime").Rows(0).Item(0)
        Else
            _loadTimeStamp = Now
        End If

        notes = R.GetChildRows("Notes").Where(Function(x) x("type") = 1 Or x("type") = 3).Select(Function(x) New TicketNote(x)).ToList
    End Sub

End Class
