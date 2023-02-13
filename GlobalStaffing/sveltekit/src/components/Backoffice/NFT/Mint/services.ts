import { writable, get } from 'svelte/store';
import fetch from '../../../../services/utilities/fetch';
import { storeUpdate } from '../../../../services/utilities/stores';
import { permissions } from '../../../../services/utilities/permissions';
import { ModalCreate } from '../../../modals/modalHandler';
import { RecurringModals } from '../../../modals/recurringModals';

const modal = new ModalCreate();
const recurringModals = new RecurringModals();

class NFTMintMethod {
	a = '';
	b = false;
	c: Array<any> = [];
}

export const NFTMintInterface = writable(new NFTMintMethod());

export class NFTMint {}
