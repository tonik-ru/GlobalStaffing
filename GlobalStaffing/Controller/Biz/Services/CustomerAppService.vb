Option Strict On
Imports System.Data.SqlClient
Imports System.Threading.Tasks
Imports GlobalStaffing.Core.CacheManager
Imports GlobalStaffing.DbAccess
Imports OfficeOpenXml.Drawing
Imports Soss.Client

Namespace Biz.Services
    Public Class CustomerAppService
        Inherits BaseService

        Private Const cacheTimeoutMinutes As Integer = 60

        Public Sub New()
            cache = ServiceFactory.GetJsonCache()
        End Sub

        Public Function FindByAddress(address As String, coinCode As String, network As String) As Task(Of CustomerAppInfo)
            Return FindByAddressImp(address, coinCode, network)
            'Dim key = $"App_{address}_{coinCode}_{network}"
            'Dim res = cache.Get(Of CustomerAppInfo)(key)
            'If res IsNot Nothing Then Return res

            'res = Await FindByAddressImp(address, coinCode, network).ConfigureAwait(False)
            'If res IsNot Nothing Then
            '    cache.Insert(key, res, New CreatePolicy(cacheTimeoutMinutes, True), True, False)
            'End If
            'Return res
        End Function

        Private Async Function FindByAddressImp(address As String, coinCode As String, network As String) As Task(Of CustomerAppInfo)
            Dim dt = Await DB.ExecuteDTAsyncV2(CN, "spFindCustomerApp", ParametersList.Create("bankId", address).Add("bankName", coinCode).Add("network", network)).ConfigureAwait(False)
            Dim res = dt.Select().Select(Function(x) New CustomerAppInfo(x)).FirstOrDefault()
            Return res
        End Function
    End Class
End Namespace