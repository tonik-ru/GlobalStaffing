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

            Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
            Dim harvestList = New List(Of NFTHarvestData)
            Using temp = New IO.StringReader(R("harvestData").ToString)
                harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
            End Using
            hashrateDividePower = harvestList(0).hashrateDividePower
            hashratePresentation = harvestList(0).hashratePresentation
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
    End Class
End Class
