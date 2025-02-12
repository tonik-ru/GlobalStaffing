Imports System.Runtime.Serialization
Imports Org.BouncyCastle.Asn1.Cms
Imports SignerApi

<Serializable>
Public Class SigningAbortedException
    Inherits Exception

    Public SignData As MpcSignatureData
    Public sm As SignMessageResponseDto

    Public Sub New()
    End Sub

    Public Sub New(data As MpcSignatureData, sm As SignMessageResponseDto)
        MyBase.New("Something went wrong! Signature from server is empty")
        SignData = data
        Me.sm = sm
    End Sub

    Protected Sub New(info As SerializationInfo, context As StreamingContext)
        MyBase.New(info, context)
    End Sub

    Public Sub New(data As MpcSignatureData, message As String)
        MyBase.New(message)
        SignData = data
    End Sub
End Class