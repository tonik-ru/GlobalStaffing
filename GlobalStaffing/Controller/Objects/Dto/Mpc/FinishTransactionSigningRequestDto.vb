Namespace Objects.Dto.Mpc
    Public Class FinishTransactionSigningRequestDto
        Public Property TransactionId As Integer
        Public Property customerID As Integer
        Public Property SessionUuid As String
        Public Property ExtSignature As String
        Public Property ExtSignatures As List(Of String)
        Public Property ErrorMessage As String
    End Class
End Namespace