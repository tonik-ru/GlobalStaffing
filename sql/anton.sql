ALTER proc [dbo].[spGetRandomIntermediateProfile]
	@customerID int
as
	declare @segmentID int 
	select @segmentID = intermediateSegmentID from customer where id = @customerID 

	select top 1 p.*, t.url AS themeUrl from intermediateProfile p
	INNER JOIN  dbo.customer c ON c.id = @customerID
	INNER JOIN dbo.theme t ON t.id = c.themeID
	where p.id not in(
		select intermediateProfileID
		from intermediateTransaction
		where customerID = @customerID and dt>DATEADD(m,-1,getdate()))
	and (
		(@segmentID is null and p.intermediateSegmentID is null) or p.intermediateSegmentID = @segmentID
		) 
	order by newid()

GO