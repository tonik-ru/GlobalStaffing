Public Class MintNFTInput
    Public Property Owners As List(Of NFTOwner)
    Public Property Assets As List(Of NFTAsset)
    Public Property LegalAgreementPDF As Byte()
    Public Property Name As String
End Class

Public Class NFTOwner
    Public Property emailAddress As String
    Public Property customerID As Integer
    Public Property ownershipPercent As Integer
End Class
Public Class NFTAsset
    Public Property SerialNumber As String
    Public Property Name As String
    Public Property Description As String
End Class
