<System.Diagnostics.DebuggerStepThroughAttribute(),
     System.CodeDom.Compiler.GeneratedCodeAttribute("System.Runtime.Serialization", "4.0.0.0"),
     System.Runtime.Serialization.DataContractAttribute(Name:="BankPaymentMethodInfo", [Namespace]:="http://schemas.datacontract.org/2004/07/TokensExchange.Service.Model"),
     System.SerializableAttribute()>
Public Class BankSettings
    Inherits ExchangeService.BankPaymentMethodInfo

    Public Sub New(R As DataRow)
        'ID = ConvertInteger(R("ID"))
        profileID = ConvertInteger(R("profileID"))
        BeneficiaryName = ConvertString(R("company"))
        BeneficiaryCompanyName = ConvertString(R("company"))
        Country = ConvertString(R("country"))
        BeneficiaryAddress = ConvertString(R("address1"))
        BeneficiaryAddress2 = ConvertString(R("address2"))
        BeneficiaryCity = ConvertString(R("city"))
        BeneficiaryEinTin = ConvertString(R("ein"))
        BeneficiaryPhoneNumber = ConvertString(R("phone"))
        BeneficiaryLandlineNumber = ConvertString(R("phone"))
        BeneficiaryEmailAddress = ConvertString(R("emailAddress"))
        BeneficiaryType = ConvertString(R("bankCompanyType"))
        Currency = ConvertString(R("bankCurrency"))
        Country = ConvertString(R("bankCountry"))
        FirstNameOnAccount = ConvertString(R("bankFirstName"))
        LastNameOnAccount = ConvertString(R("bankLastName"))
        AccountNumber = ConvertString(R("bankAccountNum"))
        RoutingNumber = ConvertString(R("bankRoutingNum"))
        SwiftBic = ConvertString(R("bankSwiftBic"))
        AccountType = ConvertString(R("bankAccountType"))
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

    'Public Property ID As Integer
    Public Property profileID As Integer

End Class
