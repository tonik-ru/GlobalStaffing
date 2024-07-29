Namespace Objects.Dto.Mpc
    Public Class CreateWalletRequestDto
        Public Property Network As String
        Public Property EnableRecovery As Boolean
    End Class

    Public Class CreateWalletResponseDto
        Public Property SessionUuid As String
        Public Property ShareCount As Integer
        Public Property Threshold As Integer
    End Class
End Namespace