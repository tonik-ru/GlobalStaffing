ALTER proc [dbo].[spSaveAgreement]
	@id int = null,
	@documentID nvarchar(50) = null,
	@status tinyint = null,
	@filename nvarchar(max) = null,
	@exchangeTask int = null,
	@email nvarchar(300) = null,
	@number int = null,
	@entryWalletTxID nvarchar(300) = null,
	@lastError nvarchar(max)=null
as

if @email is not null and @number is not null
	select top 1 @id = id 
	from agreement 
	where customerID = (select id from customer where signerEmail = @email) 
		and counterID = @number 
	order by id desc 

if @id is null and @documentID is null
	RAISERROR ('Invalid Argument', 16, 1)
else if @id is null
	select @id = id from agreement 
	where documentID = @documentID

	declare @oldstatus tinyint
	select @oldstatus=status from agreement where id = @id
	if isnull(@status,@oldstatus)<isnull(@oldstatus,0) select @status=@oldstatus

update agreement set
	documentID = isnull(@documentID,documentID)
	,status = isnull(@status,status)
	,filename = isnull(@filename,filename)
	,exchangeTask = isnull(@exchangeTask,exchangeTask)
	,entryWalletTxID = isnull(@entryWalletTxID,entryWalletTxID)
	,lastError = @lastError
where id = @id

select id, documentID, source from agreement 
where id = @id
GO

ALTER proc [dbo].[spGetProfiles]
@customerID int
as
	declare @subject table(ID int primary key)

	insert @subject select id
	from destinationProfile 
	where deleteDate is null and customerID = @customerID 

	SELECT p.id
      ,[addressID]
	  ,[publicAddressID]
      ,profileType 'type'
      ,[name]
	  ,[description]
      ,withdrawExchangeID
	  ,[withdrawApiKey]
      ,[withdrawSecretKeyID]
	  ,[withdrawBankID]
	  ,[withdrawProxy]
      ,[destinationWallet]
      ,[toCoinCode]
      ,[createDate]
      ,[createBy]
      ,[fiatLimit7day]
      ,[fiatLimit30day]
      ,[locked]
	  ,[useIntermediate]
	  ,[autoReplinish]
	  ,[accountingCompanySale]
	  ,[accountingCompanySaleProxy]
	  ,'active' = isnull([active],1)
	  ,'timeStamp' = isnull(convert(bigInt,versionStamp),-1)
	FROM [dbo].[destinationProfile] p
	inner join @subject s on s.ID=p.id
	order by  isnull([active],1) desc, profileType, name

	select distinct w.* from withdrawBank w 
	inner join @subject s on w.profileID =s.ID 
GO