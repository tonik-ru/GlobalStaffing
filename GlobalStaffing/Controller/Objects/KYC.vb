Imports System.Data.SqlClient
Imports Org.BouncyCastle.Crypto
Imports System.Windows.Controls
Imports PlaidApiClient.Models
Imports SumSub
Imports Spritz.GraphQL

<Serializable>
Public Class KYC
    Public Property ID As Long
    Public Property Status As eKYCStatus 'readonly based on values
    Public Property MasterUserKycID As Long
    Public Property ApplicantID As String
    Public Property SubmittedOn As DateTime 'used as readOnly from database
    Public Property SubmitDate As DateTime 'used as writeOnly from login page
    Public Property CreateDate As DateTime
    Public Property RejectDate As DateTime
    Public Property ApproveDate As DateTime
    Public Property RejectMessage As String
    Public Property RejectRequest As String
    Public Property Dob As DateTime
    Public Property SSN As String
    Public Property SsnID As String
    Public Property CountryCode As String
    Public Property Address1 As String
    Public Property Address2 As String
    Public Property City As String
    Public Property State As String
    Public Property PostalCode As String
    Public Property Occupation As String
    Public Property GrossIncome As Integer
    Public Property IncomeSource As Integer
    Public Property AccountPurpose As String
    Public Property DepositVolume As Integer
    Public Property DepositNumber As Integer
    Public Property WithdrawVolume As Integer
    Public Property WithdrawNumber As Integer
    Public Property BankRoutingNum As String
    Public Property BankAccountNum As String
    Public Property BankAccounType As Integer
    Public Property BankNotes As String
    Public Property ElectronicSignature1 As String
    Public Property ElectronicSignature2 As String
    Public Property LegalName As String
    Public Property CompanyType As Integer
    Public Property TaxID As String
    Public Property Website As String
    Public Property BusinessDate As DateTime
    Public Property PublicBusiness As Integer
    Public Property BeneficialOwners As New List(Of String)
    Public Property OperatingAddress As String
    Public Property Documents As New List(Of KYCdoc)
    Public Property IsDocumentsLoaded As Boolean
    Public Property CustomerLookup As New Dictionary(Of Integer, KYCcustomer)

    Public Property FirstName As String
    Public Property LastName As String
    Public Property EmailAddress As String
    Public Property Mobile As String
    Public Property MobileCountryCode As String
    Public Property EmailVerified As Integer
    Public Property MobileVerified As Integer

    Public Property UserID As Integer
    Public Property CustomerID As Integer
    Public Property BusinessAccountType As Integer

    Public Property EmailVerificationCode As String
    Public Property MobileVerificationCode As String
    Public Property VerificationDate As DateTime

    Public Property BalanceSet As Boolean
    Public Property Balance As Decimal
    Public Property Total As Decimal
    Public Property Total30 As Decimal
    Public Property RiskScore As Integer

    Public Property themeURL As String
    Public Property activeCustomerID As Integer
    Public Property activeCustomerName As String

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        Me.ID = R("id")
        Me.MasterUserKycID = Common.ConvertLong(R("masterUserKycID"))
        Me.ApplicantID = R("ApplicantID").ToString
        Me.CreateDate = Common.ConvertDate(R("createDate"))
        Me.SubmittedOn = Common.ConvertDate(R("submitDate"))
        Me.RejectDate = Common.ConvertDate(R("rejectDate"))
        Me.ApproveDate = Common.ConvertDate(R("ApproveDate"))
        Me.RejectMessage = Common.ConvertString(R("RejectMessage"))
        Me.RejectRequest = Common.ConvertString(R("RejectRequest"))
        If SubmittedOn > #1/1/2000# AndAlso ApproveDate > SubmittedOn Then
            Status = eKYCStatus.Approved
        ElseIf SubmittedOn > #1/1/2000# AndAlso RejectDate > SubmitDate Then
            Status = eKYCStatus.Rejected
        ElseIf SubmittedOn > #1/1/2000# Then
            Status = eKYCStatus.Pending
        Else
            Status = eKYCStatus.None
        End If
        Me.Dob = Common.ConvertDate(R("Dob"))
        Me.SSN = Common.ConvertString(R("ssn"))
        Me.SsnID = Common.ConvertString(R("SsnID"))
        Me.CountryCode = Common.ConvertString(R("CountryCode"))
        Me.Address1 = Common.ConvertString(R("Address1"))
        Me.Address2 = Common.ConvertString(R("Address2"))
        Me.City = Common.ConvertString(R("city"))
        Me.State = Common.ConvertString(R("State"))
        Me.PostalCode = Common.ConvertString(R("PostalCode"))
        Me.Occupation = Common.ConvertString(R("occupation"))
        Me.GrossIncome = Common.ConvertNumeric(R("grossIncome"))
        Me.IncomeSource = Common.ConvertNumeric(R("IncomeSource"))
        Me.AccountPurpose = Common.ConvertString(R("accountPurpose"))
        Me.DepositVolume = Common.ConvertInteger(R("DepositVolume"))
        Me.DepositNumber = Common.ConvertInteger(R("DepositNumber"))
        Me.WithdrawVolume = Common.ConvertInteger(R("WithdrawVolume"))
        Me.WithdrawNumber = Common.ConvertInteger(R("withdrawNumber"))
        Me.BankRoutingNum = Common.ConvertString(R("BankRoutingNum"))
        Me.BankAccountNum = Common.ConvertString(R("BankAccountNum"))
        Me.BankAccounType = Common.ConvertInteger(R("BankAccounType"))
        Me.BankNotes = Common.ConvertString(R("BankNotes"))
        Me.ElectronicSignature1 = Common.ConvertString(R("ElectronicSignature1"))
        Me.ElectronicSignature2 = Common.ConvertString(R("ElectronicSignature2"))
        Me.LegalName = Common.ConvertString(R("LegalName"))
        Me.CompanyType = Common.ConvertInteger(R("CompanyType"))
        Me.TaxID = Common.ConvertString(R("TaxID"))
        Me.Website = Common.ConvertString(R("Website"))
        Me.BusinessDate = Common.ConvertDate(R("BusinessDate"))
        Me.PublicBusiness = Common.ConvertInteger(R("PublicBusiness"))
        BeneficialOwners = Split(Common.ConvertString(R("beneficialOwners")), ",").ToList
        Me.OperatingAddress = R("OperatingAddress").ToString
        Documents = R.GetChildRows("Docs").Select(Function(x) New KYCdoc(x)).ToList
        IsDocumentsLoaded = Documents.Count > 0 AndAlso Documents(0).IsImageLoaded

        If R.Table.DataSet.Tables.Contains("WhiteListRules") Then
            Dim dtRules = R.Table.DataSet.Tables("WhiteListRules")

            CustomerLookup = R.Table.DataSet.Tables("CustomerLookup").Select.ToDictionary(
                                            Function(x) CInt(x("id")),
                                            Function(y)
                                                Dim k = New KYCcustomer With
                                                    {.id = CInt(y("id")),
                                                     .name = y("name").ToString,
                                                     .activeStatus = y("activeStatus"),
                                                     .tierID = y("tierID")}

                                                If y.Table.Columns.Contains("balance") Then
                                                    k.balance = Common.ConvertDecimal(y("balance"))
                                                    k.total = Common.ConvertDecimal(y("total"))
                                                    k.total30 = Common.ConvertDecimal(y("total30"))
                                                End If

                                                k.WhiteListRules = dtRules.Select("customerID = " & Me.CustomerID).
                                                                    Select(Function(x) New DataItem() With {.ID = x("ruleID"),
                                                                                         .Value = x("whitelistDate")}).ToList

                                                Return k
                                            End Function)
            Me.BalanceSet = True
        End If

        Me.UserID = R("userID")
        Me.CustomerID = Common.ConvertInteger(R("customerID"))
        Me.BusinessAccountType = Common.ConvertInteger(R("businessAccountType"))
        Me.FirstName = R("fname").ToString
        Me.LastName = R("lname").ToString
        Me.EmailAddress = R("emailAddress").ToString
        Me.Mobile = R("phoneMobile").ToString
        Me.MobileCountryCode = R("phoneMobileCountryCode").ToString
        Me.EmailVerified = Common.ConvertInteger(R("emailAddressVerified"))
        Me.MobileVerified = Common.ConvertInteger(R("phoneMobileVerified"))

        If R.Table.Columns.Contains("riskScore") Then
            Me.RiskScore = Common.ConvertInteger(R("riskScore"))

            Me.BalanceSet = True
            Me.Balance = Common.ConvertDecimal(R("balance"))
            Me.Total = Common.ConvertDecimal(R("total"))
            Me.Total30 = Common.ConvertDecimal(R("total30"))
        End If

        Me.themeURL = Common.ConvertString(R("themeURL"))
        Me.activeCustomerID = Common.ConvertInteger(R("activeCustomerID"))
        Me.activeCustomerName = Common.ConvertString(R("activeCustomerName"))
    End Sub

    Public Sub Save(CN As SqlConnection, Optional lockUser As Integer = -1, Optional lockCustomer As Customer.eActiveStatus = Customer.eActiveStatus.None)
        If Dob < #1/1/1911# OrElse Dob.AddYears(18) > Today Then
            Throw New Exception("DOB is required")
        End If

        Dim params As New List(Of SqlParameter)
        params.Add(New SqlParameter("@id", ID))
        params.Add(New SqlParameter("@userID", UserID))
        If CustomerID > 0 Then params.Add(New SqlParameter("@customerID", CustomerID))
        If RejectDate > DateTime.MinValue Then params.Add(New SqlParameter("@rejectDate", ID))
        If ApproveDate > DateTime.MinValue Then params.Add(New SqlParameter("@approveDate", ApproveDate))
        If ApplicantID <> "" Then params.Add(New SqlParameter("@ApplicantID", ApplicantID))
        If SubmitDate > DateTime.MinValue Then params.Add(New SqlParameter("@submitDate", SubmitDate))
        params.Add(New SqlParameter("@rejectMessage", RejectMessage))
        params.Add(New SqlParameter("@RejectRequest", RejectRequest))
        If Dob > #1/1/1900# Then params.Add(New SqlParameter("@dob", Dob))
        If SSN <> "" Then params.Add(New SqlParameter("@ssn", SSN))
        If SsnID <> "" Then params.Add(New SqlParameter("@ssnID", SsnID))
        If CountryCode <> "" Then params.Add(New SqlParameter("@countryCode", CountryCode))
        If Address1 <> "" Then params.Add(New SqlParameter("@address1", Address1))
        If Address2 <> "" Then params.Add(New SqlParameter("@address2", Address2))
        If City <> "" Then params.Add(New SqlParameter("@city", City))
        If State <> "" Then params.Add(New SqlParameter("@state", State))
        If PostalCode <> "" Then params.Add(New SqlParameter("@postalCode", PostalCode))
        If Occupation <> "" Then params.Add(New SqlParameter("@occupation", Occupation))
        If GrossIncome <> 0 Then params.Add(New SqlParameter("@grossIncome", GrossIncome))
        If IncomeSource <> 0 Then params.Add(New SqlParameter("@IncomeSource", IncomeSource))
        If AccountPurpose <> "" Then params.Add(New SqlParameter("@accountPurpose", AccountPurpose))
        If DepositVolume <> 0 Then params.Add(New SqlParameter("@DepositVolume", DepositVolume))
        If DepositNumber <> 0 Then params.Add(New SqlParameter("@DepositNumber", DepositNumber))
        If WithdrawVolume <> 0 Then params.Add(New SqlParameter("@WithdrawVolume", WithdrawVolume))
        If WithdrawNumber <> 0 Then params.Add(New SqlParameter("@withdrawNumber", WithdrawNumber))
        If BankRoutingNum <> "" Then params.Add(New SqlParameter("@bankRoutingNum", BankRoutingNum))
        If BankAccountNum <> "" Then params.Add(New SqlParameter("@bankAccountNum", BankAccountNum))
        If BankAccounType <> 0 Then params.Add(New SqlParameter("@bankAccounType", BankAccounType))
        If BankNotes <> "" Then params.Add(New SqlParameter("@bankNotes", BankNotes))
        If ElectronicSignature1 <> "" Then params.Add(New SqlParameter("@electronicSignature1", ElectronicSignature1))
        If ElectronicSignature2 <> "" Then params.Add(New SqlParameter("@electronicSignature2", ElectronicSignature2))
        If LegalName <> "" Then params.Add(New SqlParameter("@legalName", LegalName))
        If CompanyType <> 0 Then params.Add(New SqlParameter("@companyType", CompanyType))
        If TaxID <> "" Then params.Add(New SqlParameter("@taxID", TaxID))
        If Website <> "" Then params.Add(New SqlParameter("@website", Website))
        If BusinessDate > DateTime.MinValue Then params.Add(New SqlParameter("@businessDate", BusinessDate))
        If PublicBusiness <> 0 Then params.Add(New SqlParameter("@publicBusiness", PublicBusiness))
        If BeneficialOwners IsNot Nothing AndAlso BeneficialOwners.Count > 0 Then params.Add(New SqlParameter("@beneficialOwners", Join(BeneficialOwners.ToArray, ",")))
        If OperatingAddress <> "" Then params.Add(New SqlParameter("@OperatingAddress", OperatingAddress))

        If Me.themeURL <> "" Then params.Add(New SqlParameter("@activeThemeID", themeURL))
        If Me.activeCustomerID > 0 Then params.Add(New SqlParameter("@activeCustomerID", activeCustomerID))

        params.Add(New SqlParameter("@userLockFlag", lockUser))
        params.Add(New SqlParameter("@customerLockFlag", lockCustomer))


        Dim DT As DataTable = DB.ExecuteDT(CN, "spSaveKYC", params.ToArray)
        ID = DT.Rows(0).Item("id")

        For Each Doc As KYCdoc In Documents
            Doc.Save(CN, ID, False)
        Next
    End Sub

    Public Function Name() As String
        If FirstName <> "" AndAlso LastName <> "" Then
            Return FirstName & " " & LastName
        ElseIf EmailAddress <> "" Then
            Return EmailAddress
        ElseIf FirstName <> "" Then
            Return FirstName & " *"
        ElseIf LastName <> "" Then
            Return LastName & " *"
        Else
            Return "n/a"
        End If
    End Function

    Public ReadOnly Property IncomeSourceText As String
        Get
            Select Case IncomeSource
                Case 1 : Return "Salary/Earnings"
                Case 2 : Return "Personal Savings"
                Case 3 : Return "Pensions"
                Case 4 : Return "Inheritance"
                Case 5 : Return "Investment"
                Case 6 : Return "Other"
                Case Else : Return "missing"
            End Select
        End Get
    End Property
    Public ReadOnly Property AccountPurposeText As String
        Get
            Select Case AccountPurpose
                Case 1 : Return "Long-term savings"
                Case 2 : Return "Short-term savings"
                Case 3 : Return "Retirement Investments"
                Case 4 : Return "Short-term Investments"
                Case 5 : Return "Long-term Investments"
                Case 6 : Return "Coin Exchange"
                Case 7 : Return "Trading"
                Case Else : Return "missing"
            End Select
        End Get
    End Property
    Public ReadOnly Property DepositNumberText As String
        Get
            Select Case DepositNumber
                Case 1 : Return "0-2"
                Case 2 : Return "3-5"
                Case 3 : Return "6-10"
                Case 4 : Return "11-20"
                Case 5 : Return "21-30"
                Case 6 : Return "31+"
                Case Else : Return "missing"
            End Select
        End Get
    End Property
    Public ReadOnly Property DepositVolumeText As String
        Get
            Select Case DepositVolume
                Case 1 : Return "$0 - $100"
                Case 2 : Return "$100 - $500"
                Case 3 : Return "$500 - $1,000"
                Case 4 : Return "$1,000 - $5,000"
                Case 5 : Return "$5,000 - $10,000"
                Case 6 : Return "$10,000 - $30,000"
                Case 7 : Return "$30,000 - $50,000"
                Case 8 : Return "$50,000+"
                Case Else : Return "missing"
            End Select
        End Get
    End Property
    Public ReadOnly Property WithdrawNumberText As String
        Get
            Select Case WithdrawNumber
                Case 1 : Return "0-2"
                Case 2 : Return "3-5"
                Case 3 : Return "6-10"
                Case 4 : Return "11-20"
                Case 5 : Return "21-30"
                Case 6 : Return "31+"
                Case Else : Return "missing"
            End Select
        End Get
    End Property
    Public ReadOnly Property WithdrawVolumeText As String
        Get
            Select Case WithdrawVolume
                Case 1 : Return "$0 - $100"
                Case 2 : Return "$100 - $500"
                Case 3 : Return "$500 - $1,000"
                Case 4 : Return "$1,000 - $5,000"
                Case 5 : Return "$5,000 - $10,000"
                Case 6 : Return "$10,000 - $30,000"
                Case 7 : Return "$30,000 - $50,000"
                Case 8 : Return "$50,000+"
                Case Else : Return "missing"
            End Select
        End Get
    End Property
    Public ReadOnly Property CompanyTypeText As String
        Get
            Select Case CompanyType
                Case 1 : Return "General Partnership"
                Case 2 : Return "For-profit Corporation (Inc)"
                Case 3 : Return "Limited Company"
                Case 4 : Return "Limited Liability Company (LLC)"
                Case 5 : Return "Limited Liability Partnership (LLP)"
                Case 6 : Return "Limited Partnership (LP)"
                Case 7 : Return "Non-profit Corporation"
                Case 8 : Return "Sole Proprietorship"
                Case 9 : Return "Other"
                Case Else : Return "missing"
            End Select
        End Get
    End Property

    Public Sub GenerateVerificationCode(AllowLetters As Boolean)
        Me.EmailVerificationCode = RandomCode(AllowLetters)
        Me.MobileVerificationCode = RandomCode(AllowLetters)
        Me.VerificationDate = Now
    End Sub

    Public Shared Function RandomCode(AllowLetters As Boolean) As String
        Dim R As Random = New Random(Now.Millisecond)

        Dim i As Integer

        Dim LetterCode As Integer = 0
        Dim code As String = ""

        For i = 1 To 7
            If AllowLetters AndAlso R.Next(1, 3) = 1 Then
                LetterCode = Math.Min(R.Next(65, 91), 90)
            Else
                LetterCode = Math.Min(R.Next(48, 58), 57)
            End If

            If code <> "" Then
                If Asc(Right(code, 1)) = LetterCode OrElse Chr(LetterCode) = "O" Then
                    i = i - 1
                Else
                    code &= Chr(LetterCode)
                End If
            Else
                code = Chr(LetterCode)
            End If
        Next
        Threading.Thread.Sleep(2)  'make sure random seed is different if called multiple times
        Return code

    End Function
End Class

Enum eKYCMode As Integer
    None = 0
    User = 1
    Customer = 2
End Enum

Public Enum eKYCStatus As Integer
    None = 0
    Pending = 1
    Approved = 2
    Rejected = 3
    Reset = 4 'write only to reset status
End Enum

Public Class kycView1
    Public Property status As eKYCStatus
    Public Property id As Integer
    Public Property userID As Integer
    Public Property customerID As Integer
    Public Property countryCode As String
    Public Property createDate As DateTime
    Public Property FirstName As String
    Public Property LastName As String
    Public Property company As String
    Public Property startDate As DateTime
    Public Property Balance As Decimal
    Public Property Total As Decimal
    Public Property Total30 As Decimal
    Public Property RiskScore As Integer
    Public Property SubmittedOn As DateTime
    Public Property ApproveDate As DateTime
    Public Property RejectDate As DateTime
    Public Property SubmitDate As DateTime
    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        Me.id = R("id")
        Me.userID = R("userID")
        Me.customerID = Common.ConvertInteger(R("customerID"))
        Me.createDate = Common.ConvertDate(R("createDate"))
        Me.SubmittedOn = Common.ConvertDate(R("submitDate"))
        Me.RejectDate = Common.ConvertDate(R("rejectDate"))
        Me.ApproveDate = Common.ConvertDate(R("ApproveDate"))
        Me.countryCode = Common.ConvertString(R("CountryCode"))
        Me.FirstName = R("fname").ToString
        Me.LastName = R("lname").ToString
        Me.startDate = Common.ConvertDate(R("startDate"))

        Me.RiskScore = Common.ConvertInteger(R("riskScore"))
        Me.Balance = Common.ConvertDecimal(R("balance"))
        Me.Total = Common.ConvertDecimal(R("total"))
        Me.Total30 = Common.ConvertDecimal(R("total30"))

        If SubmittedOn > #1/1/2000# AndAlso ApproveDate > SubmittedOn Then
            status = eKYCStatus.Approved
        ElseIf SubmittedOn > #1/1/2000# AndAlso RejectDate > SubmitDate Then
            status = eKYCStatus.Rejected
        ElseIf SubmittedOn > #1/1/2000# Then
            status = eKYCStatus.Pending
        Else
            status = eKYCStatus.None
        End If

        company = R("legalname").ToString
        If company = "" Then
            Dim U As User = SessionBasket.CurrentVisitor.User
            If U.SuperUser Then
                company = R("name")
            Else
                company = "--"
            End If
        End If
    End Sub
End Class

Public Class kycViewFull
    Public Property kycMode As String
    Public Property status As eKYCStatus
    Public Property sumSubFlow As String
    Public Property sumSubToken As String
    Public Property sumSubURL As String

    Public Property newssn As String 'writeOnly

    Public Property id As Long
    Public Property applicantID As String
    Public Property applicant As kycApplicant
    Public Property createDate As DateTime
    Public Property rejectDate As DateTime
    Public Property approveDate As DateTime
    Public Property rejectMessage As String
    Public Property rejectRequest As String
    Public Property dob As DateTime
    Public Property ssn As String
    Public Property countryCode As String
    Public Property address1 As String
    Public Property address2 As String
    Public Property city As String
    Public Property state As String
    Public Property postalCode As String
    Public Property occupation As String
    Public Property grossIncome As Integer
    Public Property incomeSource As Integer
    Public Property accountPurpose As String
    Public Property depositVolume As Integer
    Public Property depositNumber As Integer
    Public Property withdrawVolume As Integer
    Public Property withdrawNumber As Integer
    Public Property bankRoutingNum As String
    Public Property bankAccountNum As String
    Public Property bankAccounType As Integer
    Public Property bankNotes As String
    Public Property electronicSignature1 As String
    Public Property electronicSignature2 As String
    Public Property legalName As String
    Public Property companyType As Integer
    Public Property taxID As String
    Public Property website As String
    Public Property businessDate As DateTime
    Public Property publicBusiness As Integer
    Public Property beneficialOwners As New List(Of String)
    Public Property operatingAddress As String
    Public Property whiteListRules As New List(Of DataItem)
    Public Property documents As List(Of kycDocView)

    Public Property firstName As String
    Public Property lastName As String
    Public Property emailAddress As String
    Public Property mobile As String
    Public Property mobileCountryCode As String
    Public Property emailVerified As Integer
    Public Property mobileVerified As Integer

    Public Property userID As Integer
    Public Property customerID As Integer
    Public Property customerName As String
    Public Property businessAccountType As Integer
    Public Property customerLookup As List(Of KYCcustomer)

    Public Sub New()
    End Sub

    Public Sub New(kyc As KYC, PersonalData As Boolean, loadDocuments As Boolean)
        Me.id = kyc.ID
        Me.status = kyc.Status
        Me.applicantID = kyc.ApplicantID
        Me.createDate = kyc.CreateDate
        Me.rejectDate = kyc.RejectDate
        Me.approveDate = kyc.ApproveDate
        Me.rejectMessage = kyc.RejectMessage
        Me.rejectRequest = kyc.RejectRequest
        If PersonalData Then
            Me.dob = kyc.Dob
            Me.ssn = kyc.SSN
            Me.address1 = kyc.Address1
            Me.address2 = kyc.Address2
            Me.city = kyc.City
        End If
        Me.countryCode = kyc.CountryCode
        Me.state = kyc.State
        Me.postalCode = kyc.PostalCode
        If PersonalData Then
            Me.occupation = kyc.Occupation
            Me.grossIncome = kyc.GrossIncome
            Me.incomeSource = kyc.IncomeSource
            Me.accountPurpose = kyc.AccountPurpose
            Me.depositVolume = kyc.DepositVolume
            Me.depositNumber = kyc.DepositNumber
            Me.withdrawVolume = kyc.WithdrawVolume
            Me.withdrawNumber = kyc.WithdrawNumber
            Me.bankRoutingNum = kyc.BankRoutingNum
            Me.bankAccountNum = kyc.BankAccountNum
            Me.bankAccounType = kyc.BankAccounType
            Me.bankNotes = kyc.BankNotes
            Me.electronicSignature1 = kyc.ElectronicSignature1
            Me.electronicSignature2 = kyc.ElectronicSignature2
            Me.legalName = kyc.LegalName
            Me.companyType = kyc.CompanyType
            Me.taxID = kyc.TaxID
            Me.businessDate = kyc.BusinessDate
            Me.publicBusiness = kyc.PublicBusiness
            Me.beneficialOwners = kyc.BeneficialOwners
            Me.operatingAddress = kyc.OperatingAddress
            Me.businessAccountType = kyc.BusinessAccountType
        End If
        Me.website = kyc.Website
        Me.documents = kyc.Documents.Select(Function(x)
                                                Dim out = New kycDocView With {
                                                    .ID = x.ID,
                                                    .typeID = x.typeID,
                                                    .Filename = x.Filename,
                                                    .Verified = x.Verified}

                                                If loadDocuments AndAlso PersonalData Then
                                                    out.imgData = Convert.ToBase64String(x.GetImage)
                                                End If

                                                Return out
                                            End Function).ToList

        Me.userID = kyc.UserID
        If kyc.CustomerID > 0 Then
            Me.customerID = kyc.CustomerID
            Me.customerName = kyc.CustomerLookup(customerID).name
        Else
            Me.customerLookup = kyc.CustomerLookup.Values.ToList
        End If
        Me.firstName = kyc.FirstName
        Me.lastName = kyc.LastName
        If PersonalData Then
            Me.emailAddress = kyc.EmailAddress
            Me.mobile = kyc.Mobile
        Else
            Me.emailAddress = Regex.Replace(kyc.EmailAddress, "(?!^).(?=[^@]+@)", "*")
            Me.mobile = Left(kyc.Mobile, 2) & String.Concat(Enumerable.Repeat("*", Len(kyc.Mobile) - 4)) & Right(kyc.Mobile, 2)
        End If
        Me.mobileCountryCode = kyc.MobileCountryCode
        Me.emailVerified = kyc.EmailVerified
        Me.mobileVerified = kyc.MobileVerified
    End Sub

    Public Function GetKYC() As KYC
        Dim out As New KYC
        Dim savedKYC As KYC = SessionBasket.KYC(Me.id)

        out.ID = Me.id
        out.ApplicantID = Me.applicantID
        out.CreateDate = Me.createDate
        out.RejectDate = Me.rejectDate
        out.ApproveDate = Me.approveDate
        out.RejectMessage = Me.rejectMessage
        out.RejectRequest = Me.rejectRequest
        out.Dob = Me.dob
        out.SSN = Me.ssn
        out.CountryCode = Me.countryCode
        out.Address1 = Me.address1
        out.Address2 = Me.address2
        out.City = Me.city
        out.State = Me.state
        out.PostalCode = Me.postalCode
        out.Occupation = Me.occupation
        out.GrossIncome = Me.grossIncome
        out.IncomeSource = Me.incomeSource
        out.AccountPurpose = Me.accountPurpose
        out.DepositVolume = Me.depositVolume
        out.DepositNumber = Me.depositNumber
        out.WithdrawVolume = Me.withdrawVolume
        out.WithdrawNumber = Me.withdrawNumber
        out.BankRoutingNum = Me.bankRoutingNum
        out.BankAccountNum = Me.bankAccountNum
        out.BankAccounType = Me.bankAccounType
        out.BankNotes = Me.bankNotes
        out.ElectronicSignature1 = Me.electronicSignature1
        out.ElectronicSignature2 = Me.electronicSignature2
        out.LegalName = Me.legalName
        out.CompanyType = Me.companyType
        out.TaxID = Me.taxID
        out.Website = Me.website
        out.BusinessDate = Me.businessDate
        out.PublicBusiness = Me.publicBusiness
        out.BeneficialOwners = Me.beneficialOwners
        out.OperatingAddress = Me.operatingAddress
        out.Documents = Me.documents.Select(Function(x) New KYCdoc With {.ID = Common.ConvertInteger(x.ID), .typeID = Common.ConvertInteger(x.typeID), .Filename = x.Filename, .Verified = Common.ConvertBoolean(x.Verified)}).ToList

        out.UserID = Me.userID
        out.CustomerID = Me.customerID
        out.BusinessAccountType = Me.businessAccountType
        out.FirstName = Me.firstName
        out.LastName = Me.lastName
        out.EmailAddress = Me.emailAddress
        out.Mobile = Me.mobile
        out.MobileCountryCode = Me.mobileCountryCode
        out.EmailVerified = Me.emailVerified
        out.MobileVerified = Me.mobileVerified

        If String.IsNullOrEmpty(Me.newssn) = False AndAlso Me.newssn.Length > 8 AndAlso String.IsNullOrEmpty(savedKYC.SsnID) Then
            Dim vault As New VaultClient.DataManager(Nothing) With {
                .AccessKey = ConfigurationManager.AppSettings.Item("VaultKey"),
                .Username = ConfigurationManager.AppSettings.Item("VaultUsername"),
                .Password = ConfigurationManager.AppSettings.Item("VaultPassword")}

            Dim temp As VaultClient.IStorageKey = vault.AddString(Me.newssn)
            out.SsnID = temp.EncodedKey
            out.SSN = "**** " & Right(Me.newssn, 4)
        End If

        Return out
    End Function
End Class

Public Class kycDocView
    Public Property ID As Integer
    Public Property typeID As KYCdoc.eType
    Public Property Filename As String
    Public imgData As String
    Public Property Verified As Boolean
End Class

Public Class kycApplicant
    Public Property reviewStatus As String
    Public Property reviewDate As DateTime
    Public Property reviewType As String
    Public Property riskScore As String
    Public Property riskLevel As String
    Public Property riskCheckDate As DateTime
    Public Property riskitems As List(Of LookupItem)
    Public Property documents As New List(Of ApplicantDoc)
    Public Sub New()
    End Sub

    Public Sub New(applicantID As String, sumSubClient As SumSub.SumSubClient, PersonalData As Boolean)
        Dim applicant As SumSub.Models.Applicant = Nothing
        Dim docs As SumSub.Models.RequiredIdDocsStatus = Nothing

        Try
            docs = sumSubClient.GetApplicantStatus(applicantID)
            If docs IsNot Nothing AndAlso ((docs.SELFIE IsNot Nothing AndAlso docs.SELFIE.imageIds.Count > 0) OrElse (docs.IDENTITY IsNot Nothing AndAlso docs.IDENTITY.imageIds.Count > 0)) Then
                applicant = sumSubClient.GetApplicantData(applicantID)
            End If
        Catch ex As Exception
            Debug.Print("applicant not found")
        End Try

        If applicant Is Nothing Then
            Return
        End If


        Try
            Me.reviewStatus = applicant.Review.ReviewResult.ReviewAnswer.ToLower
        Catch ex As Exception
            Me.reviewStatus = "unknown"
        End Try
        Me.reviewDate = applicant.Review.CreateDate
        Me.reviewType = If(applicant.Review.AutoChecked, "Auto", "Manual")



        If applicant.ApplicantRiskLevel IsNot Nothing AndAlso applicant.ApplicantRiskLevel.RiskScoreInfo IsNot Nothing Then
            Me.riskScore = applicant.ApplicantRiskLevel.RiskScoreInfo.Answer.ToLower
            Me.riskLevel = applicant.ApplicantRiskLevel.RiskLevel
            Me.riskCheckDate = applicant.ApplicantRiskLevel.RiskScoreInfo.ModifiedAt.ToShortDateString()
            Me.riskitems = applicant.ApplicantRiskLevel.RiskScoreInfo.RiskScoreItems.Select(Function(x)
                                                                                                Dim statusLight As String = "yellow"
                                                                                                If x.Answer.ToLower = "green" Then
                                                                                                    statusLight = "green"
                                                                                                End If
                                                                                                Return New LookupItem With {.ID = x.Category, .Value = statusLight}
                                                                                            End Function).ToList
        End If

        If PersonalData Then
            For Each item In docs.AllDocs
                For Each id In item.Value.imageIds
                    Dim result = item.Value.imageReviewResults(id)
                    Dim img = sumSubClient.GettingDocumentImages(applicant.InspectionId, id)

                    Me.documents.Add(New ApplicantDoc With {
                                        .id = item.Key,
                                        .mime = img.Mime,
                                        .content = img.Content,
                                        .reviewAnswer = result.ReviewAnswer.ToLower,
                                        .country = item.Value.country,
                                        .type = item.Value.idDocType.ToUpper,
                                        .rejectLabels = If(result.RejectLabels IsNot Nothing, result.RejectLabels.Select(Function(x) x).ToList, New List(Of String))
                                  })
                Next
            Next
        End If
    End Sub

    Public Class ApplicantDoc
        Public Property id As String
        Public Property reviewAnswer As String
        Public Property mime As String
        Public Property content As String
        Public Property type As String
        Public Property country As String
        Public Property rejectLabels As List(Of String)
    End Class
End Class