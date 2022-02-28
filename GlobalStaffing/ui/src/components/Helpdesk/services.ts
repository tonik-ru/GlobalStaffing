import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore } from '../../services/utilities/stores'

const updateStore = new UpdateStore;

const HelpdeskMethods = {
    states: {
        loadingTickets: false
    },
    objects: {
        tickets : [],
        modal : undefined,
        ticketAttachment: undefined
    }
}
export const HelpdeskInterface = writable(clone(HelpdeskMethods));

export class Helpdesk {

    loadTickets = async () => {
        const _HelpdeskInterface = get(HelpdeskInterface);
        const response = await fetch.POSTJSONSILENT("gettickets", {});
        const boards = await fetch.POSTJSONSILENT("GetTicketBoards", {});
        if (response.ok) {
            let tickets = await response.json();
            console.log(tickets);
                
            updateStore.store = HelpdeskInterface;
            updateStore.object = "objects";
            updateStore.key = "tickets";
            updateStore.value = tickets;
            updateStore.update();
        }
        if (boards.ok) {
            console.log(await boards.json())
        }
    }

    submitTicket = async (id?) => {
        const _HelpdeskInterface = get(HelpdeskInterface);
		const ticketID = id ? id : -1;
		alert("submit")
       // const response = await fetch.POSTJSON("addTicket", {id:ticketID});
    }

	handleFilesSelect = async (event) => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		let ev = event.detail;
		const { acceptedFiles, fileRejections } = event.detail;
		
		let files = {
			accepted: undefined,
			rejected: undefined
		}
	
		if (_HelpdeskInterface.objects.ticketAttachment &&  _HelpdeskInterface.objects.ticketAttachment.accepted) {
			files.accepted = _HelpdeskInterface.objects.ticketAttachment.accepted
		}

		if (files && files.accepted) {
			files.accepted = [...files.accepted, ...acceptedFiles];
		} else {
			files.accepted = [...acceptedFiles];
		}
		if (files.accepted) {
			let f;
			if (ev.event.target.nodeName != "INPUT") {
				f = ev.event.target.querySelector("INPUT").files;
			} else {
				f = ev.event.target.files;
			}
			files.accepted.FILES = event.detail; // WILL ONLY UPLOAD IF "FILES" OBJECT IS ADDED
		}

		if (files && files.rejected) {
			files.rejected = [...files.rejected, ...fileRejections];
		} else { 
			files.rejected = [...fileRejections];
		}
		
		_HelpdeskInterface.objects.ticketAttachment = files;

		console.log(_HelpdeskInterface);
		HelpdeskInterface.update(value => value = _HelpdeskInterface);
		
	}

    handleRemoveFile = (e, index) => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		let files = _HelpdeskInterface.objects.ticketAttachment;

		files.accepted.splice(index, 1);
		files.accepted = [...files.accepted];


		_HelpdeskInterface.objects.ticketAttachment = files;


		HelpdeskInterface.update(value => value = _HelpdeskInterface);
    }
}
