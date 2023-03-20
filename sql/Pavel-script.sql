insert ethertoken(coinCode,network,contractAddress,decimals,bbContractAddress,bbCoinCode)
select 'WBTC','ETH','0x2260FAC5E5542a773Aa44fBCfeDf7C193bc2C599',8,'0x9cc52d4D3BEb154d6B012F2a7f0561346FF91a58','BBWBTC';
insert ethertoken(coinCode,network,contractAddress,decimals)
select 'BBWBTC','BB','0x9cc52d4D3BEb154d6B012F2a7f0561346FF91a58',8;

insert customerCoinCode (customerID,coinCode,coinName,network)
select c.id,'WBTC','Wrapped Bitcoin','ETH' from customer c left join customerCoinCode cc on c.id=cc.customerID and cc.coinCode = 'WBTC' where cc.id is null;

insert customerCoinCode (customerID,coinCode,coinName,network)
select c.id,'BBWBTC','BB Wrapped Bitcoin','BB' from customer c left join customerCoinCode cc on c.id=cc.customerID and cc.coinCode = 'BBWBTC' where cc.id is null


