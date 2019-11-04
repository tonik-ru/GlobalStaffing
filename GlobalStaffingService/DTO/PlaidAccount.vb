Public Class PlaidAccount
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        tokenID = GlobalStaffing.Common.ConvertInteger(R("tokenID"))
        accountID = GlobalStaffing.Common.ConvertString(R("accountID"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        officialName = GlobalStaffing.Common.ConvertString(R("officialName"))
        If R.IsNull("maskCustom") OrElse R("maskCustom").ToString().Length = 0 Then
            mask = GlobalStaffing.Common.ConvertString(R("mask"))
        Else
            mask = GlobalStaffing.Common.ConvertString(R("maskCustom"))
        End If
        subType = GlobalStaffing.Common.ConvertString(R("subType"))
    End Sub

    Public Property ID As Integer
    Public Property tokenID As Integer
    Public Property accountID As String
    Public Property name As String
    Public Property officialName As String
    Public Property mask As String
    Public Property subType As String
End Class
