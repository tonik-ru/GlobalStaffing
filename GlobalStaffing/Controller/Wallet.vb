<Serializable()>
Public Class Wallet
    Public Property ID As Integer
    Public Property Name As String
    Public Property Address As String
    Public Property PrivateKeyID As String
    Public Property Type As eWalletType

    Public ReadOnly Property TypeName As String
        Get
            Select Case Type
                Case 1 : Return "Checking"
                Case 2 : Return "Saving"
                Case Else : Return "Unknown"
            End Select
        End Get
    End Property
    Public ReadOnly Property DisplayName As String
        Get
            If Name <> "" Then
                Return Name & " (" & Right(Address, 4) & ")"
            Else
                Return Type & " (" & Right(Address, 4) & ")"
            End If
        End Get
    End Property

    Public Overrides Function ToString() As String
        Return Address
    End Function
End Class

Public Enum eWalletType
    None = 0
    Income = 1
    Storage = 2
End Enum
