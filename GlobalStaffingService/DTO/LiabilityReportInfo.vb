Namespace Dto
    Public Class LiabilityReportInfo
        Public Property PoolId As Integer
        Public Property Dt As DateTime

        Public Sub New()

        End Sub

        Public Sub New(r As DataRow)
            PoolId = r.Field(Of Integer)("PoolId")
            Dt = GlobalStaffing.Common.ConvertDate(r("dt"))
        End Sub
    End Class
End Namespace