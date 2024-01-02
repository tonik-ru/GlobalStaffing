type TInvoicesInterface = {
	states: {
		missingData: boolean;
		invoiceID: number;
		editInvoice: boolean;
		isNewInvoice: boolean;
		warnEditAwaitPayment: boolean;
		invoicePaid: boolean;
	};
	objects: {
		loadedInvoice: any;
		outgoingInvoices: any[];
		incomingInvoices: any[];
		paymentMethods: any[];
		paymentMethod: {
			coinCode: any;
			network: any;
		};
		depositInfo: iInvoiceCurrency;
		modal: any;
	};
	data: {
		workingData: any;
		initialData: any;
		passData: any;
		selectedClient: any;
		recipient: any;
		recipientMapping: any;
	};
	modal: {
		modalOpen: boolean;
		invoice: any;
		payment: any;
	};
	unclaimedModal: boolean;
	unclaimedTransactions: any[];
	unclaimedCurrentInvoice: any;
	mapUnclaimed: {
		invoiceId: any;
		transactionId: any;
		txId: any;
	};
	forcePayment: boolean;
	clientNote: string;
};

type SaveSelectedInvoicePaymentInput = {};
