Imports System.Data.SqlClient
Imports GlobalStaffing
Imports GlobalStaffing.Biz
Imports GlobalStaffing.DbAccess
Imports GlobalStaffingCrypto

Public Class MigrateCustomerFromWyre
    Private CN As SqlConnection = DbConnectionFactory.CreateConnection()
    Private currentStatus As String

    Private Async Sub btnMigrate_Click(sender As Object, e As EventArgs) Handles btnMigrate.Click
        Dim cs = GlobalStaffing.Biz.Services.ServiceFactory.GetCustomerService()
        Dim ids = Split(txtCustomerId.Text, ",")
        Dim count = 0
        Timer1.Start()

        Await CreateMasterWallet()

        For Each id In ids
            count += 1
            currentStatus = $"{count} / {ids.Count} - id: " & id
            Application.DoEvents()
            Dim customer = Await cs.GetById(Integer.Parse(id))
            Dim apps = SessionBasket.Apps(customer.ID).Select.Select(Function(x) New CustomerApp(x, "")).ToList()
            Dim processedAppIds = New HashSet(Of Integer)()

            For Each app In apps
                If processedAppIds.Contains(app.ID) Then Continue For
                If app.Provider <> eNetworkProvider.Blockchain Then Continue For
                If app.Network <> "ETH" Then Continue For
                If String.IsNullOrEmpty(app.secretKeyID) Then Continue For
                If String.IsNullOrEmpty(app.bbWallet) Then Continue For

                Dim allCoins = Await SessionBasket.AllCoins()
                Dim coin = allCoins.FindCoin(app.bankName, app.Network)

                'Dim wallets = Await WalletPoolMgr.GetWalletsV2Async(New CryptoCoin With {.CoinCode = app.bankName, .Network = app.Network}, Nothing).ConfigureAwait(False)
                'Dim w = wallets.First()

                Dim w = Await GlobalStaffingCrypto.Crypto.CreateWallet(coin)
                Dim key = Await GlobalStaffing.Common.SaveVaultStringAsync(w.privateKey)
                'Dim w = New With {.address = "0x000001"}
                'Dim key = New With {.EncodedKey = "0x000002"}

                Dim sameAddressApps = apps.Where(Function(x) String.Compare(x.bankID, app.bankID, True) = 0).ToList()
                'If sameAddressApps.Count = 1 Then Continue For

                For Each app2 In sameAddressApps
                    Await CloneCustomerApp(app2, w.address, key.EncodedKey)
                    processedAppIds.Add(app2.ID)
                Next
            Next
            Await AssignPool(customer.ID)

            SessionBasket.Apps(id) = Nothing
        Next
        currentStatus = ""
        Timer1.Stop()
        MessageBox.Show("User migrated")

    End Sub

    Private Async Function AssignPool(customerId As Integer) As Task
        Dim pl = ParametersList.Create("id", customerId) _
            .Add("reserveId", 1)
        Await DB.ExecuteNonQueryAsync(CN, "UPDATE dbo.customer SET reserveID = @reserveId WHERE id=@id", pl)
    End Function

    Private Async Function CloneCustomerApp(app As CustomerApp, newAddress As String, secretKeyId As String) As Task
        Dim dsProfiles = Await SessionBasket.ProfilesForCustomerAsync(app.customerID).ConfigureAwait(False)
        Dim p = dsProfiles.Tables(0).Select("incomingTransfer=1", "id").Select(Function(x) New DestinationProfile(x)).FirstOrDefault()
        If p Is Nothing Then
            Return
        End If

        Dim allCoins = Await SessionBasket.AllCoins().ConfigureAwait(False)
        Dim coin = allCoins.FindCoin(app.bankName, app.Network)

        Dim cs = Biz.Services.ServiceFactory.GetCustomerService()
        Dim balance = Await cs.GetAvailableBalanceAsync(app.customerID, app.bankID, app.bankName, False).ConfigureAwait(False)
        Dim balanceFiat = Await CoinRates.GetAmountFromCoinAsync(app.bankName, "USD", balance.AmountCoin)

        Dim newName = app.name
        If app.bankID.Length >= 5 Then
            Dim addressEnd = app.bankID.Substring(app.bankID.Length - 5)
            Dim p1 = app.name.LastIndexOf(addressEnd)
            If p1 <> -1 Then
                newName = app.name.Substring(0, p1) & newAddress.Substring(newAddress.Length - 5)
            End If
        End If
        Dim sql = "
DECLARE @newId INT
--    ,@balance decimal(38,18)
--    ,@fromAmount decimal(38,18)
--    ,@toAmount decimal(38,18)
    ,@id INT = -1;

BEGIN TRANSACTION

BEGIN TRY

--update FromWallet for pending transactions
UPDATE dbo.transactions SET fromWallet=@newAddress WHERE fromWallet=@oldWallet AND customerID=@custId AND (confirmStatus=1 OR (confirmStatus=6 AND exchangeTicketID IS NULL));

--don't use v2 here
--SELECT @balance = b.amountCoin FROM ftAvailableBalanace (@custId, @oldWallet, 0, @coinCode, 1) b;

--create App
INSERT INTO dbo.customerApp
(
    customerID,
    name,
    exchangeID,
    apiKey,
    secretKeyID,
    signerKeyID,
    bankID,
    bankName,
    plaidID,
    cardExternalID,
    wyreUserID,
    autoReplinish,
    createDate,
    deleteDate,
    updateDate,
    updateBy,
    locked,
    lockedType,
    investTypeID,
    investAccountID,
    investAccessKey,
    investSecretKeyID,
    investUsername,
    investPassword,
    proxyID,
    groupID,
    archiveDate,
    archiveScanDate,
    archiveLastTransferDate,
    recreateInterval,
    recreateCheckDate,
    lastBlock,
    autoReplinishMinTrigger,
    autoReplinishAmount,
    multisig,
    useIntermediate,
    clearGas,
    tag,
    network,
    bbWallet,
    bbSecretKeyID,
    secretKeyExposedDate,
    secretKeyExposedBy,
    forwardToGroupID,
    providerId,
    providerData
)
SELECT a.customerID,
       @name,
       a.exchangeID,
       a.apiKey,
       @secretKeyId,
       a.signerKeyID,
       @newAddress,
       a.bankName,
       a.plaidID,
       a.cardExternalID,
       a.wyreUserID,
       a.autoReplinish,
       GETDATE(),
       a.deleteDate,
       null,
       null,
       a.locked,
       a.lockedType,
       a.investTypeID,
       a.investAccountID,
       a.investAccessKey,
       a.investSecretKeyID,
       a.investUsername,
       a.investPassword,
       a.proxyID,
       a.groupID,
       a.archiveDate,
       a.archiveScanDate,
       a.archiveLastTransferDate,
       a.recreateInterval,
       a.recreateCheckDate,
       a.lastBlock,
       a.autoReplinishMinTrigger,
       a.autoReplinishAmount,
       a.multisig,
       a.useIntermediate,
       a.clearGas,
       a.tag,
       a.network,
       a.bbWallet,
       a.bbSecretKeyID,
       a.secretKeyExposedDate,
       a.secretKeyExposedBy,
       a.forwardToGroupID,
       0,
       null FROM dbo.customerApp a
WHERE a.id = @appId;

SELECT @newId = SCOPE_IDENTITY();

--redirect Nft to a new app
--UPDATE dbo.customerNftDepositApps SET depositAppID=@newId WHERE depositAppID=@appId;

if @fromAmount <> 0
BEGIN
    --select @fromAmount = @balance, @toAmount = @balance
    EXEC dbo.spSaveTransaction @id=@id, @customerID=@customerID, @createBy=@createBy, @confirmStatus=@confirmStatus, @confirmDate=@confirmDate, @fromWallet=@fromWallet, @toWallet=@toWallet, @fromCoinCode=@fromCoinCode, @toCoinCode=@toCoinCode, @fromAmount=@fromAmount, @toAmount=@toAmount, @txID=@txID, @type=@type, @destinationProfileID=@destinationProfileID, @fromAmountFiat=@fromAmountFiat, @toAmountFiat=@toAmountFiat, @transactionSpeeed=@transactionSpeeed, @fromWalletBB=@fromWalletBB, @toWalletBB=@toWalletBB
END

--mark app archived
UPDATE dbo.customerApp SET archiveDate = GETDATE() WHERE id = @appId;

--create customerReserveWallet
INSERT INTO dbo.customerReserveWallet
(
    reserveID,
    address,
    privateKeyID,
    coinCode,
    network
)
VALUES
(   1, -- reserveID - int
    @newAddress, -- address - nvarchar(50)
    @secretKeyId, -- privateKeyID - nvarchar(500)
    @coinCode, -- coinCode - nvarchar(10)
	'ETH' -- network - nvarchar(20)
)

COMMIT
END TRY
BEGIN CATCH   
    DECLARE @ErrorMessage NVARCHAR(4000);
    DECLARE @ErrorSeverity INT;
    DECLARE @ErrorState INT;

    SELECT
        @ErrorMessage = ERROR_MESSAGE(),
        @ErrorSeverity = ERROR_SEVERITY(),
        @ErrorState = ERROR_STATE();

    ROLLBACK

    -- Use RAISERROR inside the CATCH block to return error
    -- information about the original error that caused
    -- execution to jump to the CATCH block.
    RAISERROR (@ErrorMessage, -- Message text.
               @ErrorSeverity, -- Severity.
               @ErrorState -- State.
               );
END CATCH
"

        Dim pl = DbAccess.ParametersList.Create("appId", app.ID) _
            .Add("newAddress", newAddress) _
            .Add("secretKeyId", secretKeyId) _
            .Add("oldWallet", app.bankID) _
            .Add("custId", app.customerID) _
            .Add("coinCode", app.bankName) _
            .Add("@customerID", app.customerID) _
            .Add("@createBy", DBNull.Value) _
            .Add("@confirmStatus", eTransactionStatus.Complete) _
            .Add("@confirmDate", Now) _
            .Add("@fromWallet", app.bankID) _
            .Add("@toWallet", newAddress) _
            .Add("@fromCoinCode", coin.CoinCode) _
            .Add("@toCoinCode", coin.CoinCode) _
            .Add("@txID", "archive transfer") _
            .Add("@type", eTransactionType.Transfer) _
            .Add("@destinationProfileID", p.ID) _
            .Add("@fromAmount", balance.AmountCoin) _
            .Add("@fromAmountFiat", balanceFiat) _
            .Add("@toAmount", balance.AmountCoin) _
            .Add("@toAmountFiat", balanceFiat) _
            .Add("@transactionSpeeed", eTransferSpeed.Fast) _
            .Add("@fromWalletBB", app.bbWallet) _
            .Add("@toWalletBB", app.bbWallet) _
            .Add("@name", newName)
        '.Add("@fromAmount", amount) _

        Try
            Await DB.ExecuteNonQueryAsync(CN, sql, pl).ConfigureAwait(False)
        Catch ex As Exception
            MessageBox.Show(ex.ToString(), $"AppId: {app.ID}", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try

    End Function

    Private Async Function CreateMasterWallet() As Task
        Dim createdWallets = New List(Of ReserveWallet)()
        Dim pool = Await ReservePoolMgr.LoadReservePoolByIdAsync(1)

        Dim allCoins = Await SessionBasket.AllCoins()
        Dim nativeCoin = allCoins.First(Function(x) x.Network = "ETH" AndAlso x.IsNative)

        Dim wInfo = Await GlobalStaffingCrypto.Crypto.CreateWallet(nativeCoin)
        Dim key = Await GlobalStaffing.Common.SaveVaultStringAsync(wInfo.privateKey)
        'Dim key = New With {.EncodedKey = wInfo.privateKey}

        Dim netCoins = allCoins.Where(Function(x) x.Network = "ETH").ToList()
        For Each c In netCoins
            'we want walletsRequired only for USDC, for ETH lets create only 2 wallets

            Dim pl = ParametersList.Create("id", -1) _
                .Add("reserveID", 1) _
                .Add("address", wInfo.address) _
                .Add("privateKeyID", key.EncodedKey) _
                .Add("coinCode", c.CoinCode) _
                .Add("network", c.Network) _
                .Add("preferred", 2)

            Dim dt = Await DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pl)
            Dim w2 = dt.Select().Select(Function(x) New ReserveWallet(x)).FirstOrDefault()
            createdWallets.Add(w2)
        Next

        Dim oldMasterWallets = pool.Wallets.Where(Function(x) x.Preferred = 1 AndAlso x.network = "ETH").ToList()
        For Each w In oldMasterWallets
            Await MarkWalletAsPreferred(w, 0)
        Next

        For Each w In createdWallets
            Await MarkWalletAsPreferred(w, 1)
        Next
    End Function

    Private Async Function MarkWalletAsPreferred(w As ReserveWallet, preferred As Integer) As Task
        Dim pl = ParametersList.Create("id", w.ID) _
            .Add("preferred", preferred)

        Dim dt = Await DB.ExecuteDTAsync(CN, "spSaveCustomerReserveWallet", pl)
    End Function

    Private Sub txtCustomerId_TextChanged(sender As Object, e As EventArgs) Handles txtCustomerId.TextChanged

    End Sub

    Private Sub txtCustomerId_KeyUp(sender As Object, e As KeyEventArgs) Handles txtCustomerId.KeyUp
        If e.Control AndAlso e.KeyCode = Keys.V Then
            txtCustomerId.Text = Clipboard.GetText.Replace(vbCrLf, ",")
            e.Handled = True
        End If
    End Sub

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        Label2.Text = currentStatus
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs)

    End Sub
End Class