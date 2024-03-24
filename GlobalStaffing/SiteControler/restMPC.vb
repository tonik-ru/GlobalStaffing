Option Strict On
Imports System.Net.Http
Imports System.Threading
Imports System.Windows.Documents
Imports GlobalStaffing.Objects.Dto.Mpc
Imports GlobalStaffingCrypto.Core

Public Class RestMPC
    Inherits RestBase

    Protected Shared _ds As DealerService = New DealerService()

    Public Shared Function Signup(request As HttpRequestMessage, req As PartySignupRequestDto) As HttpResponseMessage
        Return OK(request, _ds.SignupKeygen(req))
    End Function

    Public Shared Function Broadcast(request As HttpRequestMessage, req As SendBroadcastRequestDto) As HttpResponseMessage
        Dim key = $"{req.PartyFrom}-{req.Round}-{req.SessionUuid}"
        _ds.SetValue(New StoredValueDto With {.Key = key, .Value = req.Data})
        Debug.WriteLine($"Broadcasted {req.PartyFrom}-{req.Round}")
        Return OK(request)
    End Function

    Public Shared Function PollForBroadcasts(request As HttpRequestMessage, req As PollForBroadcastsRequestDto) As HttpResponseMessage
        Dim key = $"{req.Party}-{req.Round}-{req.SessionUuid}"
        Return OK(request, _ds.GetValue(New BroadcastGetRequestDto With {.Key = key}))
    End Function

    Public Shared Function SendP2P(request As HttpRequestMessage, req As SendP2PRequestDto) As HttpResponseMessage
        Dim key = $"{req.PartyFrom}-{req.PartyTo}-{req.Round}-{req.SessionUuid}"
        _ds.SetValue(New StoredValueDto With {.Key = key, .Value = req.Data})
        Return OK(request)
    End Function

    Public Shared Function PollForP2P(request As HttpRequestMessage, req As PollForP2PRequestDto) As HttpResponseMessage
        Dim key = $"{req.PartyFrom}-{req.PartyTo}-{req.Round}-{req.SessionUuid}"
        Return OK(request, _ds.GetValue(New BroadcastGetRequestDto With {.Key = key}))
    End Function

    Class DealerService
        Private _storage As Dictionary(Of String, Object) = New Dictionary(Of String, Object)()
        Private _waiter As SemaphoreSlim = New SemaphoreSlim(1, 1)


        Public Function SignupKeygen(req As PartySignupRequestDto) As PartySignupDto
            Using _waiter.UseWait()
                Dim sp1 As PartySignupDto
                Dim strSp As Object = Nothing

                If Not _storage.TryGetValue(req.SessionUuid, strSp) Then
                    sp1 = New PartySignupDto With {.SessionUuid = req.SessionUuid, .PartyNum = 1, .PartyUuid = Guid.NewGuid().ToString()}
                    _storage(req.SessionUuid) = ObjectMapper.Stringify(sp1)
                Else
                    sp1 = ObjectMapper.RestoreFromString(Of PartySignupDto)(DirectCast(strSp, String))
                    sp1.PartyNum += 1
                    _storage(req.SessionUuid) = ObjectMapper.Stringify(sp1)
                End If

                Return sp1
            End Using
        End Function

        Public Sub SetValue(req As StoredValueDto)
            Using _waiter.UseWait()
                _storage(req.Key) = req.Value
            End Using
        End Sub

        Public Function GetValue(req As BroadcastGetRequestDto) As PollResultDto
            Using _waiter.UseWait()
                Dim res As Object = Nothing
                _storage.TryGetValue(req.Key, res)
                Return New PollResultDto With {.Value = DirectCast(res, String)}
            End Using
        End Function
    End Class
End Class
