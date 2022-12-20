create or alter proc spGetLastAppID
as
	select max(id) maxID from customerApp
go
