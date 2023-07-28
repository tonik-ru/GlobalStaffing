
IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('spreadBook') AND c.name='bbBookId')
ALTER TABLE dbo.spreadBook
ADD bbBookId INT NULL

GO

IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('spreadBook') AND c.name='withdrawTaskId')
ALTER TABLE dbo.spreadBook
ADD withdrawTaskId INT NULL

GO

ALTER   proc [dbo].[spGetSpreadBook]
AS
BEGIN
	--new income
	select b.coinCode,b.exchangeAccountID,b.themeID, 'coinAmount' = sum(b.coinAmount)  
	from spreadBook b inner join etherToken t on 'bb' + b.coinCode = t.coinCode  
	group by b.coinCode, b.exchangeAccountID, b.themeID

	--in progress
	select s.*, b.taskID AS mintTaskId
	from spreadBook s 
	LEFT JOIN dbo.bbCoinBook b ON b.id = s.bbBookId
	where s.entryType = 2 and s.currentStatus not in (2,3)
END

GO

ALTER     proc [dbo].[spSaveSpreadBook]
@id int = 0,
@entryType smallint = null,
@transactionID int = NULL,
@coinCode nvarchar(20) = null,
@coinAmount decimal(38, 18) = null,
@fiatAmount money = null,
@exchangeAccountID int = NULL,
@exchangeTaskID int = NULL,
@themeID int =NULL,
@currentStatus int = NULL,
@bbBookId INT = NULL,
@withdrawTaskId INT = NULL
as
BEGIN
	if @id<=0 and @entryType = 1 and not exists(select 1 from spreadBook where transactionID = @transactionID and isnull(exchangeTaskID,0) = isnull(@exchangeTaskID,0))
	begin
		-- new income
		insert into spreadBook (entryType,transactionID,coinCode,coinAmount,fiatAmount,exchangeAccountID,exchangeTaskID,themeID)
		select @entryType,@transactionID,@coinCode,@coinAmount,@fiatAmount,@exchangeAccountID,@exchangeTaskID,@themeID

		select @id = SCOPE_IDENTITY()
	end
	else if @id <=0 and @entryType = 2
	begin
		-- existing withdrawal
		select @id = id from spreadBook where entryType = 2 and exchangeAccountID = @exchangeAccountID and themeID = @themeID and coinCode = @coinCode and currentStatus not in (2,3)

		if isnull(@id,0) <= 0
		begin
			--new withdrawal
			insert into spreadBook (entryType,transactionID,coinCode,coinAmount,fiatAmount,exchangeAccountID,exchangeTaskID,themeID,currentStatus,statusDate,bbBookId, withdrawTaskId)
			select @entryType,@transactionID,@coinCode,@coinAmount,@fiatAmount,@exchangeAccountID,@exchangeTaskID,@themeID,@currentStatus,getdate(), @bbBookId, @withdrawTaskId  

			select @id = SCOPE_IDENTITY()
		end
	end
	else if @id > 0
		update spreadBook set
			exchangeTaskID = isnull(@exchangeTaskID,exchangeTaskID),
			currentStatus = isnull(@currentStatus,currentStatus),
			bbBookId = ISNULL(@bbBookId, bbBookId),
			withdrawTaskId = ISNULL(@withdrawTaskId, withdrawTaskId),
			statusDate = case when @currentStatus is not null then getdate() else statusDate end
		where id = @id


	SELECT 'id' = @id 
END

GO