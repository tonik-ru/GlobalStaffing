ALTER proc [dbo].[spGetSchedules]
@customerID int,
@fromDt datetime = null,
@toDt datetime = null,
@profileID int = null,
@notActive bit = null
as

	SELECT s.[id]
      ,s.[customerID]
      ,s.[createDate]
      ,s.[createBy]
      ,s.[destinationProfileID]
      ,s.[startDate]
	  ,s.[endDate] 
      ,s.[interval]
      ,s.[coinCode]
	  ,s.network 
      ,'amount' = dataInvoice.amount --s.[amountFiat]
	  ,lastTransaction
	  ,'nextTransaction' =  dbo.[NextTransaction] (s.[startDate],interval, lastTransaction)
	  ,'type' = p.profileType 
	  ,transactionSpeeed
	  ,'transactionID' = 0
	  ,data.privateInvoiceID
	  ,data.publicInvoiceID,
	  'status' = 1 
	FROM [dbo].[transactionSchedule] s 
		inner join destinationProfile p on p.id = s.destinationProfileID 
		inner join (select t.scheduleID, 'lastTransaction' = max(t.createDate) , 'privateInvoiceID' = min(externalPrivateInvoiceID), 'publicInvoiceID' = min(externalPublicInvoiceID)
						from  transactions t 
						where customerID = @customerID 
						and t.confirmStatus != 3
						group by t.scheduleID) as data on s.id = data.scheduleID 
		inner join (select i.id, 'amount' = sum(ii.amountFiat) - i.discount + i.tax + i.shipping 
					from payoutInvoice i inner join payoutInvoiceItem ii on i.id = ii.invoiceID 
					where customerID = @customerID 
					group by i.id, i.discount, i.tax, i.shipping) as dataInvoice on data.privateInvoiceID =   dataInvoice.id 
	where s.deleteDate is null and s.customerID = @customerID 
	and isnull(s.endDate,getdate()) >= cast(getdate() as date)
	and (@fromDt is null or s.createDate >= @fromDt)
	and (@toDt is null or s.createDate <= @toDt)
	and (@profileID is null or s.destinationProfileID = @profileID)  

	UNION  -- delayed one time

	SELECT 'id'= 0
      ,t.[customerID]
      ,t.[createDate]
      ,t.[createBy]
      ,t.[destinationProfileID]
      ,'startDate' = t.[createDate]
	  ,'endDate' = null
      ,'interval' = 0
      ,'coinCode' = t.toCoinCode 
	  ,t.network 
      ,'amount' = t.fromAmountFiat 
	  ,null
	  ,'nextTransaction' =  null
	  ,'type' = p.profileType 
	  ,transactionSpeeed 
	  ,'transactionID' = t.id 
	  ,'privateInvoiceID' = externalPrivateInvoiceID
	  ,'publicInvoiceID' = externalPublicInvoiceID
	  ,'status' = 1  
	from transactions t
		inner join destinationProfile p on p.id = t.destinationProfileID
	where t.customerID = @customerID 
	and t.createDate > getdate()
	and t.scheduleID is null
	and t.confirmStatus not in (2,3)

	UNION  -- cancelled

	SELECT s.[id]
      ,s.[customerID]
      ,s.[createDate]
      ,s.[createBy]
      ,s.[destinationProfileID]
      ,s.[startDate]
	  ,s.[endDate] 
      ,s.[interval]
      ,s.[coinCode]
	  ,s.network 
      ,'amount' = dataInvoice.amount --s.[amountFiat]
	  ,lastTransaction
	  ,'nextTransaction' =  isnull(s.deleteDate,s.endDate)
	  ,'type' = p.profileType 
	  ,transactionSpeeed
	  ,'transactionID' = 0
	  ,data.privateInvoiceID
	  ,data.publicInvoiceID,
	  'status' = 2 
	FROM [dbo].[transactionSchedule] s 
		inner join destinationProfile p on p.id = s.destinationProfileID 
		inner join (select t.scheduleID, 'lastTransaction' = max(t.createDate) , 'privateInvoiceID' = min(externalPrivateInvoiceID), 'publicInvoiceID' = min(externalPublicInvoiceID)
						from  transactions t 
						where customerID = @customerID group by t.scheduleID) as data on s.id = data.scheduleID 
		inner join (select i.id, 'amount' = sum(ii.amountFiat) - i.discount + i.tax + i.shipping 
					from payoutInvoice i inner join payoutInvoiceItem ii on i.id = ii.invoiceID 
					where customerID = @customerID 
					group by i.id, i.discount, i.tax, i.shipping) as dataInvoice on data.privateInvoiceID =   dataInvoice.id 
	where @notActive = 1
	and s.customerID = @customerID 
	and (
			(s.deleteDate is not null and DATEADD(month,1,s.deleteDate) > GETDATE()) 
			or 
			(s.endDate is not null and DATEADD(month,1,s.endDate) > GETDATE())
		)
	and (@fromDt is null or s.createDate >= @fromDt)
	and (@toDt is null or s.createDate <= @toDt)
	and (@profileID is null or s.destinationProfileID = @profileID)  