Imports System.Numerics

Public Class BlockInfo
    Public Property Network As String
    Public Property Chain As Integer
    Public Property BlockNum As BigInteger
    Public Property BlockHash As String
    Public Property ParentBlockHashes As List(Of String)
    Public Property BlockDate As Date

    Public Property UpdateAction As eBlockInfoUpdate

End Class

Public Enum eBlockInfoUpdate As Byte
    Ignore
    Update
    Remove
End Enum
