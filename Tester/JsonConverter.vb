Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Web
Imports System.Xml
Imports System.Xml.Serialization
Imports GlobalStaffing

Public Class JsonConverter
    Private Sub butSaveInvoice_Click(sender As Object, e As EventArgs) Handles butSaveInvoice.Click
        Dim item As InvoiceV2Item

        Dim invoice As New InvoiceV2
        invoice.id = -1
        invoice.status = eStatus.NewAdded
        invoice.exchangeFee = 0
        invoice.networkFee = 0
        invoice.discount = 0
        invoice.shipping = 0
        invoice.tax = 0
        invoice.memo = "invoice notes"
        invoice.items = New List(Of InvoiceV2Item)

        item = New InvoiceV2Item
        item.id = -1
        invoice.status = eStatus.NewAdded
        item.item = "item 1"
        item.qty = 2
        item.description = "notes 1"
        item.price = 100
        invoice.items.Add(item)

        item = New InvoiceV2Item
        item.id = -1
        invoice.status = eStatus.NewAdded
        item.item = "item 2"
        item.qty = 4
        item.description = "notes 2"
        item.price = 100
        invoice.items.Add(item)

        invoice.dueDate = Today.AddDays(+1)
        invoice.invoiceDate = Today
        invoice.expirationDate = Today.AddDays(+3)
        invoice.toAccountID = 1
        invoice.toCustomerID = 1
        invoice.fromCustomerID = 1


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
        invoice.payments = New List(Of InvoiceTransaction)
        invoice.payments.Add(New InvoiceTransaction() With {.id = 1,
                                                    .amountCoin = "100",
.amountFiat = "100"})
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
        fees(0).extras.Add(New NFTFeeDetailExtra With {.name = "cooling", .value = 0.025
        })
        fees(0).extras.Add(New NFTFeeDetailExtra With {.name = "power", .value = 0.02})

        Dim req As New MintNFTInput
        req.name = "s19 acics"
        req.legalAgreementPDF = MS.ToArray
        req.assets = assets
        req.owners = owners
        req.vendorFee = fees
        req.nftType = GlobalStaffingCrypto.Models.eNftContractType.viaBTC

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
        req.harvestData.Add(New NFTHarvestData(eNFTHarvestDataType.viaBTC, "BTC") With {.type = eNFTHarvestDataType.viaBTC, .accessKey = "f19f4c7755e64bd78ae664ebf9bda058", .userID = "1036779"})

        Clipboard.SetText(Newtonsoft.Json.JsonConvert.SerializeObject(req))
        Debug.Print(Newtonsoft.Json.JsonConvert.SerializeObject(req))



        'fix harvestdata html
        Dim CN = New SqlConnection(ConfigurationManager.ConnectionStrings("db").ConnectionString)
        Dim DS = GlobalStaffing.DB.ExecuteDS(CN, $"spGetNFT", {})
        For Each R In DS.Tables(0).Rows
            Dim serializer As New XmlSerializer(GetType(List(Of NFTHarvestData)))
            Dim harvestList As List(Of NFTHarvestData)
            Using temp = New IO.StringReader(R("harvestData").ToString)
                harvestList = CType(serializer.Deserialize(temp), List(Of NFTHarvestData))
            End Using
            If harvestList(0).coinCode = "" Then
                Select Case harvestList(0).type
                    Case eNFTHarvestDataType.viaBTC
                        If R("name").ToString.StartsWith("BTC") Then
                            harvestList(0).coinCode = "BTC"
                        Else
                            harvestList(0).coinCode = "LTC"
                        End If
                    Case eNFTHarvestDataType.eZil
                        harvestList(0).coinCode = "ZIL"
                    Case eNFTHarvestDataType.Antpool
                        harvestList(0).coinCode = "KDA"
                End Select
                harvestList(0).SetPoolAttributes()
            End If

            Dim xmlserializer = New XmlSerializer(GetType(List(Of NFTHarvestData)))
            Dim xml = ""
            Dim emptyNamespaces = New XmlSerializerNamespaces({XmlQualifiedName.Empty})
            Using strignWriter = New IO.StringWriter
                Dim writerSettings = New XmlWriterSettings() With {.Indent = False, .OmitXmlDeclaration = True}
                Using writer = XmlWriter.Create(strignWriter, writerSettings)
                    xmlserializer.Serialize(writer, harvestList, emptyNamespaces)
                    xml = strignWriter.ToString()
                End Using
            End Using

            GlobalStaffing.DB.ExecuteDT(CN, $"spSaveNFT", New SqlParameter() {New SqlParameter("@id", R("id")), New SqlParameter("@harvestData", xml)}, True)
        Next
    End Sub
End Class