Public Class blockedIPs
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            hTabActive.Value = "tempBlock"

            Dim html As New StringBuilder
            html.Append("<table>
                        <tr>
                            <td>IP</td>
                            <td>Attempts</td>
                        </tr>")
            For Each item As DataItem In SessionBasket.GetAllLoginAttempts
                html.Append("<tr>
                                <td>" & item.ID & "</td>
                                <td>" & item.Value & "</td>
                            </tr>")
            Next
            html.Append("</table>")

            html.Append("<table>
                        <tr>
                            <td>IP</td>
                            <td>Date</td>
                        </tr>")
            For Each item As DataItem In SessionBasket.GetAllBlockedIps
                html.Append("<tr>
                                <td>" & item.ID & "</td>
                                <td>" & item.Value & "</td>
                            </tr>")
            Next
            html.Append("</table>")

            divResultTempBlock.InnerHtml = html.ToString
        Catch ex As Exception
            Master.ShowError(ex.ToString)
        End Try

    End Sub

End Class