Namespace Auth
    Public Class StoredCredentials
        Public Property Id As String
        Public Property UserId As Integer
        Public Property Name As String
        Public Property PublicKey As String
        Public Property UserHandle As String
        Public Property SignatureCounter As Integer
        Public Property CredType As String
        Public Property RegDate As DateTime
        Public Property AaGuid As Guid
        Public Property RawDescriptor As String
        Public Property LastUsed As DateTime

        Public Sub New()

        End Sub

        Public Sub New(r As DataRow)
            Id = r.Field(Of String)("id")
            UserId = r.Field(Of Integer)("UserId")
            Name = r.Field(Of String)("name")
            PublicKey = r.Field(Of String)("PublicKey")
            UserHandle = r.Field(Of String)("UserHandle")
            CredType = r.Field(Of String)("CredType")
            RegDate = r.Field(Of DateTime)("RegDate")
            AaGuid = Guid.Parse(r.Field(Of String)("AaGuid"))
            RawDescriptor = r.Field(Of String)("RawDescriptor")
            LastUsed = r.Field(Of DateTime)("LastUsed")
        End Sub
    End Class
End Namespace