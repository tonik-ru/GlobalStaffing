
CREATE TABLE [dbo].[pair](
	[Id] [INT] IDENTITY(1,1) NOT NULL,
	[Symbol] [NVARCHAR](50) NULL,
 CONSTRAINT [PK_pair] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO


CREATE TABLE [dbo].[candle](
	[id] [INT] IDENTITY(1,1) NOT NULL,
	[date] [DATETIME] NOT NULL,
	[pairId] [INT] NOT NULL,
	[low] [DECIMAL](36, 18) NOT NULL,
	[high] [DECIMAL](36, 18) NOT NULL,
	[open] [DECIMAL](36, 18) NOT NULL,
	[close] [DECIMAL](36, 18) NOT NULL,
 CONSTRAINT [PK_candle] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [dbo].[candle] ADD  CONSTRAINT [DF_candle_low]  DEFAULT ((0)) FOR [low]
GO

ALTER TABLE [dbo].[candle] ADD  CONSTRAINT [DF_candle_high]  DEFAULT ((0)) FOR [high]
GO

ALTER TABLE [dbo].[candle] ADD  CONSTRAINT [DF_candle_open]  DEFAULT ((0)) FOR [open]
GO

ALTER TABLE [dbo].[candle] ADD  CONSTRAINT [DF_candle_close]  DEFAULT ((0)) FOR [close]
GO

ALTER TABLE [dbo].[candle]  WITH CHECK ADD  CONSTRAINT [FK_candle_pair] FOREIGN KEY([pairId])
REFERENCES [dbo].[pair] ([Id])
GO

ALTER TABLE [dbo].[candle] CHECK CONSTRAINT [FK_candle_pair]
GO


INSERT INTO dbo.pair
(
    Symbol
)
SELECT 'NG:NMX' WHERE NOT EXISTS (SELECT * FROM dbo.pair p WHERE p.Symbol='NG:NMX')
GO


CREATE OR ALTER PROCEDURE [dbo].[spGetCandlesLastDate]
AS
BEGIN
	SET NOCOUNT ON;

	
	;WITH cte_cld AS
	(
		SELECT c.pairId, MAX(c.date) AS maxDate FROM dbo.candle c
		GROUP BY c.pairId
	)
	SELECT p.Id AS PairId, p.Symbol, cld.maxDate FROM dbo.pair p
	LEFT JOIN cte_cld cld ON cld.pairId = p.Id
END
GO

CREATE OR ALTER PROCEDURE [dbo].[spSaveCandles] @jsonData AS NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.candle
    (
        date,
        pairId,
        low,
        high,
        [open],
        [close]
    )
    SELECT j.Dt,
           j.PairId,
           j.Low,
           j.High,
           j.[Open],
           j.[Close]
    FROM
        OPENJSON(@jsonData)
        WITH
        (
            Dt DATETIME,
            PairId INT,
            Low DECIMAL(30, 18),
            High DECIMAL(30, 18),
            [Open] DECIMAL(30, 18),
            [Close] DECIMAL(30, 18)
        ) j
    ORDER BY j.Dt DESC;
END;
