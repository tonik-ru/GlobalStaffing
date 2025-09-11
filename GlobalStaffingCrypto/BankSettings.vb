'<System.Diagnostics.DebuggerStepThroughAttribute(),
'     System.CodeDom.Compiler.GeneratedCodeAttribute("System.Runtime.Serialization", "4.0.0.0"),
'     System.Runtime.Serialization.DataContractAttribute(Name:="BankPaymentMethodInfo", [Namespace]:="http://schemas.datacontract.org/2004/07/TokensExchange.Service.Model"),
'     System.SerializableAttribute()>
Public Class BankSettings
    'Inherits ExchangeService.BankPaymentMethodInfo

    Public Property FirstName As String
    Public Property LastName As String
    Public Property AccountNumber As String
    Public Property RoutingNumber As String
    Public Property AccountType As String

    Public Sub New()

    End Sub

    Public Sub New(R As DataRow)
        'ID = ConvertInteger(R("ID"))
        'profileID = ConvertInteger(R("profileID"))
        'BeneficiaryName = ConvertString(R("company"))
        'BeneficiaryCompanyName = ConvertString(R("company"))
        'Country = ConvertString(R("country"))
        'BeneficiaryAddress = ConvertString(R("address1"))
        'BeneficiaryAddress2 = ConvertString(R("address2"))
        'BeneficiaryCity = ConvertString(R("city"))
        'BeneficiaryEinTin = ConvertString(R("ein"))
        'BeneficiaryPhoneNumber = ConvertString(R("phone"))
        'BeneficiaryLandlineNumber = ConvertString(R("phone"))
        'BeneficiaryEmailAddress = ConvertString(R("emailAddress"))
        'BeneficiaryType = ConvertString(R("bankCompanyType"))
        'Currency = ConvertString(R("bankCurrency"))
        'Country = ConvertString(R("bankCountry"))
        FirstName = R("bankFirstName").ToString
        LastName = R("bankLastName").ToString
        AccountNumber = R("bankAccountNum").ToString
        RoutingNumber = R("bankRoutingNum").ToString
        AccountType = R("bankAccountType").ToString
    End Sub

    'Public Property ID As Integer
    'Public Property profileID As Integer

End Class
