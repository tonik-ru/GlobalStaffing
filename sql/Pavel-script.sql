if not exists(select top 1 1 from sys.columns where object_id=object_id('config') and name='defiSlippage')
	ALTER TABLE config ADD defiSlippage decimal null, defiRetries tinyint  null
GO
update config set defiSlippage=0.4, defiRetries=1
GO
