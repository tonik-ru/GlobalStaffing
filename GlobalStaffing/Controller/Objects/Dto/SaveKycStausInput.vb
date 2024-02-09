Public Class SaveKycStausInput
    Public Property kycID As Integer
    Public Property kycStatus As eKYCStatus
    Public Property customerID As Integer
    Public Property reason As String
    Public Property removeAll As Boolean
    Public Property rejectReasons As String
    Public Property blockCompany As Boolean
End Class
