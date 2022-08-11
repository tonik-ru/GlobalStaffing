Public Class GetProfilesInput
    Public Property id As Integer
    Public Property sortColumn As String
    Public Property sortDirection As String
    Public Property details As Boolean
    Public Property clonefromid As Integer
    Public Property profileType As eProfileType
    Public Enum eProfileType
        Any = 0
        Payee = 1
        Customer = 2
    End Enum
End Class
