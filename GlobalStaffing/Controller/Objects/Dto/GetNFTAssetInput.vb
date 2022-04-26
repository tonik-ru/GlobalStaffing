Public Class GetNFTAssetInput
    Public Property searchID As String
    Public Property refresh As Boolean
    Public Property noCache As Boolean

    Public Property searchType As eSearchType
    Public Property searchPhrase As String
    Public Property lockState As eLock

    Public Property tagIDs As List(Of Integer)
    Public Property logicalOperator As eLogicalOperator

    Public Property locations As List(Of String)
    Public Property brands As List(Of String)
    Public Property models As List(Of String)
    Public Property client As List(Of Integer)
    Public Property assets As List(Of Integer)
    Public Property activeStatus As List(Of Integer)
    Public Property includeStats As Boolean

    Public Property sortColumn As eSearchType
    Public Property sortDecending As Boolean
    Public Property itemPerPage As Integer
    Public Property pageNumber As Integer

    Public Function CompareCode() As String
        Return searchType & "~" &
            searchPhrase & "~" &
            If(tagIDs Is Nothing, "", Join(tagIDs.Cast(Of String).ToArray, ",")) & "~" &
            logicalOperator & "~" &
            If(locations Is Nothing, "", Join(locations.ToArray, ",")) & "~" &
            If(brands Is Nothing, "", Join(brands.ToArray, ",")) & "~" &
            If(models Is Nothing, "", Join(models.ToArray, ",")) & "~" &
            If(client Is Nothing, "", Join(client.Cast(Of String).ToArray, ",")) & "~" &
            If(assets Is Nothing, "", Join(assets.Cast(Of String).ToArray, ",")) & "~" &
            If(activeStatus Is Nothing, "", Join(activeStatus.Cast(Of String).ToArray, ",")) & "~" &
            lockState & "~" &
            includeStats
    End Function
    Public Function ShallowCompare(x As GetNFTAssetInput) As Boolean
        If x.searchType <> searchType Then
            Return False
        End If
        If x.searchPhrase <> searchPhrase Then
            Return False
        End If
        If x.tagIDs Is Nothing AndAlso tagIDs IsNot Nothing OrElse x.tagIDs IsNot Nothing AndAlso tagIDs Is Nothing OrElse Join(x.tagIDs.Cast(Of String).ToArray, ",") <> Join(tagIDs.Cast(Of String).ToArray, "") Then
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
        If x.client Is Nothing AndAlso client IsNot Nothing OrElse x.client IsNot Nothing AndAlso client Is Nothing OrElse Join(x.client.Cast(Of String).ToArray, ",") <> Join(client.Cast(Of String).ToArray, "") Then
            Return False
        End If
        If x.activeStatus Is Nothing AndAlso activeStatus IsNot Nothing OrElse x.activeStatus IsNot Nothing AndAlso activeStatus Is Nothing OrElse Join(x.activeStatus.Cast(Of String).ToArray, ",") <> Join(activeStatus.Cast(Of String).ToArray, "") Then
            Return False
        End If
        If x.lockState <> lockState Then
            Return False
        End If
        If x.includeStats <> includeStats Then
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
End Class


