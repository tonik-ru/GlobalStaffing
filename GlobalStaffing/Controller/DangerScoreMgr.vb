<Serializable>
Public Class DangerScoreMgr
    Private _dangerScore As Integer
    Private _dangerScoreReason As List(Of DangerScore)

    <NonSerialized()> Friend V As Visitor

    Public Function DangerScoreIDs() As String
        If _dangerScoreReason Is Nothing Then
            Return ""
        Else
            Return Join(_dangerScoreReason.Select(Function(x) CStr(x.ID)).ToArray, ",")
        End If
    End Function
    Public Function DangerScoreCodes(Optional Codes As String = "") As String()
        If _dangerScoreReason Is Nothing AndAlso Codes = "" Then
            Return New String() {}
        ElseIf Codes <> "" Then
            Dim output As New List(Of String)
            For Each code In Split(Codes, ",")
                Dim id As DangerScore.eID = CInt(code)
                output.Add(id.ToString)
            Next
            Return output.ToArray
        Else
            Return _dangerScoreReason.Select(Function(x) x.ID.ToString).ToArray
        End If
    End Function

    Public Function DangerScore(Optional Refresh As Boolean = False) As Integer
        If V.User Is Nothing Then
            Return 0
        ElseIf _dangerScore = 0 OrElse Refresh Then
            _dangerScoreReason = CalculateDangerScore()
            Dim newScore = _dangerScoreReason.Sum(Function(x) x.Value)
            If newScore <> _dangerScore Then
                V.IsDirty = True
                SessionBasket.Visitor = V
            End If
            _dangerScore = newScore
        End If

        Return _dangerScore
    End Function

    Private Function CalculateDangerScore() As List(Of DangerScore)
        Dim output As New List(Of DangerScore)
        Dim User As User = V.User

        If User Is Nothing Then
            output.Add(New DangerScore())
            Return output
        End If

        Dim fraud As Integer = User.FingerprintData("fraud_score")
        If fraud >= 100 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.fraud100))
        ElseIf fraud >= 85 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.fraud85))
        ElseIf fraud >= 75 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.fraud75))
        ElseIf fraud >= 40 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.fraud40))
        ElseIf fraud >= 20 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.fraud20))
        ElseIf fraud >= 1 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.fraud1))
        Else
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.fraud0))
        End If

        If Common.ConvertBoolean(User.FingerprintData("recent_abuse")) Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.abuse))
        End If

        If Common.ConvertBoolean(User.FingerprintData("bot_status")) Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.bot))
        End If

        If Common.ConvertBoolean(User.FingerprintData("vpn")) AndAlso User.VpnStatus > 0 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.vpn))
        End If

        If Common.ConvertBoolean(User.FingerprintData("tor")) AndAlso User.TorStatus > 0 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.tor))
        End If

        Select Case User.FingerprintData("abuse_velocity")
            Case 0
                output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.velocity0))
            Case 1
                output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.velocity1))
            Case 2
                output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.velocity2))
            Case 2
                output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.velocity3))
        End Select

        If User.DistanceStatus = 2 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.loginDistance))
        End If

        If User.TimeStatus = 1 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.irreglarHours80))
        ElseIf User.TimeStatus = 2 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.irreglarHours90))
        End If

        If User.NewDeviceUsed Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.newDevice))
        End If

        If User.LocationStatus = 2 Then
            output.Add(New DangerScore(GlobalStaffing.DangerScore.eID.newLocation))
        End If
        Return output
    End Function
End Class
