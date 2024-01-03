Imports Fido2NetLib
Imports Fido2NetLib.Fido2
Imports Fido2NetLib.Objects
Imports GlobalStaffing.Auth
Imports Soss.Client
Imports System.Net.Http
Imports System.Net.PeerToPeer.Collaboration
Imports GlobalStaffing.Core.CacheManager.CacheExtensions

Public Class Biometrics
    Private Shared _jsCache As NamedCache

    Shared Sub New()
        _jsCache = Biz.Services.ServiceFactory.GetJsonCache()
    End Sub

    Private Shared Function GetFido2() As IFido2
        Dim u1 = SessionBasket.RequestURL()
        Dim u2 = New Uri(u1, "/")
        Dim _fido2 = New Fido2(New Fido2Configuration With {
            .ServerDomain = u1.Host,
            .Origin = u2.ToString()
        })
        Return _fido2
    End Function

    Public Shared Function MakeCredentialOptions(input As MakeCredentialOptionsInput) As CredentialCreateOptions
        Dim authnSvc = Biz.Services.ServiceFactory.GetAuthnService()
        Dim activeUser = SessionBasket.CurrentVisitor.User
        Dim idBytes = BitConverter.GetBytes(activeUser.ID)
        Array.Reverse(idBytes)

        Dim user = New Fido2NetLib.Fido2User With {.Id = idBytes, .Name = activeUser.Username, .DisplayName = activeUser.Username}

        ' 2. Get user existing keys by username
        Dim existingKeys = authnSvc.GetCredentialsByUser(activeUser.ID).Select(Function(x) Newtonsoft.Json.JsonConvert.DeserializeObject(Of PublicKeyCredentialDescriptor)(x.RawDescriptor)).ToList()

        ' 3. Create options
        Dim authenticatorSelection = New Fido2NetLib.AuthenticatorSelection With {
            .RequireResidentKey = True,
            .UserVerification = input.UserVerification.ToEnum(Of UserVerificationRequirement)()
        }

        If Not String.IsNullOrEmpty(input.AuthType) Then
            authenticatorSelection.AuthenticatorAttachment = input.AuthType.ToEnum(Of AuthenticatorAttachment)()
        End If

        Dim exts = New AuthenticationExtensionsClientInputs() With {
            .Extensions = True,
            .UserVerificationIndex = True,
            .Location = True,
            .UserVerificationMethod = True,
            .BiometricAuthenticatorPerformanceBounds = New AuthenticatorBiometricPerfBounds With {
                .FAR = Single.MaxValue,
                .FRR = Single.MaxValue
            }
        }

        Dim fido2 = GetFido2()
        Dim options = fido2.RequestNewCredential(user, existingKeys, authenticatorSelection, input.AttType.ToEnum(Of AttestationConveyancePreference)(), exts)

        ' 4. Temporarily store options, session/in-memory cache/redis/db
        _jsCache.Insert($"MCO_{SessionBasket.CurrentSessionID}", options.ToJson(), New CreatePolicy(15), True, False)

        ' 5. return options to client
        Return options
    End Function

    Public Shared Function MakeCredential(input As MakeCredentialInput) As CredentialMakeResult
        Dim authnSvc = Biz.Services.ServiceFactory.GetAuthnService()
        Dim fido2 = GetFido2()
        Dim attestationResponse As AuthenticatorAttestationRawResponse = input.attestationResponse

        ' 1. get the options we sent the client
        Dim jsonOptions As String = _jsCache.Get(Of String)($"MCO_{SessionBasket.CurrentSessionID}")
        Dim options = CredentialCreateOptions.FromJson(jsonOptions)

        ' 2. Create callback so that lib can verify credential id Is unique to this user
        Dim callback = Async Function(args As IsCredentialIdUniqueToUserParams) Await authnSvc.IsCredentialIdUniqueToUserAsync(args.CredentialId)

        ' 2. Verify And make the credentials
        Dim success = fido2.MakeNewCredentialAsync(attestationResponse, options, callback).GetAwaiter().GetResult()
        Dim uidBytes = success.Result.User.Id
        Array.Reverse(uidBytes)
        Dim userId = BitConverter.ToInt32(uidBytes, 0)

        Dim descriptor = New PublicKeyCredentialDescriptor(success.Result.CredentialId)
        ' 3. Store the credentials in db
        authnSvc.AddCredentialToUser(New StoredCredentials With {
            .PublicKey = Convert.ToBase64String(success.Result.PublicKey),
            .UserHandle = Convert.ToBase64String(success.Result.User.Id),
            .SignatureCounter = success.Result.Counter,
            .CredType = success.Result.CredType,
            .RegDate = DateTime.Now,
            .AaGuid = success.Result.Aaguid,
            .UserId = userId,
            .Name = input.name,
            .Id = Convert.ToBase64String(success.Result.CredentialId),
            .RawDescriptor = Newtonsoft.Json.JsonConvert.SerializeObject(descriptor)
        })

        ' 4. return "ok" to the client
        Return success
    End Function

    Public Shared Function AssertionOptions() As AssertionOptions
        Dim fido2 = GetFido2()

        Dim existingCredentials = New List(Of PublicKeyCredentialDescriptor)()
        Dim exts = New AuthenticationExtensionsClientInputs() With {
            .SimpleTransactionAuthorization = "FIDO",
            .GenericTransactionAuthorization = New TxAuthGenericArg With {
                .ContentType = "text/plain",
                .Content = New Byte() {&H46, &H49, &H44, &H4F}
            },
            .UserVerificationIndex = True,
            .Location = True,
            .UserVerificationMethod = True
        }
        Dim uv = UserVerificationRequirement.Discouraged
        Dim options = fido2.GetAssertionOptions(existingCredentials, uv, exts)

        _jsCache.Insert($"AO_{SessionBasket.CurrentSessionID}", options.ToJson(), New CreatePolicy(15), True, False)

        Return options
    End Function

    Public Shared Function MakeAssertion(input As AuthenticatorAssertionRawResponse) As AssertionVerificationResult
        Dim authnSvc = Biz.Services.ServiceFactory.GetAuthnService()
        Dim fido2 = GetFido2()

        Dim jsonOptions = _jsCache.Get(Of String)($"AO_{SessionBasket.CurrentSessionID}")
        Dim options = Fido2NetLib.AssertionOptions.FromJson(jsonOptions)
        Dim creds = authnSvc.GetCredentialById(input.Id)

        If creds Is Nothing Then
            Throw New ApplicationException("Passkeys not recognized. Please ensure that the passkeys for the user account you are attempting to access are available on your device, or consider creating a new passkey.")
        End If

        Dim storedCounter = creds.SignatureCounter
        Dim callback As IsUserHandleOwnerOfCredentialIdAsync = Function(args)
                                                                   Dim uh = args.UserHandle.ToArray()
                                                                   Array.Reverse(uh)
                                                                   Dim userId = BitConverter.ToInt32(uh, 0)
                                                                   Return Threading.Tasks.Task.FromResult(creds.UserId = userId)
                                                               End Function

        Dim pubKey = Convert.FromBase64String(creds.PublicKey)
        Dim res = fido2.MakeAssertionAsync(input, options, pubKey, storedCounter, callback).GetAwaiter().GetResult()
        authnSvc.UpdateCounter(res.CredentialId, res.Counter)
        Return res
    End Function

    Public Shared Function UpdateCredentials(input As UpdateCredentialsInput) As Boolean
        Dim authnSvc = Biz.Services.ServiceFactory.GetAuthnService()

        authnSvc.UpdateCredintial(New StoredCredentials With {
         .Name = input.name,
         .Id = input.id
         })

        Return True
    End Function
End Class
