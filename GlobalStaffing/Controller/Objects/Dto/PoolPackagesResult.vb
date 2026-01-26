Imports System.Web.Configuration
Imports System.Xml.Serialization
Imports GlobalStaffing.Biz.Services
Imports MaxMind.Db
Imports MaxMind.GeoIP2.Model
Imports Microsoft.Ajax.Utilities
Imports Org.BouncyCastle.Bcpg.OpenPgp
Imports Org.BouncyCastle.Crypto.Agreement
Imports Org.BouncyCastle.Crypto.Generators
Imports Org.BouncyCastle.Crypto.Tls
Imports Org.BouncyCastle.Math.EC
Imports Twilio.Rest.Numbers.V2.RegulatoryCompliance

Public Class PoolPackagesResult
    Public Property packages As List(Of package)
    Public Property dashboard As overview
    Public Property watcher As Boolean


    Public Class package
        Public Sub New()
        End Sub
        Public Sub New(R As DataRow, FullLoad As Boolean)
            id = Common.ConvertInteger(R("id"))
            If SessionBasket.CurrentVisitor.ActiveCustomer IsNot Nothing AndAlso SessionBasket.CurrentVisitor.ActiveCustomer.ID = Common.ConvertInteger(R("managerID")) Then
                managerID = Common.ConvertInteger(R("managerID"))
            End If
            clientID = Common.ConvertInteger(R("clientID"))
            If FullLoad Then
                managerName = R("managerName").ToString
                clientNamte = R("clientName").ToString
                locationID = Common.ConvertInteger(R("locationID"))
                location = R("location").ToString
                locationState = R("state").ToString
                locationCountry = R("Country").ToString
                locationCostHost = Common.ConvertDecimal(R("locHostingCost"))
                locationCostAdmin = Common.ConvertDecimal(R("locAdminCost"))
                locationCostOnsite = Common.ConvertDecimal(R("locOnsiteCost"))
                locationCostRemote = Common.ConvertDecimal(R("locRemoteCost"))
                locationCost = locationCostHost + locationCostAdmin + locationCostOnsite + locationCostRemote
            End If
            name = R("name").ToString
            countAll = Common.ConvertInteger(R("ctAll"))
            countActive = Common.ConvertInteger(R("ctActive"))
            countPartial = Common.ConvertInteger(R("ctPartial"))
            algorithm = R("algorithm").ToString
            currentHashrate = Common.ConvertDecimal(R("currentHashrate"))
            hourHashrate = Common.ConvertDecimal(R("hourHashrate"))
            dailyHashrate = Common.ConvertDecimal(R("dailyHashrate"))
            currentPool = Common.ConvertInteger(R("poolTypeId"))

            If FullLoad Then
                Using temp = New IO.StringReader(R("harvestData").ToString)
                    Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
                    harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
                    'hashrateDividePower = harvestList(0).hashrateDividePower
                    'hashratePresentation = harvestList(0).hashratePresentation
                End Using
                pools = harvestList.Select(Function(x) New pool(x)).ToList

                Using temp = New IO.StringReader(R("vendorFees"))
                    Dim serializer As New XmlSerializer(GetType(List(Of NFTFeeDetail)))
                    Dim feesDetails As List(Of NFTFeeDetail) = serializer.Deserialize(temp)
                    For Each f In feesDetails
                        If f.Description = "hosting" Then
                            locationCostExtra = f.extras.Select(Function(x) New DataItem() With {.ID = x.name, .Value = x.value}).ToList
                        Else
                            locationCostExtra.Add(New DataItem() With {.ID = f.Description, .Value = f.valueF, .Value2 = f.valueP})
                        End If
                    Next
                End Using
            End If


            Dim multiplier As Decimal
            If currentHashrate > 0 AndAlso currentHashrate < 1000 Then
                'present as Gigahash
                multiplier = 1
                hashratePresentation = "G"
            ElseIf currentHashrate > 0 AndAlso currentHashrate < 1000000 Then
                'present as Terahash
                multiplier = 0.001D
                hashratePresentation = "T"
            Else
                'present as Petahash
                multiplier = 0.000001D
                hashratePresentation = "P"
            End If
            currentHashrate = currentHashrate * multiplier
            hourHashrate = hourHashrate * multiplier
            dailyHashrate = dailyHashrate * multiplier

            If FullLoad Then
                wallets = R.GetChildRows("wallet").Select(Function(x) New wallet(x)).ToList
            End If

            Dim rowsB As DataRow() = Nothing
            Dim rowsME As DataRow() = Nothing
            Dim rowsLE As DataRow() = Nothing

            rowsB = R.GetChildRows("balance")
            rowsME = R.GetChildRows("monthEarn")
            rowsLE = R.GetChildRows("lifeEarn")

            Select Case algorithm
                Case "Scrypt"
                    coinCodes.Add(New earning("LTC", rowsB, rowsME, rowsLE))
                    coinCodes.Add(New earning("DOGE", rowsB, rowsME, rowsLE))
                    coinCodes.Add(New earning("LKY", rowsB, rowsME, rowsLE))
                    coinCodes.Add(New earning("PEP", rowsB, rowsME, rowsLE))
                Case "SHA-256"
                    coinCodes.Add(New earning("BTC", rowsB, rowsME, rowsLE))
                Case "Etchash"
                    coinCodes.Add(New earning("ETC", rowsB, rowsME, rowsLE))
                    coinCodes.Add(New earning("ZIL", rowsB, rowsME, rowsLE))
                Case "Kadena"
                    coinCodes.Add(New earning("KDA", rowsB, rowsME, rowsLE))
                Case "kHeavyHash"
                    coinCodes.Add(New earning("KAS", rowsB, rowsME, rowsLE))
            End Select
        End Sub

        Public Property id As Integer
        Public Property name As String
        Public Property managerID As Integer
        Public Property clientID As Integer
        Public Property managerName As String
        Public Property clientNamte As String
        Public Property locationID As Integer
        Public Property location As String
        Public Property locationState As String
        Public Property locationCountry As String
        Public Property locationCost As Decimal  'readonly for UI display
        Public Property locationCostHost As Decimal
        Public Property locationCostAdmin As Decimal
        Public Property locationCostRemote As Decimal
        Public Property locationCostOnsite As Decimal
        Public Property locationCostExtra As New List(Of DataItem)
        Public Property algorithm As String
        Public Property countAll As Integer
        Public Property countActive As Integer
        Public Property countPartial As Integer

        Public Property currentHashrate As Decimal
        Public Property hourHashrate As Decimal
        Public Property dailyHashrate As Decimal

        Public Property hashrateDividePower As Integer
        Public Property hashratePresentation As String
        Public Property currentPool As eNFTHarvestDataType
        Public Property pools = New List(Of pool)
        <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property harvestList As New List(Of NFTHarvestData)
        Public Property coinCodes As New List(Of earning)
        Public Property wallets As New List(Of wallet)

        Public Class pool
            Public Sub New()
            End Sub
            Public Sub New(havestData As NFTHarvestData)
                type = havestData.type
                coinCode = havestData.coinCode
                minimalPaymentAmount = havestData.minimalPaymentAmount
                url = havestData.poolURL
            End Sub
            Public Property type As eNFTHarvestDataType
            Public Property coinCode As String
            Public Property minimalPaymentAmount As String
            Public Property url As String
        End Class

        Public Class wallet
            Public Sub New()
            End Sub
            Public Sub New(R As DataRow)
                groupID = Common.ConvertInteger(R("groupID"))
                accountID = Common.ConvertInteger(R("accountID"))
                address = R("bankID").ToString
                coinCode = R("bankName").ToString
                network = R("Network").ToString
                createDate = Common.ConvertDate(R("createDate"))
                lastTransaction = Common.ConvertDate(R("transactionDate"))
                lastAmount = Common.ConvertDecimal(R("transactionAmount"))

                totalAmount3m = Common.ConvertDecimal(R("transactionAmount3m"))
                totalTransactions3m = Common.ConvertDecimal(R("transactionCount"))
                url = restCommon.WalletBlockChainURL(coinCode, address)
            End Sub

            Public Property groupID As Integer
            Public Property accountID As Integer
            Public Property address As String
            Public Property coinCode As String
            Public Property network As String
            Public Property url As String
            Public Property createDate As DateTime
            Public Property lastTransaction As DateTime
            Public Property lastAmount As Decimal
            Public Property totalAmount3m As Decimal
            Public Property totalTransactions3m As Integer
        End Class

        Public Class earning
            Public Sub New()
            End Sub
            Public Sub New(coinCode As String, rowsB As DataRow(), rowsME As DataRow(), rowsLE As DataRow())
                Me.coinCode = coinCode
                Me.network = coinCode

                If rowsB IsNot Nothing Then
                    Dim row = rowsB.FirstOrDefault(Function(x) x("coinCode") = coinCode)
                    If row IsNot Nothing Then
                        Me.balance = Math.Round(Common.ConvertDecimal(row("balance")), 6)

                        Dim fiatCode = "USD"
                        If SessionBasket.CurrentVisitor.ActiveCustomer IsNot Nothing Then
                            fiatCode = SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode
                        End If

                        Dim amountFiat As Decimal = Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.ConvertAmountAsync(coinCode, fiatCode, Me.balance)).GetAwaiter.GetResult
                        Me.balanceFiat = amountFiat
                    End If
                End If

                If rowsME IsNot Nothing Then
                    Dim row = rowsME.FirstOrDefault(Function(x) x("coinCode") = coinCode)
                    If row IsNot Nothing Then
                        Me.earning30coin = Math.Round(Common.ConvertDecimal(row("coinAmount")))
                        Me.earning30fiat = Math.Round(Common.ConvertDecimal(row("fiatAmount")))
                    End If
                End If

                If rowsLE IsNot Nothing Then
                    Dim row = rowsLE.FirstOrDefault(Function(x) x("coinCode") = coinCode)
                    If row IsNot Nothing Then
                        Me.earningLifecoin = Math.Round(Common.ConvertDecimal(row("coinAmount")))
                        Me.earningLifefiat = Math.Round(Common.ConvertDecimal(row("fiatAmount")))
                    End If
                End If
            End Sub
            Public Property coinCode As String
            Public Property network As String
            Public Property balance As Decimal
            Public Property balanceFiat As Decimal
            Public Property earning30fiat As Decimal
            Public Property earning30coin As Decimal
            Public Property earningLifefiat As Decimal
            Public Property earningLifecoin As Decimal

        End Class
    End Class

    Public Class overview
        Public Property revenue As List(Of candleRevenue)
        Public Property coins As List(Of candleCoin)
        Public Property algos As List(Of candleAlgo)
        Public Property facilities As List(Of candleFacility)
        Public Property miners As List(Of candleMiner)
        Public Property avgHashrate As Decimal
        Public Property unit As String

        Public Property currentHashrate As Decimal
        Public Property currentUnit As String

        Public Sub New()
        End Sub
        Public Sub New(DS As DataSet, statsDT As DataTable)
            Dim rows As DataRow()
            Dim avgHashrate As Decimal

            rows = DS.Tables("dashRevenue").Select
            avgHashrate = rows.Average(Function(x) Common.ConvertDecimal(x("avghashrate")))
            revenue = rows.Select(Function(x) New PoolPackagesResult.candleRevenue(x)).ToList
            revenue.ForEach(Sub(z) z.ReCalculateCosts(avgHashrate))

            rows = DS.Tables("dashCoin").Select
            coins = rows.Select(Function(x) New PoolPackagesResult.candleCoin(x, statsDT)).ToList
            For Each grp In coins.GroupBy(Function(x) x.name)
                avgHashrate = grp.Average(Function(x) x.avghashrate)
                grp.ForEach(Sub(z) z.ReCalculateCosts(avgHashrate))
            Next

            rows = DS.Tables("dashAlgo").Select
            algos = rows.Select(Function(x) New PoolPackagesResult.candleAlgo(x, statsDT)).ToList
            For Each grp In algos.GroupBy(Function(x) x.name)
                avgHashrate = grp.Average(Function(x) x.avghashrate)
                grp.ForEach(Sub(z) z.ReCalculateCosts(avgHashrate))
            Next

            rows = DS.Tables("dashFacility").Select
            facilities = rows.Select(Function(x) New PoolPackagesResult.candleFacility(x)).ToList
            For Each grp In facilities.GroupBy(Function(x) x.name)
                avgHashrate = grp.Average(Function(x) x.avghashrate)
                grp.ForEach(Sub(z) z.ReCalculateCosts(avgHashrate))
            Next

            rows = DS.Tables("dashMiner").Select
            miners = rows.Select(Function(x) New PoolPackagesResult.candleMiner(x)).ToList
            For Each grp In miners.GroupBy(Function(x) x.name)
                avgHashrate = grp.Average(Function(x) x.avghashrate)
                grp.ForEach(Sub(z) z.ReCalculateCosts(avgHashrate))
            Next


            Dim row = DS.Tables("dashHashrate").Select.FirstOrDefault
            If row IsNot Nothing Then
                Me.avgHashrate = Math.Round(row("avgHashrate"), 4)
                Me.unit = row("avgPresentation").ToString

                Me.currentHashrate = Math.Round(row("currentHashrate"), 4)
                Me.currentUnit = row("currentPresentation").ToString
            End If

        End Sub
    End Class

    Public Class candle
        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)

            Me.name = R("name").ToString
            label = R("label").ToString
            avghashrate = Math.Round(Common.ConvertDecimal(R("avghashrate")), 0)
            kwUsed = Math.Round(Common.ConvertDecimal(R("kwUsed")), 0)
            totalFiatGross = Math.Round(Common.ConvertDecimal(R("fiatTotalGross")), 2)
            totalFiatCost = Math.Round(Common.ConvertDecimal(R("fiatTotalCost")), 2)

            fiatPerU = Common.ConvertDecimal(R("fiatPerG"))
            coinPerU = Common.ConvertDecimal(R("coinPerG"))
            costPerU = Common.ConvertDecimal(R("costPerG"))

            unit = R("presentation").ToString
            multiplier = Common.ConvertDecimal(R("ratio"))

        End Sub

        Public Overridable Sub ReCalculateCosts(midHash As Decimal)
            'If midHash > 0 AndAlso midHash < 1000 Then
            '    'present as Gigahash
            '    multiplier = 1
            '    unit = "G"
            'ElseIf midHash > 0 AndAlso midHash < 1000000 Then
            '    'present as Terahash
            '    multiplier = 0.001D
            '    unit = "T"
            'Else
            '    'present as Petahash
            '    multiplier = 0.000001D
            '    unit = "P"
            'End If

            avghashrate /= multiplier
            fiatPerU *= multiplier
            coinPerU *= multiplier
            costPerU *= multiplier

            netPerU = fiatPerU - costPerU
            totalFiatNET = totalFiatGross - totalFiatCost
        End Sub

        Public Property name As String
        Public Property label As String
        Public Property avghashrate As Decimal
        Public Property kwUsed As Decimal
        Public Property fiatPerU As Decimal
        Public Property coinPerU As Decimal
        Public Property costPerU As Decimal
        Public Property netPerU As Decimal

        Public Property totalFiatGross As Decimal
        Public Property totalFiatCost As Decimal
        Public Property totalFiatNET As Decimal

        Public Property unit As String

        <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property multiplier As Decimal
    End Class

    Public Class candleRevenue
        Inherits candle

        Public Property ma7fiat As Decimal

        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)
            MyBase.New(R)
            ma7fiat = Math.Round(Common.ConvertDecimal(R("ma7fiat")), 2)
        End Sub
    End Class

    Public Class candleCoin
        Inherits candle

        Public Property difficulty As Decimal
        Public Property dm As String
        Public Property expectCoinPerU As Decimal
        <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property expectCoinPerMeasure As String
        Public Sub New()
        End Sub
        Public Sub New(R As DataRow, statsDT As DataTable)
            MyBase.New(R)

            Dim row = statsDT.Select($"dt='{R("dt")}' and code = '{Me.name }'").FirstOrDefault

            If row IsNot Nothing Then
                difficulty = Common.ConvertDecimal(row("diff"))
                dm = row("diffMeasure").ToString

                expectCoinPerU = Common.ConvertDecimal(row("profit"))
                expectCoinPerMeasure = row("profitMeasure").ToString
            End If
        End Sub

        Public Overrides Sub ReCalculateCosts(midHash As Decimal)
            MyBase.ReCalculateCosts(midHash)

            If expectCoinPerMeasure <> "" AndAlso unit <> expectCoinPerMeasure Then
                Dim multiplier As Decimal
                If unit = "G" AndAlso expectCoinPerMeasure = "M" Then
                    multiplier = 0.001D
                ElseIf unit = "G" AndAlso expectCoinPerMeasure = "T" Then
                    multiplier = 1000
                ElseIf unit = "G" AndAlso expectCoinPerMeasure = "P" Then
                    multiplier = 1000000

                ElseIf unit = "M" AndAlso expectCoinPerMeasure = "G" Then
                    multiplier = 1000
                ElseIf unit = "M" AndAlso expectCoinPerMeasure = "T" Then
                    multiplier = 1000000
                ElseIf unit = "M" AndAlso expectCoinPerMeasure = "P" Then
                    multiplier = 1000000000

                ElseIf unit = "T" AndAlso expectCoinPerMeasure = "M" Then
                    multiplier = 0.000001D
                ElseIf unit = "T" AndAlso expectCoinPerMeasure = "G" Then
                    multiplier = 0.001D
                ElseIf unit = "T" AndAlso expectCoinPerMeasure = "P" Then
                    multiplier = 1000

                ElseIf unit = "P" AndAlso expectCoinPerMeasure = "M" Then
                    multiplier = 0.000000001D
                ElseIf unit = "P" AndAlso expectCoinPerMeasure = "G" Then
                    multiplier = 0.000001D
                ElseIf unit = "P" AndAlso expectCoinPerMeasure = "T" Then
                    multiplier = 0.001D
                End If



                If multiplier = 0 Then
                    Throw New gsException($"coin [{name}] / unit [{unit}] / expectCoinPerMeasure [{expectCoinPerMeasure}]")
                End If
                expectCoinPerU /= multiplier
            End If
        End Sub
    End Class

    Public Class candleAlgo
        Inherits candle

        Public Property difficulties As New List(Of DataItem)
        Public Property hashrateUnit As String

        Public Sub New()
        End Sub
        Public Sub New(R As DataRow, statsDT As DataTable)
            MyBase.New(R)

            Dim coinWhere As String = ""
            Select Case Me.name.ToLower
                Case "scrypt" : coinWhere = "'LTC','DOGE'"
                Case "sha-256" : coinWhere = "'BTC'"
                Case "kheavyhash" : coinWhere = "'KAS'"
                Case "etchash" : coinWhere = "'ETC'"
                Case "kadena" : coinWhere = "'KDA'"
                Case Else
                    Throw New gsException($"Algo not supported [{Me.name}]")
            End Select

            Dim stats = statsDT.Select($"dt='{R("dt")}' and code in ({coinWhere })")

            If stats IsNot Nothing Then
                For Each R In stats
                    difficulties.Add(New DataItem With {.ID = R("code"),
                                                        .Value = Common.ConvertDecimal(R("diff")),
                                                        .Value2 = R("diffMeasure").ToString})
                Next
            End If
        End Sub

        Public Overrides Sub ReCalculateCosts(midHash As Decimal)
            MyBase.ReCalculateCosts(midHash)

            If midHash > 1000 Then
                If unit = "G" AndAlso midHash > 10000000 Then
                    hashrateUnit = "P"
                    avghashrate /= 10000000
                ElseIf unit = "G" AndAlso midHash > 1000 Then
                    hashrateUnit = "T"
                    avghashrate /= 1000
                ElseIf unit = "T" AndAlso midHash > 1000 Then
                    hashrateUnit = "P"
                    avghashrate /= 1000
                Else
                    hashrateUnit = unit
                End If
            Else
                hashrateUnit = unit
            End If


        End Sub
    End Class

    Public Class candleFacility
        Inherits candle

        Public Property production As Decimal
        Public Property upTime As Decimal
        Public Property activeMiners As Integer
        Public Property totalMiners As Integer
        Public Property downMiners As Integer

        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)
            MyBase.New(R)
            production = Math.Min(Math.Round(Common.ConvertDecimal(R("production")), 2), 100)
            upTime = Math.Min(Math.Round(Common.ConvertDecimal(R("upTime")), 2), 100)
            activeMiners = R("activeMiners")
            totalMiners = R("totalMiners")
            downMiners = totalMiners - activeMiners
        End Sub
    End Class

    Public Class candleMiner
        Inherits candle

        Public Property workingMiners As Integer

        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)
            MyBase.New(R)
            workingMiners = R("workingMiners")
        End Sub
    End Class
End Class
