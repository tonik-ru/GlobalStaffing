ALTER proc [dbo].[spSaveNFTMiningStat]
	@nftID int,
	@total int = null,
	@active int = null,
	@stats nvarchar(max) = null,
	@inactiveWorkers nvarchar(max) = null,
	@workers nvarchar(max) = null
AS

declare @nftIDPrm int

SET @nftIDPrm = @nftID

	declare @msg varchar(100), @timestamp datetime

	declare @newInactiveWorker bit = 0, @id int = null
	--declare @alertWorkers table (assetID int, activeStatus int)
	DROP TABLE IF EXISTS #alertWorkers
	CREATE TABLE #alertWorkers (assetID int, activeStatus int)

	set nocount on
	set @timeStamp=getdate()

	if @total is not null
	begin
		--if @inactiveWorkers is not null and not exists(
		--												select 1
		--												from (
		--													select *
		--													from string_split((select top 1 inactiveWorkers from nftMiningStats where nftID=@nftIDPrm order by createDate desc),',')  as rawData
		--													) as data
		--												where data.value in (select * from string_split(@inactiveWorkers,',')    )
		--											  )
		--		select @newInactiveWorker=1

		if @newInactiveWorker = 1 or not exists(select 1 from nftMining.dbo.nftMiningStats where nftID = @nftIDPrm and stamp = DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0))
		begin
			insert into nftMining.dbo.nftMiningStats (nftid,createDate,totalMiners,activeMiners,stamp,inactiveWorkers )
			select 
				@nftIDPrm,
				getdate(),
				@total,
				@active,
				DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0),
				@inactiveWorkers 

			select @id = SCOPE_IDENTITY()
		end
		else
		begin
			select top 1 @id=id from nftMining.dbo.nftMiningStats where nftID = @nftIDPrm order by createDate desc OPTION (RECOMPILE)
		end

		set @msg = 'b - ' + convert(varchar(20),getdate() - @timeStamp,114)
		print @msg
		set @timeStamp=getdate()

		declare @dt datetime = getdate()
/*
		insert into nftMining.dbo.nftMininStatsWorkers (nftID,statID,createDate,stamp,assetID,minHashrate,hourHashrate)
		select @nftIDPrm,@id,@dt,
			DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0),
			a.id,
			j.minHashrate,
			j.hourHashrate
		FROM OPENJSON(@workers)
			WITH
				(minHashrate bigint
				,hourHashrate bigint
				,name nvarchar(50)) j right join customerNftAsset a on j.name = a.internalName
		where a.nftID = @nftIDPrm and a.deleteDate is null
*/

	DROP TABLE IF EXISTS #json 

		select j.name,
			j.minHashrate,
			j.hourHashrate,
			j.rejectRate,
			j.lastShare,
			j.reconnects
		into #json
		FROM OPENJSON(@workers)
			WITH
				(minHashrate bigint
				,hourHashrate bigint
				,name nvarchar(50)
				,rejectRate decimal(5,3)
				,lastShare datetime
				,reconnects int) j 

		insert into nftMining.dbo.nftMininStatsWorkers (nftID,statID,createDate,stamp,assetID,minHashrate,hourHashrate,rejectRate,lastShare,reconnects)
		select @nftIDPrm nftID, @id statID, @dt createDate,
					DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0) stamp,
					a.id assetID,
					j.minHashrate,
					j.hourHashrate,
					j.rejectRate,
					j.lastShare,
					j.reconnects
		from #json j right join customerNftAsset a on j.name = a.internalName
				where a.nftID = @nftIDPrm and a.deleteDate is null

		set @msg = 'c - ' + convert(varchar(20),getdate() - @timeStamp,114)
		print @msg
		set @timeStamp=getdate()

DROP TABLE IF EXISTS #ShortHr
DROP TABLE IF EXISTS #MedMaxMin
DROP TABLE IF EXISTS #LongAvgHr
DROP TABLE IF EXISTS #VeryLongAvgHr
DROP TABLE IF EXISTS #HistMaxHr
DROP TABLE IF EXISTS #Res	

select assetID, wShortMaxHr = max(isnull(hourHashrate,0)), wShortMinHr = min(isnull(hourHashrate,0)), wShortMaxMin = max(isnull(minHashrate,0))
into #ShortHr
from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
where createDate =  @dt --and assetID = 6659
group by assetID


select wMedMaxMin = max(isnull(minHashrate,0)), nft.assetID
into #MedMaxMin
from nftMining.dbo.nftMininStatsWorkers   nft  with (forceseek)
join
(SELECT id, createDate, assetID from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
where nftID = @nftIDPrm and createDate = @dt) src on nft.id = src.id
where nft.createDate > dateadd(hour,-2,@dt)  
group by nft.assetID
order by nft.assetID

select wLongAvgHr = avg(isnull(hourHashrate,0) / 100000000) * 100000000, nft.assetID
into #LongAvgHr
from nftMining.dbo.nftMininStatsWorkers  nft  with (forceseek)
join
(SELECT id, createDate, assetID from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
where nftID = @nftIDPrm and createDate = @dt) src on nft.id = src.id
where  nft.createDate > dateadd(hour,-3,@dt) 
group by nft.assetID
order by nft.assetID

select wVeryLongAvgHr = avg(isnull(hourHashrate,0) / 100000000) * 100000000, nft.assetID
into #VeryLongAvgHr
from nftMining.dbo.nftMininStatsWorkers  nft  with (forceseek)
join
(SELECT id, createDate, assetID from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
where nftID = @nftIDPrm and createDate = @dt) src on nft.id = src.id
where  nft.createDate > dateadd(day,-3,@dt)
group by nft.assetID
order by nft.assetID

select wHistMaxHr = max(isnull(hourHashrate,0)), nft.assetID
into #HistMaxHr
from nftMining.dbo.nftMininStatsWorkers   nft  with (forceseek)
join
(SELECT id, createDate, assetID from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
where nftID = @nftIDPrm and createDate = @dt) src on nft.id = src.id
group by hourHashrate,nft.assetID
order by nft.assetID


SELECT nft.Id, SH.assetID,
	wShortMaxHr,
	wShortMinHr,
	wShortMaxMin,
	wMedMaxMin,
	wLongAvgHr,
	wVeryLongAvgHr,
	wHistMaxHr,
[status] = case 
		when wHistMaxHr = 0 then 0 --unknown
		when wShortMaxHr > 0 and wShortMaxHr < wVeryLongAvgHr * .8 then 2 --partial 
		when wShortMaxMin = 0 and wMedMaxMin > 0 then 3 --interruption
		when wShortMaxMin = 0 then 4 --inactive
		else 1 --active
		end
into #Res
FROM #ShortHr SH
JOIN #MedMaxMin	MM	ON SH.assetID = MM.assetID
JOIN #LongAvgHr	LH	ON SH.assetID = LH.assetID
JOIN #VeryLongAvgHr	VLH ON SH.assetID = VLH.assetID
JOIN #HistMaxHr	HMH	ON SH.assetID = HMH.assetID
JOIN nftMining.dbo.nftMininStatsWorkers nft ON nft.assetID  = SH.assetID and nft.createDate = @dt;

WITH CTE AS
(
	SELECT *
	, upTime = CASE WHEN [status] = 1 THEN
			(select ISNULL((select top 1 upTime = DATEDIFF(MINUTE,createDate,getdate()) 
					from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) 
					where assetID = #Res.assetID and activeStatus in (2,3,4) order by createDate desc),
					(select  DATEDIFF(minute,createDate,getdate()) from customerNftAsset where id = #Res.assetID )))
				WHEN [status] IN (3,4) THEN 
			(select ISNULL((select top 1  DATEDIFF(MINUTE,createDate,getdate()) * -1 
					from nftMining.dbo.nftMininStatsWorkers WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) 
					where assetID = #Res.assetID and activeStatus in (1,2) order by createDate desc),
					(select DATEDIFF(minute,createDate,getdate()) * -1 from customerNftAsset where id = #Res.assetID )))
				ELSE 0 END
	FROM #Res
)

	update w set
		activeStatus = r.[status],
		hour3Hashrate = r.wLongAvgHr,
		upTimeMinutes = r.upTime 
	from nftMining.dbo.nftMininStatsWorkers w  join CTE r ON  w.id = r.id

/****************************************************TO TEST
	SELECT *
	, upTime = CASE WHEN [status] = 1 THEN
			(select ISNULL((select top 1 upTime = DATEDIFF(MINUTE,createDate,getdate()) 
					from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) 
					where assetID = #Res.assetID and activeStatus in (2,3,4) order by createDate desc),
					(select  DATEDIFF(minute,createDate,getdate()) from customerNftAsset where id = #Res.assetID )))
				WHEN [status] IN (3,4) THEN 
			(select ISNULL((select top 1  DATEDIFF(MINUTE,createDate,getdate()) * -1 
					from nftMining.dbo.nftMininStatsWorkers WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) 
					where assetID = #Res.assetID and activeStatus in (1,2) order by createDate desc),
					(select DATEDIFF(minute,createDate,getdate()) * -1 from customerNftAsset where id = #Res.assetID )))
				ELSE 0 END
	FROM #Res
	order by id
*****************************************************************************/
if exists (SELECT 1 FROM #Res where [status] in (2,3,4))
begin
	declare @lastOnlineDt datetime 

	select top 1 @lastOnlineDt = createDate from nftMining.dbo.nftMininStatsWorkers nft join #Res ON nft.assetID = #res.assetID 
	where  activeStatus = 1 order by createDate desc

	delete r from customerNftAssetAlert caa join #Res r on caa.assetID = r.assetID
	where caa.createDate > isnull(@lastOnlineDt,'1/1/2000') and caa.[status]  in (2,3,4) and r.[status] in (2,3,4)

	delete r from #alertWorkers aw join #Res r on aw.assetID = r.assetID
	where  r.[status] in (2,3,4)

		insert into #alertWorkers
		select assetID, [status] from #Res where [status] in (2,3,4)
end

DROP TABLE IF EXISTS #ShortHr
DROP TABLE IF EXISTS #MedMaxMin
DROP TABLE IF EXISTS #LongAvgHr
DROP TABLE IF EXISTS #VeryLongAvgHr
DROP TABLE IF EXISTS #HistMaxHr
DROP TABLE IF EXISTS #Res

/*			--select nftIDPrm = @nftIDPrm , createDate = @dt
			--SELECT id, assetID  from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
			--where nftID = @nftIDPrm and createDate = @dt 

		--update status and current hashrate
		declare @wID int, @aID int, @status int

		declare @wShortMaxHr bigint = 0, @wShortMinHr bigint = 0, @wShortMaxMin bigint = 0,
				@wMedMaxMin bigint = 0,
				@wLongAvgHr bigint = 0,
				@wVeryLongAvgHr bigint = 0,
				@wHistMaxHr bigint = 0, 
				@upTime int = null

		declare cur CURSOR FORWARD_ONLY FOR 
			SELECT id, assetID  from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
			where nftID = @nftIDPrm and createDate = @dt  --OPTION (RECOMPILE)
		open cur
		FETCH NEXT FROM cur into @wID,@aID
		WHILE @@FETCH_STATUS = 0
		BEGIN


			select @wShortMaxHr = max(isnull(hourHashrate,0)), @wShortMinHr = min(isnull(hourHashrate,0)), @wShortMaxMin = max(isnull(minHashrate,0))
			from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
			where createDate = @dt and assetID = @aID

			select @wMedMaxMin = max(isnull(minHashrate,0))
			from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
			where assetID = @aID and createDate > dateadd(hour,-2,getdate())  

			select @wLongAvgHr = avg(isnull(hourHashrate,0) / 100000000) * 100000000
			from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
			where assetID = @aID and createDate > dateadd(hour,-3,getdate()) 

			select @wVeryLongAvgHr = avg(isnull(hourHashrate,0) / 100000000) * 100000000
			from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
			where assetID = @aID and createDate > dateadd(day,-3,getdate())
		
			select @wHistMaxHr = max(isnull(hourHashrate,0))
			from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
			where assetID = @aID

			select @status = case 
						when @wHistMaxHr = 0 then 0 --unknown
						when @wShortMaxHr > 0 and @wShortMaxHr < @wVeryLongAvgHr * .8 then 2 --partial 
						when @wShortMaxMin = 0 and @wMedMaxMin > 0 then 3 --interruption
						when @wShortMaxMin = 0 then 4 --inactive
						else 1 --active
					 end

			if @status = 1
			begin
				select top 1 @upTime = DATEDIFF(MINUTE,createDate,getdate()) 
				from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) 
				where assetID = @aID and activeStatus in (2,3,4) order by createDate desc
				if @upTime is null
					select @upTime = DATEDIFF(minute,createDate,getdate()) from customerNftAsset where id = @aID 
			end
			else if @status in (3,4)
			begin
				select top 1 @upTime = DATEDIFF(MINUTE,createDate,getdate()) * -1 from nftMining.dbo.nftMininStatsWorkers WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) where assetID = @aID and activeStatus in (1,2) order by createDate desc
				if @upTime is null
					select @upTime = DATEDIFF(minute,createDate,getdate()) * -1 from customerNftAsset where id = @aID 
			end
			else
				select @upTime = 0
				

			update nftMining.dbo.nftMininStatsWorkers set
				activeStatus = @status,
				hour3Hashrate = @wLongAvgHr,
				upTimeMinutes = @upTime 
			from nftMining.dbo.nftMininStatsWorkers w
			where w.id = @wID

			if @status in (2,3,4)
			begin
				declare @lastOnlineDt datetime 
				select top 1 @lastOnlineDt = createDate from nftMining.dbo.nftMininStatsWorkers WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) where assetID = @aID and activeStatus = 1 order by createDate desc

				if not exists(select 1 from customerNftAssetAlert where assetID = @aID and createDate > isnull(@lastOnlineDt,'1/1/2000') and status = @status)
					and not exists(select 1 from @alertWorkers where assetID = @aID)
					insert into @alertWorkers
					select @aID, @status 
			end

			select @wShortMaxHr  = 0, @wShortMinHr  = 0, @wShortMaxMin  = 0,
				@wMedMaxMin  = 0,
				@wLongAvgHr  = 0,
				@wVeryLongAvgHr  = 0,
				@wHistMaxHr  = 0, 
				@upTime  = null

			FETCH NEXT FROM cur into @wID, @aID
		end
		close cur
		deallocate cur
*/
	end

	set @msg = 'd - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	if @stats is not null
	begin
		--declare @allstats table (dt datetime ,hashrate DECIMAL(20, 5) ,rejectrate DECIMAL(38, 18))

		DROP TABLE IF EXISTS #allstats 
		CREATE TABLE #allstats (dt datetime ,hashrate DECIMAL(20, 5) ,rejectrate DECIMAL(38, 18), poolTypeId int)

		insert into #allstats
		select *
		FROM OPENJSON(@stats)
			WITH
				(dt datetime
				,hashrate DECIMAL(20, 5)
				,rejectrate DECIMAL(38, 18)
				,poolTypeId int) j

		--update whatever possible
		update nftMining.dbo.nftMiningStats set 
			hashrate = case when s.hashrate is null then j.hashrate when isnull(s.hashrate,0) > isnull(j.hashrate,0) then s.hashrate else j.hashrate end ,
			rejectrate = case when s.rejectrate is null then j.rejectrate when isnull(s.rejectrate,0) > isnull(j.rejectrate,0) then s.rejectrate else j.rejectrate end ,
			poolTypeID = j.poolTypeId
		from nftMining.dbo.nftMiningStats s inner join #allstats as j on s.stamp = j.dt
		where s.nftID = @nftIDPrm
		and (
			(s.hashrate is null and s.rejectrate is null)
			or
			(s.stamp = DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0))
			)

		--find missing gaps
		if @id is not null
		begin
		declare @missing table (dt datetime)
		DECLARE @min DATETIME,
				@max datetime,
				@diff int

		SELECT @min = MIN(stamp), @max = MAX(stamp), @diff = DATEDIFF(HOUR, MIN(stamp), MAX(stamp)) + 1
		FROM    nftMining.dbo.nftMiningStats
		WHERE	DATEADD(WEEK,1,createDate) >  getdate()
		and nftID = @nftIDPrm
		 OPTION (RECOMPILE)

		;with cte as
		(
			select top (@diff) NAME, ROW_NUMBER() OVER(ORDER BY (SELECT 1)) hr from sys.all_columns
		)
		INSERT @missing
		 select DATEADD(HOUR, hr-1, @min) msng
		 from cte LEFT JOIN
				(SELECT stamp FROM nftMining.dbo.nftMiningStats
				WHERE DATEADD(WEEK,1,createDate) >  getdate()
				and nftID = @nftIDPrm and totalMiners > 0
				) mis ON DATEADD(HOUR, hr-1, @min) = stamp
		 where stamp IS NULL
		  OPTION (RECOMPILE)
/*
			;WITH    q(s, e) AS
					(
					SELECT  MIN(stamp), MAX(stamp)
					FROM    nftMiningStats
					WHERE	DATEADD(MONTH,3,getdate()) > createDate 
					and nftID = @nftIDPrm
					UNION ALL
					SELECT  DATEADD(hour, 1, s), e
					FROM    q
					WHERE   s < e
					)
			insert into @missing
			SELECT  s FROM    q
			WHERE   s NOT IN
					(SELECT  stamp FROM    nftMiningStats
					WHERE DATEADD(MONTH,3,getdate()) > createDate 
					and nftID = @nftIDPrm and totalMiners > 0)
			OPTION (MAXRECURSION 0);
*/
		set @msg = 'e - ' + convert(varchar(20),getdate() - @timeStamp,114)
		print @msg
		set @timeStamp=getdate()

			if exists(select 1 from @missing)
			begin
				--try to fill missing gaps by given hashrate
				declare @missingDt datetime 
				declare cur CURSOR FORWARD_ONLY FOR 
					SELECT dt
					FROM @missing
				open cur
				FETCH NEXT FROM cur into @missingDt
				WHILE @@FETCH_STATUS = 0
				BEGIN	
					declare @totalMachines int , @knownRate decimal(15, 5), @units int, @activeMachines int
					select @totalMachines = max(totalMiners) 
						,@knownRate = avg((hashrate + rejectrate) / activeMiners) 
						,@activeMachines = max(activeMiners)
					from nftMining.dbo.nftMiningStats where nftid = @nftIDPrm and createDate > dateadd(day,-3,@missingDt) and createDate < dateadd(day,3,@missingDt) and hashrate > 0 and activeMiners > 0

					select @units = (hashrate + rejectrate) / @knownRate
					from #allstats where dt = @missingDt 
				
					if @units > @totalMachines
						set @units = @totalMachines 
					if @activeMachines - @units < 2
						set @units = @activeMachines

					if @units is not null
					begin
						delete from nftMining.dbo.nftMiningStats where nftID = @nftIDPrm and isnull(activeMiners,0) = 0 and createDate = @missingDt
						insert into nftMining.dbo.nftMiningStats (nftid,createDate,totalMiners,activeMiners,stamp)
						select 
							@nftIDPrm,
							@missingDt,
							@units,
							@units,
							@missingDt 
					end

					FETCH NEXT FROM cur into @missingDt
				END	
				close cur
				deallocate cur			
			end 
		end

	end

	set @msg = 'f - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	select w.assetID,w.activeStatus,a.serialNumber,a.address,a.internalName,a.ipAddress, a.nftID, l.name 'location'     
	from #alertWorkers as w inner join customerNftAsset a on w.assetID = a.id 
		inner join customerNft n on n.id = a.nftID 
		inner join customerNftLocation l on l.id = n.locationID 
	order by l.name, a.nftID,w.activeStatus  

	insert into customerNftAssetAlert (assetID,createDate,status)
	select assetID,getdate(),activeStatus
	from #alertWorkers 



