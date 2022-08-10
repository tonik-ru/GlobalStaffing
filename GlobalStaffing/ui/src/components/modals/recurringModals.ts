import { ModalCreate } from './modalHandler';

const modal = new ModalCreate

export class RecurringModals {

    noRecipientsPermissions = async () => {
        modal.modalType = "error";
        modal.modalOpen = true
        modal.modalTitle = "Missing Permissions to Edit Recipients"
        modal.modalText = "Please contact your account owner or customer support for further assistance."
        modal.create();
    }

}