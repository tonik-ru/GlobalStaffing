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
    'Public Property bankCompanyType As Integer
    'Public Property bankAccountType As Integer
    'Public Property bankCurrency As String
    'Public Property bankFirstName As String
    'Public Property bankLastName As String
    'Public Property bankAccountNum As String
    'Public Property bankRoutingNum As String
    'Public Property bankSwiftBic As String
    'Public Property bankCountry As String
    Public Property categoryID As Integer
    Public Property typeID As Integer
    Public Property triggerID As Integer
    Public Property linkedCustomerID As Integer
    Public Property tag As String
    Public Property lastTransactionDt As DateTime
    Public Property status As eStatus

    Public Property accountingVendorNewName As String
    Public Property accountingCategoryNewName As String

    Public Property profiles As List(Of ProfileView1)
    Public Property profilesFull As List(Of ProfileViewFull)

    Public Sub New()
    End Sub

    Public Sub New(FillDefault As Boolean)
        If FillDefault Then
            id = -1
            status = eStatus.NewAdded
            typeID = 1
        End If
    End Sub

    Public Sub New(R As DataRow)
        id = R("ID")
        company = R("Company").ToString
        address1 = R("Address1").ToString
        address2 = R("Address2").ToString
        city = R("City").ToString
        state = R("State").ToString
        zip = R("Zip").ToString
        country = R("Country").ToString
        name = R("Name").ToString
        phone = R("Phone").ToString
        accountingVendor = R("AccountingVendor").ToString
        accountingCategory = R("AccountingCategory").ToString
        emailAddress = R("EmailAddress").ToString
        ein = R("EIN").ToString
        'bankCompanyType = Val(R("BankCompanyType").ToString)
        'bankAccountType = Val(R("BankAccountType").ToString)
        'bankCurrency = R("BankCurrency").ToString
        'bankFirstName = R("BankFirstName").ToString
        'bankLastName = R("BankLastName").ToString
        'bankAccountNum = R("BankAccountNum").ToString
        'bankRoutingNum = R("BankRoutingNum").ToString
        'bankSwiftBic = R("BankSwiftBic").ToString
        'bankCountry = R("BankCountry").ToString
        categoryID = Val(R("CategoryID").ToString)
        typeID = Val(R("type").ToString)
        triggerID = Val(R("TriggerID").ToString)
        linkedCustomerID = Val(R("linkedCustomerID").ToString)
        tag = R("tag").ToString
        lastTransactionDt = Common.ConvertDate(R("lastTransactionDt"))

        status = eStatus.Existing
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
        Public Property phone As String
        Public Property linkedCustomerID As Integer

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
            Me.linkedCustomerID = Source.linkedCustomerID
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
            linkedCustomerID = Val(Source("linkedCustomerID").ToString)
        End Sub

    End Class
End Class
