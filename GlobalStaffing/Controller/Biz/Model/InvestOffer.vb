Imports System.Runtime.CompilerServices
Imports System.Threading.Tasks

Public Class InvestOffer
    Implements IInvestOffer

    Public Property ID As Integer Implements IInvestOffer.ID

    Public Property ProviderID As Integer Implements IInvestOffer.ProviderID

    Public Property PoolKey As String Implements IInvestOffer.PoolKey

    Public Property Name As String Implements IInvestOffer.Name

    Public Property Network As String Implements IInvestOffer.Network

    Public Property Protocol As String Implements IInvestOffer.Protocol

    Public Property FeeTier As Decimal Implements IInvestOffer.FeeTier

    Public Property TVL As Decimal Implements IInvestOffer.TVL

    Public Property APY As Decimal Implements IInvestOffer.APY

    Public Property RewardAPY As Decimal Implements IInvestOffer.RewardAPY

    Public Property Vol1 As Decimal Implements IInvestOffer.Vol1

    Public Property Vol30 As Decimal Implements IInvestOffer.Vol30

    Public Property CreateDate As Date Implements IInvestOffer.CreateDate

    Public Sub New()

    End Sub

    Public Sub New(R As DataRow)
        Init(R)
    End Sub

    Public Sub Init(R As DataRow)
        ID = GlobalStaffing.Common.ConvertInteger(R("id"))
        ProviderID = GlobalStaffing.Common.ConvertInteger(R("providerID"))
        PoolKey = GlobalStaffing.Common.ConvertString(R("poolKey"))
        Name = GlobalStaffing.Common.ConvertString(R("name"))
        Network = GlobalStaffing.Common.ConvertString(R("network"))
        Protocol = GlobalStaffing.Common.ConvertString(R("protocol"))
        FeeTier = GlobalStaffing.Common.ConvertDecimal(R("feeTier"))
        TVL = GlobalStaffing.Common.ConvertDecimal(R("tvl"))
        APY = GlobalStaffing.Common.ConvertDecimal(R("apy"))
        RewardAPY = GlobalStaffing.Common.ConvertDecimal(R("rewardAPY"))
        Vol1 = GlobalStaffing.Common.ConvertDecimal(R("vol1"))
        Vol30 = GlobalStaffing.Common.ConvertDecimal(R("vol30"))
        CreateDate = GlobalStaffing.Common.ConvertDate(R("createDate"))
    End Sub

    Public Function Save(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Integer Implements IInvestOffer.Save
        Return SaveAsync(CallerFilename, CallerLineNum, CallerName).GetAwaiter().GetResult()
    End Function
    Public Async Function SaveAsync(<CallerFilePath> Optional CallerFilename As String = "", <CallerLineNumber> Optional CallerLineNum As Integer = 0, <CallerMemberName> Optional CallerName As String = "") As Task(Of Integer)
        Dim DT = Await Biz.Services.ServiceFactory.GetInvestService().SaveInvestOfferAsync(Me, CallerFilename, CallerLineNum, CallerName).ConfigureAwait(False)
        If DT.Rows.Count = 0 Then
            Throw New Exception($"Saving InvestOffer the record not found, ID:{ID}")
        End If
        Dim newID = CInt(DT(0)("id"))
        If ID <> newID Then
            ID = newID          ' new record saved
        Else
            Init(DT(0))         ' existing record updated  - sync existing DB data to memory
        End If
        Return newID
    End Function

End Class
