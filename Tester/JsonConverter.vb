Imports System.Web
Imports GlobalStaffing

Public Class JsonConverter
    Private Sub butSaveInvoice_Click(sender As Object, e As EventArgs) Handles butSaveInvoice.Click
        Dim item As InvoiceV2Item

        Dim invoice As New InvoiceV2
        invoice.id = -1
        invoice.status = eStatus.NewAdded
        invoice.ExchangeFee = 0
        invoice.NetworkFee = 0
        invoice.Discount = 0
        invoice.Shipping = 0
        invoice.Tax = 0
        invoice.Memo = "invoice notes"
        invoice.Items = New List(Of InvoiceV2Item)

        item = New InvoiceV2Item
        item.ID = -1
        invoice.status = eStatus.NewAdded
        item.item = "item 1"
        item.Qty = 2
        item.Description = "notes 1"
        item.Price = 100
        invoice.Items.Add(item)

        item = New InvoiceV2Item
        item.ID = -1
        invoice.status = eStatus.NewAdded
        item.item = "item 2"
        item.Qty = 4
        item.Description = "notes 2"
        item.Price = 100
        invoice.Items.Add(item)

        invoice.DueDate = Today.AddDays(+1)
        invoice.InvoiceDate = Today
        invoice.ExpirationDate = Today.AddDays(+3)
        invoice.ToAccountID = 1
        invoice.ToCustomerID = 1
        invoice.FromCustomerID = 1


        'invoice.PaymentMethods = New List(Of InvoicePaymentMethod)
        'invoice.paymentMethods.Add(New InvoicePaymentMethod() With {.coinCode = "USDC",
        '                                                        .network = "ETH",
        '                                                        .walletAddress = "",
        '                                                        .secretKeyID = "",
        '                                                        .id = -1,
        '                                                        .status = eStatus.NewAdded})
        'invoice.paymentMethods.Add(New InvoicePaymentMethod() With {.coinCode = "BTC",
        '                                                        .network = "BTC",
        '                                                        .walletAddress = "",
        '                                                        .secretKeyID = "",
        '                                                        .id = -1,
        '                                                        .status = eStatus.NewAdded})
        invoice.Payments = New List(Of InvoiceTransaction)
        invoice.Payments.Add(New InvoiceTransaction() With {.ID = 1,
                                                    .AmountCoin = "100",
                                                    .AmountFiat = "100"})


        Clipboard.SetText(Newtonsoft.Json.JsonConvert.SerializeObject(invoice))
        Debug.Print(Newtonsoft.Json.JsonConvert.SerializeObject(invoice))

        Dim paymentRequest As New RequestInvoicePaymentInput With {.publicID = "yBQr5swGp3VF6nwm5D3hWsNJq/Q1CBmlUtNg9FOYCuadiSCW03ghf1qigPwoZSto", .amountFiat = 1000}
        Debug.Print(Newtonsoft.Json.JsonConvert.SerializeObject(paymentRequest))
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Dim MS = New IO.MemoryStream()
        Using file = New IO.FileStream("C:\Users\Nick\Downloads\invoice 10002 sent.pdf", IO.FileMode.Open, IO.FileAccess.Read)
            file.CopyTo(MS)
        End Using

        Dim assets As New List(Of NFTAsset)
        assets.Add(New NFTAsset With {.Name = "machine1", .SerialNumber = "serial1", .Description = "100th"})
        assets.Add(New NFTAsset With {.Name = "machine2", .SerialNumber = "serial2", .Description = "100th"})
        assets.Add(New NFTAsset With {.Name = "machine3", .SerialNumber = "serial3", .Description = "90th"})

        Dim owners As New List(Of NFTOwner)
        owners.Add(New NFTOwner With {.customerID = 3, .emailAddress = "xishnik19@yahoo.com", .ownershipPercent = 90})
        owners.Add(New NFTOwner With {.customerID = 14, .emailAddress = "myseo101@gmail.com", .ownershipPercent = 10})

        Dim fees As New List(Of NFTFeeDetail)
        fees.Add(New NFTFeeDetail With {.Description = "management", .valueP = 1})
        fees.Add(New NFTFeeDetail With {.Description = "hosting", .valueF = 20, .flatHarvestDriven = True})
        fees(0).extras = New List(Of NFTFeeDetailExtra)
        fees(0).extras.Add(New NFTFeeDetailExtra With {.name = "cooling", .value = .025})
        fees(0).extras.Add(New NFTFeeDetailExtra With {.name = "power", .value = 0.02})

        Dim req As New MintNFTInput
        req.Name = "s19 acics"
        req.LegalAgreementPDF = MS.ToArray
        req.Assets = assets
        req.owners = owners
        req.vendorFee = fees
        req.nftType = GlobalStaffingCrypto.Models.eNftContractType.WattumMiningMachine

        Clipboard.SetText(Newtonsoft.Json.JsonConvert.SerializeObject(req))
        Debug.Print(Newtonsoft.Json.JsonConvert.SerializeObject(req))

        Dim xmlserializer = New Xml.Serialization.XmlSerializer(GetType(List(Of NFTFeeDetail)))
        Dim xmlString = ""
        Dim emptyNamespaces = New Xml.Serialization.XmlSerializerNamespaces({Xml.XmlQualifiedName.Empty})
        Using strignWriter = New IO.StringWriter
            Dim writerSettings = New Xml.XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
            Using writer = Xml.XmlWriter.Create(strignWriter, writerSettings)
                xmlserializer.Serialize(writer, fees, emptyNamespaces)
                xmlString = strignWriter.ToString()

                Debug.Print(xmlString)
            End Using
        End Using

    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        Dim req As New SaveNFTInput
        req.id = 7
        req.harvestData = New List(Of NFTHarvestData)
        req.harvestData.Add(New NFTHarvestData With {.type = eNFTHarvestDataType.viaBTC, .accessKey = "f19f4c7755e64bd78ae664ebf9bda058", .userID = "1036779"})

        Clipboard.SetText(Newtonsoft.Json.JsonConvert.SerializeObject(req))
        Debug.Print(Newtonsoft.Json.JsonConvert.SerializeObject(req))
    End Sub
End Class