import { writable, get } from 'svelte/store';
import fetch, { refreshToken } from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore, accounts, publicTokens, accountLocale } from '../../services/utilities/stores';
import { loadScript } from '../../services/utilities/general';
import { round } from '../../services/utilities/format';
import { getAccounts} from '../Dashboard/services'

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;

const PaymentsMethods = {
  ui: {
    wizardType: 0,
    wizardStep : 1,
    wizardTitle: "Transfer",
    wizardActionText: "Continue",
    wizardStepsBar: {
        initial: [
            {text:"Transfer", value:0, icon: "exchange"},
            {text:"Pay Someone", value:1, icon:"bolt"}
        ],
        transfer: [
            {text:"Sending Amount", value:1},
            {text:"Receiving Amount", value:2}
            // {text:"Sending Amount", value:1, sub: "Approx. amount to destination"},
            // {text:"Receiving Amount", value:2, sub: "Exact amount to destination"}
        ]
    },
    amountFormat: undefined,
    allowDust : false
  },
  transactionInput: {
    fromAccountID   : undefined,
    toAccountID     : undefined,
    toProfileID     : undefined,
    toAddress       : "",
    toNetwork       : "", // alternative networks (override in case of destination wallets)
    coinCurrency    : {
        coinCode    : "",
        network     : ""
    },
    fromCoin        : {
          coinCode: "",
          network: ""
    },
    toCoin          : {
          coinCode  : "",
          network   : ""
    },
    direction       : undefined,
    gurantee        : false,
    amount          : undefined,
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
    fromAccounts: [],
    fromAccount : undefined,
    toAccounts: [],
    toAccount : undefined,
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

    prefillAmount = async (prefill) => {
        const _PaymentsInterface = get(PaymentsInterface);
        _PaymentsInterface.transactionInput.prefill = prefill;
        // _PaymentsInterface.transactionInput.amount = "";
        const response = await fetch.POSTJSON("EstimateTransaction", { transaction: _PaymentsInterface.transactionInput });
        if (response.ok) {
            let res = await response.json();
            let maxInWallet = res["maxCoinCurrency"];
            let decimal = res.CoinCurrency ? res.CoinCurrency.coinCode.startsWith("USD") ? 2 : res.CoinCurrency.decimals : 6;
            let prefilled = Number((maxInWallet * prefill) / 100);
            // _PaymentsInterface.transactionInput.amount = prefilled;

            
            // multiUpdateStore.store = PaymentsInterface;
            // multiUpdateStore.set = [
            //     { object: "transactionInput", key: "amount", value: _PaymentsInterface.transactionInput.amount }
            // ];
            // multiUpdateStore.update();

            console.log(prefilled);

            const event = new CustomEvent('IMASKUpdate', { detail: {amount:round(prefilled,2)} });
            let wiz_amount:any = document.getElementById("wiz_amount")
            wiz_amount.dispatchEvent(event);
        }
    }

    handleType = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        const type = _PaymentsInterface.ui.wizardType;

        // HANDLE TYPE REQUIREMENTS
        if (type == 0) {
            await this.wizardAccounts();
            _PaymentsInterface.ui.wizardTitle = "Transfer";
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

    navigate = async (next: boolean = true) => {
        const _PaymentsInterface = get(PaymentsInterface);
        const wizardType = _PaymentsInterface.ui.wizardType;
        const activeStep = _PaymentsInterface.ui.wizardStep;

        if (next) {
            _PaymentsInterface.ui.wizardStep += 1;
        } else {
            _PaymentsInterface.ui.wizardStep -= 1;
            if (_PaymentsInterface.ui.wizardStep < 1) _PaymentsInterface.ui.wizardStep = 1;
        }
        
        switch (wizardType) {
            case 0:
                if (activeStep == 1) {
                    //_PaymentsInterface.ui.wizardStep = 2;
                    let coin = _PaymentsInterface.transactionInput.coinCurrency.coinCode;
                    if (coin) {
                        _PaymentsInterface.ui.amountFormat = `currency-${coin}`
                    }
                    _PaymentsInterface.objects.availableAssets = await this.extractAssets();
                } else if (activeStep == 2) {
                    this.estimateAmount()
                }
                break;
        }
        
        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "ui", value: _PaymentsInterface.ui },
        ];
        multiUpdateStore.update();
    }

    estimateAmount = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        const response = await fetch.POSTJSON("EstimateTransaction", { transaction: _PaymentsInterface.transactionInput });
        if (response.ok) {
            let res = await response.json();
            console.log(res);
            
        }
    }

    resetWizard = async () => {
        
    }

    wizardAccounts = async (type?) => {
        console.log("wizard accounts");
        
        const _PaymentsInterface = get(PaymentsInterface);
        let _accounts = get(accounts);

        if (!_accounts || _accounts.length == 0) {
            _accounts = await getAccounts();
        }
        let pAccounts = [];

        if (type != 1) {
            _PaymentsInterface.objects.fromAccounts = [];
            _PaymentsInterface.objects.fromAccount = undefined;
        }
        _PaymentsInterface.objects.toAccounts = [];
        _PaymentsInterface.objects.toAccount = undefined;

        for (let a of _accounts.accounts) {
            let isPush = false;
            if (a.isTransferAllowed && !a.nftStore && a.typeAccount != "apiconnector") {
                pAccounts.push(a);
                isPush = true;
            }

            if (!isPush) continue;

            if (type != 1 && a.balanceFiat > 1) {
                _PaymentsInterface.objects.fromAccounts.push(a);
            }

            if (_PaymentsInterface.transactionInput.fromAccountID) {
                if (a.id != _PaymentsInterface.transactionInput.fromAccountID) {
                    _PaymentsInterface.objects.toAccounts.push(a);
                }
            } else {
                _PaymentsInterface.objects.toAccounts.push(a);
            }

            // set coin currency
            if (_PaymentsInterface.transactionInput.fromAccountID == a.id) {
                _PaymentsInterface.objects.fromAccount = a;
                console.log(a);
                
                _PaymentsInterface.transactionInput.coinCurrency.coinCode = a.coins[0] ? a.coins[0].coinCode : undefined;
                _PaymentsInterface.transactionInput.coinCurrency.network = a.coins[0] ? a.coins[0].network : undefined;
                _PaymentsInterface.transactionInput.fromCoin.coinCode = a.coins[0] ? a.coins[0].coinCode : "";
                _PaymentsInterface.transactionInput.fromCoin.network = a.coins[0] ? a.coins[0].network : "";

                if (['ETH','BTC'].includes(_PaymentsInterface.transactionInput.fromCoin.coinCode) && !a.isBB) {
                    _PaymentsInterface.ui.allowDust = true;
                } else {
                    _PaymentsInterface.ui.allowDust = false;
                }
            }

            if (type == 2 && _PaymentsInterface.transactionInput.toAccountID && _PaymentsInterface.transactionInput.toAccountID == a.id) {
                _PaymentsInterface.objects.toAccount = a;
                _PaymentsInterface.transactionInput.toCoin.coinCode = a.coins[0] ? a.coins[0].coinCode : "";
                _PaymentsInterface.transactionInput.toCoin.network = a.coins[0] ? a.coins[0].network : "";
            }
        }
        
        // clear to wallet if from is the same
        if (_PaymentsInterface.transactionInput.toAccountID && _PaymentsInterface.transactionInput.toAccountID == _PaymentsInterface.transactionInput.fromAccountID) {
            _PaymentsInterface.transactionInput.toAccountID = undefined;
        }


        _PaymentsInterface.objects.accounts = pAccounts;

        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "objects", key: "fromAccount", value: _PaymentsInterface.objects.fromAccount },
            { object: "objects", key: "accounts", value: _PaymentsInterface.objects.accounts },
            type != 1 ? { object: "objects", key: "fromAccounts", value: _PaymentsInterface.objects.fromAccounts } : undefined,
            { object: "objects", key:"toAccounts", value: _PaymentsInterface.objects.toAccounts },
            { object: "transactionInput", value: _PaymentsInterface.transactionInput }
        ];
        multiUpdateStore.update();
        return pAccounts;
    }

    focusAmountInput = () => {
        let el_wiz_amount = document.getElementById("wiz_amount");
        if (el_wiz_amount) el_wiz_amount.focus();
    }

    extractAssets = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        const _accountLocale = get(accountLocale);
        let localCurrency = _accountLocale.currency;
        if (localCurrency.split("-").length > 1) localCurrency = localCurrency.split("-")[0];
        let assets = []
        assets = [
            _PaymentsInterface.transactionInput.fromCoin.coinCode+"-"+_PaymentsInterface.transactionInput.fromCoin.network,
            _PaymentsInterface.transactionInput.toCoin.coinCode+"-"+_PaymentsInterface.transactionInput.toCoin.network,
            localCurrency];
        
        let uniqueAssets = [...new Set(assets)];

        let assetItems = [];
        for (let ua of uniqueAssets) {
            let coin = ua.split("-")[0]
            let network =ua.split("-")[1]
           
            if (coin == "USD") {
                if (uniqueAssets.filter(c=> c.split("-")[0] == "USDC" || c.split("-")[0] == "USDT").length > 0) continue; // skip USD if USDC,USDT in array
            }
            assetItems.push({text:coin, value: coin, value2: network})
        }
        return assetItems
    }

    changeCoinCurrency = () => {
        const _PaymentsInterface = get(PaymentsInterface);
        _PaymentsInterface.transactionInput.amount = "";
        _PaymentsInterface.ui.amountFormat = `currency-${_PaymentsInterface.transactionInput.coinCurrency.coinCode}`;
        
        // let coinCurrencyNetwork = "";
        // _PaymentsInterface.transactionInput.coinCurrency.network = coinCurrencyNetwork
        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "ui", key: "amountFormat", value: _PaymentsInterface.ui.amountFormat },
            { object: "transactionInput", key: "amount", value: _PaymentsInterface.transactionInput.amount },
            { object: "transactionInput", key: "coinCurrency", value: _PaymentsInterface.transactionInput.coinCurrency }
        ];
        multiUpdateStore.update();
    }
}