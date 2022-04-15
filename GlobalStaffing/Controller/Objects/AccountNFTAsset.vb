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

    Public Property status As eStatus

    Public Enum eActiveStatus
        None = 0
        Active = 1
        PartialActive = 2
        Inactive = 3
    End Enum
End Class

