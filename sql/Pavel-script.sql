create or alter proc spGetSpreads
	@transactionID int=-1,
	@entryType smallint=null 
as
	if @transactionID=-1 and @entryType is null
		RAISERROR (N'UVE:Request will return too much data.', 16, 1)
	declare @subj table(id int primary key)
	insert @subj(id) select id from spreadBook
	where (@entryType is null or entryType=@entryType) and
		(@transactionID=-1 or (transactionID=@transactionID and coinAmount>=0))

	select sb.* from spreadBook sb inner join @subj s on sb.id=s.id

	if @entryType=-1
	begin
		select *
		from intermediateTransaction
		where parentTransactionID in (select transactionID from spreadBook sb inner join @subj s on sb.id=s.id)
	end
GO
create or ALTER proc [dbo].[spSaveSpreadBook]
@id int = 0,
@entryType smallint = null,
@transactionID int = NULL,
@coinCode nvarchar(20) = null,
@coinAmount decimal(38, 18) = null,
@fiatAmount money = null,
@exchangeAccountID int = NULL,
@exchangeTaskID int = NULL,
@themeID int =NULL,
@reserveID int =NULL,
@currentStatus int = NULL,
@bbBookId INT = NULL,
@withdrawTaskId INT = NULL
as
BEGIN
	if @id<=0 and @entryType in(-1,0,1) and not exists(select 1 from spreadBook where transactionID = @transactionID and isnull(exchangeTaskID,0) = isnull(@exchangeTaskID,0))
	begin
		-- new income
		insert into spreadBook (entryType,transactionID,coinCode,coinAmount,fiatAmount,exchangeAccountID,exchangeTaskID,themeID,reserveID)
		select @entryType,@transactionID,@coinCode,@coinAmount,@fiatAmount,@exchangeAccountID,@exchangeTaskID,@themeID,@reserveID 

		select @id = SCOPE_IDENTITY()
	end
	else if @id <=0 and @entryType = 2
	begin
		-- existing withdrawal
		select @id = id from spreadBook where entryType = 2 and exchangeAccountID = @exchangeAccountID and reserveID = @reserveID and coinCode = @coinCode and currentStatus not in (2,3)

		if isnull(@id,0) <= 0
		begin
			--new withdrawal
			insert into spreadBook (entryType,transactionID,coinCode,coinAmount,fiatAmount,exchangeAccountID,exchangeTaskID,themeID,reserveID,currentStatus,statusDate,bbBookId, withdrawTaskId)
			select @entryType,@transactionID,@coinCode,@coinAmount,@fiatAmount,@exchangeAccountID,@exchangeTaskID,@themeID,@reserveID,@currentStatus,getdate(), @bbBookId, @withdrawTaskId  

			select @id = SCOPE_IDENTITY()
		end
	end
	else if @id > 0
		update spreadBook set
			entryType = case when entryType<1 and isnull(@entryType,entryType)=1 then isnull(@entryType,entryType) else entryType end,
			exchangeTaskID = isnull(@exchangeTaskID,exchangeTaskID),
			currentStatus = isnull(@currentStatus,currentStatus),
			bbBookId = ISNULL(@bbBookId, bbBookId),
			withdrawTaskId = ISNULL(@withdrawTaskId, withdrawTaskId),
			statusDate = case when @currentStatus is not null then getdate() else statusDate end
		where id = @id


	SELECT 'id' = @id 
END
GO
if not exists (select top 1 1 from sys.columns where object_id=object_id('config') and name='SpreadCollectAmount')
begin
	EXECUTE sp_rename N'dbo.config.defiSpreadCollectAmount', N'spreadCollectAmount', 'COLUMN' 
	alter table config ADD spreadCollectAmountUSDC money null ,
						   spreadCollectAmountUSDT money null,
						   spreadCollectAmountDOGE money null,
						   spreadCollectAmountLTC money null,
						   spreadCollectAmountETH money null,
						   spreadCollectAmountBTC money null,
						   spreadCollectAmountETC money null,
						   spreadCollectAmountZIL money null
end
GO
update config set spreadCollectAmount=500,
				  spreadCollectAmountUSDC=100,
				  spreadCollectAmountUSDT=500,
				  spreadCollectAmountDOGE=800,
				  spreadCollectAmountLTC=300,
				  spreadCollectAmountETH=300,
				  spreadCollectAmountBTC=300,
				  spreadCollectAmountETC=100,
				  spreadCollectAmountZIL=100
GO
