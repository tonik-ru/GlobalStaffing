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
    Public Property versionStamp As Int64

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

        versionStamp = Common.ConvertLong(R("versionStamp"))

        attachments = R.GetChildRows("attachments").Select(Function(x) New AccountNFTAttachment(x)).ToList
        status = eStatus.Existing
    End Sub

    Public Class AccountNFTLocationView1
        Public Property id As Integer
        Public Property name As String
    End Class

    Public Class HeatMapItem
        Implements IComparable(Of HeatMapItem)

        Public Sub New()
        End Sub
        Public Sub New(address As String, value As Decimal)
            Dim parts = Split(address.Replace("x", "-"), "-")
            Pod = Regex.Replace(parts(0), "[^0-9]", "")
            Aisle = Regex.Replace(parts(1), "[^0-9]", "")
            Shelf = Regex.Replace(parts(2), "[^0-9]", "")
            Bin = Regex.Replace(parts(3), "[^0-9]", "")
            Me.Value = value
        End Sub

        Public Property Pod As Integer
        Public Property Aisle As Integer
        Public Property Shelf As Integer
        Public Property Bin As Integer
        Public Property Value As Decimal

        Public Function CompareTo(other As HeatMapItem) As Integer Implements IComparable(Of HeatMapItem).CompareTo
            If Me.Pod < other.Pod Then
                Return -1
            ElseIf Me.Pod > other.Pod Then
                Return 1
            ElseIf Me.Aisle < other.Aisle Then
                Return -1
            ElseIf Me.Aisle > other.Aisle Then
                Return 1
            ElseIf Me.Shelf < other.Shelf Then
                Return -1
            ElseIf Me.Shelf > other.Shelf Then
                Return 1
            ElseIf Me.Bin < other.Bin Then
                Return -1
            ElseIf Me.Bin > other.Bin Then
                Return 1
            Else
                Return 0
            End If
        End Function
    End Class

    Public Class heatmapPart
        Public Property name As String
        Public Property value As Decimal
        Public Property data As List(Of heatmapPart)
    End Class
End Class