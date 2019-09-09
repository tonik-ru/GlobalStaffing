<System.Diagnostics.DebuggerStepThroughAttribute(),
     System.CodeDom.Compiler.GeneratedCodeAttribute("System.Runtime.Serialization", "4.0.0.0"),
     System.Runtime.Serialization.DataContractAttribute(Name:="BankPaymentMethodInfo", [Namespace]:="http://schemas.datacontract.org/2004/07/TokensExchange.Service.Model"),
     System.SerializableAttribute()>
Public Class BankSettings
    Inherits ExchangeService.BankPaymentMethodInfo

    Public Sub New(R As DataRow)
        ID = ConvertInteger(R("ID"))
        profileID = ConvertInteger(R("profileID"))
        createDate = ConvertDate(R("createDate"))
        BeneficiaryName = ConvertString(R("beneficiaryName"))
        BeneficiaryCompanyName = ConvertString(R("beneficiaryCompanyName"))
        Country = ConvertString(R("country"))
        BeneficiaryAddress = ConvertString(R("beneficiaryAddress"))
        BeneficiaryAddress2 = ConvertString(R("beneficiaryAddress2"))
        BeneficiaryCity = ConvertString(R("beneficiaryCity"))
        BeneficiaryEinTin = ConvertString(R("beneficiaryEinTin"))
        BeneficiaryPhoneNumber = ConvertString(R("beneficiaryPhoneNumber"))
        BeneficiaryLandlineNumber = ConvertString(R("beneficiaryLandlineNumber"))
        BeneficiaryEmailAddress = ConvertString(R("beneficiaryEmailAddress"))
        BeneficiaryType = ConvertString(R("beneficiaryType"))
        Currency = ConvertString(R("currency"))
        FirstNameOnAccount = ConvertString(R("firstNameOnAccount"))
        LastNameOnAccount = ConvertString(R("lastNameOnAccount"))
        AccountNumber = ConvertString(R("accountNumber"))
        RoutingNumber = ConvertString(R("routingNumber"))
        SwiftBic = ConvertString(R("swiftBic"))
        AccountType = ConvertString(R("accountType"))
    End Sub

    Private Function ConvertInteger(DBField As Object, Optional nullValue As Integer = 0) As Integer
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField.ToString = "" Then
            Return nullValue
        ElseIf DBField.ToString = "0" Then
            Return 0
        Else
            Return Val(DBField)
        End If
    End Function

    Private Function ConvertDate(ByVal DBField As Object) As DateTime
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse String.IsNullOrEmpty(DBField) Then
            Return Nothing
        Else
            Return System.Convert.ToDateTime(DBField)
        End If
    End Function

    Private Function ConvertString(ByVal DBField As Object) As String
        If DBField Is Nothing OrElse DBField Is System.DBNull.Value OrElse DBField Is Nothing Then
            Return ""
        Else
            Return System.Convert.ToString(DBField)
        End If
    End Function

    Public Property ID As Integer
    Public Property profileID As Integer
    Public Property createDate As Date

End Class
