
Imports System.Numerics
Imports Nethereum.Contracts.Standards.ENS.ENSRegistry.ContractDefinition
Imports Nethereum.Hex.HexConvertors.Extensions
Imports Newtonsoft.Json

Namespace EthDTO

    Public Class TransactionFB
        Public Property txid As String
        Public Property blockHeight As Long
        Public Property blockTime As Date
        Public Property blockHash As String
        Public Property calls As List(Of _Call)
        Public Property fee As BigInteger
        Public Property from As String
        Public Property gasLimit As BigInteger
        Public Property gasPrice As BigInteger
        Public Property nonce As Long
        <JsonProperty("to")>
        Public Property _to As String
        Public Property transactionIndex As Integer
        Public Property value As BigInteger
        Public Property receipt As Receipt
        Public Property abiType As AbiFunc
        Public Property logs As List(Of Log)
        Public Property transferEvents As List(Of Nethereum.Contracts.EventLog(Of Nethereum.StandardTokenEIP20.ContractDefinition.TransferEventDTO))
    End Class

    Public Class Receipt
        Public Property Status As Boolean
    End Class

    Public Class _Call
        Public Property type As String
        Public Property from As String
        <JsonProperty("to")>
        Public Property _to As String
        <JsonConverter(GetType(BigIntegerConverter))>
        Public Property value As BigInteger
        <JsonConverter(GetType(BigIntegerConverter))>
        Public Property gas As BigInteger
        <JsonConverter(GetType(BigIntegerConverter))>
        Public Property gasUsed As BigInteger
        Public Property input As String
        Public Property output As String
        Public Property abiType As AbiFunc
        Public Property depth As String
    End Class

    Public Class Log
        Public Property data As String
        Public Property address As String
        Public Property logIndex As Integer
        Public Property topics As List(Of String)
        Public Property name As String
        Public Property events As List(Of _Event)
    End Class

    Public Class _Event
        Public Property name As String
        Public Property type As String
        Public Property value As String
    End Class

    Public Class BigIntegerConverter
        Inherits JsonConverter(Of BigInteger)

        Public Overrides Sub WriteJson(writer As JsonWriter, value As BigInteger, serializer As JsonSerializer)
            writer.WriteValue(value.ToString())
        End Sub

        Public Overrides Function ReadJson(reader As JsonReader, objectType As Type, existingValue As BigInteger, hasExistingValue As Boolean, serializer As JsonSerializer) As BigInteger
            Dim s As String = reader.Value
            Return s.HexToBigInteger(False)
        End Function
    End Class

    Public Class TransactionBTCFB
        Public Property _id As String
        Public Property txid As String
        Public Property blockHeight As Long
        Public Property blockTime As Date
        Public Property blockHash As String
        Public Property fee As Decimal
        Public Property size As Decimal
        Public Property value As Decimal
        Public Property [to] As IEnumerable(Of _To)
        Public Property from As IEnumerable(Of From)
    End Class

    Public Class _To
        Public Property mintTxid As String
        Public Property address As String
        Public Property mintHeight As Long
        Public Property spentHeight As Long
        Public Property value As Decimal
        Public Property spentTxid As String
    End Class

    Public Class From
        Public Property mintTxid As String
        Public Property address As String
        Public Property mintHeight As Long
        Public Property spentHeight As Long
        Public Property value As Decimal
        Public Property spentTxid As String
    End Class

End Namespace
