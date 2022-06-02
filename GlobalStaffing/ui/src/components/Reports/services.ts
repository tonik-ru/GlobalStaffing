import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore } from '../../services/utilities/stores';

import { ModalCreate } from '../modals/modalHandler';

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;

const ReportsMethods = {
    ui: {
    },
    reports: {
        types: [],
        buildType: undefined,
        buildUI: undefined,
        generateType: 3
        
    },
    generatedReports : undefined,
    objects: {
    }
}
export const ReportsInterface = writable(clone(ReportsMethods));

export class Reports {

    init = async () => {
        let request = await fetch.POSTJSON("getReports", {});
        if (request.ok) {
            let reports = await request.json();
            if (reports && reports.length > 0) {
                updateStore.store = ReportsInterface;
                updateStore.object = "reports";
                updateStore.key = "types";
                updateStore.value = reports;
                updateStore.update();
            }
        }
    }

    loadReport = async () => {  
    }

    buildUI = async () => {
        const _ReportsInterface = get(ReportsInterface);
        const reportTypeIndex = _ReportsInterface.reports.buildType;

        updateStore.store = ReportsInterface;
        updateStore.object = "reports";
        updateStore.key = "buildUI";
        updateStore.value = _ReportsInterface.reports.types[reportTypeIndex];
        updateStore.update();

        
    }

    generate = async () => {
        const _ReportsInterface = get(ReportsInterface);
        let request = await fetch.POSTJSON("runReport", { responseType: 1, Report: _ReportsInterface.reports.buildUI });
        if (request.ok) {
            let res = await request.json();
            let resParsed = JSON.parse(res);
            if (Array.isArray(resParsed)) {
                resParsed = resParsed[0];
            } 

            if (resParsed.Items && resParsed.Items.length) {
                resParsed.Items = resParsed.Items.map(i => i.Values);
            }
            
            console.log(resParsed);
            multiUpdateStore.store = ReportsInterface;
            multiUpdateStore.set = [
                {object: "generatedReports", value:resParsed}
            ];
            multiUpdateStore.update();
        }
    }


   
}