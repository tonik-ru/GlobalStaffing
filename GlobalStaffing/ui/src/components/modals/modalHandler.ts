import { writable } from 'svelte/store';

class ModalInterface {
    modalID: number = 1;
    modalType:string = ""; // "" or "Empty", "Error", "Success", "PageEmpty"
    modalComponent: object = undefined;
    modalOpen: boolean = false;
    modalData? = undefined;
    modalProps? = undefined;
    modalTitle? : string = "";
    modalText? :string = "";
    modalHTML? :string = "";
    modalActionText?: string = "";
    modalOnClose?: any = undefined;
    modalOnSubmit?: any = undefined;
    modalCloseOnSubmit?: boolean = false;
}


export class ModalInsert extends ModalInterface {
    _modalObj: any;
    insert = () => {
        this._modalObj = {
            modalID : Math.floor(Math.random() * 10000),
            modalType: this.modalType,
            modalComponent: this.modalComponent,
            modalOpen: this.modalOpen,
            modalData: this.modalData ? this.modalData : undefined,
            modalProps: this.modalProps ? this.modalProps : undefined,
            modalTitle: this.modalTitle ? this.modalTitle : undefined,
            modalText: this.modalText ? this.modalText : undefined,
            modalHTML: this.modalHTML ? this.modalHTML : undefined,
            modalActionText: this.modalActionText ? this.modalActionText : undefined,
        }
        return this._modalObj;
    }

}

/*  ModalCreate Handler */
/*  CALLS UNIVERSAL MODAL COMPONENT WHICH IS ADDED IN APP.SVELTE  */
/*  Can be used for general modal cases, supports all the features except it can't work with dispatch
    If you need dispatch feature, use modal handler within your component
*/
export const modalHandler = writable({ ...new ModalInterface });
export class ModalCreate extends ModalInterface {
    _modalObj: any;
    create = () => {
        this._modalObj = {
            modalID : Math.floor(Math.random() * 10000),
            modalType : this.modalType,
            modalComponent : this.modalComponent,
            modalOpen : this.modalOpen,
            modalData : this.modalData ? this.modalData : undefined,
            modalProps: this.modalProps ? this.modalProps : undefined, // {title: "sample title"}
            modalTitle: this.modalTitle ? this.modalTitle : undefined,
            modalText: this.modalText ? this.modalText : undefined,
            modalHTML: this.modalHTML ? this.modalHTML : undefined,
            modalActionText: this.modalActionText ? this.modalActionText : undefined,
            modalOnClose: this.modalOnClose ? this.modalOnClose : undefined,
            modalOnSubmit: this.modalOnSubmit ? this.modalOnSubmit : undefined,
            modalCloseOnSubmit: this.modalCloseOnSubmit ? this.modalCloseOnSubmit : false
        }
        modalHandler.update(value => value = this._modalObj);
    }
}
export const modalReset = () => {
    modalHandler.update(value => value = {...new ModalInterface});
}