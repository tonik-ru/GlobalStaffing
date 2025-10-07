export class PoolUIData {
	earningsQuickViewTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Coin', id: 'coin' },
		{ text: 'Balance', id: 'balance', dataType: 'currency', align: 'end' },
		{ text: '1D Earnings', id: '1D', dataType: 'currency', align: 'end' }
	];

	workersTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Worker', id: 'worker' },
		{ text: '10-Min Hashrate', id: '10m', align: 'end' },
		{ text: '1H Hashrate', id: '1h', align: 'end' },
		{ text: '1D Hashrate', id: '1d', align: 'end' },
		{ text: 'Rejection Rate', id: 'rejection', dataType: 'percentage', align: 'end' },
		{ text: 'Last Share Time', id: 'sharetime', dataType: 'datetime', align: 'end' },
		{ text: 'Connections/24H', id: 'connections', dataType: 'number', align: 'end' }
	];
}
