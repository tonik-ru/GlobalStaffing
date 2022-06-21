Option Strict On

Namespace PriceTickerProviders.Nasdaq

    Public Class RootResponse
        Public Property data As Data
        Public Property message As Object
        Public Property status As Status
    End Class

    Public Class Data
        Public Property symbol As String
        Public Property totalRecords As Integer
        Public Property tradesTable As Tradestable
    End Class

    Public Class Tradestable
        Public Property headers As Headers
        Public Property rows As List(Of Row)
    End Class

    Public Class Headers
        Public Property [date] As String
        Public Property close As String
        Public Property volume As String
        Public Property open As String
        Public Property high As String
        Public Property low As String
    End Class

    Public Class Row
        Public Property [date] As DateTime
        Public Property close As Decimal
        Public Property volume As Decimal
        Public Property open As Decimal
        Public Property high As Decimal
        Public Property low As Decimal
    End Class

    Public Class Status
        Public Property rCode As Integer
        Public Property bCodeMessage As Object
        Public Property developerMessage As Object
    End Class
End Namespace
