ALTER proc [dbo].[spGetTransactionDetails]
	@transactionID int=null,
	@status int=-1,
	@txID nvarchar(300)=null,
	@groupID nvarchar(50)=null
as
	select d.*, isnull(t.customerID,c2.id) 'customerID', t.transactionSpeeed , 'fiatCode' = isnull(c.fiatCode,c2.fiatCode)
	from transactionDetails d
	left join transactions t on d.transactionID = t.id
	left join customer c on t.customerID = c.id
	left join customer c2 on d.transactionID is null and d.groupID like 'tw-%' and c2.tempWallet = d.fromWallet 
	where (
			(@transactionID is null and dateadd(dd,3,dt)>getdate())
				or @transactionID = transactionID
			)
		and (
			(@status is null and status is null) 
			or @status = status 
			or (@status=-1 and (t.id is null 
								or (t.confirmStatus != 2 and (t.confirmStatus != 3 or d.isGas = 1))
							   )
			)
		)
		and (
			@txID is null
			or (transactionID is not null and transactionID = (select top 1 transactionID from transactionDetails where txid=@txID))
			or (groupID is not null and groupID = (select top 1 groupID from transactionDetails where txID=@txID))
		)
		and (
			@groupID is null or groupID =@groupID 
		)
GO
