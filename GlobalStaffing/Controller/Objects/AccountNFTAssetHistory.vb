Public Class AccountNFTAssetHistory
    Public Property id As Integer
    Public Property type As eChangeType
    Public Property reason As eChangeReason
    Public Property createDate As DateTime
    Public Property createBy As String
    Public Property notes As String

    Public Property poNumber As String
    Public Property salesNumber As String
    Public Property fromAddress As String
    Public Property toAddress As String
    Public Property trackingNumber As String
    Public Property cost As Decimal
    Public Property shippingCost As Decimal
    Public Property taxCost As Decimal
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
        poNumber = R("poNumber").ToString
        salesNumber = R("salesNumber").ToString
        fromAddress = R("fromAddress").ToString
        toAddress = R("toAddress").ToString
        trackingNumber = R("trackingNumber").ToString
        cost = Common.ConvertDecimal(R("cost"))
        shippingCost = Common.ConvertDecimal(R("shippingCost"))
        taxCost = Common.ConvertDecimal(R("taxCost"))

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

    End Enum
    Public Enum eChangeReason
        Invalid = 0
        Repair = 1
        Relocation = 2
        Sale = 3
        Decommission = 4
    End Enum
End Class
