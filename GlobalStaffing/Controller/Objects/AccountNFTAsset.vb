Public Class AccountNFTAsset
    Public Property id As Integer
    Public Property nftID As Integer
    Public Property serialNumber As String
    Public Property minerName As String
    Public Property power As Decimal
    Public Property brand As String
    Public Property name As String
    Public Property description As String
    Public Property OutputTH As Decimal
    Public Property tags As List(Of AccountNFTAssetTag)
    Public Property images As List(Of String)
    Public Property lock As AccountNFTAssetLock

    Public Property imagesData() As List(Of String) 'to upload new images

    Public Property address As String
    Public Property createDate As DateTime
    Public Property internalName As String
    Public Property ipAddress As String
    Public Property macAddress As String
    Public Property psuSerialNumber As String

    Public Property hashrateLabels As List(Of String)
    Public Property hashrateValues As List(Of Decimal)
    Public Property activeStatus As eActiveStatus
    Public Property currentHashrate As Decimal
    Public Property avgHashrate As Decimal
    Public Property upTimeMinutes As Integer
    Public Property upTime As String
    Public Property history As List(Of AccountNFTAssetHistory) '1-unlock / 2-lock / 3-remove tags / 4-change tags / 5-change asset

    Public Property forceSaveTags As Boolean 'write only
    Public Property status As eStatus

    Public Function CompareValue(sortColumn As GetNFTAssetInput.eSearchType) As Object
        Select Case sortColumn
            Case GetNFTAssetInput.eSearchType.Address
                Return Me.address
            Case GetNFTAssetInput.eSearchType.InternalName
                Return Me.internalName
            Case GetNFTAssetInput.eSearchType.IP
                Return Me.ipAddress
            Case GetNFTAssetInput.eSearchType.Name
                Return Me.name
            Case GetNFTAssetInput.eSearchType.OutputTH
                Return Me.OutputTH
            Case GetNFTAssetInput.eSearchType.CurrentTH
                Return Me.currentHashrate
            Case GetNFTAssetInput.eSearchType.DailyTH
                Return Me.avgHashrate
            Case GetNFTAssetInput.eSearchType.Uptime
                Return Me.upTimeMinutes
            Case Else
                Return Me.address
        End Select
    End Function

    Public Enum eActiveStatus
        None = 0
        Active = 1
        PartialActive = 2
        Interruption = 3
        Inactive = 4
    End Enum

    Public Class compareByBrand
        Implements IEqualityComparer(Of AccountNFTAsset)

        Public Function Equals(x As AccountNFTAsset, y As AccountNFTAsset) As Boolean Implements IEqualityComparer(Of AccountNFTAsset).Equals
            Return String.Compare(x.brand, y.brand, True) = 0
        End Function

        Public Function GetHashCode(obj As AccountNFTAsset) As Integer Implements IEqualityComparer(Of AccountNFTAsset).GetHashCode
            Return obj.brand.ToLower.GetHashCode
        End Function
    End Class
    Public Class compareByName
        Implements IEqualityComparer(Of AccountNFTAsset)

        Public Function Equals(x As AccountNFTAsset, y As AccountNFTAsset) As Boolean Implements IEqualityComparer(Of AccountNFTAsset).Equals
            Return String.Compare(x.name, y.name, True) = 0
        End Function

        Public Function GetHashCode(obj As AccountNFTAsset) As Integer Implements IEqualityComparer(Of AccountNFTAsset).GetHashCode
            Return obj.name.ToLower.GetHashCode
        End Function
    End Class
End Class

