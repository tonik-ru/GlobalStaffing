import { ModalCreate } from './modalHandler';

const modal = new ModalCreate();

export class RecurringModals {
	noPermissions = async (page?) => {
		modal.modalType = 'error';
		modal.modalOpen = true;
		modal.modalTitle = 'Missing Permissions';
		modal.modalText = `${page ? `No permissions to visit ${page}. ` : ''}Please contact your account owner or customer support for further assistance.`;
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

	success = async (config = { title: 'Success', text: '', onCloseRun: undefined }) => {
		modal.modalType = 'success';
		modal.modalOpen = true;
		modal.modalTitle = config.title;
		modal.modalText = config.text;
		if (config.onCloseRun != undefined) {
			modal.modalOnClose = () => config.onCloseRun;
		}
		modal.create();
	};

	error = async (config = { title: 'Error', text: '', onCloseRun: undefined }) => {
		modal.modalType = 'error';
		modal.modalOpen = true;
		modal.modalTitle = config.title;
		modal.modalText = config.text;
		if (config.onCloseRun != undefined) {
			modal.modalOnClose = () => config.onCloseRun;
		}
		modal.create();
	};
}
