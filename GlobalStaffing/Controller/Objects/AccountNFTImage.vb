Public Class AccountNFTImage
    Public Property name As String
    Public Property type As eType
    Public Property data As String

    Public Enum eType
        General = 0
        Shipping = 1
        Facility = 2
        Customer = 3
    End Enum
End Class
