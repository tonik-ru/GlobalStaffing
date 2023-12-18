Option Strict On
Imports GlobalStaffingCrypto.Core.Cache

Namespace Services
    Public Class ServiceFactory
        Private Shared services As Dictionary(Of Type, Object)

        Shared Sub New()
            services = New Dictionary(Of Type, Object)()

            RegisterSingletonService(Of MemoryCacheLocked)()
        End Sub

        Public Shared Sub RegisterSingletonService(Of T)()
            services(GetType(T)) = New Lazy(Of T)
        End Sub

        Public Shared Sub RegisterSingletonService(Of T)(valueFactory As Func(Of T))
            services(GetType(T)) = New Lazy(Of T)(valueFactory)
        End Sub

        Public Shared Function GetService(Of T)() As T
            Dim l = DirectCast(services(GetType(T)), Lazy(Of T))
            Return l.Value
        End Function

        Public Shared Function GetMemoryCache() As ICache
            Return GetService(Of MemoryCacheLocked)()
        End Function
    End Class
End Namespace