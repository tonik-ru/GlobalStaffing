IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='customerClosing')
begin

CREATE TABLE [dbo].[customerClosing](
	[id] [INT] IDENTITY(1,1) NOT NULL,
	[createdByUserId] [INT] NULL,
	[customerId] [INT] NOT NULL,
	[dt] [DATETIME] NOT NULL,
	[gasStationBalanceFiat] [MONEY] NOT NULL,
	[gasStationTransactionId] [INT] NOT NULL,
	[closingFinishDt] [DATETIME] NULL,
	[estimatedWithdrawalFeeFiat] [MONEY] NOT NULL,
	[gasReplenishmentTransactionId] [INT] NULL,
	[confirmStatus] [INT] NOT NULL,
 CONSTRAINT [PK_customerClosing] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[customerClosing] ADD  CONSTRAINT [DF_customerClosing_gasStationBalanceFiat]  DEFAULT ((0)) FOR [gasStationBalanceFiat]
ALTER TABLE [dbo].[customerClosing] ADD  CONSTRAINT [DF_customerClosing_gasStationTransactionId]  DEFAULT ((0)) FOR [gasStationTransactionId]
ALTER TABLE [dbo].[customerClosing] ADD  CONSTRAINT [DF_customerClosing_estimatedWithdrawalFeeFiat]  DEFAULT ((0)) FOR [estimatedWithdrawalFeeFiat]


CREATE TABLE [dbo].[customerClosingDetails](
	[id] [INT] IDENTITY(1,1) NOT NULL,
	[customerClosingId] [INT] NOT NULL,
	[amountCoin] [DECIMAL](38, 18) NOT NULL,
	[amountFiat] [MONEY] NOT NULL,
	[withdrawalAddress] [NVARCHAR](128) NULL,
	[transactionId] [INT] NULL,
	[balanceAmountCoin] [DECIMAL](38, 18) NOT NULL,
	[balanceAmountFiat] [MONEY] NOT NULL,
	[customerAppId] [INT] NOT NULL,
 CONSTRAINT [PK_customerClosingDetails] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[customerClosingDetails] ADD  CONSTRAINT [DF_customerClosingDetails_amountCoint]  DEFAULT ((0)) FOR [amountCoin]
ALTER TABLE [dbo].[customerClosingDetails] ADD  CONSTRAINT [DF_customerClosingDetails_amountFiat]  DEFAULT ((0)) FOR [amountFiat]
ALTER TABLE [dbo].[customerClosingDetails] ADD  CONSTRAINT [DF_customerClosingDetails_balanceAmountCoin]  DEFAULT ((0)) FOR [balanceAmountCoin]
ALTER TABLE [dbo].[customerClosingDetails] ADD  CONSTRAINT [DF_customerClosingDetails_balanceAmountFiat]  DEFAULT ((0)) FOR [balanceAmountFiat]
ALTER TABLE [dbo].[customerClosingDetails]  WITH CHECK ADD  CONSTRAINT [FK_customerClosingDetails_customerClosing] FOREIGN KEY([customerClosingId])
REFERENCES [dbo].[customerClosing] ([id])
ALTER TABLE [dbo].[customerClosingDetails] CHECK CONSTRAINT [FK_customerClosingDetails_customerClosing]

END
GO

CREATE OR ALTER PROCEDURE [dbo].[spSaveCustomerClosing]
	@id INT,
	@customerClosingId INT,
	@amountCoin DECIMAL(38, 18) = NULL,
	@amountFiat MONEY = NULL,
	@withdrawalAddress NVARCHAR(128) = NULL,
	@transactionId INT = NULL,
	@balanceAmountCoin DECIMAL(38, 18) = NULL,
	@balanceAmountFiat MONEY = NULL,
	@customerAppId INT = NULL,
	@confirmStatus INT = NULL
AS
BEGIN
	SET NOCOUNT ON;

	IF @id <= 0
	BEGIN
		INSERT INTO dbo.customerClosingDetails
		(
		    customerClosingId,
		    amountCoin,
		    amountFiat,
		    withdrawalAddress,
		    transactionId,
		    balanceAmountCoin,
		    balanceAmountFiat,
		    customerAppId,
		    confirmStatus
		)
		VALUES
		(   @customerClosingId,
		    @amountCoin,
		    @amountFiat,
		    @withdrawalAddress,
		    @transactionId,
		    @balanceAmountCoin,
		    @balanceAmountFiat,
		    @customerAppId,
		    @confirmStatus
		 )

		 SELECT @id = SCOPE_IDENTITY()
	END
	ELSE
    BEGIN
		UPDATE dbo.customerClosingDetails
		SET amountCoin = ISNULL(@amountCoin, amountCoin),
			amountFiat = ISNULL(@amountFiat, amountFiat),
			withdrawalAddress = ISNULL(@withdrawalAddress, withdrawalAddress),
			transactionId = ISNULL(@transactionId, transactionId),
			balanceAmountCoin = ISNULL(@balanceAmountCoin, balanceAmountCoin),
			balanceAmountFiat = ISNULL(@balanceAmountFiat, balanceAmountFiat),
			customerAppId = ISNULL(@customerAppId, customerAppId),
			confirmStatus = ISNULL(@confirmStatus, confirmStatus)
			WHERE id = @id
	END

	SELECT @id AS id
    
END

GO


CREATE OR ALTER PROCEDURE [dbo].[spSaveCustomerClosingDetails]
    @id AS INT,
	@customerClosingId INT = NULL,
	@amountCoin DECIMAL(38, 18) = NULL,
	@amountFiat MONEY = NULL,
	@withdrawalAddress NVARCHAR(128) = NULL,
	@transactionId INT = NULL,
	@balanceAmountCoin DECIMAL(38, 18) = NULL,
	@balanceAmountFiat MONEY = NULL,
	@customerAppId INT = NULL

AS
BEGIN
	SET NOCOUNT ON

	IF @id <= 0
	BEGIN
		INSERT INTO dbo.customerClosingDetails
		(
		    customerClosingId,
		    amountCoin,
		    amountFiat,
		    withdrawalAddress,
		    transactionId,
		    balanceAmountCoin,
		    balanceAmountFiat,
		    customerAppId
		)
		VALUES
		(   @customerClosingId,
		    @amountCoin,
		    @amountFiat,
		    @withdrawalAddress,
		    @transactionId,
		    @balanceAmountCoin,
		    @balanceAmountFiat,
		    @customerAppId
		    )
		SELECT @ID = SCOPE_IDENTITY()
    END
	ELSE
    BEGIN
		UPDATE dbo.customerClosingDetails
		SET amountCoin = ISNULL(@amountCoin, amountCoin),
			amountFiat = ISNULL(@amountFiat, amountFiat),
			withdrawalAddress = ISNULL(@withdrawalAddress, withdrawalAddress),
			transactionId = ISNULL(@transactionId, transactionId),
			balanceAmountCoin = ISNULL(@balanceAmountCoin, balanceAmountCoin),
			balanceAmountFiat = ISNULL(@balanceAmountFiat, balanceAmountFiat),
			customerAppId = ISNULL(@customerAppId, customerAppId)
		WHERE id = @id
    END

	SELECT @id AS id
END
GO


CREATE OR ALTER PROCEDURE [dbo].[spGetCustomerClosings]
	@id INT = null,
	@confirmStatus INT = null
AS
BEGIN
	SET NOCOUNT ON;

	declare @idTable table (id int)

	INSERT INTO @idTable (id)
	SELECT cc.id
    FROM dbo.customerClosing cc
    WHERE (@id IS NULL OR cc.id = @id)
          AND (@confirmStatus IS NULL OR cc.confirmStatus = @confirmStatus OR (@confirmStatus = -1 AND cc.confirmStatus IN (1,2,3,4)));

	SELECT * FROM dbo.customerClosing cc
	WHERE cc.id IN (SELECT ids.id FROM @idTable ids);

	SELECT * FROM dbo.customerClosingDetails cd
	WHERE cd.customerClosingId IN (SELECT ids.id FROM @idTable ids);
END

GO