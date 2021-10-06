Public Class GetRecipientsResult
    Public Property recipients As List(Of Address)
    Public Property qboExists As Boolean
    Public Property hasPublicInvoice As Boolean
    Public Property accountingCompanyPrivate As String
    Public Property accountingCompanyPublic As String
    Public Property accountingVendor As List(Of LookupItem)
    Public Property accountingCategory As List(Of LookupItem)
    Public Property countryList As List(Of LookupItem)
    Public Property stateList As List(Of LookupItem)
    Public Property aggreementTrigger As List(Of LookupItem)
    Public Property addressCategories As List(Of LookupItem)
    Public Property bankCompanyType As List(Of LookupItem)
    Public Property bankAccountType As List(Of LookupItem)
    Public Property bankCurrency As List(Of LookupItem)
    Public Property sendWyreCountries As List(Of LookupItem)
End Class
