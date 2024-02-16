import { writable, get } from 'svelte/store';

export type ModalChoices = {
	text: string;
	value: any;
};

class ModalInterface {
	// IF ADD, DON'T FORGET TO ALSO ADD ON RESET BELOW
	modalID = 1;
	modalType: 'empty' | 'error' | 'warning' | 'success' | 'pageempty' | 'iframe' | '' = ''; // "" or "Empty", "Error", "Success", "PageEmpty"
	modalComponent = undefined;
	modalOpen = false;
	modalData?: any = undefined;
	modalProps?: any = undefined;
	modalTitle?: string = '';
	modalText?: string = '';
	modalHTML?: string = '';
	modalActionText?: string = '';
	modalOnClose?: any = undefined;
	modalOnSubmit?: any = undefined;
	modalCloseOnSubmit?: boolean = false;
	modalVersion?: string;
	modalIframeConfig? = {
		url: ''
	};

	modalChoiceLabel?: string = '';
	modalChoices?: ModalChoices[] = [];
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
			modalActionText: this.modalActionText ? this.modalActionText : undefined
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
		const randomN = Math.floor(Math.random() * 10000);
		this._modalObj = {
			modalVersion: randomN,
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
			modalIframeConfig: this.modalIframeConfig,

			modalChoiceLabel: this.modalChoiceLabel,
			modalChoices: this.modalChoices
		};

		// REJECT EMPTY MODAL
		if (
			this._modalObj.modalType === '' &&
			this._modalObj.modalData === undefined &&
			this._modalObj.modalProps === undefined &&
			this._modalObj.modalTitle === undefined &&
			this._modalObj.modalHTML === undefined &&
			this._modalObj.modalText === undefined
		) {
			return false;
		}

		modalHandler.update((value) => (value = this._modalObj));

		// RESET ModalInterface values
		const r = this._origianlMI;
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
		this.modalIframeConfig = r.modalIframeConfig;

		this.modalChoiceLabel = r.modalChoiceLabel;
		this.modalChoices = r.modalChoices;
	};
}
export const modalReset = async () => {
	modalHandler.update((value) => (value = { ...new ModalInterface() }));
};

class BSInterface {
	id = 1;
	open = false;
	title = '';
	items: any = [];
	itemsConstructor = '';
	onSelect: any = undefined;
	selectedValue: any = undefined;
	selectedItem?: any = undefined;
	onClose?: any = undefined;
	version?: any;
}
export const BSHandlerStore = writable({ ...new BSInterface() });
export class BSCreate extends BSInterface {
	_modalObj: any;
	_origianlMI = { ...new BSInterface() };
	create = async () => {
		const randomN = Math.floor(Math.random() * 10000);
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
			version: randomN
		};
		BSHandlerStore.update((value) => (value = this._modalObj));

		// // RESET ModalInterface values
		// const r = this._origianlMI;
		// this.id = r.id;
		// this.open = r.open;
		// this.title = r.title;
		// this.items = r.items;
		// this.itemsConstructor = r.itemsConstructor;
		// this.onSelect = r.onSelect;
		// this.selectedValue = r.selectedValue;
		// this.selectedItem = r.selectedItem;
		// this.onClose = r.onClose;
	};

	destroy = async () => {
		const _BSHandler = get(BSHandlerStore);
		_BSHandler.open = false;
		BSHandlerStore.update((value) => (value = _BSHandler));
	};
}
export const BSReset = async () => {
	BSHandlerStore.update((value) => (value = { ...new BSInterface() }));
};
