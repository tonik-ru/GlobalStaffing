Imports System.Data.SqlClient
Imports Soss.Client
Imports VaultClient

Public Class WalletPoolMgr
    Private Shared sharedLock As New Object
    Public Const CacheName As String = "globalStaffing_pool"
    'Public Const CacheNameBB As String = "globalStaffingBBwallet"

    Public Shared minWallets As Integer
    Public Const minAge As Integer = 5400 ' 90 min

    Shared Sub New()
        Try
            minWallets = Int32.Parse(ConfigurationManager.AppSettings.Item("minWalletsPrepared"))
        Catch
            minWallets = 120
        End Try
    End Sub

    Shared Async Function Load() As Threading.Tasks.Task
        Dim allCoins = Await SessionBasket.AllCoins().ConfigureAwait(False)
        Dim networks = allCoins.Select(Function(x) x.Network).Distinct() _
        .Where(Function(x) IsSupportedNetwork(x)) _
                                                .ToList()

        Dim t = Threading.Tasks.Task.Run(Async Function()
                                             For Each n In networks
                                                 Await SafePrepareWalletsAsync(n).ConfigureAwait(False)
                                             Next
                                         End Function)
    End Function

    Public Shared ReadOnly Property CN As SqlConnection
        Get
            Return New SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings("db").ConnectionString)
        End Get
    End Property

    Public Shared Function IsSupportedNetwork(network As String)
        Return String.Compare(network, CryptoCoin.NetworkBtc, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkEth, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkLtc, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkTron, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkZil, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkEtc, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkDoge, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkKda, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkKas, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkBel, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkLky, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkJkc, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkPep, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkArbitrum, True) = 0 OrElse
                String.Compare(network, CryptoCoin.NetworkShiba, True) = 0
    End Function

    Public Shared Function IsWyreSupportedNetwok(network As String)
        Return String.Compare(network, CryptoCoin.NetworkBtc, True) = 0 OrElse
            String.Compare(network, CryptoCoin.NetworkEth, True) = 0
    End Function

    Private Shared Async Function SafePrepareWalletsAsync(network As String) As Threading.Tasks.Task
        Try
            Await PrepareWalletsAsyncImp(network).ConfigureAwait(False)
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\GlobalStaffingWalletPrep.txt", Now & " - SafePrepareWalletsAsync" & vbCrLf & ex.ToString)
        End Try
    End Function

    Public Shared Function PrepareWalletsAsync(network As String) As Threading.Tasks.Task(Of Boolean)
        Return PrepareWalletsAsyncImp(network)
    End Function

    Private Shared Async Function PrepareWalletsAsyncImp(network As String, Optional StackLevel As Integer = 1) As Threading.Tasks.Task(Of Boolean)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim retryPull As Boolean = False

        If Not IsSupportedNetwork(network) Then
            Throw New Exception($"Network {network} is not supported")
        End If

        network = network.ToLower()

        Try
            cache.Insert("lockWallets-" & network, sharedLock, New CreatePolicy(2), False, False)

            Dim vault As New DataManager(Nothing) With {
                    .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                    .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                    .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            Dim querySpec As FilterCollection = New FilterCollection()
            querySpec(0) = New IndexValue(network)
            querySpec.MatchOptions = MatchOptions.MatchAll

            Dim result As ICollection = cache.Query(querySpec)
            Dim cacheCount As Integer = result.Count
            If (cacheCount = 0 AndAlso minWallets = 0) OrElse (cacheCount < minWallets / 2) Then
                Dim dt = Await DB.ExecuteDTAsync(CN, "spGetWalletLog", New SqlParameter() {New SqlParameter("@coin", network)}).ConfigureAwait(False)
                For Each R As DataRow In dt.Rows
                    Dim basket As New WalletBasket With {.CreateDate = R("createDate"), .Wallet = New NewWallet}
                    basket.Wallet.address = R("address")
                    basket.Wallet.privateKey = Common.Decrypt(R("wKey1"))
                    basket.Network = network
                    basket.EncodedKey = R("wID1").ToString
                    If R("wKey2").ToString <> "" Then
                        basket.Wallet.signerKey = Common.Decrypt(R("wKey2"))
                        basket.EncodedSignKey = R("wID2").ToString
                    End If
                    cacheCount += 1

                    Dim key As String = "prepWallet-" & basket.Wallet.address
                    cache.Insert(key, basket, New CreatePolicy(1440, False), True, False)

                    Dim metadata As New ObjectMetadata()
                    metadata.IndexCollection(0) = New IndexValue(network)
                    cache.SetMetadata(key, metadata, True)
                Next
            End If

            If cacheCount <= minWallets Then
                For i As Integer = minWallets - cacheCount + 2 To 0 Step -1
                    Dim basket As New WalletBasket With {.CreateDate = Now}
                    basket.Wallet = Await GlobalStaffingCrypto.Crypto.CreateWallet(New CryptoCoin With {.Network = network, .CoinCode = network}).ConfigureAwait(False)
                    Dim key1 As IStorageKey = vault.AddString(basket.Wallet.privateKey)
                    basket.EncodedKey = key1.EncodedKey

                    Dim pList As New List(Of SqlParameter)
                    pList.Add(New SqlParameter("@address", basket.Wallet.address))
                    pList.Add(New SqlParameter("@coin", network))
                    pList.Add(New SqlParameter("@wKey1", Common.Encrypt(basket.Wallet.privateKey)))
                    pList.Add(New SqlParameter("@wID1", basket.EncodedKey))
                    If basket.Wallet.signerKey <> "" Then
                        Dim key2 As IStorageKey = vault.AddString(basket.Wallet.signerKey)
                        basket.EncodedSignKey = key2.EncodedKey
                        pList.Add(New SqlParameter("@wKey2", Common.Encrypt(basket.Wallet.signerKey)))
                        pList.Add(New SqlParameter("@wID2", basket.EncodedSignKey))
                    End If

                    Dim dt = Await DB.ExecuteDTAsync(CN, "spSaveWalletLog", pList.ToArray).ConfigureAwait(False)

                    Dim key As String = "prepWallet-" & basket.Wallet.address
                    cache.Insert(key, basket, New CreatePolicy(1440, False), True, False)

                    Dim metadata As New ObjectMetadata()
                    metadata.IndexCollection(0) = New IndexValue(network)
                    cache.SetMetadata(key, metadata, True)
                Next
            End If
        Catch ex As Soss.Client.ObjectExistsException
            retryPull = True
        Catch ex As Exception
            IO.File.AppendAllText("c:\log\GlobalStaffingWalletPrep.txt", Now & " - " & ex.ToString & vbCrLf)
            Throw New Exception("Error processing PrepareWalletsAsync", ex)
        Finally
            If Not retryPull Then
                cache.Remove("lockWallets-" & network)
            End If
        End Try

        If retryPull Then
            If StackLevel > 30 Then
                IO.File.AppendAllText("c:\log\GlobalStaffingWalletPrep.txt", Now & " - PrepareWalletsAsync unsuccessful after 30 tries" & vbCrLf)
                Throw New Exception("PrepareWalletsAsync unsuccessful after 30 tries")
            End If

            Await Threading.Tasks.Task.Delay(10000).ConfigureAwait(False)
            Return Await PrepareWalletsAsyncImp(network, StackLevel + 1).ConfigureAwait(False)
        Else
            Return True
        End If
    End Function

    Public Shared Async Function GetColdWalletAsync(sessionId As String, network As String) As Threading.Tasks.Task(Of List(Of WalletBasket))
        Dim client = New BlockchainAccess.Signer.SignerService()

        Dim w = Await client.GetCreatedWallet(sessionId, network).ConfigureAwait(False)
        Dim basket As New WalletBasket With {.CreateDate = Now}
        basket.Wallet = w
        w.network = network
        basket.Network = network

        ''save PrivateKey to vault and cleanup plaintext data
        Dim key = Await Common.SaveVaultStringAsync(w.privateKey).ConfigureAwait(False)
        basket.EncodedKey = key.EncodedKey
        w.privateKey = Nothing

        Dim res = New List(Of WalletBasket)()
        res.Add(basket)

        Return res
    End Function


    Public Shared Async Function GetWalletsV2Async(coin As CryptoCoin, customer As Customer) As Threading.Tasks.Task(Of List(Of WalletBasket))
        Dim res = New List(Of WalletBasket)()
        If ReservePoolMgr.GetReserveProvider(customer) = eNetworkProvider.Wyre Then
            If Not IsWyreSupportedNetwok(coin.Network) Then
                Throw New Exception($"Coin {coin.Network} is not supported")
            End If

            Dim swCoin = coin.Clone()
            swCoin.Network = CryptoCoin.NetworkWyre

            Dim wallets = Await GlobalStaffingCrypto.Crypto.CreateWallets(swCoin, $"Customer {customer.ID} {Guid.NewGuid()}", New Models.ExtData With {.ThemeId = customer.themeID}).ConfigureAwait(False)
            For Each w In wallets
                res.Add(New WalletBasket With {.Network = swCoin.Network, .Provider = eNetworkProvider.Wyre, .Wallet = w, .EncodedKey = w.privateKey, .EncodedSignKey = w.signerKey})
            Next
        Else
            Dim w = Await GetWalletsAsync(coin).ConfigureAwait(False)
            w.Network = coin.Network
            w.Wallet.network = coin.Network
            res.Add(w)
        End If
        Return res
    End Function

    Public Shared Async Function GetWalletsAsync(coin As CryptoCoin, Optional StackLevel As Integer = 1) As Threading.Tasks.Task(Of WalletBasket)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim retryPull As Boolean
        Dim retryPulldelay As Integer = 0
        Dim output As WalletBasket = Nothing

        If Not IsSupportedNetwork(coin.Network) Then
            Throw New Exception("coin is not supported")
        End If
        Dim network = coin.Network.ToLower  ' If(Coin.isBtcBlockchain, "btc", "eth")
        Try
            cache.Insert("lockWallets-" & network, sharedLock, New CreatePolicy(2), False, False)

            Dim querySpec As FilterCollection = New FilterCollection()
            querySpec(0) = New IndexValue(network)
            querySpec.MatchOptions = MatchOptions.MatchAll

            Dim result As ICollection = cache.Query(querySpec)
            If result.Count = 0 Then
                cache.Remove("lockWallets-" & network)
                Await Load().ConfigureAwait(False)
                retryPull = True
                retryPulldelay = 2
            Else
                For Each key As CachedObjectId In result
                    Dim basket As WalletBasket = CType(key.Value, WalletBasket)
                    If basket.CreateDate.AddSeconds(minAge) < Now Then
                        Dim pList As New List(Of SqlParameter)
                        pList.Add(New SqlParameter("@address", basket.Wallet.address))
                        pList.Add(New SqlParameter("@coin", network))
                        pList.Add(New SqlParameter("@usedDate", Now))
                        Dim dt = Await DB.ExecuteDTAsync(CN, "spSaveWalletLog", pList.ToArray).ConfigureAwait(False)

                        cache.Remove("prepWallet-" & basket.Wallet.address)

                        output = basket
                        Exit For
                    End If
                Next

                If output Is Nothing Then
                    retryPull = True
                    retryPulldelay = 5
                End If
            End If
        Catch ex As Soss.Client.ObjectExistsException
            retryPull = True
            retryPulldelay = 10
        Catch ex As Exception
            Throw New Exception("Error processing PrepareWalletsAsync", ex)
        Finally
            If Not retryPull Then
                cache.Remove("lockWallets-" & network)
            End If
        End Try

        If retryPull Then
            If StackLevel > 30 Then
                IO.File.AppendAllText("c:\log\GlobalStaffingWalletPrep.txt", Now & " - GetWalletsAsync unsuccessful after 30 tries" & vbCrLf)
                cache.Remove("lockWallets-" & network)
                Throw New Exception("GetWalletsAsync unsuccessful after 30 tries")
            End If

            Await Threading.Tasks.Task.Delay(retryPulldelay * 1000).ConfigureAwait(False)
            Return Await GetWalletsAsync(coin, StackLevel + 1).ConfigureAwait(False)
        Else
            Dim T As Threading.Tasks.Task = Threading.Tasks.Task.Run(Function() PrepareWalletsAsync(network))
            Return output
        End If
    End Function


    Public Shared Async Function bbWallet(walletAddress As String, coinCode As String) As Threading.Tasks.Task(Of BBwallet)
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        Dim key As String = "bbWallets"

        Dim dict = TryCast(cache.Retrieve(key, False), Dictionary(Of String, BBwallet))
        If dict Is Nothing Then
            Dim doPoll As Boolean = False
            Try
                cache.Insert("lock-" & key, sharedLock, New CreatePolicy(5), False, False)

                Try
                    Dim params As New List(Of SqlParameter)
                    params.Add(New SqlParameter("@bbLookup", 1))
                    params.Add(New SqlParameter("@customerID", DBNull.Value))
                    Dim CN As SqlConnection = SessionBasket.CN
                    Dim DT As DataTable
                    Using CN
                        DT = Await DB.ExecuteDTAsync(CN, "spGetCustomerApps", params.ToArray).ConfigureAwait(False)
                    End Using

                    dict = DT.Select("bbWallet is not null").ToDictionary(Function(r) r("bankID").ToString.ToLower & r("bankName").ToString.ToLower,
                                                  Function(r)
                                                      Return New BBwallet With {
                                                          .AppID = r("id"),
                                                          .CustomerID = r("customerID"),
                                                          .Address = r("bankID").ToString,
                                                          .SecretKeyID = r("secretKeyID").ToString,
                                                          .CoinCode = r("bankName").ToString,
                                                          .BBaddress = r("bbWallet").ToString,
                                                          .BBsecretKeyID = r("bbSecretKeyID").ToString,
                                                          .BBcoinCode = r("bbCoinCode").ToString
                                                      }
                                                  End Function)

                    cache.Insert(key, dict, New CreatePolicy(60, True), True, False)

                Catch ex As Exception
                    Throw New Exception("Populate Cache Error", ex)
                Finally
                    cache.Remove("lock-" & key)
                End Try
            Catch ex As Soss.Client.ObjectExistsException
                doPoll = True
            Catch ex As Exception
                Throw New Exception("Error getting bbWallet: " & walletAddress, ex)
            End Try
            If doPoll Then dict = TryCast(PollForCachedObj(key), Dictionary(Of String, BBwallet))
        End If

        Dim out As BBwallet = Nothing
        dict.TryGetValue(walletAddress.ToLower & coinCode.ToLower, out)

        Return out
    End Function
    Public Shared Sub bbWalletReset()
        Dim key As String = "bbWallets"
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)
        cache.Remove(key)
    End Sub


    Public Shared Function PollForCachedObj(key As String) As Object
        Const POLLING_ATTEMPTS As Integer = 300
        Const SLEEP_INTERVAL_MS As Integer = 100

        Dim obj As Object = Nothing
        Dim cache As NamedCache = CacheFactory.GetCache(CacheName)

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
End Class
