Namespace Biz.Model
    Public Class SymbolInfo
        Public Property symbol As String
        Public Property baseAsset As String
        Public Property quoteAsset As String
    End Class

    Public Class SymbolsList
        Public Property Symbols As List(Of SymbolInfo)
        Public Property SymbolsByKey As Dictionary(Of String, SymbolInfo)
    End Class

    Public Class RouteItem
        Public Property Symbol As SymbolInfo
        Public Property FromCoinCode As String
        Public Property ToCoinCode As String
        Public Property Provider As RateProviderType
    End Class
End Namespace