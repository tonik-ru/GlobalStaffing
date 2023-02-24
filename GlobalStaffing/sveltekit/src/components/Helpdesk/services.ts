import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore, themeID } from '../../services/utilities/stores';
import { accountInformation } from '../../services/utilities/stores';
import { isProduction } from '../../services/utilities/general';
import { URLParams } from '../../services/utilities/urls';
import { ModalCreate } from '../modals/modalHandler';

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();

const modal = new ModalCreate();

export const maxFileSize = 3;
export const maxFileCount = 1;

const HelpdeskMethods: any = {
	ticket: {
		platformID: -1,
		id: -1,
		summary: '',
		boardID: 1,
		taskID: 1,
		priorityID: 3,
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
		platform: 'SCE',
		assetID: 0,
	},
	states: {
		isModal: false,
		loadingTickets: false,
		viewTicket: false,
		viewTicketLoaded: false,
		viewTicketUpdated: false,
		newTicket: false,
		zammadGroup: false,
		zammadPopup: false,
		ticketSubmit: false,
	},
	objects: {
		tickets: [],
		zammadTickets: [],
		boards: [],
		modal: {
			id: -1,
			open: false,
			type: '',
			title: '',
			text: '',
		},
		ticketAttachment: undefined,
		groups: [],
		ticket: {
			index: -1,
			id: -1,
			summary: '',
			attachments: [{}],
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
		zammadTicketData: undefined,
		transactionTicketData: undefined,
		embeddedData: undefined,
	},
};

export const HelpdeskInterface = writable(clone(HelpdeskMethods));

export class Helpdesk {
	themeID = get(themeID);

	init = async () => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		if (_HelpdeskInterface.states.isModal) {
			if (!_HelpdeskInterface.states.newTicket && _HelpdeskInterface.objects.ticket.id == -1) {
				_HelpdeskInterface.states.newTicket = true;
			}
		}

		multiUpdateStore.store = HelpdeskInterface;
		multiUpdateStore.set = [
			{ object: 'states', value: _HelpdeskInterface.states },
			{ object: 'objects.modal', value: _HelpdeskInterface.objects.modal },
		];
		multiUpdateStore.update();
	};

	getBoards = async () => {
		const boards = await fetch.POSTJSONSILENT('getTicketBoards', {});
		if (boards.ok) {
			const _boards: any = await boards.json();
			if (_boards) {
				if (this.themeID == 5 && !isProduction) {
					const zammadField = {
						ID: '4',
						Value: 'Mining Issue',
					};
					_boards[0].tasks.push(zammadField);
				}

				updateStore.store = HelpdeskInterface;
				updateStore.object = 'objects';
				updateStore.key = 'boards';
				updateStore.value = _boards;
				updateStore.update();
			}
			return { boards: _boards };
		}
	};
	loadTickets = async (getBoards = true) => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		const response = await fetch.POSTJSONSILENT('gettickets', {});
		let tickets;
		let zammadTickets;
		let _boards;
		if (response.ok) {
			tickets = await response.json();
			if (tickets) {
				tickets = tickets.sort().reverse();

				for (let i = 0; i < tickets.length; i++) {
					if (tickets[i].platform == 3) {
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
						const zammadField = {
							ID: '4',
							Value: 'Mining Issue',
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

	viewTicket = async (e: any) => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		const _HelpdeskMethods = clone(HelpdeskMethods);

		multiUpdateStore.store = HelpdeskInterface;
		multiUpdateStore.set = [
			{ object: 'objects', key: 'ticket', value: _HelpdeskMethods.objects.ticket },
			{ object: 'ticket', value: _HelpdeskMethods.ticket },
		];
		multiUpdateStore.update();

		const response = await fetch.POSTJSON('gettickets', {
			liveSearch: true,
			platformId: _HelpdeskInterface.objects.tickets[e].platform,
			Id: _HelpdeskInterface.objects.tickets[e].taskID,
			taskID: _HelpdeskInterface.objects.tickets[e].id,
		});
		if (response.ok) {
			const tickets = await response.json();
			if (tickets.length > 0) {
				tickets[0].index = e;
				if (tickets[0].platform == 3) {
					tickets[0].statusName = this.getZammadStatusName(Number(tickets[0].statusName));
					tickets[0].summary = tickets[0].summary.replace(/ {2}/g, '<br/><br/>');
				}
				if (tickets[0].statusName == 'Resolved') {
					tickets[0].isClosed = true;
				}

				updateStore.store = HelpdeskInterface;
				updateStore.object = 'objects';
				updateStore.key = 'ticket';
				updateStore.value = tickets[0];
				updateStore.update();
			} else {
				_HelpdeskInterface.objects.tickets[e].index = e;
				updateStore.store = HelpdeskInterface;
				updateStore.object = 'objects';
				updateStore.key = 'ticket';
				updateStore.value = _HelpdeskInterface.objects.tickets[e];
				updateStore.update();
			}
		} else {
			_HelpdeskInterface.objects.tickets[e].push({ index: e });
			updateStore.store = HelpdeskInterface;
			updateStore.object = 'objects';
			updateStore.key = 'ticket';
			updateStore.value = _HelpdeskInterface.objects.tickets[e];
			updateStore.update();
		}

		multiUpdateStore.store = HelpdeskInterface;
		multiUpdateStore.set = [
			{ object: 'states.viewTicket', value: true },
			{ object: 'states.viewTicketLoaded', value: true },
			{ object: 'states.viewTicketUpdated', value: true },
		];
		await multiUpdateStore.update();

		return _HelpdeskInterface.objects.tickets[e];
	};

	submitTicket = async (ticketObj?: any, type = 'default') => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		let passObj;

		if (!ticketObj) {
			const _account: any = get(accountInformation);

			const addonData: any = {
				uid: _account.uid,
				cid: _account.cid,
				customerName: _account.customerName,
				firstName: _account.firstName,
				kycApproved: _account.kycApproved,
			};

			if (_HelpdeskInterface.objects.zammadTicketData !== undefined) {
				if (_HelpdeskInterface.objects.zammadTicketData.type !== 'viewTicket') {
					addonData['Asset Name'] = _HelpdeskInterface.objects.zammadTicketData.name;
					addonData['Miner Name'] = _HelpdeskInterface.objects.zammadTicketData.minerName;
					addonData['Miner Serial'] = _HelpdeskInterface.objects.zammadTicketData.serial;
					addonData['Asset ID'] = _HelpdeskInterface.objects.zammadTicketData.id;
					addonData['Reason'] = _HelpdeskInterface.objects.zammadTicketData.reason;
				}
			}
			if (_HelpdeskInterface.objects.transactionTicketData !== undefined) {
				addonData['Transaction From'] = _HelpdeskInterface.objects.transactionTicketData.from;
				addonData['Transaction To'] = _HelpdeskInterface.objects.transactionTicketData.to;
				addonData['Transaction ID'] = _HelpdeskInterface.objects.transactionTicketData.id;
				addonData['Reason'] = _HelpdeskInterface.objects.transactionTicketData.reason;
			}

			const mergedAddonData = Object.assign(addonData, _HelpdeskInterface.ticket.addonData);

			if (mergedAddonData) {
				let addonDataString = JSON.stringify(mergedAddonData, null, '\t');
				addonDataString = addonDataString.replace(/[{}]/g, '');
				addonDataString = addonDataString.replace(/\s\s+/g, ' ');

				_HelpdeskInterface.ticket.notes[0].note = addonDataString.trim();
				_HelpdeskInterface.ticket.notes[0].subject = 'Customer Information';
				_HelpdeskInterface.ticket.notes[0].type = 2; // private note only admin sees
			}
			if (_HelpdeskInterface.objects.zammadTicketData !== undefined) {
				if (_HelpdeskInterface.objects.zammadTicketData.type !== 'viewTicket') {
					if (_HelpdeskInterface.ticket.summary == '') {
						_HelpdeskInterface.ticket.summary = _HelpdeskInterface.objects.zammadTicketData.reason + ' S/N:' + _HelpdeskInterface.objects.zammadTicketData.serial;
					}
					// delete _HelpdeskInterface.ticket.addonData.zammad;
				}
			}
			if (_HelpdeskInterface.objects.transactionTicketData !== undefined) {
				if (_HelpdeskInterface.ticket.summary == '') {
					_HelpdeskInterface.ticket.summary = _HelpdeskInterface.objects.transactionTicketData.reason + ' ID:' + _HelpdeskInterface.objects.transactionTicketData.id;
				}
			}

			_HelpdeskInterface.ticket.status = 2;

			if (_HelpdeskInterface.ticket.platform == 'Zammad') {
				_HelpdeskInterface.ticket.boardID = _HelpdeskInterface.ticket.zammadSubCategory;
			}

			passObj = _HelpdeskInterface.ticket;
		} else {
			const _account: any = get(accountInformation);
			_HelpdeskInterface.ticket.notes[0].subject = _account.customerName + ' ' + _account.firstName; // use subject key for createby user (for now)
			passObj = clone(ticketObj); // clone because status key is binded as data bind required by api, will cause issues with status key as update parameter
			if (passObj.attachments.length) {
				passObj.attachments = [];
			}
			passObj.notes.push(_HelpdeskInterface.ticket.notes[0]); // binded to textarea on edit
			passObj.status = 3;
		}

		if (_HelpdeskInterface.objects.ticketAttachment && _HelpdeskInterface.objects.ticketAttachment.accepted.FILES) {
			for (const f in _HelpdeskInterface.objects.ticketAttachment.accepted.FILES.acceptedFiles) {
				const file = _HelpdeskInterface.objects.ticketAttachment.accepted.FILES.acceptedFiles[f];
				const fileBuffer: any = await this.readFileAsync(file);
				const cleanfileBuffer = fileBuffer.split(',')[1];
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
			await this.successPopup(type, 'Ticket Submitted Successfully');

			updateStore.store = HelpdeskInterface;
			updateStore.object = 'objects';
			updateStore.key = 'ticketAttachment';
			updateStore.value = undefined;
			updateStore.update();

			if (_HelpdeskInterface.ticket.notes[0].type == 2) {
				updateStore.store = HelpdeskInterface;
				updateStore.object = 'states';
				updateStore.key = 'ticketSubmit';
				updateStore.value = true;
				updateStore.update();
			}
		}
		// returns ticketID
	};

	successPopup = async (type = 'default', text: string) => {
		const _HelpdeskInterface = get(HelpdeskInterface);

		modal.modalType = 'Success';
		modal.modalOpen = true;
		modal.modalTitle = text;
		modal.modalOnClose = async () => {
			if (_HelpdeskInterface.states.viewTicket) {
				await this.viewTicket(_HelpdeskInterface.objects.ticket.index);
			} else {
				await this.exitTicket(type);
			}
		};
		modal.create();
	};

	resolveTicket = async (ticketObj: any, type = 'default') => {
		const passObj = clone(ticketObj);
		if (passObj) {
			passObj.isClosed = true;
			passObj.status = 3;
			passObj.attachments = [];
			passObj.notes = [];
			// passObj.taskID = passObj.taskID_;
			// passObj.id = passObj.id_;

			const response = await fetch.POSTJSON('addTicket', passObj);
			if (response.ok) {
				await this.successPopup(type, 'Ticket is now resolved');

				const tickets = await response.json();
			}
		}
	};

	handleFilesSelect = async (event: any) => {
		const _HelpdeskInterface = get(HelpdeskInterface);

		const ev = event.detail;

		const rejectedFiles: any[] = [];
		let fileSize;

		let rejectBySize = false;

		let fileCount = maxFileCount;

		if (_HelpdeskInterface.objects.ticketAttachment !== undefined) {
			fileCount = maxFileCount - _HelpdeskInterface.objects.ticketAttachment.accepted.length;
		}
		if (ev.acceptedFiles.length > fileCount) {
			for (let i = 0; i < ev.acceptedFiles.length; i++) {
				ev.acceptedFiles = ev.acceptedFiles.slice(0, fileCount);
			}
		}
		const reader = new FileReader();
		for (let i = 0; i < ev.acceptedFiles.length; i++) {
			fileSize = ev.acceptedFiles[i].size / 1024 / 1024; // in MiB
			if (fileSize > maxFileSize) {
				rejectBySize = true;
				rejectedFiles.push(ev.acceptedFiles[i]);
				delete ev.acceptedFiles[i];
			}
		}
		ev.acceptedFiles = ev.acceptedFiles.filter(function (element: any) {
			if (Object.keys(element).length !== 0) {
				return true;
			}
			return false;
		});
		console.log(ev.acceptedFiles);

		let rejectReason = '';
		if (ev.fileRejections.length > 0) {
			if (ev.fileRejections[0].errors.length > 0) {
				rejectReason = ev.fileRejections[0].errors[0].message;
			}
		}

		if (ev.acceptedFiles.length > 0) {
			const { acceptedFiles, fileRejections } = ev;

			const files: any = {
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
				files.accepted.FILES = ev; // WILL ONLY UPLOAD IF "FILES" OBJECT IS ADDED
			}

			if (files && files.rejected) {
				files.rejected = [...files.rejected, ...fileRejections];
			} else {
				files.rejected = [...fileRejections];
			}

			_HelpdeskInterface.objects.ticketAttachment = files;

			HelpdeskInterface.update((value) => (value = _HelpdeskInterface));

			if (rejectedFiles.length > 0) {
				modal.modalType = 'Error';
				modal.modalOpen = true;
				modal.modalTitle = rejectBySize ? 'File was not uploaded.\n Allowed Max File Size ' + maxFileSize + 'MB' : 'File was not uploaded. \n' + rejectReason;
				modal.create();
			}
		} else {
			modal.modalType = 'Error';
			modal.modalOpen = true;
			modal.modalTitle = rejectBySize ? 'File was not uploaded.\n Allowed Max File Size ' + maxFileSize + 'MB' : 'File was not uploaded. \n' + rejectReason;
			modal.create();
		}
	};

	handleRemoveFile = (index: number) => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		const files = _HelpdeskInterface.objects.ticketAttachment;

		files.accepted.splice(index, 1);
		files.accepted = [...files.accepted];

		_HelpdeskInterface.objects.ticketAttachment = files;
		HelpdeskInterface.update((value) => (value = _HelpdeskInterface));
	};

	exitTicket = async (e = 'default') => {
		const _HelpdeskMethods = clone(HelpdeskMethods);

		if (e !== 'modal') {
			document.body.classList.remove('noScroll');
			await this.loadTickets(false);
		}

		const _HelpdeskInterface = get(HelpdeskInterface);

		multiUpdateStore.store = HelpdeskInterface;
		multiUpdateStore.set = [
			{ object: 'ticket', value: _HelpdeskMethods.ticket },
			{ object: 'objects', key: 'ticketAttachment', value: _HelpdeskMethods.objects.ticketAttachment },
			{ object: 'objects', key: 'ticket', value: _HelpdeskMethods.objects.ticket },
			// { object: 'states', value: _HelpdeskMethods.states },
			{
				object: 'states',
				value: {
					loadingTickets: false,
					viewTicket: false,
					viewTicketLoaded: false,
					newTicket: false,
					zammadGroup: false,
					zammadPopup: false,
					ticketSubmit: _HelpdeskInterface.states.ticketSubmit,
				},
			},
			{ object: 'objects', key: 'modal', value: _HelpdeskMethods.objects.modal },
		];
		multiUpdateStore.update();
	};

	readFileAsync = async (file: any) => {
		return new Promise((resolve, reject) => {
			const reader = new FileReader();

			reader.onload = () => {
				resolve(reader.result);
			};

			reader.onerror = reject;

			reader.readAsDataURL(file);
		});
	};

	switchNewTicket = async () => {
		// $HelpdeskInterface.states.newTicket
		multiUpdateStore.store = HelpdeskInterface;
		multiUpdateStore.set = [{ object: 'states.newTicket', value: true }];
		multiUpdateStore.update();
	};
	embeddedHelpDesk = async () => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		if (_HelpdeskInterface.objects.zammadTicketData !== undefined && _HelpdeskInterface.objects.zammadTicketData.type == 'viewTicket') {
			const data = await this.loadTickets();
			const tasks = data && data.boards[0] ? data.boards[0].tasks : [];
			// for (let task of tasks) {
			// let taskName = task.Value.toLowerCase().trim();
			// if ((taskID == 1 && taskName == 'account issue') || (taskID == 2 && taskName == 'transaction issue') || (taskID == 3 && taskName == 'general issue')) {
			// 	taskID = task.ID;
			// 	break;
			// }
			// }
			const i = data.tickets.findIndex((e: any) => {
				return e.assetID === _HelpdeskInterface.objects.zammadTicketData.id;
			});
			if (i >= 0) {
				const viewTicket = await this.viewTicket(i);
				// msg = $HelpdeskInterface.objects.ticket.statusName.toString().toLowerCase() !== 'resolved' ? false : true;

				const embeddedData = {
					title: 'Ticket ID: ' + viewTicket.id,
					hidePrimaryButton: true,
					kind: 'crystal',
				};

				updateStore.store = HelpdeskInterface;
				updateStore.object = 'objects';
				updateStore.key = 'embeddedData';
				updateStore.value = embeddedData;
				updateStore.update();

				// embeddedData
			}
		} else {
			const data = await this.getBoards();
			const tasks = data && data.boards[0] ? data.boards[0].tasks : [];
			let subTitle = undefined;
			const taskIndex = tasks.findIndex((e: any) => {
				return Number(e.ID) == Number(_HelpdeskInterface.ticket.taskID);
			});
			if (taskIndex >= 0) {
				subTitle = tasks[taskIndex].Value;
			}

			const embeddedData = {
				title: 'New Support Request',
				hidePrimaryButton: false,
				kind: '',
				isEmbedded: true,
				subtitle: subTitle,
			};

			updateStore.store = HelpdeskInterface;
			updateStore.object = 'objects';
			updateStore.key = 'embeddedData';
			updateStore.value = embeddedData;
			updateStore.update();

			// for (let task of tasks) {
			// 	let taskName = task.Value.toLowerCase().trim();
			// 	if ((taskID == 1 && taskName == 'account issue') || (taskID == 2 && taskName == 'transaction issue') || (taskID == 3 && taskName == 'general issue')) {
			// 		taskID = task.ID;
			// 		break;
			// 	}
			// }
		}
	};

	handleZammadFeildClick = async (e: any) => {
		if (this.themeID != 5 && !isProduction) return;

		const _HelpdeskInterface = get(HelpdeskInterface);
		if (Number(e) == 4) {
			multiUpdateStore.store = HelpdeskInterface;
			multiUpdateStore.set = [{ object: 'ticket.platform', value: 'Zammad' }];
			multiUpdateStore.update();

			if (_HelpdeskInterface.objects.boards.length > 0) {
				multiUpdateStore.store = HelpdeskInterface;
				multiUpdateStore.set = [{ object: 'states.zammadGroup', value: true }];
				multiUpdateStore.update();

				return true;
			}
			multiUpdateStore.store = HelpdeskInterface;
			multiUpdateStore.set = [
				{ object: 'ticket.zammadSubCategory', value: 1 },
				{ object: 'states.zammadGroup', value: false },
			];
			multiUpdateStore.update();
			return false;
		}
		multiUpdateStore.store = HelpdeskInterface;
		multiUpdateStore.set = [
			// { object: 'states.zammadGroup', value: false },
			{ object: 'ticket.platform', value: 'SCE' },
			{ object: 'ticket.zammadSubCategory', value: 1 },
		];

		updateStore.store = HelpdeskInterface;
		updateStore.object = 'states';
		updateStore.key = 'zammadGroup';
		updateStore.value = false;
		updateStore.update();

		// console.log(_HelpdeskInterface.states);
		return false;
	};

	sortTickets = async (e: any) => {
		const _HelpdeskInterface = get(HelpdeskInterface);
		let result;
		if (e == 1) {
			result = _HelpdeskInterface.objects.tickets.sort((a: any, b: any) => new Date(b.createDate).getTime() - new Date(a.createDate).getTime());
		} else {
			result = _HelpdeskInterface.objects.tickets.sort((a: any, b: any) => new Date(b.lastUpdateDate).getTime() - new Date(a.lastUpdateDate).getTime());
		}

		updateStore.store = HelpdeskInterface;
		updateStore.object = 'objects';
		updateStore.key = 'tickets';
		updateStore.value = result;
		updateStore.update();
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
	getZammadStatusName = (data: string | number) => {
		switch (data) {
			case 1:
			case 2: // "open";
			case 3: //  "pending reminder";
				return 'Open';
				break;
			case 4: // "closed";
			case 5: // "merged";
			case 6: // "removed";
			case 7: // "pending close";
				return 'Resolved';
				break;
			default:
				return 'new';
				break;
		}
	};

	setURL = async (e: any) => {
		const _URLParams = new URLParams();
		_URLParams.set(e.option, e.value);
		_URLParams.push();
	};
	deleteURL = async (e: any) => {
		const _URLParams = new URLParams();
		_URLParams.delete(e);
		_URLParams.push();
	};
	getParams = async () => {
		const _URLParams = new URLParams();
		return _URLParams.getParams();
	};
}
