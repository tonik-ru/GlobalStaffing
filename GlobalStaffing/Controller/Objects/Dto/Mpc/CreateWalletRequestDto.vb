Namespace Objects.Dto.Mpc
    Public Class CreateWalletRequestDto
        Public Property Network As String
    End Class

    Public Class CreateWalletResponseDto
        Public Property SessionUuid As String
        Public Property ShareCount As Integer
        Public Property Threshold As Integer
    End Class
End Namespace