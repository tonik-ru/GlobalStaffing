import { eFileTypes } from '$lib/services/misc/types';
import { writable, get } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, storeUpdate, UpdateStore } from '$lib/services/utilities/stores';
import { generatePDFfromBlob, generateCSVFile, generateExcelFile } from '$lib/services/utilities/general';
import { ModalCreate } from '../modals/modalHandler';

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();
const modal = new ModalCreate();

const ReportsMethods = {
	ui: {
		loading: false
	},
	reports: {
		types: [] as any[],
		buildType: 0,
		buildUI: undefined as any,
		generateType: 3,
		downloadType: eFileTypes.CSV,
		selectedType: '1'
	},
	generatedReports: undefined as any,
	objects: {}
};

export const ReportsFactory = {
	activity: {
		id: 3,
		name: 'Activity',
		criteriasID: {
			Wallet: 1,
			From: 2,
			To: 3,
			Type: 4,
			Profile: 5,
			Status: 6,
			TXID: 7
		}
	}
};

export type passBuild = {
	id: number;
	customerID: number;
	creterias: Array<any>;
};

export const ReportsInterface = writable(clone(ReportsMethods));

export class Reports {
	init = async () => {
		const request = await fetch.POSTJSONSILENT('getReports', {});
		if (request.ok) {
			try {
				const reports = await request.json();
				if (reports && reports.length > 0) {
					updateStore.store = ReportsInterface;
					updateStore.object = 'reports';
					updateStore.key = 'types';
					updateStore.value = reports;
					await updateStore.update();
				}
			} catch (error) {
				throw new Error('Error parsing reports getReports response. Bad response.');
			}
		}
	};

	loadReport = async () => {
		//
	};

	buildUI = async () => {
		const _ReportsMethods = clone(ReportsMethods);
		const _ReportsInterface = get(ReportsInterface);

		multiUpdateStore.store = ReportsInterface;
		multiUpdateStore.set = [{ object: 'generatedReports', value: _ReportsMethods.generatedReports }];
		await multiUpdateStore.update();

		const reportTypeIndex = _ReportsInterface.reports.buildType;

		multiUpdateStore.store = ReportsInterface;
		multiUpdateStore.set = [
			{ object: 'reports.buildUI', value: _ReportsInterface.reports.types[reportTypeIndex] },
			{ object: 'reports', value: _ReportsInterface.reports }
		];
		await multiUpdateStore.update();

		return _ReportsInterface;
	};

	generate = async (passBuildUI?: passBuild) => {
		const _ReportsInterface = get(ReportsInterface);
		let Report;
		let customerID: number | undefined = undefined;
		if (!passBuildUI) {
			multiUpdateStore.store = ReportsInterface;
			multiUpdateStore.set = [{ object: 'ui.loading', value: true }];
			multiUpdateStore.update();
			Report = _ReportsInterface.reports.buildUI;
		} else {
			Report = passBuildUI;
			customerID = passBuildUI.customerID;
		}

		const request = await fetch.POSTJSONSILENT('runReport', { responseType: 1, Report, customerID });
		if (request.ok) {
			const res = await request.json();
			let resParsed: string | string[];
			if (res) {
				resParsed = JSON.parse(res);
				console.log(resParsed);
				if (Array.isArray(resParsed)) {
					resParsed = resParsed[0];
				}
			} else {
				resParsed = '';
			}
			multiUpdateStore.store = ReportsInterface;
			multiUpdateStore.set = [
				{ object: 'generatedReports', value: resParsed },
				{ object: 'ui.loading', value: false }
			];
			await multiUpdateStore.update();
		} else {
			multiUpdateStore.store = ReportsInterface;
			multiUpdateStore.set = [{ object: 'ui.loading', value: false }];
			await multiUpdateStore.update();
		}
	};

	download = async () => {
		const _ReportsInterface = get(ReportsInterface);
		debugger
		const request = await fetch.POSTJSON('runReport', { responseType: _ReportsInterface.reports.downloadType, Report: _ReportsInterface.reports.buildUI });
		if (request.ok) {
			const res = await request.json(),
				type = _ReportsInterface.reports.downloadType,
				filename = 'Report - ' + _ReportsInterface.reports.types[_ReportsInterface.reports.buildType]['name'];

			if (type == eFileTypes.PDF) {
				generatePDFfromBlob(res, filename);
			} else if (type == eFileTypes.CSV || type == eFileTypes.TAB) {
				generateCSVFile(res);
			} else if (type == eFileTypes.EXCEL) {
				generateExcelFile(res, filename);
			}
		}
	};

	clearStore = async () => {
		const _ReportsMethods = clone(ReportsMethods);
		updateStore.store = ReportsInterface;
		updateStore.value = _ReportsMethods;
		updateStore.update();
	};
}

export const reportsGasExternalDownload = async (from:string, to:string) => {
	let _ReportsInterface = get(ReportsInterface);
	const reports = new Reports();
	await reports.init();
	_ReportsInterface = get(ReportsInterface);
	const gasTypeIndex = _ReportsInterface.reports.types.findIndex(i=>i.id === 16);
	_ReportsInterface.reports.buildType = gasTypeIndex;
	_ReportsInterface = await reports.buildUI();
	_ReportsInterface.reports.buildUI.creterias[0].value = from;
	_ReportsInterface.reports.buildUI.creterias[1].value = to;

	await reports.download();
}
