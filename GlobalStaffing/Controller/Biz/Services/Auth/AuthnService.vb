Option Strict On
Imports System.Threading.Tasks
Imports System.Windows.Controls
Imports Fido2NetLib
Imports GlobalStaffing.Auth
Imports GlobalStaffing.DbAccess

Namespace Biz.Services.Auth
    Public Class AuthnService
        Inherits BaseService

        Friend Sub AddCredentialToUser(storedCredentials As StoredCredentials)
            Dim pl = ParametersList.Create("id", storedCredentials.Id) _
                .Add("userId", storedCredentials.UserId) _
                .Add("name", storedCredentials.Name) _
                .Add("userHandle", storedCredentials.UserHandle) _
                .Add("rawDescriptor", storedCredentials.RawDescriptor) _
                .Add("signatureCounter", storedCredentials.SignatureCounter) _
                .Add("publicKey", storedCredentials.PublicKey) _
                .Add("credType", storedCredentials.CredType) _
                .Add("aaGuid", storedCredentials.AaGuid.ToString())
            DB.ExecuteNonQuery(CN, "spAddUserCredentials", pl)
        End Sub

        Friend Sub UpdateCredintial(storedCredentials As StoredCredentials)
            Dim pl = ParametersList.Create("id", storedCredentials.Id) _
                .Add("name", storedCredentials.Name)
            DB.ExecuteNonQuery(CN, "spUpdateUserCredentials", pl)
        End Sub

        Friend Sub UpdateCounter(credentialId() As Byte, counter As Integer)
            Dim pl = ParametersList.Create("id", credentialId) _
                .Add("signatureCounter", counter)
            DB.ExecuteNonQuery(CN, "spUpdateUserCredentialsCounter", pl)
        End Sub

        Public Function GetCredentialsByUser(userId As Integer) As List(Of StoredCredentials)
            Dim pl = ParametersList.Create("userId", userId)
            Dim dt = DB.ExecuteDTV2(CN, "spGetUserCredentials", pl)
            Dim res = dt.Select().Select(Function(x) New StoredCredentials(x)).ToList()
            Return res
        End Function

        Public Function GetCredentialById(credentialId As Byte()) As StoredCredentials
            Dim strId = Convert.ToBase64String(credentialId)
            Dim pl = ParametersList.Create("id", strId)
            Dim dt = DB.ExecuteDTV2(CN, "spGetUserCredentials", pl)
            Dim res = dt.Select().Select(Function(x) New StoredCredentials(x)).FirstOrDefault()
            Return res
        End Function

        Public Function IsCredentialIdUniqueToUserAsync(credentialId() As Byte) As Task(Of Boolean)
            Dim creds = GetCredentialById(credentialId)
            Return Task.FromResult(creds Is Nothing)
        End Function
    End Class
End Namespace