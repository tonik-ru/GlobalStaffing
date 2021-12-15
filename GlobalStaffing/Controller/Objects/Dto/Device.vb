Public Class Device
    Public Property id As Integer
    Public Property ipAddress As String
    Public Property location As String
    Public Property deviceIcon As String
    Public Property deviceName As String
    Public Property lastLogin As String
    Public Property createDate As DateTime
    Public Property browser As String


    Public Sub New()
    End Sub
    Public Sub New(R As DataRow)
        Try
            Dim lR As DataRow = R.GetChildRows("Location").First
            ipAddress = lR("ipAddress")
        Catch
            ipAddress = "unknown"
        End Try

        Dim ipLocation As SessionBasket.IpLocation = SessionBasket.GetLocation(ipAddress)
        If ipLocation.City <> "" AndAlso ipLocation.StateName <> "" Then
            location = ipLocation.City & ", " & ipLocation.StateCode & ", " & ipLocation.CountryCode
        ElseIf ipLocation.StateName <> "" Then
            location = ipLocation.StateName & ", " & ipLocation.CountryCode
        Else
            location = ipLocation.CountryName
        End If

        Dim OS As String = R("fpOs").ToString.ToLower
        If (OS.Contains("windows")) Then
            deviceIcon = "windows.svg"
        ElseIf OS.Contains("apple") OrElse OS.Contains("ios") OrElse OS.Contains("mac") Then
            deviceIcon = "apple.svg"
        ElseIf OS.Contains("android") OrElse OS.Contains("chrome") Then
            deviceIcon = "android.svg"
        Else
            deviceIcon = "unknown.svg"
        End If

        If (R("name").ToString <> "") Then
            deviceName = R("name")
        ElseIf (R("fpOs").ToString <> "") Then
            deviceName = R("fpOs") & " " & R("fpOsVersion")
        Else
            deviceName = "Unrecognized Device"
        End If

        id = R("id")
        lastLogin = Common.DateText(CDate(R("lastLogin")), 2)
        createDate = CDate(R("createDate")).ToShortDateString
        browser = R("fpBrowser") & " " & R("fpBrowserVersions")
    End Sub
End Class
