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
        Public Property Descriptions As List(Of SignTxInfo)
        Public Property TxKey As String
        Public Property IsFinished As Boolean
        Public Property IsSuccess As Boolean
        Public Property LastError As String
    End Class

    'Public Class SignTxInfoDto
    '    Public Property Key As String
    '    Public Property Description As String
    'End Class


    Public Class MsgToSignDto
        Public Property Uuid As String
        Public Property Message As String
    End Class

    Public Class SignTransactionRequestDto
        Public Property TransactionId As Integer
        Public Property SessionUuid As String
        Public Property customerID As Integer
    End Class
End Namespace