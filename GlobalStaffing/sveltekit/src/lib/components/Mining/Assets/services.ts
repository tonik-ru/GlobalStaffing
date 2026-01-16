import { eNFTHarvestDataType, eViewType, eAssetsSearchType, eDetailType, eSort } from '$lib/services/misc/types';
import { writable, get } from 'svelte/store';
import fetch, { cancelFetch, purgeCacheByEndpoint } from '$lib/services/utilities/fetch';
import Storage from '$lib/services/utilities/storage';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore, accountInformation, allTokens, accounts, storeUpdate } from '$lib/services/utilities/stores';
import { removeItemFromArray, generatePDFfromBlob, generateCSVFile, generateExcelFile, isProduction, sleep } from '$lib/services/utilities/general';
import { URLParams, getAllParams, getEntries } from '$lib/services/utilities/urls';
import Papa from 'papaparse';

import { ModalCreate } from '$lib/components/modals/modalHandler';
import { RecurringModals } from '$lib/components/modals/recurringModals';

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();
const modal = new ModalCreate();
const recurringModals = new RecurringModals();
const storage = new Storage();

// export const AssetsData = writable({});
// export const Assets: Writable<iAccountNFTAsset[]> = writable([] as iAccountNFTAsset[]);
// export const NFTs: Writable<iAccountNFT[]> = writable([]);

export const exportAssetsModal = writable(false);

const CreditsMethods: iCreditsMethods = {
	ui: {
		issueNewCredit: false,
		listOfCustomers: [],
		listOfCoins: [],
		openAuth: false,
		transactionGrid: []
	},
	credit: {
		authentication: {},
		coinCode: '',
		coinCodeDisplay: '',
		amountMasked: 0,
		amount: 0,
		reason: '',
		toCustomerID: 0
	},
	transactions: {
		accountID: 0,
		fromDate: undefined,
		toDate: undefined,
		qboSyncStatus: -1
	}
};

export const CreditsInterface = writable(clone(CreditsMethods));

export class Credits {
	loadCredits = async () => {
		const _CreditsInterface = get(CreditsInterface);
		const _accountsIncludingSub: iAccountView3[] = get(accounts);
		const creditCoins = _accountsIncludingSub.filter((i: iAccountView3) => i.isCreditAccount);
		// let accountID = creditCoins.length ? creditCoins[0].id : 0;
		if (creditCoins.length) {
			const response = await fetch.POSTJSONSILENT('GetTransactions', { ..._CreditsInterface.transactions, credits: true });
			if (response.ok) {
				const res: iTransactionViewCredit[] = await response.json();
				updateStore.store = CreditsInterface;
				updateStore.object = 'ui.transactionGrid';
				updateStore.value = res;
				updateStore.update();
			}
		}
	};

	issueNewCredit = async () => {
		const _CreditsInterface = get(CreditsInterface);
		const _allTokens = get(allTokens);
		const creditCoin = _allTokens?.filter((i: iCryptoCoinView1) => i.isCredit);
		if (creditCoin?.length) creditCoin.map((i: iCryptoCoinView1) => i.coinCode);
		const customers = await this.getCustomers();

		_CreditsInterface.ui.listOfCoins = creditCoin;
		_CreditsInterface.ui.listOfCustomers = customers;
		_CreditsInterface.ui.issueNewCredit = true;
		multiUpdateStore.store = CreditsInterface;
		multiUpdateStore.set = [{ object: 'ui', value: _CreditsInterface.ui }];
		await multiUpdateStore.update();
	};

	createCredit = async (authed: boolean) => {
		const _CreditsInterface: iCreditsMethods = get(CreditsInterface);
		if (!authed) {
			_CreditsInterface.credit.authentication = {};
		}
		const response = await fetch.POSTJSON('createCredit', _CreditsInterface.credit);
		if (response.ok) {
			const res: iCreateCreditResult = await response.json();
			let success = false;

			if (res && res.authentication && res.authentication.success) {
				success = true;
			} else {
				success = false;
			}

			if (authed && success) {
				let customerName = '';

				if (_CreditsInterface.ui.listOfCustomers) {
					const customer: iAccountNFTAssetTag[] = _CreditsInterface.ui.listOfCustomers.filter((i: iAccountNFTAssetTag) => i.id == _CreditsInterface.credit.toCustomerID.toString());
					customerName = customer.length ? customer[0].tag : `ID: ${_CreditsInterface.credit.toCustomerID}`;
				}

				modal.modalKind = 'success';
				modal.modalOpen = true;
				modal.modalTitle = 'Credit Issued';
				modal.modalHTML = `Credit of <b>${_CreditsInterface.credit.amount} ${_CreditsInterface.credit.coinCodeDisplay}</b> was issued to <b>${customerName}</b>.`;
				modal.modalOnClose = () => {
					multiUpdateStore.store = CreditsInterface;
					multiUpdateStore.set = [{ object: 'ui.issueNewCredit', value: false }];
					multiUpdateStore.update();
				};
				modal.create();
				await this.loadCredits();
			} else if (!success) {
				multiUpdateStore.store = CreditsInterface;
				multiUpdateStore.set = [
					{ object: 'credit.authentication', value: res.authentication },
					{ object: 'ui.openAuth', value: true }
				];
				await multiUpdateStore.update();
			}
		}
	};

	getCustomers = async () => {
		const response = await fetch.POSTJSONSILENT('getCustomersForCredit', {});
		if (response.ok) {
			const res: iAccountNFTAssetTag[] = await response.json();
			return res;
		}
	};
}

const DashboardMethods: iDashboardMethods = {
	ui: {
		somehting: false
	},
	getNFTLocations: {
		payLoad: {
			powerType: undefined,
			State: undefined,
			Country: undefined
		},
		response: undefined,
		selectedLocation: undefined
	},
	getNFTLocationHeatmap: {
		payLoad: {
			locationID: undefined,
			fromDt: undefined,
			toDt: undefined,
			reportID: 1 // 1-hashrate / 2-uptime / 3-interruptions / 4-tickets
		},
		response: undefined
	}
};

const obj = {
	0: 'None',
	1: 'Grid',
	2: 'Coal',
	3: 'Gas',
	4: 'Hydro',
	5: 'Solar'
};

export const powerType = (type: keyof typeof obj) => {
	return obj[type];
};
/*
	Public Enum ePowerType
		None = 0
		Grid = 1
		Coal = 2
		Gas = 3
		Hydro = 4
		Solar = 5
	End Enum
*/

export const DashboardInterface: Writable<iDashboardMethods> = writable(clone(DashboardMethods));

export class Dashboard {
	getStats = async () => {
		await this.getNFTLocations();
		await this.getNFTLocationHeatmap();
	};

	getNFTLocations = async () => {
		const _DashboardInterface: iDashboardMethods = get(DashboardInterface);
		const response = await fetch.POSTJSONSILENT('getNFTLocations', {});
		let res: iAccountNFTLocation[] = [];
		if (response.ok) {
			res = await response.json();
			if (res && res.length) {
				if (_DashboardInterface.getNFTLocationHeatmap.payLoad.locationID) {
					_DashboardInterface.getNFTLocations.selectedLocation = res.filter((i: iAccountNFTLocation) => i.id === _DashboardInterface.getNFTLocationHeatmap.payLoad.locationID);
					if (_DashboardInterface.getNFTLocations.selectedLocation.length) {
						_DashboardInterface.getNFTLocations.selectedLocation = _DashboardInterface.getNFTLocations.selectedLocation[0];
					}
				} else {
					_DashboardInterface.getNFTLocations.selectedLocation = res[0];
				}
			}
			multiUpdateStore.store = DashboardInterface;
			multiUpdateStore.set = [
				{ object: 'getNFTLocations.response', value: res },
				{ object: 'getNFTLocationHeatmap.response', value: undefined },
				{ object: 'getNFTLocations.selectedLocation', value: _DashboardInterface.getNFTLocations.selectedLocation }
			];
			await multiUpdateStore.update();
		}
		return res;
	};

	getNFTLocationHeatmap = async () => {
		const _DashboardInterface: iDashboardMethods = get(DashboardInterface);
		const response = await fetch.POSTJSONSILENT('getNFTLocationHeatmap', _DashboardInterface.getNFTLocationHeatmap.payLoad);
		_DashboardInterface.getNFTLocationHeatmap.response = undefined;

		const resParsed: iHeatmapPod[] = [];
		if (response.ok) {
			let res: iHeatmapPod[] = await response.json();

			for (const pod of res) {
				for (const isle of pod.data) {
					const shelfDict: Record<string, Record<string, iHeatmapBin>> = {};
					const allBinNames: number[] = [];
					const allShelfNames: number[] = [];
					for (const shelf of isle.data as iHeatmapShelf[]) {
						const binDict: Record<string, iHeatmapBin> = {};
						for (const bin of shelf.data as iHeatmapBin[]) {
							binDict[bin.name] = bin;
							const nB = Number(bin.name);
							if (!allBinNames.includes(nB)) allBinNames.push(nB);
						}
						shelf['data'] = binDict;
						const nS = Number(shelf.name);
						if (!allShelfNames.includes(nS)) {
							allShelfNames.push(nS);
						}
						// shelf["allBinNames"] = allBinNames
						shelfDict[shelf.name] = shelf['data'];
					}
					isle['data'] = shelfDict;
					isle['allBinNames'] = allBinNames;
					isle['allShelfNames'] = allShelfNames;
				}
				resParsed.push(pod);
			}
			res = resParsed;
			// console.log(res);
			updateStore.store = DashboardInterface;
			updateStore.object = 'getNFTLocationHeatmap.response';
			updateStore.value = res;
			updateStore.update();
		}
	};
}

export class AssetManagementLoadingMethods {
	loadingAssets: boolean = false;
}

export const AssetManagementLoading: Writable<AssetManagementLoadingMethods> = writable(new AssetManagementLoadingMethods());
export class AssetsManagementInterfaceApiParameters {
	searchID?: string = '';
	searchType?: number = 0;
	searchPhrase?: string = '';
	tagIDs?: number[] = [];
	logicalOperator?: number = 2; // [And] = 1 [Or] = 2 [Not] = 3
	locations?: number[] = [];
	nftId?: number = 0;
	brands?: string[] = [];
	models?: string[] = [];
	clients?: string[] = [];
	activeStatus?: number[] = [];
	taskState?: number = 0;
	sortColumn?: number = 0;
	sortDecending?: boolean = true;
	itemPerPage: number = 1000;
	pageNumber?: number | undefined = undefined;
	lockState?: number[] = []; // NotLocked = 1  LockedByMe = 2  LockedByAny = 3  LockedByNotMe = 4,
	workerStats?: boolean = false;
}
export class AssetsManagementInterfaceSearch {
	userTags: [] = [];
	tags: [] = [];
	categories = [
		{ text: 'Name', value: eAssetsSearchType.Name },
		{ text: 'Output', value: eAssetsSearchType.OutputTH },
		{ text: 'Address', value: eAssetsSearchType.Address },
		{ text: 'IP', value: eAssetsSearchType.IP },
		{ text: 'Internal Name', value: eAssetsSearchType.InternalName },
		{ text: 'Serial Number', value: eAssetsSearchType.Serial },
		{ text: 'Current TH', value: eAssetsSearchType.CurrentTH },
		{ text: 'Daily TH', value: eAssetsSearchType.DailyTH },
		{ text: 'Uptime', value: eAssetsSearchType.Uptime },
		{ text: 'PO', value: eAssetsSearchType.PO },
		{ text: 'SO', value: eAssetsSearchType.SO }
	];
	apiParameters = new AssetsManagementInterfaceApiParameters();
	mode: 0 | 1 = 0;
	activeFilters: boolean = false;
	apiResponse: undefined = undefined;
	watcherInfo: watcherInfo | undefined = undefined;
}

export class AssetsManagementInterfaceMethods {
	assets: iAccountNFTAsset[] = [];
	nfts: iAccountNFT[] = [];
	headerItems: Workers.GetTableColumnsWorkers[] = [];
	headerAllItems: Workers.GetTableColumnsWorkers[] = [];
	checkedRows: iAccountNFTAsset[] = [];

	ui = {
		activeRows: [] as number[],
		csvImportReport: {
			open: false,
			response: undefined as iSaveNFTAssetBulkResult | undefined
		}
	};

	search = new AssetsManagementInterfaceSearch();

	csv = {
		files: undefined as FileList | undefined,
		uploadID: -1
	};

	tags = {
		edit: false,
		assets: [] as iAccountNFTAsset[],
		bulkTags: [] as iAccountNFTAssetTag[],
		bulkAssignTagTab: eBulkModes.AssignTags,
		bulkSelectedTags: [] as iAccountNFTAssetTag[],
		bulkUnassignTags: [] as iAccountNFTAssetTag[]
	};

	owner = {
		edit: false,
		assets: [] as iAccountNFTAsset[],
		customerID: 0,
		nftID: 0
	};

	customViews: CustomView[] = [];
	activeCustomView = {
		id: -1,
		name: 'Default',
		editNameID: undefined as number | undefined
	};

	asana = {
		open: false,
		data: [] as any[],
		projects: [],
		projectUsers: [],
		apiParameters: {
			assetIDs: [] as number[],
			departmentID: undefined,
			projectID: undefined,
			userID: undefined,
			dueDate: undefined,
			title: '',
			description: ''
		},
		fields: [] as Workers.AsanaField[],
		departmentUsers: [],
		dataReady: false
	};
}

export const AssetsManagementInterface: Writable<AssetsManagementInterfaceMethods> = writable(new AssetsManagementInterfaceMethods());
export class AssetsManagement {
	WORKERS_TABLE_COLUMNS: Workers.GetTableColumnsWorkers[] = [];
	CUSTOMVIEWS: CustomView[] = [];
	LOCALSTORAGE_ASSETS_MANAGEMENT_INTERFACE: string = 'astmng_config';

	accountInformation: Partial<Session.sessionSettingsResult> = get(accountInformation);

	availableNftView = async () => {
		const response = await fetch.POSTJSONSILENT('availableNftView', { customerID: this.accountInformation.cid }, { cache: true, cacheMaxAgeSeconds: 1 });
		if (response.ok) {
			const res = await response.json();
			return res;
		}
	};

	initialize = async (loadAssets: boolean = true) => {
		if (loadAssets) {
			await this.loadUserTags();
		}
		this.WORKERS_TABLE_COLUMNS = await this.getTableColumns();
		this.CUSTOMVIEWS = await this.getCustomViews();
		const nftAssetsResult = await this.customViewSelect();
		const headerAllItems = structuredClone(this.WORKERS_TABLE_COLUMNS);
		let init: iGetNFTAssetResult = {} as iGetNFTAssetResult;
		if (nftAssetsResult === undefined) {
			await this.getURL();
			if (loadAssets) {
				init = await this.initialLoadAssets(nftAssetsResult);
				let assets = init.assets ?? [];
				assets = (await this.toggleSort(undefined, undefined, assets, false))?.assets ?? assets;
				const nfts = init.nfts ?? [];
				await storeUpdate(AssetsManagementInterface, { assets, nfts, headerAllItems, customViews: this.CUSTOMVIEWS }, { replace: false });
			} else {
				await storeUpdate(AssetsManagementInterface, { headerAllItems, customViews: this.CUSTOMVIEWS }, { replace: false });
			}
		} else {
			await storeUpdate(AssetsManagementInterface, { headerAllItems, customViews: this.CUSTOMVIEWS }, { replace: false });
		}

		return init;
	};

	initialLoadAssets = async (nftAssetaResult?: iGetNFTAssetResult) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		await storeUpdate(AssetManagementLoading, { loadingAssets: true } as AssetManagementLoadingMethods, { replace: true });
		const response = await fetch.POSTJSONSILENT('getNFTAsset', {
			..._AssetsManagementInterface.search.apiParameters,
			watcherInfo: _AssetsManagementInterface.search.watcherInfo ?? undefined,
			itemPerPage: 1000,
			mode: _AssetsManagementInterface.search.mode
		});
		let data: iGetNFTAssetResult = {} as iGetNFTAssetResult;
		if (response.ok) {
			let res: iGetNFTAssetResult = await response.json();
			// create array based on length of res.totalItems and spread res.assets into it, NOT JUST res.assets?.[0]
			let assetsArray = Array.from({ length: res.totalItems }, (_, index) => res.assets?.[index] ?? ({ name: 'Loading...' } as iAccountNFTAsset));
			data = await this.spreadAPIData({ ...res, assets: assetsArray });
			console.log('%csrc\lib\components\Backoffice\NFT\MinersDashboard\services.ts:1413 res', 'color: #007acc;', res);
			// if (data?.assets?.length) {
			// 	data.assets[0].activeStatus = 1;
			// 	data.assets[1].activeStatus = 2;
			// 	data.assets[2].activeStatus = 3;
			// 	data.assets[3].activeStatus = 4;
			// }
			await this.getFiltersState();
		}
		await storeUpdate(AssetManagementLoading, { loadingAssets: false } as AssetManagementLoadingMethods, { replace: true });
		await this.resolveAssetDetails();
		return data;
	};

	lazyLoadAdditionalAssets = async () => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const response = await fetch.POSTJSONSILENT('getNFTAsset', {
			..._AssetsManagementInterface.search.apiParameters,
			mode: _AssetsManagementInterface.search.mode,
			watcherInfo: _AssetsManagementInterface.search.watcherInfo ?? undefined,
			itemPerPage: 100000,
			refresh: true
		});
		let data: iGetNFTAssetResult = {} as iGetNFTAssetResult;
		if (response.ok) {
			const res: iGetNFTAssetResult = await response.json();
			data = await this.spreadAPIData(res);
			await storeUpdate(AssetsManagementInterface, { assets: data.assets } as AssetsManagementInterfaceMethods, { replace: false });
			await this.getFiltersState();
		}
		// await storeUpdate(AssetManagementLoading, { loadingAssets: false } as AssetManagementLoadingMethods, { replace: true });
		return data;
	};

	loadAssetTimeout: NodeJS.Timeout | undefined;
	loadAssets = async (config: { refresh?: boolean; timeout?: number; search?: Partial<AssetsManagementInterfaceSearch> } = {}) => {
		config = { refresh: false, timeout: 10, ...config };
		if (this.loadAssetTimeout) clearTimeout(this.loadAssetTimeout);
		await storeUpdate(AssetManagementLoading, { loadingAssets: true } as AssetManagementLoadingMethods, { replace: true });
		return new Promise((resolve: (value: iGetNFTAssetResult) => void) => {
			this.loadAssetTimeout = setTimeout(async () => {
				const isWatcher = config.search?.watcherInfo && config.search?.watcherInfo?.viewKey !== undefined;
				const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
				const search = { ..._AssetsManagementInterface.search, ...(config.search ?? {}) };
				const response = await fetch.POSTJSONSILENT(
					'getNFTAsset',
					{ ...search.apiParameters, mode: search.mode, watcherInfo: search.watcherInfo ?? undefined, refresh: config.refresh },
					{ singleInstance: true, cache: true, cacheMaxAgeSeconds: 60, forceNewCache: config.refresh }
				);
				let data: iGetNFTAssetResult = {} as iGetNFTAssetResult;

				if (response.ok) {
					const res: iGetNFTAssetResult = await response.json();
					let assetsArray = Array.from({ length: res.totalItems }, (_, index) => res.assets?.[index] ?? ({ name: 'Loading...' } as iAccountNFTAsset));
					data = await this.spreadAPIData({ ...res, assets: assetsArray });
					if (!isWatcher) {
						await this.loadUserTags();
					}
					data.assets = (await this.toggleSort(undefined, undefined, data.assets, false))?.assets ?? data.assets;
					await storeUpdate(AssetsManagementInterface, { assets: data.assets } as AssetsManagementInterfaceMethods, { replace: false });
					await storeUpdate(AssetManagementLoading, { loadingAssets: false } as AssetManagementLoadingMethods, { replace: true });
					resolve(data);
					await this.setURL();
					await this.getFiltersState();

					await this.resolveAssetDetails();

					if (data.totalPages > 1) {
						await this.lazyLoadAdditionalAssets();
					}
				}
			}, config.timeout);
		});
	};

	resolveAssetDetails = async () => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const _assetDetailInterface = get(AssetDetailInterface) as AssetDetails;
		if (_assetDetailInterface.open && _assetDetailInterface.id) {
			if (_AssetsManagementInterface.assets.findIndex((i: iAccountNFTAsset) => i.id === _assetDetailInterface.id) === -1) {
				const newAssetDetailInterface = new AssetDetails();
				await storeUpdate(AssetDetailInterface, newAssetDetailInterface, { replace: true });
			} else {
				await _assetDetailInterface.openDetails(_assetDetailInterface.id);
			}
		}
	};

	handleAPIResponse = async (detail: CustomEvent<iGetNFTAssetResult>) => {
		// this.setURL();
		const data = await this.spreadAPIData(detail.detail);
		await storeUpdate(AssetsManagementInterface, { assets: data.assets } as AssetsManagementInterfaceMethods, { replace: false });
		await storeUpdate(AssetManagementLoading, { loadingAssets: false } as AssetManagementLoadingMethods, { replace: true });
		await this.resolveAssetDetails();
	};

	spreadAPIData = async (response: iGetNFTAssetResult) => {
		if (!response) return {} as iGetNFTAssetResult;
		if (response.assets && response.assets.length && response.nfts) {
			const nftsByID = Object.assign({}, ...response.nfts.map((x: iAccountNFT) => ({ [x.id]: x }))) as Record<number, iAccountNFT>;
			let i = 0;
			for (const asset of response.assets) {
				asset._index = i;
				const nft = nftsByID[asset.nftID];
				if (nft) {
					asset['_location'] = nft.location;
					asset['_owners'] = nft.owners;
					asset['_HashrateDividePower'] = nft.HashrateDividePower;
					asset['_HashratePresentation'] = nft.HashratePresentation;
				}
				i++;
			}
		}
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		_AssetsManagementInterface.search.apiParameters.searchID = response.searchID;
		const activeIDs: Array<number> = _AssetsManagementInterface.checkedRows.map((i: iAccountNFTAsset) => i.id);
		if (activeIDs.length) {
			for (const id of activeIDs) {
				const assetIndex = response.assets?.findIndex((item: iAccountNFTAsset) => item.id == id);
				if (assetIndex) {
					if (assetIndex < 0) continue;
					if (response.assets) {
						response.assets[assetIndex].checked = true;
					}
				}
			}
		}
		multiUpdateStore.store = AssetsManagementInterface;
		multiUpdateStore.set = [
			{ object: 'search.tags', value: response.searchTags },
			{ object: 'search.apiParameters', value: _AssetsManagementInterface.search.apiParameters },
			{ object: 'nfts', value: response.nfts }
		];
		await multiUpdateStore.update();
		return response;
	};

	getFiltersState = async () => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const newAssetsManagementInterface = new AssetsManagementInterfaceMethods();
		const apiParameters = _AssetsManagementInterface.search.apiParameters;
		const original_apiParameters = newAssetsManagementInterface.search.apiParameters;
		const filtersArrays = Object.keys(apiParameters)
			.filter((key) => apiParameters[key] instanceof Array)
			.map((key) => apiParameters[key]);
		const original_filtersArrays = Object.keys(original_apiParameters)
			.filter((key) => original_apiParameters[key] instanceof Array)
			.map((key) => original_apiParameters[key]);
		const filtersArraysString = filtersArrays.join(',');
		const original_filtersArraysString = original_filtersArrays.join(',');

		// non array filters - custom picked filters
		const active_packages_filter = apiParameters.nftId !== original_apiParameters.nftId;
		const active_tasks_filter = apiParameters.taskState !== original_apiParameters.taskState;

		if (filtersArraysString !== original_filtersArraysString || active_packages_filter || active_tasks_filter) {
			_AssetsManagementInterface.search.activeFilters = true;
		} else {
			_AssetsManagementInterface.search.activeFilters = false;
		}

		await storeUpdate(AssetsManagementInterface, { search: _AssetsManagementInterface.search } as AssetsManagementInterfaceMethods, { replace: false });
	};

	// reinitCheckedRows = async () => {
	// 	const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
	// 	const _Assets: iAccountNFTAsset[] = get(Assets);
	// 	const checkedRows = _AssetsManagementInterface.ui.activeRows.filter((i: iAccountNFTAsset) => i.checked);
	// 	const checkedRowsIDs = Array.from(checkedRows, (i: iAccountNFTAsset) => i.id);
	// 	_AssetsManagementInterface.ui.activeRows = _Assets.map((item) => Object.assign({ id: item['id'], checked: checkedRowsIDs.includes(item['id']) ? true : false, lock: item['lock'], nftID: item['nftID'] })); // necessary for svelte value bind to work!

	// 	multiUpdateStore.store = AssetsManagementInterface;
	// 	multiUpdateStore.set = [{ object: 'ui.activeRows', value: _AssetsManagementInterface.ui.activeRows }];
	// 	await multiUpdateStore.update();

	// 	return _AssetsManagementInterface.ui.activeRows;
	// };

	clearFilters = async () => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const assetsManangementMethods = new AssetsManagementInterfaceMethods();
		assetsManangementMethods.search.apiParameters.searchID = _AssetsManagementInterface.search.apiParameters.searchID;
		assetsManangementMethods.search.mode = _AssetsManagementInterface.search.mode;
		_AssetsManagementInterface.search = assetsManangementMethods.search;

		await storeUpdate(AssetsManagementInterface, _AssetsManagementInterface, { replace: true });
		await this.loadAssets();
	};

	saveMiner = async (asset: iAccountNFTAsset) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		if (asset.lock?.LockBy) {
			const currentVersionStamp = asset.lock.VersionStamp ?? 0;
			asset.lock.LockBy = null;
			asset.lock['status'] = 4;
			asset.lock['systemLock'] = undefined;
			asset.lock['VersionStamp'] = currentVersionStamp;
		}
		const response = await fetch.POSTJSON('saveNFTAsset', { assets: [{ ...asset, status: 3 }], mode: _AssetsManagementInterface.search.mode });
		let res: iSaveNFTAssetResult | undefined = undefined;
		if (response?.ok) {
			res = await response.json();
			if (res && Array.isArray(res.assets)) {
				const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
				for (const asset of res.assets) {
					let i: number = _AssetsManagementInterface.assets.findIndex((i: iAccountNFTAsset) => i.id == asset.id);
					if (i > -1) {
						_AssetsManagementInterface.assets[i] = asset;
					}
				}
				await storeUpdate(AssetsManagementInterface, { assets: _AssetsManagementInterface.assets } as AssetsManagementInterfaceMethods, { replace: false });
			}
		}
		return res;
	};

	saveMiners = async (assets: iAccountNFTAsset[]) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		for (const asset of assets) {
			if (asset.lock?.LockBy) {
				const currentVersionStamp = asset.lock.VersionStamp ?? 0;
				asset.lock.LockBy = null;
				asset.lock['status'] = 4;
				asset.lock['systemLock'] = undefined;
				asset.lock['VersionStamp'] = currentVersionStamp;
			}
			asset.status = 3;
		}
		const response = await fetch.POSTJSON('saveNFTAsset', { assets: assets, mode: _AssetsManagementInterface.search.mode }, { errorHandler: { customErrorHandler: true } });
		let res: iSaveNFTAssetResult | undefined = undefined;
		try {
			res = await response.json();
			if (res && Array.isArray(res.assets)) {
				const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
				for (const asset of res.assets) {
					let i: number = _AssetsManagementInterface.assets.findIndex((i: iAccountNFTAsset) => i.id == asset.id);
					if (i > -1) {
						_AssetsManagementInterface.assets[i] = asset;
					}
				}
				await storeUpdate(AssetsManagementInterface, { assets: _AssetsManagementInterface.assets } as AssetsManagementInterfaceMethods, { replace: false });
			}
		} catch (error) {
			throw error;
		}
		// if (response?.ok) {
		// }
		return res;
	};

	lockAsset = async (ID: number[], systemLock: boolean = false, lock: boolean = true, customErrorHandler: boolean = false) => {
		const _accountInformation: Partial<Session.sessionSettingsResult> = get(accountInformation);
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		let assets = _AssetsManagementInterface.assets.filter((i: iAccountNFTAsset) => ID.includes(i.id));
		const getAllLocks = assets.filter((i: iAccountNFTAsset) => i.lock.LockBy);
		if (getAllLocks.length === assets.length && lock && getAllLocks.every((i: iAccountNFTAsset) => !i.lock.systemLock)) {
			let _assets = assets.filter((i: iAccountNFTAsset) => i.lock.LockBy?.ID === _accountInformation.uid?.toString());
			if (_assets.length === 0) {
				return;
			}
		}

		let r: iAccountNFTAsset[] | undefined = undefined;
		let res: iSaveNFTAssetResult | undefined = undefined;
		if (assets.length) {
			for (const asset of assets) {
				const currentVersionStamp = asset.lock.VersionStamp ?? 0;
				if (!lock) {
					asset.lock.LockBy = null;
					asset.lock['status'] = 4;
				} else {
					asset.lock = {} as iAccountNFTAssetLock;
					asset.lock.LockBy = {} as iLookupItem;
					asset.lock.LockBy.ID = _accountInformation.uid ? _accountInformation.uid.toString() : '';
					asset.lock['status'] = 3;
				}
				if (systemLock) {
					asset.lock['systemLock'] = true;
				} else {
					if (asset.lock['systemLock'] !== undefined) {
						delete asset.lock['systemLock'];
					} else {
						asset.lock['systemLock'] = undefined;
					}
				}
				asset.lock['VersionStamp'] = currentVersionStamp;
			}

			const response = await fetch.POSTJSONSILENT('saveNFTAsset', { assets: assets, mode: _AssetsManagementInterface.search.mode }, { errorHandler: { customErrorHandler } });

			try {
				res = (await response.json()) as iSaveNFTAssetResult;
				if (res && res.assets) {
					// UPDATE VERSIONS ON EXISTING EDITING ASSETS
					const updateData: { lock: iAccountNFTAssetLock; id: number }[] = [];
					// const assetIDs: number[] = [];
					for (const updatedAsset of res.assets) {
						updateData.push({ lock: updatedAsset.lock, id: updatedAsset.id });
						// assetIDs.push(updatedAsset.id);
					}
					r = res.assets;

					if (updateData.length) {
						const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
						const _Assets: iAccountNFTAsset[] = _AssetsManagementInterface.assets;

						for (const newData of updateData) {
							const matchAsset: iAccountNFTAsset = _Assets[_Assets.findIndex((i: iAccountNFTAsset) => i.id == newData.id)];
							if (matchAsset) {
								matchAsset.lock = newData.lock;
							}
						}
						await storeUpdate(AssetsManagementInterface, { assets: _Assets } as AssetsManagementInterfaceMethods, { replace: false });
					}
					await this.resolveAssetDetails();
				}
			} catch (error) {
				throw error;
			}
		}
		return { assets: r, response: res };
	};

	ASSETDETAIL = new AssetDetails();

	revertHistory = async (item: iAccountNFTAssetHistory, value: string) => {
		const _assetDetailInterface = get(AssetDetailInterface) as AssetDetails;
		const asset = _assetDetailInterface.asset ?? undefined;
		const bindName = item.notes?.split('field: ')[1] ?? '';
		if (asset && bindName) {
			asset[bindName] = value;
			const newAssets = await this.lockAsset([asset.id], true, true);
			asset.lock = newAssets ? (newAssets[0].lock ?? asset.lock) : asset.lock;
			await _assetDetailInterface.saveAsset(asset);
			await this.lockAsset([asset.id], true, false);
		}
	};

	/////////////// TABLE ///////////////

	getTableColumns = async (): Promise<Workers.GetTableColumnsWorkers[]> => {
		const response = await fetch.POSTJSONSILENT('getTableColumns', { type: eViewType.MiningWorkers } as GetCustomViewsInput, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
		if (response.ok) {
			const res: Workers.GetTableColumnsWorkers[] = (await response.json()) as Workers.GetTableColumnsWorkers[];

			for (const column of res) {
				if (column.bindName === 'activeStatus') {
					column.width = 65;
					column.frozen = true;
				}
			}

			return res;
		}
		return [];
	};

	getCustomViews = async (selectID?: number) => {
		const _accountInformation = get(accountInformation);
		const response = await fetch.POSTJSONSILENT('getCustomViews', { type: eViewType.MiningWorkers } as GetCustomViewsInput, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
		let r;
		let cvID = -1;
		let cvName = 'Default';
		if (response.ok) {
			const res: { views: CustomView[] } = await response.json();
			const views = res.views ?? [];
			if (!res.views.length) {
				views.unshift({
					id: -1,
					name: 'Default',
					viewType: eViewType.MiningWorkers,
					data: [],
					createDate: new Date().toISOString(),
					customerID: _accountInformation.cid
				});
			} else {
				cvID = views[0].id;
				cvName = views[0].name;
			}

			if (!selectID) {
				const customViews = storage.get(this.LOCALSTORAGE_ASSETS_MANAGEMENT_INTERFACE) ?? '';
				const customViews_json = customViews ? JSON.parse(customViews) : {};
				cvID = customViews_json?.activeCustomView?.id ?? cvID;
				cvName = customViews_json?.activeCustomView?.name ?? cvName;
			} else {
				cvID = selectID;
				cvName = views.find((i: CustomView) => i.id === selectID)?.name ?? cvName;
			}
			await storeUpdate(AssetsManagementInterface, { customViews: views, activeCustomView: { id: cvID, name: cvName } } as AssetsManagementInterfaceMethods, { replace: false });
			r = views;
		}
		return r;
	};

	saveCustomView = async (view?: CustomView) => {
		const customView = view ?? ({} as CustomView);
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		console.log('%csrc\lib\components\Backoffice\NFT\MinersDashboard\services.ts:1761 _AssetsManagementInterface', 'color: #007acc;', _AssetsManagementInterface);
		const headerItems = _AssetsManagementInterface.headerItems;
		customView.data = Array.isArray(customView.data) ? customView.data : [];
		if (!view) {
			customView.id = _AssetsManagementInterface.activeCustomView.id;
			customView.name = _AssetsManagementInterface.activeCustomView.name;
			customView.viewType = eViewType.MiningWorkers;
			customView.data.push({ type: eDetailType.Column, target: '', value1: JSON.stringify(headerItems), value2: '', sort: 0, visible: true });
			customView.createDate = new Date().toISOString();
		}

		// save filters
		if (_AssetsManagementInterface.search.activeFilters) {
			const relevantFilters = _AssetsManagementInterface.search.apiParameters;
			customView.data.push({ type: eDetailType.Tag, target: '', value1: JSON.stringify(relevantFilters), value2: '', sort: 0, visible: true });
		}

		const response = await fetch.POSTJSONSILENT('saveCustomView', customView);
		if (response.ok) {
			await purgeCacheByEndpoint('getCustomViews');
			this.CUSTOMVIEWS = await this.getCustomViews(customView.id !== -1 ? customView.id : undefined);
			if (customView.id !== -1) {
				this.selectedCustomViewName = customView.name;
				this.selectedCustomViewID = customView.id;
				this.selectedCustomViewData = customView.data;
			}
			return true;
		} else {
			return false;
		}
	};

	newCustomView = async () => {
		let customView = {} as CustomView;
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const headerItems = _AssetsManagementInterface.headerItems;
		const headerAllItems = _AssetsManagementInterface.headerAllItems;
		if (_AssetsManagementInterface.customViews.length === 1 && _AssetsManagementInterface.customViews[0].id === -1) {
			customView = _AssetsManagementInterface.customViews[0];
			const response = await fetch.POSTJSONSILENT('saveCustomView', customView);
			if (response.ok) {
				await purgeCacheByEndpoint('getCustomViews');
				this.CUSTOMVIEWS = await this.getCustomViews();
				return this.newCustomView();
			}
		}
		customView.id = -1;
		customView.name = 'New View';
		customView.viewType = eViewType.MiningWorkers;
		customView.data = [{ type: eDetailType.Column, target: '', value1: JSON.stringify(headerAllItems), value2: '', sort: 0, visible: true }];
		customView.createDate = new Date().toISOString();
		const response = await fetch.POSTJSONSILENT('saveCustomView', customView);
		if (response.ok) {
			await purgeCacheByEndpoint('getCustomViews');
			this.CUSTOMVIEWS = await this.getCustomViews();
			const lastCustomView = this.CUSTOMVIEWS[this.CUSTOMVIEWS.length - 1];
			await this.customViewSelect(lastCustomView.id);
			return true;
		} else {
			return false;
		}
	};

	selectedCustomViewName = '';
	selectedCustomViewID = -1;
	selectedCustomViewData = [] as CustomViewDetail[];
	customViewSelect = async (id?: number) => {
		let nftAssetsResult;
		const new_selectedCustomViewData: CustomViewDetail[] = [];
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		if (id && id === _AssetsManagementInterface.activeCustomView.id) {
			_AssetsManagementInterface.activeCustomView.editNameID = id;
			await storeUpdate(AssetsManagementInterface, _AssetsManagementInterface, { replace: false });
			return;
		}

		let newID = id;
		_AssetsManagementInterface.activeCustomView.editNameID = undefined;
		if (id) {
			_AssetsManagementInterface.activeCustomView.id = id;
		} else {
			const storedCustomView = storage.get(this.LOCALSTORAGE_ASSETS_MANAGEMENT_INTERFACE) ?? '';
			const storedCustomView_json = storedCustomView ? JSON.parse(storedCustomView) : {};
			if (storedCustomView_json.activeCustomView?.id) {
				_AssetsManagementInterface.activeCustomView.id = storedCustomView_json.activeCustomView?.id;
				_AssetsManagementInterface.activeCustomView.name = storedCustomView_json.activeCustomView?.name;
			}
			newID = _AssetsManagementInterface.activeCustomView.id;
		}
		let headerItems = this.WORKERS_TABLE_COLUMNS;
		const activeCustomView = this.CUSTOMVIEWS.find((i) => i.id === newID) ?? undefined;
		const activeCustomViewData = activeCustomView?.data ?? ([] as CustomViewDetail[]);
		const activeCustomViewDataColumns = activeCustomView?.data.filter((i) => i.type === eDetailType.Column);
		const activeCustomViewColumnsValue1 = activeCustomViewDataColumns?.[0]?.value1 ?? '';
		if (activeCustomViewColumnsValue1) {
			const activeCustomViewData_json = JSON.parse(activeCustomViewColumnsValue1);
			const findMissingItems = headerItems.filter((i) => !activeCustomViewData_json.some((j) => j.bindName === i.bindName));
			activeCustomViewData_json.push(...findMissingItems);
			new_selectedCustomViewData.push(...activeCustomViewData);

			headerItems = activeCustomViewData_json;
			// merge headerItems with activeCustomViewData_json but PREVENT DUPLICATES and take priority from activeCustomViewData_json
			// headerItems = [...headerItems, ...activeCustomViewData_json];
			// headerItems = headerItems.filter((i, index, self) => index === self.findIndex((t) => t.bindName === i.bindName));

			const headerItemsFrozen = headerItems.filter((i) => i.frozen);
			const headerItemsNotFrozen = headerItems.filter((i) => !i.frozen);
			headerItems = [...headerItemsFrozen, ...headerItemsNotFrozen];
			_AssetsManagementInterface.headerItems = headerItems;
			_AssetsManagementInterface.activeCustomView.name = activeCustomView?.name ?? _AssetsManagementInterface.activeCustomView.name;
		} else {
			_AssetsManagementInterface.headerItems = this.WORKERS_TABLE_COLUMNS;

			const headerItemsFrozen = _AssetsManagementInterface.headerItems.filter((i) => i.frozen);
			const headerItemsNotFrozen = _AssetsManagementInterface.headerItems.filter((i) => !i.frozen);
			_AssetsManagementInterface.headerItems = [...headerItemsFrozen, ...headerItemsNotFrozen];

			_AssetsManagementInterface.activeCustomView.name = this.CUSTOMVIEWS[0]?.name ?? 'Default';
			_AssetsManagementInterface.activeCustomView.id = this.CUSTOMVIEWS[0]?.id ?? -1;
			// clear local storage LOCALSTORAGE_ASSETS_MANAGEMENT_INTERFACE activeCustomView object
			const storedCustomView = storage.get(this.LOCALSTORAGE_ASSETS_MANAGEMENT_INTERFACE) ?? '';
			const storedCustomView_json = storedCustomView ? JSON.parse(storedCustomView) : {};
			storedCustomView_json.activeCustomView = undefined;
			storage.set(this.LOCALSTORAGE_ASSETS_MANAGEMENT_INTERFACE, JSON.stringify(storedCustomView_json));
		}

		this.selectedCustomViewName = _AssetsManagementInterface.activeCustomView.name;
		this.selectedCustomViewID = _AssetsManagementInterface.activeCustomView.id;

		if (id) {
			const storedCustomView = storage.get(this.LOCALSTORAGE_ASSETS_MANAGEMENT_INTERFACE) ?? '';
			const storedCustomView_json = storedCustomView ? JSON.parse(storedCustomView) : {};
			storedCustomView_json.activeCustomView = { id: id, name: this.selectedCustomViewName };
			storage.set(this.LOCALSTORAGE_ASSETS_MANAGEMENT_INTERFACE, JSON.stringify(storedCustomView_json));
		}

		// TAGS
		let viewIncludesFilters = false;
		const activeCustomViewDataTags = activeCustomView?.data.filter((i) => i.type === eDetailType.Tag) ?? [];
		const currentSearchParams = structuredClone(_AssetsManagementInterface.search.apiParameters);
		if (activeCustomViewDataTags.length) {
			let activeCustomViewDataTags_json = JSON.parse(activeCustomViewDataTags[0]?.value1 ?? {});
			let tagIDs = activeCustomViewDataTags_json?.tagIDs ?? [];
			activeCustomViewDataTags_json.tagIDs = this.userTagsCleanup(tagIDs);
			_AssetsManagementInterface.search.apiParameters = activeCustomViewDataTags_json;
			new_selectedCustomViewData.push(...activeCustomViewDataTags);
			viewIncludesFilters = true;
		} else {
			_AssetsManagementInterface.search.apiParameters = new AssetsManagementInterfaceMethods().search.apiParameters;
		}

		if (_AssetsManagementInterface.assets.length) {
			_AssetsManagementInterface.assets = (await this.toggleSort(undefined, undefined, _AssetsManagementInterface.assets, false))?.assets ?? _AssetsManagementInterface.assets;
		}

		await storeUpdate(AssetsManagementInterface, _AssetsManagementInterface, { replace: false });
		// RELOAD ASSETS
		if (viewIncludesFilters || this.selectedCustomViewData.find((i) => i.type === eDetailType.Tag)) {
			nftAssetsResult = await this.loadAssets({ refresh: true });
		}

		this.selectedCustomViewData = new_selectedCustomViewData;

		return nftAssetsResult;
	};

	userTagsCleanup = (tags: string[]): string[] => {
		const _AssetsManagementInterface: AssetsManagementInterfaceMethods = get(AssetsManagementInterface);
		const userTags = _AssetsManagementInterface.search.userTags.find((i: iAccountNFTAssetTagCategory) => i.Name === 'Tags') ?? { Tags: [] as any[] };
		const existingTags = userTags?.Tags ?? [];
		const existingTagsIDs = existingTags.map((i: iAccountNFTAssetTag) => i.id);
		const cleanTags = tags.filter((i: string) => existingTagsIDs.includes(i));
		return cleanTags;
	};

	deleteCustomView = async (id: number) => {
		const customView = { id: id, name: this.selectedCustomViewName, viewType: eViewType.None };
		const response = await fetch.POSTJSONSILENT('saveCustomView', customView);
		if (response.ok) {
			await purgeCacheByEndpoint('getCustomViews');
			this.CUSTOMVIEWS = await this.getCustomViews();
			await this.customViewSelect();
			return true;
		} else {
			return false;
		}
	};

	getOwners = (nfts: iAccountNFT[] = [], assets: iAccountNFTAsset[], assetIndex: number): iNFTOwner[] => {
		const asset = assets[assetIndex];
		const nftOwner = nfts.find((nft: iAccountNFT) => nft.id === asset.nftID);
		if (nftOwner?.owners?.length) {
			asset.owners = nftOwner.owners;

			asset._poolURLsContext = Array.isArray(nftOwner.poolURLs)
				? nftOwner.poolURLs.map((pool) => ({
						text: eNFTHarvestDataType[pool.ID],
						value: pool.ID,
						onClick: () => window.open(pool.Value ?? '', '_blank')
					}))
				: [];

			return nftOwner.owners;
		}

		asset.owners = [];
		asset._poolURLsContext = [];
		return [];
	};

	/////////////// TAGS ///////////////

	loadUserTags = async () => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const tags = await fetch.POSTJSONSILENT('getNFTAssetTags', { mode: _AssetsManagementInterface.search.mode }, { cache: true, cacheMaxAgeSeconds: 2 });
		if (tags.ok) {
			const resTags: iAccountNFTAssetTagCategory[] = await tags.json();

			updateStore.store = AssetsManagementInterface;
			updateStore.object = 'search.userTags';
			updateStore.value = resTags;
			await updateStore.update();
			return resTags;
		}
	};
	updateTag = async (tag: iAccountNFTAssetTag) => {
		if (!tag) return;

		const updateTag = { ...tag, status: 3 };
		const tags = await fetch.POSTJSON('saveNFTAssetTag', updateTag);
		if (tags.ok) await this.loadUserTags();
	};
	sortTags = async (IDs: string[]) => {
		const ids = IDs.length ? IDs : [];
		const response = await fetch.POSTJSON('SaveNFTAssetTagOrder', { IDs: ids });

		if (response.ok) {
			// await this.loadUserTags();
		}
	};
	addNewTag = async (tag: string, emoji: string, color: string, dueDate: string) => {
		if (!tag) return;
		// const _MinersInterface: iMinersMethods = get(MinersInterface);
		// let existingTags = _MinersInterface.miners.tags;
		// if (existingTags.filter(t => t === tag).length > 0) return;
		const newTag = { id: -1, tag: tag, icon: emoji, color: color, dueDate, status: 2 };

		const tags = await fetch.POSTJSON('saveNFTAssetTag', newTag);
		if (tags.ok) {
			await this.loadUserTags();
		}
	};

	deleteTag = async (tag: iAccountNFTAssetTag) => {
		if (!tag || tag.usedCount) {
			await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Tag is assigned to assets. Please unassign it first.' });
			return false;
		}
		const deleteTag = { ID: tag.id, Value: '', status: 4 };
		const tags = await fetch.POSTJSON('saveNFTAssetTag', deleteTag);
		if (tags.ok) {
			await this.loadUserTags();
		}
	};
	initAssignTags = async (assets: iAccountNFTAsset[]) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		_AssetsManagementInterface.tags.edit = true;
		_AssetsManagementInterface.tags.assets = assets;
		if (assets.length > 1) {
			if (_AssetsManagementInterface.tags.bulkAssignTagTab === eBulkModes.UnassignTags) {
				const allTags = assets.flatMap((i: iAccountNFTAsset) => i.tags);
				const uniqueTags = [...new Set(allTags.map((i: iAccountNFTAssetTag) => i.id))];
				_AssetsManagementInterface.tags.bulkSelectedTags =
					(uniqueTags.map((i: string) => allTags.find((t: iAccountNFTAssetTag) => t.id === i)) as iAccountNFTAssetTag[]) ?? ([] as iAccountNFTAssetTag[]);
			}
		}
		await storeUpdate(AssetsManagementInterface, _AssetsManagementInterface, { replace: true });
	};
	assignTags = async () => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		let passObj: Partial<iAccountNFTAsset>[] = [];
		const bulk = _AssetsManagementInterface.tags.assets.length > 1;
		if (bulk) {
			const selectedAssets: iAccountNFTAsset[] = _AssetsManagementInterface.tags.assets;
			let selectedAssetsIDmap: string[] = [];
			if (_AssetsManagementInterface.tags.bulkAssignTagTab === eBulkModes.UnassignTags) {
				selectedAssetsIDmap = _AssetsManagementInterface.tags.bulkUnassignTags.map((i: iAccountNFTAssetTag) => i.id);
			}
			for (const asset of selectedAssets) {
				const assetTagsByID = asset.tags.map((i: iAccountNFTAssetTag) => i.id);
				if (_AssetsManagementInterface.tags.bulkAssignTagTab === eBulkModes.AssignTags) {
					asset.tags.push(..._AssetsManagementInterface.tags.bulkSelectedTags.filter((i: iAccountNFTAssetTag) => !assetTagsByID.includes(i.id)));
				} else {
					asset.tags = asset.tags.filter((i: iAccountNFTAssetTag) => !selectedAssetsIDmap.includes(i.id));
				}
				asset['forceSaveTags'] = true;
			}

			passObj = selectedAssets;
		} else {
			if (_AssetsManagementInterface.tags.assets) {
				passObj = [{ ..._AssetsManagementInterface.tags.assets[0], forceSaveTags: true }];
			}
		}
		const response = await fetch.POSTJSON('saveNFTAsset', { assets: passObj, mode: _AssetsManagementInterface.search.mode });
		if (response.ok) {
			const newAssetsManagementInterface = new AssetsManagementInterfaceMethods();
			await storeUpdate(AssetsManagementInterface, { tags: newAssetsManagementInterface.tags }, { replace: false });
			await this.loadAssets({ refresh: true });
		}
	};

	/////////////// CSV ///////////////

	uploadCSV = async () => {
		setTimeout(async () => {
			const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
			let _BulkUploadingAssets = get(BulkUploadingAssets) as BulkUploadingAssetsClass;
			_BulkUploadingAssets.cancelled = false; // Reset cancelled flag
			await storeUpdate(BulkUploadingAssets, _BulkUploadingAssets, { replace: true });

			if (_AssetsManagementInterface.csv.files) {
				for (let i = 0; i < _AssetsManagementInterface.csv.files.length; i++) {
					const file = _AssetsManagementInterface.csv.files[i];
					await Papa.parse(file, {
						delimiter: '',
						complete: async function (results: any) {
							let columns = results.data[0];
							let rows = results.data.slice(1);
							const limit = 30;
							let uploadChunks = Math.ceil(rows.length / limit);
							let collectResults: iSaveNFTAssetBulkResult[] = [];
							let chunksStatuses: boolean[] = [];
							let firstFailedResponse: Response | undefined = undefined;
							let cancelled = false; // Local flag to check after loop

							for (let i = 0; i < uploadChunks; i++) {
								if (_BulkUploadingAssets.cancelled) {
									cancelled = true;
									break;
								}

								_BulkUploadingAssets.loading = true;
								_BulkUploadingAssets.current = Math.round(((i + 1) * 100) / uploadChunks);
								await storeUpdate(BulkUploadingAssets, _BulkUploadingAssets, { replace: true });

								const response = await fetch.POSTJSONSILENT('saveNFTAssetBulk', { columns, rows: rows.slice(i * limit, (i + 1) * limit) }, { errorHandler: { customErrorHandler: true } });

								chunksStatuses[i] = response.ok;
								if (response.ok) {
									const res: iSaveNFTAssetBulkResult = await response.json();
									collectResults.push(res);
								} else {
									if (!firstFailedResponse) {
										firstFailedResponse = response;
										if (i === 0) {
											break;
										}
									}
								}
							}

							_BulkUploadingAssets.loading = false;
							_BulkUploadingAssets.current = 0;
							_BulkUploadingAssets.cancelled = cancelled;
							await storeUpdate(BulkUploadingAssets, _BulkUploadingAssets, { replace: true });

							// Only process results if the upload wasn't cancelled
							if (!cancelled) {
								const assetsManagement = new AssetsManagement();
								if (chunksStatuses.every((i: boolean) => i)) {
									try {
										const res: iSaveNFTAssetBulkResult = collectResults.reduce(
											(acc: iSaveNFTAssetBulkResult, curr: iSaveNFTAssetBulkResult) => {
												acc.errors = [...(acc.errors ?? []), ...(curr.errors ?? [])];
												acc.matchNotFound = [...(acc.matchNotFound ?? []), ...(curr.matchNotFound ?? [])];
												acc.matchFound = [...(acc.matchFound ?? []), ...(curr.matchFound ?? [])];
												acc.skipped = (acc.skipped ?? 0) + (curr.skipped ?? 0);
												acc.totalEntries = (acc.totalEntries ?? 0) + (curr.totalEntries ?? 0);
												return acc;
											},
											{ errors: [], matchNotFound: [], skipped: 0, totalEntries: 0, matchFound: [] }
										);

										res.matchNotFound = res.matchNotFound ? res.matchNotFound.filter((i: string) => i != '') : null;

										if (res && res.errors && res.errors.length) {
											multiUpdateStore.store = AssetsManagementInterface;
											multiUpdateStore.set = [{ object: 'ui.csvImportReport', value: { open: true, response: res } }];
											await multiUpdateStore.update();

											if (res.totalEntries === res.skipped) {
												await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Error Processing CSV' });
											} else {
												await recurringModals.hellobar_success({ open: true, type: 'success', title: 'CSV uploaded partially.' });
												await assetsManagement.loadAssets({ refresh: true });
											}
										} else {
											await recurringModals.hellobar_success({ open: true, type: 'success', title: 'CSV uploaded successfully' });
											multiUpdateStore.store = AssetsManagementInterface;
											multiUpdateStore.set = [{ object: 'ui.csvImportReport', value: { open: true, response: res } }];
											await multiUpdateStore.update();

											await assetsManagement.loadAssets({ refresh: true });
										}
									} catch (error) {
										throw new Error('Error Processing CSV: ' + error);
									}
								} else {
									// Use the captured firstFailedResponse here
									if (firstFailedResponse && firstFailedResponse.status >= 400) {
										await recurringModals.hellobar_error({ open: true, type: 'error', title: `Bulk upload failed with status ${firstFailedResponse.status}` });
									} else {
										try {
											// Attempt to parse the body of the first failed response if available
											if (firstFailedResponse) {
												const res: iSaveNFTAssetBulkResult = await firstFailedResponse.json();
												if (res) {
													console.log('%csrc\\lib\\components\\Backoffice\\NFT\\MinersDashboard\\services.ts:2092 "errored"', 'color: #007acc;', res);
													multiUpdateStore.store = AssetsManagementInterface;
													multiUpdateStore.set = [{ object: 'ui.csvImportReport', value: { open: true, response: res } }];
													await multiUpdateStore.update();
													if (res.totalEntries === res.skipped) {
														await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Error Processing CSV' });
													} else {
														await recurringModals.hellobar_success({ open: true, type: 'success', title: 'CSV uploaded partially.' });
														await assetsManagement.loadAssets({ refresh: true });
													}
												}
											} else {
												// Handle case where no specific failed response was captured (should theoretically not happen if chunksStatuses has false)
												await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Bulk upload failed with unknown error.' });
											}
										} catch (error) {
											// Handle JSON parsing error or other errors
											await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Error processing failed CSV upload response.' });
											console.error('Error Processing CSV response:', error);
										}
									}
								}
							}
							await storeUpdate(AssetsManagementInterface, { csv: { files: [], uploadID: Math.random() } }, { replace: false });
						}
					});
				}
			}
		}, 0);
	};

	exportAssets = async (type: number) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const selectedAssets = _AssetsManagementInterface.assets.filter((a: iAccountNFTAsset) => a.checked === true);
		const selectedAssetsIDs = Array.from(selectedAssets, (i: iAccountNFTAsset) => i.id);

		const response = await fetch.POSTJSON('ExportNFTAssets', { assetIDs: [...selectedAssetsIDs], responseType: type });
		if (response.ok) {
			let res: string = await response.json();
			if (type == 2) {
				generatePDFfromBlob(res, 'Assets');
			} else if (type == 3) {
				generateCSVFile(res);
			} else if (type == 4) {
				generateCSVFile(res);
			} else if (type == 5) {
				generateExcelFile(res, 'Assets');
			}
			await storeUpdate(exportAssetsModal, false, { replace: true });
		}
	};

	/////////////// OWNER ///////////////

	changeOwner = async (assets?: iAccountNFTAsset[]) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		// const response = await fetch.POSTJSONSILENT('getNFTClients', {}, { cache: true, cacheMaxAgeSeconds: 100 });
		// _AssetsManagementInterface.owner.assets = assets ?? [];
		// if (response.ok) {
		// }
		// const res: iAccountNFTAssetTag[] = await response.json();
		debugger;
		multiUpdateStore.store = AssetsManagementInterface;
		multiUpdateStore.set = [
			{ object: 'owner.listOfAllCustomers', value: _AssetsManagementInterface.nfts },
			{ object: 'owner.customerID', value: 0 },
			{ object: 'owner.nftID', value: 0 },
			{ object: 'owner.edit', value: true }
		];
		await multiUpdateStore.update();
	};

	saveOwner = async (confirmed = false) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const affectedAssets = _AssetsManagementInterface.owner.assets;
		const assetIDs = affectedAssets.map((i: iAccountNFTAsset) => i.id);
		let assetsNFTIDs = affectedAssets.map((i: iAccountNFTAsset) => i.nftID);
		assetsNFTIDs = [...new Set(assetsNFTIDs)];
		const newOwnerNFTID = Number(_AssetsManagementInterface.owner.nftID) ?? 0;
		const newOwnerLocation: iAccountNFT | undefined = _AssetsManagementInterface.nfts.find((i: iAccountNFT) => i.id === newOwnerNFTID);
		let newOwnerLocationID = 0;
		if (newOwnerLocation) {
			newOwnerLocationID = newOwnerLocation.location.id;
		}
		let locationMismatch = false;
		const findNFTs: iAccountNFT[] = _AssetsManagementInterface.nfts.filter((i: iAccountNFT) => assetsNFTIDs.includes(i.id));
		for (const n of findNFTs) {
			if (n.location && n.location.id != newOwnerLocationID) {
				locationMismatch = true;
				break;
			}
		}
		if (confirmed || !locationMismatch) {
			const response = await fetch.POSTJSON('saveNFTClient', { assetIDs: assetIDs, customerID: Number(_AssetsManagementInterface.owner.customerID) ?? 0, nftID: newOwnerNFTID });
			if (response.ok) {
				const newAssetsManagementInterface = new AssetsManagementInterfaceMethods();
				await storeUpdate(AssetsManagementInterface, { owner: newAssetsManagementInterface.owner }, { replace: false });
				await recurringModals.hellobar_success({ open: true, type: 'success', title: `Asset moved to new customer` });
				await this.loadAssets({ refresh: true });
			}
		} else {
			modal.modalKind = 'warning';
			modal.modalOpen = true;
			modal.modalTitle = 'Locations Warning';
			modal.modalText = `Miners locations mismatch was detected while trying to move ownership. Please confirm to proceed with the moving process.`;
			modal.modalOnSubmit = () => this.saveOwner(true);
			modal.modalCloseOnSubmit = true;
			modal.modalProps = { width: 450, actionText: 'Confirm' };
			modal.create();
		}
	};

	/////////////// URL ///////////////

	setURL = async () => {
		const _AssetsManagementInterface: AssetsManagementInterfaceMethods = get(AssetsManagementInterface);
		const _URLParams: URLParams = new URLParams();
		_URLParams.set('brands', _AssetsManagementInterface.search.apiParameters.brands);
		_URLParams.set('models', _AssetsManagementInterface.search.apiParameters.models);
		_URLParams.set('locations', _AssetsManagementInterface.search.apiParameters.locations);
		_URLParams.set('clients', _AssetsManagementInterface.search.apiParameters.clients);
		_URLParams.set('activeStatus', _AssetsManagementInterface.search.apiParameters.activeStatus);
		_URLParams.set('lockState', _AssetsManagementInterface.search.apiParameters.lockState);
		_URLParams.set('tagIDs', _AssetsManagementInterface.search.apiParameters.tagIDs);
		_URLParams.set('searchPhrase', _AssetsManagementInterface.search.apiParameters.searchPhrase);
		_URLParams.set('searchType', _AssetsManagementInterface.search.apiParameters.searchType);
		_URLParams.set('taskState', _AssetsManagementInterface.search.apiParameters.taskState);
		_URLParams.set('nftId', _AssetsManagementInterface.search.apiParameters.nftId);
		_URLParams.push(true);
		return _URLParams.toString();
	};

	getURL = async () => {
		const _AssetsManagementInterface: AssetsManagementInterfaceMethods = get(AssetsManagementInterface);

		// const _URLParams: URLParams = new URLParams();
		const params: any = getEntries();

		if (params.length) {
			for (const param of params) {
				let paramKey = Object.keys(param)[0];
				let filters = _AssetsManagementInterface.search.apiParameters[paramKey];
				let parameters = Array.isArray(param) ? (param.length == 1 && param[0].indexOf(',') > -1 ? param[0].split(',') : param) : typeof param === 'object' ? param[Object.keys(param)[0]] : param;
				if (typeof parameters === 'string') {
					parameters = decodeURIComponent(parameters);
				}
				if (typeof parameters === 'string' && parameters.indexOf(',') > -1) parameters = parameters.split(','); // converts array's or objects value with commas into array
				if (Array.isArray(filters)) {
					if (filters.length) {
						filters.push(parameters);
					} else {
						filters = Array.isArray(parameters) ? parameters : [parameters];
					}
				} else if ((typeof filters == 'string' || typeof filters == 'number') && typeof parameters === 'string') {
					filters = parameters;
				}
				_AssetsManagementInterface.search.apiParameters[Object.keys(param)[0]] = filters;
				console.log(filters);
			}
		} else {
			const _AssetsManagementMethods = new AssetsManagementInterfaceMethods();
			_AssetsManagementInterface.search.apiParameters = _AssetsManagementMethods.search.apiParameters;
		}

		multiUpdateStore.store = AssetsManagementInterface;
		multiUpdateStore.set = [{ object: 'search.apiParameters', value: _AssetsManagementInterface.search.apiParameters }];
		await multiUpdateStore.update();
	};

	/////////////// ASANA ///////////////

	viewAsana = async (assets?: iAccountNFTAsset[]) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const response = await fetch.POSTJSONSILENT('getAsanaProjectData', {});
		const projects: { name: string; id: string }[] = [];
		if (response.ok) {
			const res: iAsanaTeam[] = await response.json();

			if (res && res.length) {
				for (const department of res) {
					for (const project of department.Projects) {
						project.Name = project.Name + ` (${department.Name})`;
						projects.push({ name: project.Name, id: project.ID });
					}
				}
			}

			const assetsIDs = assets?.map((i: iAccountNFTAsset) => i.id);
			_AssetsManagementInterface.asana.apiParameters.assetIDs = assetsIDs ?? [];

			await storeUpdate(AssetsManagementInterface, _AssetsManagementInterface, { replace: false });
		}
	};

	assignAsana = async (ids?: Array<number>) => {
		// const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		// const fields: Workers.AsanaField[] = [];
		// for (const field of _AssetsManagementInterface.asana.fields) {
		// 	fields.push({ id: field.id, field: field.field, fieldType: field.fieldType });
		// }
		// if (ids && ids.length) {
		// 	_AssetsManagementInterface.asana.apiParameters.assetIDs = ids;
		// }
		// const passObj = { ..._AssetsManagementInterface.asana.apiParameters, fields };
		// const response = await fetch.POSTJSON('saveAsanaTask', passObj);
		// if (response.ok) {
		// 	const res: iSaveAsanaTaskResult = await response.json();
		// 	const task = res.tasks && res.tasks.length ? res.tasks[0] : undefined;
		// 	modal.modalKind = 'success';
		// 	modal.modalTitle = 'Asana task assigned';
		// 	if (task) {
		// 		modal.modalText = 'Asana Task ID: ' + task.id;
		// 		modal.modalHTML = `<a href='${task.url}' class='dt AlignCenter btn btn-default mt-3 round btn-sm' target='_blank'>Open Asana</a>`;
		// 	}
		// 	modal.modalOpen = true;
		// 	modal.modalOnClose = () => {
		// 		multiUpdateStore.store = MinersInterface;
		// 		multiUpdateStore.set = [{ object: 'asana.open', value: false }];
		// 		multiUpdateStore.update();
		// 	};
		// 	await modal.create();
		// 	await this.loadAssets(true);
		// }
	};
	prepareAsanaProject = async (projectID: string | number | undefined) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		let fields: iCustomField[] = [];
		let departmentID = '';
		let departmentUsers: iUser[] = [];
		let projectUsers: iUser[] = [];
		for (const d of _AssetsManagementInterface.asana.data) {
			projectLoop: for (const project of d['Projects']) {
				if (project['ID'] == projectID) {
					fields = project['Fields'];
					departmentID = d['ID'];
					projectUsers = d['Users'];
					break projectLoop;
				}
			}
			if (departmentID) {
				departmentUsers = d['Users'];
				break;
			}
		}

		if (fields.length) {
			multiUpdateStore.store = AssetsManagementInterface;
			multiUpdateStore.set = [
				{ object: 'asana.projectUsers', value: projectUsers },
				{ object: 'asana.apiParameters.departmentID', value: departmentID },
				{ object: 'asana.fields', value: fields },
				{ object: 'asana.departmentUsers', value: departmentUsers },
				{ object: 'asana.dataReady', value: departmentUsers.length ? true : false }
			];
			await multiUpdateStore.update();
		}
	};

	/////////////// UI ///////////////
	toggleSort = async (header?: Workers.GetTableColumnsWorkers, direction?: 'asc' | 'desc' | 'clear', assets?: iAccountNFTAsset[], saveStore: boolean = true) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const headerItems = _AssetsManagementInterface.headerItems;
		let items = assets ?? _AssetsManagementInterface.assets;
		let _header = header ? header : headerItems.find((i) => i.sort !== undefined && i.sort !== eSort.None) || headerItems[0];

		if (!_header) return;

		if (!direction && _header.sort !== undefined && _header.sort != eSort.None) {
			direction = _header.sort === eSort.Asc ? 'asc' : 'desc';
		} else if (direction && direction !== 'clear') {
			_header.sort = direction === 'asc' ? eSort.Asc : eSort.Desc;
		} else if (direction === 'clear') {
			_header.sort = eSort.None;
		} else {
			_header.sort = eSort.None;
		}
		headerItems.forEach((header) => {
			if (header.bindName !== _header.bindName) {
				header.sort = eSort.None;
			}
		});

		items = [...items].sort((a, b) => {
			// Get the values to compare
			const aVal = a[_header.bindName];
			const bVal = b[_header.bindName];

			// Handle null/undefined values
			if (aVal == null && bVal == null) return 0;
			if (aVal == null) return direction === 'asc' ? -1 : 1;
			if (bVal == null) return direction === 'asc' ? 1 : -1;

			// Handle numbers and numeric strings
			const aNum = Number(aVal);
			const bNum = Number(bVal);
			if (direction !== 'clear' && !isNaN(aNum) && !isNaN(bNum)) {
				return direction === 'asc' ? aNum - bNum : bNum - aNum;
			}

			// Handle dates
			if (aVal instanceof Date && bVal instanceof Date) {
				return direction === 'asc' ? aVal.getTime() - bVal.getTime() : bVal.getTime() - aVal.getTime();
			}

			// Handle strings (case-insensitive)
			const aStr = String(aVal).toLowerCase();
			const bStr = String(bVal).toLowerCase();

			if (direction === 'asc') {
				return aStr.localeCompare(bStr);
			} else if (direction === 'desc') {
				return bStr.localeCompare(aStr);
			}

			// If no direction specified, sort by original order
			return a._index - b._index;
		});
		console.log('%csrc\lib\components\Backoffice\NFT\MinersDashboard\services.ts:2393 items', 'color: #007acc;', items);

		if (saveStore) {
			await storeUpdate(AssetsManagementInterface, { assets: items, headerItems: headerItems }, { replace: false });
		} else {
			return { assets: items, headerItems: headerItems };
		}
	};
	clearAllSorts = async () => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const headerItems = _AssetsManagementInterface.headerItems;
		headerItems.forEach((header) => {
			header.sort = eSort.None;
		});
		return headerItems;
	};

	bulkOperationSubmit = async (mode: eBulkModes) => {
		let _BulkOperationsInterface = get(BulkOperationsInterface) as BulkOperations;

		if (mode == eBulkModes.ChangePackage) {
			const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
			const assets = _AssetsManagementInterface.checkedRows;
			const newPackage = _BulkOperationsInterface.bulk_changePackage_nftID;
			if (!newPackage) return;
			let assetIDs: number[] = [];
			for (const asset of assets) {
				asset.nftID = newPackage;
				assetIDs.push(asset.id);
			}
			const savingAssets = await this.lockAsset(assetIDs, true, true, true);
			if (savingAssets?.assets) {
				const res = await this.saveMiners(savingAssets.assets);
				_BulkOperationsInterface = await BulkOperationsReset();
				_BulkOperationsInterface.bulkUpdateReport.open = true;
				_BulkOperationsInterface.bulkUpdateReport.updatedAssets = res?.assets ?? [];
				const mergeErrors = savingAssets?.response?.errors ?? [];
				for (const error of res?.errors ?? []) {
					if (!mergeErrors.some((i) => String(i.ID) === String(error.ID))) {
						mergeErrors.push(error);
					}
				}
				_BulkOperationsInterface.bulkUpdateReport.errors = mergeErrors;
				await storeUpdate(BulkOperationsInterface, _BulkOperationsInterface, { replace: true });
				await this.loadAssets({ refresh: true, timeout: 0 });
			} else {
				_BulkOperationsInterface = await BulkOperationsReset();
				_BulkOperationsInterface.bulkUpdateReport.open = true;
				_BulkOperationsInterface.bulkUpdateReport.updatedAssets = [];
				_BulkOperationsInterface.bulkUpdateReport.errors = [...(savingAssets?.response?.errors ?? [])];
				await storeUpdate(BulkOperationsInterface, _BulkOperationsInterface, { replace: true });
			}
		}
	};
}

export class BulkUploadingAssetsClass {
	loading: boolean = false;
	current: number = 0;
	cancelled: boolean = false;

	cancelBulkUpload = async () => {
		await cancelFetch('saveNFTAssetBulk');
		const state = get(BulkUploadingAssets) as BulkUploadingAssetsClass;
		state.loading = false;
		state.current = 0;
		state.cancelled = true;
		await storeUpdate(BulkUploadingAssets, state, { replace: true });
	};
}
export const BulkUploadingAssets = writable(new BulkUploadingAssetsClass());

export class AssetDetails {
	open: boolean = false;
	id: number | undefined;
	asset: iAccountNFTAsset | undefined;
	nft: iAccountNFT | undefined;
	loading: boolean = false;
	selectedTab: 'Overview' | 'Edit' | 'History' = 'Overview';

	stats: {
		type: number;
		data: iGetNFTStatsResult | undefined;
		loading: boolean;
	} = {
		type: 2,
		data: undefined,
		loading: false
	};

	openDetails = async (id: number) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const newAsset = _AssetsManagementInterface.assets.find((i: iAccountNFTAsset) => i.id == id);
		if (this.id !== newAsset?.id) {
			this.unlockAsset(this);
		}
		this.asset = newAsset;
		this.id = this.asset?.id ?? 0;
		this.nft = _AssetsManagementInterface.nfts.find((i: iAccountNFT) => i.id == this.asset?.nftID);
		this.open = true;

		await storeUpdate(AssetDetailInterface, this, { replace: true });
		await this.initTabs('Overview', this.asset);
	};

	openDetailsFromThirdParty = async (id: number) => {
		const AssetManagementService = new AssetsManagement();
		await AssetManagementService.initialize(false);
		// AssetManagementService.WORKERS_TABLE_COLUMNS = await AssetManagementService.getTableColumns();
		// await storeUpdate(AssetDetailInterface, { headerAllItems: AssetManagementService.WORKERS_TABLE_COLUMNS }, { replace: false });
		await this.openDetails(id);
	};
	refreshAsset = async (id: number) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		this.asset = _AssetsManagementInterface.assets.find((i: iAccountNFTAsset) => i.id == id);
		this.id = this.asset?.id ?? 0;
		await storeUpdate(AssetDetailInterface, { asset: this.asset }, { replace: false });
		return this.asset;
	};

	unlockAsset = async (asset?: AssetDetails | undefined) => {
		const _AssetDetailInterface = asset ?? (get(AssetDetailInterface) as AssetDetails);
		const assetsManagement = new AssetsManagement();
		const _AccountInformation = get(accountInformation);
		if (_AssetDetailInterface.asset?.lock?.LockBy?.ID && Number(_AssetDetailInterface.asset?.lock?.LockBy?.ID) === _AccountInformation.uid && _AssetDetailInterface.id) {
			if (_AssetDetailInterface.asset?.lock?.systemLock) {
				await assetsManagement.lockAsset([_AssetDetailInterface.id], false, false);
			}
		}
	};

	clear = async () => {
		await this.unlockAsset();
		await storeUpdate(AssetDetailInterface, new AssetDetails(), { replace: true });
	};

	loadingUI = async (loading: boolean = true) => {
		await storeUpdate(AssetDetailInterface, { loading }, { replace: false });
	};

	initTabs = async (tab: string, asset?: iAccountNFTAsset) => {
		const _AssetDetailInterface = get(AssetDetailInterface) as AssetDetails;
		await this.loadingUI();
		if (tab === 'Overview') {
			await this.loadingUI(false); // prevents waiting for showStats to finish
			await this.showStats(asset ?? _AssetDetailInterface.asset);
		} else if (tab === 'History') {
			await this.showHistory(asset ?? _AssetDetailInterface.asset);
		} else if (tab === 'Edit') {
			await this.editAsset(asset ?? _AssetDetailInterface.asset);
		}
		await storeUpdate(AssetDetailInterface, { selectedTab: tab }, { replace: false });
		await this.loadingUI(false);
	};

	editAsset = async (asset: iAccountNFTAsset | undefined) => {
		if (!asset) return;
		const _AssetManagement = new AssetsManagement();
		await _AssetManagement.lockAsset([asset.id], true);
		await this.refreshAsset(asset.id);
	};

	saveAsset = async (asset: iAccountNFTAsset) => {
		const _AssetsManagement = new AssetsManagement();
		if (asset.history && asset.history.length) {
			asset.history = null;
		}
		const res: iSaveNFTAssetResult | undefined = await _AssetsManagement.saveMiner(asset);
		if (res && Array.isArray(res.assets)) {
			const matchAsset = res.assets.find((i: iAccountNFTAsset) => i.id == asset.id);
			if (matchAsset) {
				await this.refreshAsset(matchAsset.id);
				await _AssetsManagement.resolveAssetDetails();
				await storeUpdate(AssetDetailInterface, { selectedTab: 'Overview' }, { replace: false });
			}
		}
	};

	/////////////// STATS ///////////////
	showStats = async (asset: iAccountNFTAsset | undefined) => {
		if (!asset) return;
		const _AssetDetailInterface = get(AssetDetailInterface) as AssetDetails;
		let assetIDs: number[] = [];
		if (asset) {
			assetIDs.push(asset.id);
		}
		_AssetDetailInterface.stats.loading = true;
		await storeUpdate(AssetDetailInterface, _AssetDetailInterface, { replace: false });
		const response = await fetch.POSTJSONSILENT(
			'getNFTStatsByGroup',
			{ type: _AssetDetailInterface.stats.type, assetIDs },
			{ cache: true, cacheMaxAgeSeconds: 60, errorHandler: { customErrorHandler: true } }
		);
		if (response.ok) {
			const res: iGetNFTStatsResult = await response.json();
			// make sample data
			if (!isProduction) {
				res.categories = ['2024-12-23', '2024-12-24'];
				res.activeMinerData = [0.001, 0.002];
				res.hashrateData = [100, 200];
			}
			_AssetDetailInterface.stats.data = res;
		}
		_AssetDetailInterface.stats.loading = false;
		await storeUpdate(AssetDetailInterface, _AssetDetailInterface, { replace: false });
	};

	showHistory = async (asset: iAccountNFTAsset | undefined) => {
		if (!asset) return;
		const response = await fetch.POSTJSONSILENT('GetNFTAssetDetails', { assetID: asset.id, includeHistory: true }, { cache: true, cacheMaxAgeSeconds: 60 });
		if (response.ok) {
			const res: iAccountNFTAsset = await response.json();
			await storeUpdate(AssetDetailInterface, { asset: res }, { replace: false });
		}
	};
}
export const AssetDetailInterface: Writable<AssetDetails> = writable(new AssetDetails());

export enum eBulkModes {
	None = 0,
	AssignTags = 1,
	UnassignTags = 2,
	ChangeOwner = 3,
	AssignAsanaTask = 4,
	LockUnlock = 5,
	ChangePackage = 6
}
export class BulkOperations {
	open: boolean = false;
	bulkMode: eBulkModes = eBulkModes.None;
	bulkModes = [
		{
			text: 'Assign Tags',
			value: eBulkModes.AssignTags,
			icon: 'tag',
			onClick: () => {
				this.initBulkOperation(eBulkModes.AssignTags);
			}
		},
		{
			text: 'Unassign Tags',
			value: eBulkModes.UnassignTags,
			icon: 'tag',
			onClick: () => {
				this.initBulkOperation(eBulkModes.UnassignTags);
			}
		},
		{
			text: 'Lock/Unlock',
			value: eBulkModes.LockUnlock,
			icon: 'lock',
			onClick: () => {
				this.initBulkOperation(eBulkModes.LockUnlock);
			}
		},
		// { text: "Change Owner", value: eBulkModes.ChangeOwner, icon: 'payees', onClick: () => { this.initBulkOperation(eBulkModes.ChangeOwner) } },
		{
			text: 'Assign Asana Task',
			value: eBulkModes.AssignAsanaTask,
			icon: 'nopack/asana',
			onClick: () => {
				this.initBulkOperation(eBulkModes.AssignAsanaTask);
			}
		},
		{
			text: 'Change Package',
			value: eBulkModes.ChangePackage,
			icon: 'tag',
			onClick: () => {
				this.initBulkOperation(eBulkModes.ChangePackage);
			}
		}
	];

	bulk_changePackage_nftID: number | undefined;
	bulkUpdateReport = {
		open: false,
		updatedAssets: [] as iAccountNFTAsset[],
		errors: [] as iDataItem[]
		// response: undefined as
		// 	| {
		// 			assets: iAccountNFTAsset[] | undefined;
		// 			response: iSaveNFTAssetResult | undefined;
		// 	  }
		// 	| undefined
	};

	initBulkOperation = async (mode: eBulkModes) => {
		const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const _AssetsManagement = new AssetsManagement();

		// if (_AssetsManagementInterface.search.mode === 1) {
		// 	const _accountInformation = get(accountInformation);
		// 	const isOwnerOfSelectedAssets = _AssetsManagementInterface.checkedRows.every((i: iAccountNFTAsset) => i._owners?.[0]?.customerID === _accountInformation.cid);
		// 	if (!isOwnerOfSelectedAssets) {
		// 		await recurringModals.hellobar_error({ open: true, title: 'Only owner customer account can perform this action', type: 'error' });
		// 		return;
		// 	}
		// }

		if (mode == eBulkModes.AssignTags || mode == eBulkModes.UnassignTags) {
			await storeUpdate(AssetsManagementInterface, { tags: { bulkAssignTagTab: mode } }, { replace: false });
			return await _AssetsManagement.initAssignTags(_AssetsManagementInterface.checkedRows);
		} else if (mode == eBulkModes.LockUnlock) {
			const lock = _AssetsManagementInterface.checkedRows[0].lock?.LockBy ? false : true;
			await _AssetsManagement.lockAsset(
				_AssetsManagementInterface.checkedRows.map((i: iAccountNFTAsset) => i.id),
				false,
				lock
			);
		} else if (mode == eBulkModes.ChangeOwner) {
			await _AssetsManagement.changeOwner(_AssetsManagementInterface.checkedRows);
		} else if (mode == eBulkModes.AssignAsanaTask) {
			// await _AssetsManagement.assignAsanaTask(_AssetsManagementInterface.checkedRows);
			await _AssetsManagement.viewAsana(_AssetsManagementInterface.checkedRows);
		} else if (mode == eBulkModes.ChangePackage) {
			const _BulkOperationsInterface = get(BulkOperationsInterface) as BulkOperations;
			_BulkOperationsInterface.open = true;
			_BulkOperationsInterface.bulkMode = mode;
			// const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
			await storeUpdate(BulkOperationsInterface, _BulkOperationsInterface, { replace: false });
		}

		// await storeUpdate(AssetsManagementInterface, _AssetsManagementInterface, {replace:false});

		// await storeUpdate(BulkOperationsInterface, this, {replace:false});
	};
}
export const BulkOperationsInterface: Writable<BulkOperations> = writable(new BulkOperations());
export const BulkOperationsReset = async () => {
	await storeUpdate(BulkOperationsInterface, new BulkOperations(), { replace: true });
	return get(BulkOperationsInterface) as BulkOperations;
};

export class CustomizeGrid {
	open: boolean = false;

	clear = async () => {
		await storeUpdate(CustomizeGridInterface, new CustomizeGrid(), { replace: true });
	};
}
export const CustomizeGridInterface: Writable<CustomizeGrid> = writable(new CustomizeGrid());
