Imports System.Data.SqlClient
Imports System.Web.Script.Serialization
Imports VaultClient
Imports GlobalStaffingCrypto

Public Class Accounts
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            ' if no accounts
            If SessionBasket.CurrentVisitor.ActiveCustomer.Accounts.Count = 0 Then
                'noAccountsMsg.Visible = True
                noAccountsSrchMsg.Visible = False
            End If

            'if no apps
            If SessionBasket.Apps.Select("isnull(exchangeID,0)>0").Count = 0 Then
                noAppsMsg.Visible = True
                noAppsSrchMsg.Visible = False
            End If

            ' if no wallets
            If SessionBasket.Apps.Select("isnull(exchangeID,0)=0 and isnull(plaidID,0)=0").Count = 0 Then
                noWalletsMsg.Visible = True
                noWalletsSrchMsg.Visible = False
            End If

            'if no debit cards
            If SessionBasket.Apps.Select("isnull(cardExternalID,'') <> ''").Count = 0 Then
                noDebitMsg.Visible = True
                noDebitSrchMsg.Visible = False
            End If

            'if no banks
            If SessionBasket.Plaids.Tables("Plaid").Rows.Count = 0 Then
                noBanksMsg.Visible = True
                noBanksSrchMsg.Visible = False
            End If


            If Page.IsPostBack = False Then
                If SessionBasket.Apps.Rows.Count > 0 Then
                    hTabActive.Value = "Accounts"
                Else
                    hTabActive.Value = "App"
                End If
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try

    End Sub

    Private Sub Accounts_Init(sender As Object, e As EventArgs) Handles Me.Init
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If
        Catch ex As Exception
            Master.ShowSystemError(ex)
        End Try
    End Sub

End Class