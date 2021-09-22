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
        Public Property profileID As Integer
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
            Me.id = Source.id
            Me.company = Source.company
            Me.address1 = Source.address1
            Me.address2 = Source.address2
            Me.city = Source.city
            Me.state = Source.state
            Me.zip = Source.zip
            Me.country = Source.country
            Me.name = Source.name
            Me.email = Source.emailAddress
        End Sub
        Public Sub New(Source As DataRow)
            id = Source("ID")
            company = Source("Company").ToString
            address1 = Source("Address1").ToString
            address2 = Source("Address2").ToString
            city = Source("City").ToString
            state = Source("State").ToString
            zip = Source("Zip").ToString
            country = Source("Country").ToString
            name = Source("Name").ToString
            email = Source("EmailAddress").ToString
        End Sub
        Public Sub New(Profile As DestinationProfile, Source As DataRow)
            id = Source("ID")
            profileID = Profile.ID
            company = Source("Company").ToString
            address1 = Source("Address1").ToString
            address2 = Source("Address2").ToString
            city = Source("City").ToString
            state = Source("State").ToString
            zip = Source("Zip").ToString
            country = Source("Country").ToString
            name = Profile.Name
            email = Source("EmailAddress").ToString
        End Sub

    End Class
End Class
