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
    Public Property images As List(Of AccountNFTAttachment)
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
    Public Property rejectRate As Decimal
    Public Property lastShare As DateTime
    Public Property reconnects As Integer
    Public Property history As List(Of AccountNFTAssetHistory) '1-unlock / 2-lock / 3-remove tags / 4-change tags / 5-change asset / 7-nftid / 9-serialNumber
    Public Property historyCount As Integer
    Public Property tasks As List(Of AccountNFTAssetTask)
    Public Property tasksCount As Integer
    Public Property ticketCount As Integer

    Public Property forceSaveTags As Boolean 'write only
    Public Property status As eStatus

    Public Property coinCode As String
    Public Property algorithm As String
    Public Property errorID As eError
    Public Property stageID As eStage
    Public Property managementID As String
    Public Property unitCost As Decimal
    Public Property unitCostFinal As Decimal
    Public Property purchaseDate As DateTime
    Public Property purchasePO As String
    Public Property poID As String
    Public Property soID As String
    Public Property shipDate As DateTime
    Public Property orderDate As DateTime
    Public Property deliveryDate As DateTime
    Public Property soIDqty As String

    'Public Property minHashrate As Decimal
    'Public Property hourHashrate As Decimal

    Public Property hashratePresentation As String
    Public Property hashrateDividePower As Integer
    Public Property uiStyle As String ' class UIStyles
    Public Property locationName As String
    Public Property clientName As String

    Public Property realTimeStat As Boolean

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow, FullLoad As Boolean)
        Dim upTimeMinutes = Common.ConvertInteger(R("upTimeminutes"))
        Dim upTime = Common.DateTextRange(Now.AddMinutes(Math.Abs(upTimeMinutes) * -1))


        With Me
            .id = R("assetID")
            .nftID = R("id")
            .name = R("name").ToString
            .algorithm = R("algorithm").ToString
            Select Case algorithm
                Case "SHA-256" : coinCode = "BTC"
                Case "Scrypt" : coinCode = "LTC"
                Case "Etchash" : coinCode = "ETC"
                Case "Kadena" : coinCode = "KDA"
                Case "kHeavyHash" : coinCode = "KAS"
                Case Else : Throw New Exception($"Algorithm [{ .algorithm}] is not supported. assetID: { .id.ToString }")
            End Select

            .brand = R("brand").ToString
            .minerName = R("minerName").ToString
            .internalName = R("internalName").ToString
            .power = Val(R("minerpower").ToString)
            .OutputTH = Val(R("outputTH").ToString)

            If FullLoad Then
                .address = R("address").ToString
                .createDate = Common.ConvertDate(R("createDate"))
                .ipAddress = R("ipAddress").ToString
                .macAddress = R("macAddress").ToString
                .psuSerialNumber = R("psuSerialNumber").ToString
                .hostingType = Common.ConvertInteger(R("hostingType"))

                .serialNumber = R("serialnumber").ToString
                .description = R("description").ToString

                .sellerWarrantyDate = Common.ConvertDate(R("sellerWarrantyDate"))
                .manufWarrantyDate = Common.ConvertDate(R("manufWarrantyDate"))
                .errorID = Common.ConvertInteger(R("errorID"))
                .stageID = Common.ConvertInteger(R("stageID"))
                .managementID = R("managementID").ToString
                .unitCost = Common.ConvertDecimal(R("unitCost"))
                .unitCostFinal = Common.ConvertDecimal(R("unitCostFinal"))
                .purchaseDate = Common.ConvertDate(R("purchaseDate"))
                .purchasePO = R("purchasePO").ToString
                .poID = R("poID").ToString
                .soID = R("soID").ToString
                .shipDate = Common.ConvertDate(R("shipDate"))
                .orderDate = Common.ConvertDate(R("orderDate"))
                .deliveryDate = Common.ConvertDate(R("deliveryDate"))
                .soIDqty = R("soIDqty").ToString

                .tags = R.GetChildRows("tags").Select(Function(z) New AccountNFTAssetTag() With {.id = z("tagid"), .tag = z("tag").ToString, .color = z("color").ToString, .icon = z("icon").ToString, .dueDate = Common.ConvertDate(z("dueDate")), .status = eStatus.Existing}).ToList
                .images = R.GetChildRows("attachmentA").Select(Function(x) New AccountNFTAttachment(x)).ToList
            End If


            .currentHashrate = Common.ConvertDecimal(R("currentHashrate"))
            .avgHashrate = Common.ConvertDecimal(R("avgHashrate"))
            .upTimeMinutes = upTimeMinutes
            .upTime = upTime
            .rejectRate = Common.ConvertDecimal(R("rejectRate"))
            .lastShare = Common.ConvertDate(R("lastShare"))
            .reconnects = Common.ConvertInteger(R("reconnects"))
            .activeStatus = Common.ConvertInteger(R("activeStatus"))

            If .upTimeMinutes <= 0 Then
                .uiStyle = UIStyles.Danger
            End If

            If FullLoad Then
                If R.Table.DataSet.Tables("history")?.Columns?.Contains("ct") Then 'only count available
                    Dim rows = R.GetChildRows("history")
                    If rows.Count > 0 Then
                        .historyCount = rows(0)("ct")
                    End If
                    rows = R.GetChildRows("tasks")
                    If rows.Count > 0 Then
                        .tasksCount = rows(0)("ctTask")
                        .ticketCount = rows(0)("ctTicket")
                    End If
                Else 'full details
                    .history = R.GetChildRows("history").Select(Function(z) New AccountNFTAssetHistory(z)).ToList
                    .tasks = R.GetChildRows("tasks").Select(Function(z) New AccountNFTAssetTask With {.closeDate = Common.ConvertDate(z("closeDate")), .createBy = z("createBy").ToString, .createDate = z("createDate"), .title = z("title").ToString, .url = z("url").ToString, .platform = Val(z("platformID").ToString)}).ToList
                End If
            End If

            .lock = New AccountNFTAssetLock With {.status = eStatus.Existing, .VersionStamp = Common.ConvertLong(R("versionStamp"))}
            .status = eStatus.Existing
        End With
    End Sub

    Public Sub SetRealtimeStats(w As MiningcoreClient.WorkerDetail)
        Dim epoch = New DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        realTimeStat = True

        If activeStatus = AccountNFTAsset.eActiveStatus.Active AndAlso w.Status.ToLower = "offline" Then
            activeStatus = AccountNFTAsset.eActiveStatus.Interruption
            upTimeMinutes = 0
        ElseIf activeStatus <> AccountNFTAsset.eActiveStatus.Active AndAlso w.Status.ToLower = "online" Then
            activeStatus = AccountNFTAsset.eActiveStatus.Active
            upTimeMinutes = 1
        End If

        upTime = Common.DateTextRange(Now.AddMinutes(Math.Abs(upTimeMinutes) * -1))
        currentHashrate = Math.Round(w.RecentHashrate / Math.Pow(10, hashrateDividePower), If(hashrateDividePower < 9, 4, 2))
        lastShare = epoch.AddSeconds(w.LastActive).ToLocalTime()
        reconnects = CInt(w.ConnectionsCount24hrs)
        rejectRate = w.RejectionPercent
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

    Public Enum eTaskState
        None = 0
        NoTask = 1
        OpenTask = 2
        ClosedTask = 3
    End Enum

    Public Enum eError
        None = 0
        Miner_Is_now_healthy = 1
        Zero_hashrate = 2
        Miner_Not_updating = 3
        Missing_hash_board = 4
        Missing_fan = 5
        Temp_too_high = 6
        Hashrate_too_low = 7
        Bad_PSU = 8
        Bad_control_board = 9
        Bad_temp_sensor = 10
        Bad_bridge = 11
        Chip_reading_error = 12
        Uncategorized = 13
        DOA = 14
    End Enum

    Public Enum eStage
        None = 0
        Miner_In_manual_control = 1
        Miner_working_good = 2
        Miner_working_in_LPM = 3
        Miner_checked = 4
        Troubleshooting_process_started = 5
        Restoring_factory_settings = 6
        Upgrading_firmware = 7
        Performing_a_long_reboot = 8
        Checking_connections_cables = 9
        Flashing_SD_card = 10
        Request_for_miner_manipulations = 11
        Basic_troubleshooting_steps_completed = 12
        Miner_Log_Review_with_Manufacturer = 13
        Miner_working_good_under_supervision = 14
        Repair_ticket_created = 15
        Miner_disconnected = 16
        Miner_taken_out_of_shell = 17
        Miner_sent_for_repair = 18
        Miner_came_from_repair = 19
        Miner_in_process_of_reconnection = 20
        Process_of_reconnection_failed = 21
        Miner_disabled = 22
    End Enum

    Public Class UIStyles
        Public Const None As String = ""
        Public Const Success As String = "success"
        Public Const Warning As String = "warning"
        Public Const Danger As String = "danger"
    End Class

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

