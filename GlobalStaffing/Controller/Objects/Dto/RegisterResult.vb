Public Class RegisterResult
    Public Property errors As List(Of DataItem)
    Public Property tempID As String

    Public Property terms As String
    Public Property privacy As String

    Public Property username As String 'will be prefilled as default username by the system
    Public Property firstName As String
    Public Property lastName As String
    Public Property emailAddress As String
    Public Property questions As Dictionary(Of Integer, List(Of LookupItem))
    Public Property phoneDetails As restCommon.PhoneDetail

    Public Property userID As Integer
    Public Property customerID As Integer
End Class
