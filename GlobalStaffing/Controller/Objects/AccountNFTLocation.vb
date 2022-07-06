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
    Public Property powerType As epowerType
    Public Property offline As Integer
    Public Property online As Integer
    Public Property repair As Integer
    Public Property totalUnits As Integer
    Public Property avgCost As Decimal
    Public Property basePriceMarketPairID As Integer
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
        powerType = Common.ConvertInteger(R("powerTypeID"))
        offline = Common.ConvertInteger(R("offline"))
        online = Common.ConvertInteger(R("online"))
        repair = Common.ConvertInteger(R("repair"))
        totalUnits = Common.ConvertInteger(R("totalUnits"))
        avgCost = Common.ConvertDecimal(R("avgCost"))
        basePriceMarketPairID = Common.ConvertInteger(R("basePriceMarketPairID"))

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
        Public Sub New(address As String, value As Decimal, level As Integer)
            Me.Value = value
            Me.address = address.Replace("x", "-")
            Me.level = level
            Dim parts = Split(Me.address, "-")
            If parts.Count < 4 Then
                Exit Sub
            End If
            Pod = Val(Regex.Replace(parts(0), "[^0-9]", ""))
            Aisle = Val(Regex.Replace(parts(1), "[^0-9]", ""))
            Shelf = Val(Regex.Replace(parts(2), "[^0-9]", ""))
            Bin = Val(Regex.Replace(parts(3), "[^0-9]", ""))

        End Sub

        Public Property Pod As Integer
        Public Property Aisle As Integer
        Public Property Shelf As Integer
        Public Property Bin As Integer
        Public Property Value As Decimal
        Public Property address As String
        Public Property level As Integer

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

        Public Overrides Function ToString() As String
            Return $"{address} / {Value}"
        End Function
    End Class

    Public Enum ePowerType
        None = 0
        Grid = 1
        Coal = 2
        Gas = 3
        Hydro = 4
        Solar = 5
    End Enum

    Public Class heatmapPod
        Public Sub New()
            type = "pod"
        End Sub
        Public type As String

        Public Property name As String
        Public Property data As List(Of heatmapAisle)
    End Class

    Public Class heatmapAisle
        Public Sub New()
            type = "aisle"
        End Sub
        Public type As String
        Public Property lowerBetter As Boolean
        Public Property name As String
        Public Property data As List(Of heatmapShelf)

        Public Property shelfCount As Integer
        Public Property binPerShelfCount As Integer
        Public Property binMinValue As Decimal
        Public Property binMaxValue As Decimal

        Public Property shelfStart As Integer
        Public Property shelfEnd As Integer
        Public Property binStart As Integer
        Public Property binEnd As Integer
    End Class
    Public Class heatmapShelf
        Public Sub New()
            type = "shelf"
        End Sub
        Public type As String
        Public Property name As String
        Public Property data As List(Of heatmapBin)
        Public Property binStart As Integer
        Public Property binEnd As Integer
    End Class
    Public Class heatmapBin
        Public Sub New()
            type = "bin"
        End Sub
        Public type As String
        Public Property name As String
        Public Property value As Decimal
        Public Property address As String
        Public Property empty As Boolean
        Public Property level As Integer
    End Class
End Class