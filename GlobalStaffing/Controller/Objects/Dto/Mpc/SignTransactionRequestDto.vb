Namespace Objects.Dto.Mpc
    Public Class TestGetTransactionSigningDetailsV2RequestDto
        Public Property FromAddress As String
    End Class

    Public Class GetTransactionSigningDetailsRequestDto
        Public Property TransactionId As Integer
    End Class

    Public Class TransactionSigningDetailsResponseDto
        Public Property SessionUuid As String
        Public Property IsTxDetailsReady As Boolean
        Public Property MessageToSign As String
        Public Property MessagesToSign As List(Of MsgToSignDto)
        Public Property TxDetails As String
        Public Property TransactionId As Integer
        Public Property ExpectedTransactionsCount As Integer
    End Class

    Public Class MsgToSignDto
        Public Property Uuid As String
        Public Property Message As String
    End Class

    Public Class SignTransactionRequestDto
        Public Property TransactionId As Integer
        Public Property SessionUuid As String
    End Class
End Namespace