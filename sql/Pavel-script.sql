ALTER proc [dbo].[spSaveFakeRefund]
	@parentTransactionID int
AS
	if not exists(select * from transactions where parentTransactionID =@parentTransactionID and type=8 )
	begin
		insert transactions(
			customerID,
			createBy,
			confirmStatus,
			confirmDate,
			fromWallet,
			toWallet,
			fromCoinCode,
			toCoinCode,
			fromAmount,
			toAmount,
			txID,
			type,
			parentTransactionID, 
			fromAmountFiat,
			toAmountFiat,
			fromGroupID,
			toGroupID)
		select customerID,
			null,
			2,
			getdate(),
			left(toWallet,50),
			fromWallet,
			toCoinCode,
			fromCoinCode,
			toAmount,
			fromAmount,
			'N/A',
			8,
			@parentTransactionID, 
			case when s.profileType=5 then convert(money,toAmount) else toAmountFiat end,
			case when s.profileType=5 then convert(money,fromAmount) else fromAmountFiat end,
			toGroupID,
			fromGroupID   
		from ( select t.*, p.profileType
				from transactions t 
				inner join destinationProfile p on p.id = t.destinationProfileID
				where t.id = @parentTransactionID) s

		declare @customerID int, @type int, @fromGroupID int, @accountID int
		select @customerID = customerID, @type=type, @fromGroupID =fromGroupID 
		from transactions 
		where id = @parentTransactionID 
		
		if @type = 9 and @fromGroupID <> (select appgroupId from customerAccount where customerid = @customerID and typeID = 1)
		begin
			select @accountID=id 
			from customerAccount 
			where customerid = @customerID and appGroupID = @fromGroupID

			delete from customerAccountBankBalance
			where id = (select max(id) from customerAccountBankBalance where accountID = @accountID)
		end
	end