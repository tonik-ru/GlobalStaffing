
IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='userCredential')
begin
CREATE TABLE [dbo].[userCredential](
	[id] [NVARCHAR](128) NOT NULL,
	[userId] [INT] NOT NULL,
	[userHandle] [NVARCHAR](128) NOT NULL,
	[rawDescriptor] [NVARCHAR](512) NOT NULL,
	[signatureCounter] [INT] NOT NULL,
	[publicKey] [NVARCHAR](64) NULL,
	[credType] [NVARCHAR](64) NULL,
	[regDate] [DATETIME] NOT NULL,
	[aaGuid] [NVARCHAR](64) NULL,
 CONSTRAINT [PK_userCredentials] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[userCredential] ADD  CONSTRAINT [DF_userCredential_signatureCounter]  DEFAULT ((0)) FOR [signatureCounter]
END 

GO

ALTER TABLE dbo.userCredential ALTER COLUMN publicKey NVARCHAR(512) NULL
GO

CREATE OR ALTER PROCEDURE [dbo].[spAddUserCredentials]
	@id  NVARCHAR(128),
	@userId INT,
	@userHandle NVARCHAR(128),
	@rawDescriptor NVARCHAR(512),
	@signatureCounter INT,
	@publicKey NVARCHAR(512),
	@credType NVARCHAR(64),
	@aaGuid NVARCHAR(64)
AS
BEGIN
	INSERT INTO dbo.userCredential
	(
	    id,
	    userId,
	    userHandle,
	    rawDescriptor,
	    signatureCounter,
	    publicKey,
	    credType,
	    regDate,
	    aaGuid
	)
	VALUES
	(   @id,
	    @userId,
	    @userHandle,
	    @rawDescriptor,
	    @signatureCounter,
	    @publicKey,
	    @credType,
	    GETDATE(),
	    @aaGuid
	    )
END
GO



CREATE OR ALTER PROCEDURE [dbo].[spGetUserCredentials]
    @id NVARCHAR(128) = NULL,
	@userId INT = NULL
AS
BEGIN
	SELECT * FROM dbo.userCredential uc
	WHERE (@id IS NOT NULL AND uc.id = @id) OR
		(@userId IS NOT NULL AND uc.userId = @userId)
END
GO

CREATE OR ALTER PROCEDURE [dbo].[spUpdateUserCredentialsCounter]
	@id AS NVARCHAR(128),
	@signatureCounter INT
AS
BEGIN
	UPDATE dbo.userCredential SET signatureCounter = @signatureCounter WHERE id = @id
END

GO