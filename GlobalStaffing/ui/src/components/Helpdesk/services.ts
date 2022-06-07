import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore, themeID } from '../../services/utilities/stores';
import { accountInformation } from '../../services/utilities/stores';
import { URLParams, isProduction } from '../../services/utilities/general';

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
        groups: [],
	},
};

export const HelpdeskInterface = writable(clone(HelpdeskMethods));

export class Helpdesk {
    themeID = get(themeID);

    loadTickets = async (getBoards: boolean = true) => {
        debugger
		const _HelpdeskInterface = get(HelpdeskInterface);
		const response = await fetch.POSTJSONSILENT('gettickets', {});
		let tickets;
		let zammadTickets;
		let _boards;
		if (response.ok) {
			tickets = await response.json();
			if (tickets) {
				tickets = tickets.sort().reverse();

                if (this.themeID == 5 && !isProduction) {
                    let acc = get(accountInformation); 
                    const responseZammad =  await fetch.MW('zammadGetTickets', { email: acc.emailAddress });
                    if (responseZammad.ok) {
                        let zammadResponse = await responseZammad.json(); 
                        if (zammadResponse) {
                            if (zammadResponse.code == 200) {
                                zammadTickets = zammadResponse.data.sort().reverse();
                                // console.log(zammadTickets);
                                for (let i = 0; i < zammadTickets.length; i++){
                                    let obj;
                                    let notes = [];                                    
                                    if (zammadTickets[i].article_count > 1){
                                        const responseZammadArticles =  await fetch.MW('zammadGetTickets/zammadGetArticles', {ticketID: zammadTickets[i].id});
                                        if (responseZammadArticles.ok) {
                                            let zammadResponseArticles = await responseZammadArticles.json(); 
                                            if (zammadResponseArticles.code == 200) {
                                                if (zammadResponseArticles.data.length >0){
                                                    for(let j = 1; j < zammadResponseArticles.data.length; j++){
                                                        let attachments = "";
                                                        if (zammadResponseArticles.data[j].attachments.length > 0){
                                                            for(let y=0; y < zammadResponseArticles.data[j].attachments.length; y++){
                                                                // https://zammad-staging.wattum.pro/api/v1/ticket_attachment/70/74/39?view=inline
                                                                let img_url = "https://zammad-staging.wattum.pro/api/v1/ticket_attachment/"+zammadTickets[i].id+"/"+zammadResponseArticles.data[j].id+"/"+zammadResponseArticles.data[j].attachments[y].id;
                                                                attachments = attachments+'<a href="'+img_url+'?view=inline" target="_blank">'+zammadResponseArticles.data[j].attachments[y].filename+'</a>';
                                                            }
                                                        }
                                                        notes.push({
                                                            createBy: zammadResponseArticles.data[j].sender,
                                                            createDate: zammadResponseArticles.data[j].created_at,
                                                            id: zammadResponseArticles.data[j].id,
                                                            note: zammadResponseArticles.data[j].body+attachments,
                                                            subject: zammadResponseArticles.data[j].subject,
                                                            type: zammadResponseArticles.data[j].type_id,
                                                        });
                                                    }                                                    
                                                }
                                            }
                                        }
                                        
                                    }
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
                                        notes: notes,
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
                            }
                        }
                    }
                }
				
				updateStore.store = HelpdeskInterface;
				updateStore.object = 'objects';
				updateStore.key = 'tickets';
				updateStore.value = tickets == null ? [] : tickets;
				updateStore.update();
			}else if (this.themeID == 5 && !isProduction){
                let acc = get(accountInformation); 
                const responseZammad =  await fetch.MW('zammadGetTickets', { email: acc.emailAddress });
                if (responseZammad.ok) {
                    let zammadResponse = await responseZammad.json(); 
                    if (zammadResponse) {
                        if (zammadResponse.code == 200) {
                            zammadTickets = zammadResponse.data.sort().reverse();
                            for (let i = 0; i < zammadTickets.length; i++){
                                let obj;
                                let notes = [];
                                if (zammadTickets[i].article_count > 1){
                                    const responseZammadArticles =  await fetch.MW('zammadGetTickets/zammadGetArticles', {ticketID: zammadTickets[i].id});
                                    if (responseZammadArticles.ok) {
                                        let zammadResponseArticles = await responseZammadArticles.json(); 
                                        if (zammadResponseArticles.code == 200) {
                                            if (zammadResponseArticles.data.length >0){
                                                for(let j = 1; j < zammadResponseArticles.data.length; j++){
                                                    let attachments = "";
                                                    if (zammadResponseArticles.data[j].attachments.length > 0){
                                                        for(let y=0; y < zammadResponseArticles.data[j].attachments.length; y++){
                                                            // https://zammad-staging.wattum.pro/api/v1/ticket_attachment/70/74/39?view=inline
                                                            let img_url = "https://zammad-staging.wattum.pro/api/v1/ticket_attachment/"+zammadTickets[i].id+"/"+zammadResponseArticles.data[j].id+"/"+zammadResponseArticles.data[j].attachments[y].id+"?view=inline";
                                                            attachments = attachments+'<a href="'+img_url+'" target="_blank"><img src="'+img_url+'" style="width: 200px;"></a>';
                                                        }
                                                    }
                                                    notes.push({
                                                        createBy: zammadResponseArticles.data[j].sender,
                                                        createDate: zammadResponseArticles.data[j].created_at,
                                                        id: zammadResponseArticles.data[j].id,
                                                        note: zammadResponseArticles.data[j].body+attachments,
                                                        subject: zammadResponseArticles.data[j].subject,
                                                        type: zammadResponseArticles.data[j].type_id,
                                                    });
                                                }                                                    
                                            }
                                        }
                                    }
                                    
                                }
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
                                    notes: notes,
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
                }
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

			_HelpdeskInterface.ticket.status = 2;

			passObj = _HelpdeskInterface.ticket;
		} else {
            let _account = get(accountInformation);
			_HelpdeskInterface.ticket.notes[0].subject = _account.customerName + ' ' + _account.firstName; // use subject key for createby user (for now)
            if (ticketObj.taskID == 4){
                let acc = get(accountInformation);
                passObj = {
                    "ticket_id": ticketObj.id,
                    "subject": "Note",
                    // "body": "Reply.",
                    "content_type": "text/html",
                    "type": "web",
                    "internal": false,
                    "sender": "Customer",
                    "isReply": true
                };
            }else{
                passObj = clone(ticketObj); // clone because status key is binded as data bind required by api, will cause issues with status key as update parameter
                if (passObj.attachments.length) {
                    passObj.attachments = [];
                }
                passObj.notes.push(_HelpdeskInterface.ticket.notes[0]); // binded to textarea on edit
                passObj.status = 3;
            }
			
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
        
        if (passObj.isReply) {
            let images ="";
            if (passObj.attachments !== undefined){
                if (passObj.attachments.length > 0){
                    let type;
                    for (let i = 0; i < passObj.attachments.length; i++){
                        type = passObj.attachments[i].filename.split('.').pop();
                        images += '<br><img src="data:image/'+type+';base64, '+passObj.attachments[i].data+'">';
                    }
                }
            }
            // delete passObj['isReply'];
            passObj.body = _HelpdeskInterface.ticket.notes[0].note+''+images
            const response = await fetch.MW('zammadGetTickets/zammadCreateArticles', passObj );
            let zammadResponse = await response.json(); 
            if (zammadResponse) {
                if (zammadResponse.code == 201){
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
            }

        }else{
            if (_HelpdeskInterface.ticket.TaskID == 4){
                let acc = get(accountInformation);
                // console.log(acc);
                let passObj_ = { 
                    "title": passObj.summary,
                    "group": passObj.zammadSubCategory,
                    "Group": passObj.zammadSubCategory,
                    "customer_id": "guess:"+acc.emailAddress,
                    "article": {
                        "body": passObj.summary,
                        //    "type": "note",
                        "internal": false,
                        "attachments": []
                    }
                }
                if (passObj.attachments !== undefined) {
                    if (passObj.attachments.length > 0){
                        let type;
                        for (let i = 0; i < passObj.attachments.length; i++){
                            type = passObj.attachments[i].filename.split('.').pop();
                            passObj_.article.attachments.push({
                                "filename": passObj.attachments[i].filename, 
                                "data": passObj.attachments[i].data,
                                "mime-type": "image/"+type,
                            });                            
                        }
                    }
                }
                

                const response = await fetch.MW('zammadGetTickets/zammadSubmitTickets', passObj_ );
                let zammadResponse = await response.json(); 
                if (zammadResponse) {
                    if (zammadResponse.code == 201){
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
                }
                
                
                
            }else{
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
            }
        }

        
        
       

		
		//returns ticketID
	};

	resolveTicket = async (ticketObj) => {
		let passObj = clone(ticketObj);
        // console.log(passObj);
        // return;

        
		if (passObj) {
            if (passObj.taskID == 4){
                // passObj.state = "closed";

                const response = await fetch.MW('zammadGetTickets/zammadUpdateTickets', {ticketID: passObj.id, body: {state: "closed"}} );
                let zammadResponse = await response.json(); 
                
                // const response = await fetch.POSTJSON('addTicket', passObj);
                if (zammadResponse) {
                    if (zammadResponse.code == 200){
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

            }else{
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
            debugger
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
