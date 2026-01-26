Imports System.Data.SqlClient
Imports System.Net
Imports System.Numerics
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Web.Management
Imports System.Windows.Navigation
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto
Imports GlobalStaffingCrypto.Core
Imports GlobalStaffingCrypto.ExchangeService
Imports Soss.Client

<Serializable()>
Public Class SessionBasket
    Public Const CacheName As String = "globalStaffing"
    Public Const CacheNameApps As String = "globalStaffing_apps"
    Public Const CacheNamePlaids As String = "globalStaffing_plaids"
    Public Const CacheNameProfiles As String = "globalStaffing_profiles"
    Public Const CacheNameAvail As String = "globalStaffing_available"
    Public Const CacheNameNotification As String = "globalStaffing_notification"
    Public Const visitorCacheMinutes As Integer = 45
    Public Const tokenCacheMinutes As Integer = 20
    Public Const useIntermediateThreshold As Decimal = 15000
    Public Const SpritzPolygonThreshold As Decimal = 1000000
    Private Shared _cache As NamedCache

    Public Shared ReadOnly Property CN As SqlConnection
        Get
            Return New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
        End Get
    End Property

    Private Shared sharedLock As New Object

    Shared Sub New()
        _cache = Biz.Services.ServiceFactory.GetCache()
    End Sub

    Public Shared ReadOnly Property CurrentSessionID() As String
        Get
            Dim principal = Web.HttpContext.Current.User
            If principal IsNot Nothing AndAlso Not String.IsNullOrEmpty(principal.Identity?.Name) Then
                Return principal.Identity.Name
            Else

                Dim sessId As String = Web.HttpContext.Current.Request.Headers("sid")

                'temp code for old pages to work
                If String.IsNullOrEmpty(sessId) Then
                    Dim sid = HttpContext.Current.Request.Cookies("sid")
                    If sid IsNot Nothing Then
                        sessId = sid.Value
                    End If
                End If
                If String.IsNullOrEmpty(sessId) = False Then
                    Try
                        Dim parts As String() = Split(Common.Decrypt(sessId), "~")
                        sessId = parts(1)
                    Catch ex As Exception
                    End Try
                End If


                If String.IsNullOrEmpty(sessId) = False Then
                    Return sessId
                Else
                    Web.HttpContext.Current.Session.Item("hit") = Now
                    Return Web.HttpContext.Current.Session.SessionID
                End If
            End If
        End Get
    End Property

    Public Shared Function CurrentVisitor() As Visitor
        Dim V As Visitor = Visitor

        If V.IsDirty Then
            Visitor = V
        End If

        Return V
    End Function

    Public Shared Property WaitingURL() As String
        Get
            Dim _waitingURL As String = CType(Web.HttpContext.Current.Items("_waitingURL"), String)

            If _waitingURL <> "" Then
                Return _waitingURL
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Try
                Dim Context As Web.HttpContext = Web.HttpContext.Current
                _waitingURL = cache("url" & CurrentSessionID).ToString
            Catch ex As Exception
                Return ""
            End Try

            Web.HttpContext.Current.Items("_waitingURL") = _waitingURL
            Return _waitingURL
        End Get
        Set(ByVal value As String)
            Dim Context As Web.HttpContext = Web.HttpContext.Current
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            If value IsNot Nothing AndAlso value <> "" Then
                cache.Insert("url" & CurrentSessionID, value, New CreatePolicy(60, True), True, False)
            Else
                If cache.Contains("url" & CurrentSessionID) Then
                    cache.Remove("url" & CurrentSessionID)
                End If
            End If
            Web.HttpContext.Current.Items("_waitingURL") = value
        End Set
    End Property

    Public Shared Property LastAuthontication() As DataItem
        Get
            Dim _LastAuthontication As DataItem = CType(Web.HttpContext.Current.Items("_LastAuthontication"), DataItem)

            If _LastAuthontication IsNot Nothing Then
                Return _LastAuthontication
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Try
                Dim Context As Web.HttpContext = Web.HttpContext.Current
                _LastAuthontication = cache("LastAuthontication" & CurrentSessionID)
            Catch ex As Exception
                Return Nothing
            End Try

            Web.HttpContext.Current.Items("_LastAuthontication") = _LastAuthontication
            Return _LastAuthontication
        End Get
        Set(ByVal value As DataItem)
            Dim Context As Web.HttpContext = Web.HttpContext.Current
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            If value IsNot Nothing Then
                cache.Insert("LastAuthontication" & CurrentSessionID, value, New CreatePolicy(1, True), True, False)
            Else
                If cache.Contains("LastAuthontication" & CurrentSessionID) Then
                    cache.Remove("LastAuthontication" & CurrentSessionID)
                End If
            End If
            Web.HttpContext.Current.Items("_LastAuthontication") = value
        End Set
    End Property

    Public Shared Property SessionData(Key As String, Optional Timeout As Integer = 30) As Object
        Get
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim id As String = "session" & CurrentSessionID & "-" & Key

            Return cache(id)
        End Get
        Set(value As Object)
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim id As String = "session" & CurrentSessionID & "-" & Key

            If value Is Nothing Then
                cache.Remove(id)
            Else
                cache.Insert(id, value, New CreatePolicy(Timeout, True), True, False)
            End If
        End Set
    End Property

    Public Shared Property Visitor() As Visitor
        Get
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            Dim Context As Web.HttpContext = Web.HttpContext.Current
            Dim sessionID As String = CurrentSessionID

            If Context.Items.Contains("vistor" & sessionID) Then
                Return CType(Context.Items("vistor" & sessionID), Visitor)
            End If

            Dim V As Visitor = CType(cache("vistor" & sessionID), Visitor)

            'make sure correct reference is used
            If V IsNot Nothing AndAlso V.isActiveCustomerReady Then
                If V.Customers Is Nothing Then
                    V.ActiveCustomer = Nothing
                Else
                    V.ActiveCustomer = V.Customers.FirstOrDefault(Function(x) x.ID = V.ActiveCustomer.ID)
                End If
            End If

            If V Is Nothing Then
                V = New Visitor()

                If String.IsNullOrEmpty(Context.Request.ServerVariables("HTTP_REFERER")) = False Then
                    V.CameFrom = Context.Request.ServerVariables("HTTP_REFERER")
                Else
                    V.CameFrom = ""
                End If
                V.CameTo = Context.Request.QueryString.ToString
            End If

            If V.IPAddress = "" Then
                Dim ip As String = Context.Request.ServerVariables("HTTP_CF_CONNECTING_IP")
                If String.IsNullOrEmpty(ip) Then
                    ip = Context.Request.ServerVariables("HTTP_X_FORWARDED_FOR")
                    If String.IsNullOrEmpty(ip) Then
                        ip = Context.Request.ServerVariables("REMOTE_ADDR")
                    End If
                End If
                V.IPAddress = ip

                Dim ipLocation As IpLocation = GetLocation(V.IPAddress)
                V.LocationCountry = Context.Request.ServerVariables("HTTP_CF_IPCOUNTRY")
                V.LocationRegion = ipLocation.StateCode
                V.LocationPostal = ipLocation.PostalCode
                V.LocationLon = Val(ipLocation.Lon)
                V.LocationLat = Val(ipLocation.Lat)
            End If

            V.DangerMgr.V = V

            Context.Items("vistor" & sessionID) = V
            Return V
        End Get
        Set(ByVal value As Visitor)
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim Context As Web.HttpContext = Web.HttpContext.Current
            Dim sessionID As String = CurrentSessionID

            If value IsNot Nothing Then
                If value.IsDirty Then
                    value.IsDirty = False
                    value.SessionID = sessionID
                    cache.Insert("vistor" & sessionID, value, New CreatePolicy(visitorCacheMinutes, False, ObjectPreemptionPriority.NotRemovable, Nothing, True), True, False)
                    Dim metadata As New ObjectMetadata()
                    metadata.IndexCollection(0) = New IndexValue("visitor")
                    metadata.IndexCollection(1) = New IndexValue(value.IPAddress)
                    If value.IsLoggedIn Then
                        metadata.IndexCollection(2) = New IndexValue(value.ActiveCustomer.ID)
                    End If
                    cache.SetMetadata("vistor" & sessionID, metadata, True)
                End If
            Else
                If cache.Contains("vistor" & sessionID) Then
                    cache.Remove("vistor" & sessionID)
                End If
            End If

            Context.Items("vistor" & sessionID) = value
        End Set
    End Property

    Public Shared Function LoggedInIntoCustomer(CustomerID As Integer) As List(Of Visitor)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim querySpec As FilterCollection = New FilterCollection()
        querySpec(0) = New IndexValue("visitor")
        querySpec(2) = New IndexValue(CustomerID)
        querySpec.MatchOptions = MatchOptions.MatchAll

        Dim result As ICollection = cache.Query(querySpec)
        Dim output As New List(Of Visitor)
        For Each key As CachedObjectId In result
            output.Add(key.Value)
        Next
        Return output
    End Function

    Private Shared maxMindReader As MaxMind.GeoIP2.DatabaseReader = Nothing
    Public Class IpLocation
        Public CountryCode As String = ""
        Public StateCode As String = ""
        Public PostalCode As String = ""
        Public CountryName As String = ""
        Public StateName As String = ""
        Public City As String = ""
        Public Lat As String = ""
        Public Lon As String = ""
    End Class
    Public Shared Function GetLocation(ByVal IP As String) As IpLocation
        If String.IsNullOrEmpty(IP) OrElse IsLocalAccess() Then
            Return New IpLocation
        End If

        If maxMindReader Is Nothing Then
            maxMindReader = New MaxMind.GeoIP2.DatabaseReader(ConfigurationManager.AppSettings.Item("geoIPFile"))
        End If

        Dim response As New MaxMind.GeoIP2.Responses.CityResponse

        If maxMindReader.TryCity(IP, response) = False Then
            Return New IpLocation
        Else
            Dim output As New IpLocation
            Try
                output.CountryCode = response.Country.IsoCode.ToUpper
                output.CountryName = response.Country.Name
            Catch
            End Try
            Try
                output.StateCode = response.Subdivisions(0).IsoCode.ToLower
                output.StateName = response.Subdivisions(0).Name
            Catch
            End Try
            Try
                output.PostalCode = response.Postal.Code.ToLower
            Catch
            End Try
            Try
                output.City = response.City.Name
            Catch
            End Try
            Try
                If response.Location.HasCoordinates Then
                    output.Lat = response.Location.Latitude
                    output.Lon = response.Location.Longitude
                End If
            Catch
            End Try

            Return output
        End If
    End Function

    Public Shared Property AddressCategories As DataTable
        Get
            Dim DT As DataTable = CType(Web.HttpContext.Current.Items("_AddressCategories"), DataTable)
            If DT IsNot Nothing Then
                Return DT
            End If

            Dim key As String = "addressCategories" & CurrentVisitor.ActiveCustomer.ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            DT = CType(cache.Retrieve(key, False), DataTable)

            If DT Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CurrentVisitor.ActiveCustomer.ID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DT = DB.ExecuteDT(CN, "spGetAddressCategories", params.ToArray)
                        End Using

                        cache.Insert(key, DT, New CreatePolicy(1440, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DT = CType(PollForCachedObj(key), DataTable)
                Catch ex As Exception
                    Throw New Exception("Error getting AddressCategories", ex)
                End Try
            End If

            Web.HttpContext.Current.Items("_AddressCategories") = DT
            Return DT
        End Get
        Set(value As DataTable)
            Dim key As String = "addressCategories" & CurrentVisitor.ActiveCustomer.ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(1440, True), True, False)
            End If
            Web.HttpContext.Current.Items("_AddressCategories") = value
        End Set
    End Property

    Public Shared Property Addresses() As DataTable
        Get
            Dim DT As DataTable = Nothing
            If Web.HttpContext.Current IsNot Nothing Then
                DT = CType(Web.HttpContext.Current.Items("_Addresses" & CurrentVisitor.ActiveCustomer.ID), DataTable)
                If DT IsNot Nothing Then
                    Return DT
                End If
            End If

            DT = Addresses(CurrentVisitor.ActiveCustomer.ID)

            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items("_Addresses" & CurrentVisitor.ActiveCustomer.ID) = DT
            End If

            Return DT
        End Get
        Set(value As DataTable)
            If value Is Nothing Then
                Addresses(CurrentVisitor.ActiveCustomer.ID) = Nothing
                If Web.HttpContext.Current IsNot Nothing Then
                    Web.HttpContext.Current.Items("_Addresses" & CurrentVisitor.ActiveCustomer.ID) = Nothing
                End If
            End If
        End Set
    End Property

    Public Shared Property Addresses(CustomerID As Integer) As DataTable
        Get
            Dim DT As DataTable
            If Web.HttpContext.Current IsNot Nothing Then
                DT = CType(Web.HttpContext.Current.Items("_Addresses" & CustomerID), DataTable)
                If DT IsNot Nothing Then
                    Return DT
                End If
            End If


            Dim key As String = "addresses" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            DT = CType(cache.Retrieve(key, False), DataTable)

            If DT Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CustomerID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DT = DB.ExecuteDT(CN, "spGetAddresses", params.ToArray)
                        End Using

                        cache.Insert(key, DT, New CreatePolicy(1440, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DT = CType(PollForCachedObj(key), DataTable)
                Catch ex As Exception
                    Throw New Exception("Error getting Addresses", ex)
                End Try
            End If

            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items("_Addresses" & CustomerID) = DT
            End If
            Return DT
        End Get
        Set(value As DataTable)
            Dim key As String = "addresses" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(1440, True), True, False)
            End If
            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items("_Addresses" & CustomerID) = value
            End If
        End Set
    End Property

    Public Shared Property Apps() As DataTable
        Get
            Dim DT As DataTable = Nothing
            If Web.HttpContext.Current IsNot Nothing Then
                DT = CType(Web.HttpContext.Current.Items("_Apps"), DataTable)
                If DT IsNot Nothing Then
                    Return DT
                End If
            End If

            DT = Apps(CurrentVisitor.ActiveCustomer.ID)

            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items("_Apps") = DT
            End If

            Return DT
        End Get
        Set(value As DataTable)
            If value Is Nothing Then
                Apps(CurrentVisitor.ActiveCustomer.ID) = Nothing
                If Web.HttpContext.Current IsNot Nothing Then
                    Web.HttpContext.Current.Items("_Apps") = Nothing
                End If
            End If
        End Set
    End Property

    Public Shared Function GetAppById(id As Integer) As App
        Dim app = Apps.Select.Select(Function(x) New App(x)).FirstOrDefault(Function(x) x.id = id)
        If app Is Nothing Then Throw New ApplicationException("Application not found")
        Return app
    End Function

    Public Shared Property Apps(CustomerID As Integer) As DataTable
        Get
            Dim DS As DataSet

            Dim key As String = "Apps" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheNameApps)
            DS = CType(cache.Retrieve(key, False), DataSet)

            If DS Is Nothing OrElse DS.Tables.Count = 0 Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CustomerID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DS = DB.ExecuteDS(CN, "spGetCustomerApps", params.ToArray)
                            DS.RemotingFormat = SerializationFormat.Binary
                            DS.Tables(0).TableName = "Profile"
                            DS.Tables(1).TableName = "Relations"
                            DS.Tables(2).TableName = "Archives"
                            DS.Relations.Add(New DataRelation("Relation", DS.Tables("Profile").Columns("id"), DS.Tables("Relations").Columns("id")))
                            DS.Tables("Profile").PrimaryKey = New DataColumn() {DS.Tables("Profile").Columns("id")}
                            'DS.Relations.Add(New DataRelation("Archive", DS.Tables("Profile").Columns("groupID"), DS.Tables("Archives").Columns("groupID"))) apps might not have groups
                        End Using

                        cache.Insert(key, DS, New CreatePolicy(1440, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DS = CType(PollForCachedObj(key, CacheNameApps), DataSet)
                Catch ex As Exception
                    Throw New Exception("Error getting Apps cid=" & CustomerID, ex)
                End Try
            End If

            Return DS.Tables(0)
        End Get
        Set(value As DataTable)
            Dim key As String = "Apps" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheNameApps)
            If value Is Nothing Then
                cache.Remove(key)
                WalletPoolMgr.bbWalletReset()
                If Web.HttpContext.Current IsNot Nothing Then
                    Web.HttpContext.Current.Items("_Apps") = Nothing
                End If
            End If
        End Set
    End Property
    Public Shared Property AppBB(walletAddress As String, coinCode As String) As BBwallet
        Get
            Dim out As BBwallet = Nothing
            If Web.HttpContext.Current IsNot Nothing Then
                out = CType(Web.HttpContext.Current.Items("_AppBB" & walletAddress), BBwallet)
                If out IsNot Nothing AndAlso out.CoinCode <> "" Then
                    Return out
                ElseIf out IsNot Nothing Then
                    Return Nothing
                End If
            End If

            out = Task.Run(Async Function() Await WalletPoolMgr.bbWallet(walletAddress, coinCode)).GetAwaiter.GetResult()

            If Web.HttpContext.Current IsNot Nothing Then
                If out IsNot Nothing Then
                    Web.HttpContext.Current.Items("_AppBB" & walletAddress) = out
                Else
                    Web.HttpContext.Current.Items("_AppBB" & walletAddress) = New BBwallet
                End If
            End If

            Return out
        End Get
        Set(value As BBwallet)
            If value Is Nothing Then
                WalletPoolMgr.bbWalletReset()
                If Web.HttpContext.Current IsNot Nothing Then
                    Web.HttpContext.Current.Items("_AppBB" & walletAddress) = Nothing
                End If
            End If
        End Set
    End Property

    Public Shared Property TransferRules() As List(Of appTransferRule)
        Get
            Return TransferRules(CurrentVisitor.ActiveCustomer.ID)
        End Get
        Set(value As List(Of appTransferRule))
            TransferRules(CurrentVisitor.ActiveCustomer.ID) = value
        End Set
    End Property
    Public Shared Property TransferRules(CustomerID As Integer) As List(Of appTransferRule)
        Get
            Dim key = $"TransferRules{CustomerID}"
            Dim output = _cache.GetOrAddUsingDS(Of appTransferRule)(key, Function() GetTransferRulesDSImp(CustomerID), 5, True)
            Return output
        End Get
        Set(value As List(Of appTransferRule))
            If value Is Nothing Then
                Dim key As String = $"TransferRules{CustomerID}"
                Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
                cache.Remove(key)

                If Web.HttpContext.Current IsNot Nothing Then
                    Web.HttpContext.Current.Items($"TransferRules{CustomerID}") = Nothing
                End If
            End If
        End Set
    End Property

    Private Shared Function GetTransferRulesDSImp(customerId As Integer) As DataSet
        Dim pl = ParametersList.Create("@customerID", customerId)

        Using cn2 = New SqlConnection(CN.ConnectionString)
            Dim ds = DB.ExecuteDS(cn2, "spGetCustomerTransferRules", pl)
            ds.RemotingFormat = SerializationFormat.Binary
            ds.Tables(0).TableName = "rule"
            ds.Tables(1).TableName = "target"
            ds.Relations.Add(New DataRelation("targets", ds.Tables("rule").Columns("id"), ds.Tables("target").Columns("ruleID")))
            Return ds
        End Using
    End Function


    Public Shared Property NFTInvoiceAddreessLookup() As DataTable
        Get
            Dim DT As DataTable

            Dim key As String = "NFTInvoiceAddreessLookup" & CurrentVisitor.ActiveCustomer.ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            DT = CType(cache.Retrieve(key, False), DataTable)

            If DT Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DT = DB.ExecuteDT(CN, "spGetNftInvoiceAddreessLookup", New SqlParameter() {New SqlParameter("customerID", CurrentVisitor.ActiveCustomer.ID)})
                            DT.RemotingFormat = SerializationFormat.Binary
                            DT.TableName = "lookup"
                        End Using

                        cache.Insert(key, DT, New CreatePolicy(1440, True), True, False)
                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DT = CType(PollForCachedObj(key), DataTable)
                Catch ex As Exception
                    Throw New Exception("Error getting NFTInvoiceAddreessLookup", ex)
                End Try
            End If

            Return DT
        End Get
        Set(value As DataTable)
            Dim key As String = "NFTInvoiceAddreessLookup" & CurrentVisitor.ActiveCustomer.ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            End If
        End Set
    End Property

    Public Shared Property NFTLookup() As DataSet
        Get
            Dim DS As DataSet

            Dim key As String = "nftLookup"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            DS = CType(cache.Retrieve(key, False), DataSet)

            If DS Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DS = DB.ExecuteDS(CN, "spGetNFTLookup", Nothing)
                            DS.RemotingFormat = SerializationFormat.Binary
                            DS.Tables(0).TableName = "nft"
                            DS.Tables(1).TableName = "holder"
                            DS.Tables(2).TableName = "deposits"
                            DS.Relations.Add(New DataRelation("holder", DS.Tables("nft").Columns("id"), DS.Tables("holder").Columns("nftid")))
                            DS.Relations.Add(New DataRelation("deposits", DS.Tables("nft").Columns("id"), DS.Tables("deposits").Columns("nftid")))
                        End Using

                        cache.Insert(key, DS, New CreatePolicy(1440, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DS = CType(PollForCachedObj(key), DataSet)
                Catch ex As Exception
                    Throw New Exception("Error getting NFTLookup", ex)
                End Try
            End If

            Return DS
        End Get
        Set(value As DataSet)
            Dim key As String = "nftLookup"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            End If
        End Set
    End Property

    Public Shared Function NFTMapping(DepositAddress As String, HolderAddress As String, NftID As Integer) As List(Of NFTMapping)
        If NftID > 0 Then
            Return NFTLookup.Tables("nft").Select("id='" & NftID & "'").Select(Function(x) New NFTMapping(x)).ToList
        ElseIf String.IsNullOrEmpty(DepositAddress) = False Then
            Dim output = New List(Of NFTMapping)
            Dim rows = NFTLookup.Tables("deposits").Select("depositAddress='" & DepositAddress & "'")
            If rows.Count > 0 Then
                output.Add(New NFTMapping(rows(0).GetParentRow("deposits")))
            End If
            Return output
        Else
            Dim output = New List(Of NFTMapping)
            Dim rows = NFTLookup.Tables("holder").Select("customerAddress='" & HolderAddress & "'")
            If rows.Count > 0 Then
                Dim x = New NFTMapping(rows(0).GetParentRow("holder"))
                output.Add(x)
            End If
            Return output
        End If
    End Function

    Public Shared Function LoadNFTs(ownerCustomerID As Integer, depositCustomerID As Integer, CustomerAppID As Integer, IncludeCharts As Boolean, IncludeFilters As Boolean, IncludeHistory As Boolean,
                                    searchType As GetNFTAssetInput.eSearchType, searchPhrase As String, tagIDs As List(Of Integer), logicalOperator As GetNFTAssetInput.eLogicalOperator,
                                    locations As List(Of String), brands As List(Of String), models As List(Of String), clients As List(Of Integer), assets As List(Of Integer),
                                    activeStatus As List(Of Integer), lockState As GetNFTAssetInput.eLock, taskState As AccountNFTAsset.eTaskState, id As Integer) As DataSet
        Dim params As New List(Of SqlParameter)

        If id > 0 Then params.Add(New SqlParameter("@id", id))
        If ownerCustomerID > 0 Then params.Add(New SqlParameter("@ownerCustomerID", ownerCustomerID))
        If depositCustomerID > 0 Then params.Add(New SqlParameter("@depositCustomerID", depositCustomerID))
        If CustomerAppID > 0 Then params.Add(New SqlParameter("@appID", CustomerAppID))
        If IncludeCharts Then params.Add(New SqlParameter("@includeHashrate", 1))
        If IncludeFilters Then params.Add(New SqlParameter("@includeFilters", 1))
        If IncludeHistory Then params.Add(New SqlParameter("@includeHistory", 1))
        If tagIDs IsNot Nothing AndAlso tagIDs.Count > 0 Then
            params.Add(New SqlParameter("@tagIDs", String.Join(",", tagIDs.ToArray)))
            params.Add(New SqlParameter("@logicalOperator", logicalOperator))
        End If
        If locations IsNot Nothing AndAlso locations.Count > 0 Then params.Add(New SqlParameter("@locations", String.Join(",", locations.ToArray)))
        If brands IsNot Nothing AndAlso brands.Count > 0 Then params.Add(New SqlParameter("@brands", String.Join(",", brands.ToArray)))
        If models IsNot Nothing AndAlso models.Count > 0 Then params.Add(New SqlParameter("@models", String.Join(",", models.ToArray)))
        If clients IsNot Nothing AndAlso clients.Count > 0 Then params.Add(New SqlParameter("@ownerCustomerIDs", String.Join(",", clients.ToArray)))
        If activeStatus IsNot Nothing AndAlso activeStatus.Count > 0 Then params.Add(New SqlParameter("@activeStatus", String.Join(",", activeStatus.ToArray)))
        If lockState > GetNFTAssetInput.eLock.None Then params.Add(New SqlParameter("@lockState", lockState))
        If taskState > AccountNFTAsset.eTaskState.None Then params.Add(New SqlParameter("@taskState", taskState))
        If assets IsNot Nothing AndAlso assets.Count = 1 Then
            params.Add(New SqlParameter("@assetID", assets(0)))
        ElseIf assets IsNot Nothing AndAlso assets.Count > 1 Then
            params.Add(New SqlParameter("@assets", String.Join(",", assets.ToArray)))
        End If
        If Web.HttpContext.Current IsNot Nothing AndAlso CurrentVisitor.User IsNot Nothing Then
            params.Add(New SqlParameter("@operatorUerId", CurrentVisitor.User?.ID))
        Else
            params.Add(New SqlParameter("@operatorUerId", 0))
        End If

        If searchPhrase <> "" Then
            params.Add(New SqlParameter("@searchPhrase", searchPhrase))
            params.Add(New SqlParameter("@searchType", searchType))
        End If

        Dim CN As SqlConnection = SessionBasket.CN
        Using CN
            Dim DS = DB.ExecuteDS(CN, "spGetNFT", params.ToArray)
            DS.Tables(0).TableName = "nft"
            DS.Tables(1).TableName = "deposits"
            DS.Tables(2).TableName = "details"
            DS.Tables(3).TableName = "customer"
            DS.Tables(4).TableName = "vendorFee"
            DS.Tables(5).TableName = "vendorFeeDetail"
            DS.Tables(6).TableName = "tag"
            DS.Tables(7).TableName = "balance"
            DS.Tables(8).TableName = "attachment"
            DS.Tables(9).TableName = "chart"
            DS.Tables(10).TableName = "filters"
            DS.Tables(11).TableName = "history"
            DS.Tables(12).TableName = "historyAttachment"
            DS.Tables(13).TableName = "task"
            DS.Relations.Add(New DataRelation("deposits", DS.Tables("nft").Columns("id"), DS.Tables("deposits").Columns("nftid")))
            DS.Relations.Add(New DataRelation("details", DS.Tables("nft").Columns("id"), DS.Tables("details").Columns("id")))
            DS.Relations.Add(New DataRelation("customers", DS.Tables("nft").Columns("id"), DS.Tables("customer").Columns("nftid")))
            DS.Relations.Add(New DataRelation("vendorFees", DS.Tables("nft").Columns("id"), DS.Tables("vendorFee").Columns("id")))
            DS.Relations.Add(New DataRelation("vendorFeeDetails", DS.Tables("nft").Columns("id"), DS.Tables("vendorFeeDetail").Columns("id")))
            DS.Relations.Add(New DataRelation("tags", DS.Tables("details").Columns("assetID"), DS.Tables("tag").Columns("assetID")))
            DS.Relations.Add(New DataRelation("charts", DS.Tables("details").Columns("assetID"), DS.Tables("chart").Columns("id")))
            DS.Relations.Add(New DataRelation("history", DS.Tables("details").Columns("assetID"), DS.Tables("history").Columns("assetID")))
            DS.Relations.Add(New DataRelation("balances", DS.Tables("nft").Columns("id"), DS.Tables("balance").Columns("nftid")))
            DS.Relations.Add(New DataRelation("attachmentH", DS.Tables("history").Columns("id"), DS.Tables("historyAttachment").Columns("historyID")))
            DS.Relations.Add(New DataRelation("tasks", DS.Tables("details").Columns("assetID"), DS.Tables("task").Columns("assetID")))
            DS.Relations.Add(New DataRelation("attachmentN", DS.Tables("nft").Columns("id"), DS.Tables("attachment").Columns("nftid")))
            DS.Relations.Add(New DataRelation("attachmentA", DS.Tables("details").Columns("assetID"), DS.Tables("attachment").Columns("assetID")))

            DS.Tables("chart").PrimaryKey = New DataColumn() {DS.Tables("chart").Columns("id")}

            DS.RemotingFormat = SerializationFormat.Binary

            Debug.Print(DB.ConvertToString("spGetNFT", params.ToArray))
            Return DS
        End Using
    End Function

    Public Shared Function GetTeaPoolStats(N As AccountNFT) As List(Of MiningcoreClient.WorkerDetail)
        Return _cache.GetOrAddWithPolling($"poolStats-{N.id}", Function()
                                                                   Dim client = New MiningcoreClient.Client()
                                                                   Dim workers As New List(Of MiningcoreClient.WorkerDetail)
                                                                   Dim pageNum = 0
                                                                   Dim itemsPerPage = 1000
                                                                   Dim h As NFTHarvestData = N.harvestList.FirstOrDefault(Function(x) x.type = eNFTHarvestDataType.Miningcore)
                                                                   While True
                                                                       Dim workersResp As MiningcoreClient.WorkerDetailsResponse = Nothing
                                                                       For tryCount = 1 To 3
                                                                           Try
                                                                               workersResp = client.WorkersAsync(h.accessKey, h.coinCode, pageNum, itemsPerPage).GetAwaiter.GetResult
                                                                               workers.AddRange(workersResp.Workers)

                                                                               If Not workersResp.HasMore Then Exit While
                                                                               pageNum += 1
                                                                               Exit For
                                                                           Catch ex As TaskCanceledException
                                                                               'try again
                                                                           End Try

                                                                           If tryCount = 3 Then
                                                                               Throw New TaskCanceledException($"Failed to get Pool Workers stats {N.id.ToString}")
                                                                           End If
                                                                           Task.Delay(300)
                                                                       Next
                                                                   End While

                                                                   Return workers
                                                               End Function, 2)
    End Function

    Public Shared Property NFTs(includeAssset As Boolean, ID As Integer) As List(Of AccountNFT)
        Get
            Dim ActiveCustomer = CurrentVisitor.ActiveCustomer
            Dim key As String = $"nft{ActiveCustomer.ID}"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            Dim DS = CType(cache.Retrieve(key, False), DataSet)

            If DS Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim r = SessionBasket.Apps.Select("lockedType=" & eAppLockType.NftStorage).FirstOrDefault
                        If r IsNot Nothing Then
                            DS = LoadNFTs(ActiveCustomer.ID, 0, r("id"), False, False, False, 0, "", Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, Nothing, 0, 0, 0)
                            cache.Insert(key, DS, New CreatePolicy(60, True), True, False)
                        End If

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DS = CType(PollForCachedObj(key), DataSet)
                Catch ex As Exception
                    Throw New Exception("Error getting NFTs", ex)
                End Try
            End If

            If DS.Tables("customer").Rows.Count > 0 Then
                Dim rowC = DS.Tables("customer").Rows(0)
                Dim whereC = ""
                If ID > 0 Then
                    whereC = $"id={ID}"
                End If
                Return DS.Tables("nft").Select(whereC).Select(Function(x) New AccountNFT(x, rowC("ownership"), ActiveCustomer.fiatCode, "", rowC("id"), Common.ConvertInteger(rowC("preferredFeeAccountID")), includeAssset, True)).ToList
            Else
                Return New List(Of AccountNFT)
            End If
        End Get
        Set(value As List(Of AccountNFT))
            If value Is Nothing Then
                Dim key As String = "nft" & CurrentVisitor.ActiveCustomer.ID
                Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
                cache.Remove(key)
            End If
        End Set
    End Property

    Public Shared Property NFTLocations(CustomerID As Integer) As DataSet
        Get
            Dim output As DataSet
            output = CType(Web.HttpContext.Current.Items("_nftLocations"), DataSet)
            If output IsNot Nothing Then
                Return output
            End If

            Dim key As String = "nftLocations" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim DS = CType(cache.Retrieve(key, False), DataSet)

            If DS Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim params As New List(Of SqlParameter)

                            params.Add(New SqlParameter("@customerID", CustomerID))
                            DS = DB.ExecuteDS(CN, "spGetCustomerNftLocation", params.ToArray)
                            DS.Tables(0).TableName = "location"
                            DS.Tables(1).TableName = "attachment"
                            DS.Relations.Add(New DataRelation("attachments", DS.Tables("location").Columns("id"), DS.Tables("attachment").Columns("locationID")))
                            DS.RemotingFormat = SerializationFormat.Binary
                        End Using

                        cache.Insert(key, DS, New CreatePolicy(180, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DS = CType(PollForCachedObj(key), DataSet)
                Catch ex As Exception
                    Throw New Exception("Error getting NFT Locations", ex)
                End Try
            End If

            Web.HttpContext.Current.Items("_nftLocations") = DS
            Return DS
        End Get
        Set(value As DataSet)
            If value Is Nothing Then
                Dim key As String = "nftLocations" & CustomerID
                Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
                cache.Remove(key)
            End If
        End Set
    End Property

    Public Shared Property NFTTagsRaw(mode As GetNFTAssetInput.eMode) As DataSet
        Get
            Dim output As DataSet
            output = CType(Web.HttpContext.Current.Items("_NFTTagsRaw"), DataSet)
            If output IsNot Nothing Then
                Return output
            End If

            Dim key As String = $"nfttags-{mode}-{CurrentVisitor.ActiveCustomer.ID}"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim DS = CType(cache.Retrieve(key, False), DataSet)

            If DS Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim params As New List(Of SqlParameter)

                            If mode = GetNFTAssetInput.eMode.Manager Then
                                params.Add(New SqlParameter("@depositCustomerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                            Else
                                params.Add(New SqlParameter("@ownerCustomerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                            End If
                            DS = DB.ExecuteDS(CN, "spGetNFTTags", params.ToArray)
                            DS.Tables(0).TableName = "tags"
                            DS.Tables(1).TableName = "brands"
                            DS.Tables(2).TableName = "models"
                            DS.Tables(3).TableName = "locations"
                            DS.Tables(4).TableName = "clients"
                            DS.RemotingFormat = SerializationFormat.Binary
                        End Using

                        cache.Insert(key, DS, New CreatePolicy(60, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DS = CType(PollForCachedObj(key), DataSet)
                Catch ex As Exception
                    Throw New Exception("Error getting NFT tags", ex)
                End Try
            End If

            Web.HttpContext.Current.Items("_NFTTagsRaw") = DS
            Return DS
        End Get
        Set(value As DataSet)
            If value Is Nothing Then
                Dim key As String = $"nfttags-{mode}-{CurrentVisitor.ActiveCustomer.ID}"
                Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
                cache.Remove(key)

                Web.HttpContext.Current.Items($"_nfttags: {0}:{0}:{0}:{0}") = Nothing
                Web.HttpContext.Current.Items("_NFTTagsRaw") = Nothing
            End If
        End Set
    End Property
    Public Shared Function NFTTags(mode As GetNFTAssetInput.eMode, brands As List(Of String), models As List(Of String), locations As List(Of String), clients As List(Of Integer)) As List(Of AccountNFTAssetTagCategory)
        Dim output As List(Of AccountNFTAssetTagCategory)

        Dim brandsCount = brands?.Count
        Dim modelsCount = models?.Count
        Dim locationsCount = locations?.Count
        Dim clientsCount = clients?.Count

        output = CType(Web.HttpContext.Current.Items($"_nfttags: {brandsCount}:{modelsCount}:{locationsCount}:{clientsCount}"), List(Of AccountNFTAssetTagCategory))
        If output IsNot Nothing Then
            Return output
        End If

        Dim DS = NFTTagsRaw(mode)

        output = New List(Of AccountNFTAssetTagCategory)
        output.Add(New AccountNFTAssetTagCategory With {
                                        .Name = "Tags",
                                        .Tags = DS.Tables("tags").Select().Select(Function(x) New AccountNFTAssetTag() With {.id = x("id"),
                                                            .tag = x("tag").ToString,
                                                            .usedCount = x("count"),
                                                            .color = x("color").ToString,
                                                            .icon = x("icon").ToString,
                                                            .dueDate = Common.ConvertDate(x("dueDate")),
                                                            .displayOrder = Common.ConvertInteger(x("displayOrder"))}).ToList}
                  )

        Dim where As String = ""
        If brandsCount > 0 Then where &= " brand in ('" & String.Join(",", brands.ToArray) & "')"
        If modelsCount > 0 Then where &= If(where <> "", " and ", "") & " name in ('" & String.Join(",", models.ToArray) & "')"
        If clientsCount > 0 Then where &= If(where <> "", " and ", "") & " id in (" & String.Join(",", clients.ToArray) & ")"
        If locationsCount > 0 Then where &= If(where <> "", " and ", "") & " locationName in ('" & String.Join(",", locations.ToArray) & "')"

        output.Add(New AccountNFTAssetTagCategory With {
                                        .Name = "Brands",
                                        .Tags = DS.Tables("brands").Select(where).Select(Function(x) New AccountNFTAssetTag() With {.id = x("brand").ToString, .tag = x("brand").ToString}).ToList}
                  )
        output.Add(New AccountNFTAssetTagCategory With {
                                        .Name = "Models",
                                        .Tags = DS.Tables("models").Select(where).Select(Function(x) New AccountNFTAssetTag() With {.id = x("name").ToString, .tag = x("name").ToString, .parent = x("brand").ToString}).ToList}
                  )
        output.Add(New AccountNFTAssetTagCategory With {
                                        .Name = "Locations",
                                        .Tags = DS.Tables("locations").Select(where).Select(Function(x) New AccountNFTAssetTag() With {.id = x("id").ToString, .tag = x("name").ToString}).ToList}
                  )
        output.Add(New AccountNFTAssetTagCategory With {
                                        .Name = "Clients",
                                        .Tags = DS.Tables("clients").Select(where).Select(Function(x) New AccountNFTAssetTag() With {.id = x("id"), .tag = x("user").ToString, .tag2 = x("customer"), .parent = x("locationName").ToString}).ToList}
                  )

        output.Add(New AccountNFTAssetTagCategory With {
                                        .Name = "Status",
                                        .Tags = (New AccountNFTAssetTag() {New AccountNFTAssetTag() With {.id = AccountNFTAsset.eActiveStatus.Active, .tag = AccountNFTAsset.eActiveStatus.Active.ToString},
                                                                           New AccountNFTAssetTag() With {.id = AccountNFTAsset.eActiveStatus.Inactive, .tag = AccountNFTAsset.eActiveStatus.Inactive.ToString},
                                                                           New AccountNFTAssetTag() With {.id = AccountNFTAsset.eActiveStatus.PartialActive, .tag = AccountNFTAsset.eActiveStatus.PartialActive.ToString}
                                                }).ToList
                                        }
                  )

        output.Add(New AccountNFTAssetTagCategory With {
                                        .Name = "Task",
                                        .Tags = (New AccountNFTAssetTag() {New AccountNFTAssetTag() With {.id = AccountNFTAsset.eTaskState.NoTask, .tag = AccountNFTAsset.eTaskState.NoTask.ToString},
                                                                           New AccountNFTAssetTag() With {.id = AccountNFTAsset.eTaskState.OpenTask, .tag = AccountNFTAsset.eTaskState.OpenTask.ToString},
                                                                           New AccountNFTAssetTag() With {.id = AccountNFTAsset.eTaskState.ClosedTask, .tag = AccountNFTAsset.eTaskState.ClosedTask.ToString}
                                                }).ToList
                                        }
                  )

        Web.HttpContext.Current.Items($"_nfttags:{brandsCount}:{modelsCount}:{locationsCount}:{clientsCount}") = output
        Return output
    End Function

    Public Shared Property GetNFTClients(CustomerID As Integer) As List(Of AccountNFTAssetTag)
        Get
            Dim output As List(Of AccountNFTAssetTag)
            output = CType(Web.HttpContext.Current.Items("_GetNFTClients"), List(Of AccountNFTAssetTag))
            If output IsNot Nothing Then
                Return output
            End If

            Dim key As String = "nftclients" & CurrentVisitor.ActiveCustomer.ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim Dt = CType(cache.Retrieve(key, False), DataTable)

            If Dt Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim params As New List(Of SqlParameter)

                            params.Add(New SqlParameter("@customerID", SessionBasket.CurrentVisitor.ActiveCustomer.ID))
                            Dt = DB.ExecuteDT(CN, "spGetNFTClients", params.ToArray)
                            Dt.TableName = "clients"
                            Dt.RemotingFormat = SerializationFormat.Binary
                        End Using

                        cache.Insert(key, Dt, New CreatePolicy(60, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    Dt = CType(PollForCachedObj(key), DataTable)
                Catch ex As Exception
                    Throw New Exception("Error getting NFT GetNFTClients", ex)
                End Try
            End If

            output = Dt.Select.Select(Function(x) New AccountNFTAssetTag With {.id = x("nftID"), .tag = x("user").ToString, .tag2 = x("name").ToString, .parent = x("id").ToString}).ToList
            Web.HttpContext.Current.Items("_GetNFTClients") = output
            Return output
        End Get
        Set(value As List(Of AccountNFTAssetTag))
            If value Is Nothing Then
                Dim key As String = "nftclients" & CustomerID
                Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
                cache.Remove(key)
            End If
        End Set

    End Property

    Public Shared Property Plaids() As DataSet
        Get
            Dim DS As DataSet = CType(Web.HttpContext.Current.Items("_Plaids"), DataSet)
            If DS IsNot Nothing Then
                Return DS
            End If

            DS = Plaids(CurrentVisitor.ActiveCustomer.ID)
            Web.HttpContext.Current.Items("_Plaids") = DS
            Return DS
        End Get
        Set(value As DataSet)
            Plaids(CurrentVisitor.ActiveCustomer.ID) = value
            If value Is Nothing Then
                Web.HttpContext.Current.Items("_Plaids") = Nothing
            End If
        End Set
    End Property
    Public Shared Property Plaids(CustomerID As Integer) As DataSet
        Get
            Dim DS As DataSet

            Dim key As String = "Plaids" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheNamePlaids)
            DS = CType(cache.Retrieve(key, False), DataSet)

            If DS Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CustomerID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DS = DB.ExecuteDS(CN, "spGetCustomerPlaids", params.ToArray)
                            DS.Tables(0).TableName = "Plaid"
                            DS.Tables(1).TableName = "Account"
                            DS.Relations.Add(New DataRelation("Account", DS.Tables("Plaid").Columns("id"), DS.Tables("Account").Columns("tokenID")))
                            DS.RemotingFormat = SerializationFormat.Binary
                        End Using

                        cache.Insert(key, DS, New CreatePolicy(1440, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DS = CType(PollForCachedObj(key, CacheNamePlaids), DataSet)
                Catch ex As Exception
                    Throw New Exception("Error getting Plaids", ex)
                End Try
            End If

            Return DS
        End Get
        Set(value As DataSet)
            Dim key As String = "Plaids" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheNamePlaids)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(1440, True), True, False)
            End If
        End Set
    End Property

    Private Shared lock As New Threading.SemaphoreSlim(1, 1)

    Public Shared Async Function ProfilesForCustomerAsync(CustomerID As Integer) As Threading.Tasks.Task(Of DataSet)
        Dim DS As DataSet

        'If Not Await lock.WaitAsync(15000).ConfigureAwait(False) Then
        '    Throw New Exception("Error getting Profile lock")
        'End If
        Try

            Dim key As String = "profiles" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheNameProfiles)
            DS = TryCast(cache.Retrieve(key, False), DataSet)

            If DS Is Nothing Then
                Dim doPoll As Boolean = False
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CustomerID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DS = Await DB.ExecuteDSAsync(CN, "spGetProfiles", params.ToArray).ConfigureAwait(False)
                        End Using

                        DS.RemotingFormat = SerializationFormat.Binary

                        cache.Insert(key, DS, New CreatePolicy(1440, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    doPoll = True
                Catch ex As Exception
                    Throw New Exception("Error getting Profiles. CustomerID: " & CustomerID, ex)
                End Try
                If doPoll Then DS = TryCast(Await PollForCachedObjAsync(key, CacheNameProfiles), DataSet)
            End If

            Return DS

        Finally
            'lock.Release()
        End Try

    End Function

    Public Shared Sub ResetProfilesForCustomer(CustomerID As Integer)
        Dim key As String = "profiles" & CustomerID
        Dim cache As NamedCache = CacheFactory.GetCache(CacheNameProfiles)
        cache.Remove(key)
    End Sub
    Public Shared Property Profiles() As DataTable
        Get
            Dim DT As DataTable

            If HttpContext.Current IsNot Nothing Then
                DT = CType(Web.HttpContext.Current.Items("_Profiles"), DataTable)
                If DT IsNot Nothing Then
                    Return DT
                End If
            End If

            Dim ds = ProfilesForCustomerAsync(CurrentVisitor.ActiveCustomer.ID).GetAwaiter().GetResult()
            DT = ds.Tables(0)
            If HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items("_Profiles") = DT
            End If
            Return DT
        End Get
        Set(value As DataTable)
            Dim cache As NamedCache = CacheFactory.GetCache(CacheNameProfiles)
            If value Is Nothing Then
                ResetProfilesForCustomer(CurrentVisitor.ActiveCustomer.ID)
                If HttpContext.Current IsNot Nothing Then
                    Web.HttpContext.Current.Items("_Profiles") = Nothing
                End If
            Else
                Dim key As String = "profiles" & CurrentVisitor.ActiveCustomer.ID
                cache.Insert(key, value, New CreatePolicy(1440, True), True, False)
            End If
        End Set
    End Property

    Public Shared Property Users() As DataSet
        Get
            Dim key As String = "users" & CurrentVisitor.ActiveCustomer.ID

            Dim DS As DataSet

            DS = CType(Web.HttpContext.Current.Items("_Users"), DataSet)
            If DS IsNot Nothing Then
                Return DS
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            DS = TryCast(cache.Retrieve(key, False), DataSet)

            If DS Is Nothing Then
                Dim doPoll As Boolean = False
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CurrentVisitor.ActiveCustomer.ID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DS = DB.ExecuteDS(CN, "spGetUser", params.ToArray)
                        End Using

                        DS.RemotingFormat = SerializationFormat.Binary
                        DS.Tables(0).TableName = "User"
                        DS.Tables(1).TableName = "Permission"
                        DS.Relations.Add("Permissions", DS.Tables("User").Columns("id"), DS.Tables("Permission").Columns("userID"))

                        cache.Insert(key, DS, New CreatePolicy(60, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    doPoll = True
                Catch ex As Exception
                    Throw New Exception("Error getting Users. CustomerID: " & CurrentVisitor.ActiveCustomer.ID, ex)
                End Try
                If doPoll Then DS = TryCast(PollForCachedObj(key), DataSet)
            End If

            Web.HttpContext.Current.Items("_Users") = DS
            Return DS
        End Get
        Set(value As DataSet)
            Dim key As String = "users" & CurrentVisitor.ActiveCustomer.ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
                If HttpContext.Current IsNot Nothing Then
                    Web.HttpContext.Current.Items("_Users") = Nothing
                End If
            Else
                cache.Insert(key, value, New CreatePolicy(60, True), True, False)
                If HttpContext.Current IsNot Nothing Then
                    Web.HttpContext.Current.Items("_Users") = value
                End If
            End If
        End Set
    End Property

    Public Shared Async Function DepositScheduleAsync(CustomerID As Integer) As Threading.Tasks.Task(Of DataTable)
        Dim DT As DataTable

        Dim key As String = "depositSchedule" & CustomerID
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        DT = TryCast(cache.Retrieve(key, False), DataTable)

        If DT Is Nothing Then
            Dim doPoll As Boolean = False
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@customerID", CustomerID))
                    Dim CN As SqlConnection = SessionBasket.CN
                    Using CN
                        DT = Await DB.ExecuteDTAsync(CN, "spGetDepostSchedule", params.ToArray).ConfigureAwait(False)
                    End Using


                    cache.Insert(key, DT, New CreatePolicy(1440, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                doPoll = True
            Catch ex As Exception
                Throw New Exception("Error getting DepositSchedule", ex)
            End Try
            If doPoll Then DT = TryCast(Await PollForCachedObjAsync(key), DataTable)
        End If

        Return DT
    End Function
    Public Shared Async Function AllDepositSchedulesAsync() As Threading.Tasks.Task(Of DataTable)
        Dim DT As DataTable

        Dim key As String = "allDepositSchedules"
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        DT = TryCast(cache.Retrieve(key, False), DataTable)

        If DT Is Nothing Then
            Dim doPoll As Boolean = False
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@customerID", -1))
                    Dim CN As SqlConnection = SessionBasket.CN
                    Using CN
                        DT = Await DB.ExecuteDTAsync(CN, "spGetDepostSchedule", params.ToArray).ConfigureAwait(False)
                    End Using


                    cache.Insert(key, DT, New CreatePolicy(1440, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                doPoll = True
            Catch ex As Exception
                Throw New Exception("Error getting DepositSchedule", ex)
            End Try
            If doPoll Then DT = TryCast(Await PollForCachedObjAsync(key), DataTable)
        End If

        Return DT
    End Function

    Public Shared Sub ResetDepositSchedule(CustomerID As Integer)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim key As String = "depositSchedule" & CustomerID
        cache.Remove(key)
        cache.Remove("allDepositSchedules")
    End Sub
    Public Shared Property DepositSchedule() As DataTable
        Get
            Dim DT As DataTable = CType(Web.HttpContext.Current.Items("_DepositSchedule"), DataTable)
            If DT IsNot Nothing Then
                Return DT
            End If

            DT = DepositScheduleAsync(CurrentVisitor.ActiveCustomer.ID).GetAwaiter().GetResult()
            Web.HttpContext.Current.Items("_DepositSchedule") = DT
            Return DT
        End Get
        Set(value As DataTable)
            Dim key As String = "depositSchedule" & CurrentVisitor.ActiveCustomer.ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
                cache.Remove("allDepositSchedules")
                Web.HttpContext.Current.Items("_DepositSchedule") = Nothing
            Else
                cache.Insert(key, value, New CreatePolicy(1440, True), True, False)
            End If
        End Set
    End Property

    Public Shared Property Schedules() As DataTable
        Get
            Dim DT As DataTable = CType(Web.HttpContext.Current.Items("_Schedules"), DataTable)
            If DT IsNot Nothing Then
                Return DT
            End If


            Dim key As String = "schedules" & CurrentVisitor.ActiveCustomer.ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            DT = CType(cache.Retrieve(key, False), DataTable)

            If DT Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CurrentVisitor.ActiveCustomer.ID))
                        params.Add(New SqlParameter("@notActive", 1))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DT = DB.ExecuteDT(CN, "spGetSchedules", params.ToArray)
                        End Using


                        cache.Insert(key, DT, New CreatePolicy(1440, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DT = CType(PollForCachedObj(key), DataTable)
                Catch ex As Exception
                    Throw New Exception("Error getting Schedules", ex)
                End Try
            End If

            Web.HttpContext.Current.Items("_Schedules") = DT
            Return DT
        End Get
        Set(value As DataTable)
            Dim key As String = "schedules" & CurrentVisitor.ActiveCustomer.ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(1440, True), True, False)
            End If
        End Set
    End Property

    Public Shared Sub ResetAvailableFunds(CustomerID As Integer, WalletAddress As String, CoinCode As String)
        Dim key As String = "AvailableFunds" & CustomerID & "-" & WalletAddress.ToLower & "-" & CoinCode.ToUpper
        Dim cache As NamedCache = CacheFactory.GetCache(CacheNameAvail)
        cache.Remove(key)
    End Sub
    Public Shared Sub SetAvailableFunds(CustomerID As Integer, AccountID As Integer, WalletAddress As String, CoinCode As String, usdAmount As Decimal, coinAmount As Decimal)
        Dim key As String = "AvailableFunds" & CustomerID & "-" & WalletAddress.ToLower & "-" & CoinCode.ToUpper
        Dim cache As NamedCache = CacheFactory.GetCache(CacheNameAvail)

        Dim pList As New List(Of SqlParameter)
        pList.Add(New SqlParameter("@id", -1))
        pList.Add(New SqlParameter("@customerID", CustomerID))
        pList.Add(New SqlParameter("@accountID", AccountID))
        pList.Add(New SqlParameter("@createDate", Now))
        pList.Add(New SqlParameter("@currency", CoinCode))
        pList.Add(New SqlParameter("@amountFiat", usdAmount))
        pList.Add(New SqlParameter("@amountCoin", coinAmount))
        pList.Add(New SqlParameter("@pending", 0))
        DB.ExecuteDT(CN, "spSaveCustomerAccountBankBalance", pList.ToArray())

        Dim Item As New DataItem() With {.Value = usdAmount, .ID = CoinCode}
        cache.Insert(key, Item, New CreatePolicy(3, True), True, False)

        ResetAvailableFunds(CustomerID, WalletAddress, CoinCode)
    End Sub
    'Public Shared Function AvailableFunds() As Decimal
    '    Dim wallet As Account = CurrentVisitor()?.ActiveCustomer?.EntryWallet
    '    Return AvailableFunds(CurrentVisitor()?.ActiveCustomer?.ID, wallet.Address, wallet.CoinCode).availableFiat
    'End Function
    Public Shared Function AvailableFunds(WalletAddress As String, CoinCode As String) As Decimal
        Return AvailableFunds(CurrentVisitor()?.ActiveCustomer?.ID, WalletAddress, CoinCode).availableFiat
    End Function
    Public Shared Function AvailableFunds(CustomerID As Integer, WalletAddress As String, CoinCode As String) As WalletBalance
        If String.IsNullOrEmpty(WalletAddress) Then
            Return New WalletBalance
        End If

        Dim W As Account = Nothing
        Dim Customer As Customer = Nothing
        If Web.HttpContext.Current IsNot Nothing AndAlso CurrentVisitor() IsNot Nothing AndAlso CurrentVisitor.isActiveCustomerReady Then 'website
            Customer = CurrentVisitor.ActiveCustomer
            W = Customer.Accounts.FindAccount(WalletAddress, CoinCode)
            If CoinCode = "" Then
                CoinCode = W.CoinCode
            End If
        End If

        Dim key As String = "AvailableFunds" & CustomerID & "-" & WalletAddress.ToLower & "-" & CoinCode.ToUpper

        Dim Item As WalletBalance = Nothing
        If Web.HttpContext.Current IsNot Nothing Then
            Item = CType(Web.HttpContext.Current.Items(key), WalletBalance)
            If Item IsNot Nothing Then
                Return Item
            End If
        End If


        Dim cache As NamedCache = CacheFactory.GetCache(CacheNameAvail)
        Item = CType(cache.Retrieve(key, False), WalletBalance)

        If Item Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@customerID", CustomerID))
                    params.Add(New SqlParameter("@walletAddress", WalletAddress))
                    params.Add(New SqlParameter("@coinCode", CoinCode))
                    Dim CN As SqlConnection = SessionBasket.CN
                    Using CN
                        Dim DT = DB.ExecuteDT(CN, "spGetAvailable", params.ToArray)

                        Dim value As Decimal = Math.Floor(DT.Rows(0)("availableFiat") * 100) / 100
                        'Dim coin = New CryptoCoin With {.CoinCode = CoinCode}

                        Item = New WalletBalance() With {.CoinCode = CoinCode,
                                                        .availableCoin = DT.Rows(0)("availableCoin"), 'value3
                                                        .WalletAddress = WalletAddress,
                                                        .availableFiat = If(value < 0, 0, value), 'value
                                                        .waitingTransaction = DT.Rows(0)("waitingTransaction"), 'value2
                                                        .interestFiatPending = DT.Rows(0)("interestFiatPending"),
                                                        .Total = DT.Rows(0)("amountFiatTotal"),
                                                        .Dt = Common.ConvertDate(DT.Rows(0)("dt").ToString),
                                                        .Earned = DT.Rows(0)("amountEarned")
                                                        }

                    End Using

                    If Customer IsNot Nothing AndAlso W IsNot Nothing AndAlso Item.CoinCode <> Customer.coinCode Then
                        If Item.availableCoin > 0 Then
                            Item.availableFiat = CDec(Task.Run(Async Function() Await GlobalStaffing.CoinRates.ConvertAmountAsync(Item.CoinCode, Customer.fiatCode, Item.availableCoin)).GetAwaiter.GetResult())
                        Else
                            Item.availableFiat = 0
                        End If
                    End If
                    cache.Insert(key, Item, New CreatePolicy(3, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                Item = CType(PollForCachedObj(key, CacheNameAvail), WalletBalance)
            Catch ex As Exception
                Throw New Exception("Error getting AvailableFunds", ex)
            End Try
        End If

        If Web.HttpContext.Current IsNot Nothing Then
            Web.HttpContext.Current.Items(key) = Item
        End If
        Return Item

    End Function

    'Public Shared Function PlaidBankAccounts() As List(Of DataItem)
    '    Dim id As Integer = CurrentVisitor()?.ActiveCustomer?.ID

    '    If id <= 0 Then
    '        Return Nothing
    '    End If

    '    Dim accounts As List(Of DataItem) = CType(Web.HttpContext.Current.Items("PlaidBankAccounts"), List(Of DataItem))

    '    If accounts IsNot Nothing Then
    '        Return accounts
    '    End If

    '    Dim key As String = "PlaidBankAccounts" & id
    '    Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
    '    accounts = CType(cache.Retrieve(key, False), List(Of DataItem))

    '    If accounts Is Nothing Then
    '        Try
    '            cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

    '            Try
    '                accounts = New List(Of DataItem)

    '                Dim apiClient = New PlaidApiClient.ApiClient(PlaidTokenController.PlaidEnv, PlaidTokenController.client_id, PlaidTokenController.Secret, PlaidTokenController.PLAID_PUBLIC_KEY)

    '                Dim DT As DataTable = DB.ExecuteDT(CN, "spGetPlaidTokens", New SqlParameter() {New SqlParameter("customerID", id)})
    '                For Each R As DataRow In DT.Rows
    '                    Dim plaidAccounts As PlaidApiClient.Models.ListAccountsResponse = apiClient.ListAccounts(R("accessToken").ToString)
    '                    For Each A In plaidAccounts.accounts
    '                        Dim X As New DataItem With {.ID = A.account_id, .Value = A.name, .Value2 = A.mask, .Value3 = R("company").ToString, .Value4 = R("institutionName").ToString}
    '                        accounts.Add(X)
    '                    Next
    '                Next

    '                cache.Insert(key, accounts, New CreatePolicy(120, True), True, False)

    '            Catch ex As Exception
    '                Throw New Exception("Populate Cache Error", ex)
    '            Finally
    '                cache.Remove("lock-" & key)
    '            End Try
    '        Catch ex As Soss.Client.ObjectExistsException
    '            accounts = CType(PollForCachedObj(key), List(Of DataItem))
    '        Catch ex As Exception
    '            Throw New Exception("Error getting PlaidBankAccounts", ex)
    '        End Try
    '    End If


    '    Web.HttpContext.Current.Items("PlaidBankAccounts") = accounts
    '    Return accounts

    'End Function

    'Public Shared Sub ResetPlaidBankAccounts()
    '    Dim id As Integer = CurrentVisitor()?.ActiveCustomer?.ID

    '    If id <= 0 Then
    '        Return
    '    End If

    '    Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
    '    cache.Remove("PlaidBankAccounts" & id)
    '    Web.HttpContext.Current.Items("PlaidBankAccounts") = Nothing
    'End Sub


    Public Shared Sub ResetExchangeBankAccounts(APIKey As String)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        cache.Remove("ExchangeBankAccounts" & APIKey)
        Web.HttpContext.Current.Items("ExchangeBankAccounts") = Nothing
    End Sub

    Public Shared Function ExchangeBankAccounts(ExchangeID As ExchangeService.Exchange, APIKey As String, SecretID As String, Proxy As String) As List(Of DataItem)
        Dim id As Integer = CurrentVisitor()?.ActiveCustomer?.ID

        If id <= 0 Then
            Return Nothing
        End If

        If APIKey = "" Then
            Return Nothing
        End If

        Dim accounts As List(Of DataItem) = CType(Web.HttpContext.Current.Items("ExchangeBankAccounts"), List(Of DataItem))

        If accounts IsNot Nothing Then
            Return accounts
        End If

        Dim key As String = "ExchangeBankAccounts" & APIKey
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        accounts = CType(cache.Retrieve(key, False), List(Of DataItem))

        If accounts Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    accounts = New List(Of DataItem)

                    'If ExchangeID = ExchangeService.Exchange.SendWyreExternal Then
                    '    Dim CN As SqlConnection = SessionBasket.CN
                    '    Dim DT As DataTable
                    '    Using CN
                    '        DT = DB.ExecuteDT(CN, "spGetWithdrawBanks", New SqlParameter() {New SqlParameter("@appID", APIKey)})
                    '    End Using

                    '    For Each R As DataRow In DT.Rows
                    '        accounts.Add(New DataItem With {.Value3 = 1,
                    '                     .ID = R("id"),
                    '                     .Value = R("beneficiaryCompanyName") & " " & Right(R("accountNumber").ToString, 4),
                    '                     .Value2 = "<strong class='d-block'>Beneficiary:</strong>
                    '                             " & R("beneficiaryName").ToString & "<br/>
                    '                             " & R("beneficiaryCompanyName").ToString & "<br/>
                    '                             " & R("country").ToString & "<br/>
                    '                             " & R("beneficiaryAddress").ToString & If(R("beneficiaryAddress2").ToString <> "", "<br/>" & R("beneficiaryAddress2").ToString, "") & "<br/>
                    '                             " & R("beneficiaryCity").ToString & "<br/>
                    '                             <br/><strong class='d-block'>Company:</strong>                                                 
                    '                             <u>Ein/Tin</u>: " & R("beneficiaryEinTin").ToString & "<br/>
                    '                             <u>Phone</u>: " & R("beneficiaryPhoneNumber").ToString & "<br/>
                    '                             <u>Landline</u>: " & R("beneficiaryLandlineNumber").ToString & "<br/>
                    '                             <u>Email</u>: " & R("beneficiaryEmailAddress").ToString & "<br/>
                    '                             <br/><strong class='d-block'><u>Bank:</u></strong>
                    '                             <u>Type</u>: " & If(R("beneficiaryType").ToString = "0", "Individual", "Corporate") & "<br/>
                    '                             <u>Currency</u>: " & R("currency").ToString & "<br/>
                    '                             <u>Name</u>: " & R("firstNameOnAccount").ToString & " " & R("lastNameOnAccount").ToString & "<br/>
                    '                             <u>Account Number</u>: " & R("accountNumber").ToString & "<br/>
                    '                             <u>Routing Number</u>: " & R("routingNumber").ToString & "<br/>
                    '                             <u>SwiftBic</u>: " & R("swiftBic").ToString & "<br/>
                    '                             <u>AccountType</u>: " & If(R("accountType").ToString = "0", "Checking", "Saving") & "<br/>"
                    '                       })

                    '    Next
                    'Else
                    If ExchangeID = ExchangeService.Exchange.Binance Then
                        'no banks in binance
                    Else
                        If SecretID = "" Then
                            Return Nothing
                        End If

                        Dim secretKey As String

                        If SecretID.Length > 70 Then
                            Dim vault As New VaultClient.DataManager(Nothing) With {
                            .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                            .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                            .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

                            Try
                                secretKey = vault.GetString(0, New VaultClient.StorageKey(SecretID))
                            Catch ex As Exception
                                If ex.ToString.Contains("Length of the data to decrypt is invalid") Then ' might be brand new yet unencrypted key
                                    secretKey = SecretID
                                Else
                                    Throw New Exception("Error connecting vault", ex)
                                End If
                            End Try
                        Else
                            secretKey = SecretID
                        End If

                        Dim ec As New ExchangeService.TokensExchangeServiceClient()
                        Dim res As ExchangeService.ListBankAccountsResult = ec.ListBankAccounts(New ExchangeService.ListBankAccountsRequest _
                                                                                                With {.Exchange = ExchangeID,
                                                                                                      .ExchangeApi = New ExchangeService.ExchangeApi With {.ApiKey = APIKey, .ApiSecret = secretKey},
                                                                                                      .Proxy = New ExchangeService.ProxyAccount With {.RawData = Proxy}
                                                                                                })


                        For Each a As ExchangeService.BankAccount In res.Accounts
                            accounts.Add(New DataItem With {.Value3 = 2,
                                                    .ID = a.Id,
                                                    .Value = If(a.Status.ToString.ToLower <> "active", "( " & a.Status & ") ", "") & a.Name,
                                                    .Value2 = a.Name})
                        Next
                    End If

                    cache.Insert(key, accounts, New CreatePolicy(120, True), True, False)

                Catch ex As Exception
                    Throw New gsException("Error retriving Banks: " & ex.Message)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                accounts = CType(PollForCachedObj(key), List(Of DataItem))
            Catch ex As Exception
                If ex.ToString.Contains("Unauthorized") Then
                    Throw New Exception("Error getting ExchangeBankAccounts - Unauthorized", ex)
                Else
                    Throw New Exception("Error getting ExchangeBankAccounts", ex)
                End If
            End Try
        End If


        Web.HttpContext.Current.Items("ExchangeBankAccounts") = accounts
        Return accounts

    End Function

    'Public Shared Sub ResetExchangeBalances()
    '    ResetExchangeBalances(CurrentVisitor()?.ActiveCustomer?.ID)
    'End Sub
    'Public Shared Sub ResetExchangeBalances(CustomerID As String)
    '    Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
    '    cache.Remove("ExchangeBalances" & CustomerID)
    'End Sub

    'Public Shared Function ExchangeBalances() As List(Of DataItem)
    '    Dim id As Integer = CurrentVisitor()?.ActiveCustomer?.ID
    '    Dim APIKey As String = CurrentVisitor()?.ActiveCustomer?.APIKey
    '    Dim SecretID As String = CurrentVisitor()?.ActiveCustomer?.SecretKeyID
    '    Dim Proxy As String = CurrentVisitor()?.ActiveCustomer?.Proxy

    '    If id <= 0 Then
    '        Return Nothing
    '    End If

    '    Dim balance As List(Of DataItem) = CType(Web.HttpContext.Current.Items("ExchangeBalances"), List(Of DataItem))

    '    If balance IsNot Nothing Then
    '        Return balance
    '    End If

    '    Dim key As String = "ExchangeBalances" & id
    '    Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
    '    balance = CType(cache.Retrieve(key, False), List(Of DataItem))

    '    If balance Is Nothing Then

    '        Try
    '            cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

    '            Try
    '                balance = New List(Of DataItem)
    '                Dim CN As SqlConnection = SessionBasket.CN
    '                Dim DT As DataTable
    '                Using CN
    '                    DT = DB.ExecuteDT(CN, "spGetAgreements", New SqlParameter() {New SqlParameter("@customerID", id), New SqlParameter("@pending", 1)})
    '                End Using


    '                Dim pending As Decimal = 0
    '                Dim rows As DataRow() = DT.Select("source=3")
    '                If rows.Count > 0 Then pending = rows(0)("amount")
    '                balance.Add(New DataItem With {.ID = "wallet", .Value = 0, .Value2 = pending})


    '                Dim W = CurrentVisitor()?.ActiveCustomer?.Accounts.FirstOrDefault(Function(x) x.Type = eAccountType.IncomeWallet)
    '                If W IsNot Nothing Then
    '                    'TODO Nick - refactor code to search coins by network
    '                    Dim C = SessionBasket.CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) If(W.IsBB, x.Key = "BBUSDC-BB", x.Key = "USDC-ETH")).Value
    '                    Dim address = If(W.IsBB, W.bbWallet, W.Address)
    '                    Dim temp As Decimal = CDec(Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(address, C)).GetAwaiter.GetResult())
    '                    Dim usdcAmount As Decimal = temp / CDec(Math.Pow(10, C.Decimals))
    '                    balance.Add(New DataItem With {.ID = "usdcWallet" & W.Address, .Value = usdcAmount, .Value2 = 0})
    '                End If


    '                If APIKey <> "" Then

    '                    Dim vault As New VaultClient.DataManager(Nothing) With {
    '                        .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
    '                        .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
    '                        .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

    '                    Dim secretKey As String = vault.GetString(0, New VaultClient.StorageKey(SecretID))
    '                    Dim ec As New ExchangeService.TokensExchangeServiceClient()
    '                    Dim res As ExchangeService.GetBalancesResult
    '                    Try
    '                        res = ec.GetBalances(New ExchangeService.GetBalancesRequest _
    '                                With {.Exchange = ExchangeService.Exchange.Coinbase,
    '                                        .ExchangeApi = New ExchangeService.ExchangeApi With {.ApiKey = APIKey, .ApiSecret = secretKey},
    '                                        .Proxy = New ExchangeService.ProxyAccount With {.RawData = Proxy}
    '                                })
    '                    Catch ex As Exception
    '                        res = Nothing
    '                    End Try

    '                    If res IsNot Nothing Then
    '                        For Each a As ExchangeService.BalanceInfo In res.Balances
    '                            rows = DT.Select("source=" & If(a.Asset = "USD", "1", "2"))
    '                            pending = 0
    '                            If rows.Count > 0 Then pending = rows(0)("amount")

    '                            balance.Add(New DataItem With {.ID = a.Asset, .Value = Math.Max(0, a.Balance - 1), .Value2 = pending})
    '                        Next
    '                    End If

    '                End If
    '                cache.Insert(key, balance, New CreatePolicy(5, True), True, False)

    '            Catch ex As Exception
    '                Throw New Exception("Populate Cache Error", ex)
    '            Finally
    '                cache.Remove("lock-" & key)
    '            End Try
    '        Catch ex As Soss.Client.ObjectExistsException
    '            balance = CType(PollForCachedObj(key), List(Of DataItem))
    '        Catch ex As Exception
    '            Throw New Exception("Error getting ExchangeBalances", ex)
    '        End Try
    '    End If


    '    Web.HttpContext.Current.Items("ExchangeBalances") = balance
    '    Return balance
    'End Function

    Public Shared Sub ResetQbCache()
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        cache.Remove("QBvendors-1-" & SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate)
        cache.Remove("QBvendors-2-" & SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic)
        cache.Remove("lock-QBvendors-1-" & SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate)
        cache.Remove("lock-QBvendors-2-" & SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic)

        cache.Remove("QBcategories-1-" & SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate)
        cache.Remove("QBcategories-2-" & SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic)
        cache.Remove("lock-QBcategories-1-" & SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate)
        cache.Remove("lock-QBcategories-2-" & SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic)
    End Sub

    Public Shared Sub ResetQbClientCache(company As String)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        cache.Remove("token-" & company)
    End Sub
    Public Shared Function GetQBclient(company As String, token As String, proxyString As String) As QbOnline.Client.Impl.QBOnlineClient
        Dim key As String = "token-" & company
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim QbOnlineClient As QbOnline.Client.Impl.QBOnlineClient

        QbOnlineClient = CType(cache.Retrieve(key, False), QbOnline.Client.Impl.QBOnlineClient)

        If QbOnlineClient Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim client As New QbOnline.QbMain
                    QbOnlineClient = client.InitilizeQbClient(token, company, proxyString)

                    If QbOnlineClient.RefreshToken <> token Then
                        Dim tokenParams As New List(Of SqlParameter)
                        tokenParams.Add(New SqlParameter("@company", company))
                        tokenParams.Add(New SqlParameter("@token", QbOnlineClient.RefreshToken))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DB.ExecuteDT(CN, "spSaveQBtoken", tokenParams.ToArray())
                        End Using
                    End If

                    cache.Insert(key, QbOnlineClient, New CreatePolicy(30, True), True, False)

                Catch ex As Exception
                    cache.Insert(key, New Object, New CreatePolicy(1, True), True, False)
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                QbOnlineClient = CType(PollForCachedObj(key), QbOnline.Client.Impl.QBOnlineClient)
            Catch ex As Exception
                Throw New Exception("Error getting GetQBclient for company " & company, ex)
            End Try
        End If


        Return QbOnlineClient

    End Function
    Public Shared Function QBvendors(Type As Integer) As List(Of DataItem)
        Dim id As Integer = CurrentVisitor()?.ActiveCustomer?.ID

        If id <= 0 Then
            Return Nothing
        End If

        Dim token As String = ""
        Dim company As String = ""
        Dim proxyKey As String = ""
        Select Case Type
            Case "1"
                token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
                company = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
                proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate
            Case "2"
                token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
                company = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
                proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic
        End Select
        If String.IsNullOrEmpty(token) Then
            Return Nothing
        End If


        Dim key As String = "QBvendors-" & Type & "-" & company

        Dim output As List(Of DataItem) = CType(Web.HttpContext.Current.Items(key), List(Of DataItem))

        If output IsNot Nothing Then
            Return output
        End If

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        output = CType(cache.Retrieve(key, False), List(Of DataItem))

        If output Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim client As New QbOnline.QbMain
                    Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = GetQBclient(company, token, proxyKey)
                    If qbClient.RefreshToken <> token Then
                        Select Case Type
                            Case "1"
                                SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate = token
                            Case "2"
                                SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic = token
                        End Select
                        CurrentVisitor.IsDirty = True
                        SessionBasket.Visitor = CurrentVisitor()
                    End If

                    Dim vendors As List(Of QbOnline.DataItems.QBO.QbVendor) = client.GetVendors(qbClient)
                    output = vendors.Select(Function(x) New DataItem With {.ID = x.Id, .Value = x.Name}).ToList

                    cache.Insert(key, output, New CreatePolicy(1440, True), True, False)

                Catch ex As Exception
                    If ex.ToString.Contains("Refresh QuickBooks Authorization") Then
                        cache.Insert(key, New List(Of DataItem), New CreatePolicy(360, True), True, False)
                    ElseIf ex.ToString.Contains("invalid_grant") Then
                        cache.Insert(key, New List(Of DataItem), New CreatePolicy(360, True), True, False)
                    Else
                        Throw New Exception("Populate Cache Error", ex)
                    End If
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                output = CType(PollForCachedObj(key), List(Of DataItem))
            Catch ex As Exception
                Throw New Exception("Error getting QBvendors-" & Type & "-" & company, ex)
            End Try
        End If

        Web.HttpContext.Current.Items(key) = output
        Return output

    End Function
    Public Shared Function QBcategories(Type As Integer) As List(Of DataItem)
        Dim id As Integer = CurrentVisitor()?.ActiveCustomer?.ID

        If id <= 0 Then
            Return Nothing
        End If

        Dim token As String = ""
        Dim company As String = ""
        Dim proxyKey As String = ""
        Select Case Type
            Case "1"
                token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate
                company = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPrivate
                proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPrivate
            Case "2"
                token = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic
                company = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingCompanyPublic
                proxyKey = SessionBasket.CurrentVisitor.ActiveCustomer.AccountingProxyPublic
        End Select
        If String.IsNullOrEmpty(token) Then
            Return Nothing
        End If

        Dim key As String = "QBcategories-" & Type & "-" & company

        Dim output As List(Of DataItem) = CType(Web.HttpContext.Current.Items(key), List(Of DataItem))

        If output IsNot Nothing Then
            Return output
        End If

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        output = CType(cache.Retrieve(key, False), List(Of DataItem))

        If output Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim client As New QbOnline.QbMain
                    Dim qbClient As QbOnline.Client.Impl.QBOnlineClient = GetQBclient(company, token, ConfigurationManager.AppSettings.Item(proxyKey))
                    If qbClient.RefreshToken <> token Then
                        Select Case Type
                            Case "1"
                                SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPrivate = token
                            Case "2"
                                SessionBasket.CurrentVisitor.ActiveCustomer.AccountingTokenPublic = token
                        End Select
                        CurrentVisitor.IsDirty = True
                        SessionBasket.Visitor = CurrentVisitor()
                    End If

                    Dim vendors As List(Of QbOnline.DataItems.QBO.QbAccount) = client.GetCategoriesList(qbClient)
                    output = vendors.Select(Function(x) New DataItem With {.ID = x.Id, .Value = x.Name}).ToList

                    cache.Insert(key, output, New CreatePolicy(1440, True), True, False)

                Catch ex As Exception
                    If ex.ToString.Contains("Refresh QuickBooks Authorization") Then
                        cache.Insert(key, New List(Of DataItem), New CreatePolicy(360, True), True, False)
                    ElseIf ex.ToString.Contains("invalid_grant") Then
                        cache.Insert(key, New List(Of DataItem), New CreatePolicy(360, True), True, False)
                    Else
                        Throw New Exception("Populate Cache Error", ex)
                    End If
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                output = CType(PollForCachedObj(key), List(Of DataItem))
            Catch ex As Exception
                Throw New Exception("Error getting QBcategories-" & Type & "-" & company, ex)
            End Try
        End If

        Web.HttpContext.Current.Items(key) = output
        Return output

    End Function

    Public Shared Function LastInvoice(ProfileID As Integer) As Invoice
        Dim id As Integer = CurrentVisitor()?.ActiveCustomer?.ID

        Dim I As Invoice = CType(Web.HttpContext.Current.Items("LastInvoice"), Invoice)
        If I IsNot Nothing Then
            Return I
        End If

        Dim key As String = "LastInvoice" & id & "-" & ProfileID
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        I = CType(cache.Retrieve(key, False), Invoice)

        If I Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    I = New Invoice()
                    Dim CN As SqlConnection = SessionBasket.CN
                    Using CN
                        I.Load(CN, 0, ProfileID)
                    End Using

                    cache.Insert(key, I, New CreatePolicy(30, True), True, False)
                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                I = CType(PollForCachedObj(key), Invoice)
            Catch ex As Exception
                Throw New Exception("Error getting QBcategories", ex)
            End Try
        End If

        Web.HttpContext.Current.Items("LastInvoice") = I
        Return I
    End Function

    Public Shared Property PendingTransfer() As NewTransfer
        Get
            Dim T As NewTransfer = CType(Web.HttpContext.Current.Items("_PendingTransfer"), NewTransfer)

            If T IsNot Nothing Then
                Return T
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Try
                Dim Context As Web.HttpContext = Web.HttpContext.Current
                T = cache("transfer" & CurrentSessionID)
            Catch ex As Exception
                Return Nothing
            End Try

            Web.HttpContext.Current.Items("_PendingTransfer") = T
            Return T
        End Get
        Set(ByVal value As NewTransfer)
            Dim Context As Web.HttpContext = Web.HttpContext.Current
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim sessionID As String = CurrentSessionID

            If value IsNot Nothing Then
                cache.Insert("transfer" & sessionID, value, New CreatePolicy(20, True), True, False)
            Else
                If cache.Contains("transfer" & sessionID) Then
                    cache.Remove("transfer" & sessionID)
                End If
            End If
            Web.HttpContext.Current.Items("_PendingTransfer") = value
        End Set
    End Property

    Public Shared publicTransactionTypeIDs As Integer() = {5, 6, 7, 9}

    Public Shared Function TransactionTypes() As List(Of KeyValuePair(Of Integer, String))
        Dim types As List(Of KeyValuePair(Of Integer, String)) = CType(Web.HttpContext.Current.Items("TransactionTypes"), List(Of KeyValuePair(Of Integer, String)))
        If types IsNot Nothing Then
            Return types
        End If

        Dim key As String = "TransactionTypes"
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        types = CType(cache.Retrieve(key, False), List(Of KeyValuePair(Of Integer, String)))

        If types Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    types = New List(Of KeyValuePair(Of Integer, String))
                    types.Add(New KeyValuePair(Of Integer, String)(0, "Unknown"))
                    types.Add(New KeyValuePair(Of Integer, String)(1, "Incoming"))
                    types.Add(New KeyValuePair(Of Integer, String)(2, "Service Fee"))
                    types.Add(New KeyValuePair(Of Integer, String)(3, "Service Tax"))
                    types.Add(New KeyValuePair(Of Integer, String)(4, "System Fee"))
                    types.Add(New KeyValuePair(Of Integer, String)(5, "Vendor"))
                    types.Add(New KeyValuePair(Of Integer, String)(6, "Taxable"))
                    types.Add(New KeyValuePair(Of Integer, String)(7, "Non Taxable"))
                    types.Add(New KeyValuePair(Of Integer, String)(8, "Refund"))
                    types.Add(New KeyValuePair(Of Integer, String)(9, "Transfer"))

                    cache.Insert(key, types, New CreatePolicy(1440, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                types = CType(PollForCachedObj(key), List(Of KeyValuePair(Of Integer, String)))
            Catch ex As Exception
                Throw New Exception("Error getting TransactionTypes", ex)
            End Try
        End If

        Web.HttpContext.Current.Items("TransactionTypes") = types
        Return types
    End Function

    Public Shared Function ProfileTypes() As List(Of KeyValuePair(Of Integer, String))
        Dim types As List(Of KeyValuePair(Of Integer, String)) = CType(Web.HttpContext.Current.Items("ProfileTypes"), List(Of KeyValuePair(Of Integer, String)))
        If types IsNot Nothing Then
            Return types
        End If

        Dim key As String = "ProfileTypes"
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        types = CType(cache.Retrieve(key, False), List(Of KeyValuePair(Of Integer, String)))

        If types Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    types = New List(Of KeyValuePair(Of Integer, String))
                    types.Add(New KeyValuePair(Of Integer, String)(2, "Exchange / Wallet"))
                    types.Add(New KeyValuePair(Of Integer, String)(1, "Wallet / Wallet"))
                    types.Add(New KeyValuePair(Of Integer, String)(4, "Bitpay"))
                    types.Add(New KeyValuePair(Of Integer, String)(5, "Wallet / Withdraw"))
                    'types.Add(New KeyValuePair(Of Integer, String)(3, "Exmo / Wallet"))

                    cache.Insert(key, types, New CreatePolicy(1440, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                types = CType(PollForCachedObj(key), List(Of KeyValuePair(Of Integer, String)))
            Catch ex As Exception
                Throw New Exception("Error getting ProfileTypes", ex)
            End Try
        End If

        Web.HttpContext.Current.Items("ProfileTypes") = types
        Return types
    End Function

    Public Shared Async Function AllCoins() As Task(Of List(Of GlobalStaffingCrypto.CryptoCoin))
        Dim key As String = "AllCoins"
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim output As List(Of GlobalStaffingCrypto.CryptoCoin) = CType(cache.Retrieve(key, False), List(Of GlobalStaffingCrypto.CryptoCoin))

        If output Is Nothing Then
            Dim doPoll As Boolean = False
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim CN As SqlConnection = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
                    Dim dt = Await DB.ExecuteDTAsync(CN, "spGetCustomerCoinCode", New SqlParameter() {}).ConfigureAwait(False)
                    output = dt.Select.Select(Function(Row) New GlobalStaffingCrypto.CryptoCoin() With {.CoinCode = GlobalStaffing.Common.ConvertString(Row("coinCode")), .ContractAddress = GlobalStaffing.Common.ConvertString(Row("contractAddress")), .Decimals = If(Convert.IsDBNull(Row("decimals")), -1, GlobalStaffing.Common.ConvertDecimal(Row("decimals"))), .bbCoinCode = GlobalStaffing.Common.ConvertString(Row("bbCoinCode")), .bbContractAddress = GlobalStaffing.Common.ConvertString(Row("bbContractAddress")), .isBBNetwork = Row("coinCode").ToString().ToLower().StartsWith("bb"), .Network = Row("network").ToString, .isCredit = GlobalStaffing.Common.ConvertBoolean(Row("isCredit")), .creditCustomerID = GlobalStaffing.Common.ConvertInteger(Row("creditCustomerID")), .preserveWallet = GlobalStaffing.Common.ConvertString(Row("preserveWallet")), .isColdStorage = Common.ConvertBoolean(Row("coldStorage"))}).ToList()

                    cache.Insert(key, output, New CreatePolicy(1440, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                doPoll = True
            Catch ex As Exception
                Throw New Exception("Error getting AllCoins", ex)
            End Try
            If doPoll Then output = TryCast(Await PollForCachedObjAsync(key), List(Of GlobalStaffingCrypto.CryptoCoin))
        End If

        Return output
    End Function


    Public Shared Function Intervals() As List(Of KeyValuePair(Of Integer, String))
        Dim list As List(Of KeyValuePair(Of Integer, String)) = CType(Web.HttpContext.Current.Items("Intervals"), List(Of KeyValuePair(Of Integer, String)))
        If list IsNot Nothing Then
            Return list
        End If

        list = New List(Of KeyValuePair(Of Integer, String))
        list.Add(New KeyValuePair(Of Integer, String)(1, "Daily"))
        list.Add(New KeyValuePair(Of Integer, String)(2, "Weekly"))
        list.Add(New KeyValuePair(Of Integer, String)(3, "Monthly"))

        Web.HttpContext.Current.Items("Intervals") = list
        Return list
    End Function

    Public Shared Function TransactionStatuses() As List(Of KeyValuePair(Of Integer, String))
        Dim list As List(Of KeyValuePair(Of Integer, String)) = CType(Web.HttpContext.Current.Items("TransactionStatuses"), List(Of KeyValuePair(Of Integer, String)))
        If list IsNot Nothing Then
            Return list
        End If

        list = New List(Of KeyValuePair(Of Integer, String))
        list.Add(New KeyValuePair(Of Integer, String)(-1, "Waiting Admin Confirmation"))
        list.Add(New KeyValuePair(Of Integer, String)(0, "unknown"))
        list.Add(New KeyValuePair(Of Integer, String)(1, "Preparing"))
        list.Add(New KeyValuePair(Of Integer, String)(2, "Complete"))
        list.Add(New KeyValuePair(Of Integer, String)(3, "Cancelled"))
        list.Add(New KeyValuePair(Of Integer, String)(4, "Processing"))
        list.Add(New KeyValuePair(Of Integer, String)(5, "Processing"))
        list.Add(New KeyValuePair(Of Integer, String)(6, "Processing"))
        list.Add(New KeyValuePair(Of Integer, String)(7, "Processing"))
        list.Add(New KeyValuePair(Of Integer, String)(8, "Completing"))
        list.Add(New KeyValuePair(Of Integer, String)(9, "Completing"))

        Web.HttpContext.Current.Items("TransactionStatuses") = list
        Return list
    End Function

    Public Shared Function InvoiceHTML() As String()
        Dim key As String = "invoiceHTML"

        Dim html As String() = CType(Web.HttpContext.Current.Items(key), String())
        If html IsNot Nothing Then
            Return html
        End If

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        html = CType(cache.Retrieve(key, False), String())

        If html Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim InvoiceRaw As String = IO.File.ReadAllText(Web.HttpContext.Current.Server.MapPath("~\invoicetemplate.html"))
                    Dim ItemRaw As String = IO.File.ReadAllText(Web.HttpContext.Current.Server.MapPath("~\invoiceitemtemplate.html"))

                    html = New String() {InvoiceRaw, ItemRaw}

                    cache.Insert(key, html, New CreatePolicy(1440, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                html = CType(PollForCachedObj(key), String())
            Catch ex As Exception
                Throw New Exception("Error getting InvoiceHTML", ex)
            End Try
        End If

        Web.HttpContext.Current.Items(key) = html
        Return html
    End Function

    Public Shared Function PollForCachedObj(key As String, Optional CacheNameFolder As String = "") As Object
        Const POLLING_ATTEMPTS As Integer = 300
        Const SLEEP_INTERVAL_MS As Integer = 100

        If CacheNameFolder = "" Then CacheNameFolder = CacheName

        Dim obj As Object = Nothing
        Dim cache As NamedCache = CacheFactory.GetCache(CacheNameFolder)

        For i As Integer = 0 To POLLING_ATTEMPTS
            System.Threading.Thread.Sleep(SLEEP_INTERVAL_MS)
            obj = cache.Retrieve(key, False)
            If obj IsNot Nothing Then
                Return obj
            End If
        Next

        'Log(Store, "Object Poll Failed. Key:   " & key)

        Return Nothing
    End Function

    Public Shared Async Function PollForCachedObjAsync(key As String, Optional CacheNameFolder As String = "") As Threading.Tasks.Task(Of Object)
        Const POLLING_ATTEMPTS As Integer = 300
        Const SLEEP_INTERVAL_MS As Integer = 100

        If CacheNameFolder = "" Then CacheNameFolder = CacheName


        Dim obj As Object = Nothing
        Dim cache As NamedCache = CacheFactory.GetCache(CacheNameFolder)

        For i As Integer = 0 To POLLING_ATTEMPTS
            Await Task.Delay(SLEEP_INTERVAL_MS).ConfigureAwait(False)
            obj = cache.Retrieve(key, False)
            If obj IsNot Nothing Then
                Return obj
            End If
        Next

        'Log(Store, "Object Poll Failed. Key:  " & key)

        Return Nothing
    End Function

    Public Shared Function AgreementSigned(status As String, documentID As String, filename As String) As Integer
        Try
            Dim pList As New List(Of SqlParameter)
            pList.Add(New SqlParameter("@documentID", documentID))
            If Not String.IsNullOrEmpty(filename) Then pList.Add(New SqlParameter("@filename", filename))
            If status.ToLower = "signed" Then
                pList.Add(New SqlParameter("@status", 2))
                Dim CN As SqlConnection = SessionBasket.CN
                Dim DT As DataTable
                Using CN
                    DT = DB.ExecuteDT(CN, "spSaveAgreement", pList.ToArray)
                End Using
                If DT.Rows.Count > 0 Then
                    Return DT.Rows(0)("customerID")
                Else
                    Return 0
                End If
                'Else
                '    pList.Add(New SqlParameter("@status", 0))
            End If

            Return 0
        Catch ex As Exception
            'skip exception. do not send it back to Zapier
        End Try
        Return 0
    End Function

    Public Shared Function AgreementTriggers() As DataTable
        Dim key As String = "AgreementTriggers"

        Dim DT As DataTable = CType(Web.HttpContext.Current.Items(key), DataTable)
        If DT IsNot Nothing Then
            Return DT
        End If

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        DT = CType(cache.Retrieve(key, False), DataTable)

        If DT Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim CN As SqlConnection = SessionBasket.CN
                    Using CN
                        DT = DB.ExecuteDT(CN, "spGetAgreementTrigger", Nothing)
                    End Using

                    cache.Insert(key, DT, New CreatePolicy(1440, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                DT = CType(PollForCachedObj(key), DataTable)
            Catch ex As Exception
                Throw New Exception("Error getting AgreementTriggers", ex)
            End Try
        End If

        Web.HttpContext.Current.Items(key) = DT
        Return DT
    End Function

    Public Shared Property ProxyZones(CustomerID As Integer) As DataTable
        Get
            Dim key As String = "ProxyZones-" & CustomerID

            Dim DT As DataTable = Nothing

            If Web.HttpContext.Current IsNot Nothing Then
                DT = CType(Web.HttpContext.Current.Items(key), DataTable)
                If DT IsNot Nothing Then
                    Return DT
                End If
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            DT = CType(cache.Retrieve(key, False), DataTable)

            If DT Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            DT = DB.ExecuteDT(CN, "spGetProxyZone", New SqlParameter() {New SqlParameter("@customerID", CustomerID)})
                        End Using

                        cache.Insert(key, DT, New CreatePolicy(1440, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    DT = CType(PollForCachedObj(key), DataTable)
                Catch ex As Exception
                    Throw New Exception("Error getting ProxyZones", ex)
                End Try
            End If

            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items(key) = DT
            End If
            Return DT
        End Get
        Set(value As DataTable)
            If value Is Nothing Then
                Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
                Dim key As String = "ProxyZones-" & CustomerID
                cache.Remove(key)
            End If
        End Set
    End Property

    Public Shared Function GetProxy(CustomerID As Integer, proxyID As Integer, LoadDefault As Boolean) As String
        If proxyID <= 0 AndAlso LoadDefault = False Then
            Return ""
        End If

        Dim DT As DataTable = SessionBasket.ProxyZones(CustomerID)
        Dim rows As DataRow() = DT.Select("id = " & proxyID)
        If rows.Count > 0 Then
            Return rows(0)("proxy")
        ElseIf LoadDefault Then
            rows = DT.Select("proxyZoneID = 1")
            Dim Rnd = New Random(DateTime.Now.Millisecond)
            Dim index As Integer = Rnd.Next(0, rows.Count - 1)
            Return rows(index)("proxy")
        Else
            Return ""
        End If
    End Function

    Public Shared Function PendingRefunds() As Dictionary(Of String, Decimal)
        Dim key As String = "PendingRefund"

        Dim output As Dictionary(Of String, Decimal) = CType(Web.HttpContext.Current.Items(key), Dictionary(Of String, Decimal))
        If output IsNot Nothing Then
            Return output
        End If

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        output = CType(cache.Retrieve(key, False), Dictionary(Of String, Decimal))

        If output Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim ec As New ExchangeService.TokensExchangeServiceClient()
                    output = New Dictionary(Of String, Decimal)

                    For Each item In ec.GetChangeBalances
                        If output.ContainsKey(item.Address) Then
                            output.Item(item.Address) = output.Item(item.Address) + item.Balance
                        Else
                            output.Add(item.Address, item.Balance)
                        End If
                    Next

                    cache.Insert(key, output, New CreatePolicy(360, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                output = CType(PollForCachedObj(key), Dictionary(Of String, Decimal))
            Catch ex As Exception
                Throw New Exception("Error getting PendingRefunds", ex)
            End Try
        End If

        Web.HttpContext.Current.Items(key) = output
        Return output
    End Function

    Public Shared Property SMSRequest(mobileNumber As String) As String
        Get
            Dim key As String = "smsRequest" & mobileNumber
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Return CType(cache.Retrieve(key, False), String)
        End Get
        Set(value As String)
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim key As String = "smsRequest" & mobileNumber

            If value = "" Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(15, False), True, False)
            End If
        End Set
    End Property

    Public Shared Property IpAddressLoginAttempts(IPAddress As String) As List(Of DateTime)
        Get
            Dim key As String = "ipLoginAttempts" & IPAddress

            Dim output As List(Of DateTime) = CType(Web.HttpContext.Current.Items(key), List(Of DateTime))
            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), List(Of DateTime))

            If output Is Nothing Then
                output = New List(Of DateTime)
                IpAddressLoginAttempts = output
            End If

            Return output
        End Get
        Set(value As List(Of DateTime))
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim key As String = "ipLoginAttempts" & IPAddress

            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(240, False), True, False)
                Dim metadata As New ObjectMetadata()
                metadata.IndexCollection(0) = New IndexValue("loginAttempts")
                cache.SetMetadata(key, metadata, True)
            End If

            Web.HttpContext.Current.Items(key) = value
        End Set
    End Property

    Public Shared Function IsIpBlockedUntil() As DateTime
        Dim V As Visitor = CurrentVisitor()
        Dim IPAddress As String = V.IPAddress

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim key As String = "block" & IPAddress

        Dim blocked As DateTime = CType(Web.HttpContext.Current.Items(key), DateTime)
        If blocked > DateTime.MinValue Then
            Return blocked
        End If

        blocked = CType(cache.Retrieve(key, False), DateTime)
        If blocked > DateTime.MinValue Then
            Dim minutes As Integer = cache.GetMetadata(key, False).TimeoutTimeSpan.TotalMinutes
            Return blocked.AddMinutes(minutes)
        End If

        Dim attempDates As List(Of Date) = IpAddressLoginAttempts(IPAddress)

        If attempDates.Where(Function(x) x.AddHours(4) > Now).Count > 10 OrElse V.LoginAttempts >= 7 Then
            SetIPBlock(IPAddress, 1000)
            Return Now.AddYears(4)
        ElseIf attempDates.Where(Function(x) x.AddHours(1) > Now).Count >= 6 OrElse V.LoginAttempts >= 6 Then
            SetIPBlock(IPAddress, 60)
            Return Now.AddHours(1)
        ElseIf attempDates.Where(Function(x) x.AddMinutes(5) > Now).Count >= 5 OrElse V.LoginAttempts >= 5 Then
            SetIPBlock(IPAddress, 5)
            Return Now.AddMinutes(5)
        End If

        Return DateTime.MinValue
    End Function
    Public Shared Function SetIPBlock(IpAddress As String, Minutes As Integer, Optional note As String = "") As String
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim key As String = "block" & IpAddress

        cache.Insert(key, Now, New CreatePolicy(Minutes, True), True, False)

        Dim metadata As New ObjectMetadata()
        metadata.IndexCollection(0) = New IndexValue("ipBlock")
        metadata.IndexCollection(1) = New IndexValue(Minutes)
        cache.SetMetadata(key, metadata, True)

        Web.HttpContext.Current.Items(key) = Now.AddMinutes(Minutes)

        If Minutes = 1000 Then
            Dim Theme = CurrentTheme("")
            'block IP on Cloudflare
            Dim email As String = Theme.cloudFlareEmail  'ConfigurationManager.AppSettings.Item("cloudFlareEmail") '"r0cket.null@gmail.com"
            Dim api As String = Theme.cloudFlareAPI  'ConfigurationManager.AppSettings.Item("cloudFlareAPI") '"23043d3a42e51f17d315ff2faf75f98e6f8d6"
            Dim accountID As String = Theme.cloudFlareAccountID 'ConfigurationManager.AppSettings.Item("cloudFlareAccount") '"f40c7a53992248ea07ffe4bcb6d10a98"

            Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
            Dim wc As Net.WebClient

            If accountID = "" Then
                wc = New Net.WebClient
                wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
                wc.Headers.Add("X-Auth-Key", api)
                wc.Headers.Add("X-Auth-Email", email)
                wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")

                Dim wresult As String = wc.DownloadString("https://api.cloudflare.com/client/v4/accounts")
                Dim o As Object = ser.DeserializeObject(wresult)
                If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                    If CType(o, Generic.Dictionary(Of String, Object))("success") = "true" Then
                        Dim result As Object() = CType(o, Generic.Dictionary(Of String, Object))("result")
                        If result.Count > 0 Then
                            accountID = result(0)("id")
                        End If
                    End If
                End If
            End If

            If accountID <> "" Then
                Dim params As New Dictionary(Of String, Object)
                Dim target As New Dictionary(Of String, Object)
                If IpAddress.Contains(".") AndAlso IpAddress.Contains(":") = False Then
                    target.Add("target", "ip")
                Else
                    target.Add("target", "ip6")
                End If
                target.Add("value", IpAddress)

                params.Add("mode", "block")
                params.Add("configuration", target)
                If String.IsNullOrEmpty(note) Then
                    params.Add("notes", "system login block," & Now)
                Else
                    params.Add("notes", note)
                End If
                Dim url = $"https://api.cloudflare.com/client/v4/accounts/{accountID}/firewall/access_rules/rules"
                Dim json As String = (New Web.Script.Serialization.JavaScriptSerializer).Serialize(params)

                Dim errMes As String = ""
                Try
                    wc = New Net.WebClient
                    wc.Headers(Net.HttpRequestHeader.ContentType) = "application/json"
                    wc.Headers.Add("X-Auth-Key", api)
                    wc.Headers.Add("X-Auth-Email", email)
                    wc.Headers.Add(Net.HttpRequestHeader.UserAgent, "BBA")
                    json = wc.UploadString(url, "POST", json)
                    Dim o = Newtonsoft.Json.JsonConvert.DeserializeObject(json, GetType(Generic.Dictionary(Of String, Object)))
                    If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                        If CType(o, Generic.Dictionary(Of String, Object))("success") = "true" Then
                            Return CType(o, Generic.Dictionary(Of String, Object))("result")("id").value
                        End If
                    End If
                    Return ""
                Catch ex As WebException
                    Dim sr As New IO.StreamReader(ex.Response.GetResponseStream())
                    errMes = sr.ReadToEnd
                End Try

                If errMes <> "" Then
                    IO.File.AppendAllText("c:\log\CFipBlock.txt", Now & " IP: " & IpAddress & vbCrLf & errMes.Replace(vbCr, "").Replace(vbLf, " ") & vbCrLf & url & " " & json & vbCrLf & RequestURL.ToString & vbCrLf & vbCrLf)
                    'Throw New Exception(errMes)
                End If
            End If
        End If
        Return ""
    End Function

    Public Shared Function GetAllBlockedIps() As List(Of DataItem)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        Dim querySpec As FilterCollection = New FilterCollection()
        querySpec(0) = New IndexValue("ipBlock")
        querySpec.MatchOptions = MatchOptions.MatchAll

        Dim result As ICollection = cache.Query(querySpec)
        Dim output As New List(Of DataItem)
        For Each key As CachedObjectId In result
            output.Add(New DataItem() With {.ID = key.GetStringKey.Replace("block", ""), .Value = key.Value})
        Next
        Return output
    End Function

    Public Shared Function GetAllLoginAttempts() As List(Of DataItem)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        Dim querySpec As FilterCollection = New FilterCollection()
        querySpec(0) = New IndexValue("loginAttempts")
        querySpec.MatchOptions = MatchOptions.MatchAll

        Dim result As ICollection = cache.Query(querySpec)
        Dim output As New List(Of DataItem)
        For Each key As CachedObjectId In result
            output.Add(New DataItem() With {.ID = key.GetStringKey.Replace("loginAttempts", ""), .Value = key.Value.count})
        Next
        Return output
    End Function

    'Public Shared Function RefreshProxyList() As Boolean
    '    Dim ec As New ExchangeService.TokensExchangeServiceClient()
    '    Dim res As ExchangeService.ListCarouselAccountsResult = ec.ListCarouselAccounts

    '    Dim list As String = Join(res.Accounts.Select(Function(x) x.Proxy.RawData & "!" & x.Id).ToArray, ",")

    '    Dim CN As SqlConnection = SessionBasket.CN
    '    Using CN
    '        DB.ExecuteDT(CN, "spRefreshProxyList", New SqlParameter() {New SqlParameter("@externalList", list)})
    '    End Using

    '    Return True
    'End Function

    Public Shared Function ProxyCheck(ProxyRawText As String) As Boolean
        'Return ProxyCheckAsync(ProxyRawText).GetAwaiter().GetResult()

        Return Task.Run(Async Function() Await ProxyCheckAsync(ProxyRawText).ConfigureAwait(False)).GetAwaiter().GetResult()
    End Function

    Public Shared Async Function ProxyCheckAsync(ProxyRawText As String) As Task(Of Boolean)
        Try
            Dim url As String = "https://portal.globalstaffing.io/heartBeat.aspx"
            'Dim url As String = "http://gmail.com"
            Dim parts As String() = Split(ProxyRawText, ":")
            Dim Creds As New NetworkCredential(parts(2), parts(3))
            Dim wc As New WebClient
            wc.CachePolicy = New Cache.RequestCachePolicy(Cache.RequestCacheLevel.BypassCache)
            wc.Proxy = New WebProxy(parts(0) & ":" & parts(1))
            wc.Proxy.Credentials = Creds
            Try
                Await wc.DownloadStringTaskAsync(url).ConfigureAwait(False)
                Return True
            Catch ex As Exception
                Return False
            End Try
        Catch ex2 As Exception
            Return False
        End Try

    End Function

    Public Shared Function ReplenishmentNeeded(ethCoin As GlobalStaffingCrypto.CryptoCoin, transferType As Integer, destinationWallet As String) As Decimal
        If destinationWallet = "123" OrElse destinationWallet = "" Then
            Return 0
        End If
        Dim temp As Decimal = CDec(Task.Run(Async Function() Await GlobalStaffingCrypto.Crypto.GetBalanceAsync(destinationWallet, ethCoin)).GetAwaiter.GetResult())

        Dim ethAmount As Decimal = temp / CDec(Math.Pow(10, ethCoin.Decimals))
        Dim usdAmount As Decimal = CDec(Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromCoinAsync("ETH", "USD", ethAmount)).GetAwaiter.GetResult())

        If usdAmount <= 1 Then
            If transferType = 1 Then 'wallet/wallet
                Return 5
            Else 'exchagne/wallet
                Return 7
            End If
        Else
            Return 0
        End If
    End Function

    Public Shared Function GiftCards() As List(Of GiftCard)
        Dim key As String = "GiftCards"

        Dim cards As List(Of GiftCard) = CType(Web.HttpContext.Current.Items(key), List(Of GiftCard))
        If cards IsNot Nothing Then
            Return cards
        End If

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        cards = CType(cache.Retrieve(key, False), List(Of GiftCard))

        If cards Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    cards = Biz.GiftCardProvider.GetAllCards

                    cache.Insert(key, cards, New CreatePolicy(4320, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                cards = CType(PollForCachedObj(key), List(Of GiftCard))
            Catch ex As Exception
                Throw New Exception("Error getting GiftCards", ex)
            End Try
        End If

        Web.HttpContext.Current.Items(key) = cards
        Return cards
    End Function

    Public Shared Function GetTransferFee(Customer As Customer, FromAccount As Account, ToAccount As Account, Profile As DestinationProfile, ToWalletAddress As String, InputCoin As GlobalStaffingCrypto.CryptoCoin, OutputAmount As Decimal, OutputAmountCurrency As GlobalStaffingCrypto.CryptoCoin, OutputCoin As GlobalStaffingCrypto.CryptoCoin, usdAmount As Decimal, IncludeProfit As Boolean, Speed As eTransferSpeed, Direction As eTransferDirection, Guarantee As Boolean, RequestAllNetworks As Boolean, exchangeProviderType As eExchangeProviderType, exchangeProviderAppID As Integer, allowedRetries As Integer, allowedSlippage As Decimal) As List(Of FeeInfo)
        Dim output As New List(Of FeeInfo)
        Dim RequestRequired As Boolean = False

        Dim toAddress As String = Nothing
        Dim NeedSameAssetExchange As Boolean = False
        Dim NeedWalletTransfer As Boolean = False
        Dim WithdrawToBank As Boolean = False
        Dim ExchangeInfo1 As ExchangeService.ExchangeAccountAuth = Nothing
        Dim ExchangeInfo2 As ExchangeService.ExchangeAccountAuth = Nothing
        Dim BankInfo As ExchangeService.WithdrawToBankInfo = Nothing
        Dim SendAnonymously As Boolean = False
        Dim SendAnonymouslyPrivate As Boolean = False
        Dim ReserveExists As Boolean = False
        Dim splits As Integer = 0
        Dim taskDestination As ExchangeService.TaskDestination = 0
        Dim cardProvider As ExchangeService.CardProvider = ExchangeService.CardProvider.None
        Dim withdrawExchange As ExchangeService.Exchange = ExchangeService.Exchange.None
        Dim transfers As Integer = 1
        Dim fromApp As DataRow = Nothing
        Dim Spritz1000 As Boolean

        If InputCoin.isbbEthBlockchain Then
            'TODO Nick - refactor code to search coins by network
            Dim coin = CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.bbCoinCode.ToLower = InputCoin.CoinCode.ToLower).Value
            If coin IsNot Nothing Then
                InputCoin = coin
            End If
        End If

        If OutputCoin.isbbEthBlockchain Then
            'TODO Nick - refactor code to search coins by network
            Dim coin = CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.bbCoinCode.ToLower = OutputCoin.CoinCode.ToLower).Value
            If coin IsNot Nothing Then
                OutputCoin = coin
            End If
        End If

        If OutputAmountCurrency.isbbEthBlockchain Then
            'TODO Nick - refactor code to search coins by network
            Dim coin = CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.bbCoinCode.ToLower = OutputAmountCurrency.CoinCode.ToLower).Value
            If coin IsNot Nothing Then
                OutputAmountCurrency = coin
            End If
        End If

        Try
            fromApp = Apps(Customer.ID).Select("id = " & FromAccount.AppID)(0)
        Catch ex As Exception
            Throw New Exception("custoemr:" & Customer.ID & " / appID:" & FromAccount.AppID, ex)
        End Try

        'If CType(Val(fromApp("useIntermediate").ToString), eChoice) = eChoice.Auto AndAlso usdAmount >= useIntermediateThreshold OrElse CType(Val(fromApp("useIntermediate").ToString), eChoice) = eChoice.Yes Then
        '    transfers += 2
        'End If
        If CType(Val(fromApp("useIntermediate").ToString), eChoice) = eChoice.Yes Then
            transfers += 2
        End If
        If CType(Val(fromApp("clearGas").ToString), eChoice) = eChoice.Yes Then
            transfers += 1
        End If

        Dim reserveWallet As ReserveAmount = Nothing
        Dim reservePoolExists As Boolean = False
        Dim fromAppO = New CustomerApp(fromApp, Nothing)


        If ToAccount IsNot Nothing Then
            If Profile Is Nothing Then
                If HttpContext.Current IsNot Nothing Then
                    Profile = SessionBasket.Profiles.Select("incomingTransfer=1", "id").Select(Function(x) New DestinationProfile(x))(0)
                Else
                    Profile = SessionBasket.ProfilesForCustomerAsync(Customer.ID).GetAwaiter.GetResult.Tables(0).Select("incomingTransfer=1", "id").Select(Function(x) New DestinationProfile(x))(0)
                End If
            End If
        Else
            'If HttpContext.Current IsNot Nothing Then
            '    Profile = SessionBasket.Profiles.Select("id = " & ProfileID).Select(Function(x) New DestinationProfile(x))(0)
            'Else
            '    Profile = SessionBasket.ProfilesForCustomerAsync(Customer.ID).GetAwaiter.GetResult.Tables(0).Select("id = " & ProfileID).Select(Function(x) New DestinationProfile(x))(0)
            'End If

            splits = Profile.exchangeSplit
            NeedSameAssetExchange = Profile.Anonymous <> eAnonymousType.None OrElse splits > 0
            toAddress = Profile.toAddress
        End If

        If True Then
            Dim tempAmount = CoinRates.ConvertAmountAsync(OutputAmountCurrency.CoinCode, "USDC", OutputAmount).GetAwaiter.GetResult
            Spritz1000 = tempAmount >= SpritzPolygonThreshold AndAlso (Profile.Type = eDestinationProfileType.SpritzBank OrElse Profile.Type = eDestinationProfileType.SpritzBill OrElse Profile.Type = eDestinationProfileType.SpritzCard)
        End If

        NeedWalletTransfer = True
        reserveWallet = Task.Run(Async Function() Await ReservePoolMgr.GetEstimatedReserve(Customer.ReserveID, OutputCoin.CoinCode, OutputCoin.Network, usdAmount, Speed, Customer)).GetAwaiter().GetResult()
        reservePoolExists = reserveWallet IsNot Nothing

        If fromAppO.Provider = eNetworkProvider.Wyre Then
            RequestRequired = True
        End If
        If exchangeProviderType = eExchangeProviderType.Defi Then
            RequestRequired = True
            reservePoolExists = False
            reserveWallet = Nothing
        End If

        If NeedSameAssetExchange OrElse ((InputCoin.CoinCode <> OutputCoin.CoinCode OrElse InputCoin.Network <> OutputCoin.Network) AndAlso
                Not (FromAccount.IsBB AndAlso reservePoolExists)) Then
            RequestRequired = True
        End If
        If Profile.Anonymous <> eAnonymousType.None Then
            SendAnonymously = Profile.Anonymous <> eAnonymousType.None
            SendAnonymouslyPrivate = Profile.Anonymous = eAnonymousType.Monero
            RequestRequired = True
        End If
        If Profile.Type = eDestinationProfileType.Exchange Then
            RequestRequired = True
        ElseIf Profile.Type = eDestinationProfileType.BitPay OrElse Profile.Type = eDestinationProfileType.BitRefill Then
            RequestRequired = True
            'If NeedSameAssetExchange OrElse OutputAmountCurrency.CoinCode <> InputCoin.CoinCode OrElse InputCoin.CoinCode <> OutputCoin.CoinCode Then
            'we don't need exchange if OutputAmountCurrency is different
            If NeedSameAssetExchange OrElse InputCoin.CoinCode <> OutputCoin.CoinCode Then
                splits += 1
            End If
            If Profile.toAddress.StartsWith("card:") Then
                taskDestination = ExchangeService.TaskDestination.BitpayInvoice 'gift card
                If Profile.Type = eDestinationProfileType.BitRefill Then
                    cardProvider = ExchangeService.CardProvider.Bitrefill
                Else
                    cardProvider = ExchangeService.CardProvider.BitPay
                End If
            End If
        ElseIf Profile.Type = eDestinationProfileType.SpritzBill OrElse Profile.Type = eDestinationProfileType.SpritzBank Then
            RequestRequired = True
            taskDestination = ExchangeService.TaskDestination.Spritz
            toAddress = "{IntegrationKey:'" + ConfigurationManager.AppSettings("SpritzIntegrationKey").ToString + "',ApiKey:'" + Profile.withdrawApiKey + "',AccountId:'" + Profile.toAddress + "'}"
        End If
        If Profile.toAddress.StartsWith("DebitCard:") Then
            RequestRequired = True
            cardProvider = ExchangeService.CardProvider.BitPay
            taskDestination = ExchangeService.TaskDestination.DebitCard
        End If
        If Profile.toAddress.StartsWith("invest:") Then
            RequestRequired = True
        End If
        If toAddress = "123" Then
            toAddress = ""
        End If

        If ToAccount IsNot Nothing Then 'transfer
            If InputCoin.CoinCode <> OutputCoin.CoinCode Then
                Select Case FromAccount.Type
                    Case eAccountType.Exchange, eAccountType.Bank
                        NeedWalletTransfer = False
                    Case Else
                        NeedWalletTransfer = True
                End Select

                Select Case ToAccount.Type
                    Case eAccountType.Exchange
                        WithdrawToBank = False
                    Case eAccountType.Bank
                        WithdrawToBank = True
                    Case Else
                        WithdrawToBank = False
                End Select

                Dim App As DataRow
                If HttpContext.Current IsNot Nothing Then
                    App = Apps.Select("id = " & ToAccount.AppID)(0)
                Else
                    App = Apps(Customer.ID).Select("id = " & ToAccount.AppID)(0)
                End If

                If Common.ConvertInteger(App("exchangeID")) = GlobalStaffingCrypto.ExchangeService.Exchange.Binance Then
                    taskDestination = 4 'exchange1
                End If
            End If
        End If

        If Profile.withdrawExchangeID > 0 Then
            withdrawExchange = Profile.withdrawExchangeID

            RequestRequired = True
            WithdrawToBank = True

            Dim withdrawBankID As String = If(CType(Profile.withdrawExchangeID, GlobalStaffingCrypto.ExchangeService.Exchange) = ExchangeService.Exchange.BitPay, "", Profile.withdrawBankID)
            If Not String.IsNullOrEmpty(Profile.withdrawApiKey) Then
                Dim exchangeID As Integer = 1 'Binance

                ExchangeInfo2 = New ExchangeService.ExchangeAccountAuth With {
                            .Exchange = Profile.withdrawExchangeID,
                            .Proxy = New ExchangeService.ProxyAccount() With {.RawData = Profile.withdrawProxy},
                            .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                            .Credentials = New ExchangeService.ExchangeApi With {
                                 .ApiKey = Profile.withdrawApiKey,
                                .ApiSecret = Profile.withdrawSecretKey
                                }
                        }

                If Profile.withdrawExchangeID = ExchangeService.Exchange.BinanceJE Then
                    taskDestination = ExchangeService.TaskDestination.Exchange2
                End If
            End If

            'Dim BankPaymentMethodInfo As ExchangeService.BankPaymentMethodInfo = Nothing
            'If Profile.BankSettings IsNot Nothing Then
            '    BankPaymentMethodInfo = New ExchangeService.BankPaymentMethodInfo With {
            '                .BeneficiaryName = Profile.BankSettings.BeneficiaryName,
            '                .BeneficiaryCompanyName = Profile.BankSettings.BeneficiaryCompanyName,
            '                .Country = Profile.BankSettings.Country,
            '                .BeneficiaryAddress = Profile.BankSettings.BeneficiaryAddress,
            '                .BeneficiaryAddress2 = Profile.BankSettings.BeneficiaryAddress2,
            '                .BeneficiaryCity = Profile.BankSettings.BeneficiaryCity,
            '                .BeneficiaryEinTin = Profile.BankSettings.BeneficiaryEinTin,
            '                .BeneficiaryPhoneNumber = Profile.BankSettings.BeneficiaryPhoneNumber,
            '                .BeneficiaryLandlineNumber = Profile.BankSettings.BeneficiaryLandlineNumber,
            '                .BeneficiaryEmailAddress = Profile.BankSettings.BeneficiaryEmailAddress,
            '                .BeneficiaryType = Profile.BankSettings.BeneficiaryType,
            '                .Currency = Profile.BankSettings.Currency,
            '                .FirstNameOnAccount = Profile.BankSettings.FirstNameOnAccount,
            '                .LastNameOnAccount = Profile.BankSettings.LastNameOnAccount,
            '                .AccountNumber = Profile.BankSettings.AccountNumber,
            '                .RoutingNumber = Profile.BankSettings.RoutingNumber,
            '                .SwiftBic = Profile.BankSettings.SwiftBic,
            '                .AccountType = Profile.BankSettings.AccountType
            '            }
            'End If

            'BankInfo = New ExchangeService.WithdrawToBankInfo With {.BankAccountId = If(withdrawBankID <> "", withdrawBankID, Nothing),
            '                                                                                  .SendWyreBankPaymentMethod = BankPaymentMethodInfo}
        ElseIf taskDestination <> ExchangeService.TaskDestination.BitpayInvoice AndAlso taskDestination <> ExchangeService.TaskDestination.DebitCard Then
            ReserveExists = False
        End If

        If Profile.Type = eDestinationProfileType.Withdraw AndAlso Profile.withdrawExchangeID <> ExchangeService.Exchange.BinanceJE Then
            ExchangeInfo1 = ExchangeInfo2
            ExchangeInfo2 = Nothing
        ElseIf Profile.Type = eDestinationProfileType.BitPay AndAlso InputCoin.CoinCode.ToLower = OutputCoin.CoinCode.ToLower AndAlso Profile.Anonymous = eAnonymousType.None Then
            ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                                                        .Exchange = ExchangeService.Exchange.None
                                                        }
        ElseIf Profile.Type = eDestinationProfileType.BitRefill AndAlso InputCoin.CoinCode.ToLower = OutputCoin.CoinCode.ToLower AndAlso Profile.Anonymous = eAnonymousType.None Then
            ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                                                        .Exchange = ExchangeService.Exchange.None
                                                        }
        End If

        If ReservePoolMgr.IsWyreReserveNeeded(fromAppO) AndAlso ExchangeInfo1 Is Nothing Then
            ExchangeInfo1 = ReservePoolMgr.GetMasterWyreExchangeAcc(Customer.themeURL)
            NeedWalletTransfer = False
        End If

        If RequestRequired AndAlso (ExchangeInfo1 Is Nothing OrElse SendAnonymously) Then
            ' exchangeProviderType =
            If exchangeProviderType = eExchangeProviderType.Defi Then
                ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                                                        .Exchange = ExchangeService.Exchange.DeFiAuto,
                                                        .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseCarousel
                                                        }
            ElseIf exchangeProviderType = eExchangeProviderType.UserExchange Then
                Dim appR = Apps.Select("id = " & exchangeProviderAppID).FirstOrDefault
                If appR Is Nothing Then
                    Throw New Exception("Exchange App is not available")
                End If
                Dim app = New CustomerApp(appR, "")
                ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                        .Exchange = app.exchangeID,
                        .Credentials = New ExchangeService.ExchangeApi() With {
                            .ApiKey = app.apiKey,
                            .ApiSecret = app.SecretKey
                        },
                        .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                        .Proxy = If(Not String.IsNullOrEmpty(app.proxy), New ExchangeService.ProxyAccount With {.RawData = app.proxy}, Nothing)
                    }

                Dim walletResult = GetExchangeWhitelistAddresses(app, OutputCoin.CoinCode)
                If walletResult.FirstOrDefault(Function(x) String.Compare(x.Value, toAddress, True) = 0) Is Nothing Then
                    Throw New Exception($"Wallet [{toAddress }] was not whitelisted on {app.exchangeID.ToString}")
                End If

            Else
                If Customer.allowSystemExchange Then
                    ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                                                        .Exchange = ExchangeService.Exchange.Binance,
                                                        .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseCarousel
                                                        }
                Else
                    ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                                                        .Exchange = ExchangeService.Exchange.DeFiAuto,
                                                        .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseCarousel
                                                        }
                End If
            End If

        ElseIf RequestAllNetworks AndAlso ExchangeInfo1 Is Nothing Then
            ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                                    .Exchange = ExchangeService.Exchange.None
                                    }
        End If

        If Profile.withdrawExchangeID = ExchangeService.Exchange.BinanceJE Then
            ExchangeInfo2 = New ExchangeService.ExchangeAccountAuth With {
                            .Credentials = New ExchangeService.ExchangeApi With {
                                .ApiKey = Profile.withdrawApiKey,
                                .ApiSecret = Profile.withdrawSecretKey
                                },
                            .Exchange = Profile.withdrawExchangeID,
                            .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                            .Proxy = If(Not String.IsNullOrEmpty(Profile.withdrawProxy), New ExchangeService.ProxyAccount With {.RawData = Profile.withdrawProxy}, Nothing)
                        }
            taskDestination = ExchangeService.TaskDestination.Exchange2
        End If

        Dim feeExchangeSpread = Customer.feeExchangeSpread
        If RequestRequired = False Then
            feeExchangeSpread = 0
        End If

        If RequestRequired OrElse RequestAllNetworks Then
            If OutputAmountCurrency.CoinCode <> InputCoin.CoinCode Then
                Dim tempAmount As Decimal
                If OutputAmountCurrency.isFiat Then
                    tempAmount = CoinRates.GetAmountFromFiatAsync("USDC", OutputAmountCurrency.CoinCode, OutputAmount).GetAwaiter.GetResult
                    OutputAmountCurrency = New CryptoCoin With {.CoinCode = "USDC", .Network = "ETH"}
                Else
                    tempAmount = OutputAmount
                End If
                If Direction = eTransferDirection.Sending Then
                    OutputAmount = CDec(CoinRates.ConvertAmountAsync(OutputAmountCurrency.CoinCode, InputCoin.CoinCode, tempAmount).GetAwaiter.GetResult)
                End If
            End If

            Dim outputAsset = GlobalStaffingCrypto.Crypto.CreateAssetInfo(OutputCoin)
            Dim inputAsset = GlobalStaffingCrypto.Crypto.CreateAssetInfo(InputCoin)
            Dim outputAmountAsset = GlobalStaffingCrypto.Crypto.CreateAssetInfo(OutputAmountCurrency)
            'Select Case (OutputCoin.CoinCode.ToLower)
            '    Case "btc"
            '        outputAsset = ExchangeService.Asset.BTC
            '    Case "eth"
            '        outputAsset = ExchangeService.Asset.ETH
            '    Case "eur",
            '        outputAsset = ExchangeService.Asset.EUR
            '    Case "gbp"
            '        outputAsset = ExchangeService.Asset.GBP
            '    Case Else
            '        If OutputCoin.isTronBlockchain Then
            '            outputAsset = ExchangeService.Asset.USDT
            '        Else
            '            outputAsset = ExchangeService.Asset.ERC20Token
            '        End If
            'End Select
            'Select Case (InputCoin.CoinCode.ToLower)
            '    Case "btc"
            '        inputAsset = ExchangeService.Asset.BTC
            '    Case "eth"
            '        inputAsset = ExchangeService.Asset.ETH
            '    Case Else
            '        If InputCoin.isTronBlockchain Then
            '            inputAsset = ExchangeService.Asset.USDT
            '        Else
            '            inputAsset = ExchangeService.Asset.ERC20Token
            '        End If
            'End Select
            'Select Case (OutputAmountCurrency.CoinCode.ToLower)
            '    Case "btc"
            '        outputAmountAsset = ExchangeService.Asset.BTC
            '    Case "eth"
            '        outputAmountAsset = ExchangeService.Asset.ETH
            '    Case Else
            '        If OutputAmountCurrency.isTronBlockchain Then
            '            outputAmountAsset = ExchangeService.Asset.USDT
            '        Else
            '            outputAmountAsset = ExchangeService.Asset.ERC20Token
            '        End If
            'End Select

            'we may use InputNetwork instead of InputBlockchain
            Dim InputBlockchain As ExchangeService.Blockchain = ExchangeService.Blockchain.None
            If InputCoin.isEthBlockchain Then
                InputBlockchain = ExchangeService.Blockchain.EthereumMainnet
            ElseIf InputCoin.isTronBlockchain Then
                InputBlockchain = ExchangeService.Blockchain.Tron
            ElseIf InputCoin.isBtcBlockchain Then
                InputBlockchain = ExchangeService.Blockchain.BTC
            End If

            Dim feetype As eFeeType = GetTransferFeeWithProfit(Customer, Nothing, usdAmount, 0, SendAnonymously, cardProvider <> ExchangeService.CardProvider.None, 0, withdrawExchange, OutputCoin.CoinCode, eTransferDirection.None, False).Type
            Dim client As New ExchangeService.TokensExchangeServiceClient
            Dim req As New ExchangeService.EstimateTransferRequest With {
                    .Input = New ExchangeService.AssetAmount With {.Amount = If(Direction = eTransferDirection.Sending OrElse feetype = eFeeType.GlossBased, OutputAmount, 0),
                                                                    .Asset = inputAsset},
                    .Output = New ExchangeService.AssetOutput With {.OutputAddress = toAddress,
                                                                    .Amount = New ExchangeService.AssetAmount With {.Amount = If(Direction = eTransferDirection.Receiving OrElse feetype = eFeeType.GlossBased, OutputAmount, -1),
                                                                                                                    .Asset = outputAmountAsset},
                                                                    .NominatedIn = outputAsset,
                                                                    .Network = If(Spritz1000, "MATIC", OutputCoin.Network)
                                                                    },
                    .ExchangeInfo = ExchangeInfo1,
                    .SecondExchangeInfo = ExchangeInfo2,
                    .UseSecondExchange = ExchangeInfo2 IsNot Nothing,
                    .NeedSameAssetExchange = NeedSameAssetExchange,
                    .NeedWalletTransfer = Not fromAppO.autoReplinish,
                    .WithdrawToBankExchangeInfo = BankInfo,
                    .EnoughReserve = ReserveExists AndAlso usdAmount < 10000,
                    .ReserveExists = ReserveExists,
                    .SendAnonymously = SendAnonymouslyPrivate,
                    .IntermediateWallets = splits,
                    .TaskDestination = taskDestination,
                    .CardProvider = cardProvider,
                    .SystemCommissionPercent = feeExchangeSpread,
                    .InputBlockchain = InputBlockchain,
                    .InputNetwork = InputCoin.Network,
                    .MaxSlippagePercent = allowedSlippage,
                    .MaxTransferAttempts = allowedRetries,
                    .NeedAllowance = False' Not fromAppO.autoReplinish
                }

            Dim response As ExchangeService.EstimateTransferResponseV2
            Try
                response = client.EstimateTransferV2(req)
            Catch ex As Exception When ex.ToString.Contains("TES: Validation errors")
                Throw New gsException(ex.Message.Replace("TES: Validation errors:", "").Replace(vbCrLf & vbTab, vbCrLf))
            End Try

            'Dim gas = GasMgr.NetworkFee(InputCoin.CoinCode, Speed) * transfers
            Dim network As DataItem = SessionBasket.AvailableNetworks(OutputCoin.CoinCode).FirstOrDefault(Function(x) x.Value3 = "True")
            If network Is Nothing AndAlso (RequestRequired = True OrElse reservePoolExists = False) Then
                Throw New gsException("Output coin network wasn't found")
            End If
            If network Is Nothing Then
                response.Results = New ExchangeService.EstimateTransferResponse() {}
            End If
            For Each res In response.Results
                Dim gasFee = res.Fees.FirstOrDefault(Function(x) x.FeeType = ExchangeService.FeeType.Network)
                Dim out As New FeeInfo
                Dim anonumous As eAnonymousType
                If SendAnonymously Then
                    anonumous = eAnonymousType.Monero
                Else
                    anonumous = eAnonymousType.None
                End If
                If IncludeProfit Then
                    If feetype = eFeeType.GlossBased Then
                        out.SendingFee = GetTransferFeeWithProfit(Customer, res.Fees, usdAmount, 0, anonumous, cardProvider <> ExchangeService.CardProvider.None, 0, withdrawExchange, OutputCoin.CoinCode, eTransferDirection.None, False).Amount
                        out.ReceivingFee = 0
                    Else
                        out.FeeDetails = New SortedDictionary(Of String, Decimal)

                        Dim trueCost As Decimal = GetTransferFeeWithProfit(Customer, res.Fees, 0, 0, anonumous, cardProvider <> ExchangeService.CardProvider.None, 0, withdrawExchange, OutputCoin.CoinCode, eTransferDirection.None, False).Amount  'true exchange cost
                        Dim price As Decimal = GetTransferFeeWithProfit(Customer, res.Fees, usdAmount, 0, anonumous, cardProvider <> ExchangeService.CardProvider.None, 0, withdrawExchange, OutputCoin.CoinCode, eTransferDirection.None, False).Amount
                        Dim serviceFee As Decimal = price - trueCost

                        If Direction = eTransferDirection.Sending Then
                            out.ReceivingFee = trueCost - If(gasFee IsNot Nothing, gasFee.AmountUSD, 0)
                            out.SendingFee = serviceFee + If(gasFee IsNot Nothing, gasFee.AmountUSD, 0)

                            out.FeeDetails.Add("Gas", If(gasFee IsNot Nothing, gasFee.AmountUSD, 0))
                            out.FeeDetails.Add("Service Fee", serviceFee)
                        ElseIf Direction = eTransferDirection.Receiving Then
                            out.SendingFee = price
                            out.ReceivingFee = 0

                            out.FeeDetails.Add("Gas", If(gasFee IsNot Nothing, gasFee.AmountUSD, 0))
                            out.FeeDetails.Add("Service Fee", serviceFee)
                            out.FeeDetails.Add("Exchange Fee", trueCost)
                        End If
                    End If
                Else
                    If Direction = eTransferDirection.Sending Then
                        out.ReceivingFee = GetTransferFeeWithProfit(Customer, res.Fees, 0, 0, anonumous, cardProvider <> ExchangeService.CardProvider.None, 0, withdrawExchange, OutputCoin.CoinCode, eTransferDirection.None, False).Amount
                        out.SendingFee = If(gasFee IsNot Nothing, gasFee.AmountUSD, 0)
                    Else
                        out.SendingFee = GetTransferFeeWithProfit(Customer, res.Fees, 0, 0, anonumous, cardProvider <> ExchangeService.CardProvider.None, 0, withdrawExchange, OutputCoin.CoinCode, eTransferDirection.None, False).Amount
                        out.ReceivingFee = 0
                    End If
                End If
                out.InputAmount = res.InputAmount
                out.Network = res.Network
                out.Type = feetype
                out.OutputAmount = res.OutputAmount

                If network?.ID = res.Network Then
                    out.Choosen = True
                End If

                output.Add(out)
            Next
        End If
        If RequestRequired = False Then
            Dim gas = GasMgr.NetworkFeeV2(OutputCoin, Speed) * transfers
            If InputCoin.isBtcBlockchain Then
                'Dim te = Bitcoin.PrepareSendAsync(FromAccount.Address, pk, ToAccount.Address, InputCoin, amount, Speed).GetAwaiter.getresult()
            End If

            If reserveWallet IsNot Nothing Then
                Dim toAmountCoin = CDec(Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(OutputCoin.CoinCode, "USDC", usdAmount)).GetAwaiter.GetResult())
                Dim fromAmountCoin = CDec(Task.Run(Async Function() Await GlobalStaffing.CoinRates.GetAmountFromFiatAsync(InputCoin.CoinCode, "USDC", usdAmount)).GetAwaiter.GetResult())
                Dim reserveUsageFee = Task.Run(Async Function() Await ReservePoolMgr.EstimateReservePoolUsageFeeV2(Customer.ReserveID, InputCoin, OutputCoin, fromAmountCoin, toAmountCoin)).GetAwaiter().GetResult().FeeAmountFiat
                gas += reserveUsageFee
            End If

            Dim x = Customer.TotalFee(Customer.eFee.Wallet, gas, usdAmount)

            If FromAccount.IsBB Then
                If ToAccount IsNot Nothing AndAlso ToAccount.ID > 0 AndAlso ToAccount.IsBB Then
                    'deduct ETH gas 
                    x.Amount -= gas
                    gas = 0
                ElseIf ToWalletAddress <> "" Then
                    Dim bbW = AppBB(ToWalletAddress, OutputCoin.CoinCode)
                    If bbW IsNot Nothing Then
                        'deduct ETH gas 
                        x.Amount -= gas
                        gas = 0
                    End If
                    toAddress = ToWalletAddress
                ElseIf toAddress <> "" Then
                    Dim bbW = AppBB(toAddress, OutputCoin.CoinCode)
                    If bbW IsNot Nothing Then
                        'deduct ETH gas 
                        x.Amount -= gas
                        gas = 0
                    End If
                End If
            End If

            Dim out As New FeeInfo

            If IncludeProfit Then
                If Direction = eTransferDirection.Sending Then
                    out.ReceivingFee = Math.Floor(usdAmount * feeExchangeSpread) / 100
                    out.SendingFee = x.Amount
                Else
                    out.ReceivingFee = 0
                    out.SendingFee = x.Amount + Math.Floor(usdAmount * feeExchangeSpread) / 100
                End If
            Else
                out.ReceivingFee = 0
                out.SendingFee = gas
            End If
            out.Type = x.Type
            out.Network = OutputCoin.Network
            out.Choosen = True

            out.FeeDetails = New SortedDictionary(Of String, Decimal)
            out.FeeDetails.Add("Gas", gas)
            out.FeeDetails.Add("Service Fee", x.Amount - gas)

            Dim existing = output.FirstOrDefault(Function(z) z.Network = out.Network)
            If existing Is Nothing OrElse existing.SendingFee + existing.ReceivingFee > out.SendingFee + out.ReceivingFee Then
                output.Add(out)
                If existing IsNot Nothing Then
                    output.Remove(existing)
                End If
            End If
        End If

        For Each fee In output
            If Guarantee Then
                fee.SendingFee += usdAmount * 0.02
                fee.FeeDetails.Add("Gurantee", usdAmount * 0.02)
            End If

            fee.ReceivingFee = Math.Ceiling(fee.ReceivingFee * 100) / 100
            fee.SendingFee = Math.Ceiling(fee.SendingFee * 100) / 100

            If RequestRequired = False AndAlso RequestAllNetworks = True AndAlso String.IsNullOrEmpty(fee.Network) = False Then
                fee.Choosen = False
            End If

            fee.toAddress = toAddress
        Next

        If output.Count = 1 Then
            output(0).Choosen = True
        Else
            Dim bestMatch = output.FirstOrDefault(Function(x) String.Compare(x.Network, OutputCoin.Network, True) = 0)
            If bestMatch IsNot Nothing Then bestMatch.Choosen = True
        End If

        output.Sort()
        Return output
    End Function

    Public Shared Function AvailableNetworks(CoinCode As String) As List(Of DataItem)
        Dim key As String = "AvailableNetworks" & CoinCode.ToUpper
        Dim List As List(Of DataItem)
        If Web.HttpContext.Current IsNot Nothing Then
            List = CType(Web.HttpContext.Current.Items(key), List(Of DataItem))
            If List IsNot Nothing Then
                Return List
            End If
        End If


        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        List = CType(cache.Retrieve(key, False), List(Of DataItem))

        If List Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim coin = CurrentVisitor.ActiveCustomer.AllCoins.FirstOrDefault(Function(x) x.Value.CoinCode.ToLower = CoinCode.ToLower).Value
                    Select Case CoinCode.ToLower
                        Case "bbusdc", "bbusdt", "bbeth", "bbbtc"
                            List = New List(Of DataItem)
                            List.Add(New DataItem With {.ID = "BB", .Value = "BB", .Value2 = "^(0x)[0-9A-Fa-f]{40}$", .Value3 = "True"})
                        Case Else
                            Dim asset As ExchangeService.Asset
                            Select Case (CoinCode.ToLower)
                                Case "btc"
                                    asset = ExchangeService.Asset.BTC
                                Case "eth"
                                    asset = ExchangeService.Asset.ETH
                                Case "eur"
                                    asset = ExchangeService.Asset.EUR
                                Case "gbp"
                                    asset = ExchangeService.Asset.GBP
                                Case "usdc"
                                    asset = ExchangeService.Asset.USDC
                                Case "usdt"
                                    asset = ExchangeService.Asset.USDT
                                Case "xmr"
                                    asset = ExchangeService.Asset.XMR
                                Case "trx"
                                    asset = ExchangeService.Asset.TRX
                                Case "zil"
                                    asset = ExchangeService.Asset.ZIL
                                Case "etc"
                                    asset = ExchangeService.Asset.ETC
                                Case "xrp"
                                    asset = ExchangeService.Asset.XRP
                                Case "kda"
                                    asset = ExchangeService.Asset.KDA
                                Case "doge"
                                    asset = ExchangeService.Asset.DOGE
                                Case "ltc"
                                    asset = ExchangeService.Asset.LTC
                                Case "bel"
                                    asset = ExchangeService.Asset.BEL
                                Case "lky"
                                    asset = ExchangeService.Asset.LKY
                                Case "kas"
                                    asset = ExchangeService.Asset.KAS
                                Case Else
                                    asset = ExchangeService.Asset.ERC20Token
                            End Select

                            Dim client As New ExchangeService.TokensExchangeServiceClient
                            Dim res = client.GetAssetDetails(New ExchangeService.GetAssetDetailsRequest With {
                                                     .Asset = New ExchangeService.AssetInfo With {.Asset = asset, .ContractAddress = coin?.ContractAddress, .CoinCode = CoinCode},
                                                     .ExchangeInfo = New ExchangeService.ExchangeAccountAuth With {.Exchange = ExchangeService.Exchange.Binance, .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseCarousel}
                                                     }
                                                     )

                            List = res.Networks.Select(Function(x) New DataItem With {.ID = x.Network, .Value = x.Title, .Value2 = x.AddressRegex, .Value3 = x.IsDefault}).ToList

                            If CoinCode.ToUpper = "USDT" Then
                                Dim item = List.Where(Function(x) x.ID = "TRX").FirstOrDefault
                                If item IsNot Nothing Then
                                    item.Value3 = "True"
                                End If
                            End If
                            List = List.OrderBy(Function(x) If(CBool(x.Value3), 0, 1)).ToList

                            'List.Insert(0, New DataItem With {.ID = "BB", .Value = "BB", .Value2 = "^(0x)[0-9A-Fa-f]{40}$", .Value3 = "True"})

                    End Select
                    cache.Insert(key, List, New CreatePolicy(If(List?.Count > 0, 60, 5), True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                List = CType(PollForCachedObj(key), List(Of DataItem))
            Catch ex As Exception
                Throw New Exception("Error getting AvailableNetworks", ex)
            End Try
        End If

        If Web.HttpContext.Current IsNot Nothing Then
            Web.HttpContext.Current.Items(key) = List
        End If

        Return List
    End Function

    Public Shared Function GetExchangeWhitelistAddresses(app As CustomerApp, CoinCode As String) As List(Of ListItem)
        Dim ExchangeInfo1 = New ExchangeService.ExchangeAccountAuth With {
                        .Exchange = app.exchangeID,
                        .Credentials = New ExchangeService.ExchangeApi() With {
                            .ApiKey = app.apiKey,
                            .ApiSecret = app.SecretKey
                        },
                        .ExchangeAccountToUse = ExchangeService.ExchangeAccountUseType.UseSpecified,
                        .Proxy = If(Not String.IsNullOrEmpty(app.proxy), New ExchangeService.ProxyAccount With {.RawData = app.proxy}, Nothing)
                    }

        Dim client = Biz.Services.ServiceFactory.GetTokensExchangeService
        Dim walletResult As GetWhitelsitedAddressesResult = Nothing
        Try
            walletResult = client.GetWhitelistedAddresses(New GetWhitelsitedAddressesRequest With {
                                       .AccountInfo = ExchangeInfo1,
                                       .CoinCode = CoinCode
                                    })
        Catch ex As Exception
            Throw New Exception($"Error retrieving whitelisted addresses from {app.exchangeID.ToString}", ex)
        End Try

        Return walletResult.Addresses.Select(Function(x) New ListItem(x.Network, x.Address)).ToList
    End Function

    Public Shared Property AvailableFeeFunds(CustomerID As Integer) As DataItem
        Get
            Dim key As String = "AvailableFeeFunds" & CustomerID

            Dim output As DataItem = Nothing
            If Web.HttpContext.Current IsNot Nothing Then
                output = CType(Web.HttpContext.Current.Items(key), DataItem)
            End If

            If output IsNot Nothing Then
                Return output
            End If


            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), DataItem)

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CustomerID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim DT = DB.ExecuteDT(CN, "spGetAvailableFeeFunds", params.ToArray)
                            output = New DataItem() With {.Value = Val(DT.Rows(0)("amount").ToString), .Value2 = Val(DT.Rows(0)("pending").ToString), .ID = "usdc"}
                        End Using

                        cache.Insert(key, output, New CreatePolicy(3, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), DataItem)
                Catch ex As Exception
                    Throw New Exception("Error getting AvailableFeeFunds", ex)
                End Try
            End If

            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items(key) = output
            End If
            Return output

        End Get
        Set(value As DataItem)
            Dim key As String = "AvailableFeeFunds" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(3, True), True, False)
            End If
        End Set
    End Property
    Public Shared Function CheckFeeFunds(Customer As Customer, EstimateFees As Decimal, TransactionAmount As Decimal, FromAccountID As Integer, ToAccountID As Integer) As Dictionary(Of String, String)
        Dim availableForFee As Decimal = CDec(SessionBasket.AvailableFeeFunds(Customer.ID).Value) - CDec(SessionBasket.AvailableFeeFunds(Customer.ID).Value2)
        Dim output As New Dictionary(Of String, String)

        Dim entryWallet As Account = Customer.EntryWallet 'Customer.Accounts.FirstOrDefault(Function(x) x.ID = FromAccountID)
        Dim fees As Decimal = EstimateFees 'Math.Floor(EstimateFees * 1.15 * 100) / 100

        If FromAccountID <> entryWallet.ID Then
            TransactionAmount = 0 'only check if enough fee in primary, if fromAccount is not primary
        End If

        Dim need As Decimal = 0
        Dim availableWallet As Decimal = SessionBasket.AvailableFunds(Customer.ID, entryWallet.Address, entryWallet.CoinCode).availableFiat
        Dim availableUSDC As Decimal = CoinRates.ConvertAmountAsync(entryWallet.CoinCode, "USDC", availableWallet).GetAwaiter.GetResult

        Dim gasPrice As Decimal = 0 'GasMgr.NetworkFee("USDC", eTransferSpeed.Fast)
        If fees < 5 Then
            gasPrice = 5 - fees
        End If

        If Customer.IsMasterCustomer = False AndAlso availableForFee - fees - gasPrice < 0 Then
            If Customer.feeReplenishMin < 0 Then 'post-pay
                If Customer.feeReplenishAmount <= 0 OrElse Customer.feeReplenishAmount + availableForFee - fees < 0 Then
                    need = Math.Ceiling((fees + gasPrice + -availableForFee) * 100) / 100
                Else
                    need = Customer.feeReplenishAmount
                End If
            Else 'pre-pay
                If fees + gasPrice - availableForFee >= Customer.feeReplenishAmount Then
                    need = Math.Ceiling((fees + gasPrice - availableForFee) * 100) / 100
                ElseIf Customer.feeReplenishAmount > availableUSDC Then
                    need = availableUSDC
                Else
                    need = Customer.feeReplenishAmount
                End If
            End If
            'below is increasing fee for no reason if transation is BB or in Tron
            'If need > 0 Then
            '    need += GasMgr.NetworkFee("USDC", eTransferSpeed.Fast)
            'End If
        End If

        If need > 0 AndAlso need < 5 Then
            need = 5
        End If

        'ElseIf fromWallet?.Type = 1 AndAlso need + TransactionAmount >= SessionBasket.AvailableFunds(Customer.ID, fromWallet.Address, fromWallet.CoinCode).availableFiat Then
        If need + TransactionAmount > availableWallet Then
            If TransactionAmount > availableWallet Then
                output.Add("result", "fail")
                output.Add("message", "Not Enough Available Funds")
            ElseIf (ToAccountID = 0 OrElse entryWallet.ID <> ToAccountID) AndAlso need > Customer.feeReplenishAmount Then  'alow to move money to primary account without fees
                output.Add("result", "fail")
                output.Add("message", $"Not Enough Funds to auto replenish Fee Account (${need})")
            ElseIf (ToAccountID = 0 OrElse entryWallet.ID <> ToAccountID) Then
                output.Add("result", "fail")
                output.Add("message", "Not Enough Funds to replenish Fee Account")
            Else
                output.Add("result", "success")
                output.Add("message", "")
            End If
        ElseIf need <= Customer.feeReplenishAmount Then
            output.Add("result", "success")
            output.Add("message", "")
            need = 0
        ElseIf need > 0 AndAlso Customer.feeReplenishAmount <= 0 Then
            output.Add("result", "fail")
            output.Add("message", "Not Enough Funds in Fee Account. Auto-Replenishment is OFF")
        Else
            If need <= Customer.feeReplenishAmount * 2 Then
                output.Add("result", "success")
            Else
                output.Add("result", "confirm")
            End If
            output.Add("message", "")
        End If
        output.Add("needed", need)

        Return output
    End Function
    Public Shared Function CheckAvailableFunds(Customer As Customer, Wallet As Account, TransactionAmount As Decimal, Fees As Decimal, Optional skipFeeCheck As Boolean = False) As Decimal
        'Fees = Fees * 1.15

        Dim availCoin As Decimal = CDec(SessionBasket.AvailableFunds(Customer.ID, Wallet.Address, Wallet.CoinCode).availableCoin)

        If availCoin >= TransactionAmount Then
            Dim availFeeFund As Decimal = 0
            If Not skipFeeCheck Then
                availFeeFund = CDec(SessionBasket.AvailableFeeFunds(Customer.ID).Value) - CDec(SessionBasket.AvailableFeeFunds(Customer.ID).Value2)
            End If

            If Fees > availFeeFund Then
                If Customer.feeReplenishAmount > 0 Then
                    Fees = Math.Max(Fees, Customer.feeReplenishAmount)
                End If

                If Fees > 0 AndAlso Wallet.CoinCode <> "USDC" Then
                    Fees = CoinRates.ConvertAmountAsync("USD", Wallet.CoinCode, Fees).GetAwaiter.GetResult
                End If

                If Wallet.Type = eAccountType.IncomeWallet Then
                    TransactionAmount += Fees
                End If
            End If
        End If

        Return availCoin - TransactionAmount
    End Function



    Public Shared Function GetTransferFeeWithProfit(Customer As Customer, Fees As IEnumerable(Of ExchangeService.Fee), fiatGrossAmount As Decimal, fiatReserveAmount As Decimal, Anonymous As eAnonymousType, CardFill As Boolean, TransactionID As Integer, WithdrawExchange As ExchangeService.Exchange, toCoinCode As String, Direction As eTransferDirection, allowChange As Boolean) As FeeAmount
        Dim tempFees As Decimal = fiatReserveAmount
        Dim withdrawFees As Decimal = 0

        If Fees IsNot Nothing Then
            For Each fee In Fees
                If fee.FeeType = ExchangeService.FeeType.TESSystem Then
                    Continue For 'ignore spread fees
                End If

                If fee.FeeType = ExchangeService.FeeType.ReplenishmentWithdrawal Then
                    If fiatGrossAmount >= 3000 Then '3000 is withdrawal trigger set in Anton's service
                        tempFees += fee.AmountUSD
                    Else
                        tempFees += fee.AmountUSD / 3000 * fiatGrossAmount
                    End If
                Else
                    If fee.FeeType = ExchangeService.FeeType.Withdrawal Then
                        withdrawFees += fee.AmountUSD
                    Else
                        tempFees += fee.AmountUSD
                    End If
                End If
            Next
        End If
        Dim spent As Decimal
        If allowChange Then
            spent = tempFees + withdrawFees
        Else
            spent = Math.Max(0, tempFees + withdrawFees)
        End If


        If fiatGrossAmount = 0 Then 'show actual fees.  don't include profits
            Return New FeeAmount() With {.Amount = Math.Ceiling((tempFees + withdrawFees) * 100) / 100}
        Else
            Dim output As New FeeAmount
            Dim outputWithdrawl As New FeeAmount
            Dim padding As Decimal = 0


            If Anonymous > eAnonymousType.None AndAlso Customer.feeAnonymous > 0 Then
                output.Add(Customer.TotalFee(Customer.eFee.Anonymous, spent, fiatGrossAmount))
                spent = 0 'dont add again
            ElseIf CardFill Then
                output.Add(Customer.TotalFee(Customer.eFee.Card, spent, fiatGrossAmount))
                spent = 0 'dont add again
            ElseIf WithdrawExchange <> ExchangeService.Exchange.None AndAlso WithdrawExchange <> ExchangeService.Exchange.Coinbase AndAlso WithdrawExchange <> ExchangeService.Exchange.SendWyre Then
                output.Add(Customer.TotalFee(Customer.eFee.Exchange, spent, fiatGrossAmount))
                spent = 0 'dont add again
            End If

            If output.Type <> eFeeType.GlossBased Then
                If TransactionID > 0 Then 'find all intermediate transactions in case then need to be counted toward total fee
                    Dim feeNeeded As Boolean = False
                    If Anonymous > eAnonymousType.None Then
                        If Customer.feeAnonymousType <> eFeeType.GlossBased Then
                            feeNeeded = True
                        End If
                    ElseIf CardFill Then
                        If Customer.feeCardType <> eFeeType.GlossBased Then
                            feeNeeded = True
                        End If
                    ElseIf Customer.feeExchangeType <> eFeeType.GlossBased Then
                        feeNeeded = True
                    End If

                    If feeNeeded Then
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim DT As DataTable = DB.ExecuteDT(CN, "spGetTransactionFeesSpent", New SqlParameter() {
                                                               New SqlParameter("@transactionID", TransactionID),
                                                               New SqlParameter("@typeID", 1),
                                                               New SqlParameter("@notCountedOnly", 1)}) 'only collect previous spents when nothing was charged for them
                            output.Add(Customer.TotalFee(Customer.eFee.Wallet, DT.Rows(0).Item("amount") + spent, fiatGrossAmount))
                        End Using
                    Else
                        output.Add(Customer.TotalFee(Customer.eFee.Wallet, spent, fiatGrossAmount))
                    End If
                Else
                    If CardFill = False AndAlso Anonymous = eAnonymousType.None AndAlso WithdrawExchange = ExchangeService.Exchange.None Then
                        output.Add(Customer.TotalFee(Customer.eFee.Wallet, spent, fiatGrossAmount))
                    End If
                    padding = Math.Floor(output.Amount * 0.15 * 100) / 100
                End If
            End If

            If Customer.ExchangeFee > 0 Then
                output.Amount += Math.Ceiling(fiatGrossAmount * Customer.ExchangeFee) / 100
            End If

            Select Case WithdrawExchange
                Case ExchangeService.Exchange.Coinbase
                    outputWithdrawl = Customer.TotalFee(Customer.eFee.WithdrawCoinbase, withdrawFees, fiatGrossAmount)
                Case ExchangeService.Exchange.SendWyre
                    If toCoinCode.ToLower = "usdc" Then
                        outputWithdrawl = Customer.TotalFee(Customer.eFee.WithdrawSendWyreUSD, withdrawFees, fiatGrossAmount)
                    Else
                        outputWithdrawl = Customer.TotalFee(Customer.eFee.WithdrawSyndWyreOTH, withdrawFees, fiatGrossAmount)
                    End If
            End Select

            If output.Type = eFeeType.GlossBased Then
                output.Amount = Math.Ceiling(output.Amount * 100) / 100
            Else
                'If Direction = eTransferDirection.Receiving Then
                '    output.Amount = Math.Ceiling((padding + output.Amount + outputWithdrawl.Amount + withdrawFees) * 100) / 100
                'Else
                output.Amount = Math.Ceiling((padding + output.Amount + outputWithdrawl.Amount) * 100) / 100
                'End If
            End If

            Return output
        End If
    End Function

    <Obsolete>
    Public Shared Function ProcessingState(R As DataRow, OutputText As Boolean, AllowCancel As Boolean) As Object
        Dim ID As Integer = R("id")
        Dim State As GlobalStaffingCrypto.ExchangeTaskState = Val(R("exchangeState").ToString)
        Dim confirmStatus As eTransactionStatus = Common.ConvertInteger(R("confirmStatus"))
        Dim finished As Boolean = False

        Select Case confirmStatus
            Case eTransactionStatus.Complete, eTransactionStatus.Cancelled
                finished = True
                AllowCancel = False
            Case eTransactionStatus.SentToDestination, eTransactionStatus.bbBurn, eTransactionStatus.Processing
                AllowCancel = False
        End Select

        If CDate(R("createDate")) > Now Then
            If OutputText Then
                Return "<div class='tStatus'><span class='mt-1 mb-1 dib t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Scheduled") & " - " & Common.DateText(CDate(R("createDate")), 2) & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",-1)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"
            Else
                Return New DataItem With {.ID = ID, .Value = "0", .Value2 = "<div class='tStatus'><span class='mt-1 mb-1 dib t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Scheduled") & " - " & Common.DateText(CDate(R("createDate")), 2) & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",-1)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"}
            End If
        ElseIf Common.ConvertInteger(R("cancelBy")) > 0 AndAlso Not finished Then
            If OutputText Then
                Return "<div class='tStatus w_progrs' data-pending-status='" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancelling") & "'><div Class='progress thin'><div Class='progress-bar' data-id='" & ID & "' style='width:0%;'>&nbsp;</div></div> <span class='stat_prog_txt mt-1 mb-1' style='font-size: 11px;display: block;line-height: 12px;'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancelling") & " ...</span></div><span class='t_status_eta muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "ETA") & ": 1 " & LabelMgr.GetText(LabelMgr.eType.Label, "min") & "</span>"
            Else
                Return New DataItem With {.ID = ID, .Value = "0", .Value2 = "<div class='tStatus w_progrs' data-pending-status='" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancelling") & "'><div Class='progress thin'><div Class='progress-bar' data-id='" & ID & "' style='width:0%;'>&nbsp;</div></div> <span class='stat_prog_txt mt-1 mb-1' style='font-size: 11px;display: block;line-height: 12px;'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancelling") & " ...</span></div><span class='t_status_eta muted'>" & LabelMgr.GetText(LabelMgr.eType.Label, "ETA") & ": 1 " & LabelMgr.GetText(LabelMgr.eType.Label, "min") & "</span>"}
            End If
        ElseIf (confirmStatus = eTransactionStatus.Processing _
                                    OrElse confirmStatus = eTransactionStatus.ProcessingInt _
                                     OrElse confirmStatus = eTransactionStatus.Step6 _
                                      OrElse confirmStatus = eTransactionStatus.Step7 _
                                      OrElse confirmStatus = eTransactionStatus.SentToDestination _
                                      OrElse (confirmStatus = eTransactionStatus.Pending AndAlso Val(R("exchangeState").ToString) > 10)) AndAlso R("exchangeState").ToString <> "" Then 'processing
            Dim output As DataItem

            Select Case State
                Case GlobalStaffingCrypto.ExchangeTaskState.New, GlobalStaffingCrypto.ExchangeTaskState.NewV2, GlobalStaffingCrypto.ExchangeTaskState.NewDirect
                    output = New DataItem With {.ID = ID, .Value = "5", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Transfer Started")}
                Case GlobalStaffingCrypto.ExchangeTaskState.PreparingIntermediate
                    output = New DataItem With {.ID = ID, .Value = "10", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Preparing Wallet")}
                Case GlobalStaffingCrypto.ExchangeTaskState.PreparingDone
                    output = New DataItem With {.ID = ID, .Value = "15", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Preparing Transfer")}
                Case GlobalStaffingCrypto.ExchangeTaskState.ReadyForWalletTransfer
                    output = New DataItem With {.ID = ID, .Value = "20", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Transferring to Wallet")}
                Case GlobalStaffingCrypto.ExchangeTaskState.PrepareReserve
                    output = New DataItem With {.ID = ID, .Value = "25", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Preparing Reserve")}
                Case GlobalStaffingCrypto.ExchangeTaskState.TransferingBB
                    output = New DataItem With {.ID = ID, .Value = "26", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Internal Transfer")}
                Case GlobalStaffingCrypto.ExchangeTaskState.TransferingReserve
                    output = New DataItem With {.ID = ID, .Value = "27", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Transferring Reserve")}
                Case GlobalStaffingCrypto.ExchangeTaskState.BurnBB
                    output = New DataItem With {.ID = ID, .Value = "28", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Internal Ledger sync")}
                Case GlobalStaffingCrypto.ExchangeTaskState.MoneySentFromWallet
                    output = New DataItem With {.ID = ID, .Value = "30", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Confirming Transfer")}
                Case GlobalStaffingCrypto.ExchangeTaskState.MoneySentFromWalletNetConfirmed
                    output = New DataItem With {.ID = ID, .Value = "40", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Transferring to Exchange")}
                Case GlobalStaffingCrypto.ExchangeTaskState.MoneyArrivedToExchange
                    output = New DataItem With {.ID = ID, .Value = "50", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Exchanging")}
                Case GlobalStaffingCrypto.ExchangeTaskState.ExchangeDone
                    output = New DataItem With {.ID = ID, .Value = "60", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Withdrawing from Exchange")}
                Case GlobalStaffingCrypto.ExchangeTaskState.WitdrawnFromExchange, GlobalStaffingCrypto.ExchangeTaskState.AwaitingConsolidation, GlobalStaffingCrypto.ExchangeTaskState.AwaitingMoneyAtBankWithdrawalExchange
                    output = New DataItem With {.ID = ID, .Value = "70", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Withdrawing from Exchange")}
                Case GlobalStaffingCrypto.ExchangeTaskState.MoneyArrivedToBankWithdrawalExchange
                    output = New DataItem With {.ID = ID, .Value = "80", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Waiting to Withdraw to Bank")}
                Case GlobalStaffingCrypto.ExchangeTaskState.ExchangeDoneOnBankWithdrawalExchange, GlobalStaffingCrypto.ExchangeTaskState.WithdrawalToBankCreated
                    output = New DataItem With {.ID = ID, .Value = "90", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Withdrawing to Bank")}
                Case GlobalStaffingCrypto.ExchangeTaskState.AwaitingBankConfirmation, GlobalStaffingCrypto.ExchangeTaskState.AwaitingDefiConfirmation, GlobalStaffingCrypto.ExchangeTaskState.AwaitingFees
                    output = New DataItem With {.ID = ID, .Value = "90", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Confirming Transfer")}
                Case GlobalStaffingCrypto.ExchangeTaskState.Complete
                    output = New DataItem With {.ID = ID, .Value = "95", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Completing Transfer")}
                Case GlobalStaffingCrypto.ExchangeTaskState.FinalSendingFromImmediate
                    output = New DataItem With {.ID = ID, .Value = "95", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Completing Transfer")}
                Case GlobalStaffingCrypto.ExchangeTaskState.Cancelled
                    output = New DataItem With {.ID = ID, .Value = "0", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "Cancelled")}
                Case Else
                    output = New DataItem With {.ID = ID, .Value = "0", .Value2 = LabelMgr.GetText(LabelMgr.eType.Label, "unknown")}
            End Select

            If OutputText Then
                Return "<div class='tStatus w_progrs'" & If(output.Value <> "0", " data-pending-status='" & output.Value2 & "'", "") & "><div Class='progress thin'><div Class='progress-bar' data-id='" & ID & "' style='width:" & output.Value & "%;'>&nbsp;</div></div> <span class='stat_prog_txt mt-1 mb-1' style='font-size: 11px;display: block;line-height: 12px;'>" & output.Value2 & "</span></div>"
            Else
                output.Value2 = "<div class='tStatus w_progrs'" & If(output.Value <> "0", " data-pending-status='" & output.Value2 & "'", "") & "><div Class='progress thin'><div Class='progress-bar' data-perc='" & output.Value & "' data-id='" & ID & "' style='width:" & output.Value & "%;'>&nbsp;</div></div> <span class='stat_prog_txt mt-1 mb-1' style='font-size: 11px;display: block;line-height: 12px;'>" & output.Value2 & "</span></div>"
                Return output
            End If
        ElseIf confirmStatus = eTransactionStatus.mpcSign Then
            If OutputText Then
                Return "<div class='tStatus' data-pending-status='" & LabelMgr.GetText(LabelMgr.eType.Label, "Waiting Signature") & "'><span class='mt-1 mb-1 db t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Waiting Admin Confirmation") & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",0)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"
            Else
                Return New DataItem With {.ID = ID, .Value = "0", .Value2 = "<div class='tStatus'><span class='mt-1 mb-1 db t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Waiting Signature") & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",0)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"}
            End If
        ElseIf confirmStatus = eTransactionStatus.AdminConfirmation Then
            If OutputText Then
                Return "<div class='tStatus' data-pending-status='" & LabelMgr.GetText(LabelMgr.eType.Label, "Waiting Admin Confirmation") & "'><span class='mt-1 mb-1 db t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Waiting Admin Confirmation") & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",0)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"
            Else
                Return New DataItem With {.ID = ID, .Value = "0", .Value2 = "<div class='tStatus'><span class='mt-1 mb-1 db t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Waiting Admin Confirmation") & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",0)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"}
            End If
        ElseIf confirmStatus = eTransactionStatus.Pending AndAlso R("gasStatus") <> eTransactionStatus.Complete Then
            If OutputText Then
                Return "<div class='tStatus' data-pending-status='" & LabelMgr.GetText(LabelMgr.eType.Label, "refillingGas") & "'><span class='mt-1 mb-1 db t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "refillingGas") & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",0)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"
            Else
                Return New DataItem With {.ID = ID, .Value = "0", .Value2 = "<div class='tStatus'  data-pending-status='" & LabelMgr.GetText(LabelMgr.eType.Label, "refillingGas") & "'><span class='mt-1 mb-1 db t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "refillingGas") & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",0)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"}
            End If
        ElseIf confirmStatus = eTransactionStatus.Pending AndAlso R("feeStatus") <> eTransactionStatus.Complete AndAlso R("feeStatus") <> eTransactionStatus.Unknown Then
            If OutputText Then
                Return "<div class='tStatus'  data-pending-status='" & LabelMgr.GetText(LabelMgr.eType.Label, "refillingEscrow") & "'><span class='mt-1 mb-1 db t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "refillingEscrow") & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",0)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"
            Else
                Return New DataItem With {.ID = ID, .Value = "0", .Value2 = "<div class='tStatus'><span class='mt-1 mb-1 db t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "refillingEscrow") & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",0)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"}
            End If
        Else
            Dim IsProcessing As Boolean = False
            If (confirmStatus <> eTransactionStatus.Unknown _
                    AndAlso confirmStatus <> eTransactionStatus.Cancelled _
                    AndAlso confirmStatus <> eTransactionStatus.Complete) Then
                IsProcessing = True
            End If

            Dim StatusValue = SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = confirmStatus).Value

            If OutputText Then
                Return "<div class='tStatus'" & If(IsProcessing, " data-pending-status='" & StatusValue & "'", "") & "><span class='mt-1 mb-1 dib t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, StatusValue) & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",0)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"
            Else
                Return New DataItem With {.ID = ID, .Value = "0", .Value2 = "<div class='tStatus'" & If(IsProcessing, " data-pending-status='" & StatusValue & "'", "") & "><span class='mt-1 mb-1 dib t_status_label'>" & LabelMgr.GetText(LabelMgr.eType.Label, SessionBasket.TransactionStatuses.FirstOrDefault(Function(x) x.Key = confirmStatus).Value) & "</span>" & If(AllowCancel, "<a href='javascript:void(0)' class='trans_statusLnk mb-1 btn btn-default btn-xxxs round' onclick='transStatusCancel(" & R("id") & ",0)' style=""display:block;"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Cancel Payment") & "<svg class='icon-files'><use xlink:href='ui/assets/content/icons/icons.svg#icon-cross-mark'></use></svg></a>", "") & "</div>"}
            End If
        End If
    End Function

    Public Shared Property GetTransactionApprovals(UserID As Integer) As DataSet
        Get
            Dim key As String = "transactionApprovals" & UserID

            Dim output As DataSet

            output = CType(Web.HttpContext.Current.Items(key), DataSet)
            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), DataSet)

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@userID", UserID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim DS = DB.ExecuteDS(CN, "spGetTransactionApproval", params.ToArray)
                            DS.RemotingFormat = SerializationFormat.Binary
                            output = DS
                        End Using

                        cache.Insert(key, output, New CreatePolicy(5, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), DataSet)
                Catch ex As Exception
                    Throw New Exception("Error getting GetTransactionApprovals", ex)
                End Try
            End If

            Web.HttpContext.Current.Items(key) = output
            Return output
        End Get
        Set(value As DataSet)
            Dim key As String = "transactionApprovals" & UserID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(10, True), True, False)
            End If
            Web.HttpContext.Current.Items(key) = Nothing
        End Set
    End Property

    Public Shared Property GetTransactionForSign(CustomerID As Integer) As DataTable
        Get
            Dim key As String = "transactionForSign" & CustomerID

            Dim output As DataTable

            output = CType(Web.HttpContext.Current.Items(key), DataTable)
            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), DataTable)

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CustomerID))
                        If Visitor.User IsNot Nothing Then
                            params.Add(New SqlParameter("@userID", Visitor.User.ID))
                        End If

                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim Dt = DB.ExecuteDT(CN, "spGetTransactionForSign", params.ToArray)
                            Dt.RemotingFormat = SerializationFormat.Binary
                            output = Dt
                        End Using

                        cache.Insert(key, output, New CreatePolicy(5, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), DataTable)
                Catch ex As Exception
                    Throw New Exception("Error getting GetTransactionForSign", ex)
                End Try
            End If

            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items(key) = output
            End If
            Return output
        End Get
        Set(value As DataTable)
            Dim key As String = "transactionForSign" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(10, True), True, False)
            End If
            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items(key) = Nothing
            End If
        End Set
    End Property

    Public Shared Property ServiceTransactionRefresh(TransactionID As Integer) As Boolean
        Get
            Dim key As String = "needRefresh-" & TransactionID

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            Dim output = CType(cache.Retrieve(key, False), Boolean)

            Return output
        End Get
        Set(value As Boolean)
            Dim key As String = "needRefresh-" & TransactionID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value = False Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(1440, True), True, False)
            End If
        End Set
    End Property

    Public Shared Property GetCustomerApprovalRule(CustomerID As Integer) As DataTable
        Get
            Dim key As String = "customerApprovalRule" & CustomerID

            Dim output As DataTable

            output = CType(Web.HttpContext.Current.Items(key), DataTable)
            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), DataTable)

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CustomerID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim Dt = DB.ExecuteDT(CN, "spGetCustomerApprovalRule", params.ToArray)
                            Dt.RemotingFormat = SerializationFormat.Binary
                            output = Dt
                        End Using

                        cache.Insert(key, output, New CreatePolicy(1400, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), DataTable)
                Catch ex As Exception
                    Throw New Exception("Error getting CustomerApprovalRule", ex)
                End Try
            End If

            Web.HttpContext.Current.Items(key) = output
            Return output
        End Get
        Set(value As DataTable)
            Dim key As String = "customerApprovalRule" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(1400, True), True, False)
            End If
            Web.HttpContext.Current.Items(key) = Nothing
        End Set
    End Property

    Public Shared Function CustomerApprovalRule(RuleType As ApprovalRule.eRuleType, FromAccount As Account, ToType As ApprovalRule.eRuleTransactionType, ToID As Integer, AmountFiat As Decimal) As TransactionsApprovalRule
        Dim U As User = Visitor.User
        Dim C As Customer = Visitor.ActiveCustomer

        Dim where As String = ""

        If RuleType = ApprovalRule.eRuleType.Transaction Then
            where = "ruletypeid = " & RuleType & " and (isnull(triggerBy,0) = 0 or triggerBy = " & U.ID & ") and (isnull(fromAccountID,0) = 0 or fromAccountID = " & FromAccount.ID & ")"
            where &= " and ((isnull(toType,0) = 0 or toType = " & ToType & ") and (isnull(toID,0)=0 or toID = " & ToID & "))"
        Else
            where = "ruletypeid = " & RuleType & " and  (isnull(triggerBy,0) = 0 or triggerBy = " & U.ID & ")"
        End If

        Dim rows = GetCustomerApprovalRule(C.ID).Select(where, "approveBy5 desc, approveBy4 desc, approveBy3 desc, approveBy2a desc")
        Dim rule As ApprovalRule = Nothing
        If rows.Count > 0 Then
            rule = New ApprovalRule(rows(0))

            If RuleType = ApprovalRule.eRuleType.Transaction Then
                If rows(0)("amountFiat") = 0 OrElse AmountFiat > rows(0)("amountFiat") Then 'already more then limit
                    'do nothing
                Else
                    'check if over the limit within time interval
                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@ruleID", rule.ID))
                    Dim CN As SqlConnection = SessionBasket.CN
                    Dim DT As DataTable
                    Using CN
                        DT = DB.ExecuteDT(CN, "spGetCustomerApprovalRuleSpent", params.ToArray)
                    End Using
                    If Val(DT.Rows(0)("spent").ToString) + AmountFiat > rule.AmountFiat Then
                        'do nothing
                    Else
                        rule = Nothing
                    End If
                End If
            End If
        End If

        If RuleType = ApprovalRule.eRuleType.Transaction AndAlso rule Is Nothing AndAlso C.ConfirmPaymentSMS = False Then
            Return Nothing
        ElseIf RuleType = ApprovalRule.eRuleType.Transaction AndAlso rule Is Nothing AndAlso C.ConfirmPaymentSMS Then
            Dim R As New TransactionsApprovalRule
            R.ApproveBy1aID = C.MasterUserID
            Return R
        ElseIf rule IsNot Nothing Then
            Dim R As New TransactionsApprovalRule(rule)
            Return R
        Else
            Return Nothing
        End If
    End Function



    Public Shared Property SystemState() As Customer.eActiveStatus
        Get
            Dim key As String = "SystemState"

            Dim output As Customer.eActiveStatus

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), Customer.eActiveStatus)

            If output = Customer.eActiveStatus.None Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim DT = DB.ExecuteDT(CN, "spGetConfig", params.ToArray)
                            output = Val(DT.Rows(0)("systemState").ToString)
                        End Using

                        cache.Insert(key, output, New CreatePolicy(1400, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), Customer.eActiveStatus)
                Catch ex As Exception
                    Throw New Exception("Error getting SystemState", ex)
                End Try
            End If

            Return output

        End Get
        Set(value As Customer.eActiveStatus)
            Dim key As String = "SystemState"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            cache.Insert(key, value, New CreatePolicy(1400, True), True, False)

            Dim params As New List(Of SqlParameter)
            Dim CN As SqlConnection = SessionBasket.CN
            Using CN
                params.Add(New SqlParameter("@systemState", value))
                Dim DT = DB.ExecuteDT(CN, "spSaveConfig", params.ToArray)
            End Using
        End Set
    End Property

    Public Shared ReadOnly Property Countries() As DataSet
        Get
            Dim key As String = "Countries"

            Dim output As DataSet

            output = CType(Web.HttpContext.Current?.Items(key), DataSet)
            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), DataSet)

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim DS = DB.ExecuteDS(CN, "spGetCountry", params.ToArray)
                            DS.RemotingFormat = SerializationFormat.Binary
                            DS.Tables(0).TableName = "Country"
                            DS.Tables(1).TableName = "State"
                            DS.Relations.Add(New DataRelation("States", DS.Tables(0).Columns("countryCode"), DS.Tables(1).Columns("country")))
                            output = DS
                        End Using

                        cache.Insert(key, output, New CreatePolicy(1400, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), DataSet)
                Catch ex As Exception
                    Throw New Exception("Error getting Countries", ex)
                End Try
            End If

            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items(key) = output
            End If

            Return output
        End Get
    End Property

    Public Shared ReadOnly Property SendWyreCountries() As List(Of DataItem)
        Get
            Return New List(Of DataItem)()

            Dim key As String = "SendWyreCountries"
            Dim output As List(Of DataItem)

            output = CType(Web.HttpContext.Current.Items(key), List(Of DataItem))
            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), List(Of DataItem))

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim ser = New System.Web.Script.Serialization.JavaScriptSerializer
                        Dim json As String
                        Using wc As New WebClient
                            json = wc.DownloadString("https://api.sendwyre.com/v3/widget/supportedCountries")
                        End Using
                        Dim obj = ser.DeserializeObject(json)
                        If TypeOf obj Is Object() Then
                            Dim DT = Countries.Tables(0)
                            output = New List(Of DataItem)
                            For Each code As String In obj
                                Dim rows = DT.Select("countryCode = '" & code & "'")
                                If rows.Count > 0 Then
                                    output.Add(New DataItem With {.ID = code.ToUpper, .Value = rows(0).Item("countryName")})
                                End If
                            Next
                        End If

                        cache.Insert(key, output, New CreatePolicy(720, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), List(Of DataItem))
                Catch ex As Exception
                    Throw New Exception("Error getting SendWyreCountries", ex)
                End Try
            End If

            Web.HttpContext.Current.Items(key) = output
            Return output
        End Get
    End Property

    Public Shared ReadOnly Property ReferralStats() As DataItem
        Get
            Dim key As String = "ReferralStats" & CurrentVisitor.ActiveCustomer.ID
            Dim output As DataItem

            output = CType(Web.HttpContext.Current.Items(key), DataItem)
            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), DataItem)

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CurrentVisitor.ActiveCustomer.ID))
                        params.Add(New SqlParameter("@forDashboard", 1))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim DT = DB.ExecuteDT(CN, "spGetCommission", params.ToArray)
                            output = New DataItem() With {.Value = DT.Rows(0)("pending"), .Value2 = DT.Rows(0)("lifetime"), .Value3 = DT.Rows(0)("referral")}
                        End Using

                        cache.Insert(key, output, New CreatePolicy(720, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), DataItem)
                Catch ex As Exception
                    Throw New Exception("Error getting ReferralStats", ex)
                End Try
            End If

            Web.HttpContext.Current.Items(key) = output
            Return output
        End Get
    End Property

    Public Shared Property AsanaProjectData() As List(Of AsanaTeam)
        Get
            Dim output As List(Of AsanaTeam)

            Dim key As String = "asana"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), List(Of AsanaTeam))

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim asana = New Asana.Api.AsanaApiClient("1/1202280228011780:cbfd734f9ba5d2e5a8ec8429b992328f")
                        Dim spaces = asana.GetWorkspaces().Data.ToList
                        Dim teams = asana.GetTeamsInWorkspace(spaces.FirstOrDefault(Function(x) x.name = "wattum.io").gid).Data.Where(Function(x) x.name.EndsWith("*")).ToList

                        output = New List(Of AsanaTeam)
                        For Each t In teams
                            Dim team = New AsanaTeam With {.ID = t.gid,
                                                           .Name = t.name.Replace(" *", ""),
                                                           .Users = asana.GetUsersInTeam(t.gid).Data.Select(Function(x) New AsanaTeam.User With {.ID = x.gid, .Name = x.name}).ToList,
                                                           .Projects = New List(Of AsanaTeam.AsanaProject)
                                                          }

                            Dim projects = asana.GetTeamProjects(team.ID).Data.Where(Function(x) x.name.EndsWith("*")).ToList
                            For Each p In projects
                                team.Projects.Add(New AsanaTeam.AsanaProject With {
                                                    .ID = p.gid,
                                                    .Name = p.name.Replace(" *", ""),
                                                    .Fields = asana.GetProjectCustomFieldSetting(p.gid).Data.
                                                            Select(Function(x)
                                                                       Return New AsanaTeam.CustomField With {
                                                                            .ID = x.custom_field.gid,
                                                                            .Name = x.custom_field.name,
                                                                            .Type = x.custom_field.resource_type,
                                                                            .Required = x.is_important,
                                                                            .Choices = x.custom_field.enum_options?.Where(Function(z) z.enabled)?.
                                                                                Select(Function(z)
                                                                                           Return New AsanaTeam.CustomFieldChoice With {
                                                                                                .ID = z.gid,
                                                                                                .Color = z.color,
                                                                                                .Name = z.name}
                                                                                       End Function)?.ToList
                                                                           }
                                                                   End Function).ToList
                                                  })
                            Next

                            output.Add(team)
                        Next

                        cache.Insert(key, output, New CreatePolicy(1440, True), True, False)

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), List(Of AsanaTeam))
                Catch ex As Exception
                    Throw New Exception("Error getting AsanaProjectData", ex)
                End Try
            End If

            Return output
        End Get
        Set(value As List(Of AsanaTeam))
            Dim key As String = "asana"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(1440, True), True, False)
            End If
        End Set
    End Property

    Public Shared Property Notifications(CustomerID As Integer) As DataTable
        Get
            Dim key As String = "Notifications" & CustomerID


            Dim output As DataTable = Nothing

            If Web.HttpContext.Current IsNot Nothing Then
                output = CType(Web.HttpContext.Current.Items(key), DataTable)
            End If


            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheNameNotification)
            output = CType(cache.Retrieve(key, False), DataTable)

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CustomerID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            output = DB.ExecuteDT(CN, "spGetCustomerNotifications", params.ToArray)
                        End Using

                        cache.Insert(key, output, New CreatePolicy(1400, True), True, False)
                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key, CacheNameNotification), DataTable)
                Catch ex As Exception
                    Throw New Exception("Error getting Notifications", ex)
                End Try
            End If

            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items(key) = output
            End If

            Return output
        End Get
        Set(value As DataTable)
            Dim key As String = "Notifications" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheNameNotification)

            If value Is Nothing Then
                cache.Remove(key)
                Web.HttpContext.Current.Items(key) = Nothing
            Else
                cache.Insert(key, value, New CreatePolicy(1400, True), True, False)
                Web.HttpContext.Current.Items(key) = value
            End If
        End Set
    End Property
    Public Shared Property NotificationDetails(CustomerID As Integer) As DataSet
        Get
            Dim key As String = "NotificationDetails" & CustomerID


            Dim output As DataSet = Nothing

            If Web.HttpContext.Current IsNot Nothing Then
                output = CType(Web.HttpContext.Current.Items(key), DataSet)
            End If


            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheNameNotification)
            output = CType(cache.Retrieve(key, False), DataSet)

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@customerID", CustomerID))
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            output = DB.ExecuteDS(CN, "spGetCustomerNotificationsDetails", params.ToArray)
                        End Using
                        output.Tables(0).TableName = "sms"
                        output.Tables(1).TableName = "email"
                        output.RemotingFormat = SerializationFormat.Binary
                        cache.Insert(key, output, New CreatePolicy(1400, True), True, False)
                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key, CacheNameNotification), DataSet)
                Catch ex As Exception
                    Throw New Exception("Error getting NotificationDetails", ex)
                End Try
            End If

            If Web.HttpContext.Current IsNot Nothing Then
                Web.HttpContext.Current.Items(key) = output
            End If

            Return output
        End Get
        Set(value As DataSet)
            Dim key As String = "NotificationDetails" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheNameNotification)

            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(1400, True), True, False)
            End If
        End Set
    End Property
    Public Shared Function EmailNotifications(CustomerID As Integer, Type As eNotificationType) As String
        Dim DT As DataTable = Notifications(CustomerID)
        Return DT.Select("type=" & Type)(0).Item("emails").ToString
    End Function
    Public Shared Function SMSNotifications(CustomerID As Integer, Type As eNotificationType) As String
        Dim DT As DataTable = Notifications(CustomerID)
        Return DT.Select("type=" & Type)(0).Item("phones").ToString
    End Function
    Public Shared Function NotificationActivated(Type As eNotificationType, Method As eNotificationMethod) As Boolean
        Dim U As User = CurrentVisitor.User
        If U.Email = "" AndAlso Method = eNotificationMethod.Email Then
            Return False
        End If
        If U.Mobile = "" AndAlso Method = eNotificationMethod.SMS Then
            Return False
        End If

        Dim DT As DataTable = Notifications(CurrentVisitor.ActiveCustomer.ID)
        If Method = eNotificationMethod.Email Then
            Dim text As String = DT.Select("type=" & Type)(0).Item("emails").ToString
            Return ("," & text & ",").Contains("," & U.Email & ",")
        ElseIf Method = eNotificationMethod.SMS Then
            Dim text As String = DT.Select("type=" & Type)(0).Item("phones").ToString
            Return ("," & text & ",").Contains("," & U.PhoneCountryCode & U.Mobile & ",")
        Else
            Return False
        End If
    End Function

    Public Shared Function MonitorRules() As DataTable
        Dim key As String = "monitorRules"

        Dim output As DataTable = Nothing
        output = CType(Web.HttpContext.Current.Items(key), DataTable)
        If output IsNot Nothing Then
            Return output
        End If

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        output = CType(cache.Retrieve(key, False), DataTable)

        If output Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim CN As SqlConnection = SessionBasket.CN
                    Using CN
                        output = DB.ExecuteDT(CN, "spGetMonitorRules", Nothing)
                        cache.Insert(key, output, New CreatePolicy(1440, True), True, False)
                    End Using
                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                output = CType(PollForCachedObj(key), DataTable)
            Catch ex As Exception
                Throw New Exception("Error getting MonitorRules", ex)
            End Try
        End If

        Web.HttpContext.Current.Items(key) = output
        Return output
    End Function

    Public Shared Property MonitorAlerts(CustomerID As Integer) As DataSet
        Get
            Dim key As String = "monitorAlerts-" & CustomerID

            Dim output As DataSet = Nothing
            output = CType(Web.HttpContext.Current.Items(key), DataSet)
            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), DataSet)

            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim CN As SqlConnection = SessionBasket.CN
                        Using CN
                            Dim params As New List(Of SqlParameter)
                            params.Add(New SqlParameter("@customerID", CustomerID))
                            output = DB.ExecuteDS(CN, "spGetMonitorAlerts", params.ToArray)

                            output.Tables(0).TableName = "Rule"
                            output.Tables(1).TableName = "Transaction"
                            output.Relations.Add(New DataRelation("Transactions", output.Tables("Rule").Columns("ruleID"), output.Tables("Transaction").Columns("ruleID")))
                            output.RemotingFormat = SerializationFormat.Binary

                            cache.Insert(key, output, New CreatePolicy(40, True), True, False)
                        End Using
                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), DataSet)
                Catch ex As Exception
                    Throw New Exception("Error getting MonitorAlerts", ex)
                End Try
            End If

            Web.HttpContext.Current.Items(key) = output
            Return output
        End Get
        Set(value As DataSet)
            Dim key As String = "monitorAlerts-" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(40, True), True, False)
            End If
        End Set
    End Property

    Public Shared Property KYC(ID As Long) As KYC
        Get
            Return KYC(ID, False)
        End Get
        Set(value As KYC)
            KYC(ID, False) = value
        End Set
    End Property
    Public Shared Property KYC(ID As Long, CustomerDetails As Boolean) As KYC
        Get
            If ID = 0 OrElse (ID < 0 AndAlso ID > -99) Then
                Throw New gsException("ID is missing")
            End If

            Dim key As String = "kyc" & ID

            Dim output As KYC = Nothing

            output = CType(Web.HttpContext.Current.Items(key), KYC)
            If output IsNot Nothing Then
                Return output
            End If

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), KYC)
            If CustomerDetails AndAlso output IsNot Nothing AndAlso output.ID > 0 AndAlso output.BalanceSet = False Then
                output = Nothing 'pull new kyc with balance
            End If
            If output Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        If ID < 0 Then
                            output = New KYC()
                            output.themeURL = SessionBasket.CurrentTheme("").ID
                            output.activeCustomerID = Common.ConvertInteger(SessionBasket.CurrentVisitor.ActiveCustomer?.ID)
                            output.ID = ID
                            cache.Insert(key, output, New CreatePolicy(60, True), True, False)
                        Else
                            Dim params As New List(Of SqlParameter)
                            params.Add(New SqlParameter("@id", ID))
                            If CustomerDetails Then params.Add(New SqlParameter("@customerDetails", 1))

                            Dim CN As SqlConnection = SessionBasket.CN
                            Using CN
                                Dim DS = DB.ExecuteDS(CN, "spGetKYC", params.ToArray)
                                DS.Tables(2).TableName = "WhiteListRules"
                                DS.Tables(3).TableName = "CustomerLookup"

                                DS.Relations.Add(New DataRelation("Docs", DS.Tables(0).Columns("id"), DS.Tables(1).Columns("kycID")))

                                If DS.Tables(0).Rows.Count = 0 Then
                                    output = New KYC
                                    cache.Insert(key, output, New CreatePolicy(10, True), True, False)
                                Else
                                    output = New KYC(DS.Tables(0).Rows(0))
                                    If output.themeURL = "" Then
                                        output.themeURL = SessionBasket.CurrentTheme("").ID
                                        output.activeCustomerID = Common.ConvertInteger(SessionBasket.CurrentVisitor.ActiveCustomer?.ID)
                                    End If
                                    cache.Insert(key, output, New CreatePolicy(60, True), True, False)
                                End If
                            End Using
                        End If

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), KYC)
                Catch ex As Exception
                    Throw New Exception("Error getting KYC " & ID, ex)
                End Try
            End If

            Web.HttpContext.Current.Items(key) = output
            Return output

        End Get
        Set(value As KYC)
            Dim key As String = "kyc" & ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(60, True), True, False)
                Web.HttpContext.Current.Items(key) = value
            End If
        End Set
    End Property

    Public Shared Function KYCRejectReasons() As DataTable
        Dim key As String = "KYCRejectReasons"

        Dim DT As DataTable = CType(Web.HttpContext.Current.Items(key), DataTable)
        If DT IsNot Nothing Then
            Return DT
        End If

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

        DT = CType(cache.Retrieve(key, False), DataTable)

        If DT Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim CN As SqlConnection = SessionBasket.CN
                    Using CN
                        DT = DB.ExecuteDT(CN, "spGetKycRejectReason", Nothing)
                    End Using

                    cache.Insert(key, DT, New CreatePolicy(1440, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                DT = CType(PollForCachedObj(key), DataTable)
            Catch ex As Exception
                Throw New Exception("Error getting KYCRejectReasons", ex)
            End Try
        End If

        Web.HttpContext.Current.Items(key) = DT
        Return DT
    End Function

    Public Shared Function SecretQuestions(Number As Integer) As SortedDictionary(Of Integer, String)
        Dim output As New SortedDictionary(Of Integer, String)
        Select Case Number
            Case 1
                output(1) = "What was the first name of your best friend in high school?"
                output(2) = "What was the name of your first pet?"
                output(3) = "What was the first thing you learned to cook?"
                output(4) = "What was the first movie you saw in a theater?"
                output(5) = "What was your favorite place to visit as a child?"
                output(6) = "What is the last name of your favorite elementary school teacher?"
                output(7) = "What was the name of the company where you had your first job?"
                output(8) = "What is your dream job?"
                output(9) = "What was your favorite sport in high school?"
            Case 2
                output(1) = "What is your favorite children's book?"
                output(2) = "What was the model of your first car?"
                output(3) = "Where were you when you had your first kiss?"
                output(4) = "What was your childhood nickname?"
                output(5) = "Who is your childhood sports hero?"
                output(6) = "Who was your favorite film star or character in school?"
                output(7) = "What was your favorite singer or band in high school?"
                output(8) = "What city or town does your nearest sibling live in?"
                output(9) = "What city did your parents meet in?"
            Case 3
                output(1) = "What city was your first full-time job in?"
                output(2) = "What was the first name of your first boss?"
                output(3) = "What was your favorite food as a child?"
                output(4) = "What is the name of the street where you grew up?"
                output(5) = "What is the name of the first beach you visited?"
                output(6) = "What was the first album that you purchased?"
                output(7) = "What was the make and model of your first car?"
                output(8) = "What is your oldest child's nickname?"
                output(9) = "What is the name of your favorite sports team?"
        End Select
        Return output
    End Function

    Public Shared Property MerchantSettings(CustomerID As Long) As MerchantSettings
        Get
            Dim key As String = "merchantSettings" & CustomerID

            Dim output As MerchantSettings = Nothing

            output = CType(Web.HttpContext.Current.Items(key), MerchantSettings)
            If output IsNot Nothing Then
                Return output
            End If

            Dim DT As DataTable = Nothing

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            DT = CType(cache.Retrieve(key, False), DataTable)

            If DT Is Nothing Then
                Try
                    cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                    Try
                        Dim CN As SqlConnection = SessionBasket.CN

                        Using CN
                            Dim params As New List(Of SqlParameter)
                            params.Add(New SqlParameter("@customerID", CustomerID))
                            DT = DB.ExecuteDT(CN, "spGetMerchantSettings", params.ToArray)

                            cache.Insert(key, DT, New CreatePolicy(60, True), True, False)
                        End Using

                    Catch ex As Exception
                        Throw New Exception("Populate Cache Error", ex)
                    Finally
                        cache.Remove("lock-" & key)
                    End Try
                Catch ex As Soss.Client.ObjectExistsException
                    output = CType(PollForCachedObj(key), MerchantSettings)
                Catch ex As Exception
                    Throw New Exception("Error getting MerchantSettings", ex)
                End Try
            End If

            If DT.Rows.Count > 0 Then
                output = New MerchantSettings(DT.Rows(0))
            Else
                output = New MerchantSettings()
            End If
            output.CustomerID = CustomerID

            Web.HttpContext.Current.Items(key) = output
            Return output
        End Get
        Set(value As MerchantSettings)
            Dim key As String = "merchantSettings" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

            If value Is Nothing Then
                cache.Remove(key)
                Web.HttpContext.Current.Items(key) = Nothing
            Else
                Throw New Exception("not supported")
            End If
        End Set
    End Property

    Public Shared Property TransactionCancelPending(TransactionID As Integer) As Boolean
        Get
            Dim key As String = "transactionCancel" & TransactionID

            Dim output As Integer

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            output = CType(cache.Retrieve(key, False), Integer)

            Return (output > 0)
        End Get
        Set(value As Boolean)
            Dim key As String = "transactionCancel" & TransactionID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            cache.Insert(key, value, New CreatePolicy(30, True), True, False)
        End Set
    End Property

    Const strNTW = "NewTransactionWaiting"
    Public Shared Property IsNewTransactionWaiting As Boolean
        Get
            Dim cache = CacheFactory.GetCache(CacheName)
            If cache.Contains(strNTW) Then
                Dim retVal = CBool(cache.Retrieve(strNTW, False))
                Return retVal
            End If
            Return False
        End Get
        Set(value As Boolean)
            Dim cache = CacheFactory.GetCache(CacheName)
            If value Then
                cache.Insert(strNTW, value, New CreatePolicy(1440), True, False)
            Else
                cache.Remove(strNTW)
            End If
        End Set
    End Property

    Public Shared Function TwoFA(code As String) As List(Of DataItem)
        Dim V = CurrentVisitor()
        Dim User = V.User
        Dim errors As New List(Of DataItem)

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim usedCode As String = CType(cache.Retrieve("twoFAcode-" & User.ID, False), Integer)

        If String.Compare(usedCode, code, True) = 0 Then
            Throw New gsException("Submitted Code was already used")
            'errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "tokenWait")})
            'Return errors
        End If

        Dim authenticator As New Google.Authenticator.TwoFactorAuthenticator
        Dim IsValid As Boolean = authenticator.ValidateTwoFactorPIN(User.TwoFactorKey, code, New TimeSpan(0, 0, 60))
        If Not IsValid Then
            errors.Add(New DataItem With {.ID = "critical", .Value = LabelMgr.GetText(LabelMgr.eType.Err, "tokenFailed")})

            V.LoginAttempts += 1
        Else
            cache.Insert("twoFAcode-" & User.ID, code.ToLower, New CreatePolicy(3, True), True, False)

            V.LoginAttempts = 0
        End If

        If V.LoginAttempts > 1 Then
            If CurrentVisitor.isActiveCustomerReady Then
                CurrentTheme("").SendSMS(SMSNotifications(CurrentVisitor.ActiveCustomer.ID, eNotificationType.MasterUserCriticalAlert), "Invalid 2fa was used in your " & CurrentTheme("").Name & " account")
                CurrentTheme("").SendEmail(EmailNotifications(CurrentVisitor.ActiveCustomer.ID, eNotificationType.MasterUserCriticalAlert), "Invalid 2fa was used in your " & CurrentTheme("").Name & " account", "Invalid two-factor authentication token was used in your " & CurrentTheme("").Name & " account.  If this was not you, you must change your password immediately or contact us for further assistance", "")
            End If
        End If

        If V.LoginAttempts >= 3 Then
            Dim params As New List(Of SqlParameter)
            params.Add(New SqlParameter("@operatorUserID", V.User.ID))
            params.Add(New SqlParameter("@customerID", 0))
            params.Add(New SqlParameter("@id", V.User.ID))
            params.Add(New SqlParameter("@blockLevel", 2))
            params.Add(New SqlParameter("@blockReason", "exceeded allowed 2fa tries"))
            DB.ExecuteDT(CN, "spSaveUser", params.ToArray)

            V.BlockLevel = 2

            If CurrentVisitor.isActiveCustomerReady Then
                CurrentTheme("").SendSMS(SMSNotifications(CurrentVisitor.ActiveCustomer.ID, eNotificationType.MasterUserCriticalAlert), "Invalid 2fa was used in your " & CurrentTheme("").Name & " account. Your access was frozen.  Contact us for further assistance")
                CurrentTheme("").SendEmail(EmailNotifications(CurrentVisitor.ActiveCustomer.ID, eNotificationType.MasterUserCriticalAlert), "Invalid 2fa was used in your " & CurrentTheme("").Name & " account", "Invalid two-factor authentication token was used in your " & CurrentTheme("").Name & " account.  Your access was frozen.  Contact us for further assistance", "")
            End If

            V.User = Nothing

            V.IsDirty = True
            SessionBasket.Visitor = V
            Throw New Exception("exceeded allowed 2fa tries")
        Else
            V.IsDirty = True
            SessionBasket.Visitor = V
        End If

        Return errors
    End Function

    Public Shared Function GasReplenishSpendingUnitPrice(coinCode As String, Network As String) As Decimal
        Dim key As String = "GasReplenishSpending"

        Dim unitPrice As Decimal
        If Web.HttpContext.Current IsNot Nothing Then
            unitPrice = CType(Web.HttpContext.Current.Items(key), Decimal)
            If unitPrice > 0 Then
                Return unitPrice
            End If
        End If

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        unitPrice = CType(cache.Retrieve(key, False), Decimal)

        If unitPrice = 0 Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim CN As SqlConnection = SessionBasket.CN
                    Using CN
                        Dim params As New List(Of SqlParameter)
                        params.Add(New SqlParameter("@coinCode", coinCode))
                        params.Add(New SqlParameter("@network", Network))
                        Dim DT = DB.ExecuteDT(CN, "spGetGasReplenishSpending", params.ToArray)
                        If DT.Rows.Count > 0 Then
                            unitPrice = Math.Ceiling(Val(DT.Rows(0)("amountFiat")))
                            cache.Insert(key, unitPrice, New CreatePolicy(5, True), True, False)
                        End If
                    End Using

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                unitPrice = CType(PollForCachedObj(key), Decimal)
            Catch ex As Exception
                Throw New Exception("Error getting GasReplenishSpending", ex)
            End Try
        End If

        If Web.HttpContext.Current IsNot Nothing Then
            Web.HttpContext.Current.Items(key) = unitPrice
        End If
        Return unitPrice
    End Function

    Public Shared Function CurrentTheme(URL As String) As Theme
        Dim key As String = "themes"

        Dim theme As Theme = Nothing

        If Web.HttpContext.Current IsNot Nothing Then
            theme = CType(Web.HttpContext.Current.Items(key), Theme)
            If theme IsNot Nothing Then
                Return theme
            End If
        End If

        Try
            If URL = "" Then
                URL = RequestURL.Host.ToLower
            Else
                URL = URL.ToLower
                '            Return Nothing
            End If
        Catch ex As Exception
            Throw New Exception("Theme URL cannot be resolved", ex)
        End Try
        If URL = "" Then
            Throw New Exception("Theme URL cannot be blank")
        End If

        Dim List = GetAllThemes()

        theme = List.FirstOrDefault(Function(x) String.Compare(x.URL, URL, True) = 0 OrElse String.Compare(x.URL, "www." & URL, True) = 0)
        If theme Is Nothing Then
            'Dim strText As String = ""
            'Dim nvcSV As System.Collections.Specialized.NameValueCollection = Web.HttpContext.Current.Request.ServerVariables
            'Dim arrKeys() As String = nvcSV.AllKeys
            'Dim iCnt As Integer = 0
            'For iCnt = 0 To arrKeys.Length - 1
            '    strText &= UCase(arrKeys(iCnt)) & " - " & nvcSV.Get(iCnt).ToString & vbCrLf
            'Next
            'IO.File.AppendAllText("c:\log\badTheme.txt", $"{Now} - requestURL:{RequestURL.ToString} / host:{URL} / referrer:{Web.HttpContext.Current.Request.UrlReferrer} / origin:{Web.HttpContext.Current.Request.ServerVariables("HTTP_ORIGIN")}{vbCrLf}{  (New System.Diagnostics.StackTrace).ToString()}{vbCrLf}{vbCrLf}")

            Try
                If IsLocalAccess() Then
                    theme = List.FirstOrDefault(Function(x) x.ID = 11)
                Else
                    Throw New Exception("Local Theme cannot be resolved")
                End If
            Catch ex As Exception
                Throw New Exception($"Theme {URL} cannot be resolved")
            End Try
            '0 = Blockchain
            '1 = GS
            '2 = Waave
            '3 = Chimpion
            '4 = Wattum
        End If

        If Web.HttpContext.Current IsNot Nothing Then
            Web.HttpContext.Current.Items(key) = theme
        End If
        Return theme
    End Function

    Public Shared Function GetAllThemes() As List(Of Theme)
        Dim key As String = "themes"

        Dim List As List(Of Theme) = Nothing

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        List = CType(cache.Retrieve(key, False), List(Of Theme))

        If List IsNot Nothing Then Return List

        Try
            cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

            Try
                Dim CN As SqlConnection = SessionBasket.CN
                Using CN
                    Dim DT = DB.ExecuteDT(CN, "spGetThemes", Nothing)
                    List = DT.Select.Select(Function(x) New Theme(x)).ToList
                    cache.Insert(key, List, New CreatePolicy(60, True), True, False)
                End Using

            Catch ex As Exception
                Throw New Exception("Populate Cache Error", ex)
            Finally
                cache.Remove("lock-" & key)
            End Try
        Catch ex As Soss.Client.ObjectExistsException
            List = CType(PollForCachedObj(key), List(Of Theme))
        Catch ex As Exception
            Throw New Exception("Error getting Themes", ex)
        End Try

        Return List
    End Function

    Public Shared Function mpcRecoveryAdmins() As DataTable
        Dim key As String = "mpcRecoveryAdmins"

        Dim List As DataTable = Nothing

        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        List = CType(cache.Retrieve(key, False), DataTable)

        If List IsNot Nothing Then Return List

        Try
            cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

            Try
                Dim CN As SqlConnection = SessionBasket.CN
                Using CN
                    List = DB.ExecuteDT(CN, "spGetCustomerAppMpcAdmins", Nothing)
                    cache.Insert(key, List, New CreatePolicy(60, True), True, False)
                End Using

            Catch ex As Exception
                Throw New Exception("Populate Cache Error", ex)
            Finally
                cache.Remove("lock-" & key)
            End Try
        Catch ex As Soss.Client.ObjectExistsException
            List = CType(PollForCachedObj(key), DataTable)
        Catch ex As Exception
            Throw New Exception("Error getting mpcRecoveryAdmins", ex)
        End Try

        Return List
    End Function

    Public Shared Property CustomViews() As DataTable
        Get
            Dim key As String = "customViews-" & SessionBasket.CurrentVisitor.User.ID

            Dim List As DataTable = Nothing

            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            List = CType(cache.Retrieve(key, False), DataTable)

            If List IsNot Nothing Then Return List

            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim CN As SqlConnection = SessionBasket.CN
                    Using CN
                        List = DB.ExecuteDT(CN, "spGetCustomView", New SqlParameter() {New SqlParameter("@userID", SessionBasket.CurrentVisitor.User.ID)})
                        cache.Insert(key, List, New CreatePolicy(360, True), True, False)
                    End Using

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                List = CType(PollForCachedObj(key), DataTable)
            Catch ex As Exception
                Throw New Exception("Error getting CustomViews", ex)
            End Try

            Return List

        End Get
        Set(value As DataTable)
            Dim key As String = "customViews-" & SessionBasket.CurrentVisitor.User.ID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(360, True), True, False)
            End If
        End Set
    End Property

    Public Shared Function IsLocalAccess() As Boolean
        Dim x As String = CType(Web.HttpContext.Current.Items("IsLocalAccess"), String)
        If String.IsNullOrEmpty(x) Then
            If HttpContext.Current.Request.IsLocal OrElse Web.HttpContext.Current.Request.ServerVariables("REMOTE_ADDR") = "::1" OrElse Web.HttpContext.Current.Request.Url.Host = "www.globaltest.com" Then
                x = "1"
            Else
                x = "0"
            End If
            Web.HttpContext.Current.Items("IsLocalAccess") = x
        End If

        Return Common.ConvertBoolean(x)
    End Function

    Public Shared Function RandomNumber(Min As Integer, Max As Integer) As Integer
        Dim key As String = "randomSeed"
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim rnd As Random

        rnd = CType(cache.Retrieve(key, False), Random)

        If rnd Is Nothing Then
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(1), False, False)

                Try
                    rnd = New Random
                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                rnd = CType(PollForCachedObj(key), Random)
            Catch ex As Exception
                Throw New Exception("Error getting RandomNumber", ex)
            End Try
        End If

        Return rnd.Next(Min, Max)
    End Function

    Public Shared Function RequestURL() As Uri
        Dim url As String = Web.HttpContext.Current.Request.ServerVariables("HTTP_ORIGIN")
        If Not String.IsNullOrEmpty(url) Then
            Return New Uri(url)
        Else
            Return Web.HttpContext.Current.Request.Url
        End If
    End Function

    Private Shared HandlerManagementD As IReadOnlyDictionary(Of String, Boolean)
    Private Shared HMLastRead As DateTime
    Private Shared HMSync As New SemaphoreSlim(1, 1)

    Public Shared Async Function HandlerManagement() As Task(Of IReadOnlyDictionary(Of String, Boolean))
        Using Await HMSync.UseWaitAsync().ConfigureAwait(False)
            If HandlerManagementD IsNot Nothing AndAlso HMLastRead.AddMinutes(2) > Now Then Return HandlerManagementD
            Try
                Dim handlerManagementDT = Await DB.ExecuteDTAsync(CN, "spGetHandlerManagement", New SqlParameter() {}).ConfigureAwait(False)
                HandlerManagementD = handlerManagementDT.Select().ToDictionary(Function(x) x("handler").ToString, Function(x) Common.ConvertBoolean(x("isPaused")))
                HMLastRead = Now
            Catch
                ' in case of error - return previous handler management value
            End Try
        End Using
        Return HandlerManagementD
    End Function

    Public Shared Async Function WriteHandlerManagement(handler As String, isPaused As Boolean) As Task
        Using Await HMSync.UseWaitAsync().ConfigureAwait(False)
            Await DB.ExecuteNonQueryAsync(CN, "spSaveHandlerManagement", New SqlParameter() {New SqlParameter("@handler", handler), New SqlParameter("@isPaused", If(isPaused, 1, 0))}).ConfigureAwait(False)
            HMLastRead = Date.MinValue
        End Using
    End Function

    Public Shared Function GetConfigAsync() As Task(Of Dictionary(Of String, Object))
        Return _cache.GetOrAddWithPollingAsync("configData", Async Function()
                                                                 Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                     Dim dt = Await DB.ExecuteDTAsync(cn2, "spGetConfig", Nothing).ConfigureAwait(False)
                                                                     Return dt.Columns.Cast(Of DataColumn).ToDictionary(Function(x) x.ColumnName, Function(x) dt.Rows(0)(x))
                                                                 End Using
                                                             End Function, 1)
    End Function

    'Public Shared Async Function GetDefaultDeFiSlippage() As Task(Of Decimal)
    '    Dim config = Await GetConfigAsync().ConfigureAwait(False)
    '    Dim v As Object
    '    config.TryGetValue("defiSlippage", v)
    '    Return If(Convert.IsDBNull(v), 0.4D, CDec(v))

    'End Function
    'Public Shared Async Function GetDefaultDeFiRetries() As Task(Of Integer)
    '    Dim config = Await GetConfigAsync().ConfigureAwait(False)
    '    Dim v As Object
    '    config.TryGetValue("defiRetries", v)
    '    Return If(Convert.IsDBNull(v), 1, CInt(v))
    'End Function

    Public Shared Async Function GetDefaultDeFiSettings() As Task(Of (AllowedSlippage As Decimal, AllowedRetries As Integer))
        Dim config = Await GetConfigAsync().ConfigureAwait(False)
        Dim v1, v2 As Object
        config.TryGetValue("defiSlippage", v1)
        config.TryGetValue("defiRetries", v2)
        Return (If(Convert.IsDBNull(v1), 0.4D, CDec(v1)), If(Convert.IsDBNull(v2), 1, CInt(v2)))
    End Function

    Public Shared Function GetKDAChains() As Task(Of List(Of String))
        Return _cache.GetOrAddWithPollingAsync("KDAChains", Async Function()
                                                                Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                    Dim dt = Await DB.ExecuteDTAsyncV2(cn2, "spGetKDAChains").ConfigureAwait(False)
                                                                    Dim list = dt.Select().Select(Function(x) x(0).ToString()).ToList()
                                                                    If list.Count = 0 Then list.Add("0")
                                                                    Return list
                                                                End Using
                                                            End Function, 1440)
    End Function

    Public Shared Function GetNftAvailView() As DataTable
        Return _cache.GetOrAddWithPolling("nftAvailView", Function()
                                                              Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                  Dim dt = DB.ExecuteDT(cn2, "spGetNftAvailView", Nothing)
                                                                  dt.RemotingFormat = SerializationFormat.Binary

                                                                  Return dt
                                                              End Using
                                                          End Function, 1)
    End Function

    Public Shared Property GetInvestOffers(Optional typeID As eOfferType = eOfferType.None, Optional providerID As eOfferProviderType = eOfferProviderType.None, Optional riskID As eOfferRisk = 0, Optional coinCodes As List(Of String) = Nothing, Optional networks As List(Of String) = Nothing, Optional tvlID As Integer = 0) As List(Of InvestOfferView)
        Get
            Dim dt = _cache.GetOrAddWithPolling("investOffers", Function()
                                                                    Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                        Dim dt2 = DB.ExecuteDT(cn2, "spGetInvestOffer", Nothing)
                                                                        dt2.RemotingFormat = SerializationFormat.Binary

                                                                        Return dt2
                                                                    End Using
                                                                End Function, 10)

            Dim where As String = "tvl > 250000 and apy >= 1"
            If providerID > 0 Then
                where &= $" and providerID={CInt(providerID)}"
            End If
            If coinCodes IsNot Nothing AndAlso coinCodes.Count > 0 Then
                where &= $" and ( coinCode1 in ('{Join(coinCodes.ToArray, "','")}') or coinCode2 in ('{Join(coinCodes.ToArray, "','")}') )"
            End If
            If networks IsNot Nothing AndAlso networks.Count > 0 Then
                where &= $" and network in ('{Join(networks.ToArray, "','")}')"
            End If
            If tvlID > 0 Then
                Select Case tvlID
                    Case 1 : where &= $" and tvl < 1000000"
                    Case 2 : where &= $" and tvl >= 1000000 and tvl < 5000000"
                    Case 3 : where &= $" and tvl >= 5000000 and tvl < 10000000"
                    Case 4 : where &= $" and tvl >= 10000000"
                End Select
            End If
            If typeID > 0 Then
                Select Case typeID
                    Case eOfferType.Staking : where &= $" and providerID in (1)"
                    Case eOfferType.Lending : where &= $" and providerID in (2,3)"
                End Select
            End If

            Dim output = dt.Select(where, "tvl desc").Select(Function(x) New InvestOfferView(x)).ToList

            Dim coins = AllCoins.GetAwaiter.GetResult

            output.ForEach(Sub(x)
                               Dim c1 = coins.FindCoin(x.coin1.ToUpper)
                               Dim c2 = coins.FindCoin(x.coin2.ToUpper)

                               If c1 IsNot Nothing AndAlso c1.isStableCoin AndAlso (c2 Is Nothing OrElse c2.isStableCoin) Then
                                   x.risk = eOfferRisk.Stable
                               Else
                                   x.risk = eOfferRisk.Any
                               End If

                               Select Case x.provider
                                   Case eOfferProviderType.Uniswap
                                       x.type = eOfferType.Staking
                                   Case eOfferProviderType.Aave, eOfferProviderType.Morpho
                                       x.type = eOfferType.Lending
                               End Select
                           End Sub)

            If riskID = eOfferRisk.None OrElse riskID = eOfferRisk.Any Then
                Return output
            Else
                Return output.Where(Function(x) x.risk = eOfferRisk.Stable).ToList
            End If

        End Get
        Set(value As List(Of InvestOfferView))
            Dim key As String = "investOffers"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(360, True), True, False)
            End If
        End Set
    End Property


    Public Shared Property GetInvest(CustomerID As Integer) As DataSet
        Get
            Dim DS = _cache.GetOrAddWithPolling($"invest-{CustomerID}", Function()
                                                                            Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                                Dim ds2 = DB.ExecuteDS(cn2, "spGetInvest", New SqlParameter() {New SqlParameter("@customerID", CustomerID)})

                                                                                ds2.RemotingFormat = SerializationFormat.Binary
                                                                                ds2.Tables(0).TableName = "invest"
                                                                                ds2.Tables(1).TableName = "position"
                                                                                ds2.Relations.Add(New DataRelation("positions", ds2.Tables("invest").Columns("id"), ds2.Tables("position").Columns("investID")))
                                                                                Return ds2
                                                                            End Using
                                                                        End Function, 10)

            Return DS
        End Get
        Set(value As DataSet)
            Dim key As String = "invest-" & CustomerID
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(360, True), True, False)
            End If
        End Set
    End Property

    Public Shared Property GetInvestTimeline(CustomerID As Integer, Type As Integer) As DataTable
        Get
            Dim dt = _cache.GetOrAddWithPolling($"investTimeline-{Type}-{CustomerID}", Function()
                                                                                           Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                                               Dim dt2 = DB.ExecuteDT(cn2, "spGetInvestTimeline", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@type", Type)})

                                                                                               Return dt2
                                                                                           End Using
                                                                                       End Function, 10)

            Return dt
        End Get
        Set(value As DataTable)
            Dim key As String = $"investTimeline-{Type}-{CustomerID}"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(360, True), True, False)
            End If
        End Set
    End Property

    Public Shared Property PoolPackages(CustomerID As Integer, ClientID As Integer) As DataSet
        Get
            Return _cache.GetOrAddWithPolling($"poolPackages-{CustomerID}-{ClientID}", Function()
                                                                                           Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                                               Dim ds = DB.ExecuteDS(cn2, "spGetPoolPackages", New SqlParameter() {New SqlParameter("@customerID", CustomerID), New SqlParameter("@filterClientID", ClientID)})
                                                                                               ds.RemotingFormat = SerializationFormat.Binary

                                                                                               ds.Tables(0).TableName = "nft"
                                                                                               ds.Tables(1).TableName = "balance"
                                                                                               ds.Tables(2).TableName = "monthEarn"
                                                                                               ds.Tables(3).TableName = "lifeEarn"
                                                                                               ds.Tables(4).TableName = "wallet"
                                                                                               ds.Tables("balance").PrimaryKey = New DataColumn() {ds.Tables("balance").Columns("nftid"), ds.Tables("balance").Columns("coinCode")}
                                                                                               ds.Relations.Add(New DataRelation("balance", ds.Tables("nft").Columns("id"), ds.Tables("balance").Columns("nftID")))
                                                                                               ds.Relations.Add(New DataRelation("monthEarn", ds.Tables("nft").Columns("id"), ds.Tables("monthEarn").Columns("nftID")))
                                                                                               ds.Relations.Add(New DataRelation("lifeEarn", ds.Tables("nft").Columns("id"), ds.Tables("lifeEarn").Columns("nftID")))
                                                                                               ds.Relations.Add(New DataRelation("wallet", ds.Tables("nft").Columns("id"), ds.Tables("wallet").Columns("nftID")))
                                                                                               Return ds
                                                                                           End Using
                                                                                       End Function, 10)

        End Get
        Set(value As DataSet)
            Dim key As String = $"poolPackages-{CustomerID}-{ClientID}"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(360, True), True, False)
            End If
        End Set
    End Property

    Public Shared Function GetPoolPayouts(nftID As Integer, fromDt As DateTime, toDt As DateTime, customerID As Integer) As DataSet
        Dim key = $"poolPayout-{nftID}-{fromDt.ToShortDateString}-{toDt.ToShortDateString}-{customerID}"
        Return _cache.GetOrAddWithPolling(key, Function()
                                                   Using cn2 = New SqlConnection(CN.ConnectionString)
                                                       Dim params As New List(Of SqlParameter)
                                                       If nftID > 0 Then
                                                           params.Add(New SqlParameter("@nftID", nftID))
                                                           params.Add(New SqlParameter("@includeDeposit", 1))
                                                           params.Add(New SqlParameter("@includeChart", 1))
                                                       End If
                                                       If fromDt > DateTime.MinValue Then
                                                           params.Add(New SqlParameter("@fromDt", fromDt))
                                                       End If
                                                       If toDt > DateTime.MinValue Then
                                                           params.Add(New SqlParameter("@toDt", toDt))
                                                       End If
                                                       If customerID > 0 Then
                                                           params.Add(New SqlParameter("@customerID", customerID))
                                                       End If

                                                       Dim ds = DB.ExecuteDS(cn2, "spGetPoolDepoits", params.ToArray)
                                                       ds.Tables(0).TableName = "payout"
                                                       ds.Tables(1).TableName = "chart"
                                                       If nftID = 0 Then
                                                           ds.Tables(2).TableName = "dashRevenue"
                                                           ds.Tables(3).TableName = "dashCoin"
                                                           ds.Tables(4).TableName = "dashAlgo"
                                                           ds.Tables(5).TableName = "dashFacility"
                                                           ds.Tables(6).TableName = "dashMiner"
                                                           ds.Tables(7).TableName = "dashHashrate"
                                                       End If
                                                       ds.RemotingFormat = SerializationFormat.Binary

                                                       Return ds
                                                   End Using
                                               End Function, 10)
    End Function

    Public Shared Function GetPoolEarnings(nftID As Integer, fromDt As DateTime, toDt As DateTime) As DataTable
        Dim key = $"poolEarning-{nftID}-{fromDt.ToShortDateString}-{toDt.ToShortDateString}"
        Return _cache.GetOrAddWithPolling(key, Function()
                                                   Using cn2 = New SqlConnection(CN.ConnectionString)
                                                       Dim dt = DB.ExecuteDT(cn2, "spGetPoolEarnings", New SqlParameter() {New SqlParameter("@nftID", nftID), New SqlParameter("@fromDt", fromDt), New SqlParameter("@toDt", toDt)})
                                                       dt.RemotingFormat = SerializationFormat.Binary

                                                       Return dt
                                                   End Using
                                               End Function, 5)
    End Function

    Public Shared Function GetBlockchainStats(coinCode As String, fromDt As DateTime, toDt As DateTime) As DataTable
        Return _cache.GetOrAddWithPolling($"blockchainStats-{coinCode}-{fromDt.ToShortDateString}-{toDt.ToShortDateString}", Function()
                                                                                                                                 Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                                                                                     Dim params As New List(Of SqlParameter)
                                                                                                                                     If coinCode <> "" Then
                                                                                                                                         params.Add(New SqlParameter("@coinCode", coinCode))
                                                                                                                                     End If
                                                                                                                                     If fromDt > DateTime.MinValue Then
                                                                                                                                         params.Add(New SqlParameter("@fromDt", fromDt))
                                                                                                                                     End If
                                                                                                                                     If toDt > DateTime.MinValue Then
                                                                                                                                         params.Add(New SqlParameter("@toDt", toDt))
                                                                                                                                     End If
                                                                                                                                     Dim dt = DB.ExecuteDT(cn2, "spGetblockchainStats", params.ToArray)
                                                                                                                                     dt.RemotingFormat = SerializationFormat.Binary

                                                                                                                                     Return dt
                                                                                                                                 End Using
                                                                                                                             End Function, 5)
    End Function

    Public Shared Function NftInvoiceFilters(managerID As Integer, refresh As Boolean) As DataTable
        If refresh Then
            _cache.Remove($"nftInvoiceFilters-{managerID}")
        End If

        Return _cache.GetOrAddWithPolling($"nftInvoiceFilters-{managerID}", Function()
                                                                                Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                                    Dim dt = DB.ExecuteDT(cn2, "spGetCustomerNftInvoiceFilters", New SqlParameter() {New SqlParameter("@managerID", managerID)})
                                                                                    dt.RemotingFormat = SerializationFormat.Binary

                                                                                    Return dt
                                                                                End Using
                                                                            End Function, 5)
    End Function

    Public Shared Function NftInvoiceRules(customerID As Integer) As DataTable
        Return _cache.GetOrAddWithPolling($"nftInvoiceRules-{customerID}", Function()
                                                                               Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                                   Dim dt = DB.ExecuteDT(cn2, "spGetCustomerNftInvoiceRule", New SqlParameter() {New SqlParameter("@customerID", customerID)})
                                                                                   dt.RemotingFormat = SerializationFormat.Binary

                                                                                   Return dt
                                                                               End Using
                                                                           End Function, 5)
    End Function

    Public Shared Property GetNftInvoiceRules(CustomerID As Integer) As DataTable
        Get
            Return _cache.GetOrAddWithPolling($"nftInvoiceRules-{CustomerID}", Function()
                                                                                   Using cn2 = New SqlConnection(CN.ConnectionString)
                                                                                       Dim dt = DB.ExecuteDT(cn2, "spGetCustomerNftInvoiceRule", New SqlParameter() {New SqlParameter("@customerID", CustomerID)})
                                                                                       dt.RemotingFormat = SerializationFormat.Binary

                                                                                       Return dt
                                                                                   End Using
                                                                               End Function, 5)
        End Get
        Set(value As DataTable)
            Dim key As String = $"nftInvoiceRules-{CustomerID}"
            Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
            If value Is Nothing Then
                cache.Remove(key)
            Else
                cache.Insert(key, value, New CreatePolicy(360, True), True, False)
            End If
        End Set
    End Property
End Class
