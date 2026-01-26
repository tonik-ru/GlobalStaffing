Public Class NFTHarvestData
    Public Property type As eNFTHarvestDataType
    Public Property accessKey As String
    Public Property userID As String
    Public Property apiKey As String
    Public Property accountName As String
    Public Property minimalPaymentAmount As String
    Public Property coinCode As String

    Public Sub New()
    End Sub
    Public Sub New(Type As eNFTHarvestDataType, CoinCode As String)
        Me.coinCode = CoinCode
        Me.type = Type
        SetPoolAttributes()
    End Sub
    Public Sub SetPoolAttributes()
        If coinCode = "" Then
            Throw New Exception("CoinCode is not set")
        End If
        If type = eNFTHarvestDataType.None Then
            Throw New Exception("Type is not set")
        End If

        Select Case coinCode?.ToUpper
            Case "BTC"
                hashrateDividePower = 12
                hashratePresentation = "T"
            Case "LTC"
                hashrateDividePower = 9
                hashratePresentation = "G"
            Case "ETC"
                hashrateDividePower = 9
                hashratePresentation = "G"
            Case "ZIL"
                hashrateDividePower = 9
                hashratePresentation = "G"
            Case "KDA"
                hashrateDividePower = 12
                hashratePresentation = "T"
            Case "KAS"
                hashrateDividePower = 12
                hashratePresentation = "T"
            Case Else
                Throw New Exception("Presentation not defined")
        End Select
    End Sub

    Public Property hashrateDividePower As Integer
    Public Property hashratePresentation As String

    Public ReadOnly Property poolURL As String
        Get
            If type = Models.eNftContractType.viaBTC Then
                Return $"https://www.viabtc.net/observer/worker?access_key={accessKey}&coin={coinCode}"
            ElseIf type = Models.eNftContractType.eZil Then
                Return $"https://ezil.me/personal_stats?wallet={accessKey}&coin=etc&selectedPool=etc_zil&path=workers"
            ElseIf type = Models.eNftContractType.Antpool Then
                Return $"https://www.antpool.com/observer?accessKey={accountName}&coinType={coinCode}&observerUserId={userID}"
            ElseIf type = Models.eNftContractType.F2Pool Then
                Return $"https://www.f2pool.com/mining-user/{accessKey}?user_name={userID}"
            ElseIf type = Models.eNftContractType.emcd Then
                Return $"https://emcd.io/pool/watcher/en/{accessKey}"
            ElseIf type = Models.eNftContractType.TeaPool Then
                Try
                    Return $"https://{SessionBasket.CurrentTheme("").URL}/mining/pool?viewKey={accessKey}&poolId={coinCode}&userID={accountName}"
                Catch ex As Exception 'will crash if called through paymentGateway . EDF doesn't have theme 
                    Return ""
                End Try
                'Return $"http://66.216.18.211:3750/api/Observer/Workers?viewKey={accessKey}&poolId={coinCode}"
            Else
                Throw New Exception("type is not defined")
            End If
        End Get
    End Property

    Public ReadOnly Property poolURLinternal As String
        Get
            'used in harvester handler

            If type = Models.eNftContractType.viaBTC Then
                Return $"https://www.viabtc.net/observer/worker?access_key={accessKey}&coin={coinCode}"
            ElseIf type = Models.eNftContractType.eZil Then
                Return $"https://ezil.me/personal_stats?wallet={accessKey}&coin=etc&selectedPool=etc_zil&path=workers"
            ElseIf type = Models.eNftContractType.Antpool Then
                Return $"https://www.antpool.com/observer?accessKey={accountName}&coinType={coinCode}&observerUserId={userID}"
            ElseIf type = Models.eNftContractType.F2Pool Then
                Return $"https://www.f2pool.com/mining-user/{accessKey}?user_name={userID}"
            ElseIf type = Models.eNftContractType.emcd Then
                Return $"https://emcd.io/pool/watcher/en/{accessKey}"
            ElseIf type = Models.eNftContractType.TeaPool Then
                Return $"http://66.216.18.211:3750/api/Observer/Workers?viewKey={accessKey}&poolId={coinCode}"
            Else
                Throw New Exception("type is not defined")
            End If
        End Get
    End Property
End Class

Public Enum eNFTHarvestDataType
    None = 0
    viaBTC = 1
    eZil = 2
    Antpool = 3
    niceHash = 4
    F2Pool = 5
    emcd = 6
    Miningcore = 7
End Enum