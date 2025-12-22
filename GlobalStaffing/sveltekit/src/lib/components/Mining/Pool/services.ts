import { eAppLockType, eGetNFTStatsType, eResponseType } from '$lib/services/misc/types';
import { accountsIncludingSub, storeUpdate } from '$services/utilities/stores';
import { get, writable } from 'svelte/store';
import { AssetsManagement, AssetsManagementInterface, AssetsManagementInterfaceSearch, AssetDetails } from '../Assets/services';
import fetch from '$services/utilities/fetch';
import { generateCSVFile, generateExcelFile, generatePDFfromBlob, isProduction } from '$services/utilities/general';
import { getParam, pushParams } from '$services/utilities/urls';
import { permissions } from '$services/utilities/permissions';
import { RecurringModals } from '$components/modals/recurringModals';
import { getAccounts } from '$components/Dashboard/services';
import { seed_getNFTStatsByGroup, seed_poolEarnings, seed_blockchainStats } from './__seed';

export class PoolService {
	ASSETS_MANAGEMENT: AssetsManagement = new AssetsManagement();
	ASSET_DETAILS: AssetDetails = new AssetDetails();
	POOL_PACKAGES: iPoolPackagesResult = {} as iPoolPackagesResult;
	RECURRING_MODALS = new RecurringModals();

	init = async () => {
		const urlId = getParam('id');
		const urlView: 'workers' | 'earnings' | 'payments' = getParam('view') || 'workers';
		let _PoolStore = get(PoolStore);
		if (urlId) {
			_PoolStore.selectedPackageID = Number(urlId);
		}
		if (!_PoolStore.selectedPackageID && this.POOL_PACKAGES.packages.length) {
			_PoolStore.selectedPackageID = this.POOL_PACKAGES.packages[0].id;
		}
		await PoolUIStoreUpdate({ loadingPackages: true, view: urlView }, { replace: false });
		_PoolStore.selectedPackage = this.POOL_PACKAGES.packages.find((i) => i.id === _PoolStore.selectedPackageID) || ({} as iPoolPackage);
		_PoolStore.mode = _PoolStore.selectedPackage.managerID ? 0 : 1;
		_PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
		const machineStats = await this.getNFTStats(_PoolStore.selectedPackageID, _PoolStore.nftStatsType);
		_PoolStore.nftStats = machineStats || ({} as iGetNFTStatsResult);
		await PoolUIStoreUpdate({ loadingPackages: false, loadingAssets: true, nftStatsKey: new Date().getTime() }, { replace: false });
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		await this.viewInit();
		await PoolUIStoreUpdate({ loadingAssets: false }, { replace: false });
	};

	poolPackages = async (purgeCache: boolean = false) => {
		await PoolUIStoreUpdate({ loadingPackages: true }, { replace: false });
		const request = await fetch.POSTJSONSILENT('poolPackages', {}, { cache: true, cacheMaxAgeSeconds: 60 * 10, forceNewCache: purgeCache });
		if (request.ok) {
			this.POOL_PACKAGES = await request.json();
			await storeUpdate(PoolStore, { poolPackages: this.POOL_PACKAGES }, { replace: false });
			await PoolUIStoreUpdate({ loadingPackages: false }, { replace: false });
			return this.POOL_PACKAGES;
		} else {
			await PoolUIStoreUpdate({ loadingPackages: false }, { replace: false });
		}
		return undefined;
	};

	getNFTStats = async (nftID: number, type: eGetNFTStatsType) => {
		//type  None = 0 Hourly = 1 Daily = 2
		const request = await fetch.POSTJSONSILENT('GetNFTStatsByGroup', { nftID: nftID, type: type }, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
		if (request.ok) {
			let machineStats: iGetNFTStatsResult = await request.json();
			// STAGE TEST
			if (!isProduction) {
				machineStats = seed_getNFTStatsByGroup;
			}
			console.log('machineStats', machineStats);
			return machineStats;
		} else {
			return undefined;
		}
	};

	viewInit = async (setURL: boolean = false, config: { tabSwitch?: boolean } = {}) => {
		const { tabSwitch = false } = config;
		const _PoolUIStore = get(PoolUIStore);
		const _PoolStore = get(PoolStore);
		if (setURL) {
			pushParams(new URLSearchParams({ view: _PoolUIStore.view.toString() }));
		}

		// _PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
		// await storeUpdate(PoolStore, _PoolStore, { replace: true });

		if (_PoolUIStore.view === 'workers') {
			await this.workersInit();
		} else if (_PoolUIStore.view === 'earnings') {
			if (tabSwitch && _PoolStore.filterCoinCode !== 'all') {
				_PoolStore.filterCoinCode = 'all';
				await storeUpdate(PoolStore, _PoolStore, { replace: true });
			}
			await this.earningsInit();
		} else if (_PoolUIStore.view === 'payments') {
			if (tabSwitch && _PoolStore.filterCoinCode !== 'all') {
				_PoolStore.filterCoinCode = 'all';
				await storeUpdate(PoolStore, _PoolStore, { replace: true });
			}
			await this.paymentsInit();
		}
	};

	workersInit = async () => {
		const _PoolStore = get(PoolStore);
		const assetsManagement = new AssetsManagement();
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		const isManager = _PoolStore.selectedPackage.managerID;
		const mode = isManager ? 0 : 1;
		const search: Partial<AssetsManagementInterfaceSearch> = { mode: mode, apiParameters: { itemPerPage: 100000, nftId: _PoolStore.selectedPackageID } };
		_PoolStore.assets = await assetsManagement.loadAssets({ search: search });
		await PoolUIStoreUpdate({ loadingAssets: false }, { replace: false });
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
	};

	earningsInit = async () => {
		const _PoolStore = get(PoolStore);
		if (!_PoolStore.filterCoinCode) {
			_PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
			await storeUpdate(PoolStore, _PoolStore, { replace: true });
			if (!_PoolStore.filterCoinCode) {
				return;
			}
		}
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		const coinCode = _PoolStore.filterCoinCode === 'all' ? undefined : _PoolStore.filterCoinCode;
		const earningsResponse = await fetch.POSTJSON('poolEarnings', { nftID: _PoolStore.selectedPackageID, coinCode: coinCode } as PoolEarningsInput, {
			cache: true,
			cacheMaxAgeSeconds: 60
		});
		let earningsRes: PoolEarningsResult | undefined = undefined;
		if (earningsResponse.ok) {
			earningsRes = await earningsResponse.json();
		}
		if (!isProduction) {
			earningsRes = seed_poolEarnings;
		}
		const coinCodes = _PoolStore.filterCoinCode === 'all' ? _PoolStore.selectedPackage?.coinCodes?.map((coin) => coin.coinCode) || [] : [_PoolStore.filterCoinCode];
		const response = await fetch.POSTJSON('blockchainStats', { coinCodes: coinCodes } as iBlockchainStatsInput, { cache: true, cacheMaxAgeSeconds: 60 });
		let res: iBlockchainStatsResult | undefined = undefined;
		if (response.ok) {
			res = await response.json();
		}
		if (!isProduction) {
			res = seed_blockchainStats;
		}
		_PoolStore.blockchainStats = res || ({} as iBlockchainStatsResult);
		_PoolStore.earnings = earningsRes || ({} as PoolEarningsResult);
		await storeUpdate(PoolStore, _PoolStore, { replace: true });
		await PoolUIStoreUpdate({ loadingAssets: false, blockchainStatsKey: new Date().getTime() }, { replace: false });
		console.log('earningsInit res', earningsRes, res);
	};

	paymentsInit = async () => {
		const _PoolStore = get(PoolStore);
		if (!_PoolStore.filterCoinCode) {
			_PoolStore.filterCoinCode = _PoolStore.selectedPackage?.coinCodes?.[0]?.coinCode || '';
			await storeUpdate(PoolStore, _PoolStore, { replace: true });
		}
		let sendCoinCode: string | undefined = undefined;
		if (_PoolStore.filterCoinCode === 'all') {
			sendCoinCode = undefined;
		} else {
			sendCoinCode = _PoolStore.filterCoinCode;
		}
		await PoolUIStoreUpdate({ loadingAssets: true }, { replace: false });
		const response = await fetch.POSTJSON('poolPayout', { nftID: _PoolStore.selectedPackageID, coinCode: sendCoinCode }, { cache: true, cacheMaxAgeSeconds: 60 });
		if (response.ok) {
			let data: iPoolPayoutResult = (await response.json()) || { payouts: [] };
			if (!isProduction) {
				data = {
					payouts: [
						{
							id: 35333,
							poolTypeID: 7,
							createDate: '2025-12-19T11:26:16.287',
							transactionDate: '2025-12-19T11:04:20',
							coinCode: 'DOGE',
							coinAmount: 9954.4629531,
							fiatAmount: 1307.46,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '57990c13b3cf01fc66e580ef96641c5492eeca0a6cf551879041bf64d273cbf3',
							txURL: 'https://dogechain.info/tx/57990c13b3cf01fc66e580ef96641c5492eeca0a6cf551879041bf64d273cbf3',
							confirmations: 21
						},
						{
							id: 35008,
							poolTypeID: 7,
							createDate: '2025-12-14T02:18:03.47',
							transactionDate: '2025-12-14T02:07:29',
							coinCode: 'DOGE',
							coinAmount: 29906.38899928455,
							fiatAmount: 4133.21,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DDBVP4297hMAXZBipGoB9joSD5yjvKwSjD',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DDBVP4297hMAXZBipGoB9joSD5yjvKwSjD',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'b543f0f94fc66dde0d396849fe885cf3ae1ada75263482d230a02c16fe174ea1',
							txURL: 'https://dogechain.info/tx/b543f0f94fc66dde0d396849fe885cf3ae1ada75263482d230a02c16fe174ea1',
							confirmations: 9
						},
						{
							id: 34950,
							poolTypeID: 7,
							createDate: '2025-12-13T02:14:32.32',
							transactionDate: '2025-12-13T02:07:28',
							coinCode: 'DOGE',
							coinAmount: 9971.0724048981,
							fiatAmount: 1374.36,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DML8psWFykxEq1mLwhJepXFyZY4tAeARB4',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DML8psWFykxEq1mLwhJepXFyZY4tAeARB4',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '21a66b731971402ab851862ec1672b842db32e4bf8be13f21c84ed37161a6b8d',
							txURL: 'https://dogechain.info/tx/21a66b731971402ab851862ec1672b842db32e4bf8be13f21c84ed37161a6b8d',
							confirmations: 20
						},
						{
							id: 34949,
							poolTypeID: 7,
							createDate: '2025-12-13T02:14:32.173',
							transactionDate: '2025-12-13T02:07:26',
							coinCode: 'LTC',
							coinAmount: 6.23761437415,
							fiatAmount: 510.33,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '9b7dc955ee90d9bfd4ce9d6849a063fbb965632bd78fc0e7705dea12786c0f13',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/9b7dc955ee90d9bfd4ce9d6849a063fbb965632bd78fc0e7705dea12786c0f13',
							confirmations: 11
						},
						{
							id: 34871,
							poolTypeID: 7,
							createDate: '2025-12-12T02:14:39.66',
							transactionDate: '2025-12-12T02:00:07',
							coinCode: 'DOGE',
							coinAmount: 9952.54612739,
							fiatAmount: 1402.06,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '4956ff284a1da618b2146f5288aca2a3ca0471838f60bdfe11d4e11ef45cb25e',
							txURL: 'https://dogechain.info/tx/4956ff284a1da618b2146f5288aca2a3ca0471838f60bdfe11d4e11ef45cb25e',
							confirmations: 7
						},
						{
							id: 34870,
							poolTypeID: 7,
							createDate: '2025-12-12T02:14:39.52',
							transactionDate: '2025-12-12T02:00:04',
							coinCode: 'LTC',
							coinAmount: 6.2625681682,
							fiatAmount: 521.82,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '10310957d84e36916c1fa0390e6f386e5049ede4a930e9751d0147e0c9ceed9c',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/10310957d84e36916c1fa0390e6f386e5049ede4a930e9751d0147e0c9ceed9c',
							confirmations: 7
						},
						{
							id: 34755,
							poolTypeID: 7,
							createDate: '2025-12-10T08:53:21.85',
							transactionDate: '2025-12-10T02:04:57',
							coinCode: 'DOGE',
							coinAmount: 9956.13688646455,
							fiatAmount: 1453.74,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DHJjrbh7R85uKZLwzUbLNtKfiQxXfmgGZJ',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DHJjrbh7R85uKZLwzUbLNtKfiQxXfmgGZJ',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '6e0aa9330a62f7a602c2732dbb8205adb13de0a3e97d0cc1134badc81a9fc4de',
							txURL: 'https://dogechain.info/tx/6e0aa9330a62f7a602c2732dbb8205adb13de0a3e97d0cc1134badc81a9fc4de',
							confirmations: 375
						},
						{
							id: 34754,
							poolTypeID: 7,
							createDate: '2025-12-10T08:53:19.963',
							transactionDate: '2025-12-10T02:04:55',
							coinCode: 'LTC',
							coinAmount: 6.2226278931,
							fiatAmount: 525.09,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'eb4f54c2e9d023546e9671c2bab73bc4b39f59d7d3a92b853c67ca5f848268e8',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/eb4f54c2e9d023546e9671c2bab73bc4b39f59d7d3a92b853c67ca5f848268e8',
							confirmations: 142
						},
						{
							id: 34672,
							poolTypeID: 7,
							createDate: '2025-12-09T02:04:45.727',
							transactionDate: '2025-12-09T02:00:57',
							coinCode: 'DOGE',
							coinAmount: 29874.412822151753,
							fiatAmount: 4188.84,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DCzq9q5NFk79P1kfLHXGmko339W7eUMf2U',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DCzq9q5NFk79P1kfLHXGmko339W7eUMf2U',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'c6dd21c366afbcf61749df9c810c12b99fec9dd5bff17b1c2e4d3cd3259acada',
							txURL: 'https://dogechain.info/tx/c6dd21c366afbcf61749df9c810c12b99fec9dd5bff17b1c2e4d3cd3259acada',
							confirmations: 18
						},
						{
							id: 34671,
							poolTypeID: 7,
							createDate: '2025-12-09T02:04:44.623',
							transactionDate: '2025-12-09T02:00:55',
							coinCode: 'LTC',
							coinAmount: 12.466696285,
							fiatAmount: 1041.03,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '22ae051af820bf861ca4eae75cfe63144c803dd0031e1e388d50f3668ac43ef3',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/22ae051af820bf861ca4eae75cfe63144c803dd0031e1e388d50f3668ac43ef3',
							confirmations: 8
						},
						{
							id: 34624,
							poolTypeID: 7,
							createDate: '2025-12-08T02:08:42.357',
							transactionDate: '2025-12-08T02:04:02',
							coinCode: 'DOGE',
							coinAmount: 9958.16888678765,
							fiatAmount: 1414.9,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'd767970ba0688758b7b56279a3610b49c98793cfceb9573d65a5ed5d8db19e5f',
							txURL: 'https://dogechain.info/tx/d767970ba0688758b7b56279a3610b49c98793cfceb9573d65a5ed5d8db19e5f',
							confirmations: 16
						},
						{
							id: 34559,
							poolTypeID: 7,
							createDate: '2025-12-07T02:14:18.033',
							transactionDate: '2025-12-07T02:07:25',
							coinCode: 'DOGE',
							coinAmount: 9969.5982093758,
							fiatAmount: 1395.39,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DKA8aKYe9CdVSD6JUUdCqfbshX9eZVpRUn',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DKA8aKYe9CdVSD6JUUdCqfbshX9eZVpRUn',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'bf022e10222d6d3edef93b0088078d4dc6af63b2b6544deef6d74da18a0d9bde',
							txURL: 'https://dogechain.info/tx/bf022e10222d6d3edef93b0088078d4dc6af63b2b6544deef6d74da18a0d9bde',
							confirmations: 18
						},
						{
							id: 34492,
							poolTypeID: 7,
							createDate: '2025-12-06T02:19:57.17',
							transactionDate: '2025-12-06T02:04:24',
							coinCode: 'DOGE',
							coinAmount: 9955.30708967765,
							fiatAmount: 1387.12,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D6kacmqPvzjHiAgeQmer4Wdf4Q9EgeoxSH',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D6kacmqPvzjHiAgeQmer4Wdf4Q9EgeoxSH',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '3d879432ed008db23c5187d0ca522f8025b0b6e05f954da9447a4abf618ba205',
							txURL: 'https://dogechain.info/tx/3d879432ed008db23c5187d0ca522f8025b0b6e05f954da9447a4abf618ba205',
							confirmations: 14
						},
						{
							id: 34344,
							poolTypeID: 7,
							createDate: '2025-12-04T02:11:33.127',
							transactionDate: '2025-12-04T02:05:06',
							coinCode: 'DOGE',
							coinAmount: 9962.0619734282,
							fiatAmount: 1489.47,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'daade77b7b75deb8f197e45a76fa930baedb60bc19c35278c170e7c4c3ada054',
							txURL: 'https://dogechain.info/tx/daade77b7b75deb8f197e45a76fa930baedb60bc19c35278c170e7c4c3ada054',
							confirmations: 12
						},
						{
							id: 34280,
							poolTypeID: 7,
							createDate: '2025-12-03T02:16:51.903',
							transactionDate: '2025-12-03T02:01:46',
							coinCode: 'DOGE',
							coinAmount: 9979.8473558472,
							fiatAmount: 1503.71,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D8YS9VFw7pYCBK3D9ejY1ndbxSFFfzDky5',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D8YS9VFw7pYCBK3D9ejY1ndbxSFFfzDky5',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '6bc42e27b4721c9471bcb9b5e161f48b1360d188a516beb9d7a5b8cff8d04729',
							txURL: 'https://dogechain.info/tx/6bc42e27b4721c9471bcb9b5e161f48b1360d188a516beb9d7a5b8cff8d04729',
							confirmations: 14
						},
						{
							id: 34213,
							poolTypeID: 7,
							createDate: '2025-12-02T02:22:13.02',
							transactionDate: '2025-12-02T02:07:28',
							coinCode: 'DOGE',
							coinAmount: 9951.0259857726,
							fiatAmount: 1349.5,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DKzQscUhcKGXA7ZV6Ymr7WqaEdoAFoGBTv',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DKzQscUhcKGXA7ZV6Ymr7WqaEdoAFoGBTv',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '154627c831cd76ec1fd5068029aec8005b5b74a83aa8728e36c57c48e48d504b',
							txURL: 'https://dogechain.info/tx/154627c831cd76ec1fd5068029aec8005b5b74a83aa8728e36c57c48e48d504b',
							confirmations: 10
						},
						{
							id: 34146,
							poolTypeID: 7,
							createDate: '2025-12-01T02:12:46.733',
							transactionDate: '2025-12-01T02:02:18',
							coinCode: 'DOGE',
							coinAmount: 9950.43008875,
							fiatAmount: 1364.15,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '8f20f79fbd33a1f5d5727c63df9557f41eeb2ecd3b1ddad3d36ccfcc30444cab',
							txURL: 'https://dogechain.info/tx/8f20f79fbd33a1f5d5727c63df9557f41eeb2ecd3b1ddad3d36ccfcc30444cab',
							confirmations: 20
						},
						{
							id: 34109,
							poolTypeID: 7,
							createDate: '2025-11-30T02:20:59.3',
							transactionDate: '2025-11-30T02:07:41',
							coinCode: 'DOGE',
							coinAmount: 9953.47372580145,
							fiatAmount: 1482.71,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DRFiUc9kBDVanwRRhJ5pUMMrrWdMvK2tCq',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DRFiUc9kBDVanwRRhJ5pUMMrrWdMvK2tCq',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '2520686fa38dea54fe49a17518a089f37c883406acadb577b41fc9bf2715229d',
							txURL: 'https://dogechain.info/tx/2520686fa38dea54fe49a17518a089f37c883406acadb577b41fc9bf2715229d',
							confirmations: 11
						},
						{
							id: 34108,
							poolTypeID: 7,
							createDate: '2025-11-30T02:20:59.217',
							transactionDate: '2025-11-30T02:07:39',
							coinCode: 'LTC',
							coinAmount: 6.2229968192,
							fiatAmount: 522.38,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '70c57942015de11a91bf3ad1901d823f9180f6ff93a83bd154304e7704f6a370',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/70c57942015de11a91bf3ad1901d823f9180f6ff93a83bd154304e7704f6a370',
							confirmations: 12
						},
						{
							id: 33953,
							poolTypeID: 7,
							createDate: '2025-11-28T02:09:45.133',
							transactionDate: '2025-11-28T02:07:22',
							coinCode: 'DOGE',
							coinAmount: 29879.2266004212,
							fiatAmount: 4495.47,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DF7WYuxd58D9YKpFnRAPij5xvytJ72Jkob',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DF7WYuxd58D9YKpFnRAPij5xvytJ72Jkob',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '527e70959f504fadbfc7e1b69af48d85cdd146abb37cfcb36d2c362d5725e12a',
							txURL: 'https://dogechain.info/tx/527e70959f504fadbfc7e1b69af48d85cdd146abb37cfcb36d2c362d5725e12a',
							confirmations: 17
						},
						{
							id: 33875,
							poolTypeID: 7,
							createDate: '2025-11-27T02:10:20.78',
							transactionDate: '2025-11-27T02:08:12',
							coinCode: 'DOGE',
							coinAmount: 9967.76979947525,
							fiatAmount: 1540.07,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'df6ae89b9455915c2a42959b0a2efe3e6d11e090448ded38854758d562414e6e',
							txURL: 'https://dogechain.info/tx/df6ae89b9455915c2a42959b0a2efe3e6d11e090448ded38854758d562414e6e',
							confirmations: 14
						},
						{
							id: 33755,
							poolTypeID: 7,
							createDate: '2025-11-25T02:20:57.493',
							transactionDate: '2025-11-25T02:07:13',
							coinCode: 'DOGE',
							coinAmount: 9909.7892832708,
							fiatAmount: 1492.46,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D9aeQwE92M5dmgghprnjxJESsodtptqkEp',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D9aeQwE92M5dmgghprnjxJESsodtptqkEp',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'a40b3e89441e7e34e93fd7ffa143eeabdb6576ff4877eeb5fb63c0e9e8eff5ca',
							txURL: 'https://dogechain.info/tx/a40b3e89441e7e34e93fd7ffa143eeabdb6576ff4877eeb5fb63c0e9e8eff5ca',
							confirmations: 10
						},
						{
							id: 33754,
							poolTypeID: 7,
							createDate: '2025-11-25T02:20:56.92',
							transactionDate: '2025-11-25T02:07:10',
							coinCode: 'LTC',
							coinAmount: 6.1972073658,
							fiatAmount: 522.82,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '44edb948485bbb9fbb0cc494e830fd26e3849a440dab03478f0921a91059a76b',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/44edb948485bbb9fbb0cc494e830fd26e3849a440dab03478f0921a91059a76b',
							confirmations: 7
						},
						{
							id: 33584,
							poolTypeID: 7,
							createDate: '2025-11-22T02:12:39.157',
							transactionDate: '2025-11-22T02:06:06',
							coinCode: 'DOGE',
							coinAmount: 19805.5658218176,
							fiatAmount: 2760.59,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DGwaZeJEBiTHcAd1FDNvR1sbuvYyzrpwBY',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DGwaZeJEBiTHcAd1FDNvR1sbuvYyzrpwBY',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '2420c6f305665d9c21664a4d6d39cc346c8cfeb469aae2f8d618c764cbff0cd3',
							txURL: 'https://dogechain.info/tx/2420c6f305665d9c21664a4d6d39cc346c8cfeb469aae2f8d618c764cbff0cd3',
							confirmations: 15
						},
						{
							id: 33583,
							poolTypeID: 7,
							createDate: '2025-11-22T02:12:38.893',
							transactionDate: '2025-11-22T02:06:04',
							coinCode: 'LTC',
							coinAmount: 6.1924170924,
							fiatAmount: 514.12,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '8db2096991fef6e88810a1bfc6a36d4f6d59139730f8fde02136392ffbeda9e4',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/8db2096991fef6e88810a1bfc6a36d4f6d59139730f8fde02136392ffbeda9e4',
							confirmations: 9
						},
						{
							id: 33398,
							poolTypeID: 7,
							createDate: '2025-11-20T02:08:18.07',
							transactionDate: '2025-11-20T02:01:18',
							coinCode: 'DOGE',
							coinAmount: 9916.8554297439,
							fiatAmount: 1561.06,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '334baeed5d98d265b2e3d3f52c60f2b263f7805d5783502c65fe8b0fd11a4369',
							txURL: 'https://dogechain.info/tx/334baeed5d98d265b2e3d3f52c60f2b263f7805d5783502c65fe8b0fd11a4369',
							confirmations: 18
						},
						{
							id: 33293,
							poolTypeID: 7,
							createDate: '2025-11-18T02:05:46.607',
							transactionDate: '2025-11-18T02:02:00',
							coinCode: 'DOGE',
							coinAmount: 29714.6775978756,
							fiatAmount: 4536.34,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D9HRG4udahsyo31Zs8EsBCj1CrbFgo4Tef',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D9HRG4udahsyo31Zs8EsBCj1CrbFgo4Tef',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '003b32a4e41770733b9086a94ab039fc8ee9311c9f0c21788189f3c3e70306e2',
							txURL: 'https://dogechain.info/tx/003b32a4e41770733b9086a94ab039fc8ee9311c9f0c21788189f3c3e70306e2',
							confirmations: 17
						},
						{
							id: 33292,
							poolTypeID: 7,
							createDate: '2025-11-18T02:05:46.47',
							transactionDate: '2025-11-18T02:01:58',
							coinCode: 'LTC',
							coinAmount: 6.1904936412,
							fiatAmount: 585.64,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '136692b875b704b004d90e3f09d4650622b35a3b1ae494064951c5e80e6c8ff9',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/136692b875b704b004d90e3f09d4650622b35a3b1ae494064951c5e80e6c8ff9',
							confirmations: 12
						},
						{
							id: 33196,
							poolTypeID: 7,
							createDate: '2025-11-16T02:11:03.147',
							transactionDate: '2025-11-16T02:00:14',
							coinCode: 'DOGE',
							coinAmount: 29728.4178908376,
							fiatAmount: 4817.98,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D5uZsMWt984uLkZV7gXzfdTBNFVyoU1EQi',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D5uZsMWt984uLkZV7gXzfdTBNFVyoU1EQi',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '0cd157865a85ed4390ab5f5f7ba64b0e1580c17a1d4d1286e475b3e1bf36b0b7',
							txURL: 'https://dogechain.info/tx/0cd157865a85ed4390ab5f5f7ba64b0e1580c17a1d4d1286e475b3e1bf36b0b7',
							confirmations: 17
						},
						{
							id: 33140,
							poolTypeID: 7,
							createDate: '2025-11-15T02:10:19.02',
							transactionDate: '2025-11-15T02:09:03',
							coinCode: 'DOGE',
							coinAmount: 29753.9574575166,
							fiatAmount: 4836.02,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '93737cd1ecfbca02c968bd58d6412b423270487fc24f8a928ecbfd5c476d0e09',
							txURL: 'https://dogechain.info/tx/93737cd1ecfbca02c968bd58d6412b423270487fc24f8a928ecbfd5c476d0e09',
							confirmations: 16
						},
						{
							id: 33139,
							poolTypeID: 7,
							createDate: '2025-11-15T02:10:18.867',
							transactionDate: '2025-11-15T02:09:02',
							coinCode: 'LTC',
							coinAmount: 12.4009100325,
							fiatAmount: 1281.27,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'baa281f9e4e34b08c7ed9aff3e305b909d8563568a3ef3228f94f0878b5a3cf5',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/baa281f9e4e34b08c7ed9aff3e305b909d8563568a3ef3228f94f0878b5a3cf5',
							confirmations: 7
						},
						{
							id: 33055,
							poolTypeID: 7,
							createDate: '2025-11-14T00:14:59.287',
							transactionDate: '2025-11-14T00:00:02',
							coinCode: 'DOGE',
							coinAmount: 9900.4820127444,
							fiatAmount: 1600.99,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DSkcsMB4VY47D4RvCZ73Evkdz1kcekEfLK',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DSkcsMB4VY47D4RvCZ73Evkdz1kcekEfLK',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '7ea9f3d09758bb6e6f9947024462db46d4258e556050da6ec07cb0345d70609e',
							txURL: 'https://dogechain.info/tx/7ea9f3d09758bb6e6f9947024462db46d4258e556050da6ec07cb0345d70609e',
							confirmations: 15
						},
						{
							id: 32989,
							poolTypeID: 7,
							createDate: '2025-11-13T00:14:35.943',
							transactionDate: '2025-11-13T00:05:20',
							coinCode: 'DOGE',
							coinAmount: 19852.3930235796,
							fiatAmount: 3433.88,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DGw8JmpbZ4LBFKXjeSBcXguQxwsqFXwNpY',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,DGw8JmpbZ4LBFKXjeSBcXguQxwsqFXwNpY',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '7ae54faaf54de84afa0d00ae911bef46e30f67aa9718799c7fe311beb75d87ec',
							txURL: 'https://dogechain.info/tx/7ae54faaf54de84afa0d00ae911bef46e30f67aa9718799c7fe311beb75d87ec',
							confirmations: 7
						},
						{
							id: 32988,
							poolTypeID: 7,
							createDate: '2025-11-13T00:14:35.81',
							transactionDate: '2025-11-13T00:05:18',
							coinCode: 'LTC',
							coinAmount: 6.2011322604,
							fiatAmount: 612.41,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'fd4f939cc3d7c5b8e5a9a87e6bedb5ab32c2a95ecb9e58674ee5378bd258f43e',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/fd4f939cc3d7c5b8e5a9a87e6bedb5ab32c2a95ecb9e58674ee5378bd258f43e',
							confirmations: 10
						},
						{
							id: 32832,
							poolTypeID: 7,
							createDate: '2025-11-10T04:01:05.437',
							transactionDate: '2025-11-10T03:54:28',
							coinCode: 'DOGE',
							coinAmount: 9916.0138913715,
							fiatAmount: 1781.8859,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '4edf996065a64f775de68e52c17ea22c11a614a04220ca7521a6ea96e9f212d6',
							txURL: 'https://dogechain.info/tx/4edf996065a64f775de68e52c17ea22c11a614a04220ca7521a6ea96e9f212d6',
							confirmations: 15
						},
						{
							id: 32831,
							poolTypeID: 7,
							createDate: '2025-11-10T04:01:05.29',
							transactionDate: '2025-11-10T03:53:53',
							coinCode: 'LTC',
							coinAmount: 6.1922069946,
							fiatAmount: 660.7937,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '8ddd11173b315f19c4fb484f54c567d489ca2bda6d06306797a13d47bfeffd9b',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/8ddd11173b315f19c4fb484f54c567d489ca2bda6d06306797a13d47bfeffd9b',
							confirmations: 14
						},
						{
							id: 32712,
							poolTypeID: 7,
							createDate: '2025-11-08T16:18:37.34',
							transactionDate: '2025-11-08T16:07:36',
							coinCode: 'DOGE',
							coinAmount: 9925.8799912668,
							fiatAmount: 1731.1782,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D8F1SkyN36FDpW5h5ZUmjGapYN6sA2B4eV',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R,D8F1SkyN36FDpW5h5ZUmjGapYN6sA2B4eV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '9129a67fe24ac22d0018450af43fdc59eaea3a31a71bc5245f28dafb94465584',
							txURL: 'https://dogechain.info/tx/9129a67fe24ac22d0018450af43fdc59eaea3a31a71bc5245f28dafb94465584',
							confirmations: 7
						},
						{
							id: 32711,
							poolTypeID: 7,
							createDate: '2025-11-08T16:18:37.307',
							transactionDate: '2025-11-08T16:06:08',
							coinCode: 'LTC',
							coinAmount: 6.2532871236,
							fiatAmount: 626.8135,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'dc8355343469c645744a78d3678d0ca58500716a2539ae00eaf4ee9d90b7a2db',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/dc8355343469c645744a78d3678d0ca58500716a2539ae00eaf4ee9d90b7a2db',
							confirmations: 8
						},
						{
							id: 32648,
							poolTypeID: 7,
							createDate: '2025-11-07T12:24:48.49',
							transactionDate: '2025-11-07T12:19:34',
							coinCode: 'DOGE',
							coinAmount: 168429.53210560282,
							fiatAmount: 29651.013,
							fromWallet: 'DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							fromWalletURL: 'https://dogechain.info/address/DQyfNhuqN9mseL9YmgW8Sh7GNDjUn6oC1R',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '3a8a9f325cebd7260becaf1d9242a2dcee277b8bba9edb884945a2ff4693235d',
							txURL: 'https://dogechain.info/tx/3a8a9f325cebd7260becaf1d9242a2dcee277b8bba9edb884945a2ff4693235d',
							confirmations: 19
						},
						{
							id: 32647,
							poolTypeID: 7,
							createDate: '2025-11-07T12:09:09.343',
							transactionDate: '2025-11-07T12:05:26',
							coinCode: 'LTC',
							coinAmount: 37.2047368769,
							fiatAmount: 3805.8287,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63,ltc1qsc4ngruw75kh8a4z8zwwafk3yg44tcs376jejq',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63,ltc1qsc4ngruw75kh8a4z8zwwafk3yg44tcs376jejq',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '5814d7a3302543d1befd2a1d7898494ea39edcd36ea2604e9a577d703a0e1da0',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/5814d7a3302543d1befd2a1d7898494ea39edcd36ea2604e9a577d703a0e1da0',
							confirmations: 9
						},
						{
							id: 32646,
							poolTypeID: 7,
							createDate: '2025-11-07T07:17:08.14',
							transactionDate: '2025-11-07T02:07:36',
							coinCode: 'LTC',
							coinAmount: 6.1880117805,
							fiatAmount: 553.5898,
							fromWallet: 'LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/LdTHmBNQewwFpGEGdFf3rRWywvTBYNTH63',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '205597d9ad91e3879e5fb5d0df35b7836345a6441b5eab8dfcddf0a869856efc',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/205597d9ad91e3879e5fb5d0df35b7836345a6441b5eab8dfcddf0a869856efc',
							confirmations: 8
						},
						{
							id: 31547,
							poolTypeID: 3,
							createDate: '2025-10-22T01:05:46.89',
							transactionDate: '2025-10-21T21:01:12',
							coinCode: 'LTC',
							coinAmount: 2.3664216,
							fiatAmount: 217.8217,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '54b4d9278f3300ed49631d55bf4875412af03086d77ea0a16851fbf66d816c30',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/54b4d9278f3300ed49631d55bf4875412af03086d77ea0a16851fbf66d816c30',
							confirmations: 12
						},
						{
							id: 31536,
							poolTypeID: 3,
							createDate: '2025-10-22T00:49:32.297',
							transactionDate: '2025-10-21T21:01:19',
							coinCode: 'DOGE',
							coinAmount: 8313.2390808,
							fiatAmount: 1605.5157,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'cb86152e6b0d2c6ba681eff9622eb556a3bd29d04009b2fa7fddd41c50e01ceb',
							txURL: 'https://dogechain.info/tx/cb86152e6b0d2c6ba681eff9622eb556a3bd29d04009b2fa7fddd41c50e01ceb',
							confirmations: 22
						},
						{
							id: 31470,
							poolTypeID: 3,
							createDate: '2025-10-20T23:53:23.97',
							transactionDate: '2025-10-20T21:00:22',
							coinCode: 'LTC',
							coinAmount: 3.17359558,
							fiatAmount: 295.0901,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '545a24f59f0bf8f784ddff2657665731bd0588024bd4f3f64ba19a8aabbccd67',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/545a24f59f0bf8f784ddff2657665731bd0588024bd4f3f64ba19a8aabbccd67',
							confirmations: 12
						},
						{
							id: 31458,
							poolTypeID: 3,
							createDate: '2025-10-20T23:37:07.27',
							transactionDate: '2025-10-20T21:00:31',
							coinCode: 'DOGE',
							coinAmount: 11155.1884637,
							fiatAmount: 2207.4965,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '3038be326aa7dd39f1b47867090de59bc476afb2ec6f45de3c334f64fe90224a',
							txURL: 'https://dogechain.info/tx/3038be326aa7dd39f1b47867090de59bc476afb2ec6f45de3c334f64fe90224a',
							confirmations: 29
						},
						{
							id: 31405,
							poolTypeID: 3,
							createDate: '2025-10-20T00:51:21.57',
							transactionDate: '2025-10-19T21:00:42',
							coinCode: 'DOGE',
							coinAmount: 10912.83670916,
							fiatAmount: 2108.4646,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '2603212a08f9c52bb698d025c68cb385edb948d880ebae7c346c0a98c0a520a8',
							txURL: 'https://dogechain.info/tx/2603212a08f9c52bb698d025c68cb385edb948d880ebae7c346c0a98c0a520a8',
							confirmations: 26
						},
						{
							id: 31404,
							poolTypeID: 3,
							createDate: '2025-10-20T00:51:21.547',
							transactionDate: '2025-10-19T21:00:32',
							coinCode: 'LTC',
							coinAmount: 3.17602931,
							fiatAmount: 294.101,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '45c4b84bcbbbb3f0b65ff7f47af93a7eb3d445009268729588ce640eecd09c13',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/45c4b84bcbbbb3f0b65ff7f47af93a7eb3d445009268729588ce640eecd09c13',
							confirmations: 12
						},
						{
							id: 31339,
							poolTypeID: 3,
							createDate: '2025-10-19T00:43:18.133',
							transactionDate: '2025-10-18T21:00:51',
							coinCode: 'DOGE',
							coinAmount: 11043.09825798,
							fiatAmount: 2070.3417,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '6eb94b0b491a4f2e102ecf57068a3b90d3d761d74cfd431bd0b52e4e5445449f',
							txURL: 'https://dogechain.info/tx/6eb94b0b491a4f2e102ecf57068a3b90d3d761d74cfd431bd0b52e4e5445449f',
							confirmations: 24
						},
						{
							id: 31338,
							poolTypeID: 3,
							createDate: '2025-10-19T00:43:18.11',
							transactionDate: '2025-10-18T21:00:43',
							coinCode: 'LTC',
							coinAmount: 3.11687786,
							fiatAmount: 282.1793,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '9a651dd08c8dd0ed0b104bc45da4d978d39690f856bd01c66f39c3510ef18e5b',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/9a651dd08c8dd0ed0b104bc45da4d978d39690f856bd01c66f39c3510ef18e5b',
							confirmations: 7
						},
						{
							id: 31255,
							poolTypeID: 3,
							createDate: '2025-10-18T00:50:56.557',
							transactionDate: '2025-10-17T21:01:04',
							coinCode: 'DOGE',
							coinAmount: 11322.16376358,
							fiatAmount: 2104.7193,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '5962bad5fc5efca31f4945d6a646f397450fdde151826ac278681c2a28f1aa80',
							txURL: 'https://dogechain.info/tx/5962bad5fc5efca31f4945d6a646f397450fdde151826ac278681c2a28f1aa80',
							confirmations: 31
						},
						{
							id: 31254,
							poolTypeID: 3,
							createDate: '2025-10-18T00:50:56.527',
							transactionDate: '2025-10-17T21:00:54',
							coinCode: 'LTC',
							coinAmount: 3.08253846,
							fiatAmount: 278.0709,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '7acda4dee037a76e1ca2c6232c6f60340c85ca9a7f6ad97ef01023afa74f1f1d',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/7acda4dee037a76e1ca2c6232c6f60340c85ca9a7f6ad97ef01023afa74f1f1d',
							confirmations: 15
						},
						{
							id: 31183,
							poolTypeID: 3,
							createDate: '2025-10-16T23:53:40.753',
							transactionDate: '2025-10-16T21:01:05',
							coinCode: 'LTC',
							coinAmount: 3.08629345,
							fiatAmount: 283.318,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '78ce32180f50f112c6cfe5a3d2f25743c9699ae8097a9b73f8473f534b345e1f',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/78ce32180f50f112c6cfe5a3d2f25743c9699ae8097a9b73f8473f534b345e1f',
							confirmations: 11
						},
						{
							id: 31170,
							poolTypeID: 3,
							createDate: '2025-10-16T23:21:50.837',
							transactionDate: '2025-10-16T21:01:14',
							coinCode: 'DOGE',
							coinAmount: 11231.02186455,
							fiatAmount: 2122.0862,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '4e305683ece8d7c1a6fdf3773c1de73df58fffae02bc1a2b262dce6d62f1f74c',
							txURL: 'https://dogechain.info/tx/4e305683ece8d7c1a6fdf3773c1de73df58fffae02bc1a2b262dce6d62f1f74c',
							confirmations: 21
						},
						{
							id: 31104,
							poolTypeID: 3,
							createDate: '2025-10-16T00:34:48.777',
							transactionDate: '2025-10-15T21:00:23',
							coinCode: 'DOGE',
							coinAmount: 13072.72434026,
							fiatAmount: 2564.0871,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '4ce204118d9cc4767e8f7999a5ec41bdd87fff106235be3e3aae9878c389b662',
							txURL: 'https://dogechain.info/tx/4ce204118d9cc4767e8f7999a5ec41bdd87fff106235be3e3aae9878c389b662',
							confirmations: 28
						},
						{
							id: 31103,
							poolTypeID: 3,
							createDate: '2025-10-16T00:34:48.753',
							transactionDate: '2025-10-15T21:00:16',
							coinCode: 'LTC',
							coinAmount: 3.08755889,
							fiatAmount: 294.2909,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '1b43f6e848a73dfdae6d8f15e2526c1ed8ce283bb7614c53b3a091432a5e680b',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/1b43f6e848a73dfdae6d8f15e2526c1ed8ce283bb7614c53b3a091432a5e680b',
							confirmations: 15
						},
						{
							id: 31029,
							poolTypeID: 3,
							createDate: '2025-10-15T01:03:34.393',
							transactionDate: '2025-10-14T21:00:29',
							coinCode: 'LTC',
							coinAmount: 3.1810966,
							fiatAmount: 306.657,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '17d7a3914f9a4e3dc362a9a9f34ed4c6bc33f2a07f5f8b828a745d8f0dc28345',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/17d7a3914f9a4e3dc362a9a9f34ed4c6bc33f2a07f5f8b828a745d8f0dc28345',
							confirmations: 11
						},
						{
							id: 31021,
							poolTypeID: 3,
							createDate: '2025-10-15T00:47:42.43',
							transactionDate: '2025-10-14T21:00:36',
							coinCode: 'DOGE',
							coinAmount: 10685.3034794,
							fiatAmount: 2162.5366,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '7807cd1ca132f61273bcdb874472bf5c98ee4948093b0d4d6501a89939128988',
							txURL: 'https://dogechain.info/tx/7807cd1ca132f61273bcdb874472bf5c98ee4948093b0d4d6501a89939128988',
							confirmations: 23
						},
						{
							id: 30968,
							poolTypeID: 3,
							createDate: '2025-10-14T00:33:43.317',
							transactionDate: '2025-10-13T21:00:49',
							coinCode: 'DOGE',
							coinAmount: 10755.24929787,
							fiatAmount: 2278.976,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'b7daf258784ae2fa9eac1c7f737aff6901140998a66d06d1845b4b138c2fdfce',
							txURL: 'https://dogechain.info/tx/b7daf258784ae2fa9eac1c7f737aff6901140998a66d06d1845b4b138c2fdfce',
							confirmations: 27
						},
						{
							id: 30967,
							poolTypeID: 3,
							createDate: '2025-10-14T00:33:43.3',
							transactionDate: '2025-10-13T21:00:35',
							coinCode: 'LTC',
							coinAmount: 3.18108527,
							fiatAmount: 315.0405,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '63c7cdef6018e6d9fabf8f64e91aa2a4f9f5d0d0d634232c18c071e2295e40e0',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/63c7cdef6018e6d9fabf8f64e91aa2a4f9f5d0d0d634232c18c071e2295e40e0',
							confirmations: 12
						},
						{
							id: 30896,
							poolTypeID: 3,
							createDate: '2025-10-13T00:31:47.463',
							transactionDate: '2025-10-12T21:00:54',
							coinCode: 'DOGE',
							coinAmount: 11144.21994835,
							fiatAmount: 2299.5019,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '29382465a7eeacd918baf3d6aacd00295754ec4842cd1dca2bdcef8358fd8390',
							txURL: 'https://dogechain.info/tx/29382465a7eeacd918baf3d6aacd00295754ec4842cd1dca2bdcef8358fd8390',
							confirmations: 22
						},
						{
							id: 30895,
							poolTypeID: 3,
							createDate: '2025-10-13T00:31:47.437',
							transactionDate: '2025-10-12T21:00:47',
							coinCode: 'LTC',
							coinAmount: 3.17952067,
							fiatAmount: 312.3005,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'fd3f319328f7301a2c6f039435a2c999c86ce6d0739314299642c6683fbbbdc5',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/fd3f319328f7301a2c6f039435a2c999c86ce6d0739314299642c6683fbbbdc5',
							confirmations: 9
						},
						{
							id: 30832,
							poolTypeID: 3,
							createDate: '2025-10-12T00:23:54.14',
							transactionDate: '2025-10-11T21:01:00',
							coinCode: 'LTC',
							coinAmount: 3.25391403,
							fiatAmount: 299.7471,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '24c973223f0702c4bf9635092bad88287b217f31fd28fec76733fb8a23a056ed',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/24c973223f0702c4bf9635092bad88287b217f31fd28fec76733fb8a23a056ed',
							confirmations: 15
						},
						{
							id: 30810,
							poolTypeID: 3,
							createDate: '2025-10-12T00:08:04.34',
							transactionDate: '2025-10-11T21:01:07',
							coinCode: 'DOGE',
							coinAmount: 11043.78421782,
							fiatAmount: 2012.1431,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '2fd00edf2558a9ff581d0bbcc8a89220bf064b4f2075d625d92c13656917578d',
							txURL: 'https://dogechain.info/tx/2fd00edf2558a9ff581d0bbcc8a89220bf064b4f2075d625d92c13656917578d',
							confirmations: 22
						},
						{
							id: 30755,
							poolTypeID: 3,
							createDate: '2025-10-11T01:06:06.88',
							transactionDate: '2025-10-10T21:00:19',
							coinCode: 'DOGE',
							coinAmount: 11175.71563665,
							fiatAmount: 2127.9428,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'ac382c95545398625e285bcc4e18b31346aac10e743d2fdb4dab051432b3cf4d',
							txURL: 'https://dogechain.info/tx/ac382c95545398625e285bcc4e18b31346aac10e743d2fdb4dab051432b3cf4d',
							confirmations: 25
						},
						{
							id: 30754,
							poolTypeID: 3,
							createDate: '2025-10-11T01:06:06.86',
							transactionDate: '2025-10-10T21:00:12',
							coinCode: 'LTC',
							coinAmount: 3.27637515,
							fiatAmount: 311.9311,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'e9b9fc311e2cbbee96d3b5f630e1703e2536b32e9818bf6e2be3838c5de3e0a2',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/e9b9fc311e2cbbee96d3b5f630e1703e2536b32e9818bf6e2be3838c5de3e0a2',
							confirmations: 9
						},
						{
							id: 30671,
							poolTypeID: 3,
							createDate: '2025-10-10T00:27:25.463',
							transactionDate: '2025-10-09T21:00:23',
							coinCode: 'LTC',
							coinAmount: 3.29013018,
							fiatAmount: 418.8429,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '4994697462dd2a21fd90fed7551ab16da3ed5b63552fa6fdc3f38428e0daf7c7',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/4994697462dd2a21fd90fed7551ab16da3ed5b63552fa6fdc3f38428e0daf7c7',
							confirmations: 7
						},
						{
							id: 30656,
							poolTypeID: 3,
							createDate: '2025-10-10T00:11:08.433',
							transactionDate: '2025-10-09T21:00:34',
							coinCode: 'DOGE',
							coinAmount: 11216.05378362,
							fiatAmount: 2778.9764,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '160c9981a7e47954ab3fc836e581eaf29ac674e34afac121ff08ad249a1d9a81',
							txURL: 'https://dogechain.info/tx/160c9981a7e47954ab3fc836e581eaf29ac674e34afac121ff08ad249a1d9a81',
							confirmations: 15
						},
						{
							id: 30589,
							poolTypeID: 3,
							createDate: '2025-10-09T00:34:40.047',
							transactionDate: '2025-10-08T21:00:45',
							coinCode: 'DOGE',
							coinAmount: 12180.0725625,
							fiatAmount: 3057.863,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '62d55773fd56127fa325e2243a488ad0024e52b70d68889c5af241a9ce9ea400',
							txURL: 'https://dogechain.info/tx/62d55773fd56127fa325e2243a488ad0024e52b70d68889c5af241a9ce9ea400',
							confirmations: 15
						},
						{
							id: 30588,
							poolTypeID: 3,
							createDate: '2025-10-09T00:34:40.01',
							transactionDate: '2025-10-08T21:00:36',
							coinCode: 'LTC',
							coinAmount: 3.24801935,
							fiatAmount: 382.8123,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '72e0b7999b56fa85dd83d25ca0b913e17cccb20068813143bbcf7b5716fda61a',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/72e0b7999b56fa85dd83d25ca0b913e17cccb20068813143bbcf7b5716fda61a',
							confirmations: 7
						},
						{
							id: 30542,
							poolTypeID: 3,
							createDate: '2025-10-08T00:12:10.03',
							transactionDate: '2025-10-07T21:00:55',
							coinCode: 'DOGE',
							coinAmount: 12128.62792033,
							fiatAmount: 3009.0161,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '227ae24115625934d9c920c983bd4675d3849e4fcd8fb45bdf46c41917c117c9',
							txURL: 'https://dogechain.info/tx/227ae24115625934d9c920c983bd4675d3849e4fcd8fb45bdf46c41917c117c9',
							confirmations: 28
						},
						{
							id: 30541,
							poolTypeID: 3,
							createDate: '2025-10-08T00:12:09.987',
							transactionDate: '2025-10-07T21:00:48',
							coinCode: 'LTC',
							coinAmount: 3.33478909,
							fiatAmount: 390.5253,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'ad4704711cf4bc7061fab859f3bca2d5eb3c87dfe1b3e766a7d6ab3e32a25fb9',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/ad4704711cf4bc7061fab859f3bca2d5eb3c87dfe1b3e766a7d6ab3e32a25fb9',
							confirmations: 13
						},
						{
							id: 30475,
							poolTypeID: 3,
							createDate: '2025-10-07T00:18:12.973',
							transactionDate: '2025-10-06T21:01:11',
							coinCode: 'DOGE',
							coinAmount: 11418.40093245,
							fiatAmount: 3015.9638,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '01383e3be0d20b08412555ffd4d54b7e791a6153796f9fa3cc48b53cb7bb3e3d',
							txURL: 'https://dogechain.info/tx/01383e3be0d20b08412555ffd4d54b7e791a6153796f9fa3cc48b53cb7bb3e3d',
							confirmations: 33
						},
						{
							id: 30474,
							poolTypeID: 3,
							createDate: '2025-10-07T00:18:12.953',
							transactionDate: '2025-10-06T21:01:02',
							coinCode: 'LTC',
							coinAmount: 3.34360203,
							fiatAmount: 394.453,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '6f881a352586d029145ff1f68f7aecf6b3485e6e57d832398acd79ac22ef90cf',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/6f881a352586d029145ff1f68f7aecf6b3485e6e57d832398acd79ac22ef90cf',
							confirmations: 10
						},
						{
							id: 30406,
							poolTypeID: 3,
							createDate: '2025-10-06T01:09:06.653',
							transactionDate: '2025-10-05T21:00:13',
							coinCode: 'LTC',
							coinAmount: 3.34832338,
							fiatAmount: 396.1874,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'f078a92e3806f4a8c074012517153b33ad1abe847fbc97152d75509a945d7035',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/f078a92e3806f4a8c074012517153b33ad1abe847fbc97152d75509a945d7035',
							confirmations: 18
						},
						{
							id: 30389,
							poolTypeID: 3,
							createDate: '2025-10-06T00:52:15.443',
							transactionDate: '2025-10-05T21:00:24',
							coinCode: 'DOGE',
							coinAmount: 11625.37877536,
							fiatAmount: 2927.5265,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '7cd39600cb451c741c82222b5ad01d15e438ade13a6cca027836479ee03d554b',
							txURL: 'https://dogechain.info/tx/7cd39600cb451c741c82222b5ad01d15e438ade13a6cca027836479ee03d554b',
							confirmations: 23
						},
						{
							id: 30319,
							poolTypeID: 3,
							createDate: '2025-10-05T00:40:38.25',
							transactionDate: '2025-10-04T21:00:24',
							coinCode: 'LTC',
							coinAmount: 3.27943976,
							fiatAmount: 396.1685,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'cdbd342a59fe9483af6c3ab6fc5a1d423d8e2c3d4b9f5c29ef689beff3f0b598',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/cdbd342a59fe9483af6c3ab6fc5a1d423d8e2c3d4b9f5c29ef689beff3f0b598',
							confirmations: 7
						},
						{
							id: 30311,
							poolTypeID: 3,
							createDate: '2025-10-05T00:24:46.583',
							transactionDate: '2025-10-04T21:00:31',
							coinCode: 'DOGE',
							coinAmount: 10802.47456944,
							fiatAmount: 2695.9132,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '49e181d7859f5ecdeac560a3e2c2eeb73826b5b73e7ce1886e772f2e92bbde66',
							txURL: 'https://dogechain.info/tx/49e181d7859f5ecdeac560a3e2c2eeb73826b5b73e7ce1886e772f2e92bbde66',
							confirmations: 15
						},
						{
							id: 30260,
							poolTypeID: 3,
							createDate: '2025-10-04T00:17:55.73',
							transactionDate: '2025-10-03T21:00:35',
							coinCode: 'LTC',
							coinAmount: 3.26088529,
							fiatAmount: 388.7909,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'e15a194896ee62e4f613d14627b45e1bc7c6975a066e0248f7aa0bf0a8c36d0f',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/e15a194896ee62e4f613d14627b45e1bc7c6975a066e0248f7aa0bf0a8c36d0f',
							confirmations: 8
						},
						{
							id: 30226,
							poolTypeID: 3,
							createDate: '2025-10-04T00:01:38.85',
							transactionDate: '2025-10-03T21:00:41',
							coinCode: 'DOGE',
							coinAmount: 11237.01070934,
							fiatAmount: 2862.7842,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '63c24f4138d196e920446e01cba06ed119f56c4245b0580a86e94b967b878b3c',
							txURL: 'https://dogechain.info/tx/63c24f4138d196e920446e01cba06ed119f56c4245b0580a86e94b967b878b3c',
							confirmations: 11
						},
						{
							id: 30160,
							poolTypeID: 3,
							createDate: '2025-10-03T00:27:17.637',
							transactionDate: '2025-10-02T21:00:47',
							coinCode: 'LTC',
							coinAmount: 3.25014956,
							fiatAmount: 383.8418,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'ad7a21710d99543b5b098f8bc7305d9c344d0c6ec7c5d779e502115e15aa990c',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/ad7a21710d99543b5b098f8bc7305d9c344d0c6ec7c5d779e502115e15aa990c',
							confirmations: 9
						},
						{
							id: 30150,
							poolTypeID: 3,
							createDate: '2025-10-03T00:11:20.817',
							transactionDate: '2025-10-02T21:00:55',
							coinCode: 'DOGE',
							coinAmount: 11872.79634268,
							fiatAmount: 3073.2539,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'f6b5fbfbf2169ccc7cfdd6f500e219a7a73abb490f96a70e9da780048884ffed',
							txURL: 'https://dogechain.info/tx/f6b5fbfbf2169ccc7cfdd6f500e219a7a73abb490f96a70e9da780048884ffed',
							confirmations: 11
						},
						{
							id: 30104,
							poolTypeID: 3,
							createDate: '2025-10-02T03:11:11.11',
							transactionDate: '2025-10-01T21:01:08',
							coinCode: 'DOGE',
							coinAmount: 11908.34886384,
							fiatAmount: 2952.1521,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'fd5b2e29ef8bc0f7058b4467937a27af654107c5e0c9b1f7dceece8e368f7757',
							txURL: 'https://dogechain.info/tx/fd5b2e29ef8bc0f7058b4467937a27af654107c5e0c9b1f7dceece8e368f7757',
							confirmations: 16
						},
						{
							id: 30103,
							poolTypeID: 3,
							createDate: '2025-10-02T03:11:11.093',
							transactionDate: '2025-10-01T21:00:57',
							coinCode: 'LTC',
							coinAmount: 3.29506056,
							fiatAmount: 391.0437,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'eae0728054e1d674496efe3a544121bdd9b1c05d580cdb7e2f9970867a963f01',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/eae0728054e1d674496efe3a544121bdd9b1c05d580cdb7e2f9970867a963f01',
							confirmations: 10
						},
						{
							id: 30012,
							poolTypeID: 3,
							createDate: '2025-10-01T00:53:02.827',
							transactionDate: '2025-09-30T21:01:10',
							coinCode: 'LTC',
							coinAmount: 3.38798932,
							fiatAmount: 359.314,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'a4eb02f510dce293cb4e89aa5cfe9c084429b8c78af0d12acf9ae6d6ffb3a6a2',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/a4eb02f510dce293cb4e89aa5cfe9c084429b8c78af0d12acf9ae6d6ffb3a6a2',
							confirmations: 14
						},
						{
							id: 29996,
							poolTypeID: 3,
							createDate: '2025-10-01T00:36:23.97',
							transactionDate: '2025-09-30T21:01:19',
							coinCode: 'DOGE',
							coinAmount: 10289.32356484,
							fiatAmount: 2382.4484,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '78d4aa8b47c451eaee0f3c9033cf55fa84c2e3f5a8671415226cee04b02db924',
							txURL: 'https://dogechain.info/tx/78d4aa8b47c451eaee0f3c9033cf55fa84c2e3f5a8671415226cee04b02db924',
							confirmations: 16
						},
						{
							id: 29953,
							poolTypeID: 3,
							createDate: '2025-09-30T00:45:28.88',
							transactionDate: '2025-09-29T21:00:20',
							coinCode: 'LTC',
							coinAmount: 3.38500175,
							fiatAmount: 359.4122,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'b7b3aefcca8841c1d26308049384e2462a98658b741ad1e891a481086f113b51',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/b7b3aefcca8841c1d26308049384e2462a98658b741ad1e891a481086f113b51',
							confirmations: 15
						},
						{
							id: 29941,
							poolTypeID: 3,
							createDate: '2025-09-30T00:29:12.247',
							transactionDate: '2025-09-29T21:00:30',
							coinCode: 'DOGE',
							coinAmount: 12358.64138925,
							fiatAmount: 2869.8615,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '9c69dfc698586cdb6516025efaf533414d70f7998fb6bb53c9df5a3247372ad2',
							txURL: 'https://dogechain.info/tx/9c69dfc698586cdb6516025efaf533414d70f7998fb6bb53c9df5a3247372ad2',
							confirmations: 21
						},
						{
							id: 29841,
							poolTypeID: 3,
							createDate: '2025-09-29T00:32:00.237',
							transactionDate: '2025-09-28T21:00:42',
							coinCode: 'DOGE',
							coinAmount: 12789.35320242,
							fiatAmount: 2993.6094,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'd60fb37af4613c9159ae2f77ede5ff78c2cd07ff39944cca76434a7bca82718b',
							txURL: 'https://dogechain.info/tx/d60fb37af4613c9159ae2f77ede5ff78c2cd07ff39944cca76434a7bca82718b',
							confirmations: 33
						},
						{
							id: 29840,
							poolTypeID: 3,
							createDate: '2025-09-29T00:32:00.207',
							transactionDate: '2025-09-28T21:00:32',
							coinCode: 'LTC',
							coinAmount: 3.38880583,
							fiatAmount: 359.7852,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '1cc38342b22eb84a30b7072f970ace4c07052f20932bb6e6e6518de8c51790fa',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/1cc38342b22eb84a30b7072f970ace4c07052f20932bb6e6e6518de8c51790fa',
							confirmations: 8
						},
						{
							id: 29787,
							poolTypeID: 3,
							createDate: '2025-09-28T00:24:49.813',
							transactionDate: '2025-09-27T21:00:43',
							coinCode: 'LTC',
							coinAmount: 3.29866772,
							fiatAmount: 341.0741,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '4e2580f3a1f6806f3569d78bdb781c5dc3eae45f65a8be2e87b6429d5c1c017a',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/4e2580f3a1f6806f3569d78bdb781c5dc3eae45f65a8be2e87b6429d5c1c017a',
							confirmations: 8
						},
						{
							id: 29772,
							poolTypeID: 3,
							createDate: '2025-09-27T23:52:55.273',
							transactionDate: '2025-09-27T21:00:53',
							coinCode: 'DOGE',
							coinAmount: 10941.68082724,
							fiatAmount: 2490.5113,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '70c689625f544447ff12dd84a6e8a6a845baf97819f2cb99da79a1836e1e2032',
							txURL: 'https://dogechain.info/tx/70c689625f544447ff12dd84a6e8a6a845baf97819f2cb99da79a1836e1e2032',
							confirmations: 17
						},
						{
							id: 29739,
							poolTypeID: 3,
							createDate: '2025-09-27T00:34:28.813',
							transactionDate: '2025-09-26T21:01:03',
							coinCode: 'DOGE',
							coinAmount: 11778.64708608,
							fiatAmount: 2719.3431,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '8794c10d31f99da067dd11f69718af26ea4798a89c536d7fe2d98b5f2566a8c4',
							txURL: 'https://dogechain.info/tx/8794c10d31f99da067dd11f69718af26ea4798a89c536d7fe2d98b5f2566a8c4',
							confirmations: 28
						},
						{
							id: 29738,
							poolTypeID: 3,
							createDate: '2025-09-27T00:34:28.787',
							transactionDate: '2025-09-26T21:00:55',
							coinCode: 'LTC',
							coinAmount: 3.28645287,
							fiatAmount: 339.8452,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'd1a5256fdb2e676ba5646ed42068ab53975370a1e9d61c402c3834846e315349',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/d1a5256fdb2e676ba5646ed42068ab53975370a1e9d61c402c3834846e315349',
							confirmations: 10
						},
						{
							id: 29632,
							poolTypeID: 3,
							createDate: '2025-09-25T23:22:08.283',
							transactionDate: '2025-09-25T21:01:13',
							coinCode: 'DOGE',
							coinAmount: 10973.6398167,
							fiatAmount: 2473.3581,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '1d3e136dceb6c8797954999996bb2dd9b39d910d743276723b2266a87e389325',
							txURL: 'https://dogechain.info/tx/1d3e136dceb6c8797954999996bb2dd9b39d910d743276723b2266a87e389325',
							confirmations: 27
						},
						{
							id: 29631,
							poolTypeID: 3,
							createDate: '2025-09-25T23:22:08.27',
							transactionDate: '2025-09-25T21:01:06',
							coinCode: 'LTC',
							coinAmount: 3.27083154,
							fiatAmount: 336.9669,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'a599c36f7912e9c74c54bdcdcdbdeae7508febdc116bb89d4b69cbeed5bc0eb4',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/a599c36f7912e9c74c54bdcdcdbdeae7508febdc116bb89d4b69cbeed5bc0eb4',
							confirmations: 13
						},
						{
							id: 29571,
							poolTypeID: 3,
							createDate: '2025-09-25T00:36:43.307',
							transactionDate: '2025-09-24T21:00:28',
							coinCode: 'DOGE',
							coinAmount: 12046.2213344,
							fiatAmount: 2861.598,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '89066033532221e6b545151086d2d8dcf5d74de8c56b12d903aa1b7157eb0553',
							txURL: 'https://dogechain.info/tx/89066033532221e6b545151086d2d8dcf5d74de8c56b12d903aa1b7157eb0553',
							confirmations: 25
						},
						{
							id: 29570,
							poolTypeID: 3,
							createDate: '2025-09-25T00:36:43.267',
							transactionDate: '2025-09-24T21:00:18',
							coinCode: 'LTC',
							coinAmount: 3.2985272,
							fiatAmount: 344.9941,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'bb4a7057e9b9301d7162f07012ae9ad295fa5f19353b89cf081955c06594cb37',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/bb4a7057e9b9301d7162f07012ae9ad295fa5f19353b89cf081955c06594cb37',
							confirmations: 8
						},
						{
							id: 29496,
							poolTypeID: 3,
							createDate: '2025-09-23T23:27:48.093',
							transactionDate: '2025-09-23T21:00:29',
							coinCode: 'LTC',
							coinAmount: 3.39042565,
							fiatAmount: 360.985,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '85e4e1c318952df1a1593723c9a3a0551c5f7b2f88704311b996a700e1a65c10',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/85e4e1c318952df1a1593723c9a3a0551c5f7b2f88704311b996a700e1a65c10',
							confirmations: 9
						},
						{
							id: 29480,
							poolTypeID: 3,
							createDate: '2025-09-23T23:11:35.073',
							transactionDate: '2025-09-23T21:00:39',
							coinCode: 'DOGE',
							coinAmount: 12012.27807795,
							fiatAmount: 2861.9327,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'c79752b3946156b28cd3787289ce2489fafde26b9641e900fe90e8900b75bdde',
							txURL: 'https://dogechain.info/tx/c79752b3946156b28cd3787289ce2489fafde26b9641e900fe90e8900b75bdde',
							confirmations: 24
						},
						{
							id: 29426,
							poolTypeID: 3,
							createDate: '2025-09-23T02:51:43.833',
							transactionDate: '2025-09-22T21:00:49',
							coinCode: 'DOGE',
							coinAmount: 12646.54364848,
							fiatAmount: 3016.949,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'a66316171344c3d3f7bd03d187b5696249b464c95499664994502ab0ed31e561',
							txURL: 'https://dogechain.info/tx/a66316171344c3d3f7bd03d187b5696249b464c95499664994502ab0ed31e561',
							confirmations: 24
						},
						{
							id: 29425,
							poolTypeID: 3,
							createDate: '2025-09-23T02:51:43.817',
							transactionDate: '2025-09-22T21:00:41',
							coinCode: 'LTC',
							coinAmount: 3.39869488,
							fiatAmount: 357.164,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '2dc19728723a3e46de0229ac9d7d7ffb70d6c0812266fbdb682867fe66267d59',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/2dc19728723a3e46de0229ac9d7d7ffb70d6c0812266fbdb682867fe66267d59',
							confirmations: 16
						},
						{
							id: 29353,
							poolTypeID: 3,
							createDate: '2025-09-22T00:30:15.147',
							transactionDate: '2025-09-21T21:00:55',
							coinCode: 'LTC',
							coinAmount: 3.40340822,
							fiatAmount: 379.3274,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'd3de1c4da7802915df63fdf6f1bd32aea20d8385adcbcd98fe81b0a38761594a',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/d3de1c4da7802915df63fdf6f1bd32aea20d8385adcbcd98fe81b0a38761594a',
							confirmations: 8
						},
						{
							id: 29341,
							poolTypeID: 3,
							createDate: '2025-09-22T00:13:59.71',
							transactionDate: '2025-09-21T21:01:05',
							coinCode: 'DOGE',
							coinAmount: 11537.5538658,
							fiatAmount: 2871.6408,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '558a6fc4e92689832571ec57cacef28b7c756a0b2a76cb34394893f436d6dc5a',
							txURL: 'https://dogechain.info/tx/558a6fc4e92689832571ec57cacef28b7c756a0b2a76cb34394893f436d6dc5a',
							confirmations: 25
						},
						{
							id: 29307,
							poolTypeID: 3,
							createDate: '2025-09-21T01:07:48.977',
							transactionDate: '2025-09-20T21:01:15',
							coinCode: 'DOGE',
							coinAmount: 11885.923315,
							fiatAmount: 3170.6863,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '4b61590b5bdcef3c897da1c31ecf6d9e0d83ae6a646bc8672b7d762b934c6263',
							txURL: 'https://dogechain.info/tx/4b61590b5bdcef3c897da1c31ecf6d9e0d83ae6a646bc8672b7d762b934c6263',
							confirmations: 34
						},
						{
							id: 29306,
							poolTypeID: 3,
							createDate: '2025-09-21T01:07:48.953',
							transactionDate: '2025-09-20T21:01:08',
							coinCode: 'LTC',
							coinAmount: 3.39597809,
							fiatAmount: 385.4009,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: 'd1f31b14b43f72de2c914b29f1af94f8fe697499b1db9d85e920307e1c2a1aff',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/d1f31b14b43f72de2c914b29f1af94f8fe697499b1db9d85e920307e1c2a1aff',
							confirmations: 8
						},
						{
							id: 29214,
							poolTypeID: 3,
							createDate: '2025-09-20T00:12:02.003',
							transactionDate: '2025-09-19T21:00:29',
							coinCode: 'DOGE',
							coinAmount: 11334.27613052,
							fiatAmount: 2998.5367,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: '44b45e207769f5dff6683ea99cb07f2fe3dff243305ed4463a24562b50c45776',
							txURL: 'https://dogechain.info/tx/44b45e207769f5dff6683ea99cb07f2fe3dff243305ed4463a24562b50c45776',
							confirmations: 26
						},
						{
							id: 29213,
							poolTypeID: 3,
							createDate: '2025-09-20T00:12:01.963',
							transactionDate: '2025-09-19T21:00:20',
							coinCode: 'LTC',
							coinAmount: 3.38033884,
							fiatAmount: 384.0965,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '866140eb8e7726c47d8ff7472d03261cd007ec1710f15ff53d8155e55a5ffd4d',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/866140eb8e7726c47d8ff7472d03261cd007ec1710f15ff53d8155e55a5ffd4d',
							confirmations: 15
						},
						{
							id: 29139,
							poolTypeID: 3,
							createDate: '2025-09-19T00:04:14.553',
							transactionDate: '2025-09-18T21:00:42',
							coinCode: 'DOGE',
							coinAmount: 10874.6236599,
							fiatAmount: 3043.5599,
							fromWallet: 'AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							fromWalletURL: 'https://dogechain.info/address/AF7N5Tmu28qYTZyBLQ8Q9SNbDJFrogLpdV',
							toWallet: 'DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							toWalletURL: 'https://dogechain.info/address/DDWFh8M6WS9PYYinPPHf44sXjhimLt8jAK',
							txID: 'a5512d23a420c1b4b111f360952bc67d508f5f1f119b977ed1fdfdac8a96d0b2',
							txURL: 'https://dogechain.info/tx/a5512d23a420c1b4b111f360952bc67d508f5f1f119b977ed1fdfdac8a96d0b2',
							confirmations: 29
						},
						{
							id: 29138,
							poolTypeID: 3,
							createDate: '2025-09-19T00:04:14.45',
							transactionDate: '2025-09-18T21:00:32',
							coinCode: 'LTC',
							coinAmount: 3.36259235,
							fiatAmount: 397.8813,
							fromWallet: 'MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							fromWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/MGMcbVQKL9gizCWQNMrNgifrpaTVLbSMkw',
							toWallet: 'La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							toWalletURL: 'https://blockexplorer.one/litecoin/mainnet/address/La5qb4jbuBRKVkm76MNcoYVxxB6cPqd2Ez',
							txID: '357deffbc2bc3766992daa578b78b304bec1ea5770d3ebf495f2e1b99229705e',
							txURL: 'https://blockexplorer.one/litecoin/mainnet/tx/357deffbc2bc3766992daa578b78b304bec1ea5770d3ebf495f2e1b99229705e',
							confirmations: 16
						}
					],
					candles: [
						{
							coinCode: '',
							label: 'Wed Oct 01',
							fiatPerU: 984.21,
							coinPerU: 0,
							avghashrate: 2.78573529,
							kwUsed: 25235.4,
							costPerU: 760.938,
							netPerU: 223.272,
							totalFiatGross: 2741.7624,
							totalFiatCost: 2119.7736,
							totalFiatNET: 621.9888
						},
						{
							coinCode: '',
							label: 'Thu Oct 02',
							fiatPerU: 1196.9,
							coinPerU: 0,
							avghashrate: 2.79322158,
							kwUsed: 25235.4,
							costPerU: 758.899,
							netPerU: 438.001,
							totalFiatGross: 3343.1958,
							totalFiatCost: 2119.7736,
							totalFiatNET: 1223.4222
						},
						{
							coinCode: '',
							label: 'Fri Oct 03',
							fiatPerU: 1238.89,
							coinPerU: 0,
							avghashrate: 2.79046842,
							kwUsed: 25235.4,
							costPerU: 759.647,
							netPerU: 479.243,
							totalFiatGross: 3457.0957,
							totalFiatCost: 2119.7736,
							totalFiatNET: 1337.3221
						},
						{
							coinCode: '',
							label: 'Sat Oct 04',
							fiatPerU: 1163.89,
							coinPerU: 0,
							avghashrate: 2.79372125,
							kwUsed: 25235.4,
							costPerU: 758.763,
							netPerU: 405.127,
							totalFiatGross: 3251.5751,
							totalFiatCost: 2119.7736,
							totalFiatNET: 1131.8015
						},
						{
							coinCode: '',
							label: 'Sun Oct 05',
							fiatPerU: 1106.3,
							coinPerU: 0,
							avghashrate: 2.79496154,
							kwUsed: 25235.4,
							costPerU: 758.426,
							netPerU: 347.874,
							totalFiatGross: 3092.0817,
							totalFiatCost: 2119.7736,
							totalFiatNET: 972.3081
						},
						{
							coinCode: '',
							label: 'Mon Oct 06',
							fiatPerU: 1190.13,
							coinPerU: 0,
							avghashrate: 2.79271667,
							kwUsed: 25235.4,
							costPerU: 759.036,
							netPerU: 431.094,
							totalFiatGross: 3323.7139,
							totalFiatCost: 2119.7736,
							totalFiatNET: 1203.9403
						},
						{
							coinCode: '',
							label: 'Tue Oct 07',
							fiatPerU: 1220.7,
							coinPerU: 0,
							avghashrate: 2.79383842,
							kwUsed: 25235.4,
							costPerU: 758.731,
							netPerU: 461.969,
							totalFiatGross: 3410.4168,
							totalFiatCost: 2119.7736,
							totalFiatNET: 1290.6432
						},
						{
							coinCode: '',
							label: 'Wed Oct 08',
							fiatPerU: 1218.25,
							coinPerU: 0,
							avghashrate: 2.79051504,
							kwUsed: 25235.4,
							costPerU: 759.635,
							netPerU: 458.615,
							totalFiatGross: 3399.5414,
							totalFiatCost: 2119.7736,
							totalFiatNET: 1279.7678
						},
						{
							coinCode: '',
							label: 'Thu Oct 09',
							fiatPerU: 1244.49,
							coinPerU: 0,
							avghashrate: 2.76472954,
							kwUsed: 25235.4,
							costPerU: 766.72,
							netPerU: 477.77,
							totalFiatGross: 3440.6753,
							totalFiatCost: 2119.7736,
							totalFiatNET: 1320.9017
						},
						{
							coinCode: '',
							label: 'Fri Oct 10',
							fiatPerU: 1142.42,
							coinPerU: 0,
							avghashrate: 2.79915375,
							kwUsed: 25235.4,
							costPerU: 757.29,
							netPerU: 385.13,
							totalFiatGross: 3197.8193,
							totalFiatCost: 2119.7736,
							totalFiatNET: 1078.0457
						},
						{
							coinCode: '',
							label: 'Sat Oct 11',
							fiatPerU: 873.01,
							coinPerU: 0,
							avghashrate: 2.79477842,
							kwUsed: 25235.4,
							costPerU: 758.476,
							netPerU: 114.534,
							totalFiatGross: 2439.8739,
							totalFiatCost: 2119.7736,
							totalFiatNET: 320.1003
						},
						{
							coinCode: '',
							label: 'Sun Oct 12',
							fiatPerU: 826.1,
							coinPerU: 0,
							avghashrate: 2.79857979,
							kwUsed: 25235.4,
							costPerU: 757.446,
							netPerU: 68.654,
							totalFiatGross: 2311.8902,
							totalFiatCost: 2119.7736,
							totalFiatNET: 192.1166
						},
						{
							coinCode: '',
							label: 'Mon Oct 13',
							fiatPerU: 935.27,
							coinPerU: 0,
							avghashrate: 2.79254429,
							kwUsed: 25235.4,
							costPerU: 759.083,
							netPerU: 176.187,
							totalFiatGross: 2611.8024,
							totalFiatCost: 2119.7736,
							totalFiatNET: 492.0288
						},
						{
							coinCode: '',
							label: 'Tue Oct 14',
							fiatPerU: 928.15,
							coinPerU: 0,
							avghashrate: 2.79482888,
							kwUsed: 25235.4,
							costPerU: 758.462,
							netPerU: 169.688,
							totalFiatGross: 2594.0165,
							totalFiatCost: 2119.7736,
							totalFiatNET: 474.2429
						},
						{
							coinCode: '',
							label: 'Wed Oct 15',
							fiatPerU: 882.57,
							coinPerU: 0,
							avghashrate: 2.79772517,
							kwUsed: 25235.4,
							costPerU: 757.677,
							netPerU: 124.893,
							totalFiatGross: 2469.1936,
							totalFiatCost: 2119.7736,
							totalFiatNET: 349.42
						},
						{
							coinCode: '',
							label: 'Thu Oct 16',
							fiatPerU: 940.285,
							coinPerU: 0,
							avghashrate: 2.799127435,
							kwUsed: 50470.8,
							costPerU: 1514.595,
							netPerU: -574.31,
							totalFiatGross: 5263.7822,
							totalFiatCost: 4239.5472,
							totalFiatNET: 1024.235
						},
						{
							coinCode: '',
							label: 'Sat Oct 18',
							fiatPerU: 852.51,
							coinPerU: 0,
							avghashrate: 2.79502154,
							kwUsed: 25235.4,
							costPerU: 758.41,
							netPerU: 94.1,
							totalFiatGross: 2382.7902,
							totalFiatCost: 2119.7736,
							totalFiatNET: 263.0166
						},
						{
							coinCode: '',
							label: 'Sun Oct 19',
							fiatPerU: 840.62,
							coinPerU: 0,
							avghashrate: 2.79855333,
							kwUsed: 25235.4,
							costPerU: 757.453,
							netPerU: 83.167,
							totalFiatGross: 2352.521,
							totalFiatCost: 2119.7736,
							totalFiatNET: 232.7474
						},
						{
							coinCode: '',
							label: 'Mon Oct 20',
							fiatPerU: 875.28,
							coinPerU: 0,
							avghashrate: 2.802065625,
							kwUsed: 50470.8,
							costPerU: 1513.007,
							netPerU: -637.727,
							totalFiatGross: 4905.1522,
							totalFiatCost: 4239.5472,
							totalFiatNET: 665.605
						},
						{
							coinCode: '',
							label: 'Wed Oct 22',
							fiatPerU: 871.2,
							coinPerU: 0,
							avghashrate: 2.09290222,
							kwUsed: 25235.4,
							costPerU: 1012.839,
							netPerU: -141.639,
							totalFiatGross: 1823.3374,
							totalFiatCost: 2119.7736,
							totalFiatNET: -296.4362
						},
						{
							coinCode: '',
							label: 'Fri Nov 07',
							fiatPerU: 11888.31,
							coinPerU: 0,
							avghashrate: 2.67053659,
							kwUsed: 419538.525,
							costPerU: 13196.312,
							netPerU: -1308.002,
							totalFiatGross: 34010.4315,
							totalFiatCost: 35241.2361,
							totalFiatNET: -1230.8046
						},
						{
							coinCode: '',
							label: 'Sat Nov 08',
							fiatPerU: 836.71,
							coinPerU: 0,
							avghashrate: 2.8181651,
							kwUsed: 29441.3,
							costPerU: 877.545,
							netPerU: -40.835,
							totalFiatGross: 2357.9917,
							totalFiatCost: 2473.0692,
							totalFiatNET: -115.0775
						},
						{
							coinCode: '',
							label: 'Mon Nov 10',
							fiatPerU: 866.19,
							coinPerU: 0,
							avghashrate: 2.82003062,
							kwUsed: 36801.625,
							costPerU: 1096.206,
							netPerU: -230.016,
							totalFiatGross: 2442.6796,
							totalFiatCost: 3091.3365,
							totalFiatNET: -648.6569
						},
						{
							coinCode: '',
							label: 'Thu Nov 13',
							fiatPerU: 1440.04,
							coinPerU: 0,
							avghashrate: 2.80839763,
							kwUsed: 72551.775,
							costPerU: 2170.044,
							netPerU: -730.004,
							totalFiatGross: 4046.29,
							totalFiatCost: 6094.3491,
							totalFiatNET: -2048.0591
						},
						{
							coinCode: '',
							label: 'Fri Nov 14',
							fiatPerU: 569.09,
							coinPerU: 0,
							avghashrate: 2.8132624,
							kwUsed: 25235.4,
							costPerU: 753.493,
							netPerU: -184.403,
							totalFiatGross: 1600.99,
							totalFiatCost: 2119.7736,
							totalFiatNET: -518.7836
						},
						{
							coinCode: '',
							label: 'Sat Nov 15',
							fiatPerU: 2173.07,
							coinPerU: 0,
							avghashrate: 2.80860412,
							kwUsed: 27338.35,
							costPerU: 817.637,
							netPerU: 1355.433,
							totalFiatGross: 6117.29,
							totalFiatCost: 2296.4214,
							totalFiatNET: 3820.8686
						},
						{
							coinCode: '',
							label: 'Sun Nov 16',
							fiatPerU: 1721.37,
							coinPerU: 0,
							avghashrate: 2.80734113,
							kwUsed: 25235.4,
							costPerU: 755.082,
							netPerU: 966.288,
							totalFiatGross: 4817.98,
							totalFiatCost: 2119.7736,
							totalFiatNET: 2698.2064
						},
						{
							coinCode: '',
							label: 'Tue Nov 18',
							fiatPerU: 1822,
							coinPerU: 0,
							avghashrate: 2.80599733,
							kwUsed: 50470.8,
							costPerU: 1510.887,
							netPerU: 311.113,
							totalFiatGross: 5121.98,
							totalFiatCost: 4239.5472,
							totalFiatNET: 882.4328
						},
						{
							coinCode: '',
							label: 'Thu Nov 20',
							fiatPerU: 555.72,
							coinPerU: 0,
							avghashrate: 2.80818172,
							kwUsed: 50470.8,
							costPerU: 1509.712,
							netPerU: -953.992,
							totalFiatGross: 1561.06,
							totalFiatCost: 4239.5472,
							totalFiatNET: -2678.4872
						},
						{
							coinCode: '',
							label: 'Sat Nov 22',
							fiatPerU: 1345.56,
							coinPerU: 0,
							avghashrate: 2.39607732,
							kwUsed: 50470.8,
							costPerU: 1769.369,
							netPerU: -423.809,
							totalFiatGross: 3274.71,
							totalFiatCost: 4239.5472,
							totalFiatNET: -964.8372
						},
						{
							coinCode: '',
							label: 'Tue Nov 25',
							fiatPerU: 718.78,
							coinPerU: 0,
							avghashrate: 2.80510537,
							kwUsed: 75706.2,
							costPerU: 2267.052,
							netPerU: -1548.272,
							totalFiatGross: 2015.28,
							totalFiatCost: 6359.3208,
							totalFiatNET: -4344.0408
						},
						{
							coinCode: '',
							label: 'Thu Nov 27',
							fiatPerU: 547.32,
							coinPerU: 0,
							avghashrate: 2.80600327,
							kwUsed: 50470.8,
							costPerU: 1510.884,
							netPerU: -963.564,
							totalFiatGross: 1540.07,
							totalFiatCost: 4239.5472,
							totalFiatNET: -2699.4772
						},
						{
							coinCode: '',
							label: 'Fri Nov 28',
							fiatPerU: 1599.58,
							coinPerU: 0,
							avghashrate: 2.80461602,
							kwUsed: 25235.4,
							costPerU: 755.815,
							netPerU: 843.765,
							totalFiatGross: 4495.47,
							totalFiatCost: 2119.7736,
							totalFiatNET: 2375.6964
						},
						{
							coinCode: '',
							label: 'Sun Nov 30',
							fiatPerU: 715.17,
							coinPerU: 0,
							avghashrate: 2.80330362,
							kwUsed: 50470.8,
							costPerU: 1512.339,
							netPerU: -797.169,
							totalFiatGross: 2005.09,
							totalFiatCost: 4239.5472,
							totalFiatNET: -2234.4572
						},
						{
							coinCode: '',
							label: 'Mon Dec 01',
							fiatPerU: 488.48,
							coinPerU: 0,
							avghashrate: 2.79022861,
							kwUsed: 25235.4,
							costPerU: 759.713,
							netPerU: -271.233,
							totalFiatGross: 1364.15,
							totalFiatCost: 2119.7736,
							totalFiatNET: -755.6236
						},
						{
							coinCode: '',
							label: 'Tue Dec 02',
							fiatPerU: 482.57,
							coinPerU: 0,
							avghashrate: 2.79649168,
							kwUsed: 25235.4,
							costPerU: 758.011,
							netPerU: -275.441,
							totalFiatGross: 1349.5,
							totalFiatCost: 2119.7736,
							totalFiatNET: -770.2736
						},
						{
							coinCode: '',
							label: 'Wed Dec 03',
							fiatPerU: 539.03,
							coinPerU: 0,
							avghashrate: 2.78963398,
							kwUsed: 25235.4,
							costPerU: 759.875,
							netPerU: -220.845,
							totalFiatGross: 1503.71,
							totalFiatCost: 2119.7736,
							totalFiatNET: -616.0636
						},
						{
							coinCode: '',
							label: 'Thu Dec 04',
							fiatPerU: 532.1,
							coinPerU: 0,
							avghashrate: 2.80112937,
							kwUsed: 25235.4,
							costPerU: 756.756,
							netPerU: -224.656,
							totalFiatGross: 1489.47,
							totalFiatCost: 2119.7736,
							totalFiatNET: -630.3036
						},
						{
							coinCode: '',
							label: 'Sat Dec 06',
							fiatPerU: 499.3,
							coinPerU: 0,
							avghashrate: 2.77810437,
							kwUsed: 50470.8,
							costPerU: 1526.057,
							netPerU: -1026.757,
							totalFiatGross: 1387.12,
							totalFiatCost: 4239.5472,
							totalFiatNET: -2852.4272
						},
						{
							coinCode: '',
							label: 'Sun Dec 07',
							fiatPerU: 499.74,
							coinPerU: 0,
							avghashrate: 2.79163777,
							kwUsed: 25235.4,
							costPerU: 759.329,
							netPerU: -259.589,
							totalFiatGross: 1395.39,
							totalFiatCost: 2119.7736,
							totalFiatNET: -724.3836
						},
						{
							coinCode: '',
							label: 'Mon Dec 08',
							fiatPerU: 506.19,
							coinPerU: 0,
							avghashrate: 2.78792315,
							kwUsed: 25235.4,
							costPerU: 760.341,
							netPerU: -254.151,
							totalFiatGross: 1414.9,
							totalFiatCost: 2119.7736,
							totalFiatNET: -704.8736
						},
						{
							coinCode: '',
							label: 'Tue Dec 09',
							fiatPerU: 1865.87,
							coinPerU: 0,
							avghashrate: 2.79827712,
							kwUsed: 25235.4,
							costPerU: 757.528,
							netPerU: 1108.342,
							totalFiatGross: 5229.87,
							totalFiatCost: 2119.7736,
							totalFiatNET: 3110.0964
						},
						{
							coinCode: '',
							label: 'Wed Dec 10',
							fiatPerU: 705.74,
							coinPerU: 0,
							avghashrate: 2.80389583,
							kwUsed: 25235.4,
							costPerU: 756.01,
							netPerU: -50.27,
							totalFiatGross: 1978.83,
							totalFiatCost: 2119.7736,
							totalFiatNET: -140.9436
						},
						{
							coinCode: '',
							label: 'Fri Dec 12',
							fiatPerU: 688.86,
							coinPerU: 0,
							avghashrate: 2.79283707,
							kwUsed: 50470.8,
							costPerU: 1518.007,
							netPerU: -829.147,
							totalFiatGross: 1923.88,
							totalFiatCost: 4239.5472,
							totalFiatNET: -2315.6672
						},
						{
							coinCode: '',
							label: 'Sat Dec 13',
							fiatPerU: 672.06,
							coinPerU: 0,
							avghashrate: 2.80060929,
							kwUsed: 25298.4888,
							costPerU: 758.789,
							netPerU: -86.729,
							totalFiatGross: 1884.69,
							totalFiatCost: 2125.073059,
							totalFiatNET: -240.383059
						},
						{
							coinCode: '',
							label: 'Sun Dec 14',
							fiatPerU: 1475.97,
							coinPerU: 0,
							avghashrate: 2.80033753,
							kwUsed: 25295.964,
							costPerU: 758.787,
							netPerU: 717.183,
							totalFiatGross: 4133.21,
							totalFiatCost: 2124.860976,
							totalFiatNET: 2008.349024
						},
						{
							coinCode: '',
							label: 'Fri Dec 19',
							fiatPerU: 519.32,
							coinPerU: 0,
							avghashrate: 2.51762345,
							kwUsed: 135640.275,
							costPerU: 4525.61,
							netPerU: -4006.29,
							totalFiatGross: 1307.46,
							totalFiatCost: 11393.7831,
							totalFiatNET: -10086.3231
						}
					],
					unit: 'T'
				};
			}
			_PoolStore.payouts = data;
			await storeUpdate(PoolStore, { payouts: data }, { replace: false });
			await PoolUIStoreUpdate({ loadingAssets: false, payoutsKey: new Date().getTime() }, { replace: false });
			console.log(data);
			return data;
		}
	};

	chartReload = async () => {
		const _PoolStore = get(PoolStore);
		await PoolUIStoreUpdate({ loadingNftStats: true });
		const machineStats = await this.getNFTStats(_PoolStore.selectedPackageID, _PoolStore.nftStatsType);
		console.log('chartReload machineStats', machineStats);
		await storeUpdate(PoolStore, { nftStats: machineStats }, { replace: false });
		await PoolUIStoreUpdate({ loadingNftStats: false, nftStatsKey: new Date().getTime() });
	};

	openAssetDetails = async (assetID: number) => {
		this.ASSET_DETAILS.openDetailsFromThirdParty(assetID);
	};

	openAssetViewOnlyDetails = async (assetID: number) => {
		const _PoolStore = get(PoolStore);
		const asset = _PoolStore.assets?.assets?.find((i: iAccountNFTAsset) => i.id == assetID);
		const data = await this.openAssetViewOnlyDetailsData(assetID, _PoolStore.nftStatsType);
		if (data) {
			_PoolStore.assetViewOnlyStats = data;
			await storeUpdate(PoolStore, _PoolStore, { replace: false });
		}
		await PoolUIStoreUpdate(
			{ OpenAssetViewOnlyDetails: true, assetViewOnlyStatsKey: new Date().getTime(), assetViewOnlyAsset: asset, assetViewOnlyStatsType: _PoolStore.nftStatsType },
			{ replace: false }
		);
	};
	openAssetViewOnlyDetailsData = async (assetID: number, type: eGetNFTStatsType) => {
		const _PoolStore = get(PoolStore);
		const request = await fetch.POSTJSONSILENT('GetNFTStatsByGroup', { assetIDs: [assetID], type: type }, { cache: true, cacheMaxAgeSeconds: 60 * 10 });
		if (request.ok) {
			let res: iGetNFTStatsResult = await request.json();
			if (!isProduction) {
				res = seed_getNFTStatsByGroup;
			}
			return res;
		}
	};

	exportAssets = async (type: 'workers' | 'earnings' | 'payments') => {
		const _PoolStore = get(PoolStore);
		const _PoolUIStore = get(PoolUIStore);
		let apiEndpoint = 'exportPoolPackage';
		if (type === 'earnings') {
			apiEndpoint = 'exportpoolearnings';
		} else if (type === 'payments') {
			apiEndpoint = 'exportpoolpayout';
		}

		if (type !== 'workers') {
			if (!_PoolUIStore.exportDateFrom || !_PoolUIStore.exportDateTo) {
				return;
			}
		}

		const request = await fetch.POSTJSONSILENT(
			apiEndpoint,
			{ nftID: _PoolStore.selectedPackageID, responseType: _PoolUIStore.exportResponseType, fromDt: _PoolUIStore.exportDateFrom || undefined, toDt: _PoolUIStore.exportDateTo || undefined },
			{ cache: true, cacheMaxAgeSeconds: 10 }
		);
		if (request.ok) {
			const res = await request.json();
			if (_PoolUIStore.exportResponseType === eResponseType.Pdf) {
				generatePDFfromBlob(res, 'Assets');
			} else if (_PoolUIStore.exportResponseType === eResponseType.CSV) {
				generateCSVFile(res);
			} else if (_PoolUIStore.exportResponseType === eResponseType.Tab) {
				generateCSVFile(res);
			} else if (_PoolUIStore.exportResponseType === eResponseType.Excel) {
				generateExcelFile(res, 'Assets');
			}
		}
	};

	exportAssetsAssistant = async (type: 'workers' | 'earnings' | 'payments') => {
		const _PoolUIStore = get(PoolUIStore);
		_PoolUIStore.exportAssetsAssistant = true;
		_PoolUIStore.exportAssetsAssistantType = type;
		if (type === 'earnings') {
			_PoolUIStore.exportAssetsAssistantTitle = 'Export Earnings';
		} else if (type === 'payments') {
			_PoolUIStore.exportAssetsAssistantTitle = 'Export Payments';
		} else {
			_PoolUIStore.exportAssetsAssistantTitle = 'Export Workers';
		}
		await PoolUIStoreUpdate({ exportAssetsAssistant: true, exportAssetsAssistantType: type }, { replace: false });
	};
	closeExportAssetsAssistant = async () => {
		await PoolUIStoreUpdate({ exportAssetsAssistant: false, exportDateFrom: '', exportDateTo: '' }, { replace: false });
	};
	exportChartsAssistant = async () => {
		const _PoolUIStore = get(PoolUIStore);
		await PoolUIStoreUpdate({ exportChartsAssistant: true }, { replace: false });
	};
	exportCharts = async () => {
		const _PoolStore = get(PoolStore);
		const _PoolUIStore = get(PoolUIStore);
		const payload: PoolPayoutInput = {
			nftID: _PoolStore.selectedPackageID,
			coinCode: _PoolStore.filterCoinCode === 'all' ? '' : _PoolStore.filterCoinCode,
			fromDt: _PoolUIStore.exportDateFrom,
			toDt: _PoolUIStore.exportDateTo,
			responseType: eResponseType.CSV
		};
		const response = await fetch.POSTJSONSILENT('exportPoolPayoutChart', payload, { cache: false });
		if (response.ok) {
			const res = await response.json();
			if (_PoolUIStore.exportResponseType === eResponseType.Pdf) {
				generatePDFfromBlob(res, 'Charts');
			} else if (_PoolUIStore.exportResponseType === eResponseType.CSV) {
				generateCSVFile(res);
			}
		}
	};
	clearExportChartsAssistant = async () => {
		await PoolUIStoreUpdate({ exportChartsAssistant: false, exportDateFrom: '', exportDateTo: '' }, { replace: false });
	};

	openPackageDetails = async () => {
		await PoolUIStoreUpdate({ openPackageDetails: true }, { replace: false });
	};
	closePackageDetails = async () => {
		await PoolUIStoreUpdate({ openPackageDetails: false }, { replace: false });
	};

	addDepositWallet = async () => {
		const _permissions = get(permissions);
		if (_permissions.wallets) {
			const _accounts = get(accountsIncludingSub);
			const _PoolStore = get(PoolStore);
			const listOfAlreadyMappedWallets = _PoolStore.selectedPackage?.wallets?.map((wallet) => wallet.address);
			const _accountsList = _accounts.filter((account) => !listOfAlreadyMappedWallets.includes(account.address) && account.approveDate && !String(account.approveDate).startsWith('000'));
			await PoolUIStoreUpdate({ openAddDepositWalletWizard: true, addDepositWalletsList: _accountsList }, { replace: false });
		} else {
			this.RECURRING_MODALS.noPermissions();
		}
	};
	submitDepositWallet = async () => {
		const _PoolStore = get(PoolStore);
		const _PoolUIStore = get(PoolUIStore);
		const _accounts = get(accountsIncludingSub);
		const matchedAccount = _accounts.find((account) => account.id === _PoolUIStore.addDepositWalletAccountID);
		if (matchedAccount && matchedAccount.appID && _PoolStore.selectedPackageID && _PoolStore.selectedPackage) {
			const responsed = await fetch.POSTJSONSILENT('mapAppNftDeposit', { package: _PoolStore.selectedPackage, appID: matchedAccount?.appID }, { cache: false });
			if (responsed.ok) {
				this.RECURRING_MODALS.hellobar_success({ open: true, title: 'Deposit wallet mapped successfully' });
				await this.closeAddDepositWalletWizard();
				await this.poolPackages(true);
				await this.init();
				await getAccounts({ forceNewCache: true });
			} else {
				this.RECURRING_MODALS.hellobar_error({ open: true, title: 'Failed to map deposit wallet' });
			}
		}
	};
	closeAddDepositWalletWizard = async () => {
		await PoolUIStoreUpdate({ openAddDepositWalletWizard: false, addDepositWalletCoinCode: '', addDepositWalletAccountID: 0, addDepositWalletsList: [] }, { replace: false });
	};
}

type assetsFilters = {
	activeStatus: 'all' | 'online' | 'partial' | 'inactive';
	highRejectRate: boolean;
	highReconnects: boolean;
};

export class PoolState {
	mode: 0 | 1 = 0; // Manager = 0 / Owner = 1
	assetsFilters: assetsFilters = {
		activeStatus: 'all',
		highRejectRate: false,
		highReconnects: false
	};
	assets: iGetNFTAssetResult = {} as iGetNFTAssetResult;

	poolPackages: iPoolPackagesResult = {} as iPoolPackagesResult;
	selectedPackageID: number = 0;
	selectedPackage: iPoolPackage = {} as iPoolPackage;
	nftStats: iGetNFTStatsResult = {} as iGetNFTStatsResult;
	nftStatsType: eGetNFTStatsType = eGetNFTStatsType.Hourly;
	payouts: iPoolPayoutResult = {} as iPoolPayoutResult;
	earnings: PoolEarningsResult = {} as PoolEarningsResult;
	blockchainStats: iBlockchainStatsResult = {} as iBlockchainStatsResult;
	filterCoinCode: string = '';
	assetViewOnlyStats: iGetNFTStatsResult = {} as iGetNFTStatsResult;
}
export const PoolStore = writable<PoolState>(new PoolState());

export class PoolUIState {
	view: 'workers' | 'earnings' | 'payments' | 'manage' = 'workers';
	loadingPackages: boolean = false;
	loadingAssets: boolean = false;
	gridHeightPreserve: number = 0;
	loadingNftStats: boolean = false;
	nftStatsKey: number = 0;
	blockchainStatsKey: number = 0;
	payoutsKey: number = 0;

	OpenAssetViewOnlyDetails: boolean = false;
	assetViewOnlyStatsKey: number = 0;
	assetViewOnlyStatsType: eGetNFTStatsType = eGetNFTStatsType.Hourly;
	assetViewOnlyAsset: iAccountNFTAsset = {} as iAccountNFTAsset;

	exportResponseType: eResponseType = eResponseType.CSV;
	exportAssetsAssistant: boolean = false;
	exportAssetsAssistantTitle: string = 'Export Workers';
	exportAssetsAssistantType: 'workers' | 'earnings' | 'payments' = 'workers';
	exportDateFrom: string = '';
	exportDateTo: string = '';

	openPackageDetails: boolean = false;
	packageDetailsTab: string = 'Overview';

	openAddDepositWalletWizard: boolean = false;
	addDepositWalletsList: AddressBook.account[] = [];
	addDepositWalletCoinCode: string = '';
	addDepositWalletNetwork: string = '';
	addDepositWalletAccountID: number = 0;

	exportChartsAssistant: boolean = false;
	exportChartsAssistantType: 'dailyCostAll' | 'dailyCost' | 'dailyHashrate' = 'dailyCostAll';
}
export const PoolUIStore = writable<PoolUIState>(new PoolUIState());
export const PoolUIStoreUpdate = async (state: Partial<PoolUIState>, suConfig = { replace: false }): Promise<PoolUIState> => {
	await storeUpdate(PoolUIStore, state, suConfig);
	return get(PoolUIStore) as PoolUIState;
};

export class PoolUIData {
	earningsQuickViewTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Coin', id: 'coinCode' },
		{ text: 'Pending Balance', id: 'balance', customCellID: 'balance', align: 'end' },
		{
			text: '30D Earnings',
			id: 'earning30coin',
			customCellID: 'earning30coin',
			align: 'end'
		}
	];

	workersTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Worker', id: 'internalName', sortable: true },
		{ text: 'Status', id: 'activeStatus', sortable: true, maxWidth: 100 },
		{ text: 'Address', id: 'address', sortable: true },
		{ text: '1H Hashrate', id: 'currentHashrate', format: '~x~ ~hashratePresentation~', suffix: 'H/S', sortable: true, customCellID: 'currentHashrate' },
		{ text: '1D Hashrate', id: 'avgHashrate', format: '~x~ ~hashratePresentation~', suffix: 'H/S', sortable: true, tooltip: 'Rolling 24 hours/EST timezone' },
		{ text: 'Rejection Rate', id: 'rejectRate', sortable: true },
		{ text: 'Last Submit', customCellID: 'lastShare', id: 'lastShare', dataType: 'datetime', cellClass: 'fs80', sortable: true },
		{ text: 'Reconnects', customCellID: 'reconnects', id: 'reconnects', sortable: true }
	];

	paymentsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Date', id: 'transactionDate', dataType: 'datetime', maxWidth: 180, cellClass: 'fs90', sortable: true },
		{ text: 'Coin', id: 'coinCode', maxWidth: 150, sortable: true },
		{ text: 'Amount', id: 'coinAmount', dataType: 'numberFormatted', sortable: true },
		{ text: 'Fiat Value', prefix: '≈', id: 'fiatAmount', dataType: 'currency', sortable: true, tooltip: 'Approximate fiat value at the time of the payout' },
		{ text: 'Pool', id: 'poolTypeID', sortable: true, customCellID: 'poolTypeID' },
		{ text: 'From', id: 'fromWallet', clipboard: true, maxCharacters: 15, truncate: 'center', sortable: true, linkBindKey: 'fromWalletURL', dataType: 'link' },
		{ text: 'To', id: 'toWallet', clipboard: true, maxCharacters: 15, truncate: 'center', sortable: true, linkBindKey: 'toWalletURL', dataType: 'link' },
		{ text: 'Transaction ID', id: 'txID', clipboard: true, maxCharacters: 20, truncate: 'center', sortable: true, linkBindKey: 'txURL', dataType: 'link' }
	];

	earningsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Date', id: 'createDate', dataType: 'datetime', maxWidth: 180, cellClass: 'fs90', sortable: true },
		{ text: 'Coin', id: 'coinCode', maxWidth: 150, sortable: true },
		{ text: 'Coin Amount', id: 'coinAmount', dataType: 'numberFormatted', sortable: true },
		{ text: 'Coin Price', id: 'coinPrice', dataType: 'number', sortable: true },
		{ text: 'Fiat Value', prefix: '≈', id: 'fiatAmount', dataType: 'currency', sortable: true, tooltip: 'Approximate fiat value at the time of the payout' },
		{ text: 'Pool', id: 'poolTypeID', sortable: true, customCellID: 'poolTypeID' },
		{ text: 'Transaction ID', id: 'blockTxID', clipboard: true, maxCharacters: 20, truncate: 'center', sortable: true, linkBindKey: 'blockTxURL', dataType: 'link' }
	];

	depositWalletsTableHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Coin', id: 'coinCode', maxWidth: 150, sortable: true, width: 100 },
		{ text: 'Address', id: 'address', sortable: true, width: 350, linkBindKey: 'url', dataType: 'link', clipboard: true },
		{ text: 'Create Date', id: 'createDate', dataType: 'date', sortable: true },
		{ text: 'Last Amount', id: 'lastAmount', dataType: 'numberFormatted', sortable: true },
		{ text: 'Last Transaction', id: 'lastTransaction', dataType: 'date', sortable: true },
		{ text: '3m Total', id: 'totalAmount3m', dataType: 'numberFormatted', sortable: true },
		{ text: '3m Transactions', id: 'totalTransactions3m', dataType: 'numberFormatted', sortable: true }
	];
}
