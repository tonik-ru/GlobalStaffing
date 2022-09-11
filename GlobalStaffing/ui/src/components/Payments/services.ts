import { writable, get } from 'svelte/store';
import fetch, { refreshToken } from '../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore, accounts, accountsIncludingSub, publicTokens, accountLocale, menus } from '../../services/utilities/stores';
import { loadScript,isSafe, sortArray } from '../../services/utilities/general';
import { FormatString, round } from '../../services/utilities/format';
import {  Validate } from '../../services/utilities/validate'
import { getAccounts} from '../Dashboard/services'
import { Accounts } from '../Accounts/services'
import { ModalCreate } from '../modals/modalHandler';
import { RecurringModals } from '../modals/recurringModals';
import { Transactions } from '../Dashboard/services';
import { getSessionSettings } from '../../main-shared';

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;
const recurringModals = new RecurringModals;

let permissions = get(menus);
let previousWizardType = 0;

const PaymentsMethods = {
    ui: {
        startingType: 0,
        wizardType: 0,
        wizardStep: 1,
        transactionSuccess: false,
        wizardTitle: "",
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
        showDoneButton: false, // used to save recipient or profile and not continue wizard steps (appears top right of wizard)
        doneButtonFunction: undefined,
        amountFormat: undefined,
        selectDestination: false,
        editFromDestination: false,
        newRecipient: false,
        editRecipient: false,
        editRecipientBank: false,
        newRecipientBank: false,
        newRecipientAccounting: false,
        newRecipientDetails: false,
        allowAccounting: false,
        profileSetRecipientUpdate : false,
        ignoreRecipient: false, // one-time payment
        warnAutomaticNetworkSelect : false,
        newProfile: false,
        editProfile: false,
        newProfileAdvanced: false,
        profileAvailableNetworks: [],
        profileLimitType: 0,
        balanceConvertedToWorkingCoin: "",
        enterDynamicWalletAddress: false,
        dynamicWalletAddress: "",
        accountsNeedsReloading: false,
    },
    transactionInput: {
        authentication_atempt: 0,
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
            toAccount: undefined,
            feesConfirmed : false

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
        modal: {
            open    : false,
            title   : "",
            text    : "",
            type    : "success"
        },
        authOpen: false,
        transactionConfirmationData: undefined,
        apps: [],
        withdrawAppID: 0,
        withdrawalApps: []
    },
    recipient: {
        name: "",
        id: -1,
        data: undefined,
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
    bankCurrency: "USD",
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
    withdrawProxy: "",
    // _coin: [{
    //     coinCode: "",
    //     network: ""
    // }],
    toCoinCode : "",
    preferredNetwork : "",
    fiatLimit7Day : 0,
    fiatLimit30Day : 0,
    Anonymous : 0,
    exchangeDelay : 0,
    exchangeSplit : 0,
    accountingCompanySale : "",
    accountingCompanySaleProxyID : 0,
    incomingWallet : "", // customer mapping (manual mapping from transactions, not used in wizard)
    status: 2,
    active:true, // will make profile active // 0 is deactivated
    _dynamicWallet: false,
}
export const NewProfile = writable(clone(newProfileMethod));

export class Payments {

    init = async (keepSources = false, type=0) => {
        await this.handleType(type,keepSources);
    }

    convertAmount = async (fromAmount, fromCoinCode, fromNetwork, toCoinCode, toNetwork) => {
        let res = undefined;
        const response = await fetch.POSTJSON("convertAmount", { fromAmount, fromCoinCode, fromNetwork, toCoinCode, toNetwork });
        if (response.ok) {
            res = await response.json();
        }
        return res;
    }

    prefillAmount = async (prefill) => {
        const _PaymentsInterface = get(PaymentsInterface);
        if (prefill === 100) {
            _PaymentsInterface.transactionInput.prefill = prefill;
        } else {
            _PaymentsInterface.transactionInput.prefill = 0
        }
        // _PaymentsInterface.transactionInput.amount = "";
        const response = await fetch.POSTJSON("EstimateTransaction", { transaction: _PaymentsInterface.transactionInput });
        if (response.ok) {
            let res = await response.json();
            let decimals = res && res["CoinCurrency"] && res["CoinCurrency"]["decimals"] ? res["CoinCurrency"]["decimals"] : 2
            let maxInWallet = res["maxCoinCurrency"];
            let decimal = res.CoinCurrency ? res.CoinCurrency.coinCode.startsWith("USD") ? 2 : res.CoinCurrency.decimals : 6;
            let prefilled = Number((maxInWallet * prefill) / 100);

            const event = new CustomEvent('IMASKUpdate', { detail: {amount:round(prefilled,decimals)} });
            let wiz_amount:any = document.getElementById("wiz_amount")
            wiz_amount.dispatchEvent(event);
        }
    }

    clearPrefill = async () => { 
        const _PaymentsInterface = get(PaymentsInterface);
        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "transactionInput.prefill", value: undefined },
        ];
        multiUpdateStore.update();
    }

    handleType = async (type?, keepSources = false) => {
        if (type != undefined) {
            await this.resetWizard(type,false,keepSources);
        }
        const _PaymentsInterface = get(PaymentsInterface);
        const wizardType = _PaymentsInterface.ui.wizardType;
        _PaymentsInterface.ui.wizardTitle = _PaymentsInterface.ui.wizardStepsBar.initial[wizardType].text;

        const paymentMethods = clone(PaymentsMethods)

        if (keepSources && wizardType === previousWizardType) { // will keep source and desctination wallets selected, but only if the same wizard type, on switch it will force clear
            paymentMethods.transactionInput.fromAccountID = _PaymentsInterface.transactionInput.fromAccountID
            paymentMethods.transactionInput.toAccountID = _PaymentsInterface.transactionInput.toAccountID
            paymentMethods.recipient = _PaymentsInterface.recipient;
        }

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

        previousWizardType = wizardType;

        // UPDATE STORES
        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "ui", value: _PaymentsInterface.ui },
            { object: "recipient", value: paymentMethods.recipient}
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

        _PaymentsInterface.ui.showDoneButton = false;
        _PaymentsInterface.ui.doneButtonFunction = undefined;
        _PaymentsInterface.ui.enterDynamicWalletAddress = false;
debugger
        if (next) {
            if (_PaymentsInterface.ui.transactionSuccess) {
                await this.resetWizard(_PaymentsInterface.ui.wizardType);
                return;
            } 
            switch (wizardType) {
                case 0:
                    // TRANSFER 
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
                        // _PaymentsInterface.ui.wizardActionText = "Transfer"
                    } else if (activeStep == 3) {
                        if (!estimate) {
                            return;
                        };
                        if (estimate && estimate.feeConfirmations && estimate.feeConfirmations.result == "confirm" && !_PaymentsInterface.objects.transactionSettings.feesConfirmed) {
                            proceed = false;
                            modal.modalType = "Warning";
                            modal.modalOpen = true
                            modal.modalTitle = "Fee Charge Confirmation"
                            modal.modalText = `Please confirm a charge of ${FormatString.Currency(estimate.feeConfirmations.needed)} to replenish your Gas Account and complete this transaction.`
                            modal.modalOnSubmit = () => this.confirmFees();
                            modal.modalCloseOnSubmit = true;
                            modal.modalProps = { width: 450, actionText: "Confirm & Transfer" }
                            modal.create();
                            return;
                        }
                        _PaymentsInterface.objects.transactionSettings.feesConfirmed = false; // reset
                        let transfer = await this.createTransaction(false);
                        if (!transfer) return;
                    }
                    break;
                case 1: {
                    // PAY SOMEONE
                    if (activeStep == 1) {
                        
                        if (!_PaymentsInterface.transactionInput.fromAccountID && !_PaymentsInterface.ui.editRecipient) {
                            return;
                        }

                        _PaymentsInterface.ui.wizardTitle = "Payment to";
                        if (_PaymentsInterface.recipient.name) {
                            _PaymentsInterface.ui.wizardSubtitle = _PaymentsInterface.recipient.name;
                        }
                        _PaymentsInterface.profile.id = undefined;
                        _PaymentsInterface.profile.data = undefined;
                        _PaymentsInterface.ui.newProfile = false;
                        _PaymentsInterface.ui.newRecipientBank = false;
                        _PaymentsInterface.ui.newRecipientAccounting = false;
                        _PaymentsInterface.ui.selectDestination = false;

                        if (_PaymentsInterface.ui.ignoreRecipient) {
                            _PaymentsInterface.ui.newProfile = true;
                            _PaymentsInterface.ui.newRecipient = false;
                            _PaymentsInterface.ui.wizardTitle = "Quick Pay";
                        } else {
                            if (_PaymentsInterface.recipient.id == -1) {
                                _PaymentsInterface.ui.newRecipient = true;
                            }
                            let recipient = await this.recipientGet(_PaymentsInterface.ui.newRecipient ? -1 : _PaymentsInterface.recipient.id);
                            if (!_PaymentsInterface.ui.newRecipient && (!recipient || !recipient.recipients.length || (recipient && recipient.recipients[0] && !recipient.recipients[0].profiles.length))) {
                                _PaymentsInterface.ui.newProfile = true;
                                if (isSafe(() => recipient.recipients[0].bankAccountNum) && recipient.recipients[0].bankAccountNum) { // DEFAULT TO NEW WIRE TRANSFER SCREEN INSTEAD OF NEW WALLET
                                    updateStore.store = NewProfile;
                                    updateStore.object = "type";
                                    updateStore.value = 5
                                    updateStore.update();
                                }
                            } else {
                                _PaymentsInterface.ui.selectDestination = !_PaymentsInterface.ui.newRecipient;
                            }
                            if (_PaymentsInterface.ui.newRecipient) {
                                updateStore.store = NewRecipient;
                                updateStore.object = "name";
                                updateStore.value = _PaymentsInterface.recipient.name
                                updateStore.update();
                            } else if (_PaymentsInterface.ui.editRecipient) {
                                await this.gotoStateEditRecipient();
                            }
                        }


                    } else if (activeStep == 2) {
                        let _NewProfile = get(NewProfile);

                        if (_PaymentsInterface.ui.ignoreRecipient) {
                            // QUICK PAY, SELECTES/CREATES GENERIC RECIPIENT AND PROFILE(s)
                            let setupQuickPay = await this.handleGenericRecipient();
                            if (!setupQuickPay) {
                                proceed = false;
                            }
                        } else {
                            if (_PaymentsInterface.ui.editRecipientBank && !_PaymentsInterface.ui.editFromDestination) {
                                _PaymentsInterface.ui.editFromDestination = true;
                                keepStep = true
                            } else if (_PaymentsInterface.ui.editRecipient && !_PaymentsInterface.ui.editFromDestination ||
                                (!_PaymentsInterface.ui.selectDestination && (_PaymentsInterface.ui.newRecipient || _PaymentsInterface.ui.editRecipient) &&
                                    (!_PaymentsInterface.ui.editRecipientBank || (_PaymentsInterface.ui.editRecipientBank && _PaymentsInterface.ui.editFromDestination)))
                            ) { // FROM INITIAL STEP 2, NOT FROM DESTINATION LIST->EDIT
                                let saveRecipient = await this.recipientSave();
                                
                                if (saveRecipient === undefined) {
                                    proceed = false;
                                } else {
                                    if (saveRecipient.recipient && Array.isArray(saveRecipient.recipient.profiles) && saveRecipient.recipient.profiles.length) {
                                        _PaymentsInterface.ui.selectDestination = true;
                                        _PaymentsInterface.ui.newProfile = false;
                                    } else {
                                        _PaymentsInterface.ui.newProfile = true;
                                    }
                                    _PaymentsInterface.ui.newRecipient = false;
                                    _PaymentsInterface.ui.editRecipient = false;

                                    if (_PaymentsInterface.ui.editRecipientBank && _PaymentsInterface.ui.editFromDestination) { // EDIT BANK INFORMATION FROM NEW/EDIT PROFILE
                                        _PaymentsInterface.ui.editRecipientBank = false;
                                        _PaymentsInterface.ui.editRecipient = false;
                                        _PaymentsInterface.ui.editProfile = true;
                                        _PaymentsInterface.ui.newProfile = false;
                                        _PaymentsInterface.ui.selectDestination = false;
                                    }

                                    _PaymentsInterface.ui.editFromDestination = false;
                                    keepStep = true;
                                }
                                
                            } else if (_PaymentsInterface.ui.newProfile && !_PaymentsInterface.ui.editRecipientBank && !this.useExistingAccount) { // ADD NEW DESTINATION
                                
                                let allowSaveProfile = true;
                                
                                if (_NewProfile.type == 5) { // WIRE TRANSFER PROFILE 
                                    if (_PaymentsInterface.ui.profileSetRecipientUpdate) { //RECIPIENT DOESN'T HAVE BANK INFO YET - UPDATE BANKING + CREATE PROFILE
                                        let _NewRecipient = get(NewRecipient);
                                        let saveRecipient = await this.recipientUpdateDuringProfile(_NewRecipient);
                                        if (!saveRecipient) allowSaveProfile = false;
                                    }
                                }

                                if (allowSaveProfile) {
                                    let saveProfile = await this.profileSave(_PaymentsInterface.recipient);
                                    if (saveProfile) {
                                        if (saveProfile.profile && saveProfile.profile.type == 1 && !saveProfile.profile.toAddress) { // NEW PROFILE IS DYNAMIC WALLET
                                            _PaymentsInterface.ui.selectDestination = false;
                                            _PaymentsInterface.ui.enterDynamicWalletAddress = true;
                                            keepStep = true;
                                        }
                                        _PaymentsInterface.ui.editFromDestination = false;
                                        _PaymentsInterface.ui.newProfile = false;
                                        _PaymentsInterface.ui.editProfile = false;
                                    }
                                    proceed = saveProfile == undefined ? false : true;
                                }
                            } else if (_PaymentsInterface.ui.selectDestination && _PaymentsInterface.ui.editRecipient) { // DESTINATION LIST->EDIT RECIPIENT BANK (FROM DESTINATION SCREEN)
                                _PaymentsInterface.ui.selectDestination = false;
                                _PaymentsInterface.ui.editFromDestination = true;
                                await this.gotoStateEditRecipient();
                                keepStep = true;
                            } else if (_PaymentsInterface.ui.editProfile && _PaymentsInterface.ui.selectDestination) {// DESTINATION LIST->EDIT PROFILE
                                let _NewProfile = get(NewProfile);
                                _PaymentsInterface.ui.newProfile = true;
                                _PaymentsInterface.ui.selectDestination = false;
                                _PaymentsInterface.ui.editFromDestination = true;
                                if (_NewProfile.type == 1 && _NewProfile.toAddress == "") {
                                    _NewProfile._dynamicWallet = true;
                                }
                                _PaymentsInterface.ui.showDoneButton = true;
                                _PaymentsInterface.ui.doneButtonFunction = async () => await this.profileEditDone(_PaymentsInterface.recipient);
                                keepStep = true;
                            } else if (_PaymentsInterface.ui.selectDestination && !_PaymentsInterface.ui.editProfile && !_PaymentsInterface.ui.editRecipient) { // PREVENT PROFILE SELECT THAT IS BANK LINKED PROFILE BUT USER HAS NO BANKING INFORMATION STORED // case can happen if recipient removed bank information after profile created
                                let profileID = _PaymentsInterface.profile.id;
                                let selectedProfile = undefined;
                                if (isSafe(() => _PaymentsInterface.recipient.data.recipients[0])) {
                                    selectedProfile = _PaymentsInterface.recipient.data.recipients[0].profiles.filter(i => i.id == profileID);
                                    if (selectedProfile.length) {
                                        selectedProfile = selectedProfile[0]
                                        _PaymentsInterface.profile.data = selectedProfile; // GET PROFILE AND STORE INTO PROFILE DATA
                                    } else {
                                        selectedProfile = undefined
                                    }
                                }

                                if (!selectedProfile) {
                                    // PROFILE NOT CLICKED, BUT !ONLY ONE! SO SYSTEM WILL AUTO SELECT PROFILE AND PROCEED
                                    let recipientProfiles = _PaymentsInterface.recipient.data.recipients[0].profiles;
                                    if (recipientProfiles.length) {
                                        _PaymentsInterface.profile.id = recipientProfiles[0].id;
                                        selectedProfile = recipientProfiles[0];
                                        if (selectedProfile.type == 1 && !selectedProfile.toAddress) {
                                            _PaymentsInterface.ui.enterDynamicWalletAddress = true;
                                            keepStep = true
                                        }
                                    }
                                }

                                if (selectedProfile) { // CHECK IF PROFILE IS BANK AND RECIPIENT IS MISSING BANK INFO   
                                    if (selectedProfile.type == 1) {
                                        _PaymentsInterface.transactionInput.direction = 1; // cryto wallet transactions to sending direction
                                    } else {
                                        _PaymentsInterface.transactionInput.direction = 2; // force default to "receiving amount" in Pay someone case
                                    }
                                    if (selectedProfile.type == 5) { //bank
                                        let rInfo = _PaymentsInterface.recipient.data.recipients[0];
                                        if (!rInfo.bankAccountNum || !rInfo.bankCountry || !rInfo.address1 || !rInfo.ein || !rInfo.emailAddress || !rInfo.country || !rInfo.company || !rInfo.zip) { // MISSING RECIPIENT DATA
                                            keepStep = true;
                                            await this.wizardEditProfile(selectedProfile.id)
                                        } else if (!selectedProfile.withdrawAppID) { // CHECK PROFILE withdrawAppID
                                            let genericWire = await this.createWyreUser();
                                            if (genericWire == undefined || !Array.isArray(genericWire) || (Array.isArray(genericWire) && !genericWire.length)) {
                                                // modal.modalType = "error";
                                                // modal.modalOpen = true
                                                // modal.modalTitle = "Missing permissions to link destination with application id"
                                                // modal.modalText = "Please contact your account owner or customer support for further assistance."
                                                // modal.create();
                                                proceed = false;
                                            } else if (Array.isArray(genericWire) && genericWire.length == 1 && genericWire[0].id) {
                                                selectedProfile.withdrawAppID = genericWire[0].id;
                                                _PaymentsInterface.objects.withdrawalApps = genericWire;
                                                await this.profileUpdateWithdrawalAppID(selectedProfile, genericWire[0].id);
                                            } else if (Array.isArray(genericWire) && genericWire.length > 1) {
                                                _PaymentsInterface.objects.withdrawalApps = genericWire;
                                                await this.wizardEditProfile(selectedProfile.id) // FORCE PROFILE EDIT IF WIRE TRANSFER APP ID IS NOT SET AND THERE MULTIPLE APPS FROM CREATEWYREUSER API
                                                proceed = false;
                                            }

                                        }
                                    } else if (_PaymentsInterface.ui.selectDestination && _PaymentsInterface.profile && _PaymentsInterface.profile.data && _PaymentsInterface.profile.data.type == 1 && !_PaymentsInterface.profile.data.toAddress) { // DYNAMIC WALLET GO TO WALLET ADDRESSA INPUT SCREEN
                                        _PaymentsInterface.ui.selectDestination = false;
                                        _PaymentsInterface.ui.enterDynamicWalletAddress = true;
                                        keepStep = true;
                                    }
                                }
                            } 

                            if (proceed && !keepStep) {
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
                        } else if (!estimate) {
                            proceed = false;
                        }
                        // _PaymentsInterface.ui.wizardActionText = "Pay Now"
                    } else if (activeStep == 4) { 
                         if (!estimate) {
                                return;
                            };
                            if (estimate && estimate.feeConfirmations && estimate.feeConfirmations.result == "confirm" && !_PaymentsInterface.objects.transactionSettings.feesConfirmed) {
                                proceed = false;
                                modal.modalType = "Warning";
                                modal.modalOpen = true
                                modal.modalTitle = "Fee Charge Confirmation"
                                modal.modalText = `Please confirm a charge of ${FormatString.Currency(estimate.feeConfirmations.needed)} to replenish your Gas Account and complete this transaction.`
                                modal.modalOnSubmit = () => this.confirmFees()
                                modal.modalCloseOnSubmit = true;
                                modal.modalProps = { width: 450, actionText: "Confirm & Transfer" }
                                modal.create();
                                return;
                        }
                        _PaymentsInterface.objects.transactionSettings.feesConfirmed = false; // reset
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

            _PaymentsInterface.objects.withdrawAppID = 0;
            _PaymentsInterface.objects.withdrawalApps = [];

            switch (wizardType) {
                case 0: {
                    if (activeStep == 1) {
                        _PaymentsInterface.ui.balanceConvertedToWorkingCoin = "";
                    } else if (activeStep == 2) {
                        const _PaymentsInterfaceReset = await this.resetWizard(wizardType, true, false);
                        _PaymentsInterface.objects = _PaymentsInterfaceReset.objects;
                    }
                    break;
                }
                case 1: {
                    if (activeStep == 1) {

                    } else if (activeStep == 2) {
                        _PaymentsInterface.ui.dynamicWalletAddress = "";
                        _PaymentsInterface.ui.profileSetRecipientUpdate = false;


                        if (_PaymentsInterface.ui.editFromDestination) { // EDIT FROM SELECT DESTINATION
                            _PaymentsInterface.ui.editFromDestination = false;
                            if (_PaymentsInterface.ui.editRecipientBank) {
                                let genericWire = await this.createWyreUser();
                                _PaymentsInterface.objects.withdrawalApps = genericWire;
                                _PaymentsInterface.ui.editRecipient = false
                                _PaymentsInterface.ui.editRecipientBank = false
                            } else {
                                _PaymentsInterface.ui.editRecipient = false;
                                _PaymentsInterface.ui.newRecipient = false;
                                _PaymentsInterface.ui.selectDestination = true;
                                _PaymentsInterface.ui.newProfile = false;
                                _PaymentsInterface.ui.editProfile = false;
                                _PaymentsInterface.profile.id = 0;
                                await this.resetNewProfile();
                            }
                            await this.recipientGet(_PaymentsInterface.recipient.id);
                            keepStep = true
                        } else if (_PaymentsInterface.ui.editProfile) { //IF EDIT PROFILE
                            _PaymentsInterface.ui.newProfile = false;
                            _PaymentsInterface.ui.editProfile = false;
                            _PaymentsInterface.ui.selectDestination = true;
                            await this.resetNewProfile();
                            keepStep = true
                        } else if (_PaymentsInterface.ui.enterDynamicWalletAddress) {
                            _PaymentsInterface.ui.enterDynamicWalletAddress = false;
                            _PaymentsInterface.ui.selectDestination = true;
                            keepStep = true;
                        } else {
                            _PaymentsInterface.ui.wizardTitle = "Pay Someone";
                            _PaymentsInterface.ui.wizardSubtitle = "";
                            await this.resetNewProfile();
                            // await this.recipientsGet();
                            if (_PaymentsInterface.ui.ignoreRecipient) {
                                _PaymentsInterface.recipient.name = ""
                            }
                            await this.resetNewRecipient();
                            if (_PaymentsInterface.ui.newProfile && !_PaymentsInterface.ui.ignoreRecipient) { // GOES BACK TO PROFILE SELECT // if new profile screen
                                if (!_PaymentsInterface.ui.ignoreRecipient && isSafe(()=>_PaymentsInterface.recipient.data.recipients[0].profiles.length)) {
                                    keepStep = true;
                                }
                                await this.resetNewProfile();
                            } else {
                                // _PaymentsInterface.recipient.name = "";
                                // _PaymentsInterface.recipient.id = -1;
                                // _PaymentsInterface.recipient.data = undefined;
                            }
                            
                            _PaymentsInterface.ui.selectDestination = _PaymentsInterface.ui.newProfile ? true : false;
                            
                            if (_PaymentsInterface.ui.selectDestination && !_PaymentsInterface.ui.ignoreRecipient) {
                                await this.recipientGet(_PaymentsInterface.recipient.id);
                            }

                            _PaymentsInterface.profile.id = undefined;
                            _PaymentsInterface.profile.data = undefined;
                            _PaymentsInterface.ui.newProfile = false;
                            _PaymentsInterface.ui.editProfile = false;
                            _PaymentsInterface.ui.newProfileAdvanced = false;
                            _PaymentsInterface.ui.profileAvailableNetworks = [];
                            _PaymentsInterface.ui.newRecipient = false;
                            _PaymentsInterface.ui.editRecipient = false;
                            _PaymentsInterface.ui.newRecipientBank = false;
                            _PaymentsInterface.ui.newRecipientAccounting = false;
                            _PaymentsInterface.ui.newRecipientDetails = false;
                            _PaymentsInterface.ui.ignoreRecipient = false;


                        }
                        
                    } else if (activeStep == 3) {
                        _PaymentsInterface.ui.dynamicWalletAddress = "";
                        _PaymentsInterface.profile.id = undefined;
                        _PaymentsInterface.profile.data = undefined;
                        _PaymentsInterface.ui.newProfile = _PaymentsInterface.ui.ignoreRecipient;
                        _PaymentsInterface.ui.newProfileAdvanced = false;
                        _PaymentsInterface.ui.selectDestination = !_PaymentsInterface.ui.ignoreRecipient;
                        _PaymentsInterface.ui.profileSetRecipientUpdate = false;

                        await this.resetTransactionInput();
  
                        //let recipients = await this.recipientsGet();
                        await this.recipientGet(_PaymentsInterface.recipient.id);
                        // if (recipients) {
                        //     _PaymentsInterface.objects.recipients = recipients.recipients;
                        // }
                    } else if (activeStep == 4) {
                        _PaymentsInterface.ui.wizardActionText = "Continue";
                    }
                    break;
                }
            }

            if (!proceed) {
                return;
            }
            if (!keepStep) {
                activeStep -= 1;
            }
            if (activeStep < 1) {
                activeStep = 1;
            }
        }

        if (!_PaymentsInterface.ui.ignoreRecipient && (_PaymentsInterface.ui.editProfile || _PaymentsInterface.ui.newProfile || _PaymentsInterface.ui.newRecipient || _PaymentsInterface.ui.editRecipient || _PaymentsInterface.ui.editRecipientBank)) {
            _PaymentsInterface.ui.wizardActionText = "Save & Continue";
        } else if (wizardType == 0 && activeStep == 3) {
            _PaymentsInterface.ui.wizardActionText = "Transfer Now"
        } else if (wizardType == 1 && activeStep == 4) {
            _PaymentsInterface.ui.wizardActionText = "Pay Now"
        } else {
            _PaymentsInterface.ui.wizardActionText = "Continue";
        }

        _PaymentsInterface.ui.wizardStep = activeStep;

        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "ui", value: _PaymentsInterface.ui },
            { object: "profile", value: _PaymentsInterface.profile },
            { object: "objects", value: _PaymentsInterface.objects }
        ];
        multiUpdateStore.update();
    }

    estimateAmount = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        const response = await fetch.POSTJSON("EstimateTransaction", { transaction: _PaymentsInterface.transactionInput });
        let res = undefined;
        if (response.ok) {
            res = await response.json();
            _PaymentsInterface.objects.transactionSettings.transferEstimate = res;
            _PaymentsInterface.transactionInput.fees = res.fromFees;
        }
        return res;
    }

    confirmFees = async () => { 
        updateStore.store = PaymentsInterface;
        updateStore.object = "objects.transactionSettings.feesConfirmed";
        updateStore.value = true;
        updateStore.update();
        await this.navigate(true);
    }

    createTransaction = async (authed) => {
        const _PaymentsInterface = get(PaymentsInterface);
        if (!authed) {
            _PaymentsInterface.transactionInput.authentication = {};
        }

        if (!_PaymentsInterface.transactionInput.toAddress && _PaymentsInterface.ui.dynamicWalletAddress) { // INSERT DYNAMIC WALLET ADDRESS CASE
            _PaymentsInterface.transactionInput.toAddress = _PaymentsInterface.ui.dynamicWalletAddress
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
                _ui.accountsNeedsReloading = true;
            } else {
                success = false;
                _ui.transactionSuccess = false;
            }
            console.log({..._PaymentsInterface.objects.transactionSettings, ...res});
            // if (!_PaymentsInterface.objects.authOpen){
                updateStore.store = PaymentsInterface;
                updateStore.object = 'transactionInput';
                updateStore.key = 'authentication_atempt';
                updateStore.value = _PaymentsInterface.transactionInput.authentication_atempt + 1;
                updateStore.update();
            // }

            multiUpdateStore.store = PaymentsInterface;
            multiUpdateStore.set = [
                success ? { object: "objects.transactionConfirmationData", value: {..._PaymentsInterface.objects.transactionSettings, ...res} } : null,
                success ? { object: "transactionInput", value: clone(PaymentsMethods.transactionInput) } : null,
                success ? { object: "objects", key: "transactionSettings", value: clone(PaymentsMethods.objects.transactionSettings) } : null,
                success ? { object: "ui", value : _ui } : null,
                !success && res.authentication ? { object: "transactionInput", key: "authentication", value: res.authentication } : null,
                _PaymentsInterface.transactionInput.authentication_atempt < 2 && !success && res.authentication ? { object: "objects", key: "authOpen", value: true } : null
            ];
            multiUpdateStore.update();

            console.log('Attempt', _PaymentsInterface.transactionInput.authentication_atempt);

            if (!success && res.authentication  && _PaymentsInterface.transactionInput.authentication_atempt  >= 2){
                modal.modalType = "Error";
                modal.modalOpen = true;
                modal.modalTitle = "Authentication Failed";
                modal.modalOnClose = async () => {
                    multiUpdateStore.store = PaymentsInterface;
                    multiUpdateStore.set = [
                        { object: "transactionInput", key: "authentication", value: res.authentication },
                        { object: "transactionInput", key: "authentication_atempt", value: 0 },
                        res.authentication.attempts >= 2 ? { object: "objects", key: "authOpen", value: true } : null
                    ];
                    multiUpdateStore.update();
                }
                modal.create();
            }
            
            
        }
        return success;
    }

    resetWizard = async (type?, reinit = true, keepSources = false) => {
        let _PaymentsMethods = clone(PaymentsMethods);
        if (type != undefined) {
            _PaymentsMethods.ui.wizardType = type;
            _PaymentsMethods.ui.wizardTitle = _PaymentsMethods.ui.wizardStepsBar.initial[type].text;
        }

        if (keepSources) {
            const _PaymentsInterface = get(PaymentsInterface);
            _PaymentsMethods.transactionInput.fromAccountID = _PaymentsInterface.transactionInput.fromAccountID
            _PaymentsMethods.transactionInput.toAccountID = _PaymentsInterface.transactionInput.toAccountID
            _PaymentsMethods.recipient = _PaymentsInterface.recipient;
            await this.wizardAccounts(2); // make sure to reselect toCoin | needs refresh because from/to accounts lists are updated dynamically preventing from/to acc to be equal
        }

        updateStore.store = PaymentsInterface;
        updateStore.value = _PaymentsMethods
        updateStore.update();
        if (reinit) {
            await getSessionSettings({notifications:true });
            await this.init(keepSources,type);
        }
        return _PaymentsMethods
    }

    wizardAccounts = async (source?) => {
        debugger
        // source 1 = FROM ACCOUNT, source 2 = TO ACCOUNT
        const _PaymentsInterface = get(PaymentsInterface);
        let _accounts = get(accountsIncludingSub);

        if (!_accounts || _accounts.length == 0) {
            _accounts = await getAccounts();
        }
        let pAccounts = [];

        if (source === 2) {
            _PaymentsInterface.objects.fromAccounts = [];
            _PaymentsInterface.objects.transactionSettings.fromAccount = undefined;
        }
        _PaymentsInterface.objects.toAccounts = [];
        _PaymentsInterface.objects.transactionSettings.toAccount = undefined;

        for (let a of _accounts) {
            let isPush = false;
            if ((a.isTransferAllowed && (!a.nftStore || a.subAccount) && a.typeAccount != "apiconnector" && !a.isCreditAccount && !a.multiCoin) || a.type === 6) {
                pAccounts.push(a);
                isPush = true;
            }
            if (!isPush) continue;
            if (source !== 1 && a.balanceFiat > 1 && a.type !== 6) { // type 6 = debit card for fund card functionality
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
            }

            if (source === 2 && _PaymentsInterface.transactionInput.toAccountID == a.id) {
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
            { object: "objects", key: "accounts", value: _PaymentsInterface.objects.accounts },
            { object: "objects.fromAccounts", value: _PaymentsInterface.objects.fromAccounts },
            { object: "objects.toAccounts", value: _PaymentsInterface.objects.toAccounts },
            source !== undefined ? { object: "objects.transactionSettings.fromAccount", value: _PaymentsInterface.objects.transactionSettings.fromAccount } : null,
            source !== undefined ? { object: "transactionInput", value: _PaymentsInterface.transactionInput } : null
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
        if (profile && !profile.data) {
            profile.data = await this.profileGet(profile.id);
            if (profile.data && profile.data.length) {
                profile = profile[0];
                updateStore.store = PaymentsInterface;
                updateStore.object = "profile.data";
                updateStore.value = profile;
                await updateStore.update();
            }
        }

        // let isBankTransfer = _PaymentsInterface.
            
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
        if (profile && profile.data && profile.data.toCoinCode) {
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
        let profileToAddress = profile.data.toAddress;
        if (profile.data.type == 1 && !profileToAddress && _PaymentsInterface.ui.dynamicWalletAddress) { // INSERT DYNAMIC WALLET ADDRESS CASE
            profileToAddress = _PaymentsInterface.ui.dynamicWalletAddress;
        }
        _PaymentsInterface.transactionInput.toAddress = profileToAddress;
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

        await this.changeDirection();
        // await this.changeCoinCurrency();
    }

    changeDirection = async () => {
        const _PaymentsInterface = get(PaymentsInterface);

        let direction = _PaymentsInterface.transactionInput.direction; // sending 1, receiving 2
        let from = _PaymentsInterface.transactionInput.fromCoin;
        let to = _PaymentsInterface.transactionInput.toCoin;

        if (direction == 1) {
            _PaymentsInterface.transactionInput.coinCurrency.coinCode = from.coinCode;
            _PaymentsInterface.transactionInput.coinCurrency.network = from.network;
        } else {
            _PaymentsInterface.transactionInput.coinCurrency.coinCode = to.coinCode;
            _PaymentsInterface.transactionInput.coinCurrency.network = to.network;
        }

        updateStore.store = PaymentsInterface;
        updateStore.object = "transactionInput";
        updateStore.value = _PaymentsInterface.transactionInput;
        updateStore.update();

        await this.changeCoinCurrency();
        this.focusAmountInput();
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

    changeCoinCurrency = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        _PaymentsInterface.transactionInput.amount = "";
        _PaymentsInterface.ui.amountFormat = `currency-${_PaymentsInterface.transactionInput.coinCurrency.coinCode}`;
        
        if (!_PaymentsInterface.transactionInput.coinCurrency.coinCode.startsWith("USD")) {
            let fromAmount = _PaymentsInterface.objects.transactionSettings.fromAccount.coins[0].balanceCoin;
            let convAmount = await this.convertAmount(fromAmount, _PaymentsInterface.transactionInput.fromCoin.coinCode, _PaymentsInterface.transactionInput.fromCoin.network, _PaymentsInterface.transactionInput.coinCurrency.coinCode, _PaymentsInterface.transactionInput.coinCurrency.network)
            if (convAmount && convAmount.amountCoin) {
                _PaymentsInterface.ui.balanceConvertedToWorkingCoin = convAmount.amountCoin + " " + _PaymentsInterface.transactionInput.coinCurrency.coinCode;
            }
        } else {
             _PaymentsInterface.ui.balanceConvertedToWorkingCoin = ""   
        }

        // let coinCurrencyNetwork = "";
        // _PaymentsInterface.transactionInput.coinCurrency.network = coinCurrencyNetwork
        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "ui", key: "amountFormat", value: _PaymentsInterface.ui.amountFormat },
            { object: "ui", key: "balanceConvertedToWorkingCoin", value: _PaymentsInterface.ui.balanceConvertedToWorkingCoin },
            { object: "transactionInput", key: "amount", value: _PaymentsInterface.transactionInput.amount },
            { object: "transactionInput", key: "coinCurrency", value: _PaymentsInterface.transactionInput.coinCurrency }
        ];
        multiUpdateStore.update();
    }

    recipientsGet = async () => {
        const response = await fetch.POSTJSON("recipientsGet", {});
        let r;
        if (response.ok) {
            let res = await response.json();
            if (res && Array.isArray(res.recipients)) {
                for (let recipient of res.recipients) {
                    if (!recipient) continue;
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

    recipientGetSettings = async () => { 
        const response = await fetch.POSTJSON("recipientsGet", { id: -1, details: true });
        let res;
        if (response.ok) {
            res = await response.json();
            delete res["recipients"];
        }
        return res;
    }

    recipientGet = async (id) => {
        const response = await fetch.POSTJSON("recipientsGet", { id, details: true });
        let r;
        if (response.ok) {
            let res = await response.json();

            let recipientData = undefined
            if (id === -1) {
                res.recipients = [];
            } else {
                res.recipients = res.recipients.filter(i=>i.id == id)
            }
            
            if (Array.isArray(res.recipients) && res.recipients.length) {
                for (let recipient of res.recipients) {
                    if (recipient.profiles && Array.isArray(recipient.profiles)) {
                        recipient["_addresses"] = recipient.profiles.map(i => i.toAddress).join(" ");
                    }
                }
            }
            recipientData = res
            multiUpdateStore.store = PaymentsInterface;
            multiUpdateStore.set = [
                id !== -1 ? { object: "recipient.name", value: recipientData && recipientData.recipients.length ? recipientData.recipients[0].name : "" } : null,
                { object: "recipient.id", value: id },
                { object: "recipient.data", value: recipientData },
            ];
            multiUpdateStore.update();
            // console.log(recipientData);

            r = res;
        }
        return r;
    }

    recipientSave = async (generic = false) => {
        let res = undefined;
        if (Validate("wiz_transfer")) {
            let _NewRecipient = get(NewRecipient);
            const _PaymentsInterface = get(PaymentsInterface);
            if (!_PaymentsInterface.ui.newRecipientDetails) {
                let _newRecipientMethod = clone(newRecipientMethod);
                delete _newRecipientMethod.typeID
                delete _newRecipientMethod.status
                delete _newRecipientMethod.name
                delete _newRecipientMethod.company
                delete _newRecipientMethod.receipt
                _NewRecipient = {..._NewRecipient, ..._newRecipientMethod}
            }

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
            
            if (response.ok) {
                res = await response.json();
                if (res.recipient.profiles === undefined) {
                    res.recipient.profiles = []; // server doesn't bring profiles key, adding jic
                }
             
                let dataObj = { ..._PaymentsInterface.recipient.data, recipients: [res.recipient] }
                multiUpdateStore.store = PaymentsInterface;
                multiUpdateStore.set = [
                    {object: "recipient.id", value: res.recipient.id},
                    {object: "recipient.name", value: res.recipient.name},
                    { object: "recipient.data", value: dataObj }
                ];
                multiUpdateStore.update();
            }
        }
        return res;
    }

    recipientUpdateDuringProfile = async (recipientData) => {
        const _PaymentsInterface = get(PaymentsInterface);
        let savedRecipient = undefined;

        if (isSafe(() => _PaymentsInterface.recipient.data.recipients[0])) {
            let selRec = _PaymentsInterface.recipient.data.recipients[0];
            selRec = recipientData;
            selRec.status = 3;

            let response = await fetch.POSTJSON("recipientSave", selRec);
            let res = undefined;
            if (response.ok) {
                res = await response.json();
                savedRecipient = res;
                if (res && res.recipient) {
                    if (isSafe(() => _PaymentsInterface.recipient.data.recipients[0])) {
                        _PaymentsInterface.recipient.data.recipients[0] = res.recipient;
                        updateStore.store = PaymentsInterface;
                        updateStore.object = "recipient.data";
                        updateStore.value = _PaymentsInterface.recipient.data;
                        await updateStore.update();
                    }
                }
            }
        }
        return savedRecipient;
    }

    wizardGetApps = async () => {
        let _Accounts = new Accounts;
        let apps = await _Accounts.getApps();
        if (!apps) return undefined;
        let bankWithdrawalApps = apps.filter((i) => i.exchangeID == 3 && i.withdrawAvailable);
        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "objects.apps", value: apps },
            { object: "objects.withdrawalApps", value: bankWithdrawalApps}
        ];
        multiUpdateStore.update();
        return {apps,bankWithdrawalApps};
    }

    recipientEdit = async (id, bank = false) => {
        let apps = undefined;
        if (bank) {
            let recipient = await this.gotoStateEditRecipient(true); // will populate edit bank fields
            multiUpdateStore.store = PaymentsInterface;
            multiUpdateStore.set = [
                { object: "ui.editRecipientBank", value: true },
                {object: "ui.editFromDestination", value:false}
            ];
            multiUpdateStore.update();

            updateStore.store = NewRecipient;
            updateStore.value = recipient
            updateStore.update();
            apps = await this.wizardGetApps();            
        }
        if (!bank || (bank && apps.apps)) {
            multiUpdateStore.store = PaymentsInterface;
            multiUpdateStore.set = [
                { object: "ui.editRecipient", value: true },
                {object: "ui.editRecipientBank", value: bank}
            ];
            multiUpdateStore.update();
            await this.navigate(true);
        }
    }

    recipientRemove = async (event:any) => {
        if (!event && !event.id) return;
        let response = await fetch.POSTJSON("recipientSave", { id: event.id, status: 4 });
        let res = undefined;
        if (response.ok) {
            res = await response.json();
        }
        await this.recipientsGet();
        return res;
    }

    recipientEditDone = async () => {
        let recSave = await this.recipientSave(false);
        if (recSave) {
            await this.navigate(false);
        }

    }

    gotoStateEditRecipient = async (onlyGetRecipient=false, clearSteps = false) => {
        const _PaymentsInterface = get(PaymentsInterface);
        let showRecipientsDetails = false;
        let allowAccounting = false;
        let recipientData = _PaymentsInterface.recipient.data.recipients[0];
        if (_PaymentsInterface.recipient.data.qboExists) {
            allowAccounting = true;
        }
        recipientData.status = 3; // update status
        if (recipientData.profiles && recipientData.profiles.length && recipientData.profiles.filter(i=>i.type == 5).length) {
            showRecipientsDetails = true;
        } else {
            if (recipientData.bankCompanyType == 1 || recipientData.address1 || recipientData.emailAddress || recipientData.bankAccountNum || recipientData.accountingCategory || recipientData.accountingVendor) {
                showRecipientsDetails = true;
            }
        }
        if (!onlyGetRecipient) {
            _PaymentsInterface.ui.newProfile = false;
            _PaymentsInterface.ui.newRecipient = false;
            _PaymentsInterface.ui.editRecipient = true;
            _PaymentsInterface.ui.allowAccounting = allowAccounting;
            _PaymentsInterface.ui.newRecipientDetails = showRecipientsDetails;
            _PaymentsInterface.ui.newRecipientBank = recipientData && recipientData.bankAccountNum ? true : false;
            _PaymentsInterface.ui.newRecipientAccounting = recipientData && recipientData.categoryID ? true : false;
            _PaymentsInterface.ui.showDoneButton = true;
            _PaymentsInterface.ui.doneButtonFunction = ()=>this.recipientEditDone();
            updateStore.store = NewRecipient;
            updateStore.value = recipientData
            updateStore.update();
        }

        return recipientData;
    }

    paySomeoneNew = async () => {
        if (Validate("wiz_transfer")) {
            await this.navigate(true)
        }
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

    profileGet = async (id:number|string = -1) => {
        let profile = undefined;
        const response = await fetch.POSTJSON("getProfiles", { id: id });
        if (response.ok) {
            let res = await response.json();
            profile = res;
        }
        // const _PaymentsInterface = get(PaymentsInterface);
        // let profiles = _PaymentsInterface.recipient.data && Array.isArray(_PaymentsInterface.recipient.data.recipients) ? _PaymentsInterface.recipient.data.recipients[0].profiles : [];
        // let profile = undefined;
        // if (profiles.length) {
        //     profile = profiles.filter(i => i.id === id);
        // }
        // if (profile && profile.length) {
        //     profile = profile[0];
        //     updateStore.store = PaymentsInterface;
        //     updateStore.object = "profile.data";
        //     updateStore.value = profile;
        //     updateStore.update();
        // }

        return profile;
    }

    useExistingAccount = false;
    profileSave = async (recipient) => {
        let res = undefined;
        if (Validate("wiz_transfer")) {
            let _NewProfile = get(NewProfile);
            const _PaymentsInterface = get(PaymentsInterface);
            let save = true;

            // sometimes server returns recipient.recipient (I think if there is an error)
            if (recipient && recipient.recipient) {
                recipient = recipient.recipient;
            }

            let withdrawalApps = [];

            _NewProfile.active = true;

            if (_NewProfile.type == 5 || _NewProfile.type == 55) {
                if (_NewProfile.type == 5) { // WIRE TRANSFER
                    let recipientData = _PaymentsInterface.recipient.data.recipients[0];
                    if (!recipientData.bankFirstName) {
                        let _NewRecipient = get(NewRecipient);
                        recipientData = _NewRecipient;
                    }
                    if (_NewProfile.name === "") {
                        _NewProfile.name = recipientData.bankFirstName + " " + recipientData.bankLastName + `(${recipientData.bankAccountNum.substr(recipientData.bankAccountNum.length - 4)})`
                    }
                    _NewProfile.addressID = recipient ? recipient.id : 0;
                    _NewProfile.withdrawAppID = _PaymentsInterface.objects.withdrawAppID; // PROFILE NEEDS WITHDRAWAPPID (APP that will be used to make transfer with, mostly "Generic" unless changed by user in advanced settings of wizard)
                    if (!_NewProfile.withdrawAppID) {
                        let genericWire = await this.createWyreUser();
                        if (genericWire == undefined || !Array.isArray(genericWire) || (Array.isArray(genericWire) && !genericWire.length)) {
                            // modal.modalType = "error";
                            // modal.modalOpen = true
                            // modal.modalTitle = "Missing permissions to create wire destination"
                            // modal.modalText = "Please contact your account owner or customer support for further assistance."
                            // modal.create();
                            save = false;
                        } else if (Array.isArray(genericWire) && genericWire.length == 1 && genericWire[0].id) {
                            _NewProfile.withdrawAppID = genericWire[0].id;
                            withdrawalApps = genericWire;
                        }
                    }
                } else { // BANK WITHDRAWAL
                    if (!_PaymentsInterface.objects.withdrawAppID) save = false;
                    _NewProfile.addressID = recipient ? recipient.id : 0;
                    _NewProfile.withdrawAppID = _PaymentsInterface.objects.withdrawAppID;
                }
            } else {
                if (!_PaymentsInterface.ui.editProfile && _PaymentsInterface.recipient && _PaymentsInterface.recipient.data && Array.isArray(_PaymentsInterface.recipient.data.recipients)) {
                    let recipientData = _PaymentsInterface.recipient.data.recipients[0]
                    if (Array.isArray(recipientData.profiles) && recipientData.profiles.length) {
                        let matchExistingProfile = recipientData.profiles.filter(i=>i.toAddress === _NewProfile.toAddress && i.toCoinCode === _NewProfile.toCoinCode && i.preferredNetwork === _NewProfile.preferredNetwork)
                        if (matchExistingProfile.length && !this.useExistingAccount) {
                            modal.modalType = "Warning";
                            modal.modalOpen = true
                            modal.modalTitle = "Existing destination found"
                            modal.modalText = "We found a destination with the same wallet address, coin and network. Continue with existing destination or add a different one."
                            modal.modalActionText = "Use existing";
                            modal.modalCloseOnSubmit = true;
                            modal.modalOnSubmit = async () => {
                                this.useExistingAccount = true;
                                updateStore.store = PaymentsInterface;
                                updateStore.object = "profile.id";
                                updateStore.value = matchExistingProfile[0].id; // set profile id so wizardPayAccountsSetup can find it if selection missing
                                updateStore.update();
                                await this.navigate(true);
                                this.useExistingAccount = false;
                            }
                            modal.create();
                            save = false
                        }
                    }
                }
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
            }

            if (_PaymentsInterface.ui.editProfile) {
                _NewProfile.status = 3; // update profile
            }

            if (save) {
                let storeType = _NewProfile.type;
                if (_NewProfile.type == 55) {
                    _NewProfile.type = 5 // 55 used by UI only, server reads 5, (wire/withdrawal is very similar, only ui changes)
                }
                let response = await fetch.POSTJSON("saveProfile", { data: _NewProfile });
                if (response.ok) {
                    res = await response.json();
                    multiUpdateStore.store = PaymentsInterface;
                    multiUpdateStore.set = [
                        { object: "profile.id", value: res.profile.id },
                        { object: "profile.data", value: res.profile },
                        { object: "objects.withdrawalApps", value: withdrawalApps }
                    ]
                    multiUpdateStore.update();
                } else {
                    if (storeType == 55) {
                        _NewProfile.type = 55;
                    }
                }
            }
        }
        return res;
    }

    profileUpdateWithdrawalAppID = async (profileID, withdrawAppID) => {
        let res = undefined;
        let profile = await this.profileGet(profileID)
        if (profile && profile.length) {
            let response = await fetch.POSTJSON("saveProfile", { data: { ...profile[0], withdrawAppID:withdrawAppID, status:3 } });
            if (response.ok) {
                res = await response.json();
            }
        }
        return res;
    }

    profileEditDone = async (recipient) => {
        let ps = await this.profileSave(recipient);
        if (ps) {
            await this.navigate(false);
        }
    }

    profileRemove = async (profile) => {
        let response = await fetch.POSTJSON("saveProfile", { data: {...profile,status:4,type:1} } ); //harcoded type:1 until server code is fixed because it's brining type 0
        let res = undefined;
        if (response.ok) {
            res = await response.json();
        }
        return res;
    }

    wizardRemoveBank = async (recipientObj) => {

    }

    wizardEditProfile = async (profileID: number | string) => {
        let profile = await this.profileGet(profileID);
        if (!profile || !profile.length) return;
        profile = profile[0];
        let profileSetRecipientUpdate = false;
        // WIRE TRANSFER
        let withdrawalApps = [];
        let genericWireID = null;
        let showRecipientsDetails = false;
        if (profile.type == 5) {
            showRecipientsDetails = true;

            if (profile.segment == 3) { // BANK WITHDRAWAL 
                let apps = await this.wizardGetApps(); // also saves objects.withdrawalApps
                if (apps && apps.bankWithdrawalApps.length) {
                    withdrawalApps = apps.bankWithdrawalApps;
                    genericWireID = profile.withdrawAppID
                }

            } else if (profile.segment == 4) { // WIRE TRANSFER
                let genericWire = await this.createWyreUser();
                if (genericWire == undefined || !Array.isArray(genericWire) || (Array.isArray(genericWire) && !genericWire.length)) {
                    return false;
                }
                withdrawalApps = genericWire;
                if (genericWire && Array.isArray(genericWire) && genericWire.length == 1 && genericWire[0].id) {
                    genericWireID = genericWire[0].id;
                }
            }

            let _PaymentsInterface = get(PaymentsInterface);
            let rInfo = _PaymentsInterface.recipient.data.recipients[0];
            if (!rInfo.bankAccountNum || !rInfo.bankCountry || !rInfo.address1 || !rInfo.ein || !rInfo.emailAddress || !rInfo.country || !rInfo.company || !rInfo.zip) { // MISSING RECIPIENT DAT
                profileSetRecipientUpdate = true;
                let _NewRecipient = get(NewRecipient);
                _NewRecipient = isSafe(() => _PaymentsInterface.recipient.data.recipients[0]) ? _PaymentsInterface.recipient.data.recipients[0] : _NewRecipient;
                updateStore.store = NewRecipient;
                updateStore.value = _NewRecipient;
                await updateStore.update();
            }

        }

        multiUpdateStore.store = NewProfile;
        multiUpdateStore.set = [
            { value: profile },
        ];
        multiUpdateStore.update();

        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "profile.data", value:profile},
            { object: "ui.editProfile", value: true },
            { object: "ui.newRecipientDetails", value: showRecipientsDetails },
            { object: "ui.profileSetRecipientUpdate", value: profileSetRecipientUpdate },
            { object: "objects.withdrawAppID", value: profile.withdrawAppID ? profile.withdrawAppID : genericWireID },
            { object: "objects.withdrawalApps", value: withdrawalApps}
        ];
        multiUpdateStore.update();

        await this.navigate(true);
    }

    wizardRemoveProfile = async (profile) => {
        await this.profileRemove(profile);
        const _PaymentsInterface = get(PaymentsInterface);
        let recipient = await this.recipientGet(_PaymentsInterface.recipient.id);
        let profiles = [];
        if (recipient && recipient.recipients && recipient.recipients[0] && Array.isArray(recipient.recipients[0].profiles)) {
            profiles = recipient.recipients[0].profiles;
        }
        if (!profiles.length) {
            multiUpdateStore.store = PaymentsInterface;
            multiUpdateStore.set = [
                { object: "ui.newProfile", value: true},
                { object: "ui.selectDestination", value: false}
            ];
            multiUpdateStore.update();
            this.resetNewProfile();
        }
    }

    resetNewProfile = async () => {
        let _resetProfile = clone(newProfileMethod);
        updateStore.store = NewProfile;
        updateStore.value = _resetProfile;
        updateStore.update();

        updateStore.store = PaymentsInterface;
        updateStore.object = "ui.profileAvailableNetworks";
        updateStore.value = [];
        updateStore.update();
        return _resetProfile;
    }

    resetNewRecipient = async () => {
        let _resetRecipient = clone(newRecipientMethod);
        updateStore.store = NewRecipient;
        updateStore.value = _resetRecipient;
        updateStore.update();
        return _resetRecipient;
    }

    resetTransactionInput = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        let _PaymentsMethods = clone(PaymentsMethods);
        let _resetTransactionInput = _PaymentsMethods.transactionInput;

        // keep from account selected so wizard doesn't crash on reinit from 2nd step
        _resetTransactionInput.fromAccountID = _PaymentsInterface.transactionInput.fromAccountID;
        _resetTransactionInput.fromCoin = _PaymentsInterface.transactionInput.fromCoin;

        updateStore.store = PaymentsInterface;
        updateStore.object = "transactionInput";
        updateStore.value = _resetTransactionInput;
        updateStore.update();
        return _resetTransactionInput;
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
            _PaymentsInterface.recipient.data = {recipients: genericRecipients};

            let profiles = _PaymentsInterface.recipient.data && Array.isArray(_PaymentsInterface.recipient.data.recipients) ? _PaymentsInterface.recipient.data.recipients[0].profiles : [];
            // if no profiles or profiles don't match coinCode
            if (!profiles.length ||
                (profiles.length && !profiles.filter(i => i.toCoinCode === _NewProfile.toCoinCode).length)) {
                saveProfile = true;
            }
            if (saveProfile) {
                let saveProfile = await this.profileSave(_PaymentsInterface.recipient);
                if (!saveProfile) {
                    success = false;
                }
            } else {
                if (profiles.length) {
                    // find proper profile by coin
                    let findProfile = profiles.filter(i => i.toCoinCode === _NewProfile.toCoinCode);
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
            if (!saveRecipient) {
                success = false;
            }
            if (success) {
                let saveProfile = await this.profileSave(saveRecipient);
                if (!saveProfile) {
                    success = false;
                }
            }
        }

        if (success) {
            await this.wizardPayAccountsSetup();
        }
        return success;
    }

    createWyreUser = async () => {
        const response = await fetch.POSTJSON("createWyreUser", {});
        let res;
        if (response.ok) {
            res = await response.json();
            // updateStore.store = PaymentsInterface;
            // updateStore.object = "objects.apps";
            // updateStore.value = res;
            // updateStore.update();
        } else {
            res = undefined
        }
        return res
    }

    addAnotherDestination = async () => {
        const _PaymentsInterface = get(PaymentsInterface);
        multiUpdateStore.store = PaymentsInterface;
        multiUpdateStore.set = [
            { object: "profile.data", value: undefined },
            { object: "ui.newProfile", value: true },
            { object: "ui.selectDestination", value: false },
        ];
        multiUpdateStore.update();
        await this.resetNewProfile();

        if (isSafe(() => _PaymentsInterface.recipient.data.recipients[0]) && _PaymentsInterface.recipient.data.recipients[0].bankAccountNum) {
            updateStore.store = NewProfile;
            updateStore.object = "type";
            updateStore.value = 5
            await updateStore.update();
        }
        await this.initCreateNewDestination();
    }

    initCreateNewDestination = async (type?) => {
        const _newProfileMethod = clone(newProfileMethod)
        let _NewProfile = get(NewProfile)
        const _PaymentsInterface = get(PaymentsInterface);
        let _NewRecipient:any = get(NewRecipient);
        let profileSetRecipientUpdate = false;
        let newRecipientDetails = false;
        let withdrawalApps = []

        let saveType;
        if (type) {
            saveType = type;
        } else {
            saveType = _NewProfile.type;
        }
        _NewProfile = _newProfileMethod
        _NewProfile.type = saveType;

        let proceed = true;
        // WIRE TRANSFER
        if (_NewProfile.type == 5) {
            // FILL OUT NEWRECIPIENT WITH STORED RECIPIENT DATA
            _NewRecipient = isSafe(() => _PaymentsInterface.recipient.data.recipients[0]) ? _PaymentsInterface.recipient.data.recipients[0] : _NewRecipient;
            if (_PaymentsInterface.recipient.data && !_PaymentsInterface.recipient.data.aggreementTrigger) {
                let recipientSettings = await this.recipientGetSettings();
                _PaymentsInterface.recipient.data = { ..._PaymentsInterface.recipient.data, ...recipientSettings }
            }
            if (!_NewRecipient || (_NewRecipient && (!_NewRecipient.bankAccountNum || !_NewRecipient.bankCountry || !_NewRecipient.address1 || !_NewRecipient.emailAddress || !_NewRecipient.country || !_NewRecipient.company || !_NewRecipient.zip))) {
                if (permissions["Recipients"]) {
                    profileSetRecipientUpdate = true;
                } else {
                    await recurringModals.noRecipientsPermissions();
                    proceed = false;
                }

            }
            // update NewRecipient right away to avoid recipient inputs data bad bind (bind early)
            updateStore.store = NewRecipient;
            updateStore.value = _NewRecipient;
            await updateStore.update();

            let genericWire = await this.createWyreUser();
            if (genericWire == undefined || !Array.isArray(genericWire) || (Array.isArray(genericWire) && !genericWire.length)) {
                proceed = false;
            } else {
                withdrawalApps = genericWire;
            }

            if (isSafe(() => _PaymentsInterface.recipient.data.recipients[0])) {
                let fn = _PaymentsInterface.recipient.data.recipients[0].bankFirstName;
                let ln = _PaymentsInterface.recipient.data.recipients[0].bankLastName;
                if (!_NewProfile.name && fn) {
                    _NewProfile.name = fn + " " + ln;
                }
            }
        } else if (_NewProfile.type == 55) {
            let apps = await this.wizardGetApps(); // also saves objects.withdrawalApps
            if (!apps || !apps.bankWithdrawalApps || (apps.bankWithdrawalApps && !apps.bankWithdrawalApps.length)) {
                modal.modalType = "error";
                modal.modalOpen = true
                modal.modalTitle = "Missing Withdrawal API or Permissions"
                modal.modalText = "Please contact your account owner or customer support for further assistance."
                modal.create();
                proceed = false;
            }
        }

        if (proceed) {
            if (_NewProfile.type == 55 || _NewProfile.type == 5) {
                newRecipientDetails = true;
            }
            updateStore.store = NewProfile;
            updateStore.value = _NewProfile;
            await updateStore.update();

            multiUpdateStore.store = PaymentsInterface;
            multiUpdateStore.set = [
                { object: "ui.newProfileAdvanced", value: false },
                { object: "ui.newRecipientDetails", value: newRecipientDetails },
                {object: "ui.profileSetRecipientUpdate", value:profileSetRecipientUpdate},
                _NewProfile.type == 5 ? {object: "objects.withdrawalApps", value:withdrawalApps} : null
            ];
            multiUpdateStore.update();
        } else {
            await this.initCreateNewDestination(1);
        }

    }

    availableNetworks = async (coinCode) => {
        if (!coinCode) return;
        const response = await fetch.POSTJSON("availableNetworks", { coinCode });
        if (response.ok) {
            let res = await response.json();
            let defaultNet = res.filter(i => i.isDefault);
            // DEFAULT SELECTS SHOULD NOT HAPPEN IF THERE ARE MULTIPLE DEFAULTS OR PRESELECTS IN DATA (CASE USDT which has default ETH and TRX networks)
            if (defaultNet.length > 1) {
                defaultNet = [];
            }
            // updateStore.store = NewProfile;
            // updateStore.object = "preferredNetwork"
            // updateStore.value = defaultNet.length ? defaultNet[0].network : "";
            // updateStore.update();

            updateStore.store = PaymentsInterface;
            updateStore.object = "ui.profileAvailableNetworks";
            updateStore.value = res;
            updateStore.update();
            return res;
        }

    }

    onCloseWizard = async () => {
        const _PaymentsInterface = get(PaymentsInterface);

        if (_PaymentsInterface.ui.accountsNeedsReloading) {
            let _Transactions = new Transactions
            await _Transactions.dashboardRecentTransactions();
            let _accounts = await getAccounts(true,true);
        }

        updateStore.store = PaymentsInterface;
        updateStore.value = clone(PaymentsMethods);
        updateStore.update();

        updateStore.store = NewRecipient;
        updateStore.value = clone(newRecipientMethod);
        updateStore.update();

        updateStore.store = NewProfile;
        updateStore.value = clone(newProfileMethod);
        updateStore.update();
    }

    clearRecipientBankFields = async () => {
        let _NewRecipient = clone(NewRecipient);

        if (!isSafe(()=> _NewRecipient)) return;

        let passRecipient = _NewRecipient;
        passRecipient["bankCompanyType"] = 0;
        passRecipient["bankAccountType"] = 0;
        passRecipient["bankCurrency"] = "USD";
        passRecipient["bankFirstName"] = "";
        passRecipient["bankLastName"] = "";
        passRecipient["bankAccountNum"] = "";
        passRecipient["bankRoutingNum"] = "";
        passRecipient["bankSwiftBic"] = "";
        passRecipient["bankCountry"] = "";

        updateStore.store = NewRecipient;
        updateStore.value = passRecipient;
        updateStore.update();

    }


}