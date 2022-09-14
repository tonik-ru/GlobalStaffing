import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore } from '../../services/utilities/stores';
import { generatePDFfromBlob, generateCSVFile, generateExcelFile } from '../../services/utilities/general';

import { ModalCreate } from '../modals/modalHandler';

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;

const ReportsMethods = {
    ui: {
        loading:false
    },
    reports: {
        types: [],
        buildType: undefined,
        buildUI: undefined,
        generateType: 3,
        downloadType: 3,
        selectedType: "1",
        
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
        const _ReportsMethods = clone(ReportsMethods);
        const _ReportsInterface = get(ReportsInterface);

        multiUpdateStore.store = ReportsInterface;
		multiUpdateStore.set = [
            { object: 'generatedReports', value: _ReportsMethods.generatedReports },
        ];
		multiUpdateStore.update();



     
        
        const reportTypeIndex = _ReportsInterface.reports.buildType;

        updateStore.store = ReportsInterface;
        updateStore.object = "reports";
        updateStore.key = "buildUI";
        updateStore.value = _ReportsInterface.reports.types[reportTypeIndex];
        updateStore.update();

        // let index = _ReportsInterface.reports.buildUI.creterias.findIndex((e) => { return e.dataType == 4 });
        // if (index >= 0){
        //     _ReportsInterface.reports.buildUI.creterias[index].value = _ReportsInterface.reports.buildUI.creterias[index].dataValues[0].ID;
        //     updateStore.store = ReportsInterface;
        //     updateStore.object = "reports";
        //     updateStore.key = "buildUI.creterias";
        //     updateStore.value = _ReportsInterface.reports.buildUI.creterias;
        //     updateStore.update();
        // }
    }

    generate = async () => {
        const _ReportsInterface = get(ReportsInterface);
        multiUpdateStore.store = ReportsInterface;
        multiUpdateStore.set = [
            {object: "ui.loading", value:true}
        ];
        multiUpdateStore.update();
        let request = await fetch.POSTJSON("runReport", { responseType: 1, Report: _ReportsInterface.reports.buildUI});
        if (request.ok) {
            let res = await request.json();
            let resParsed = undefined;
            if (res) {
                resParsed = JSON.parse(res);
                if (Array.isArray(resParsed)) {
                    resParsed = resParsed[0];
                }
            } else {
                resParsed = "";
            }
            // if (res) {
            //     resParsed = JSON.parse(res);
    
            //     if (resParsed.Items && resParsed.Items.length) {
            //         resParsed.Items = resParsed.Items.map(i => i.Values);
            //     }
                
            // } else {
            //     resParsed = ""
            // }
            console.log(resParsed);
            multiUpdateStore.store = ReportsInterface;
            multiUpdateStore.set = [
                { object: "generatedReports", value: resParsed },
                { object: "ui.loading", value: false }
            ];
            multiUpdateStore.update();
        } else {
            multiUpdateStore.store = ReportsInterface;
            multiUpdateStore.set = [
                {object: "ui.loading", value:false}
            ];
        }
    }

    download = async () => {
        const _ReportsInterface = get(ReportsInterface);
        let request = await fetch.POSTJSON("runReport", { responseType: _ReportsInterface.reports.downloadType, Report: _ReportsInterface.reports.buildUI });
        if (request.ok) {
            let res = await request.json();
            let type = _ReportsInterface.reports.downloadType;
            let filename = "Report - "+_ReportsInterface.reports.types[_ReportsInterface.reports.buildType]['name'];

             if (type == 2) {
                generatePDFfromBlob(res, filename);         
            } else if (type == 3) {
                generateCSVFile(res);
            } else if (type == 4) {
                generateCSVFile(res);
            } else if (type == 5) {
                generateExcelFile(res, filename);
            }
        }
    }

    clearStore = async () => {
        const _ReportsMethods = clone(ReportsMethods);
        updateStore.store = ReportsInterface;
           updateStore.value = _ReportsMethods;
        updateStore.update();
    }
   
}