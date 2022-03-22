Public Class GetNFTDocumentInput
    Public Property id As Integer
    Public Property type As eNFTDocumentType
End Class
Public Enum eNFTDocumentType
    None = 0
    LegalContract = 1
End Enum