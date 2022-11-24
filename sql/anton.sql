IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('merchantTransaction') AND c.name='walletOrderId')
ALTER TABLE dbo.merchantTransaction
ADD walletOrderId2 NVARCHAR(100)

GO

ALTER proc [dbo].[spSaveMerchantTransaction]
@id	int,
@customerID	int,
@typeID	int,
@orderID int,
@refundParentID int = null,
@replenishParentID int = null,
@feeParentID int = null,
@withdrawParentID int = null,
@amount money = null,
@transferID nvarchar(100) = null,
@status varchar(20) = null,
@dueDate datetime = NULL,
@walletOrderId NVARCHAR(100) = NULL
as

if @id < 0
begin
	declare @holdDueDate datetime,@holdTranferID nvarchar(100),@feeDueDate datetime,
		@swipeFee decimal(18,2), @swipeFeeCost decimal(18,2), @swipeFeePartner decimal(18,2),
		@transactionFee money, @transactionFeeCost money, @transactionFeePartner money

	--****
	--VALIDATION
	--****
	if @typeID = 2 --refund
	begin
		if @refundParentID is null
			select @refundParentID = id from merchantTransaction where orderID = @orderID and typeID = 1
		if @refundParentID is null
		begin
			select 'id'=@id,'retCode'=1,'message'='OrderID was not found'
			return
		end

		if @amount + (select sum(amount) from merchantTransaction where orderID = @orderID and typeID = 2) 
			> (select amount from merchantTransaction where id = @refundParentID)
		begin
			select 'id'=@id,'retCode'=1,'message'='Request amount greater than allowed'
			return
		end 
	end

	--****
	--FEES
	--****
	if @typeID = 3 --withdrawal
	begin
		declare @feeWithdrawSW decimal(18,4), @feeWithdrawSWMin decimal(18,4), @feeWithdrawSWMax decimal(18,4)
		select @feeWithdrawSW = case when fiatCode = 'usd' then feeWithdrawSWusdc else feeWithdrawSWoth end,
			@feeWithdrawSWMin = case when fiatCode = 'usd' then feeWithdrawSWusdcMin else feeWithdrawSWothMin end,
			@feeWithdrawSWMax = case when fiatCode = 'usd' then feeWithdrawSWusdcMax else feeWithdrawSWothMax end
		from customer 
		where id = @customerID 

		select @feeDueDate = dateadd(day,1, getdate())

		select @swipeFee = Ceiling(@amount * @feeWithdrawSW) / 100
		if @feeWithdrawSWMin > @swipeFee 
			select @swipeFee = @feeWithdrawSWMin
		if @feeWithdrawSWMax > 0 and @feeWithdrawSWMax < @swipeFee
			select @swipeFee = @feeWithdrawSWMax

	end
	else if @typeID in (1,2,4) --settlement(1) / refund(2) / replenishment (4)
	begin
		declare @settingDaysHold int
		select @settingDaysHold = isnull(daysHold,0)
			,@transactionFee = isnull(transactionFee,0)
			,@transactionFeeCost = isnull(transactionFeeCost,0)
			,@transactionFeePartner = isnull(transactionFeePartner,0)
		from merchantSettings 
		where customerid = @customerID 

		if @settingDaysHold > 0 and @typeID = 1
		begin
			select @holdDueDate = DATEADD(Day,@settingDaysHold,getdate()),
				@holdTranferID = @transferID 

			select @transferID = null
		end

		select @feeDueDate = dateadd(day,1, EOMONTH(dateadd(day,@settingDaysHold,getdate())))

		select @swipeFee = isnull(case 
								when bin.countryCode = 'US' then 
									case 
										when bin.type = 'DEBIT' then s.debitLocalSwipeFee 
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditLocalSwipeFee end
								else
									case 
										when bin.type = 'DEBIT' then s.debitInterSwiteFee 
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditInterSwipeFee end
							end,0),
			  @swipeFeeCost = isnull(case 
								when bin.countryCode = 'US' then 
									case 
										when bin.type = 'DEBIT' then s.debitLocalSwipeFeeCost
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditLocalSwipeFeeCost end
								else
									case 
										when bin.type = 'DEBIT' then s.debitInterSwiteFee 
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditInterSwipeFeeCost end
							end,0),
		      @swipeFeePartner = isnull(case 
								when bin.countryCode = 'US' then 
									case 
										when bin.type = 'DEBIT' then s.debitLocalSwipeFeePartner 
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditLocalSwipeFeePartner end
								else
									case 
										when bin.type = 'DEBIT' then s.debitInterSwiteFeePartner 
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditInterSwipeFeePartner end
							end,0)
		from merchantOrder o 
			inner join merchantCC cc on cc.id = o.ccID 
			inner join cardBinInfo bin on cc.bin = bin.bin 
			cross apply (select * from merchantSettings where customerid = @customerID) as s 
		where o.id = @orderID 
	end

	insert into merchantTransaction 
		(customerID
		,typeID
		,orderID
		,refundParentID
		,replenishParentID
		,feeParentID
		,withdrawParentID
		,createDate
		,holdDueDate
		,holdTranferID
		,amount
		,transferID
		,status
		,dueDate
		,feeAmount
		,costAmount
		,commissionAmount
		,walletOrderId)
	select
		@customerID,
		@typeID,
		@orderID,
		@refundParentID,
		@replenishParentID,
		@feeParentID,
		@withdrawParentID,
		getdate(),
		@holdDueDate,
		@holdTranferID,
		@amount,
		@transferID,
		@status,
		@dueDate,
		floor((@amount * @swipeFee / 100 + @transactionFee) * 100) / 100,
		floor((@amount * @swipeFeeCost / 100 + @transactionFeeCost) * 100) / 100,
		floor((@amount * @swipeFeePartner / 100 + @transactionFeePartner) * 100) / 100,
		@walletOrderId

	select @id = SCOPE_IDENTITY()

	update merchantOrder set confirmStatus = 4, confirmDate = getdate() where id = @orderID 

	if @swipeFee > 0
		insert into merchantTransaction
			(customerID
			,typeID
			,orderID
			,feeParentID
			,createDate
			,amount
			,transferID
			,status
			,dueDate)
		select
			@customerID,
			5,
			@orderID,
			@id,
			getdate(),
			-1 * floor((@amount * @swipeFee / 100 + @transactionFee) * 100) / 100,
			'',
			'',
			@feeDueDate 


end     
else
	update merchantTransaction set
		holdTranferID = isnull(@holdTranferID,holdTranferID),
		transferID = isnull(@transferID,transferID),
		walletOrderId = ISNULL(@walletOrderId, walletOrderId),
		status = isnull(@status,status)
	where id = @id

select 'id' = @id,'retCode'=0,'message'=''
GO

ALTER proc [dbo].[spGetClientCCOrder]
@id int
as

select mO.id,
	mO.customerID,
	mO.createDate,
	mO.orderID,
	mO.amount,
	mO.confirmStatus,
	mO.confirmReason,
	mO.confirmDate,
	mC.email,
	mC.firstName,
	mC.lastName,
	mC.address1,
	mC.address2,
	mC.city,
	mC.[state],
	mC.postalCode,
	mC.countryCode,
	mC.phone,
	mCC.cc,
	mT.status,
	mT.transferID,
	mT.walletOrderId

from merchantOrder mO
inner join merchantClient mC on mO.clientID = Mc.id
inner join merchantCC mCC on mO.ccID = mCC.id
left join merchantTransaction mT on mT.orderID = mO.id and typeID = 1
where mO.id = @id

GO

INSERT INTO dbo.apiMethod (name)
SELECT 'AuthorizeCharge' WHERE NOT EXISTS (SELECT * FROM dbo.apiMethod m WHERE m.name='AuthorizeCharge')

GO

INSERT INTO dbo.apiMethod (name)
SELECT 'GetChargeStatus' WHERE NOT EXISTS (SELECT * FROM dbo.apiMethod m WHERE m.name='GetChargeStatus')

GO


