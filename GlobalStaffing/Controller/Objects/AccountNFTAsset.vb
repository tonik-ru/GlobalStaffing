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
    Public Property images As List(Of AccountNFTImage)
    Public Property lock As AccountNFTAssetLock

    Public Property imagesData() As List(Of String) 'to upload new images

    Public Property address As String
    Public Property createDate As DateTime
    Public Property internalName As String
    Public Property ipAddress As String
    Public Property macAddress As String
    Public Property psuSerialNumber As String
    Public Property hostingType As eHostingType
    Public Property sellerWarrantyDate As DateTime
    Public Property manufWarrantyDate As DateTime

    Public Property hashrateLabels As List(Of String)
    Public Property hashrateValues As List(Of Decimal)
    Public Property activeStatus As eActiveStatus
    Public Property currentHashrate As Decimal
    Public Property avgHashrate As Decimal
    Public Property upTimeMinutes As Integer
    Public Property upTime As String
    Public Property history As List(Of AccountNFTAssetHistory) '1-unlock / 2-lock / 3-remove tags / 4-change tags / 5-change asset
    Public Property tasks As List(Of AccountNFTAssetTask)

    Public Property forceSaveTags As Boolean 'write only
    Public Property status As eStatus

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        Dim upTimeMinutes = Common.ConvertInteger(R("upTimeminutes"))
        Dim upTime = Common.DateTextRange(Now.AddMinutes(Math.Abs(upTimeMinutes) * -1))


        With Me
            .id = R("assetID")
            .nftID = R("id")
            .name = R("name").ToString
            .brand = R("brand").ToString
            .serialNumber = R("serialnumber").ToString
            .minerName = R("minerName").ToString
            .power = Val(R("minerpower").ToString)
            .description = R("description").ToString
            .OutputTH = Val(R("outputTH").ToString)
            .address = R("address").ToString
            .createDate = Common.ConvertDate(R("createDate"))
            .internalName = R("internalName").ToString
            .ipAddress = R("ipAddress").ToString
            .macAddress = R("macAddress").ToString
            .psuSerialNumber = R("psuSerialNumber").ToString
            .hostingType = Common.ConvertInteger(R("hostingType"))
            .sellerWarrantyDate = Common.ConvertDate(R("sellerWarrantyDate"))
            .manufWarrantyDate = Common.ConvertDate(R("manufWarrantyDate"))
            .tags = R.GetChildRows("tags").Select(Function(z) New AccountNFTAssetTag() With {.id = z("tagid"), .tag = z("tag").ToString, .color = z("color").ToString, .icon = z("icon").ToString, .dueDate = Common.ConvertDate(z("dueDate")), .status = eStatus.Existing}).ToList
            .images = IO.Directory.GetFiles(ConfigurationManager.AppSettings.Item("nftAssetPath"), R("serialnumber").ToString & "*.jpg").Select(Function(z)
                                                                                                                                                    Dim filename = IO.Path.GetFileName(z)
                                                                                                                                                    Dim parts = Split(filename, "_")
                                                                                                                                                    If parts.Count = 1 Then
                                                                                                                                                        Return New AccountNFTImage With {.type = AccountNFTImage.eType.General, .name = parts(0)}
                                                                                                                                                    Else
                                                                                                                                                        Return New AccountNFTImage With {.type = CInt(parts(1)), .name = parts(0)}
                                                                                                                                                    End If
                                                                                                                                                End Function).ToList
            .currentHashrate = CDec(Math.Round(Common.ConvertLong(R("currentHashrate")) / Math.Pow(10, 12), 1))
            .avgHashrate = CDec(Math.Round(Common.ConvertLong(R("avgHashrate")) / Math.Pow(10, 12), 1))
            .upTimeMinutes = upTimeMinutes
            .upTime = upTime
            .activeStatus = Common.ConvertInteger(R("activeStatus"))

            .history = R.GetChildRows("history").Select(Function(z) New AccountNFTAssetHistory() With {.type = z("changeType"), .createDate = z("createDate"), .createBy = z("createBy").ToString, .notes = z("notes").ToString, .status = eStatus.Existing}).ToList
            .tasks = R.GetChildRows("tasks").Select(Function(z) New AccountNFTAssetTask With {.closeDate = Common.ConvertDate(z("closeDate")), .createBy = z("createBy").ToString, .createDate = z("createDate"), .title = z("title").ToString, .url = z("url").ToString}).ToList
            .lock = New AccountNFTAssetLock With {.status = eStatus.Existing, .VersionStamp = Common.ConvertLong(R("versionStamp"))}
            .status = eStatus.Existing
        End With
    End Sub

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

    Public Enum eHostingType
        None = 0
        Air = 1
        Immersion = 2
        Hydro = 3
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

