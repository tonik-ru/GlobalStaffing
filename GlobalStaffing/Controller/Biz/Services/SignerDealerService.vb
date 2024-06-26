Option Strict On
Imports GlobalStaffing.Objects.Dto.Mpc

Namespace Biz.Services
    Public Class SignerDealerService
        Private _apiClient As SignerApi.SignerApiClient

        Public Sub New()
            _apiClient = GlobalStaffingCrypto.ApiClientFactory.GetSignerApiClient()
        End Sub

        Public Function SignupKeygen(req As PartySignupRequestDto) As PartySignupDto
            Dim r = _apiClient.SignupAsync(New SignerApi.PartySignupRequestDto With {.SessionUuid = req.SessionUuid}).GetAwaiter().GetResult()
            Return New PartySignupDto With {.SessionUuid = r.SessionUuid, .PartyNum = r.PartyNum, .PartyUuid = r.PartyUuid}
        End Function

        Public Sub Broadcast(req As SendBroadcastRequestDto)
            _apiClient.BroadcastAsync(New SignerApi.SendBroadcastRequestDto With {.PartyFrom = req.PartyFrom,
                                          .PartyUuid = req.PartyUuid,
                                          .Round = req.Round,
                                          .Data = req.Data,
                                          .SessionUuid = req.SessionUuid}).GetAwaiter().GetResult()
        End Sub

        Public Function PollForBroadcasts(req As PollForBroadcastsRequestDto) As PollResultDto
            Dim r = _apiClient.PollForBroadcastsAsync(New SignerApi.PollForBroadcastsRequestDto With {
                                                        .Party = req.Party,
                                                        .PartyUuid = req.PartyUuid,
                                                        .Round = req.Round,
                                                        .SessionUuid = req.SessionUuid}).GetAwaiter().GetResult()
            Dim res = New PollResultDto With {.Value = r?.Value}
            Return res
        End Function


        Public Sub SendP2P(req As SendP2PRequestDto)
            _apiClient.SendP2PAsync(New SignerApi.SendP2PRequestDto With {
                                        .PartyFrom = req.PartyFrom,
                                        .PartyTo = req.PartyTo,
                                        .Round = req.Round,
                                        .Data = req.Data,
                                        .PartyUuid = req.PartyUuid,
                                        .SessionUuid = req.SessionUuid}).GetAwaiter().GetResult()
        End Sub

        Public Function PollForP2P(req As PollForP2PRequestDto) As PollResultDto
            Dim r = _apiClient.PollForP2PAsync(New SignerApi.PollForP2PRequestDto With {
                                                 .PartyFrom = req.PartyFrom,
                                                 .PartyTo = req.PartyTo,
                                                 .PartyUuid = req.PartyUuid,
                                                 .Round = req.Round,
                                                 .SessionUuid = req.SessionUuid}).GetAwaiter().GetResult()
            Dim res = New PollResultDto With {.Value = r?.Value}
            Return res
        End Function
    End Class
End Namespace