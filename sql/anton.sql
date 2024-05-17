ALTER   proc [dbo].[spGetSpreadBook]
AS
BEGIN
	--new income
	select b.coinCode,b.exchangeAccountID,'themeID' = min(b.themeID), 'coinAmount' = sum(b.coinAmount), reserveID
	from spreadBook b inner join etherToken t on 'bb' + b.coinCode = t.coinCode  
	where b.entryType >0
	group by b.coinCode, b.exchangeAccountID, reserveID

	--in progress
	select s.*, b.taskID AS mintTaskId
	from spreadBook s 
	LEFT JOIN dbo.bbCoinBook b ON b.id = s.bbBookId
	where s.entryType = 2 and s.currentStatus not in (2,3)

	--pending spread that is not taken yet and only needed for reserve handler
	select b.coinCode,b.exchangeAccountID,'themeID' = min(b.themeID), 'coinAmount' = sum(b.coinAmount), reserveID
	from spreadBook b inner join etherToken t on 'bb' + b.coinCode = t.coinCode  
	INNER JOIN dbo.transactions tr ON tr.id = b.transactionID
	where b.entryType = 0 AND tr.confirmStatus <> 3
	group by b.coinCode, b.exchangeAccountID, reserveID
END
GO
