
Imports System.Numerics
Imports Newtonsoft.Json
Namespace EthDTO
    Public Class TransactionX
        <JsonProperty("_id")>
        Public Property ID As String = ""
        Public Property Chain As String = ""
        Public Property Network As String = ""
        Public Property TxID As String = ""
        Public Property BlockHeight As Long
        Public Property BlockHash As String = ""
        Public Property Data As String = ""
        Public Property BlockTime As Date
        Public Property BlockTimeNormalized As Date
        Public Property Fee As BigInteger
        Public Property TransactionIndex As Integer
        Public Property Value As BigInteger
        Public Property Wallets As IEnumerable(Of Object)
        <JsonProperty("to")>
        Public Property ToAddress As String = ""
        <JsonProperty("from")>
        Public Property FromAddress As String = ""
        Public Property gasLimit As BigInteger
        Public Property gasPrice As BigInteger
        Public Property nonce As Long
        Public Property internal As List(Of Internal)
        Public Property AbiType As AbiFunc = New AbiFunc()
        Public Property Logs As List(Of Log)
    End Class

    Public Class AbiFunc
        Public Property Type As String = ""
        Public Property Name As String = ""
        Public Property Params As IEnumerable(Of AbiFuncParam) = New List(Of AbiFuncParam)
    End Class

    Public Class AbiFuncParam
        Public Property Name As String = ""
        Public Property Value As Object
        Public Property Type As String = ""
    End Class

    Public Class Internal
        Public Property action As Action
        Public Property blockHash As String
        Public Property blockNumber As Integer
        Public Property result As Result
        Public Property subtraces As Integer
        Public Property traceAddress As List(Of Integer)
        Public Property transactionHash As String
        Public Property transactionPosition As Integer
        Public Property type As String
        Public Property abiType As AbiFunc
    End Class

    Public Class Action
        Public Property callType As String
        Public Property from As String
        Public Property gas As String
        Public Property input As String
        Public Property [to] As String
        Public Property value As String
    End Class

    Public Class Result
        Public Property gasUsed As String
        Public Property output As String
    End Class

End Namespace
