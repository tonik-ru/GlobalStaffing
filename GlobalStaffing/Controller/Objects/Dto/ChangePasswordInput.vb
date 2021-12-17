Public Class ChangePasswordInput
    Public Property authontication As UserAuthonticationInput
    Public Property userID As Integer
    Public Property passwordOld As String
    Public Property passwordNew As String
    Public Property confirmPassword As String
    Public Property resetRequired As Boolean
End Class
