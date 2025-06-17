Namespace Objects.Dto.Invest
    Public Class ListInvestProvidersRequestDto

    End Class

    Public Class InvestProviderDto
        Public Property Id As Integer
        Public Property Title As String
    End Class

    Public Class ListInvestProvidersResponseDto
        Public Property Providers As List(Of InvestProviderDto)
    End Class
End Namespace