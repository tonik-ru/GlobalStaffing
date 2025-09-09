Imports System.Runtime.Serialization
Imports System.Threading.Tasks
Imports GlobalStaffing.Biz.Services.Invest
Imports GlobalStaffing.InvestAccess


Public Class Invest
    Protected Shared InvestAccessors As Dictionary(Of Integer, IInvestAccessor) = New Dictionary(Of Integer, IInvestAccessor)
    Shared Sub New()
        RegisterAccessor(1, Function() New TesInvestAccessor("uni"))
        RegisterAccessor(2, Function() New TesInvestAccessor("aave"))
        RegisterAccessor(3, Function() New TesInvestAccessor("morpho"))
    End Sub

    Private Shared Sub Log(text As String)
        Try
            IO.File.AppendAllText($"c:\log\Invest-{DateTime.Now:yyyy-MM-dd}.txt", Now & vbTab & text & vbCrLf)
        Catch

        End Try
    End Sub

    Private Shared Sub RegisterAccessor(id As Integer, accessorFactory As Func(Of IInvestAccessor))
        Try
            Dim accessor = accessorFactory()
            If accessor IsNot Nothing Then
                InvestAccessors.Add(id, accessor)
            End If
        Catch ex As Exception
            Log(ex.ToString())
        End Try
    End Sub

    Public Function GetProviders() As IEnumerable(Of Integer)
        Return InvestAccessors.Keys.ToList
    End Function
    Protected Function ResolveAccessor(providerID As Integer) As IInvestAccessor
        Dim accessor As IInvestAccessor = Nothing
        InvestAccessors.TryGetValue(providerID, accessor)
        If accessor Is Nothing Then Throw New InvestAccessorNotFoundException(providerID)
        Return accessor
    End Function

    Public Async Function GetOffersAsync(providerID As Integer) As Task(Of IList(Of InvestOffer))
        Dim acc = ResolveAccessor(providerID)
        Dim ret = Await acc.GetOffers().ConfigureAwait(False)
        For Each R In ret
            R.ProviderID = providerID
        Next
        Return ret
    End Function

    Public Async Function GetPositionAsync(providerID As Integer, accID As String) As Task(Of IList(Of InvestPosition))
        Dim acc = ResolveAccessor(providerID)
        Return Await acc.GetPosition(accID).ConfigureAwait(False)
    End Function

    Public Async Function PrepareInvestAsync(providerID As Integer, req As InvestPrepare) As Task(Of InvestDetail)
        Dim acc = ResolveAccessor(providerID)
        Return Await acc.PrepareInvestment(req).ConfigureAwait(False)
    End Function

    Public Async Function GetRawTransactions(providerID As Integer, ticketID As Integer, clientIsOnline As Boolean) As Task(Of InvestRawTransactions)
        Dim acc = ResolveAccessor(providerID)
        Return Await acc.GetRawTransactions(ticketID, clientIsOnline).ConfigureAwait(False)
    End Function

    Public Async Function NotifyTransaction(providerID As Integer, ticketID As Integer, groupID As String, txID As String, rawTx As String, lastError As String) As Task
        Dim acc = ResolveAccessor(providerID)
        Await acc.NotifyTransaction(ticketID, groupID, txID, rawTx, lastError).ConfigureAwait(False)
    End Function

    Public Async Function PrepareWithdrawal(providerID As Integer, req As InvestWithdrawalPrepare) As Task(Of InvestDetail)
        Dim acc = ResolveAccessor(providerID)
        Return Await acc.PrepareWithdrawal(req).ConfigureAwait(False)
    End Function

End Class

<Serializable>
Public Class InvestAccessorNotFoundException
    Inherits Exception

    Public Sub New(Optional providerID As Integer = 0)
        MyBase.New($"Invest accessor not found providerID:{providerID}")
    End Sub

    Public Sub New(message As String, innerException As Exception)
        MyBase.New(message, innerException)
    End Sub

    Protected Sub New(info As SerializationInfo, context As StreamingContext)
        MyBase.New(info, context)
    End Sub
End Class
