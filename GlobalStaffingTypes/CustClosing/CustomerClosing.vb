Option Strict On
Imports GlobalStaffing.Nft

Namespace CustClosing
    Public Class CustomerClosing
        Public Property Id As Integer
        Public Property CreatedByUserId As Integer
        Public Property CustomerId As Integer
        Public Property Dt As DateTime
        Public Property GasStationBalanceFiat As Decimal
        Public Property GasStationTransactionId As Integer?
        Public Property ClosingFinishDt As DateTime?
        Public Property EstimatedWithdrawalFeeFiat As Decimal
        Public Property ConfirmStatus As eCustomerClosingStatus
        Public Property Details As List(Of CustomerClosingDetails) = New List(Of CustomerClosingDetails)()
        Public Property LastError As String

        Public Sub New()

        End Sub

        Public Sub New(r As DataRow)
            Id = r.Field(Of Integer)("Id")
            CreatedByUserId = r.Field(Of Integer)("CreatedByUserId")
            CustomerId = r.Field(Of Integer)("CustomerId")
            Dt = r.Field(Of DateTime)("Dt")
            GasStationBalanceFiat = r.Field(Of Decimal)("GasStationBalanceFiat")
            GasStationTransactionId = r.Field(Of Integer?)("GasStationTransactionId")
            ClosingFinishDt = r.Field(Of DateTime?)("ClosingFinishDt")
            EstimatedWithdrawalFeeFiat = r.Field(Of Decimal)("EstimatedWithdrawalFeeFiat")
            ConfirmStatus = r.Field(Of eCustomerClosingStatus)("ConfirmStatus")

            Details = r.GetChildRows("Details").Select(Function(x) New CustomerClosingDetails(x)).ToList()
            LastError = r.Field(Of String)("LastError")
        End Sub
    End Class

    Public Enum eCustomerClosingStatus
        Cancelled = -1
        Unknown = 0
        Step1 = 1
        Step2 = 2
        Step3 = 3
        Step4 = 4
        Step5 = 5
        Step6 = 6
        Step7 = 7
        Step8 = 8
        Step9 = 9
        Finished = 100
    End Enum
End Namespace