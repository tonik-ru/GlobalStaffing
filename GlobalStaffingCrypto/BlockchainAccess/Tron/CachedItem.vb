Option Strict On
Imports System.Numerics
Imports System.Threading
Imports GlobalStaffingCrypto.BlockchainAccess.Model
Imports Tron.Api
Imports Tron.Api.Model

Namespace BlockchainAccess
    Public Class CachedItem(Of T)
        Public Property InsertDate As DateTime
        Public Property LastAccessDate As DateTime
        Public Property Value As T
    End Class
End Namespace