<Serializable()>
Public Class TransactionsApprovalRule
    Public Property ID As Integer
    Public Property Rule As ApprovalRule
    Public Property ApproveBy1ID As Integer
    Public Property ApproveBy1Date As DateTime
    Public Property ApproveBy2ID As Integer
    Public Property ApproveBy2Date As DateTime
    Public Property ApproveBy3ID As Integer
    Public Property ApproveBy3Date As DateTime
    Public Property ApproveBy4ID As Integer
    Public Property ApproveBy4Date As DateTime
    Public Property ApproveBy5ID As Integer
    Public Property ApproveBy5Date As DateTime

    Public Sub New()
        ID = -1
    End Sub
    Public Sub New(R As ApprovalRule)
        ID = -1
        Rule = R
        ApproveBy1ID = Rule.ApproveBy1
        ApproveBy2ID = Rule.ApproveBy2
        ApproveBy3ID = Rule.ApproveBy3
        ApproveBy4ID = Rule.ApproveBy4
        ApproveBy5ID = Rule.ApproveBy5
    End Sub
    Public Sub New(R As DataRow, Rule As ApprovalRule)
        Me.Rule = Rule
        ID = R("id")
        ApproveBy1ID = Val(R("ApproveBy1ID").ToString)
        ApproveBy1Date = Common.ConvertDate(R("ApproveBy1Date"))
        ApproveBy2ID = Val(R("ApproveBy2ID").ToString)
        ApproveBy2Date = Common.ConvertDate(R("ApproveBy2Date"))
        ApproveBy3ID = Val(R("ApproveBy3ID").ToString)
        ApproveBy3Date = Common.ConvertDate(R("ApproveBy3Date"))
        ApproveBy4ID = Val(R("ApproveBy4ID").ToString)
        ApproveBy4Date = Common.ConvertDate(R("ApproveBy4Date"))
        ApproveBy5ID = Val(R("ApproveBy5ID").ToString)
        ApproveBy5Date = Common.ConvertDate(R("ApproveBy5Date"))
    End Sub

    Public ReadOnly Property IsMasterWaiting As Boolean
        Get
            If ApproveBy1ID > 0 AndAlso ApproveBy1Date <= #1/1/2000# AndAlso ApproveBy1ID = SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID Then
                Return True
            Else
                Return False
            End If
        End Get
    End Property


    Public ReadOnly Property NextMobile As String
        Get
            If Rule Is Nothing AndAlso ApproveBy1Date <= #1/1/2000# AndAlso ApproveBy1ID = SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID Then
                Return SessionBasket.SMSNotifications(SessionBasket.CurrentVisitor.ActiveCustomer.ID, eNotificationType.MasterUserCriticalAlert)
            ElseIf Rule IsNot Nothing Then
                If ApproveBy1Date <= #1/1/2000# Then Return Rule.ApproveBy1Mobile
                If ApproveBy2ID > 0 AndAlso ApproveBy2Date <= #1/1/2000# Then Return Rule.ApproveBy2Mobile
                If ApproveBy3ID > 0 AndAlso ApproveBy3Date <= #1/1/2000# Then Return Rule.ApproveBy3Mobile
                If ApproveBy4ID > 0 AndAlso ApproveBy4Date <= #1/1/2000# Then Return Rule.ApproveBy4Mobile
                If ApproveBy5ID > 0 AndAlso ApproveBy5Date <= #1/1/2000# Then Return Rule.ApproveBy5Mobile
            End If

            Return ""
        End Get
    End Property
    Public ReadOnly Property NextUserID As String
        Get
            If Rule Is Nothing AndAlso ApproveBy1Date <= #1/1/2000# AndAlso ApproveBy1ID = SessionBasket.CurrentVisitor.ActiveCustomer.MasterUserID Then
                Return ApproveBy1ID
            ElseIf Rule IsNot Nothing Then
                If ApproveBy1Date <= #1/1/2000# Then Return ApproveBy1ID
                If ApproveBy2ID > 0 AndAlso ApproveBy2Date <= #1/1/2000# Then Return ApproveBy2ID
                If ApproveBy3ID > 0 AndAlso ApproveBy3Date <= #1/1/2000# Then Return ApproveBy3ID
                If ApproveBy4ID > 0 AndAlso ApproveBy4Date <= #1/1/2000# Then Return ApproveBy4ID
                If ApproveBy5ID > 0 AndAlso ApproveBy5Date <= #1/1/2000# Then Return ApproveBy5ID
            End If

            Return ""
        End Get
    End Property

    Public ReadOnly Property NeedApprovalIds() As Integer()
        Get
            Dim out As New List(Of Integer)
            If ApproveBy1Date <= #1/1/2000# Then out.Add(ApproveBy1ID)
            If ApproveBy2ID > 0 AndAlso ApproveBy2Date <= #1/1/2000# Then out.Add(ApproveBy2ID)
            If ApproveBy3ID > 0 AndAlso ApproveBy3Date <= #1/1/2000# Then out.Add(ApproveBy3ID)
            If ApproveBy4ID > 0 AndAlso ApproveBy4Date <= #1/1/2000# Then out.Add(ApproveBy4ID)
            If ApproveBy5ID > 0 AndAlso ApproveBy5Date <= #1/1/2000# Then out.Add(ApproveBy5ID)

            Return out.ToArray
        End Get
    End Property
End Class
