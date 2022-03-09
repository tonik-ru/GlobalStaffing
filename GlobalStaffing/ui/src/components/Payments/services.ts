import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore, accounts, accountInformation, availableAssets } from '../../services/utilities/stores';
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
    accounts: [],
    availableAssets: [],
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
    this.handleType();
  } 

  pay = async () => {
    
  }

  resetWizard = async () => {
    
  }

  getAccounts = () => {
    const _accounts = get(accounts);
    let pAccounts = [];

    for (let a of _accounts.accounts) {
      if (a.isTransferAllowed && !a.nftStore && a.typeAccount != "apiconnector") {
        pAccounts.push(a);
      }
    }

    return pAccounts;
  }

  handleType = () => {
    const _PaymentsInterface = get(PaymentsInterface);
    const _availableAssets = get(availableAssets);
    const type = _PaymentsInterface.ui.wizardType;

    // HANDLE TYPE REQUIREMENTS
    if (type == 0) {
      _PaymentsInterface.objects.accounts = this.getAccounts();
      _PaymentsInterface.objects.availableAssets = _availableAssets;
    }

    // HANDLE WIZARD TITLE
    if (type == 0) {
      _PaymentsInterface.ui.wizardTitle = "Transfer Between Wallets";
    } else if (type == 1) {
      _PaymentsInterface.ui.wizardTitle = "Pay Someone";
    }

    // UPDATE STORES
    multiUpdateStore.store = PaymentsInterface;
    multiUpdateStore.set = [
      { object: "ui", value: _PaymentsInterface.ui },
      { object: "objects", value: _PaymentsInterface.objects }
    ];
    multiUpdateStore.update();
  }

}