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
    count += 1




    'Dim ids As String = Join(Split(R("id").ToString, ",").Distinct.ToArray, ",")





    Dim invalidated As String = ""

                html.Append("<div class='dataCard " & invalidated & "' data-id=''>")
                html.Append("   <div class='dc-content'>")
                html.Append("       <div class='devices_img'><img src='/ui/src/content/icons/app/devices/" & deviceIcon & "'/> <span class='devices_n'>" & deviceName & "</span> </div>")
                html.Append("       <div class='devices_info'>")
                html.Append("           <div class='row'>")
                html.Append("           <div class='col-sm-12 col-6 col-md-6'>")
                html.Append("               <label class='small muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Recent Sign in") & "</label>")
                html.Append("               <span class='db'>" &  & "</span>")
                html.Append("           </div>")
                html.Append("           <div class='col-sm-12 col-6 col-md-6'>")
                html.Append("               <label class='small muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "First Sign in") & "</label>")
                html.Append("               <span class='db'>" &  & "</span>")
                html.Append("           </div>")
                html.Append("           <div class='col-sm-12 col-6 col-md-6'>")
                html.Append("               <label class='small muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Browser") & "</label>")
                html.Append("               <span class='db'>" &  & "</span>")
                html.Append("           </div>")
                html.Append("           <div class='col-sm-12 col-6 col-md-6'>")
                html.Append("               <label class='small muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "IP Address") & "</label>")
                html.Append("               <span class='db'>" & ipAddress & "</span>")
                html.Append("           </div>")
                html.Append("           <div class='col-12'>")
                html.Append("               <label class='small muted form-label'>" & LabelMgr.GetText(LabelMgr.eType.Label, "Location") & "</label>")
                html.Append("               <span class='db'>" & location & "</span>")
                html.Append("           </div>")
                html.Append("           </div>") 'end row
                html.Append("       </div>") 'end devices_info
                html.Append("")
                html.Append("   </div>") 'end dc-content
                html.Append("   <div class='dc-cntx'>")
                html.Append("<div class='gsContextMenu' onclick='gsContextMenu(this,event)'>
                                <div Class='gs_cmw animated fadeIn m-slideInUp animated-fast'>
                                    <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""renameDevice(this, '" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Rename") & "</a>
                                    <a href=""javascript:void(0)"" class='gs_cm_item' onclick=""removeDevice(this, '" & R("id") & "')"">" & LabelMgr.GetText(LabelMgr.eType.Label, "Invalidate") & "</a>
                                </div>
                            </div>")
                html.Append("   </div>") 'end dc-context
                html.Append("</div>") 'end dataCard
End Class
