Imports GlobalStaffing

<Serializable()>
Public Class Wallet
    Implements IComparable(Of Wallet)

    Public Property ID As Integer
    Public Property Name As String
    Public Property Address As String
    Public Property PrivateKeyID As String
    Public Property Type As eWalletType
    Public Property InvestAPR As Decimal
    Public Property AutoInvest As Boolean

    Public ReadOnly Property TypeName As String
        Get
            Select Case Type
                Case 1 : Return "Checking"
                Case 2 : Return "Saving"
                Case 3 : Return "Money Market"
                Case Else : Return "Unknown"
            End Select
        End Get
    End Property
    Public ReadOnly Property DisplayName As String
        Get
            If Type = eWalletType.Interest Then
                If Name <> "" Then
                    Return Name
                Else
                    Return TypeName
                End If
            Else
                If Name <> "" Then
                    Return Name & " (" & Right(Address, 4) & ")"
                Else
                    Return TypeName & " (" & Right(Address, 4) & ")"
                End If
            End If
        End Get
    End Property

    Public Overrides Function ToString() As String
        Return Address
    End Function

    Public Function CompareTo(other As Wallet) As Integer Implements IComparable(Of Wallet).CompareTo
        If Me.Type = eWalletType.Income AndAlso other.Type <> eWalletType.Income Then
            Return -1
        ElseIf Me.Type <> eWalletType.Income AndAlso other.Type = eWalletType.Income Then
            Return 1
        ElseIf Me.Type = eWalletType.Interest AndAlso other.Type <> eWalletType.Interest Then
            Return -1
        ElseIf Me.Type <> eWalletType.Interest AndAlso other.Type = eWalletType.Interest Then
            Return 1
        Else
            Return String.Compare(Me.DisplayName, other.DisplayName)
        End If
    End Function
End Class

Public Enum eWalletType
    None = 0
    Income = 1
    Storage = 2
    Interest = 3
End Enum
