Public Class TableColumn
    Public Property displayName As String
    Public Property bindName As String
    Public Property format As String
    Public Property dataType As String
    Public Property frozen As Boolean
    Public Property allowSort As Boolean
    Public Property allowEdit As Boolean
    Public Property visible As Boolean
    Public Property width As Integer
    Public Property group As String
    Public Property sort As eSort

    Public Enum eSort
        None = 0
        Asc = 1
        Desc = 2
    End Enum
End Class
