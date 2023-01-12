ALTER proc [dbo].[spGetPendingDepositTransactions]
	@customerID int
as
	select * from depositTransactions dt
	inner join depositSchedule ds on ds.deleteDate is null and dt.scheduleID = ds.id
	where (@customerID=-1 or ds.customerID = @customerID) and dt.confirmStatus in (1,4)
GO
ALTER proc [dbo].[spGetDepostSchedule]
	@customerID int
as

	SELECT s.[id]
      ,s.[customerID]
      ,s.[createDate]
      ,s.[updateBy]
      ,s.[updateDate]
      ,s.[fromPlaidTokenID]
	  ,fromA.id 'fromAppID'
	  ,fromA.exchangeID 'fromExchange'
	  ,fromA.name 'fromName'
	  ,fromA.bankID 'fromBankID'
	  ,fromA.bankName 'fromBankName'
	  ,fromA.network 'fromNetwork'
	  ,fromA.secretKeyID 'fromSecretKeyID'
	  ,toA.id 'toAppID'
	  ,toA.exchangeID 'toExchange'
	  ,toA.name 'toName'
	  ,toA.bankID 'toBankID'
	  ,toA.bankName 'toBankName'
	  ,toA.network 'toNetwork'
	  ,toA.secretKeyID 'toSecretKeyID'
      ,s.[minBalance]
      ,s.[transferAmount]
      ,s.[frequency]
      ,s.[lastRun]
      ,'active' = isnull(s.[active],1)
	  ,t.institutionID
	  ,t.institutionName   
	  ,t.accessToken 
	  ,s.lastError 
	  ,s.lastCheck 
	  ,s.fromBankBalance
	  ,'lastTxDate' = (select top 1 createDate from transactions tx where tx.scheduleID =s.id order by id desc)
	FROM [dbo].[depositSchedule] s 
		inner join customerAccount ca on s.customerID = ca.customerID and ca.typeID =1
		left join customerPlaidToken t on s.fromPlaidTokenID = t.id 
		left join vCustomerApp fromA on fromA.groupID = s.fromGroupAppID  
		left join vCustomerApp toA on toA.groupID = isnull(s.toGroupAppID,ca.appGroupID)
	where (@customerID=-1 or s.customerID = @customerID) 
		and s.deleteDate is null
	order by isnull(active,1) desc
GO