Option Strict On
Imports GlobalStaffing.Core.CacheManager
Imports Soss.Client

Namespace Biz.Services
    Public Class MpcRequestsService
        Inherits BaseService

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()
        End Sub

        Public Sub RegisterWallet(sessionId As String, ewr As ExternalWalletResult)
            Dim cKey = $"MPC-Wallet-{sessionId}"
            cache.Insert(cKey, ewr, New CreatePolicy(5, True), True, False)
        End Sub

        Public Function GetCreatedWallet(sessionId As String) As ExternalWalletResult
            Dim cKey = $"MPC-Wallet-{sessionId}"
            Dim res = cache.Get(Of ExternalWalletResult)(cKey)
            If res IsNot Nothing Then Return res
            Return cache.PollForCachedObj(Of ExternalWalletResult)(cKey)
        End Function

        Public Sub RegisterTxSigningRequest(sr As MpcSignatureData, Optional Test As Boolean = False)
            'commented because we don't know why it keep setting needRefresh
            'If Not Test AndAlso SessionBasket.ServiceTransactionRefresh(sr.TransactionId) Then
            '    Throw New NotSignedYetException()
            'End If

            Dim cKey = $"MPC-Sign-Request-{sr.TransactionId}"
            cache.Insert(cKey, sr, New CreatePolicy(6, True), True, False)
        End Sub

        Public Sub RegisterTxSigningRequestChildDetails(transactionId As Integer, cd As ChildTxDetails)
            Dim cKey = $"MPC-Sign-Request-children-{transactionId}"
            cache.Insert(cKey, cd, New CreatePolicy(6, True), True, False)
        End Sub

        Public Function GetTxSigningRequest(transactionId As Integer, Optional Test As Boolean = False) As MpcSignatureData
            'commented because we don't know why it keep setting needRefresh
            'If Not Test AndAlso SessionBasket.ServiceTransactionRefresh(transactionId) Then
            '    Throw New NotSignedYetException()
            'End If

            Dim cKey = $"MPC-Sign-Request-{transactionId}"
            Dim r = cache.Get(Of MpcSignatureData)(cKey)
            Return r
        End Function

        Public Function GetTxSigningRequestChildDetails(transactionId As Integer) As ChildTxDetails
            Dim cKey = $"MPC-Sign-Request-children-{transactionId}"
            Dim r = cache.Get(Of ChildTxDetails)(cKey)
            Return r
        End Function

        Public Sub RemoveTxSigningRequest(transactionId As Integer)
            Dim cKey = $"MPC-Sign-Request-{transactionId}"
            cache.Remove(cKey)
        End Sub

        Public Sub RegisterTxSigningRequestByUuid(sr As MpcSignatureData, Optional Test As Boolean = False)
            'commented because we don't know why it keep setting needRefresh
            'If Not Test AndAlso SessionBasket.ServiceTransactionRefresh(sr.TransactionId) Then
            '    Throw New NotSignedYetException()
            'End If

            Dim cKey = $"MPC-Sign-Request-{sr.SessionUuid}"
            cache.Insert(cKey, sr, New CreatePolicy(6, True), True, False)
        End Sub

        Public Function GetTxSigningRequestByUuid(sessionUuid As String) As MpcSignatureData
            Dim cKey = $"MPC-Sign-Request-{sessionUuid}"
            Dim r = cache.Get(Of MpcSignatureData)(cKey)
            Return r
        End Function

        Public Sub RemoveTxSigningRequestByUuid(sessionUuid As String)
            Dim cKey = $"MPC-Sign-Request-{sessionUuid}"
            cache.Remove(cKey)
        End Sub

        Public Sub RegisterClientIsOnline(transactionId As Integer)
            Dim cKey = $"MPC-Sign-Online-{transactionId}"
            Dim coi = New ClientOnlineInfo With {.TransactionId = transactionId, .LastOnline = DateTime.Now}
            cache.Insert(cKey, coi, New CreatePolicy(6, True), True, False)
        End Sub

        Public Function IsClientSignerOnline(transactionId As Integer) As Boolean
            Dim cKey = $"MPC-Sign-Online-{transactionId}"
            Dim r = cache.Get(Of ClientOnlineInfo)(cKey)
            If r Is Nothing Then Return False
            Return (DateTime.Now - r.LastOnline).TotalSeconds < 180
        End Function
    End Class
End Namespace