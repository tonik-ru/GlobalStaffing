
Imports System.Numerics
Imports Newtonsoft.Json

Namespace BlockchainAccess.Ethereum.Etherscan.DTO
    Public Class EtherscanTransactionDto
        Inherits EtherscanBaseResponse
        Public Property result As List(Of TransactionResultDto)

    End Class

    Public Class TransactionResultDto
        Public Property blockNumber As String
        Public Property blockHash As String
        <JsonConverter(GetType(TimestampConverter))>
        Public Property timeStamp As Date
        Public Property hash As String
        Public Property nonce As String
        Public Property transactionIndex As String
        Public Property from As String
        Public Property [to] As String
        <JsonConverter(GetType(NoHexBigIntegerConverter))>
        Public Property value As BigInteger
        Public Property gas As String
        Public Property gasPrice As String
        Public Property input As String
        Public Property methodId As String
        Public Property functionName As String
        Public Property contractAddress As String
        Public Property cumulativeGasUsed As String
        Public Property txreceipt_status As String
        Public Property gasUsed As String
        Public Property confirmations As String
        Public Property isError As String
    End Class
End Namespace