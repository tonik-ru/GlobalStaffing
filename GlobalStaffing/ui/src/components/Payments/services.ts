import { writable, get } from 'svelte/store';
import fetch, { refreshToken } from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore, accounts, accountsIncludingSub, publicTokens, accountLocale } from '../../services/utilities/stores';
import { loadScript } from '../../services/utilities/general';
import { FormatString, round } from '../../services/utilities/format';
import { getAccounts} from '../Dashboard/services'
import { ModalCreate } from '../modals/modalHandler';

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;

const PaymentsMethods = {
    ui: {
        wizardType: 0,
        wizardStep: 1,
        transactionSuccess: false,
        wizardTitle: "Transfer",
        wizardActionText: "Continue",
        wizardCloseText: "Cancel",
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
        allowDust: false,
        newRecipient: false,
        newProfile : false
    },
    transactionInput: {
        authentication  : {},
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
        transferSettings: {
            transferEstimate: undefined,
            fromAccount : undefined,
            toAccount : undefined,

        },
        estimate: {
            includeETA      : false,
            includeNetworks : false
        },
        accounts: [],
        fromAccounts: [],
        toAccounts: [],
        availableAssets: [],
        recipients: [],
        profiles: [],
        modal: {
            open    : false,
            title   : "",
            text    : "",
            type    : "success"
        },
        authOpen : false
    },
    recipient: {
        name: "",
        id: -1,
        data: undefined
    },
    profile: {
        data: undefined,
        id: undefined
    }
}
export const PaymentsInterface = writable(clone(PaymentsMethods));

export class Payments {

    init = async () => {
        await this.handleType();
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

            const event = new CustomEvent('IMASKUpdate', { detail: {amount:round(prefilled,2)} });
            let wiz_amount:any = document.getElementById("wiz_amount")
            wiz_amount.dispatchEvent(event);
        }
    }

    handleType = async (type?) => {
        if (type) {
            await this.resetWizard(type);
        }
        const _PaymentsInterface = get(PaymentsInterface);
        const wizardType = _PaymentsInterface.ui.wizardType;

        // HANDLE TYPE REQUIREMENTS
        if (wizardType == 0) {
            await this.wizardAccounts();
            _PaymentsInterface.ui.wizardTitle = "Transfer";
        } else if (wizardType == 1) {
            _PaymentsInterface.ui.wizardTitle = "Pay Someone";
            _PaymentsInterface.objects.recipients = await this.recipientsGet();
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
        let activeStep = _PaymentsInterface.ui.wizardStep;
        
        let proceed = true;
        let estimate = _PaymentsInterface.objects.transferSettings.transferEstimate 

        if (!next) {
            activeStep -= 1;
            if (activeStep < 1) activeStep = 1;
        }
  
        if (next) {
            switch (wizardType) {
                case 0:
                    if (_PaymentsInterface.ui.transactionSuccess) {
                        await this.resetWizard(_PaymentsInterface.ui.wizardType);
                        return;
                    } else {
                        _PaymentsInterface.ui.wizardActionText = "Continue";
                        if (activeStep == 1) {
                            //_PaymentsInterface.ui.wizardStep = 2;
                            let coin = _PaymentsInterface.transactionInput.coinCurrency.coinCode;
                            if (coin) {
                                _PaymentsInterface.ui.amountFormat = `currency-${coin}`
                            }
                            _PaymentsInterface.objects.availableAssets = await this.extractAssets();
                        } else if (activeStep == 2) {
                            estimate = await this.estimateAmount();
                            if (estimate && estimate.feeConfirmations && estimate.feeConfirmations.result == "fail") {
                                proceed = false;
                                modal.modalType = "Error";
                                modal.modalOpen = true
                                modal.modalTitle = estimate.feeConfirmations.message
                                modal.create();
                                return;
                            }
                            _PaymentsInterface.ui.wizardActionText = "Transfer"
                        } else if (activeStep == 3) {
                            if (!estimate) {
                                return;
                            };
                            if (estimate && estimate.feeConfirmations && estimate.feeConfirmations.result == "confirm") {
                                proceed = false;
                                modal.modalType = "Warning";
                                modal.modalOpen = true
                                modal.modalTitle = "Fee Charge Confirmation"
                                modal.modalText = `Please confirm a charge of ${FormatString.Currency(estimate.feeConfirmations.needed)} to replenish your Gas Account and complete this transaction.`
                                modal.modalOnSubmit = () => this.confirmFees()
                                modal.modalProps = { width: 450, actionText: "Confirm & Transfer" }
                                modal.create();
                                return;
                            }
                            let transfer = await this.createTransfer(false);
                            if (!transfer) return;
                        }
                    }
                    break;
                case 1: {
                    if (activeStep == 1) {
                        let passObj = {
                            id: _PaymentsInterface.recipient.id,
                            details: true
                        };

                        let recipientDetails = await this.recipientsGet(passObj);
                        let profiles = await this.profilesGet();
                        let recipientAssociatedProfiles = Array.isArray(profiles) && profiles.length ? profiles.filter(i=>i.addressID == _PaymentsInterface.recipient.id ) : [];

                        multiUpdateStore.store = PaymentsInterface;
                        multiUpdateStore.set = [
                            {object: "recipient.data", value: recipientDetails},
                            {object: "objects.profiles", value: recipientAssociatedProfiles}
                        ];
                        multiUpdateStore.update();

                    } else if (activeStep == 2) {
                        debugger
                    }
                }
            }
            if (!proceed) return;
            activeStep += 1;
        }
        
        _PaymentsInterface.ui.wizardStep = activeStep;

        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "ui", value: _PaymentsInterface.ui },
            { object: "objects", value: _PaymentsInterface.objects },
        ];
        multiUpdateStore.update();
    }

    estimateAmount = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        const response = await fetch.POSTJSON("EstimateTransaction", { transaction: _PaymentsInterface.transactionInput });
        let res;
        if (response.ok) {
            res = await response.json();
            _PaymentsInterface.objects.transferSettings.transferEstimate = res;
        }
        return res;
    }

    confirmFees = async () => { 
        alert("confirmed, pay!")
    }

    createTransfer = async (authed) => {
        const _PaymentsInterface = get(PaymentsInterface);
        if (!authed) {
            _PaymentsInterface.transactionInput.authentication = {};
        }
        const response = await fetch.POSTJSON("CreateTransaction",  _PaymentsInterface.transactionInput );
        let success = false;
        if (response.ok) {
            let res = await response.json();

            let _ui = _PaymentsInterface.ui;

            if (res && res.authentication && res.authentication.success) {
                success = true;
                _ui.transactionSuccess = true;
                _ui.wizardCloseText = "Close";
                _ui.wizardActionText = "New Transaction";
            } else {
                success = false;
                _ui.transactionSuccess = false;
            }
            multiUpdateStore.store = PaymentsInterface;
            multiUpdateStore.set = [
                success ? { object: "transactionInput", value: clone(PaymentsMethods.transactionInput) } : null,
                success ? { object: "objects", key: "transferSettings", value: clone(PaymentsMethods.objects.transferSettings) } : null,
                success ? { object: "ui", value : _ui } : null,
                !success && res.authentication ? { object: "transactionInput", key: "authentication", value: res.authentication } : null,
                !success && res.authentication ? { object: "objects", key: "authOpen", value: true } : null
            ];
            multiUpdateStore.update();
        }
        return success;
    }

    resetWizard = async (type?) => {
        let _PaymentsMethods = clone(PaymentsMethods);
        if (type) {
            _PaymentsMethods.ui.wizardType = type;
        }

        updateStore.store = PaymentsInterface;
        updateStore.value = _PaymentsMethods
        updateStore.update();
    }

    wizardAccounts = async (type?) => {
        const _PaymentsInterface = get(PaymentsInterface);
        let _accounts = get(accountsIncludingSub);

        if (!_accounts || _accounts.length == 0) {
            _accounts = await getAccounts();
        }
        let pAccounts = [];

        if (type != 1) {
            _PaymentsInterface.objects.fromAccounts = [];
            _PaymentsInterface.objects.transferSettings.fromAccount = undefined;
        }
        _PaymentsInterface.objects.toAccounts = [];
        _PaymentsInterface.objects.transferSettings.toAccount = undefined;

        for (let a of _accounts) {
            let isPush = false;
            if (a.isTransferAllowed && (!a.nftStore || a.subAccount) && a.typeAccount != "apiconnector" && !a.isCreditAccount) {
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
                _PaymentsInterface.objects.transferSettings.fromAccount = a;
                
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
                _PaymentsInterface.objects.transferSettings.toAccount = a;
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
            { object: "objects", key: "fromAccount", value: _PaymentsInterface.objects.transferSettings.fromAccount },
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

    recipientsGet = async (passObj?) => {
        let pass = passObj ? passObj : {}
        const response = await fetch.POSTJSON("recipientsGet", pass);
        let r;
        if (response.ok) {
            let res = await response.json();
            let recipients = res["recipients"];
            r = recipients;
        }
        return r;
    }
    profilesGet = async (passObj?) => {
        let pass = passObj ? passObj : {}
        const response = await fetch.POSTJSON("getProfiles", pass);
        let r = []
        if (response.ok) {
            let res = await response.json();
            r = res;
        }
        return r;
    }
}