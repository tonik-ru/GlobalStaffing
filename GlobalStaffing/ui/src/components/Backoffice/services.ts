import { writable, get } from 'svelte/store';
import clone from 'just-clone';
import fetch from '../../services/utilities/fetch';
import { UpdateStore } from '../../services/utilities/stores';
import { switchUser } from '../Login/services';
import { ModalCreate } from '../modals/modalHandler';
import { RecurringModals } from '../modals/recurringModals';
import { getSessionSettings } from '../../main-shared';
import { Validate } from '../../services/utilities/validate';

const updateStore = new UpdateStore();
const modal = new ModalCreate();
const recurringModals = new RecurringModals();

const BackofficeMethods = {
	ui: {},
};

class getUsers {
	name: string = '';
	email: string = '';
	phone: string = '';
	registerFrom: string = '';
	registerTo: string = '';
	blocked: boolean = false;
	active: boolean = true;
}

export const BackofficeInterface = writable(new getUsers());

export class Backoffice {
	getUsers = () => {
		let _BackofficeInterface = get(BackofficeInterface);
		let response = fetch.POSTJSON('backofficeGetUsers', _BackofficeInterface);
	};
}
