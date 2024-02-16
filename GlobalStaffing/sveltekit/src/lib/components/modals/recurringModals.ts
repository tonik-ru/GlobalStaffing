import { ModalCreate } from './modalHandler';
import type { ModalChoices } from './modalHandler';
import type { Writable } from 'svelte/store';
import { HelloBar, type tHBConfig } from '../elements/services';

const modal = new ModalCreate();
const _HelloBar = new HelloBar();

interface modalConfig {
	title: string;
	text?: string;
	onCloseRun?: (() => void | Promise<void> | Promise<Writable<any>>) | undefined;
	OnSubmitRun?: (() => void | Promise<void> | Promise<Writable<any>>) | undefined;

	choiceLabel?: string;
	choices?: ModalChoices[];
}

export class RecurringModals {
	noPermissions = async (page?: string) => {
		modal.modalType = 'error';
		modal.modalOpen = true;
		modal.modalTitle = 'Missing Permissions';
		modal.modalText = `${page ? `No permissions to visit ${page}. ` : ''}Please contact your account owner or customer support for further assistance.`;
		modal.create();
	};

	message = async (config: modalConfig = { title: '', text: '', onCloseRun: undefined }) => {
		modal.modalType = 'empty';
		modal.modalOpen = true;
		modal.modalTitle = config.title;
		modal.modalText = config.text ?? '';
		if (config.onCloseRun !== undefined) {
			modal.modalOnClose = config.onCloseRun;
		}
		modal.create();
		// if (config.onCloseRun !== undefined) {
		// 	modal.modalOnClose = config.onCloseRun;
		// }
	};

	error = async (config: modalConfig = { title: '', text: '', onCloseRun: undefined }) => {
		modal.modalType = 'error';
		modal.modalOpen = true;
		modal.modalTitle = config.title;
		modal.modalText = config.text ?? '';
		if (config.onCloseRun !== undefined) {
			modal.modalOnClose = config.onCloseRun;
		}
		modal.create();
	};

	noRecipientsPermissions = async () => {
		modal.modalType = 'error';
		modal.modalOpen = true;
		modal.modalTitle = 'Missing Permissions to Edit Recipients';
		modal.modalText = 'Please contact your account owner or customer support for further assistance.';
		modal.create();
	};

	notEnoughFundsToProceed = async () => {
		modal.modalType = 'error';
		modal.modalOpen = true;
		modal.modalTitle = 'Not enough funds in your source wallet';
		modal.modalText = 'Please fund your source wallet or select another to proceed.';
		modal.create();
	};

	featureNotAvailable = async () => {
		modal.modalType = 'error';
		modal.modalOpen = true;
		modal.modalTitle = 'This action is currently not available';
		modal.modalText = 'Please contact customer support for further assistance.';
		modal.create();
	};

	success = async (config: modalConfig = { title: 'Success', text: '', onCloseRun: undefined }) => {
		modal.modalType = 'success';
		modal.modalOpen = true;
		modal.modalTitle = config.title;
		modal.modalText = config.text;
		if (config.onCloseRun !== undefined) {
			modal.modalOnClose = config.onCloseRun;
		}
		modal.create();
	};

	confirmAction = async (config: modalConfig = { title: 'Confirmation Needed', text: '', onCloseRun: undefined, choiceLabel: '', choices: [] }) => {
		modal.modalType = 'warning';
		modal.modalOpen = true;
		modal.modalTitle = config.title;
		modal.modalText = config.text;
		modal.modalCloseOnSubmit = true;

		if (config.choices && config.choices.length) {
			modal.modalChoiceLabel = config.choiceLabel ?? '';
			modal.modalChoices = config.choices ?? [];
		}

		if (config.onCloseRun !== undefined) {
			modal.modalOnClose = config.onCloseRun;
		}
		if (config.OnSubmitRun !== undefined) {
			modal.modalOnSubmit = config.OnSubmitRun;
		}
		modal.create();
	};

	// HELLO BAR CASES
	hellobar_success = async (config: tHBConfig = { open: true, type: 'success', title: 'Success', message: '', timeout: 6000 }) => {
		await _HelloBar.open({ open: true, title: config.title, message: config.message, type: config.type, timeout: config.timeout });
	};
}
