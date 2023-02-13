if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name='logIndex')
	ALTER TABLE transactions ADD logIndex int NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transferEvents') and name='logIndex')
	ALTER TABLE transferEvents ADD logIndex int NULL
GO


go

GO