Public Class AccountNFTAssetHistory
    Public Property id As Integer
    Public Property type As eChangeType
    Public Property reason As eChangeReason
    Public Property createDate As DateTime
    Public Property createBy As String
    Public Property notes As String

    Public Property status As eStatus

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

    End Enum
    Public Enum eChangeReason
        Invalid = 0
        Repair = 1
        Relocation = 2
        Sale = 3
        Decommission = 4
    End Enum
End Class
