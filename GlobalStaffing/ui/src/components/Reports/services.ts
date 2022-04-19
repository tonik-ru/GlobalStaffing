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
    objects: {
    }
}
export const ReportsInterface = writable(clone(ReportsMethods));

export class Reports {

    init = async () => {
        let request = await fetch.POSTJSON("getReports");
        if (request.ok) {
            let reports = await request.json();
            
        }
    }

    loadReport = async () => {  
    }


   
}