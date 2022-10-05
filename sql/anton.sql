IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='coinRate')
begin

CREATE TABLE [dbo].[coinRate](
	[baseAsset] [NVARCHAR](10) NOT NULL,
	[quoteAsset] [NVARCHAR](10) NOT NULL,
	[dt] [datetime] NOT NULL,
	[rate] [DECIMAL](38, 18) NOT NULL,
 CONSTRAINT [PK_coinRate_1] PRIMARY KEY CLUSTERED 
(
	[baseAsset] ASC,
	[quoteAsset] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

end
GO


IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='coinHistoryRate')
begin

CREATE TABLE [dbo].[coinHistoryRate](
	[baseAsset] [nvarchar](10) NOT NULL,
	[quoteAsset] [nvarchar](10) NOT NULL,
	[dt] [datetime] NOT NULL,
	[rate] [decimal](38, 18) NOT NULL,
 CONSTRAINT [PK_coinHistoryRate] PRIMARY KEY CLUSTERED 
(
	[baseAsset] ASC,
	[quoteAsset] ASC,
	[dt] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

end

GO

CREATE OR ALTER PROCEDURE [dbo].[spSaveCoinRates]
	@date AS DATETIME,
	@json AS NVARCHAR(MAX)
AS
BEGIN
	SET NOCOUNT ON;

	 /*
	 INSERT INTO dbo.coinHistoryRate
	 (
	     baseAsset,
	     quoteAsset,
	     dt,
	     rate
	 )
    SELECT j.BaseAsset
        ,j.QuoteAsset
        ,@date
        ,j.Rate
    FROM
        OPENJSON(@json)
        WITH
            (BaseAsset NVARCHAR(10)
            ,QuoteAsset NVARCHAR(10)
            ,Rate DECIMAL(38, 18)) j;
	*/
	
	MERGE dbo.coinRate AS cr
    USING ( SELECT j.BaseAsset
        ,j.QuoteAsset
        ,@date Dt
        ,j.Rate
    FROM
        OPENJSON(@json)
        WITH
            (BaseAsset NVARCHAR(10)
            ,QuoteAsset NVARCHAR(10)
            ,Rate DECIMAL(38, 18)) j ) as src 
    ON (cr.quoteAsset = src.QuoteAsset AND cr.baseAsset = src.BaseAsset)  
    WHEN MATCHED AND src.Dt > cr.dt THEN
        UPDATE SET dt = @date, cr.rate = src.Rate
    WHEN NOT MATCHED THEN  
        INSERT ( baseAsset, quoteAsset, dt ,rate)  
        VALUES ( src.BaseAsset, src.QuoteAsset, @date, src.Rate ) ;
	
END

GO