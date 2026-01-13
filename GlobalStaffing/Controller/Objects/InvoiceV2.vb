Imports System.Data.SqlClient
Imports GlobalStaffingCrypto.BlockchainAccess.Dogecoin

Public Class InvoiceV2
    Inherits InvoiceBase
    Implements IComparable(Of InvoiceV2)

    Public Property status As eStatus
    Public Property fromCustomerID As Integer
    Public Property toCustomerID As Integer
    Public Property toAccountID As Integer
    Public Property paymentMethods As List(Of InvoicePaymentMethod)
    Public Property payments As List(Of InvoiceTransaction)
    Public Overloads Property items As List(Of InvoiceV2Item)
    <System.Xml.Serialization.XmlIgnore()> <Newtonsoft.Json.JsonIgnoreAttribute> Public Property publicInvoiceID As String
    Public Property publicURL As String
    Public Property invoiceStatus As eInvoiceStatus
    Public Property isOwner As Boolean

    Public Property totalValue As Decimal
    Public Property totalPaid As Decimal
    Public Property totalSent As Decimal
    Public Property recipient As Address.AddressView1
    Public Property toCustomer As Address.AddressView1
    Public Property toCustonmerCoinCode As String
    Public Property toCustomerFiatCode As String
    Public Property taskCreateDate As DateTime
    Public Property settleDate As DateTime

    Public Property toWalletAddress As String
    Public Property toCoinCode As String
    Public Property toNetwork As String
    Public Property markPaidDate As DateTime

    Public Property accountingID As Integer
    Public Property accountingSyncDate As DateTime
    Public Property accountingDocId As String

    Public Sub New()
        publicInvoiceID = Guid.NewGuid.ToString
        publicURL = HttpUtility.UrlEncode(Common.Encrypt(publicInvoiceID))
    End Sub
    Public Sub New(FillDefault As Boolean)
        If FillDefault Then
            Dim ActiveCustomer As Customer = SessionBasket.CurrentVisitor.ActiveCustomer
            Me.createDate = Now
            Me.dueDate = Now
            Me.invoiceDate = Now
            Me.expirationDate = Now.AddDays(7)

            toCustomerID = ActiveCustomer.ID
            'toAccountID = ActiveCustomer.EntryWallet.ID

            Dim key As Byte()
            ReDim key(25)
            Dim generator = System.Security.Cryptography.RandomNumberGenerator.Create()
            generator.GetBytes(key)

            publicInvoiceID = Guid.NewGuid.ToString ' Convert.ToBase64String(key)
            publicURL = HttpUtility.UrlEncode(Common.Encrypt(publicInvoiceID))

            toCustomer = New Address.AddressView1() With {.address1 = ActiveCustomer.address1,
                                                    .address2 = ActiveCustomer.address2,
                                                    .city = ActiveCustomer.city,
                                                    .state = ActiveCustomer.state,
                                                    .zip = ActiveCustomer.zip,
                                                    .country = ActiveCustomer.country,
                                                    .company = ActiveCustomer.company,
                                                    .phone = ActiveCustomer.phone,
                                                    .name = If(ActiveCustomer.company <> "", ActiveCustomer.company, ActiveCustomer.Name)}

            'paymentMethods = ActiveCustomer.AllCoins.Where(Function(x) x.Value.isBBNetwork = False AndAlso x.Value.isTronBlockchain = False).Select(Function(x) New InvoicePaymentMethod With {.coinCode = x.Value.CoinCode, .network = x.Value.Network, .id = 0, .status = eStatus.Invalid}).ToList
            isOwner = True

            payments = New List(Of InvoiceTransaction)
            items = New List(Of InvoiceV2Item)

            items.Add(New InvoiceV2Item() With {.id = -1,
                                                .status = eStatus.NewAdded,
                                                .item = "",
                                                .description = "",
                                                .qty = 1})
            id = -1
            status = eStatus.NewAdded
        End If
    End Sub
    Public Sub New(R As DataRow, ActiveCustomer As Customer, LoadFull As Boolean)
        Me.id = R("id")
        status = eStatus.Existing
        Me.createDate = Common.ConvertDate(R("createDate").ToString)
        Me.exchangeFee = Val(R("exchangeFee").ToString)
        Me.networkFee = Val(R("networkFee").ToString)
        Me.discount = Val(R("discount").ToString)
        Me.shipping = Val(R("shipping").ToString)
        Me.tax = Val(R("tax").ToString)
        Me.memo = R("memo").ToString
        Me.publicInvoiceID = R("publicInvoiceID").ToString
        Me.publicURL = HttpUtility.UrlEncode(Common.Encrypt(publicInvoiceID))

        Me.dueDate = Common.ConvertDate(R("dueDate").ToString)
        Me.invoiceDate = Common.ConvertDate(R("invoiceDate").ToString)
        Me.expirationDate = Common.ConvertDate(R("expirationDate").ToString)
        Me.toAccountID = Common.ConvertInteger(R("toAccountID").ToString)
        Me.toCustomerID = Common.ConvertInteger(R("customerID").ToString)
        Me.fromCustomerID = Common.ConvertInteger(R("fromCustomerID").ToString)
        taskCreateDate = Common.ConvertDate(R("taskCreateDate"))
        settleDate = Common.ConvertDate(R("settleDate"))
        toWalletAddress = R("bankID").ToString
        toCoinCode = R("bankName").ToString
        toNetwork = R("network").ToString

        accountingID = Common.ConvertInteger(R("accountingID"))
        accountingSyncDate = Common.ConvertDate(R(("accountingSyncDate")))
        accountingDocId = R("accountingDocId").ToString

        isOwner = ActiveCustomer IsNot Nothing AndAlso ActiveCustomer?.ID = toCustomerID

        totalSent = Common.ConvertDecimal(R("sentAmountFiat"))
        totalPaid = Common.ConvertDecimal(R("paidAmountFiat")) ' R.GetChildRows("Payments").Sum(Function(x) x("amountFiat"))
        totalValue = Common.ConvertDecimal(R("totalFiat")) ' R.GetChildRows("Items").Sum(Function(x) Val(x("amountFiat"))) + tax + shipping - discount
        'If exchangeFee > 0 Then
        '    totalValue += Math.Floor((exchangeFee / 100D * totalValue) * 100D) / 100D + networkFee
        'Else
        '    totalValue += networkFee
        'End If

        If Val(R("addressID")) > 0 Then
            recipient = New Address.AddressView1(SessionBasket.Addresses(Me.toCustomerID).Select("id=" & R("addressID"))(0))
        End If

        Dim rC = R.GetParentRow("Customer")
        toCustomer = New Address.AddressView1() With {.address1 = rC("address1").ToString,
                                                    .address2 = rC("address2").ToString,
                                                    .city = rC("city").ToString,
                                                    .state = rC("state").ToString,
                                                    .zip = rC("zip").ToString,
                                                    .country = rC("country").ToString,
                                                    .company = rC("company").ToString,
                                                    .phone = rC("phone").ToString
                                                   }
        If ActiveCustomer IsNot Nothing Then
            toCustomer.name = If(ActiveCustomer.company <> "", ActiveCustomer.company, ActiveCustomer.Name)
        End If
        toCustonmerCoinCode = rC("coinCode").ToString
        toCustomerFiatCode = rC("fiatCode").ToString

        Dim selectedPayment = R.GetChildRows("Methods").Where(Function(x) x("selectedByUser").ToString <> "").OrderByDescending(Function(x) x("selectedByUser")).FirstOrDefault


        If totalPaid >= totalValue Then
            Me.invoiceStatus = eInvoiceStatus.Paid
        ElseIf totalPaid > 0 Then
            If totalSent >= totalValue Then
                Me.invoiceStatus = eInvoiceStatus.PaidWithLoss
            ElseIf Me.expirationDate > Me.createDate AndAlso Me.expirationDate < Today Then
                Me.invoiceStatus = eInvoiceStatus.ExpiredPartialPaid
            Else
                Me.invoiceStatus = eInvoiceStatus.PartialPaid
            End If
        ElseIf Me.expirationDate > Me.createDate AndAlso Me.expirationDate < Today Then
            Me.invoiceStatus = eInvoiceStatus.Expired
        ElseIf Me.taskCreateDate.AddHours(3) > Now Then
            Me.markPaidDate = taskCreateDate
            Me.invoiceStatus = eInvoiceStatus.WaitingPayment
        ElseIf R("taskID").ToString <> "" AndAlso selectedPayment IsNot Nothing AndAlso Common.ConvertDate(selectedPayment("selectedByUser")).AddHours(3) > Now Then
            Me.markPaidDate = selectedPayment("selectedByUser")
            Me.invoiceStatus = eInvoiceStatus.WaitingPayment
        Else
            Me.invoiceStatus = eInvoiceStatus.NotPaid
        End If

        If LoadFull Then
            Me.items = New List(Of InvoiceV2Item)
            For Each RI As DataRow In R.GetChildRows("Items")
                Dim item As New InvoiceV2Item
                item.id = RI("id")
                item.item = RI("description").ToString
                item.qty = Common.ConvertInteger(RI("qty").ToString)
                item.description = RI("note").ToString
                item.price = Val(RI("amountFiat")) '(Val(RI("amountFiat")) / item.qty).ToString
                item.status = eStatus.Existing

                Me.items.Add(item)
            Next

            paymentMethods = New List(Of InvoicePaymentMethod)
            If selectedPayment IsNot Nothing Then
                Dim _coinList = Threading.Tasks.Task.Run(Async Function() Await SessionBasket.AllCoins).GetAwaiter().GetResult()
                Dim coin = _coinList.FindCoin(selectedPayment("coinCode").ToString, selectedPayment("network").ToString)
                paymentMethods.Add(New InvoicePaymentMethod() With {.id = selectedPayment("id"),
                                                        .coinCode = selectedPayment("coinCode").ToString,
                                                        .network = selectedPayment("network").ToString,
                                                        .walletAddress = selectedPayment("walletAddress").ToString,
                                                        .amount = (selectedPayment("amount") / CDec(Math.Pow(10, coin.Decimals))).ToString,
                                                        .status = eStatus.Existing})
            End If
            'For Each rP As DataRow In R.GetChildRows("Methods")
            '    paymentMethods.Add(New InvoicePaymentMethod() With {.id = rP("id"),
            '                                            .coinCode = rP("coinCode").ToString,
            '                                            .network = rP("network").ToString,
            '                                            .walletAddress = rP("walletAddress").ToString,
            '                                            .secretKeyID = rP("secretKeyID").ToString,
            '                                            .status = eStatus.Existing})
            'Next

            payments = New List(Of InvoiceTransaction)
            For Each rP As DataRow In R.GetChildRows("Payments")
                payments.Add(New InvoiceTransaction() With {.id = rP("id"),
                                                    .amountCoin = rP("amount"),
                                                    .amountFiat = rP("amountFiat")})
            Next
        End If

    End Sub

    Public Function toCoinCodeAsset() As ExchangeService.Asset
        Select Case toCoinCode.ToUpper
            Case "USDC"
                Return ExchangeService.Asset.USDC
            Case "USDT"
                Return ExchangeService.Asset.USDT
            Case "BTC"
                Return ExchangeService.Asset.BTC
            Case "ETH"
                Return ExchangeService.Asset.ETH
            Case "DOGE"
                Return ExchangeService.Asset.DOGE
            Case "LTC"
                Return ExchangeService.Asset.LTC
            Case Else
                Throw New Exception("Coincode not supported")
        End Select
    End Function

    Public Function CompareTo(other As InvoiceV2) As Integer Implements IComparable(Of InvoiceV2).CompareTo
        If (Me.invoiceStatus = eInvoiceStatus.Expired OrElse Me.invoiceStatus = eInvoiceStatus.ExpiredPartialPaid) AndAlso (other.invoiceStatus <> eInvoiceStatus.Expired AndAlso other.invoiceStatus <> eInvoiceStatus.ExpiredPartialPaid) Then
            Return 1
        ElseIf (Me.invoiceStatus <> eInvoiceStatus.Expired AndAlso Me.invoiceStatus <> eInvoiceStatus.ExpiredPartialPaid) AndAlso (other.invoiceStatus = eInvoiceStatus.Expired OrElse other.invoiceStatus = eInvoiceStatus.ExpiredPartialPaid) Then
            Return -1
        ElseIf (Me.invoiceStatus = eInvoiceStatus.Paid OrElse Me.invoiceStatus = eInvoiceStatus.PaidWithLoss OrElse Me.invoiceStatus = eInvoiceStatus.PartialPaid) AndAlso (other.invoiceStatus <> eInvoiceStatus.Paid AndAlso other.invoiceStatus <> eInvoiceStatus.PaidWithLoss AndAlso other.invoiceStatus <> eInvoiceStatus.PartialPaid) Then
            Return 1
        ElseIf (Me.invoiceStatus <> eInvoiceStatus.Paid AndAlso Me.invoiceStatus <> eInvoiceStatus.PaidWithLoss AndAlso Me.invoiceStatus <> eInvoiceStatus.PartialPaid) AndAlso (other.invoiceStatus = eInvoiceStatus.Paid OrElse other.invoiceStatus = eInvoiceStatus.PaidWithLoss OrElse other.invoiceStatus = eInvoiceStatus.PartialPaid) Then
            Return -1
        ElseIf Me.invoiceStatus = eInvoiceStatus.WaitingPayment AndAlso other.invoiceStatus <> eInvoiceStatus.WaitingPayment Then
            Return 1
        ElseIf Me.invoiceStatus <> eInvoiceStatus.WaitingPayment AndAlso other.invoiceStatus = eInvoiceStatus.WaitingPayment Then
            Return -1
        ElseIf Me.invoiceStatus = eInvoiceStatus.Paid AndAlso other.invoiceStatus <> eInvoiceStatus.Paid Then
            Return 1
        ElseIf Me.invoiceStatus <> eInvoiceStatus.Paid AndAlso other.invoiceStatus = eInvoiceStatus.Paid Then
            Return -1
        ElseIf Me.invoiceDate < other.invoiceDate Then
            Return 1
        ElseIf Me.invoiceDate > other.invoiceDate Then
            Return -1
        ElseIf Me.createDate < other.createDate Then
            Return 1
        ElseIf Me.createDate > other.createDate Then
            Return -1
        Else
            Return 0
        End If
    End Function

    Public Enum eInvoiceStatus As Integer
        None = 0
        Paid = 1
        NotPaid = 2
        Expired = 3
        PartialPaid = 4
        ExpiredPartialPaid = 5
        WaitingPayment = 6
        PaidWithLoss = 7
    End Enum
End Class
