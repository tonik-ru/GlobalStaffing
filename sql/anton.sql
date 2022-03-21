CREATE OR ALTER PROCEDURE spFindUnclaimedTransactionsForInvoice @invoiceId AS INT
   ,@deviationPercent FLOAT = 10
AS
BEGIN
    DECLARE @startDate DATETIME
       ,@endDate DATETIME
       ,@invoiceDate DATETIME
       ,@customerId INT
       ,@sumFiat MONEY
       ,@destinationWallet NVARCHAR(64);

	IF EXISTS (SELECT * FROM dbo.transactions tx WHERE tx.externalPrivateInvoiceID = @invoiceId)
		THROW 55001, 'Invoice already paid', 1;
	IF NOT EXISTS (SELECT * FROM dbo.payoutInvoice p WHERE p.id = @invoiceId)
		THROW 55001, 'Invoice not found', 1;

	DECLARE @foundTransactions TABLE (id INTEGER, matchPercent INT);

    SELECT @destinationWallet = app.bankID
       ,@startDate = i.createDate
       ,@endDate = DATEADD(DAY, 1, i.createDate)
       ,@customerId = i.customerID
    FROM payoutInvoice i
        INNER JOIN customerAccount a ON a.id = i.toAccountID
        INNER JOIN vCustomerApp app ON app.customerID = a.customerID
                                       AND app.groupID = a.appGroupID
        INNER JOIN customer c ON c.id = a.customerID
    WHERE i.id = @invoiceId;

    SELECT @sumFiat = SUM(pii.amountFiat * pii.qty)
    FROM dbo.payoutInvoiceItem pii
    WHERE pii.invoiceID = @invoiceId;

    --take transactions without last 4 digits
    INSERT INTO @foundTransactions (matchPercent, id)
    SELECT DISTINCT 100
       ,tx.id
    FROM dbo.transactions tx
        INNER JOIN dbo.payoutInvoicePaymentMethod pipm ON pipm.invoiceID = @invoiceId
                                                          AND tx.toCoinCode = pipm.coinCode
        INNER JOIN dbo.coin c ON c.code = pipm.coinCode
    WHERE tx.createDate > @startDate
          AND tx.externalPublicInvoiceID IS NULL
          AND tx.type = 1
          AND tx.customerID = @customerId
          AND tx.toWallet = @destinationWallet
          AND (ROUND(tx.toAmount, c.decimals - 4) = ROUND(pipm.amount / POWER(10.0, c.decimals), c.decimals - 4));


    INSERT INTO @foundTransactions (matchPercent, id)
    SELECT DISTINCT 80
       ,tx.id
    FROM dbo.transactions tx
    WHERE tx.createDate > @startDate
          AND tx.createDate < @endDate
          AND tx.externalPublicInvoiceID IS NULL
          AND tx.type = 1
          AND tx.toWallet = @destinationWallet
          AND tx.toAmountFiat > @sumFiat * (100 - @deviationPercent) / 100
          AND tx.toAmountFiat < @sumFiat * (100 + @deviationPercent) / 100
          AND NOT EXISTS (SELECT * FROM @foundTransactions f WHERE f.id = tx.id);

    SELECT f.matchPercent
       ,tx.id
       ,tx.txID
       ,tx.fromCoinCode AS CoinCode
       ,tx.network
       ,tx.toAmount AS Amount
       ,tx.toAmountFiat AS AmountFiat
    FROM @foundTransactions f
        INNER JOIN dbo.transactions tx ON tx.id = f.id;
END;


GO
