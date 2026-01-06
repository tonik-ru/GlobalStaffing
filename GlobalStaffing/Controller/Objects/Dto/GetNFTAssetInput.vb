Public Class GetNFTAssetInput
    Public Property searchID As String
    Public Property refresh As Boolean
    Public Property noCache As Boolean

    Public Property searchType As eSearchType
    Public Property searchPhrase As String
    Public Property lockState As eLock

    Public Property tagIDs As List(Of Integer)
    Public Property logicalOperator As eLogicalOperator

    Public Property nftId As Integer
    Public Property locations As List(Of String)
    Public Property brands As List(Of String)
    Public Property models As List(Of String)
    Public Property clients As List(Of Integer)
    Public Property assets As List(Of Integer)
    Public Property activeStatus As List(Of Integer)
    Public Property taskState As AccountNFTAsset.eTaskState
    Public Property includeStats As Boolean
    Public Property workerStats As Boolean

    Public Property sortColumn As eSearchType
    Public Property sortDecending As Boolean
    Public Property itemPerPage As Integer
    Public Property pageNumber As Integer

    Public Property mode As eMode
    Public Property clientID As Integer

    Public Property watcherInfo As watcherData

    Public Function CompareCode() As String
        Return searchType & "~" &
            searchPhrase & "~" &
            If(tagIDs Is Nothing, "", String.Join(",", tagIDs.ToArray)) & "~" &
            logicalOperator & "~" &
            If(locations Is Nothing, "", String.Join(",", locations.ToArray)) & "~" &
            If(brands Is Nothing, "", String.Join(",", brands.ToArray)) & "~" &
            If(models Is Nothing, "", String.Join(",", models.ToArray)) & "~" &
            If(clients Is Nothing, "", String.Join(",", clients.ToArray)) & "~" &
            If(assets Is Nothing, "", String.Join(",", assets.ToArray)) & "~" &
            If(activeStatus Is Nothing, "", String.Join(",", activeStatus.ToArray)) & "~" &
            lockState & "~" &
            taskState & "~" &
            includeStats & "~" &
            nftId & "~" &
            mode
    End Function
    Public Function ShallowCompare(x As GetNFTAssetInput) As Boolean
        If x.searchType <> searchType Then
            Return False
        End If
        If x.searchPhrase <> searchPhrase Then
            Return False
        End If
        If x.tagIDs Is Nothing AndAlso tagIDs IsNot Nothing OrElse x.tagIDs IsNot Nothing AndAlso tagIDs Is Nothing OrElse String.Join(",", x.tagIDs.ToArray) <> String.Join(",", tagIDs.ToArray) Then
            Return False
        End If
        If x.logicalOperator <> logicalOperator Then
            Return False
        End If
        If x.locations Is Nothing AndAlso locations IsNot Nothing OrElse x.locations IsNot Nothing AndAlso locations Is Nothing OrElse Join(x.locations.ToArray, ",") <> Join(locations.ToArray, "") Then
            Return False
        End If
        If x.brands Is Nothing AndAlso brands IsNot Nothing OrElse x.brands IsNot Nothing AndAlso brands Is Nothing OrElse Join(x.brands.ToArray, ",") <> Join(brands.ToArray, "") Then
            Return False
        End If
        If x.models Is Nothing AndAlso models IsNot Nothing OrElse x.models IsNot Nothing AndAlso models Is Nothing OrElse Join(x.models.ToArray, ",") <> Join(models.ToArray, "") Then
            Return False
        End If
        If x.clients Is Nothing AndAlso clients IsNot Nothing OrElse x.clients IsNot Nothing AndAlso clients Is Nothing OrElse String.Join(",", x.clients.ToArray) <> String.Join(",", clients.ToArray) Then
            Return False
        End If
        If x.activeStatus Is Nothing AndAlso activeStatus IsNot Nothing OrElse x.activeStatus IsNot Nothing AndAlso activeStatus Is Nothing OrElse String.Join(",", x.activeStatus.ToArray) <> String.Join(",", activeStatus.ToArray) Then
            Return False
        End If
        If x.lockState <> lockState Then
            Return False
        End If
        If x.taskState <> taskState Then
            Return False
        End If
        If x.includeStats <> includeStats Then
            Return False
        End If
        If x.mode <> mode Then
            Return False
        End If

        Return True
    End Function

    Public Enum eSearchType
        Any = 0
        Name = 1
        OutputTH = 2
        Address = 3
        IP = 4
        InternalName = 5
        CurrentTH = 6
        DailyTH = 7
        Uptime = 8
        Serial = 9
        PO = 10
        SO = 11
    End Enum

    Public Enum eLogicalOperator
        None = 0
        [And] = 1
        [Or] = 2
        [Not] = 3
    End Enum

    Public Enum eLock
        None = 0
        NotLocked = 1
        LockedByMe = 2
        LockedByAny = 3
        LockedByNotMe = 4
    End Enum

    Public Enum eMode
        Manager = 0
        Owner = 1
    End Enum
End Class


