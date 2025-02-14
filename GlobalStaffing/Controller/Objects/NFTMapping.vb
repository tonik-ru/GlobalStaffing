Public Class NFTMapping
    Public Property nftID As Integer
    Public Property serviceAppID As Integer
    Public Property serviceCustomerID As Integer
    Public Property serviceAddress As String
    Public Property serviceCoinCode As String
    Public Property serviceNetwork As String
    Public Property serviceFee As Decimal
    Public Property contractTokenId As Integer
    Public Property hostCustomerID As Integer
    Public Property grossFee As Decimal
    Public Property grossAddress As String

    Public Property deposits As New List(Of Deposit)
    Public Property holders As New List(Of Holder)

    Public Sub New()
    End Sub

    Public Sub New(R As DataRow)
        nftID = R("id")

        deposits = R.GetChildRows("deposits").Select(Function(x)
                                                         Return New Deposit With {
                                                        .depositAppID = Common.ConvertInteger(x("depositAppID")),
                                                        .depositCustomerID = Common.ConvertInteger(x("depositCustomerID")),
                                                        .depositCoinCode = x("depositCoinCode").ToString,
                                                        .depositNetwork = x("depositNetwork").ToString,
                                                        .depositAddress = x("depositAddress").ToString()
                                                        }
                                                     End Function).ToList


        serviceAppID = Common.ConvertInteger(R("serviceAppID"))
        serviceCustomerID = Common.ConvertInteger(R("serviceCustomerID"))
        serviceAddress = R("serviceAddress").ToString
        serviceCoinCode = R("serviceCoinCode").ToString
        serviceNetwork = R("serviceNetwork").ToString
        grossFee = Common.ConvertDecimal(R("grossFee"))
        grossAddress = R("grossWallet").ToString

        serviceFee = Common.ConvertDecimal(R("serviceFee"))
        contractTokenId = Common.ConvertInteger(R("contractTokenId"))

        hostCustomerID = Common.ConvertInteger(R("hostCustomerID"))

        Dim rows = R.GetChildRows("holder")
        For Each rr In rows
            Dim h As New Holder With {
                    .customerAppID = Common.ConvertInteger(rr("customerAppID")),
                    .customerCustomerID = Common.ConvertInteger(rr("customerCustomerID")),
                    .customerAddress = rr("customerAddress").ToString,
                    .customerCoinCode = rr("customerCoinCode").ToString,
                    .customerNetwork = rr("customerNetwork").ToString,
                    .ownership = Common.ConvertInteger(rr("ownership"))
                }
            holders.Add(h)
        Next
    End Sub

    Public Class Holder
        Public Property customerAppID As Integer
        Public Property customerCustomerID As Integer
        Public Property customerAddress As String
        Public Property customerCoinCode As String
        Public Property customerNetwork As String
        Public Property ownership As Integer
    End Class

    Public Class Deposit
        Public Property depositAppID As Integer
        Public Property depositCustomerID As Integer
        Public Property depositAddress As String
        Public Property depositCoinCode As String
        Public Property depositNetwork As String

    End Class
End Class
