import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore, themeID } from '../../services/utilities/stores';
import { accountInformation } from '../../services/utilities/stores';
import { URLParams, isProduction } from '../../services/utilities/general';
import { ModalCreate } from '../modals/modalHandler';

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();

const modal = new ModalCreate();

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
        zammadSubCategory: 1,
        minerInformation: '',
        platform: "SCE",
        assetID: 0,
	},    
	states: {
		loadingTickets: false,
        viewTicket: false,
        viewTicketLoaded: false,
	},
	objects: {
		tickets: [],
        zammadTickets:[],
		boards: [],
		modal: undefined,
		ticketAttachment: undefined,
        groups: [],
        ticket: {
            index: -1,
            id: -1,
            summary: '',
            statusName: 0,
            notes: [
                {
                    note: '',
                    subject: '',
                    createBy: '',
                    type: 3, // message type
                    createDate: '',
                },
            ],
            createDate: '',
            closeDate: '',
            lastUpdateDate: '',
            isClosed: false, 

        },
	},
};

export const HelpdeskInterface = writable(clone(HelpdeskMethods));

export class Helpdesk {
    themeID = get(themeID);

    getBoards = async () => {
       
        const boards = await fetch.POSTJSONSILENT('getTicketBoards', {});
        if (boards.ok) {
            let _boards = await boards.json();
            if (_boards) {
                if (this.themeID == 5 && !isProduction) {
                    let zammadField = {
                        ID: "4", 
                        Value: 'Mining Issue'
                    };
                    _boards[0].tasks.push(zammadField);
                }

                updateStore.store = HelpdeskInterface;
                updateStore.object = 'objects';
                updateStore.key = 'boards';
                updateStore.value = _boards;
                updateStore.update();
            }
            return { boards: _boards}
        }
		
    }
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

                for (let i = 0; i < tickets.length; i++){
                    if (tickets[i].platform == 3){
                        tickets[i].statusName = this.getZammadStatusName(Number(tickets[i].statusName));
                    }
                }
				
				updateStore.store = HelpdeskInterface;
				updateStore.object = 'objects';
				updateStore.key = 'tickets';
				updateStore.value = tickets == null ? [] : tickets;
				updateStore.update();
			}
		}
        
		if (getBoards) {
			const boards = await fetch.POSTJSONSILENT('getTicketBoards', {});
			if (boards.ok) {
				_boards = await boards.json();
                if (_boards) {
                    if (this.themeID == 5 && !isProduction) {
                        let zammadField = {
                            ID: "4", 
                            Value: 'Mining Issue'
                        };
                        _boards[0].tasks.push(zammadField);
                    }

					updateStore.store = HelpdeskInterface;
					updateStore.object = 'objects';
					updateStore.key = 'boards';
					updateStore.value = _boards;
					updateStore.update();
				}
			}
		}
        
        return { boards: _boards, tickets: tickets, zammadTickets: zammadTickets };
	};

    viewTicket = async(e) => {
        const _HelpdeskInterface = get(HelpdeskInterface);

        const _HelpdeskMethods = clone(HelpdeskMethods);
        multiUpdateStore.store = HelpdeskInterface;
		multiUpdateStore.set = [
            { object: 'objects', key: 'ticket', value: _HelpdeskMethods.objects.ticket },
            { object: 'ticket', value: _HelpdeskMethods.ticket }
		];
		multiUpdateStore.update();
        

        const response = await fetch.POSTJSON('gettickets', {liveSearch: true, platformId: _HelpdeskInterface.objects.tickets[e].platform, Id: _HelpdeskInterface.objects.tickets[e].taskID});
        if (response.ok) {
			let tickets = await response.json();
            if(tickets.length > 0){
                tickets[0].index = e;

                updateStore.store = HelpdeskInterface;
                updateStore.object = 'objects';
                updateStore.key = 'ticket';
                updateStore.value = tickets[0];
                updateStore.update();
            }else{
                _HelpdeskInterface.objects.tickets[e].index = e;
                updateStore.store = HelpdeskInterface;
                updateStore.object = 'objects';
                updateStore.key = 'ticket';
                updateStore.value = _HelpdeskInterface.objects.tickets[e];
                updateStore.update();
            }
           
        }else{
            _HelpdeskInterface.objects.tickets[e].push({'index': e});
            updateStore.store = HelpdeskInterface;
            updateStore.object = 'objects';
            updateStore.key = 'ticket';
            updateStore.value = _HelpdeskInterface.objects.tickets[e];
            updateStore.update();
        }
        
        multiUpdateStore.store = HelpdeskInterface;
        multiUpdateStore.set = [
            {object: "states.viewTicket", value: true},
            {object: "states.viewTicketLoaded", value: true}
        ];
        multiUpdateStore.update();

        return _HelpdeskInterface.objects.tickets[e];
    }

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
            if(_HelpdeskInterface.ticket.addonData !== undefined){
                if(_HelpdeskInterface.ticket.addonData.zammad !== undefined){
                    _HelpdeskInterface.ticket.summary =_HelpdeskInterface.ticket.summary+
                        "\n"+"\n"+_HelpdeskInterface.ticket.minerInformation+
                        "\n"+"\n"+'Reason: '+_HelpdeskInterface.ticket.addonData.zammad.reason;
    
                   // delete _HelpdeskInterface.ticket.addonData.zammad;
                }
            }            

			_HelpdeskInterface.ticket.status = 2;

			passObj = _HelpdeskInterface.ticket;
		} else {
            let _account = get(accountInformation);
			_HelpdeskInterface.ticket.notes[0].subject = _account.customerName + ' ' + _account.firstName; // use subject key for createby user (for now)
            passObj = clone(ticketObj); // clone because status key is binded as data bind required by api, will cause issues with status key as update parameter
            if (passObj.attachments.length) {
                passObj.attachments = [];
            }
            passObj.notes.push(_HelpdeskInterface.ticket.notes[0]); // binded to textarea on edit
            passObj.status = 3;           
			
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
					data: cleanfileBuffer, //blob
				});
			}
		}
        // console.log(_HelpdeskInterface.ticket, passObj);
        // return       
       
        
        const response = await fetch.POSTJSON('addTicket', passObj);
        if (response.ok) {
            // let modalData = {
            //     id: 1,
            //     open: true,
            //     type: 'success',
            //     title: 'Ticket Submitted Successfully',
            // };
            // updateStore.store = HelpdeskInterface;
            // updateStore.object = 'objects';
            // updateStore.key = 'modal';
            // updateStore.value = modalData;
            // updateStore.update();
            modal.modalType = 'Success';
			modal.modalOpen = true;
            modal.modalTitle = 'Ticket Submitted Successfully';
            modal.modalOnClose = () => {
                multiUpdateStore.store = HelpdeskInterface;
                // UPDATE helpdesk modal store open value here and it will close the popup after sucess modal is closed
                multiUpdateStore.set = [
                    { object: "states.viewTicket", value: false},
                    { object: "states.viewTicketLoaded", value: false}
                ];
                multiUpdateStore.update();
            }
			modal.create();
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

	exitTicket = async (e = 'default') => {
        const _HelpdeskMethods = clone(HelpdeskMethods);
       
        if(e !== 'modal'){
            await this.loadTickets(false);
        }
        


		multiUpdateStore.store = HelpdeskInterface;
		multiUpdateStore.set = [
            { object: 'ticket', value: _HelpdeskMethods.ticket },
			{ object: 'objects', key: 'ticketAttachment', value: _HelpdeskMethods.objects.ticketAttachment },
			{ object: 'objects', key: 'ticket', value: _HelpdeskMethods.objects.ticket },
			{ object: 'states', value: _HelpdeskMethods.states },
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

	
    /*
	zammadGroups = async () => {
        const response = await fetch.MW('zammadGetTickets/zammadGetTicketsGroups');
        // const response = await fetch.fetch('https://cors-anywhere.herokuapp.com/https://zammad-staging.wattum.pro/api/v1/groups', {
            // 	method: 'GET',
            //     headers: {
                //         origin: 'x-requested-with',
                // 		Authorization: 'Bearer gRMVqBUoR2wVaC8iHeJEFO8L7DkUn8hGXUwPNUawne0',
                // 	},
                // });
                let zammadResponse = await response.json(); 
                
                if (zammadResponse) {
            if (zammadResponse.code == 200){
                 
                updateStore.store = HelpdeskInterface;
                updateStore.object = 'objects';
                updateStore.key = 'groups';
                updateStore.value = zammadResponse.data;
                updateStore.update();

                // console.log(zammadResponse.data);
                return zammadResponse.data;
            }
			
		}
	};
    */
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
    };

    setURL = async (e) => {
        let _URLParams = new URLParams;
        _URLParams.set(e.option, e.value);
        _URLParams.push();
    }
    deleteURL = async (e) => {
        let _URLParams = new URLParams;
        _URLParams.delete(e);
        _URLParams.push();
    }
    getParams = async () => {
        let _URLParams = new URLParams;
        return _URLParams.getParams();
    }


     
}
