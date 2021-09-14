<Serializable>
Public Class Address
    Public Property ID As Integer
    Public Property Company As String
    Public Property Address1 As String
    Public Property Address2 As String
    Public Property City As String
    Public Property State As String
    Public Property Zip As String
    Public Property Country As String
    Public Property Name As String
    Public Property Phone As String
    Public Property AccountingVendor As String
    Public Property AccountingCategory As String
    Public Property EmailAddress As String
    Public Property EIN As String
    Public Property BankCompanyType As Integer
    Public Property BankAccountType As Integer
    Public Property BankCurrency As String
    Public Property BankFirstName As String
    Public Property BankLastName As String
    Public Property BankAccountNum As String
    Public Property BankRoutingNum As String
    Public Property BankSwiftBic As String
    Public Property BankCountry As String
    Public Property CategoryID As Integer

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        ID = R("ID")
        Company = R("Company").ToString
        Address1 = R("Address1").ToString
        Address2 = R("Address2").ToString
        City = R("City").ToString
        State = R("State").ToString
        Zip = R("Zip").ToString
        Country = R("Country").ToString
        Name = R("Name").ToString
        Phone = R("Phone").ToString
        AccountingVendor = R("AccountingVendor").ToString
        AccountingCategory = R("AccountingCategory").ToString
        EmailAddress = R("EmailAddress").ToString
        EIN = R("EIN").ToString
        BankCompanyType = Val(R("BankCompanyType").ToString)
        BankAccountType = Val(R("BankAccountType").ToString)
        BankCurrency = R("BankCurrency").ToString
        BankFirstName = R("BankFirstName").ToString
        BankLastName = R("BankLastName").ToString
        BankAccountNum = R("BankAccountNum").ToString
        BankRoutingNum = R("BankRoutingNum").ToString
        BankSwiftBic = R("BankSwiftBic").ToString
        BankCountry = R("BankCountry").ToString
        CategoryID = Val(R("CategoryID").ToString)

    End Sub
End Class
