IF NOT EXISTS (SELECT * FROM sys.columns c where c.name='exchangeId' AND c.object_id=OBJECT_ID('stateDurationCheckRule'))
	ALTER TABLE dbo.stateDurationCheckRule ADD exchangeId INT NULL
GO


IF NOT EXISTS (SELECT * FROM  dbo.stateDurationCheckRule)
BEGIN

INSERT INTO dbo.stateDurationCheckRule
(
    confirmStatus,
    minExchangeState,
    maxExchangeState,
    tokenId,
    maxStateDurationSeconds,
    isActive
)
VALUES
(   1,    -- confirmStatus - int
    0,       -- minExchangeState - int
    0,       -- maxExchangeState - int
    5,    -- tokenId - int
    18000, -- maxStateDurationSeconds - int
    1  -- isActive - bit
    )

	
INSERT INTO dbo.stateDurationCheckRule
(
    confirmStatus,
    minExchangeState,
    maxExchangeState,
    tokenId,
    maxStateDurationSeconds,
    isActive
)
VALUES
(   1,    -- confirmStatus - int
    0,       -- minExchangeState - int
    0,       -- maxExchangeState - int
    6,    -- tokenId - int
    180, -- maxStateDurationSeconds - int
    1  -- isActive - bit
    )


INSERT INTO dbo.stateDurationCheckRule
(
    confirmStatus,
    minExchangeState,
    maxExchangeState,
    tokenId,
    maxStateDurationSeconds,
    isActive
)
VALUES
(   1,    -- confirmStatus - int
    0,       -- minExchangeState - int
    0,       -- maxExchangeState - int
    7,    -- tokenId - int
    120, -- maxStateDurationSeconds - int
    1  -- isActive - bit
    )



INSERT INTO dbo.stateDurationCheckRule
(
    confirmStatus,
    minExchangeState,
    maxExchangeState,
    tokenId,
    maxStateDurationSeconds,
    isActive
)
VALUES
(   6,    -- confirmStatus - int
    0,       -- minExchangeState - int
    0,       -- maxExchangeState - int
    5,    -- tokenId - int
    18000, -- maxStateDurationSeconds - int
    1  -- isActive - bit
    )

	
INSERT INTO dbo.stateDurationCheckRule
(
    confirmStatus,
    minExchangeState,
    maxExchangeState,
    tokenId,
    maxStateDurationSeconds,
    isActive
)
VALUES
(   6,    -- confirmStatus - int
    0,       -- minExchangeState - int
    0,       -- maxExchangeState - int
    6,    -- tokenId - int
    180, -- maxStateDurationSeconds - int
    1  -- isActive - bit
    )


INSERT INTO dbo.stateDurationCheckRule
(
    confirmStatus,
    minExchangeState,
    maxExchangeState,
    tokenId,
    maxStateDurationSeconds,
    isActive
)
VALUES
(   6,    -- confirmStatus - int
    0,       -- minExchangeState - int
    0,       -- maxExchangeState - int
    7,    -- tokenId - int
    120, -- maxStateDurationSeconds - int
    1  -- isActive - bit
    )

END

GO