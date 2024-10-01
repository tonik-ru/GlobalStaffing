ALTER proc [dbo].[spGetNFT]
@depositCustomerID int = null,
@serialNumbers nvarchar(max) = null,
@serialNum nvarchar(100) = null,
@tokenID int = null,
@name nvarchar(100) = null,
@id int = null,
@appID int = null,
@ownerCustomerID int = null,
@ownerCustomerIDs nvarchar(max) = null,
@tagIDs nvarchar(max) = null,
@logicalOperator tinyint = null,
@lockState int = null,
@taskState int = null,
@locations nvarchar(max) = null,
@brands nvarchar(max) = null,
@models nvarchar(max) = null,
@clientApps nvarchar(max) = null,
@assets nvarchar(max) = null,
@assetID int = null,
@searchType tinyint = null,
@searchPhrase nvarchar(max) = null,
@activeStatus nvarchar(max) = null,

@includeHashrate bit = null,
@includeFilters bit = null,
@includeHistory bit = null,
@operatorUerId int = null
as

	declare @msg varchar(100), @timestamp datetime
	set @timeStamp=getdate()


	declare @aIDtags table (id int) 
	declare @aIDtags2 table (id int) 

	--declare @aIDhash table (id int, activeStatus tinyint, currentHashrate bigint, avgHashrate bigint)

	declare @nids table (id int)
	declare @aids table (id int, nftID int, activeStatus tinyint, currentHashrate bigint, avgHashrate bigint, upTimeMinutes int)

	if @tagIDs is not null
	begin
		--get all assets for all tags
		declare @tID int
		declare cur CURSOR FORWARD_ONLY FOR 
			SELECT cast(value as int) from string_split(@tagIDs,',')
		open cur
		FETCH NEXT FROM cur into @tID
		WHILE @@FETCH_STATUS = 0
		BEGIN		
			insert into @aIDtags 
			select assetID 
			from nftTag where tagID = @tid

			FETCH NEXT FROM cur into @tID
		end
		close cur
		deallocate cur

		--segment tags by logical operator
		declare @totalTags int
		select @totalTags = (SELECT count(*) from string_split(@tagIDs,','))
		if @logicalOperator = 1 -- AND
			insert into @aIDtags2
			select distinct id
			from @aIDtags 
			group by id
			having count(*) = @totalTags 
		else if @logicalOperator = 3 --NOT
			insert into @aIDtags2
			select distinct c.id
			from customerNftAsset c left join @aIDtags as ids on c.id = ids.id
			where ids.id is null
			and c.deleteDate is null
		else if @logicalOperator = 2 --OR
			insert into @aIDtags2
			select distinct id
			from @aIDtags 
	end

	/*
	insert into @aIDhash
	select a.id, case 
				when max(wLong.assetID) is null and max(wShort.assetID) is null then 0 --unknown
				when max(wShort.assetID) is not null and avg(wShort.hourHashrate) < avg(wVeryLong.hourHashrate) * .8 then 2 --partial 
				when min(isnull(wShort.assetID,0)) is null and max(isnull(wMed.assetID,0)) is not null then 3 --interruption
				when min(isnull(wShort.assetID,0)) is null and max(isnull(wMed.assetID,0)) is null then 4 --inactive
				else 1 --active
			 end
			,avg(wShort.hourHashrate),avg(wLong.hourHashrate)
	from customerNftAsset a 
		left join (select assetID, max(createDate) dt from nftMininStatsWorkers group by assetID) as wShortPrep on a.id = wShortPrep.assetID 
		left join nftMininStatsWorkers wShort on wShort.createDate = wShortPrep.dt and wShort.assetID = wShortPrep.assetID and a.id = wShort.assetID 
		left join nftMininStatsWorkers wMed on wMed.createDate > dateadd(hour,-1,getdate()) and  a.id = wMed.assetID 
		left join nftMininStatsWorkers wLong on wLong.createDate > dateadd(hour,-3,getdate()) and  a.id = wLong.assetID 
		left join nftMininStatsWorkers wVeryLong on wVeryLong.createDate > dateadd(day,-3,getdate()) and a.id = wVeryLong.assetID 
	group by a.id
	*/

		set @msg = 'b - ' + convert(varchar(20),getdate() - @timeStamp,114)
		print @msg
		set @timeStamp=getdate()

	select nftID, max(createDate) 'dt' 
	into #workerstats
	from nftMining.dbo.nftMininStatsWorkers with (NOLOCK)
	where createdate > dateadd(week,-1,getdate())
	group by nftID

		set @msg = 'b1 - ' + convert(varchar(20),getdate() - @timeStamp,114)
		print @msg
		set @timeStamp=getdate()

	insert into @aids (id,nftID,activeStatus,currentHashrate,avgHashrate,upTimeMinutes) 
	SELECT a.id, n.id,isnull(w.activeStatus,0), max(w.hourHashrate), max(w.hour3Hashrate),max(w.upTimeMinutes)
	FROM customerNft n inner join customerNftAsset a on n.id = a.nftID 
		inner join customerAppNft app on n.id = app.nftID 
		left join @aIDtags2 as tags on a.id = tags.id 
		left join #workerstats as dts on n.id = dts.nftID 
		left join nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) on w.assetID = a.id and w.createDate = dts.dt 
		left join customerNftAssetLock l on a.id = l.assetID 
		left join helpDeskTasks task on a.id = task.assetID and task.createDate > dateadd(month,-2,getdate()) and task.platformID = 1
		left join helpDeskTasks ticket on a.id = ticket.assetID and ticket.createDate > dateadd(month,-2,getdate()) and ticket.platformID != 1
	where
		a.deleteDate is null
		and (@serialNum is null or a.serialNumber = @serialNum)
		and (@id is null or n.id = @id)
		and (@tokenID is null or n.contractTokenID = @tokenID)
		and (@name is null or n.name = @name)
		and (@serialNumbers is null or a.serialNumber in (select value from string_split(@serialNumbers,',')))
		and (@appID is null or app.appID = @appID)
		and (@depositCustomerID is null or n.customerID = @depositCustomerID)
		and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
		and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
		and (@tagIDs is null or tags.id is not null)
		and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
		and (@brands is null or a.brand in (select value from string_split(@brands,',')))
		and (@models is  null or a.name in (select value from string_split(@models,',')))
		and (@clientApps is null or n.id in (select nftID from customerNftDepositApps where appID in (select cast(value as int) from string_split(@clientApps,','))))
		and (@assetID is null or a.id = @assetID)
		and (@assets is null or a.id in (select cast(value as int) from string_split(@assets,',')))
		and (@activeStatus is null or isnull(activeStatus,0) in (select cast(value as int) from string_split(@activeStatus,',')))
		and (@searchType is null 
				or (@searchType in(0,1) and (a.name like @searchPhrase + '%' or a.brand like @searchPhrase + '%'))
				or (@searchType in(0,2) and cast(a.output as nvarchar(20)) like @searchPhrase + '%')
				or (@searchType in(0,3) and a.address like @searchPhrase + '%')
				or (@searchType in(0,4) and (a.ipAddress like @searchPhrase + '%' or a.macAddress like @searchPhrase + '%'))
				or (@searchType in(0,5) and a.internalName like @searchPhrase + '%')
				or (@searchType in(0,9) and (a.serialNumber like @searchPhrase + '%' or a.psuSerialNumber like @searchPhrase + '%'))
			)
		and (@lockState is null
				or (@lockState = 1 and l.assetID is null) --not locked
				or (@lockState = 2 and l.lockBy = @operatorUerId) --locked by me
				or (@lockState = 3 and l.lockBy is not null) --locked by anybody
				or (@lockState = 4 and l.lockBy is not null and l.lockBy != @operatorUerId) --locked by me
			)
		and (@taskState is null
				or (@taskState = 1 and task.id is null) --no task
				or (@taskState = 2 and task.id is not null and task.closeDate is null) --open task
				or (@taskState = 3 and task.id is not null and task.closeDate is not null) --closed task
				or (@taskState = 4 and ticket.id is not null and task.closeDate is null) --open ticket
				or (@taskState = 5 and ticket.id is not null and task.closeDate is not null) --closed ticket
			)
	group by a.id, n.id,isnull(w.activeStatus,0)

	set @msg = 'c - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	if @id is not null --during nft create process assets might not be available yet
		insert into @nids select @id
	else
		insert into @nids
		SELECT distinct nftID 
		FROM @aids 
		WHERE nftID not in(171,176,179,180,184,186,187) -- comment this to get all records


	SELECT n.id,n.createDate,n.startDate,n.type,n.tokenID,n.contractTokenID,n.contractAddress,n.mintTaskID,
		n.name,n.serviceAppID,n.serviceFee,n.vendorAppID,vApp.customerid 'vendorCustomerID', n.vendorFees, n.harvestData,
		loc.name 'locationName',locationCost,loc.basePriceMarketPairID, 'locationID' = loc.id, 
		n.harvestData
	FROM customerNft n inner join @nids as ids on n.id = ids.id
		inner join customerNftLocation loc on loc.id = n.locationID  
		left join customerapp vApp on vApp.id = n.vendorAppID 

	select dApps.nftID, dApps.depositAppID, dApp.bankID, dApp.bankName  
	from customerNftDepositApps dApps inner join @nids as ids on dApps.nftID = ids.id
		left join customerapp dApp on dapp.id = dApps.depositAppID 

	set @msg = 'd - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	SELECT 'id' = a.nftID,
		'assetID' = a.id,
		a.serialNumber,
		a.brand, 
		a.name,
		a.description,
		'MinerName' = a.internalName,
		'MinerPower' = a.power,
		'OutputTH' =  a.output,
		a.address,
		a.createDate,
		a.internalName,
		a.ipAddress,
		a.macAddress,
		a.psuSerialNumber,
		ids.activeStatus,
		ids.currentHashrate,
		ids.avgHashrate,
		ids.upTimeMinutes,
		l.lockBy,
		'lockByName' = u.fname + ' ' + u.lname, 
		l.lockByDate,
		'versionStamp' = convert(bigint,l.versionStamp),
		'locationId' = loc.id,
		'locationName' = loc.name,
		a.hostingType,
		a.sellerwarrantydate,
		a.manufwarrantydate,
		a.algorithm,
		a.errorID,
		a.stageID,
		a.managementID,

		a.unitCost,
		a.unitCostFinal,
		a.purchaseDate,
		a.purchasePO,
		a.poID,
		a.soID,
		a.shipDate
	FROM customerNftAsset a
		inner join @aids as ids on a.id = ids.id
		inner join customerNft n on n.id = a.nftID 
		inner join customerNftLocation loc on loc.id = n.locationID  
		--inner join @aIDhash as h on a.id = h.id 
		left join customerNftAssetLock l on a.id = l.assetID 
		left join users u on l.lockBy = u.id 

	set @msg = 'e - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	SELECT n.id, n.preferredFeeAccountID, n.nftID, n.customerID,n.appID,n.ownership, n.createDate , c.coinCode,c.fiatCode, c.name, 'user' = u.fname + ' ' + u.lname
	from customerAppNft n inner join @nids ids on n.nftID = ids.id 
		inner join customer c on c.id = n.customerID 
		inner join users u on c.masterUserID = u.id

	SELECT n.id,
		fees.value('(Description/text())[1]', 'nvarchar(100)') AS Description,
		fees.value('(valueP/text())[1]', 'money') AS valueP,
		fees.value('(valueF/text())[1]', 'money') AS valueF
	FROM customerNft n
		inner join @nids as ids on n.id = ids.id
		cross apply vendorFees.nodes('/ArrayOfNFTFeeDetail/NFTFeeDetail') AS a(fees)

	set @msg = 'f - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	SELECT n.id,
		fees.value('(name/text())[1]', 'nvarchar(100)') AS name,
		fees.value('(value/text())[1]', 'decimal(8,4)') AS value
	FROM customerNft n
		inner join @nids as ids on n.id = ids.id
		cross apply vendorFees.nodes('/ArrayOfNFTFeeDetail/NFTFeeDetail/extras/NFTFeeDetailExtra') AS a(fees)

	select t.assetID,t.tagID, ts.tag, ts.color, ts.icon, ts.dueDate
	from nftTag t inner join customerNftAsset a on t.assetID = a.id 
		inner join @aids as ids on a.id = ids.id
		inner join nftTags ts on ts.id = t.tagID 

	select b.*
	from customerNftPendingBalance b
		inner join @nids as ids on b.nftID  = ids.id
		
	select att.id, att.type, att.nftId, att.assetID, att.name, att.filename, att.startDate,att.endDate,att.renewInterval,att.createDate 
		,'createBy' =  u.fname + ' ' + u.lname
	from customerNftAttachment att 
		inner join @nids as ids on att.nftID = ids.id
		inner join users u on u.id = att.createBy 
	where att.deleteDate is null
	UNION
	select att.id, att.type, att.nftId, att.assetID, att.name, att.filename, att.startDate,att.endDate,att.renewInterval,att.createDate 
		,'createBy' =  u.fname + ' ' + u.lname
	from customerNftAttachment att 
		inner join @aids ids on ids.id = att.assetID
		inner join users u on u.id = att.createBy 
	where att.deleteDate is null

	set @msg = 'g - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	if @includeHashrate=1
		select a.id, stamp, 'workerName' = a.internalName,  'hashrate' = avg(isnull(hourHashrate,0) / 10000000) * 10000000, 'minHashrate' = min(hourHashrate)
		from nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) inner join customerNftAsset a on a.id = w.assetID 
			inner join @aids as ids on a.id = ids.id
		where stamp >= dateadd(HOUR,-72,getdate())
		group by  a.id, a.internalName, stamp
		order by  a.id, a.internalName, stamp
	else
		select null 'id' where 1=0

	if @includeFilters=1
	begin
		select distinct type=1,brand 'id', brand 'value','parent'='','tag2'='' 
		from customerNftAsset a 
			inner join customerNft n on n.id = a.nftID 
			inner join customerAppNft app on n.id = app.nftID 
		where isnull(brand,'') != ''
			and n.customerID = @depositCustomerID
			and (@models is  null or a.name in (select value from string_split(@models,',')))
			and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
			and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
			and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
			and a.deleteDate is null
		union

		select distinct type=2,a.name 'id',a.name 'value','parent'=brand,'tag2'='' 
		from customerNftAsset a 
			inner join customerNft n on n.id = a.nftID 
			inner join customerAppNft app on n.id = app.nftID 
		where isnull(brand,'') != ''
			and n.customerID = @depositCustomerID
			and (@brands is null or a.brand in (select value from string_split(@brands,',')))
			and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
			and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
			and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
			and a.deleteDate is null
		union

		select distinct type=3,cast(loc.id as varchar(50)), loc.name 'value','parent'='','tag2'='' 
		from customerNftAsset a 
			inner join customerNft n on n.id = a.nftID 
			inner join customerAppNft app on n.id = app.nftID 
			inner join customerNftLocation loc on loc.id = n.locationID  
		where n.customerID = @depositCustomerID
			and (@brands is null or a.brand in (select value from string_split(@brands,',')))
			and (@models is  null or a.name in (select value from string_split(@models,',')))
			and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
			and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
			and a.deleteDate is null
			and loc.hostingSpaces > 0
		union

		select distinct type=4,cast(c.id as varchar(20)), 'user' = u.fname + ' ' + u.lname, 'parent'='','tag2'=isnull(clientAdd.name,c.name  )
		from customerApp app 
			inner join customerNftDepositApps dApps on dApps.depositAppID = app.id 
			inner join customerNft n on n.id = dApps.nftID 
			inner join customerNftAsset a on n.id = a.nftID 
			inner join customerAppNft an on n.id = an.nftID 
			--inner join customerNftLocation loc on loc.id = n.locationID  
			inner join customer c on c.id = an.customerID 
			inner join users u on c.masterUserID = u.id 
			left join customerApp clientApp on clientApp.id = an.appID 
			left join destinationProfile clientP on clientP.customerID = @depositCustomerID and clientP.incomingWallet = clientApp.bankID 
			left join customerAddress clientAdd on clientAdd.id = clientP.addressID 
		where n.customerID = @depositCustomerID
			and (@brands is null or a.brand in (select value from string_split(@brands,',')))
			and (@models is  null or a.name in (select value from string_split(@models,',')))
			and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
			and a.deleteDate is null

	end
	else
		select null 'type' where 1=0

	set @msg = 'h - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	if @includeHistory=1
	begin
		select h.id,h.assetID, h.changeType, h.createDate, 'createBy' = u.fname + ' ' + u.lname, notes, h.changeReason--, h.cost , h.fromAddress, h.toAddress, h.poNumber, h.salesNumber, h.shippingCost, h.taxCost, h.trackingNumber 
		from customerNftAssetHistory h inner join @aids ids on ids.id = h.assetID 
			left join users u on u.id= h.createBy
		where h.createDate > dateadd(month,-6,getdate())
			and systemLock is null
		order by h.createDate desc

		select att.id, att.type, att.nftId, att.historyID, att.name, att.filename, att.startDate,att.endDate,att.renewInterval,att.createDate 
		,'createBy' =  u.fname + ' ' + u.lname
		from customerNftAssetHistory h inner join @aids ids on ids.id = h.assetID
		inner join customerNftAttachment att on h.id = att.historyID 
		inner join users u on u.id = att.createBy 
		where att.deleteDate is null
		order by att.createDate desc

		select t.assetID, 'createBy' = u.fname + ' ' + u.lname,t.createDate,t.closeDate,'title' = t.summary, t.url, t.platformID
		from helpDeskTasks t inner join @aids ids on ids.id = t.assetID 
			left join users u on u.id= t.createBy
		where t.createDate > dateadd(month,-6,getdate())
		order by t.createDate desc
	end
	else
	begin
		select 'id'=h.assetID,h.assetID, 'ct'=count(*) 
		from customerNftAssetHistory h inner join @aids ids on ids.id = h.assetID --id=hassetID is dummy data to make it unique
		where h.createDate > dateadd(month,-6,getdate())
			and systemLock is null
		group by h.assetID 

		select att.historyID, 'ct'=0
		from customerNftAttachment att
		where 1=0
		
		select t.assetID, 'ct'=0,
			'ctTask'= sum(case when t.platformID=1 then 1 else 0 end),
			'ctTicket' = sum(case when t.platformID !=1 then 1 else 0 end)
		from helpDeskTasks t inner join @aids ids on ids.id = t.assetID 
		where t.createDate > dateadd(month,-6,getdate())
		and t.closeDate is null
		group by t.assetID 
	end

	drop table #workerstats 
GO
