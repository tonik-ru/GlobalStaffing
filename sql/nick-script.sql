if not exists (select top 1 1 from sys.tables where name='announcement')
begin
	CREATE TABLE dbo.announcement
		(
		id int NOT NULL IDENTITY (1, 1),
		title nvarchar(200) NULL,
		text nvarchar(MAX) NULL,
		announceDate datetime NULL,
		expireDate datetime NULL,
		onePerUser bit NULL,
		applyToAllCustomers bit NULL
		)  ON [PRIMARY]
		 TEXTIMAGE_ON [PRIMARY]

	ALTER TABLE dbo.announcement ADD CONSTRAINT PK_announcement PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

	CREATE TABLE dbo.announcementCustomer
		(
		announceID int NOT NULL,
		customerID int NOT NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.announcementCustomer ADD CONSTRAINT PK_announcementCustomer PRIMARY KEY CLUSTERED (announceID,customerID) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.announcementCustomer ADD CONSTRAINT FK_announcementCustomer_customer FOREIGN KEY (customerID) REFERENCES dbo.customer (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.announcementCustomer ADD CONSTRAINT FK_announcementCustomer_announcement FOREIGN KEY (announceID) REFERENCES dbo.announcement (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 

	CREATE TABLE dbo.announcementUser
		(
		userID int NOT NULL,
		announceID int NOT NULL,
		customerID int NOT NULL,
		viewDate datetime NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT PK_announcementUser PRIMARY KEY CLUSTERED (userID,announceID,customerID) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT FK_announcementUser_announcement FOREIGN KEY (announceID) REFERENCES dbo.announcement (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT FK_announcementUser_users FOREIGN KEY (userID) REFERENCES dbo.users (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT FK_announcementUser_customer FOREIGN KEY (customerID) REFERENCES dbo.customer (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end

if not exists(select top 1 1 from sys.columns where name = 'type' AND object_id = object_id ('announcement'))
	alter table announcement add type int null
GO

create or alter proc spSaveAnnouncement
	@id int = null,
	@ids nvarchar(max) = null,
	@type int = null,
	@title nvarchar(200) = NULL,
	@text nvarchar(MAX) = NULL,
	@announceDate datetime = NULL,
	@expireDate datetime = NULL,
	@onePerUser bit = NULL,
	@applyToAllCustomers bit = NULL,
	@customerIDs nvarchar(max) = null,
	@viewUserID int = null,
	@viewCustomerID int = null
as

if @viewUserID > 0
begin
	if exists(select 1 from announcement where id = @id and applyToAllCustomers = 1)
		select @viewCustomerID = null

	if not exists(select 1 from announcementUser where announceID = @id and userID = @viewUserID and isnull(customerID,0) = isnull(@viewCustomerID,0))
		if @id is not null
			insert into announcementUser (announceID,userID,customerID,viewDate)
			select @id,@viewUserID,@viewCustomerID,getdate()
		else
			insert into announcementUser (announceID,userID,customerID,viewDate)
			select value,@viewUserID,@viewCustomerID,getdate()
			from string_split(@ids,',')

end		
else if @id<=0
begin
	if isnull(@applyToAllCustomers,0) = 0 and isnull(@customerIDs,'') = ''
		throw 50000, 'UVE:Customer list not defined',1
	if isnull(@type,0) = 0
		throw 50000, 'UVE:Announcement Type is required',1

	if @onePerUser is null
		set @onePerUser = 0
	if @applyToAllCustomers is null
		set @applyToAllCustomers = 0

	insert into announcement (type,title,text,announceDate,expireDate,onePerUser,applyToAllCustomers)
	select @type,@title,@text,isnull(@announceDate,getdate()),@expireDate,@onePerUser,@applyToAllCustomers 

	select @id = SCOPE_IDENTITY()

	if @customerIDs is not null
		insert into announcementCustomer (announceID,customerID)
		select @id,value
		from string_split(@customerIDs,',')
end
else
	update announcement set
		text = isnull(@text,text),
		expireDate = isnull(@expireDate,expireDate)
	where id = @id


select 'id' = @id
GO

create or alter proc spGetAnnouncement
	@userID int,
	@customerID int,
	@includeViewed bit = null
as

if @includeViewed is null 
	set @includeViewed = 0

select a.id,a.type,a.title,a.text,a.announceDate,
	'lastView' = max(isnull(auc.viewDate,au.viewDate))
from announcement a 
	left join announcementCustomer ac on a.id = ac.announceID and ac.customerID = @customerID  
	left join announcementUser au on a.id = au.announceID and au.userID = @userID 
	left join announcementUser auc on a.id = au.announceID and au.userID = @userID and au.customerID = @customerID 
where (a.applyToAllCustomers = 1 or ac.customerID is not null)
	and (@includeViewed = 1 or (@includeViewed != 1 and a.onePerUser = 1 and au.userID is null) or (@includeViewed != 1 and a.onePerUser != 1 and auc.userID is null))
	and (@includeViewed = 1 or a.announceDate <= getdate())
	and isnull(a.expireDate,getdate()) >= getdate()
group by a.id,a.type,a.title,a.text,a.announceDate
GO
