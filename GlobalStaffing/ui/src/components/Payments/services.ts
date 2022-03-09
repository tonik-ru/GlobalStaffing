import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore, accounts, accountInformation } from '../../services/utilities/stores';
import { loadScript } from '../../services/utilities/general'

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;

const PaymentsMethods = {
  ui: {
    wizardType:0,
    wizardTitle:"Transfer Between Wallets",
  },
  transactionInput: {
    toAccountID     : 0,
    toProfileID     : 0,
    toAddress       : "",
    toNetwork       : "",
    coinCurrency    : "",
    direction       : 0,
    gurantee        : false,
    amount          : 0,
    prefill         : undefined,
    speed           : 3,
    fees            : 0,
    feeType         : undefined,
    receipt         : undefined,
    wireNote        : "",
    frequency       : undefined,
    executeDate     : undefined,
    invoiceNumber   : ""
  },
  objects: {
    estimate: {
      includeETA      : false,
      includeNetworks : false
    },
    modal: {
      open    : false,
      title   : "",
      text    : "",
      type    : "success"
    }
  }
}
export const PaymentsInterface = writable(clone(PaymentsMethods));

export class Payments {

  init = async () => {

  } 

  pay = async () => {
    
  }

  resetWizard = async () => {
    
  }

  handleTitle = () => {
    const _PaymentsInterface = get(PaymentsInterface);

    if (_PaymentsInterface.ui.wizardType == 0) {
      _PaymentsInterface.ui.wizardTitle = "Transfer Between Wallets";
    } else if (_PaymentsInterface.ui.wizardType == 1) {
      _PaymentsInterface.ui.wizardTitle = "Pay Someone";
    }

    multiUpdateStore.store = PaymentsInterface;
    multiUpdateStore.set = [
      { object: "ui", value: _PaymentsInterface.ui },
    ];
    multiUpdateStore.update();
  }

}