Public Class MintNFTInput
    Public Property owners As List(Of NFTOwner)
    Public Property assets As List(Of NFTAsset)
    Public Property legalAgreementPDF As Byte()
    Public Property name As String
    Public Property nftType As Models.eNftContractType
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
