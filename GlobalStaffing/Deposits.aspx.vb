Imports System.Data.SqlClient

Public Class Deposits
    Inherits PageBase

    Public availableFunds As String

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        Try
            Master.ClearErrors()

            If Page.IsPostBack = False Then
                hTabActive.Value = "DepositC"

                cboHistoryStatus.Items.Add(New ListItem("<any>", "0"))
                cboHistoryStatus.Items.Add(New ListItem("Waiting Signature", "1"))
                cboHistoryStatus.Items.Add(New ListItem("Signed", "2"))
                cboHistoryStatus.Items.Add(New ListItem("Completed", "3"))

                If Not SessionBasket.ExchangeBalances()?.FirstOrDefault(Function(x) x.ID = "USD")?.Value <> "" Then
                    Master.ShowError("Could not connect to Coinbase")
                End If
            Else
                If Request("__EVENTTARGET") = "saveDeposit" Then
                    Dim usdc As Integer = Request("__EVENTARGUMENT")
                    Dim type As String = If(optCoinbaseC.Checked, "usdc", "usd")
                    Dim usd As Decimal = usdc * 0.01
                    Dim dtUS As String = Today.ToString("MM.dd.yyyy")
                    Dim dtUA As String = Today.ToString("dd.MM.yyyy")
                    Dim C As Customer = SessionBasket.CurrentVisitor.Customer

                    Dim DT As DataTable = DB.ExecuteDT(CN, "spCreateAgreement", New SqlParameter() {New SqlParameter("@customerID", C.ID), New SqlParameter("@amount", usdc), New SqlParameter("@source", 1)})
                    Dim counter As Integer = DT.Rows(0).Item("counterID")
                    Dim agreementID As Integer = DT.Rows(0).Item("id")

                    Dim url As String = "https://hooks.zapier.com/hooks/catch/12661/ood2vws/?name=" & C.SignerName & "&email=" & C.SignerEmail & "&number=" & counter & "&usd=" & usd & "&usdc=" & usdc & "&dt1=" & dtUA & "&dt2=" & dtUS
                    Dim req As Net.HttpWebRequest = Net.WebRequest.Create(url)
                    req.Method = "GET"
                    Dim res As Net.HttpWebResponse = req.GetResponse()
                    Dim html As String = ""
                    If (req.HaveResponse AndAlso res IsNot Nothing) Then
                        Dim reader As IO.StreamReader = New IO.StreamReader(res.GetResponseStream())
                        Dim sbSource As Text.StringBuilder = New Text.StringBuilder(reader.ReadToEnd())

                        Dim ser As Web.Script.Serialization.JavaScriptSerializer = New Web.Script.Serialization.JavaScriptSerializer()
                        Dim o As Object = ser.DeserializeObject(sbSource.ToString)
                        If TypeOf o Is Generic.Dictionary(Of String, Object) Then
                            If CType(o, Generic.Dictionary(Of String, Object))("status") = "success" Then
                                Dim id As String = CType(o, Generic.Dictionary(Of String, Object))("id")

                                DB.ExecuteDT(CN, "spSaveAgreement", New SqlParameter() {New SqlParameter("@id", agreementID), New SqlParameter("@documentID", id), New SqlParameter("@status", 1)})

                                Master.ShowInfo("Deposit was initiated successfully")
                            Else
                                Master.ShowError("Signature request failed. Agreement ID" & agreementID)
                            End If
                        Else
                            Master.ShowError("Signature request failed. Agreement ID" & agreementID)
                        End If
                    End If
                    req = Nothing
                    res.Close()
                    res = Nothing

                End If
            End If

            availableFunds = FormatCurrency(SessionBasket.AvailableFunds)

            hDollarMax.Value = Val(SessionBasket.ExchangeBalances()?.FirstOrDefault(Function(x) x.ID = "USD")?.Value)
            hCoinMax.Value = Math.Floor(Val(SessionBasket.ExchangeBalances()?.FirstOrDefault(Function(x) x.ID = "USDC")?.Value))

        Catch ex As Exception
            Master.ShowSystemError(ex.ToString)
        End Try
    End Sub

End Class