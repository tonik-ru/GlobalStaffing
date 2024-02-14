Public Class AccountNFTAssetHistory
    Public Property id As Integer
    Public Property type As eChangeType
    Public Property reason As eChangeReason
    Public Property createDate As DateTime
    Public Property createBy As String
    Public Property notes As String

    Public Property oldValue As String
    Public Property newValue As String
    Public Property images As List(Of AccountNFTAttachment)

    Public Property status As eStatus

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        Me.id = R("id")
        Me.type = Common.ConvertInteger(R("changeType"))
        createDate = Common.ConvertDate(R("createDate"))
        createBy = R("createBy").ToString
        notes = R("notes").ToString
        reason = Common.ConvertInteger(R("changeReason"))
        oldValue = R("oldValue").ToString
        newValue = R("newValue").ToString

        images = R.GetChildRows("attachmentH").Select(Function(x) New AccountNFTAttachment(x)).ToList

        status = eStatus.Existing
    End Sub
    Public Enum eChangeType
        Invalid = 0
        Unlock = 1
        Lock = 2
        TagsRemoved = 3
        TagsChanged = 4
        AssetChange = 5
        CustomNote = 6
        ChangeOwnership = 7
        PhysicalMove = 8
        SerialNumberChange = 9
    End Enum
    Public Enum eChangeReason
        Invalid = 0
        Repair = 1
        Relocation = 2
        Sale = 3
        Decommission = 4
    End Enum
End Class
