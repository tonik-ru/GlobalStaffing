Public Class WyreBankPaymentMethodInput
    Public Property appID As Integer
    Public Property proxyID As Integer
    Public Property apiKey As String
    Public Property secretKey As String

    Public Property accountNumber As String
    Public Property accountType As ExchangeService.BankAccountType
    Public Property beneficiaryAddress As String
    Public Property beneficiaryAddress2 As String
    Public Property beneficiaryCity As String
    Public Property beneficiaryCompanyName As String
    Public Property beneficiaryEinTin As String
    Public Property beneficiaryEmailAddress As String
    Public Property beneficiaryLandlineNumber As String
    Public Property beneficiaryName As String
    Public Property beneficiaryPhoneNumber As String
    Public Property beneficiaryType As ExchangeService.BeneficiaryType
    Public Property country As String
    Public Property currency As String
    Public Property firstNameOnAccount As String
    Public Property lastNameOnAccount As String
    Public Property nameOnAccount As String
    Public Property paymentMethodType As String
    Public Property paymentType As String
    Public Property routingNumber As String
    Public Property swiftBic As String
End Class
