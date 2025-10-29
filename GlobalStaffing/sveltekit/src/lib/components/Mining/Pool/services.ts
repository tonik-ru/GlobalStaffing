import { storeUpdate } from '$services/utilities/stores';
import { writable } from 'svelte/store';
import { AssetsManagement, AssetsManagementInterface, AssetsManagementInterfaceSearch, AssetDetails } from '../Assets/services';

export class PoolService {
	ASSETS_MANAGEMENT: AssetsManagement = new AssetsManagement();
	ASSET_DETAILS: AssetDetails = new AssetDetails();
	init = async () => {
		const assetsManagement = new AssetsManagement();
		const search: Partial<AssetsManagementInterfaceSearch> = { mode: 1, apiParameters: { itemPerPage: 100000 } };
		const assets = await assetsManagement.loadAssets({ search: search });

		await storeUpdate(PoolStore, { assets: assets }, { replace: true });

		return assets;
	};

	openAssetDetails = async (assetID: number) => {
		this.ASSET_DETAILS.openDetails(assetID);
	};
}

export class PoolState {
	assets: iGetNFTAssetResult = {} as iGetNFTAssetResult;
}
export const PoolStore = writable<PoolState>(new PoolState());

export class PoolUIData {
	earningsQuickViewTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Coin', id: 'coin' },
		{ text: 'Balance', id: 'balance', dataType: 'currency', align: 'end' },
		{ text: '1D Earnings', id: '1D', dataType: 'currency', align: 'end' }
	];

	workersTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Worker', id: 'name', sortable: true },
		{ text: 'ID', id: 'serialNumber', sortable: true },
		{ text: '1H Hashrate', id: '1h', align: 'end' },
		{ text: '1D Hashrate', id: '1d', align: 'end' },
		{ text: 'Rejection Rate', id: 'rejection', dataType: 'percentage', align: 'end' },
		{ text: 'Last Share Time', id: 'sharetime', dataType: 'datetime', align: 'end' },
		{ text: 'Connections/24H', id: 'connections', dataType: 'number', align: 'end' }
	];
}
