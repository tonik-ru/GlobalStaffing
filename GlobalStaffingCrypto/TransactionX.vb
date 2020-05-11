
Imports System.Numerics
Imports Newtonsoft.Json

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
    Public Property internal As IEnumerable(Of Object)
    Public Property AbiType As AbiFunc = New AbiFunc()
End Class

Public Class AbiFunc
    Public Property Type As String = ""
    Public Property Name As String = ""
    Public Property Params As IEnumerable(Of AbiFuncParam) = New List(Of AbiFuncParam)
End Class

Public Class AbiFuncParam
    Public Property Name As String = ""
    Public Property Value As String = ""
    Public Property Type As String = ""
End Class