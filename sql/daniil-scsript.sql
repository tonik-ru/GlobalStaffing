IF NOT EXISTS (SELECT 1 FROM apiMethod WHERE name = 'AddNFTCoins')
BEGIN
    INSERT INTO apiMethod(name) VALUES ('AddNFTCoins');
END
GO

ALTER proc [dbo].[spSaveNFT]
@id int,
@type int = null,
@tokenID int = null,
@contractTokenID int = null,
@contractAddress nvarchar(64) = null,
@mintTaskID int = null,
@depostAppIDs nvarchar(max) = null,
@name nvarchar(200) = null,
@details xml = null,
@vendorAppID int = null,
@vendorFees xml = null,
@harvestData xml = null,
@bbWallets nvarchar(max) = null,
@startDate datetime = null,
@locationName nvarchar(150) = null,
@locationID int = null,
@locationCost decimal(38,12)=null,
@customerID int = null
as

if @id <= 0
begin
	if @vendorAppID is null and @vendorFees is not null
	begin
		if @type in (1,2,3) --mining
		begin
			--ezBlockchain gross services bbBTC wallet
			select @vendorAppID = id from customerapp where customerid = @customerID and name = 'Gross Services' and bankName = 'USDC' and bbWallet is not null
		end
	end 
	declare @serviceFee decimal(8,4), @serviceAppID int
	if @type in (1,2,3) --mining.  attach to cochain
	begin
		select @serviceFee=0,@serviceAppID=id from customerapp where customerid = @customerID and name = 'NFT Services' and bankName = 'BTC' and bbWallet is not null
		if @serviceAppID is null
			select @serviceFee=0, @serviceAppID= @vendorAppID
	end

	if @serviceAppID is null or @vendorAppID is null
		THROW 50000,'Service App and Vender App must be defined',1

	if isnull(@locationID,0)=0 and @locationName != ''
		select @locationID = id from customerNftLocation where name = @locationName 
	if isnull(@locationID,0)=0
		THROW 50000,'Location not supplied',1

	if @details is not null
	begin
		if exists (select 1 from customerNftAsset a inner join
						(SELECT assets.value('(SerialNumber/text())[1]', 'nvarchar(100)') AS SerialNumber
						FROM  @details.nodes('/ArrayOfNFTAsset/NFTAsset') AS a(assets)) as data on a.serialNumber = data.SerialNumber
					where a.deleteDate is null
					)
					
			THROW 50000,'One or more serial numbers already exists',1
		if exists (select * from 
						(SELECT assets.value('(SerialNumber/text())[1]', 'nvarchar(100)') AS SerialNumber,
							assets.value('(MinerPower/text())[1]', 'decimal(38,12)') AS MinerPower
						FROM  @details.nodes('/ArrayOfNFTAsset/NFTAsset') AS a(assets)) as data
						WHERE data.MinerPower > 5)
			THROW 50000,'One or more items have wrong power consumption',1
	end

	if @tokenID is null and exists(select 1 from customerNft where tokenID is null and type=@type and name=@name and locationID = @locationID and customerID = @customerID)
	begin --recover newly created record in case there was a crash
		select @id = id from customerNft where tokenID is null and type=@type and name=@name and locationID = @locationID and customerID = @customerID
	end
	else
	begin
		insert into customerNft (createDate,type,tokenID, contractTokenID,contractAddress,mintTaskID,name,vendorAppID,vendorFees,serviceFee,serviceAppID,startDate,locationId,locationCost, customerID, harvestData )
		select getdate(), @type, @tokenID, @contractTokenID, @contractAddress, @mintTaskID, @name, @vendorAppID,@vendorFees,@serviceFee,@serviceAppID,@startDate,@locationID,@locationCost, @customerID, @harvestData
	
		select @id = SCOPE_IDENTITY()  
	end

	if isnull(@depostAppIDs,'') != ''
		insert into  customerNftDepositApps (nftID,depositAppID,hostingFee) 
		select @id, 
			value, 
			null
		from string_split(@depostAppIDs,',')

	if @id > 0
	begin
		if @bbWallets is not null and @vendorFees is not null
		begin
			declare @masterCustomerID int, @masterAddressID int, @masterCustomerName nvarchar(200)
			select @masterCustomerID = masterCustomerID 
			from theme
			where id = (select themeID from customer where id = @customerID)

			select @masterCustomerName = name from customer where id = @masterCustomerID 

			insert into customerAddress(customerID, company, name,createDate,type) 
			select @masterCustomerID,'nft fee - ' + @masterCustomerName,'nft fee - ' + @masterCustomerName,getdate(),1

			select @masterAddressID = SCOPE_IDENTITY()

			insert into destinationProfile(customerID,addressID,profileType,name,createDate,destinationWallet,incomingWallet,toCoinCode)      
			select @masterCustomerID,@masterAddressID,1,'client nft - ' + @name,getdate(),
				left(value,charindex('^',value,0)-1), 
				left(value,charindex('^',value,0)-1), 
				SUBSTRING(value, charindex('^',value,0)+1,20)
			from string_split(@bbWallets,',')
		end

		if @details is not null
		begin
			insert into customerNftAsset (nftID,createDate,name,serialNumber,internalName,description,power,output,brand,address,ipAddress,macAddress,algorithm)
			SELECT @id,
				getdate(),
				assets.value('(Name/text())[1]', 'nvarchar(100)') AS Name,
				assets.value('(SerialNumber/text())[1]', 'nvarchar(100)') AS SerialNumber,
				assets.value('(MinerName/text())[1]', 'nvarchar(100)') AS MinerName,
				assets.value('(Description/text())[1]', 'nvarchar(100)') AS Description,
				assets.value('(MinerPower/text())[1]', 'decimal(38,12)') AS MinerPower,
				assets.value('(OutputTH/text())[1]', 'decimal(10,4)') AS OutputTH,
				assets.value('(Brand/text())[1]', 'nvarchar(100)') AS Brand,
				assets.value('(Address/text())[1]', 'nvarchar(50)') AS Address,
				assets.value('(IP/text())[1]', 'nvarchar(50)') AS IP,
				assets.value('(Mac/text())[1]', 'nvarchar(50)') AS Mac,
				case 
					when assets.value('(MinerName/text())[1]', 'nvarchar(100)') like 'v1%' then 'Etchash'
					when assets.value('(MinerName/text())[1]', 'nvarchar(100)') in ('l7','l9','DG1') then 'Scrypt'
					when assets.value('(MinerName/text())[1]', 'nvarchar(100)') in ('KA3') then 'Kadena'
					when assets.value('(MinerName/text())[1]', 'nvarchar(100)') in ('KS5') then 'KHeavyHash'
					else 'SHA-256'
				end
			FROM  @details.nodes('/ArrayOfNFTAsset/NFTAsset') AS a(assets)
		end
	end
end
else
begin
	update customerNft set
		TokenID = isnull(@tokenID,TokenID),
		contractTokenID  = isnull(@contractTokenID,contractTokenID),
		contractAddress = isnull(@contractAddress,contractAddress), 
		mintTaskID = isnull(@mintTaskID,mintTaskID),
		name = isnull(@name,name),
		vendorFees = isnull(@vendorFees,vendorFees),
		harvestData = isnull(@harvestData,harvestData),
		startDate = isnull(@startDate,startDate),
		locationID = isnull(@locationID,locationID),
		locationCost = isnull(@locationCost,locationCost)
	where id = @id 

	if isnull(@depostAppIDs,'') != ''
	begin
		delete from customerNftDepositApps where nftID = @id

		insert into  customerNftDepositApps (nftID,depositAppID) 
		select @id, cast(value as int)
		from string_split(@depostAppIDs,',')
	end

	if isnull(@bbWallets, '') != ''
	begin
		DECLARE @destProfCustomerID INT, @destProfAddrID INT, @destProfName NVARCHAR(200);

		SELECT TOP 1
			@destProfCustomerID = dProf.customerID,
			@destProfAddrID = dProf.addressID,
			@destProfName = dProf.name
		FROM customerNftDepositApps dApps
		INNER JOIN customerApp vApp ON vApp.id = dApps.depositAppID
		INNER JOIN destinationProfile dProf ON dProf.destinationWallet = vApp.bbWallet AND dProf.toCoinCode = vApp.bankName
		WHERE dApps.nftID = @id AND dProf.destinationWallet NOT IN (select left(value,charindex('^',value,0)-1) from string_split(@bbWallets,','));

		IF @destProfCustomerID IS NOT NULL
		BEGIN
			insert into destinationProfile(customerID,addressID,profileType,name,createDate,destinationWallet,incomingWallet,toCoinCode)      
			select @destProfCustomerID,@destProfAddrID,1,@destProfName,getdate(),
				left(value,charindex('^',value,0)-1), 
				left(value,charindex('^',value,0)-1), 
				SUBSTRING(value, charindex('^',value,0)+1,20)
			from string_split(@bbWallets,',')
		END
	end
end

select id, customerID from customerNFT where id  = @id
GO

CREATE OR ALTER PROC [dbo].[spSaveMissedWorkers]
	@nftID as integer,
	@poolURL nvarchar(200) = null,
	@workers nvarchar(max) = null
AS
SET NOCOUNT ON;
	
	IF @workers is null return

	declare @workerTable table (workerName nvarchar(50))
	insert @workerTable 
	select value from string_split(@workers,',')

	insert into customerNftAssetMissing (nftID, poolURL, workerName, createDate)
	select
		@nftID,
		@poolURL,
		wt.workerName,
		getdate()
	from @workerTable as wt
		left join customerNftAsset as cna on cna.internalName like wt.workerName and cna.nftID = @nftID
		left join customerNftAssetMissing as cnam on cnam.workerName like wt.workerName and cnam.nftID = @nftID
	where cna.id is null and cnam.id is null

	UPDATE customerNftAssetMissing
	SET deleteDate = getdate()
	FROM customerNftAsset as cna
		inner join customerNftAssetMissing as cnam on cna.internalName like cnam.workerName
	WHERE cna.nftID = @nftID
		AND cnam.deleteDate is null
GO