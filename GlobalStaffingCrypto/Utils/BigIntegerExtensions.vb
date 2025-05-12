Option Strict On
Imports System.Numerics
Imports System.Runtime.CompilerServices

Module BigIntegerExtensions
    <Extension()>
    Public Function ToDecimalWithPrecision(value As BigInteger, decimals As Integer) As Decimal
        If decimals < 0 Then Throw New ArgumentOutOfRangeException(NameOf(decimals))

        Dim scale As BigInteger = BigInteger.Pow(10, decimals)

        Dim intPart As BigInteger = BigInteger.Divide(value, scale)
        Dim fracPart As BigInteger = BigInteger.Remainder(value, scale)

        Dim intDecimal As Decimal = CDec(intPart)
        Dim fracDecimal As Decimal = CDec(fracPart) / CDec(scale)

        Return intDecimal + fracDecimal
    End Function

End Module
