Imports System.Numerics
Imports Nethereum.Hex.HexConvertors.Extensions
Imports Newtonsoft.Json

Namespace BlockchainAccess.Ethereum.Etherscan.DTO
    Public Class TimestampConverter
        Inherits JsonConverter

        Public Overrides Function CanConvert(objectType As Type) As Boolean
            Return objectType = GetType(Date)
        End Function

        Public Overrides Function ReadJson(reader As JsonReader, objectType As Type, existingValue As Object, serializer As JsonSerializer) As Object
            Dim value As String = TryCast(reader.Value, String)
            If String.IsNullOrEmpty(value) Then
                Return Date.MinValue
            End If

            Dim unixTimestamp As Long
            If Long.TryParse(value, unixTimestamp) Then
                Return DateTimeOffset.FromUnixTimeSeconds(unixTimestamp).ToLocalTime.DateTime
            End If

            Return Date.MinValue
        End Function

        Public Overrides Sub WriteJson(writer As JsonWriter, value As Object, serializer As JsonSerializer)
            Dim dateValue As Date = DirectCast(value, Date)
            Dim unixTimestamp As Long = New DateTimeOffset(dateValue).ToUnixTimeSeconds()
            writer.WriteValue(unixTimestamp.ToString())
        End Sub
    End Class

    Public Class NoHexBigIntegerConverter
        Inherits JsonConverter(Of BigInteger)

        Public Overrides Sub WriteJson(writer As JsonWriter, value As BigInteger, serializer As JsonSerializer)
            writer.WriteValue(value.ToString())
        End Sub

        Public Overrides Function ReadJson(reader As JsonReader, objectType As Type, existingValue As BigInteger, hasExistingValue As Boolean, serializer As JsonSerializer) As BigInteger
            Dim s As String = reader.Value
            Dim res As BigInteger = 0
            BigInteger.TryParse(s, res)
            Return res
        End Function
    End Class
End Namespace