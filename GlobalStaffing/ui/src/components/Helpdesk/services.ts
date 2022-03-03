import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore } from '../../services/utilities/stores'
import {accountInformation} from '../../services/utilities/stores'

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;

const HelpdeskMethods = {
	ticket: {
		id: -1,
		summary: "",
		BoardID: 1,
		TaskID: 1,
		PriorityID: 3,
		isClosed: false, // pass true when resolving a ticket
		notes: [
			{
				note: "",
				subject: "",
				createBy: "",
				type: 3 // message type
			}
		],
		attachments: [],
		addonData: {
			uid: 0,
			cid: 0,
			username: "",
			customerName: "",
			kycApproved: true,
			escrow: 0,
			isMasterUser: false,
			transactionID: 0,
			walletID:0
		}
	},
    states: {
        loadingTickets: false
    },
    objects: {
		tickets: [],
		boards: [],
        modal : undefined,
        ticketAttachment: undefined
    }
}
export const HelpdeskInterface = writable(clone(HelpdeskMethods));

export class Helpdesk {

    loadTickets = async () => {
        const _HelpdeskInterface = get(HelpdeskInterface);
        const response = await fetch.POSTJSONSILENT("gettickets", {});
        const boards = await fetch.POSTJSONSILENT("getTicketBoards", {});
        if (response.ok) {
			let tickets = await response.json();
			if (tickets) {
				tickets = tickets.sort().reverse();
				console.log(tickets);
				updateStore.store = HelpdeskInterface;
				updateStore.object = "objects";
				updateStore.key = "tickets";
				updateStore.value = tickets == null ? [] : tickets;
				updateStore.update();
			}
        }
		if (boards.ok) {
			let _boards = await boards.json();
			console.log(_boards)
			if (_boards) {
				updateStore.store = HelpdeskInterface;
				updateStore.object = "objects";
				updateStore.key = "boards";
				updateStore.value = _boards;
				updateStore.update();
			}
		}
    }

    submitTicket = async (ticketObj?) => {
		const _HelpdeskInterface = get(HelpdeskInterface);

		let passObj;
		if (!ticketObj) {
			let addonData = _HelpdeskInterface.ticket.addonData;
			let addonDataString = JSON.stringify(addonData, null, '\t');
			addonDataString = addonDataString.replace(/[{}]/g, '');
			addonDataString = addonDataString.replace(/\s\s+/g, ' ');
	
			_HelpdeskInterface.ticket.notes[0].note = addonDataString.trim();
			_HelpdeskInterface.ticket.notes[0].subject = "Customer Information";
			_HelpdeskInterface.ticket.notes[0].type = 2 // private note only admin sees

			passObj = _HelpdeskInterface.ticket;
		} else {
			let _account = get(accountInformation);
			_HelpdeskInterface.ticket.notes[0].subject = _account.customerName + " " + _account.firstName; // use subject key for createby user (for now)
			passObj = clone(ticketObj); // clone because status key is binded as data bind required by api, will cause issues with status key as update parameter
			passObj.notes.push(_HelpdeskInterface.ticket.notes[0]); // binded to textarea on edit
			passObj.status = 3;

		}

		if (_HelpdeskInterface.objects.ticketAttachment  && _HelpdeskInterface.objects.ticketAttachment.accepted.FILES) {
			for (let f in _HelpdeskInterface.objects.ticketAttachment.accepted.FILES.acceptedFiles) {
				let file = _HelpdeskInterface.objects.ticketAttachment.accepted.FILES.acceptedFiles[f];
				let fileBuffer: any = await this.readFileAsync(file);
				let cleanfileBuffer = fileBuffer.split(",")[1];
				passObj.attachments.push({
					id: -1,
					filename: file.name,
					name: file.name,
					notes: "",
					data: encodeURIComponent(cleanfileBuffer) //blob
				})
			}
			
		}

		console.log(passObj);
		
// 		var reader = new FileReader();
//   reader.addEventListener('load', readFile);
//   reader.readAsText(file);

		// if (_KYCInterface.objects.EINDocument && _KYCInterface.objects.EINDocument.accepted && _KYCInterface.objects.EINDocument.accepted.FILES) {
		// 		for (let i = 0; i < _KYCInterface.objects.EINDocument.accepted.FILES.event.target.files.length; i++) {
		// 			let data = await new FormData();
		// 			data.append('file', _KYCInterface.objects.EINDocument.accepted.FILES.event.target.files[i]);
		// 			data.append('type', "4");
		// 			const upload = await fetch.POSTFILE("SaveKYCdoc",data);

		// 		}
		// 	}

		const response = await fetch.POSTJSON("addTicket", passObj);
		if (response.ok) {
			let modalData = {
				id: 1,
				open: true,
				type: "success",
				title: "Ticket Submitted Successfully"
			}
			updateStore.store = HelpdeskInterface;
			updateStore.object = "objects";
			updateStore.key = "modal";
			updateStore.value = modalData;
			updateStore.update();
		}
		//returns ticketID
	}

	resolveTicket = async (ticketObj) => {
		let passObj = clone(ticketObj);
		if (passObj) {
			passObj.isClosed = true;
			passObj.status = 3;
			passObj.attachments = [];
			passObj.notes = [];
			const response = await fetch.POSTJSON("addTicket", passObj);
			if (response.ok) {
				let modalData = {
					id: 1,
					open: true,
					type: "success",
					title: "Ticket is now resolved"
				}
				updateStore.store = HelpdeskInterface;
				updateStore.object = "objects";
				updateStore.key = "modal";
				updateStore.value = modalData;
				updateStore.update();
			}
		}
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
	
	exitTicket = () => {
		const _HelpdeskMethods = clone(HelpdeskMethods);

		multiUpdateStore.store = HelpdeskInterface;
		multiUpdateStore.set = [
			{object: "ticket", value:_HelpdeskMethods.ticket},
			{object: "objects", key:"modal", value:_HelpdeskMethods.objects.modal}
		]
		multiUpdateStore.update();
	}

 	readFileAsync = async (file) => {
		return new Promise((resolve, reject) => {
			let reader = new FileReader();

			reader.onload = () => {
			resolve(reader.result);
			};

			reader.onerror = reject;

			reader.readAsDataURL(file);
		})
	}
}
