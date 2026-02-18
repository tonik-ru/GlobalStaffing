Imports System.Web

Public Class appTransferRule
    Public Sub New()

    End Sub

    Public Sub New(r As DataRow)
        id = GlobalStaffing.Common.ConvertInteger(r("id"))
        typeID = DirectCast(GlobalStaffing.Common.ConvertInteger(r("typeID")), eRuleType)
        appID = GlobalStaffing.Common.ConvertInteger(r("appID"))
        minBalanceFiat = GlobalStaffing.Common.ConvertDecimal(r("minBalanceFiat"))
        maxBalanceFiat = GlobalStaffing.Common.ConvertDecimal(r("maxBalanceFiat"))
        transferAmountFiat = GlobalStaffing.Common.ConvertDecimal(r("transferAmountFiat"))
        fundAppGroupID = GlobalStaffing.Common.ConvertInteger(r("fundAppGroupID"))
        invoiceLine = GlobalStaffing.Common.ConvertString(r("invoiceLine"))
        isPause = GlobalStaffing.Common.ConvertBoolean(r("isPause"))
        frequencyID = Common.ConvertInteger(r("frequencyID"))
        lastRunDate = Common.ConvertDate(r("lastRunDate"))
        approveDate = Common.ConvertDate(r("approveDate"))
        exchangeProviderAppID = Common.ConvertInteger(r("exchangeProviderAppID"))
        allowSystemExchange = GlobalStaffing.Common.ConvertBoolean(r("allowSystemExchange"))
        exchangeProviderDefaultAppID = Common.ConvertInteger(r("exchangeProviderDefaultAppID"))

        If r.Table.Columns.Contains("lastCheckDate") Then 'called from service handler
            appGroupID = GlobalStaffing.Common.ConvertInteger(r("appGroupID"))
            customerID = GlobalStaffing.Common.ConvertInteger(r("customerID"))
            isBillPay = GlobalStaffing.Common.ConvertBoolean(r("billPay"))
            lastCheckDate = GlobalStaffing.Common.ConvertDate(r("lastCheckDate"))
            versionStamp = GlobalStaffing.Common.ConvertLong(r("versionStamp"))
        End If

        Dim rows = r.GetChildRows("targets")
        If rows IsNot Nothing AndAlso rows.Count > 0 Then
            Distributions = r.GetChildRows("targets").Select(Function(x) New Distribution(x)).ToList
        End If
        isTranfer = Not Distributions.Exists(Function(x) x.profileID > 0)

        status = eStatus.Existing
    End Sub


    Public Function isTimeToRun() As Boolean
        If frequencyID = eFrequency.PerTransaction Then
            Return True
        End If

        Dim lastRun = New DateTime(lastRunDate.Year, lastRunDate.Month, lastRunDate.Day)

        If frequencyID = eFrequency.Daily AndAlso lastRun.AddDays(1) < Today Then
            Return True
        ElseIf frequencyID = eFrequency.Monthly AndAlso lastRun.AddMonths(1) < Today Then
            Return True
        ElseIf frequencyID = eFrequency.SemiMonthly AndAlso lastRun.AddDays(1) < Today AndAlso (Today.Day = 1 OrElse Today.Day = 15 OrElse lastRun.AddDays(16) < Today) Then
            Return True
        ElseIf frequencyID = eFrequency.EndOfMonth AndAlso lastRun.AddDays(1) < Today AndAlso ((Today.AddDays(1).Month <> Today.Month AndAlso Now.Hour > 23) OrElse lastRun.AddDays(31) < Today) Then
            Return True
        Else
            Return False
        End If
    End Function

    Public Property id As Integer
    Public Property typeID As eRuleType
    Public Property appID As Integer
    Public Property appGroupID As Integer
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property customerID As Integer
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property allowSystemExchange As Boolean
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property exchangeProviderDefaultAppID As Integer
    Public Property minBalanceFiat As Decimal
    Public Property maxBalanceFiat As Decimal
    Public Property transferAmountFiat As Decimal
    Public Property fundAppGroupID As Integer
    Public Property invoiceLine As String
    Public Property isPause As Boolean
    Public Property frequencyID As eFrequency
    Public Property approveDate As DateTime
    Public Property approveID As Integer
    Public Property exchangeProviderAppID As Integer
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property lastRunDate As DateTime
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property isBillPay As Boolean
    Public Property Distributions As New List(Of Distribution)
    <System.Xml.Serialization.XmlIgnore> <Script.Serialization.ScriptIgnore> <Newtonsoft.Json.JsonIgnore> Public Property lastCheckDate As DateTime

    Public Property status As eStatus
    Public ReadOnly Property isTranfer As Boolean
    Public Property versionStamp As Int64

    Public Overrides Function ToString() As String
        Return $"customerID: {customerID} / ruleID: {id} / appID: {appID} / typeID: {typeID}"
    End Function

    Public Class Distribution
        Public Sub New()
        End Sub
        Public Sub New(R As DataRow)
            AppGroupID = GlobalStaffing.Common.ConvertInteger(R("AppGroupID"))
            ProfileID = GlobalStaffing.Common.ConvertInteger(R("ProfileID"))
            Percentage = GlobalStaffing.Common.ConvertInteger(R("Percentage"))
        End Sub
        Public Property appGroupID As Integer
        Public Property profileID As Integer
        Public Property percentage As Integer

        Public Overrides Function ToString() As String
            Return $"app: {AppGroupID} / profile: {ProfileID } / percent: {Percentage }"
        End Function
    End Class
    Public Enum eRuleType As Integer
        None = 0
        AutoForwardDust = 1
        AutoForwardPartial = 2
        AutoForwardSplit = 3
        MaintainBalance = 4
    End Enum

    Public Enum eFrequency As Integer
        PerTransaction = 0
        Daily = 1
        Monthly = 2
        SemiMonthly = 3
        EndOfMonth = 4
    End Enum
End Class