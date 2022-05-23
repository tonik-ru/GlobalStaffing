Public Class AccountNFTLocation
    Public Property id As Integer
    Public Property name As String
    Public Property contactName As String
    Public Property hostingSpaces As String
    Public Property phone As String
    Public Property company As String
    Public Property address1 As String
    Public Property address2 As String
    Public Property city As String
    Public Property state As String
    Public Property zip As String
    Public Property country As String
    Public Property offline As Integer
    Public Property online As Integer
    Public Property repair As Integer
    Public Property versionStamp As String

    Public Property attachments As List(Of AccountNFTAttachment)

    Public status As eStatus

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        id = R("id")
        name = R("name").ToString
        contactName = R("contactName").ToString
        hostingSpaces = Common.ConvertInteger(R("hostingSpaces"))
        phone = R("phone").ToString
        company = R("company").ToString
        address1 = R("address1").ToString
        address2 = R("address2").ToString
        city = R("city").ToString
        state = R("state").ToString
        zip = R("zip").ToString
        country = R("country").ToString
        offline = Common.ConvertInteger(R("offline"))
        online = Common.ConvertInteger(R("online"))
        repair = Common.ConvertInteger(R("repair"))

        versionStamp = Common.ConvertInteger(R("versionStamp"))

        attachments = R.GetChildRows("attachments").Select(Function(x) New AccountNFTAttachment(x)).ToList
        status = eStatus.Existing
    End Sub

    Public Class AccountNFTLocationView1
        Public Property id As Integer
        Public Property name As String
    End Class
End Class
