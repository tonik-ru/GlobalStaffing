Public Class PlaidAccount
    Public Sub New(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        tokenID = GlobalStaffing.Common.ConvertInteger(R("tokenID"))
        accountID = GlobalStaffing.Common.ConvertString(R("accountID"))
        name = GlobalStaffing.Common.ConvertString(R("name"))
        officialName = GlobalStaffing.Common.ConvertString(R("officialName"))
        mask = GlobalStaffing.Common.ConvertString(R("mask"))
        maskCustom = GlobalStaffing.Common.ConvertString(R("maskCustom"))
        subType = GlobalStaffing.Common.ConvertString(R("subType"))
    End Sub

    Public Property ID As Integer
    Public Property tokenID As Integer
    Public Property accountID As String
    Public Property name As String
    Public Property officialName As String
    Public Property mask As String
    Public Property maskCustom As String
    Public Property subType As String
End Class
