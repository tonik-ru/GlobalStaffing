Imports System.Xml.Serialization
Imports Org.BouncyCastle.Bcpg.OpenPgp

Public Class PoolPackagesResult
    Public Property packages As List(Of package)


    Public Class package
        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)
            id = Common.ConvertInteger(R("id"))
            name = R("name").ToString
            location = R("location").ToString
            countAll = Common.ConvertInteger(R("ctAll"))
            countActive = Common.ConvertInteger(R("ctActive"))
            countPartial = Common.ConvertInteger(R("ctPartial"))
            algorithm = R("algorithm").ToString
            currentHashrate = Common.ConvertDecimal(R("currentHashrate"))
            hourHashrate = Common.ConvertDecimal(R("hourHashrate"))
            dailyHashrate = Common.ConvertDecimal(R("dailyHashrate"))
            currentPool = Common.ConvertInteger(R("poolTypeId"))

            'Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
            'Dim harvestList = New List(Of NFTHarvestData)
            'Using temp = New IO.StringReader(R("harvestData").ToString)
            '    harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
            'End Using
            'hashrateDividePower = harvestList(0).hashrateDividePower
            'hashratePresentation = harvestList(0).hashratePresentation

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



            Dim rowsB = R.GetChildRows("balance")
            Dim rowsME = R.GetChildRows("monthEarn")
            Dim rowsLE = R.GetChildRows("lifeEarn")
            Select Case algorithm
                Case "Scrypt"
                    coinCodes.Add(New earning("LTC", rowsB, rowsME, rowsLE))
                    coinCodes.Add(New earning("DOGE", rowsB, rowsME, rowsLE))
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
        Public Property location As String
        Public Property algorithm As String
        Public Property countAll As Integer
        Public Property countActive As Integer
        Public Property countPartial As Integer

        Public Property currentHashrate As Decimal
        Public Property hourHashrate As Decimal
        Public Property dailyHashrate As Decimal

        Public Property hashrateDividePower As Integer
        Public Property hashratePresentation As String
        Public Property currentPool As Models.eNftContractType
        Public Property coinCodes As New List(Of earning)
    End Class

    Public Class earning
        Public Sub New()
        End Sub
        Public Sub New(coinCode As String, rowsB As DataRow(), rowsME As DataRow(), rowsLE As DataRow())
            Me.coinCode = coinCode

            Dim row = rowsB.FirstOrDefault(Function(x) x("coinCode") = coinCode)
            If row IsNot Nothing Then
                Me.balance = Math.Round(Common.ConvertDecimal(row("balance")), 6)

                Dim fiatCode = SessionBasket.CurrentVisitor.ActiveCustomer.fiatCode
                Dim amountFiat As Decimal = Threading.Tasks.Task.Run(Async Function() Await GlobalStaffing.CoinRates.ConvertAmountAsync(coinCode, fiatCode, Me.balance)).GetAwaiter.GetResult
                Me.balanceFiat = amountFiat
            End If

            row = rowsME.FirstOrDefault(Function(x) x("coinCode") = coinCode)
            If row IsNot Nothing Then
                Me.earning30coin = Math.Round(Common.ConvertDecimal(row("coinAmount")))
                Me.earning30fiat = Math.Round(Common.ConvertDecimal(row("fiatAmount")))
            End If
            row = rowsLE.FirstOrDefault(Function(x) x("coinCode") = coinCode)
            If row IsNot Nothing Then
                Me.earningLifecoin = Math.Round(Common.ConvertDecimal(row("coinAmount")))
                Me.earningLifefiat = Math.Round(Common.ConvertDecimal(row("fiatAmount")))
            End If
        End Sub
        Public Property coinCode As String
        Public Property balance As Decimal
        Public Property balanceFiat As Decimal
        Public Property earning30fiat As Decimal
        Public Property earning30coin As Decimal
        Public Property earningLifefiat As Decimal
        Public Property earningLifecoin As Decimal

    End Class
End Class
