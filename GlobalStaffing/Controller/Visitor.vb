<Serializable()>
Public Class Visitor
    Public Sub New()
        IsDirty = True
    End Sub

    Public Property SessionID As String
    Public Property IsDirty As Boolean

    Public Property Customer As Customer
    Public Property CameFrom As String
    Public Property CameTo As String

    Public ReadOnly Property IsLoggedIn As Boolean
        Get
            Return (Customer IsNot Nothing)
        End Get
    End Property
    Public Function Login(Username As String, Password As String) As String
        Dim errorOut As String = ""

        Customer = New Customer() With {.ID = 1, .Coins = New List(Of KeyValuePair(Of String, String)) From {New KeyValuePair(Of String, String)("BTC", "Bitcoin"), New KeyValuePair(Of String, String)("ETH", "Etherium")}}
        Customer.User = New User() With {.ID = 1, .AllowInvoices = True, .AllowProfiles = True, .AllowTransfer = True, .Fname = "nick", .Lname = "soshkin", .SuperUser = True}

        If errorOut = "" Then
            IsDirty = True
            SessionBasket.Visitor = Me
        End If

        Return errorOut
    End Function
End Class
