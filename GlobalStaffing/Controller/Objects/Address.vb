<Serializable>
Public Class Address
    Public Property id As Integer
    Public Property company As String
    Public Property address1 As String
    Public Property address2 As String
    Public Property city As String
    Public Property state As String
    Public Property zip As String
    Public Property country As String
    Public Property name As String
    Public Property phone As String
    Public Property accountingVendor As String
    Public Property accountingCategory As String
    Public Property emailAddress As String
    Public Property ein As String
    Public Property bankCompanyType As Integer
    Public Property bankAccountType As Integer
    Public Property bankCurrency As String
    Public Property bankFirstName As String
    Public Property bankLastName As String
    Public Property bankAccountNum As String
    Public Property bankRoutingNum As String
    Public Property bankSwiftBic As String
    Public Property bankCountry As String
    Public Property categoryID As Integer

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
        categoryID = Val(R("CategoryID").ToString)

    End Sub

    <Serializable>
    Public Class AddressView1
        Public Property id As Integer
        Public Property company As String
        Public Property address1 As String
        Public Property address2 As String
        Public Property city As String
        Public Property state As String
        Public Property zip As String
        Public Property country As String
        Public Property name As String
        Public Property email As String

        Public Sub New()
        End Sub
        Public Sub New(Source As Address)
            Me.ID = Source.ID
            Me.Company = Source.Company
            Me.Address1 = Source.Address1
            Me.Address2 = Source.Address2
            Me.City = Source.City
            Me.State = Source.State
            Me.Zip = Source.Zip
            Me.Country = Source.country
            Me.name = Source.name
            Me.email = Source.emailAddress
        End Sub
        Public Sub New(Source As DataRow)
            ID = Source("ID")
            Company = Source("Company").ToString
            Address1 = Source("Address1").ToString
            Address2 = Source("Address2").ToString
            City = Source("City").ToString
            State = Source("State").ToString
            Zip = Source("Zip").ToString
            Country = Source("Country").ToString
            name = Source("Name").ToString
            email = Source("EmailAddress").ToString
        End Sub
    End Class
End Class
