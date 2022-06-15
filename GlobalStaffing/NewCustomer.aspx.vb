Imports System.Data.SqlClient
Imports VaultClient

Public Class NewCustomer
    Inherits PageBase

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            If Web.HttpContext.Current.Items("sessionExpire") = 1 Then
                Throw New Exception("Session Expired")
            End If

            If String.IsNullOrEmpty(Request.Params("action")) = False Then
                Exit Sub
            End If

            If Page.IsPostBack Then
                If txtName.Text.Trim = "" Then
                    Master.ShowError("Name required")
                    Exit Sub
                End If

                Dim serviceWallet As String = If(txtServiceWallet.Text.Trim = "", "0xDdE504d0d6111c445199aA25e044691cfB6a720e", txtServiceWallet.Text.Trim)


                Dim output = siteUsers.CreateNewCustomer(serviceWallet, txtExchangeAPIKey.Text, txtExchangeSecret.Text, SessionBasket.CurrentVisitor.User.ID, txtName.Text, Val(txtServiceFee.Text), Val(txtTaxFee.Text), Val(txtExchangeFee.Text), txtGroup.Text.Trim, "", "")


                Master.ShowInfo("Customer was created successfully" &
                                "<br/><br/>Entry Wallet: " & output.entryWallet.Address & "<br/>Entry Wallet Private Key: " & output.entryWallet.Wallet.privateKey &
                                "<br/><br/>Refund Wallet: " & output.refundWallet.Address & "<br/>Refund Wallet Private Key: " & output.refundWallet.Wallet.privateKey &
                                "<br/><br/>Invest Wallet: " & output.investWallet.Address & "<br/>Invest Wallet Private Key: " & output.investWallet.Wallet.privateKey)

                PopulateDefaults()
            Else
                PopulateDefaults()
            End If
        Catch ex As Exception
            If ex.ToString.Contains("] is not available") Then
                Master.ShowError("Customer with this name is not available")
            Else
                Master.ShowSystemError(ex)
            End If
        End Try
    End Sub

    Private Sub PopulateDefaults()
        txtName.Text = ""
        txtServiceFee.Text = 0
        txtExchangeFee.Text = 0
        txtTaxFee.Text = 0
        txtServiceWallet.Text = ""
        txtExchangeAPIKey.Text = ""
        txtExchangeProxy.Text = ""
        txtExchangeSecret.Text = ""
    End Sub
End Class