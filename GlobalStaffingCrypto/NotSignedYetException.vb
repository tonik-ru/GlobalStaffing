Imports System.Runtime.Serialization

Public Class NotSignedYetException
    Inherits Exception

    Protected _mpcSignatureData As MpcSignatureData
    Public ReadOnly Property MpcSignatureData As MpcSignatureData
        Get
            Return _mpcSignatureData
        End Get
    End Property

    Public Sub New()
    End Sub

    Public Sub New(message As String)
        MyBase.New(message)
    End Sub

    Public Sub New(message As String, innerException As Exception)
        MyBase.New(message, innerException)
    End Sub

    Public Sub New(data As MpcSignatureData)
        _mpcSignatureData = data
    End Sub
End Class
