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
        End Sub

        Public Property id As Integer
        Public Property name As String
        Public Property location As String
        Public Property countAll As Integer
        Public Property countActive As Integer
        Public Property countPartial As Integer
    End Class
End Class
