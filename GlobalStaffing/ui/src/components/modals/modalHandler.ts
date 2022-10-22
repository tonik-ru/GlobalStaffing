import { writable, get } from 'svelte/store';

class ModalInterface {
	// IF ADD, DON'T FORGET TO ALSO ADD ON RESET BELOW
	modalID: number = 1;
	modalType: string = ''; // "" or "Empty", "Error", "Success", "PageEmpty"
	modalComponent: object = undefined;
	modalOpen: boolean = false;
	modalData? = undefined;
	modalProps? = undefined;
	modalTitle?: string = '';
	modalText?: string = '';
	modalHTML?: string = '';
	modalActionText?: string = '';
	modalOnClose?: any = undefined;
	modalOnSubmit?: any = undefined;
	modalCloseOnSubmit?: boolean = false;
	modalVersion?;
}

export class ModalInsert extends ModalInterface {
	_modalObj: any;
	insert = () => {
		this._modalObj = {
			modalID: Math.floor(Math.random() * 10000),
			modalType: this.modalType,
			modalComponent: this.modalComponent,
			modalOpen: this.modalOpen,
			modalData: this.modalData ? this.modalData : undefined,
			modalProps: this.modalProps ? this.modalProps : undefined,
			modalTitle: this.modalTitle ? this.modalTitle : undefined,
			modalText: this.modalText ? this.modalText : undefined,
			modalHTML: this.modalHTML ? this.modalHTML : undefined,
			modalActionText: this.modalActionText ? this.modalActionText : undefined,
		};
		return this._modalObj;
	};
}

/*  ModalCreate Handler */
/*  CALLS UNIVERSAL MODAL COMPONENT WHICH IS ADDED IN APP.SVELTE  */
/*  Can be used for general modal cases, supports all the features except it can't work with dispatch
    If you need dispatch feature, use modal handler within your component
*/
export const modalHandler = writable({ ...new ModalInterface() });
export class ModalCreate extends ModalInterface {
	_modalObj: any;
	_origianlMI = { ...new ModalInterface() };
	create = async () => {
		// debugger
		let randomN = Math.floor(Math.random() * 10000);
		this._modalObj = {
			modalID: Math.floor(Math.random() * 10000),
			modalType: this.modalType,
			modalComponent: this.modalComponent,
			modalOpen: this.modalOpen,
			modalData: this.modalData ? this.modalData : undefined,
			modalProps: this.modalProps ? this.modalProps : undefined, // {title: "sample title"}
			modalTitle: this.modalTitle ? this.modalTitle : undefined,
			modalText: this.modalText ? this.modalText : undefined,
			modalHTML: this.modalHTML ? this.modalHTML : undefined,
			modalActionText: this.modalActionText ? this.modalActionText : undefined,
			modalOnClose: this.modalOnClose ? this.modalOnClose : undefined,
			modalOnSubmit: this.modalOnSubmit ? this.modalOnSubmit : undefined,
			modalCloseOnSubmit: this.modalCloseOnSubmit ? this.modalCloseOnSubmit : false,
			modalVersion: randomN,
		};
		modalHandler.update((value) => (value = this._modalObj));

		// RESET ModalInterface values
		let r = this._origianlMI;
		this.modalID = r.modalID;
		this.modalType = r.modalType;
		this.modalComponent = r.modalComponent;
		this.modalOpen = r.modalOpen;
		this.modalData = r.modalData;
		this.modalProps = r.modalProps;
		this.modalTitle = r.modalTitle;
		this.modalText = r.modalText;
		this.modalHTML = r.modalHTML;
		this.modalActionText = r.modalActionText;
		this.modalOnClose = r.modalOnClose;
		this.modalOnSubmit = r.modalOnSubmit;
		this.modalCloseOnSubmit = r.modalCloseOnSubmit;
	};
}
export const modalReset = async () => {
	modalHandler.update((value) => (value = { ...new ModalInterface() }));
};

class BSInterface {
	id: number = 1;
	open: boolean = false;
	title: string = '';
	items: any = [];
	itemsConstructor: string = '';
	onSelect: any = undefined;
	selectedValue: any = undefined;
	selectedItem?: any = undefined;
	onClose?: any = undefined;
	version?;
}
export const BSHandler = writable({ ...new BSInterface() });
export class BSCreate extends BSInterface {
	_modalObj: any;
	_origianlMI = { ...new BSInterface() };
	create = async () => {
		// debugger
		let randomN = Math.floor(Math.random() * 10000);
		this._modalObj = {
			id: Math.floor(Math.random() * 10000),
			open: this.open,
			title: this.title,
			items: this.items,
			itemsConstructor: this.itemsConstructor,
			onSelect: this.onSelect,
			selectedValue: this.selectedValue,
			selectedItem: this.selectedItem,
			onClose: this.onClose,
			version: randomN,
		};
		BSHandler.update((value) => (value = this._modalObj));

		// RESET ModalInterface values
		let r = this._origianlMI;
		this.id = r.id;
		this.open = r.open;
		this.title = r.title;
		this.items = r.items;
		this.itemsConstructor = r.itemsConstructor;
		this.onSelect = r.onSelect;
		this.selectedValue = r.selectedValue;
		this.selectedItem = r.selectedItem;
		this.onClose = r.onClose;

		console.log('create');
	};

	destroy = async () => {
		let _BSHandler = get(BSHandler);
		_BSHandler.open = false;
		console.log('_BSHandlerClopse');
		BSHandler.update((value) => (value = _BSHandler));
	};
}
export const BSReset = async () => {
	BSHandler.update((value) => (value = { ...new BSInterface() }));
};
