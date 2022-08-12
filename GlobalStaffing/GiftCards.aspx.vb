Imports System.Data.SqlClient
Imports System.Web.Script.Serialization

Public Class GiftCards
    Inherits PageBase

    '    Public securityType As String

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            'securityType = SessionBasket.CurrentVisitor.User.SecurityType

            Dim html As New StringBuilder
            html.Append("<div class='row gCardsList'>")
            For Each Card As GiftCard In SessionBasket.GiftCards
                Dim instructions As Boolean = Card.redeemUrl <> "" OrElse Card.redeemInstructions <> ""
                Dim description As Boolean = Card.description <> ""
                Dim terms As Boolean = Card.terms <> ""

                html.Append("<div class='col col-12 col-sm-12 col-md-6 col-lg-4'>")
                html.Append("<div class='gcBox' onclick='startCard(this,""" & Server.UrlEncode(Card.name) & """)'>")
                'html.Append("<a href='http://" & Card.website & "' class='gclink' target='_blank'><img src='" & Card.icon & "' alt='" & Card.name & "'/>")
                html.Append("  <span class='gcContent'>")
                html.Append("       <img src='" & Card.icon & "' alt='" & Card.name & "'/>")
                html.Append("      <span class='gcname'>" & Card.name & "</span>")
                If Card.type = "fixed" Then
                    html.Append("  <span class='gcamount'><span>Available amounts: </span>" & Join(Card.amount.Select(Function(x) "$" & x).ToArray, ", ") & "</span>")
                Else
                    html.Append("  <span class='gcamount'><span>Available amount: </span>$" & Card.minAmount & " - $" & Card.maxAmount & "</span>")
                End If
                html.Append("</span>")
                'html.Append("</a>")
                html.Append("</div>") 'end gcBox
                'html.Append("<div class='gcInstructions' data-id=""spanC" & Card.name & """>")
                'html.Append("   <a href='javascript:void(0)' class='gc-info-close' onclick='gcInfoClose()'><svg class='icon-angle-down r90'><use xlink:href='/ui/public/content/icons/icons.svg#icon-angle-down'></use></svg> Close</a>")
                'html.Append("   <a class='gcLnkToIss' target='_blank' href='http://" & Card.website & "'>" & Card.name & "</a>")
                'html.Append("   <div class='switch_tabs_component'>")
                'html.Append("       <div class='switch_tabs'>")
                'html.Append("           " & If(instructions, "<a class='switch_tab active' data-id='inst'>Instructions</a>", ""))
                'html.Append("           " & If(description, "<a class='switch_tab " & If(instructions = False, "active", "") & "' data-id='desc'>Description</a>", ""))
                'html.Append("           " & If(terms, "<a class='switch_tab " & If(instructions = False AndAlso description = False, "active", "") & "' data-id='term'>Terms</a>", ""))
                'html.Append("       </div>")
                'html.Append("       <div class='switch_tabs_content'>")
                'html.Append("           <div class='switch_tab_box " & If(instructions, "active", "") & "' id='inst'>" & If(Card.redeemUrl <> "", "Redeem at: " & Card.redeemUrl, Card.redeemInstructions) & "</div>")
                'html.Append("           <div class='switch_tab_box " & If(instructions = False AndAlso description, "active", "") & "' id='desc'>" & Card.description & "</div>")
                'html.Append("           <div class='switch_tab_box " & If(instructions = False AndAlso description = False AndAlso terms, "active", "") & "' id='term'>" & Card.terms & "</div>")
                'html.Append("       </div>")
                'html.Append("   </div>") 'end switch_tabs_component
                'html.Append("</div>")
                html.Append("</div>")

            Next
            html.Append("</div>") 'end row

            divCards.InnerHtml = html.ToString

        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub
End Class