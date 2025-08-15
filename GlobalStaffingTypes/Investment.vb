Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Runtime.CompilerServices
Imports System.Threading.Tasks

Public Class Investment

    Public Property ID As Integer

    Public Property CustomerID As Integer
    Public Property TransactionID As Integer

    Public Property AppID As Integer

    Public Property ProviderID As Integer

    Public Property OfferID As Integer

    Public Property ProviderAccountID As String

    Public Property CreateDate As Date

    Public Property CreateBy As Integer

    Public Property Status As eStatus

    Public Property ExpectedTransactionsCount As Integer

    Public Sub New()

    End Sub

    Public Sub New(R As DataRow)
        Init(R)
    End Sub

    Public Sub Init(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        CustomerID = GlobalStaffing.Common.ConvertInteger(R("customerID"))
        TransactionID = GlobalStaffing.Common.ConvertInteger(R("transactionID"))
        AppID = GlobalStaffing.Common.ConvertInteger(R("appID"))
        ProviderID = GlobalStaffing.Common.ConvertInteger(R("providerID"))
        OfferID = GlobalStaffing.Common.ConvertInteger(R("offerID"))
        ProviderAccountID = GlobalStaffing.Common.ConvertString(R("providerAccountID"))
        CreateDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
        CreateBy = GlobalStaffing.Common.ConvertInteger(R("createBy"))
        Status = GlobalStaffing.Common.ConvertInteger(R("status"))
        ExpectedTransactionsCount = GlobalStaffing.Common.ConvertInteger(R("expectedTx"))
    End Sub

    Public Enum eStatus
        None = 0
        NotInvested = 1
        Invested = 2
        Closed = 3
    End Enum
End Class
