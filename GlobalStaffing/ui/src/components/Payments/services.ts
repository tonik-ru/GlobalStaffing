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
        wizardSubtitle: "",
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
        newRecipientBank: false,
        newRecipientAccounting: false,
        ignoreRecipient:false, // one-time payment
        warnAutomaticNetworkSelect : false,
        newProfile: false,
        newProfileAdvanced: false,
        profileAvailableNetworks: [],
        profileLimitType: 0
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
        transactionSettings: {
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
        data: undefined,
        associatedProfiles : []
    },
    profile: {
        data: undefined,
        id: undefined
    }
}

export const PaymentsInterface = writable(clone(PaymentsMethods));

const newRecipientMethod = {
    name: "",
    company: "",
    address1: "",
    address2: "",
    city: "",
    state: "",
    zip: "",
    country: "",
    phone: "",
    accountingVendor: "",
    accountingCategory: "", // -1 new record
    emailAddress: "",
    ein: "",
    bankCompanyType: 0,
    bankAccountType: 0,
    bankCurrency: "",
    bankFirstName: "",
    bankLastName: "",
    bankAccountNum: "",
    bankRoutingNum: "",
    bankSwiftBic: "",
    bankCountry: "",
    categoryID: 0,
    typeID: 1,
    triggerID: 0,
    linkedCustomerID: 0,
    status: 2,
    accountingVendorNewName: "",
    accountingCategoryNewName: "",
    receipt: []
}
export const NewRecipient = writable(clone(newRecipientMethod));

/*
receipt: Public Class InvoiceV2Item
    Public Property id As Integer -1
    Public Property item As String note
    Public Property price As String
    Public Property qty As Integer
    Public Property status As eStatus 2
End Class
*/


const newProfileMethod = {
    type: 1, // None = 0 Wallet = 1 Exchange = 2 BitPay = 4 Withdraw = 5 BitRefill = 6
    segment: 1, // None = 0 Vendor = 1 Income = 2 Bank = 3 Wire = 4 GiftCard = 5 DebitCard = 6
    name: "",
    toAddress: "",
    description: "",
    addressID : 0,
    publicAddressID : 0,
    withdrawApiKey : "",
    withdrawBankName : "",
    withdrawAppID : 0,
    lastTransaction : "",
    lastAmount : 0,
    addressName : "",
    publicAddressName : "",
    withdrawExchangeID : 0,
    withdrawBankID : "",
    withdrawProxy : "",
    toCoinCode : "",
    fiatLimit7Day : 0,
    fiatLimit30Day : 0,
    Anonymous : 0,
    exchangeDelay : 0,
    exchangeSplit : 0,
    accountingCompanySale : "",
    accountingCompanySaleProxyID : 0,
    preferredNetwork : "",
    incomingWallet : "", // customer mapping (manual mapping from transactions, not used in wizard)
    status: 2,
    active:true // will make profile active // 0 is deactivated
}
export const NewProfile = writable(clone(newProfileMethod));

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
        const paymentMethods = clone(PaymentsMethods)
        
        // reset on switch
        _PaymentsInterface.transactionInput = paymentMethods.transactionInput;

        // HANDLE TYPE REQUIREMENTS
        await this.wizardAccounts();

        if (wizardType == 0) {
            _PaymentsInterface.ui.wizardTitle = "Transfer";
        } else if (wizardType == 1) {
            _PaymentsInterface.ui.wizardTitle = "Pay Someone";
            _PaymentsInterface.ui.wizardSubtitle = "";
            await this.recipientsGet();
        }

        // UPDATE STORES
        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "ui", value: _PaymentsInterface.ui }
        ];
        multiUpdateStore.update();
    }

    navigate = async (next: boolean = true) => {
        const _PaymentsInterface = get(PaymentsInterface);
        const wizardType = _PaymentsInterface.ui.wizardType;
        let activeStep = _PaymentsInterface.ui.wizardStep;
        
        let proceed = true;
        let keepStep = false;
        let estimate = _PaymentsInterface.objects.transactionSettings.transferEstimate 

        if (next) {
            switch (wizardType) {
                case 0:
                    // TRANSFER 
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
                            let transfer = await this.createTransaction(false);
                            if (!transfer) return;
                        }
                    }
                    break;
                case 1: {
                    // PAY SOMEONE
                    if (activeStep == 1) {
                        _PaymentsInterface.ui.wizardTitle = "Pay";
                        if (_PaymentsInterface.recipient.name) {
                            _PaymentsInterface.ui.wizardSubtitle = _PaymentsInterface.recipient.name;
                        }
                        _PaymentsInterface.profile.id = undefined;
                        _PaymentsInterface.profile.data = undefined;
                        _PaymentsInterface.ui.newProfile = false;
                        _PaymentsInterface.ui.newRecipientBank = false;
                        _PaymentsInterface.ui.newRecipientAccounting = false;
                       

                        if (_PaymentsInterface.ui.ignoreRecipient) {
                            _PaymentsInterface.ui.newProfile = true;
                            _PaymentsInterface.ui.newRecipient = false;
                            _PaymentsInterface.ui.wizardTitle = "Quick Pay";
                            
                        } else {
                            let passObj = {
                                id: _PaymentsInterface.ui.newRecipient ? -1 : _PaymentsInterface.recipient.id,
                                details: true
                            };
    
                            let recipientDetails = await this.recipientsGet(passObj);
                            recipientDetails.recipients = [];
                            let profiles = await this.profilesGet();
                            _PaymentsInterface.recipient.associatedProfiles = Array.isArray(profiles) && profiles.length ? profiles.filter(i => i.addressID == _PaymentsInterface.recipient.id) : [];
                            
                            if (!_PaymentsInterface.recipient.associatedProfiles.length) {
                                _PaymentsInterface.ui.newProfile = true;
                            }

                            multiUpdateStore.store = PaymentsInterface;
                            multiUpdateStore.set = [
                                { object: "recipient.data", value: recipientDetails },
                                { object: "objects.profiles", value: _PaymentsInterface.recipient.associatedProfiles }
                            ];
                            multiUpdateStore.update();
                        }


                    } else if (activeStep == 2) {
                        _PaymentsInterface.transactionInput.direction = 2; // force default to "receiving amount" in Pay someone case

                        if (_PaymentsInterface.ui.ignoreRecipient) {
                            // QUICK PAY, SELECTES/CREATES GENERIC RECIPIENT AND PROFILE(s)
                            let setupQuickPay = await this.handleGenericRecipient();
                            if (!setupQuickPay) {
                                proceed = false;
                            }
                        } else {
                            if (_PaymentsInterface.ui.newRecipient) {
                                let saveRecipient = await this.recipientSave();
                                if (saveRecipient === undefined) { 
                                    proceed = false;
                                } else {
                                    _PaymentsInterface.ui.newProfile = true;
                                    keepStep = true;
                                }
                            } else if (_PaymentsInterface.ui.newProfile) {
                                let saveProfile = await this.profileSave(_PaymentsInterface.recipient);
                                proceed = saveProfile === undefined ? false :true;
                            } else {
                                await this.profileGet();
                                await this.wizardPayAccountsSetup();
                            }
                        }

                        
                    } else if (activeStep == 3) {

                        estimate = await this.estimateAmount();
                        if (estimate && estimate.feeConfirmations && estimate.feeConfirmations.result == "fail") {
                            proceed = false;
                            modal.modalType = "Error";
                            modal.modalOpen = true
                            modal.modalTitle = estimate.feeConfirmations.message
                            modal.create();
                            return;
                        }
                        _PaymentsInterface.ui.wizardActionText = "Pay Now"
                    } else if (activeStep == 4) { 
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
                            let transfer = await this.createTransaction(false);
                            if (!transfer) return;
                    }
                }
            }
            if (!proceed) return;
            if (!keepStep) {
                activeStep += 1;
            }
        } else {
            // BACK
            switch (wizardType) {
                case 1: {
                    if (activeStep == 1) {
                        _PaymentsInterface.ui.wizardTitle = "Pay Someone";
                        _PaymentsInterface.ui.wizardSubtitle = "";
                        _PaymentsInterface.profile.id = undefined;
                        _PaymentsInterface.profile.data = undefined;
                        _PaymentsInterface.ui.newProfile = false;
                        _PaymentsInterface.ui.newRecipientBank = false;
                        _PaymentsInterface.ui.newRecipientAccounting = false;
                    } else if (activeStep == 2) {
                        _PaymentsInterface.ui.wizardTitle = "Pay Someone";
                        _PaymentsInterface.ui.wizardSubtitle = "";
                        if (_PaymentsInterface.ui.newProfile) {
                            // GOES BACK TO PROFILE SELECT // if new profile screen
                            let _resetProfile = clone(newProfileMethod);
                            _PaymentsInterface.ui.newProfile = false;
                            _PaymentsInterface.ui.newProfileAdvanced = false;
                            _PaymentsInterface.ui.profileAvailableNetworks = [];
                            updateStore.store = NewProfile;
                            updateStore.value = _resetProfile;
                            updateStore.update();
                            if (_PaymentsInterface.ui.ignoreRecipient) {
                                let _PaymentsMethods = clone(PaymentsMethods);
                                updateStore.store = PaymentsInterface;
                                updateStore.object = "recipient";
                                updateStore.value = _PaymentsMethods.recipient;
                                updateStore.update();
                            }
                            
                            if (!_PaymentsInterface.ui.ignoreRecipient && _PaymentsInterface.recipient.associatedProfiles.length) {
                                keepStep = true;
                            }
                        } else {
                            _PaymentsInterface.ui.wizardTitle = "Pay Someone";
                            _PaymentsInterface.ui.wizardSubtitle = "";
                        }
                        await this.recipientsGet();
                    } else if (activeStep == 3) {
                    } else if (activeStep == 4) {
                        _PaymentsInterface.ui.wizardActionText = "Continue";
                    }
                    break;
                }
            }

            if (!proceed) return;
            if (!keepStep) {
                activeStep -= 1;
            }
            if (activeStep < 1) activeStep = 1;
        }
        
        _PaymentsInterface.ui.wizardStep = activeStep;

        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "ui", value: _PaymentsInterface.ui },
            { object: "objects", value: _PaymentsInterface.objects },
            { object: "profile", value: _PaymentsInterface.profile },
        ];
        multiUpdateStore.update();
    }

    estimateAmount = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        const response = await fetch.POSTJSON("EstimateTransaction", { transaction: _PaymentsInterface.transactionInput });
        let res;
        if (response.ok) {
            res = await response.json();
            _PaymentsInterface.objects.transactionSettings.transferEstimate = res;
            _PaymentsInterface.transactionInput.fees = res.fromFees;
        }
        return res;
    }

    confirmFees = async () => { 
        alert("confirmed, pay!")
    }

    createTransaction = async (authed) => {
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
                success ? { object: "objects", key: "transactionSettings", value: clone(PaymentsMethods.objects.transactionSettings) } : null,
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
        // TYPE 1 = FROM ACCOUNT, TYPE 2 = TO ACCOUNT
        const _PaymentsInterface = get(PaymentsInterface);
        let _accounts = get(accountsIncludingSub);

        if (!_accounts || _accounts.length == 0) {
            _accounts = await getAccounts();
        }
        let pAccounts = [];

        if (type != 1) {
            _PaymentsInterface.objects.fromAccounts = [];
            _PaymentsInterface.objects.transactionSettings.fromAccount = undefined;
        }
        _PaymentsInterface.objects.toAccounts = [];
        _PaymentsInterface.objects.transactionSettings.toAccount = undefined;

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
                _PaymentsInterface.objects.transactionSettings.fromAccount = a;
                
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
                _PaymentsInterface.objects.transactionSettings.toAccount = a;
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
            { object: "objects", key: "fromAccount", value: _PaymentsInterface.objects.transactionSettings.fromAccount },
            { object: "objects", key: "accounts", value: _PaymentsInterface.objects.accounts },
            type != 1 ? { object: "objects", key: "fromAccounts", value: _PaymentsInterface.objects.fromAccounts } : undefined,
            { object: "objects", key:"toAccounts", value: _PaymentsInterface.objects.toAccounts },
            { object: "transactionInput", value: _PaymentsInterface.transactionInput }
        ];
        multiUpdateStore.update();
        return pAccounts;
    }

    wizardPayAccountsSetup = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        let _accounts = get(accountsIncludingSub);

        if (!_accounts || _accounts.length == 0) {
            _accounts = await getAccounts();
        }

        let profile = _PaymentsInterface.profile;
        if (profile.data && !profile.data.preferredNetwork) {
            let toCoinCode = profile.data.toCoinCode;
            let _publickTokens = get(publicTokens);
            let findToken = _publickTokens.filter(i => i.coinCode == toCoinCode);
            if (findToken.length) {
                profile.data.preferredNetwork = findToken[0].network;
                _PaymentsInterface.ui.warnAutomaticNetworkSelect = true;
            }
        }

        let fromAccount = undefined;
        let fromAccountID = _PaymentsInterface.transactionInput.fromAccountID;
        fromAccount = _accounts.filter(i => i.id == fromAccountID);
        fromAccount = fromAccount.length ? fromAccount[0] : undefined;

        _PaymentsInterface.objects.transactionSettings.fromAccount = fromAccount;
        _PaymentsInterface.transactionInput.fromAccountID = fromAccount.id;
        if (_PaymentsInterface.ui.ignoreRecipient) {
            _PaymentsInterface.transactionInput.coinCurrency.coinCode = profile.data.toCoinCode
            _PaymentsInterface.transactionInput.coinCurrency.network = profile.data.preferredNetwork;
        }else {
            _PaymentsInterface.transactionInput.coinCurrency.coinCode = fromAccount.coins[0].coinCode; 
            _PaymentsInterface.transactionInput.coinCurrency.network = fromAccount.coins[0].network; 
        }
        _PaymentsInterface.transactionInput.fromCoin.coinCode = fromAccount.coins[0].coinCode; 
        _PaymentsInterface.transactionInput.fromCoin.network = fromAccount.coins[0].network; 
        _PaymentsInterface.transactionInput.toProfileID = profile.id;
        _PaymentsInterface.transactionInput.toCoin.coinCode = profile.data.toCoinCode;
        _PaymentsInterface.transactionInput.toCoin.network = profile.data.preferredNetwork; 
        _PaymentsInterface.transactionInput.toAddress = profile.data.toAddress;
        _PaymentsInterface.transactionInput.toNetwork = profile.data.preferredNetwork;
        
        let coin = _PaymentsInterface.transactionInput.coinCurrency.coinCode;
        if (coin) {
            _PaymentsInterface.ui.amountFormat = `currency-${coin}`
        }

        _PaymentsInterface.objects.availableAssets = await this.extractAssets();

        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "objects", key: "fromAccount", value: _PaymentsInterface.objects.transactionSettings.fromAccount },
            { object: "objects.availableAssets", value: _PaymentsInterface.objects.availableAssets},
            { object: "transactionInput", value: _PaymentsInterface.transactionInput },
            { object: "ui", value: _PaymentsInterface.ui }
        ];
        multiUpdateStore.update();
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
            _PaymentsInterface.transactionInput.toCoin.coinCode+"-"+_PaymentsInterface.transactionInput.toCoin.network,
            _PaymentsInterface.transactionInput.fromCoin.coinCode+"-"+_PaymentsInterface.transactionInput.fromCoin.network,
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
            if (res && Array.isArray(res.recipients)) {
                for (let recipient of res.recipients) {
                    if (recipient.profiles && Array.isArray(recipient.profiles)) {
                        recipient["_addresses"] = recipient.profiles.map(i => i.toAddress).join(" ");
                    }
                }
            }
            updateStore.store = PaymentsInterface;
            updateStore.object = "objects.recipients";
            updateStore.value = res.recipients
            updateStore.update();
            r = res;
        }
        return r;
    }

    recipientSave = async (generic = false) => {
        let _NewRecipient = get(NewRecipient);
        if (!generic) {
            if (!_NewRecipient.company) {
                _NewRecipient.company = _NewRecipient.name;
            }
        } else {
            _NewRecipient.name = "Generic";
            _NewRecipient.company = "Generic";
            _NewRecipient.emailAddress = ""; //email not needed unless outgoing agreement -> special cases for later
        }
        let response = await fetch.POSTJSON("recipientSave", _NewRecipient);
        let res = undefined;
        if (response.ok) {
            res = await response.json();
        }
        return res;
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

    profileGet = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        let profileID = _PaymentsInterface.profile.id;
        if (profileID) {
            _PaymentsInterface.profile.data = _PaymentsInterface.objects.profiles.filter(i => i.id === profileID)[0];
        } else {
            _PaymentsInterface.profile.data = undefined;
        }

        updateStore.store = PaymentsInterface;
        updateStore.object = "profile.data";
        updateStore.value = _PaymentsInterface.profile.data;
        updateStore.update();

        return _PaymentsInterface.profile.data;
    }

    profileSave = async (recipient?) => {
        let _NewProfile = get(NewProfile);
       
        if (recipient && recipient.name === ("Generic")) {
            _NewProfile.name = `Generic | ${_NewProfile.toCoinCode}`;
            _NewProfile.active = false;
            _NewProfile.addressID = recipient.id;
        } else {
            if (_NewProfile.name == "") {
                _NewProfile.name = `${_NewProfile.toCoinCode} (${_NewProfile.preferredNetwork})`;
            }
            _NewProfile.addressID = recipient ? recipient.id : 0;
        }

        let response = await fetch.POSTJSON("saveProfile", { data: _NewProfile });
        let res = undefined;
        if (response.ok) {
            res = await response.json();
            console.log(res); 
        }
        return res;
    }

    handleGenericRecipient = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        let _NewProfile = get(NewProfile);
        let success = true;
        let recipientsList = [];
        if (!_PaymentsInterface.objects.recipients.length) {
            recipientsList = await this.recipientsGet();
            if (recipientsList && Array.isArray(recipientsList["recipients"])) {
                recipientsList = recipientsList["recipients"]
            }
        } else {
            recipientsList = _PaymentsInterface.objects.recipients
        }

        let genericRecipients = recipientsList.filter(i => i.name === ("Generic"));
        let saveProfile = false;
        if (genericRecipients.length) {
            _PaymentsInterface.recipient.id = genericRecipients[0].id;
            _PaymentsInterface.recipient.name = genericRecipients[0].name;
            _PaymentsInterface.recipient.data = genericRecipients[0];
            
            let profiles = await this.profilesGet();
            let associatedProfiles = _PaymentsInterface.recipient.associatedProfiles;
            associatedProfiles = Array.isArray(profiles) && profiles.length ? profiles.filter(i => i.addressID == _PaymentsInterface.recipient.id) : [];
            // if no profiles or profiles don't match coinCode
            if (!associatedProfiles.length ||
                (associatedProfiles.length && !associatedProfiles.filter(i => i.toCoinCode === _NewProfile.toCoinCode).length)) {
                saveProfile = true;
            }
            if (saveProfile) {
                let saveProfile = await this.profileSave(_PaymentsInterface.recipient);
                if (saveProfile && saveProfile.profile) {
                    multiUpdateStore.store = PaymentsInterface;
                    multiUpdateStore.set = [
                        { object: "profile.id", value: saveProfile.profile.id },
                        { object: "profile.data", value: saveProfile.profile }
                    ]
                    multiUpdateStore.update();
                } else {
                    success = false;
                }
            } else {
                if (associatedProfiles.length) {
                    // find proper profile by coin
                    let findProfile = associatedProfiles.filter(i => i.toCoinCode === _NewProfile.toCoinCode);
                    multiUpdateStore.store = PaymentsInterface;
                    multiUpdateStore.set = [
                        { object: "profile.id", value: findProfile[0].id },
                        { object: "profile.data", value: findProfile[0] }
                    ]
                    multiUpdateStore.update();
                }
            }
        } else {
            let saveRecipient = await this.recipientSave(true);
            await this.recipientsGet();
            if (saveRecipient && saveRecipient.recipient) {
                let r = saveRecipient.recipient;
                _PaymentsInterface.recipient.name = r.name;
                _PaymentsInterface.recipient.id = r.id;
                _PaymentsInterface.recipient.data = r;
                _PaymentsInterface.recipient.associatedProfiles = [];
                multiUpdateStore.store = PaymentsInterface;
                multiUpdateStore.set = [
                    { object: "recipient", value: _PaymentsInterface.recipient }
                ]
                multiUpdateStore.update();
            } else {
                success = false;
            }
            let saveProfile = await this.profileSave(_PaymentsInterface.recipient);
            if (saveProfile && saveProfile.profile) {
                multiUpdateStore.store = PaymentsInterface;
                multiUpdateStore.set = [
                    {object: "profile.id", value: saveProfile.profile.id},
                    {object: "profile.data", value: saveProfile.profile}
                ]
                multiUpdateStore.update();
            } else {
                success = false;
            }
        }

        if (success) {
            await this.wizardPayAccountsSetup();
        }
        return success;
    }

    availableNetworks = async (coinCode) => {
        if (!coinCode) return;
        const response = await fetch.POSTJSON("availableNetworks", { coinCode });
        if (response.ok) {
            let res = await response.json();
            updateStore.store = PaymentsInterface;
            updateStore.object = "ui.profileAvailableNetworks";
            updateStore.value = res;
            updateStore.update();
            return res;
        }
        
    }
}