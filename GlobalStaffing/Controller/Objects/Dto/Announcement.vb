Public Class Announcement
    Public Property id As Integer
    Public Property type As eAnnouncementType
    Public Property dt As DateTime
    Public Property title As String
    Public Property text As String
    Public Property lastViewed As DateTime

    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        Me.id = R("id")
        Me.type = GlobalStaffing.Common.ConvertInteger(R("type"))
        Me.dt = CDate(R("announceDate")).ToShortDateString
        Me.text = R("text").ToString
        Me.title = R("title").ToString
        lastViewed = GlobalStaffing.Common.ConvertDate(R("lastView"))
    End Sub
End Class

Public Enum eAnnouncementType
    None = 0
    Info = 1
    System = 2
End Enum
