import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore } from '../../services/utilities/stores';
import { accountInformation } from '../../services/utilities/stores';

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();

const HelpdeskMethods = {
	ticket: {
		id: -1,
		summary: '',
		BoardID: 1,
		TaskID: 1,
		PriorityID: 3,
		isClosed: false, // pass true when resolving a ticket
		notes: [
			{
				note: '',
				subject: '',
				createBy: '',
				type: 3, // message type
			},
		],
		attachments: [],
		addonData: undefined,
		status: 2,
        zammadSubCategory: 'General',
	},    
	states: {
		loadingTickets: false,
	},
	objects: {
		tickets: [],
        zammadTickets:[],
		boards: [],
		modal: undefined,
		ticketAttachment: undefined,
        groups: []
	},
};

export const HelpdeskInterface = writable(clone(HelpdeskMethods));

export class Helpdesk {
	loadTickets = async (getBoards: boolean = true) => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		const response = await fetch.POSTJSONSILENT('gettickets', {});
		let tickets;
		let zammadTickets;
		let _boards;
		if (response.ok) {
			tickets = await response.json();
			if (tickets) {
				tickets = tickets.sort().reverse();
				//console.log(tickets);
				updateStore.store = HelpdeskInterface;
				updateStore.object = 'objects';
				updateStore.key = 'tickets';
				updateStore.value = tickets == null ? [] : tickets;
				updateStore.update();
			}
		}
        let acc = get(accountInformation);        
  
        const responseZammad =  await fetch.MW('zammadGetTickets', { email: acc.emailAddress });

        // console.log('ZammadTickets:', responseZammad.json());
        if (responseZammad.ok) {
            let zammadResponse = await responseZammad.json(); 
            if (zammadResponse) {
				zammadTickets = zammadResponse.sort().reverse();
				//console.log(tickets);
                
                
                for (let i = 0; i < zammadTickets.length; i++){
                    let obj;
                    obj = {
                        attachments: [],
                        boardID: zammadTickets[i].state_id <= 3 ? 1 : 2 ,
                        closeBy: null,
                        closeDate: zammadTickets[i].close_at,
                        createDate: zammadTickets[i].created_at,
                        id: zammadTickets[i].id,
                        impactName: "",
                        isClosed: false,
                        lastUpdateDate: zammadTickets[i].updated_at.replace('Z', ''),
                        notes: [],
                        prioirtyID: zammadTickets[i].priority_id,
                        status: zammadTickets[i].state_id,
                        statusName: this.getZammadStatusName(zammadTickets[i].state_id),
                        summary: zammadTickets[i].title,
                        taskID: 4,
                    }
                    tickets.push(obj);
                }
                tickets.sort(function(a,b){
                    // Turn your strings into dates, and then subtract them
                    // to get a value that is either negative, positive, or zero.
                    let result = (<any>new Date(b.lastUpdateDate) - <any>new Date(a.lastUpdateDate));
                    return result;
                });

				updateStore.store = HelpdeskInterface;
				updateStore.object = 'objects';
				updateStore.key = 'tickets';
				updateStore.value = tickets;
				updateStore.update();
			}
        }
        console.log('ZammadTicketsAfter:', tickets);
		if (getBoards) {
			const boards = await fetch.POSTJSONSILENT('getTicketBoards', {});
			if (boards.ok) {
				_boards = await boards.json();
				if (_boards) {
					updateStore.store = HelpdeskInterface;
					updateStore.object = 'objects';
					updateStore.key = 'boards';
					updateStore.value = _boards;
					updateStore.update();
				}
			}
		}
        let zammadField = {
            ID: "4", 
            Value: 'Mining Issue'
        };
        _boards[0].tasks.push(zammadField);
        return { boards: _boards, tickets: tickets, zammadTickets: zammadTickets };
	};

	submitTicket = async (ticketObj?) => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		let passObj;
		if (!ticketObj) {
			let addonData;
			let _account = get(accountInformation);

			addonData = {
				uid: _account.uid,
				cid: _account.cid,
				customerName: _account.customerName,
				firstName: _account.firstName,
				escrow: _account.escrow,
				kycApproved: _account.kycApproved,
			};
			let mergedAddonData = Object.assign(addonData, _HelpdeskInterface.ticket.addonData);

			if (mergedAddonData) {
				let addonDataString = JSON.stringify(mergedAddonData, null, '\t');
				addonDataString = addonDataString.replace(/[{}]/g, '');
				addonDataString = addonDataString.replace(/\s\s+/g, ' ');

				_HelpdeskInterface.ticket.notes[0].note = addonDataString.trim();
				_HelpdeskInterface.ticket.notes[0].subject = 'Customer Information';
				_HelpdeskInterface.ticket.notes[0].type = 2; // private note only admin sees
			}

			_HelpdeskInterface.ticket.status = 2;

			passObj = _HelpdeskInterface.ticket;
		} else {
			let _account = get(accountInformation);
			_HelpdeskInterface.ticket.notes[0].subject = _account.customerName + ' ' + _account.firstName; // use subject key for createby user (for now)
			passObj = clone(ticketObj); // clone because status key is binded as data bind required by api, will cause issues with status key as update parameter
			passObj.notes.push(_HelpdeskInterface.ticket.notes[0]); // binded to textarea on edit
			passObj.status = 3;
		}
        if (_HelpdeskInterface.ticket.TaskID == 4){
            console.log('zammad');
        }
        
		if (_HelpdeskInterface.objects.ticketAttachment && _HelpdeskInterface.objects.ticketAttachment.accepted.FILES) {
			for (let f in _HelpdeskInterface.objects.ticketAttachment.accepted.FILES.acceptedFiles) {
				let file = _HelpdeskInterface.objects.ticketAttachment.accepted.FILES.acceptedFiles[f];
				let fileBuffer: any = await this.readFileAsync(file);
				let cleanfileBuffer = fileBuffer.split(',')[1];
				passObj.attachments.push({
					id: -1,
					filename: file.name,
					name: file.name,
					notes: '',
					data: encodeURIComponent(cleanfileBuffer), //blob
				});
			}
		}
        this.zammadSend(passObj);
        // console.log(passObj);
        
        return ;

		const response = await fetch.POSTJSON('addTicket', passObj);
		if (response.ok) {
			let modalData = {
				id: 1,
				open: true,
				type: 'success',
				title: 'Ticket Submitted Successfully',
			};
			updateStore.store = HelpdeskInterface;
			updateStore.object = 'objects';
			updateStore.key = 'modal';
			updateStore.value = modalData;
			updateStore.update();
		}
		//returns ticketID
	};

	resolveTicket = async (ticketObj) => {
		let passObj = clone(ticketObj);
		if (passObj) {
			passObj.isClosed = true;
			passObj.status = 3;
			passObj.attachments = [];
			passObj.notes = [];
			const response = await fetch.POSTJSON('addTicket', passObj);
			if (response.ok) {
				let modalData = {
					id: 1,
					open: true,
					type: 'success',
					title: 'Ticket is now resolved',
				};
				updateStore.store = HelpdeskInterface;
				updateStore.object = 'objects';
				updateStore.key = 'modal';
				updateStore.value = modalData;
				updateStore.update();
			}
		}
	};

	handleFilesSelect = async (event) => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		let ev = event.detail;
		const { acceptedFiles, fileRejections } = event.detail;

		let files = {
			accepted: undefined,
			rejected: undefined,
		};

		if (_HelpdeskInterface.objects.ticketAttachment && _HelpdeskInterface.objects.ticketAttachment.accepted) {
			files.accepted = _HelpdeskInterface.objects.ticketAttachment.accepted;
		}

		if (files && files.accepted) {
			files.accepted = [...files.accepted, ...acceptedFiles];
		} else {
			files.accepted = [...acceptedFiles];
		}
		if (files.accepted) {
			let f;
			if (ev.event.target.nodeName != 'INPUT') {
				f = ev.event.target.querySelector('INPUT').files;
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

		//console.log(_HelpdeskInterface);
		HelpdeskInterface.update((value) => (value = _HelpdeskInterface));
	};

	handleRemoveFile = (e, index) => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		let files = _HelpdeskInterface.objects.ticketAttachment;

		files.accepted.splice(index, 1);
		files.accepted = [...files.accepted];

		_HelpdeskInterface.objects.ticketAttachment = files;
		HelpdeskInterface.update((value) => (value = _HelpdeskInterface));
	};

	exitTicket = async () => {
		const _HelpdeskMethods = clone(HelpdeskMethods);

		await this.loadTickets(false);

		multiUpdateStore.store = HelpdeskInterface;
		multiUpdateStore.set = [
			{ object: 'ticket', value: _HelpdeskMethods.ticket },
			{ object: 'objects', key: 'ticketAttachment', value: _HelpdeskMethods.objects.ticketAttachment },
			{ object: 'objects', key: 'modal', value: _HelpdeskMethods.objects.modal },
		];
		multiUpdateStore.update();
	};

	readFileAsync = async (file) => {
		return new Promise((resolve, reject) => {
			let reader = new FileReader();

			reader.onload = () => {
				resolve(reader.result);
			};

			reader.onerror = reject;

			reader.readAsDataURL(file);
		});
	};

	// Zammad API

	zammadGroups = async () => {
   		const response = await fetch.fetch('https://cors-anywhere.herokuapp.com/https://zammad-staging.wattum.pro/api/v1/groups', {
			method: 'GET',
            headers: {
                origin: 'x-requested-with',
				Authorization: 'Bearer gRMVqBUoR2wVaC8iHeJEFO8L7DkUn8hGXUwPNUawne0',
			},
		});

		if (response.ok) {
			let groups = await response.json();
            updateStore.store = HelpdeskInterface;
            updateStore.object = 'objects';
            updateStore.key = 'groups';
            updateStore.value = groups;
            updateStore.update();

			console.log(groups);
            return groups;
		}
	};

    zammadSend = async(data) => {
        let acc = get(accountInformation);
        console.log(acc);
        let images ="";
        if (data.attachments.length > 0){
            let type;
            for (let i = 0; i < data.attachments.length; i++){
                type = data.attachments[i].filename.split('.').pop();
                images += '<br><img src="data:image/'+type+';base64, '+data.attachments[i].data+'">';
            }
        }
        let passObj = { 
            "title": data.summary,
            "group": data.zammadSubCategory,
            "Group": data.zammadSubCategory,
            "customer_id": "guess:"+acc.emailAddress,
            "article": {
               "body": data.summary+''+images,
            //    "type": "note",
               "internal": false
            }
         }
         const response = await fetch.fetch('https://cors-anywhere.herokuapp.com/https://zammad-staging.wattum.pro/api/v1/tickets', {
			method: 'POST',
            headers: {
                origin: 'x-requested-with',
				Authorization: 'Bearer gRMVqBUoR2wVaC8iHeJEFO8L7DkUn8hGXUwPNUawne0',
			},
            body: JSON.stringify(passObj)
		});
        if (response.ok) {
            console.log(response);
        }
    }

    getZammadStatusName = (data) => {
        switch (data) {
            case 1:
            case 2: // "open";
            case 3: //  "pending reminder";
                return "New";
                break;     
            case 4: // "closed";
            case 5: // "merged";
            case 6: // "removed";
            case 7: // "pending close";
                return "Resolved";
                break;
            default:
                return "new";
                break;
        }
    }
     
}
