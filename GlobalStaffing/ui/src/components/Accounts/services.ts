import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, accounts, accountsIncludingSub, accountInformation } from '../../services/utilities/stores';
import { loadScript } from '../../services/utilities/general';
import { getAccounts } from '../Dashboard/services'
import {LOCATION_API} from '../../services/utilities/urls'

const updateStore = new UpdateStore();

const AccountsMethods = {
    ui: {
        createType: 1, // used on UI to determine what account type is being created
        wizardTitle: 'New Wallet',
        newMultiCoinWallet:false,
        apiConnectors: [
            { text: 'Binance', value: 1 },
            { text: 'Coinbase', value: 2 },
            { text: 'Wyre', value: 3 },
            { text: 'Bitpay Card', value: 99, disabled: true },
        ],
        //allowCreate : false
    },
    account: {
        type: 1,
        bankID: undefined, // wallet address or < NEW > if new wallet
        name: '', // app name
        // bankName: '', // coinCode
        coins: [],
        wyreUserID: undefined,
        exchangeID: undefined,
        id: -1,
        apiKey: '', //
        secretKey: '', //
        appID: '', //
        proxyID: 0, //
        proxy: '', //
        tag: '', //
        lockedType: 0, // coin exchange dropdown
        status: 2,
        favorite: true,
        recreateInterval: 0,
        autoReplenish: false,
        useIntermediate: false,
        threatMonitor: false,
        clearGas: 2, // 2 is NO
        forwardToGroupID: undefined,
        forceOriginalBlockchain: false
    },
    objects: {
        bankAccounts: [],
        coinExchanges: [
            { text: 'Not Used', value: 0 },
            { text: 'Coin Exchange', value: 1 },
            { text: 'Anonymous Exchange', value: 2 },
        ],
        monitorWallet: {
            coinCode: undefined,
            network: undefined,
            availableNetworks: [],
        },
        forwardToWallets: [],
        proxyList: [],
        plaid: {
            plaidMeta: undefined,
            plaidToken: undefined,
            plaidLoaded: false,
            plaidError: undefined,
        },
        modal: {
            open: false,
            title: '',
            text: '',
            type: 'success',
        },
    },
};
export const AccountsInterface = writable(clone(AccountsMethods));

let handleAPIInput_tmr;
export class Accounts {
    init = async () => {
        const _AccountsInterface = get(AccountsInterface);
        const _accounts = get(accountsIncludingSub);

        let wallets = [];
        for (let account of _accounts) {
            if (account.isDepositAllowed) wallets.push(account);
        }

        _AccountsInterface.objects.forwardToWallets = wallets;

        updateStore.store = AccountsInterface;
        updateStore.value = _AccountsInterface;
        updateStore.update();
    };

    create = async () => {
        const _AccountsInterface = get(AccountsInterface);
        let passObj = { ..._AccountsInterface.account };

        // WALLET
        if (passObj.type == 1) {
            if (_AccountsInterface.ui.createType == 1) {
                passObj.bankID = '< NEW >';
            } else if (_AccountsInterface.ui.createType == 2) {
                let getWallet = await fetch.POSTJSON('getWallet', { key: passObj.secretKey });
                if (getWallet.ok) {
                    let gwRes = await getWallet.json();
                    passObj.bankID = gwRes;
                } else {
                    return;
                }
            } else if (_AccountsInterface.ui.createType == 3) {
                _AccountsInterface.account.coins = [{coinCode: _AccountsInterface.objects.monitorWallet.coinCode, network: _AccountsInterface.objects.monitorWallet.network}]
            }
        }

        // BANK
        if (passObj.type == 4) {
            if (!_AccountsInterface.objects.plaid.plaidMeta) {
                _AccountsInterface.objects.plaid.plaidError =
                    'Plaid bank connection missing. Please connect your Plaid before saving a bank connector.';
                updateStore.store = AccountsInterface;
                updateStore.value = _AccountsInterface;
                updateStore.update();
                return false;
            }

            if (_AccountsInterface.account.type == 4 && _AccountsInterface.objects.plaid.plaidMeta) {
                let meta = _AccountsInterface.objects.plaid.plaidMeta;
                let _accountInformation = get(accountInformation);
                let passObj = {
                    public_token: _AccountsInterface.objects.plaid.plaidToken,
                    institution_id: meta['institution'].institution_id,
                    institution_name: meta['institution'].name,
                    accounts: meta['accounts'],
                    userID: _accountInformation.uid,
                    customerID: _accountInformation.cid,
                    replaceID: undefined,
                    name: _AccountsInterface.account.name,
                };
                const retrieveToken = await fetch.fetch(`${LOCATION_API}/api/PlaidToken/RetrieveToken`, {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                    },
                    body: JSON.stringify(passObj),
                });

                if (retrieveToken.ok) {
                    _AccountsInterface.objects.modal.type = 'success';
                    _AccountsInterface.objects.modal.title = `${_AccountsInterface.ui.wizardTitle} Created`;
                    _AccountsInterface.objects.modal.text = '';
                } else {
                    _AccountsInterface.objects.modal.type = 'error';
                    _AccountsInterface.objects.modal.title = `Plaid Error`;
                    _AccountsInterface.objects.modal.text = `A problem occured during retrieving a Plaid token. Please try again or contact our support team for assistance.`;
                }
                _AccountsInterface.objects.modal.open = true;

                updateStore.store = AccountsInterface;
                updateStore.value = _AccountsInterface;
                updateStore.update();

                return false; // STOPS THE CODE BECUASE WITH BANK SAVEAPP AND SAVEACCOUNT SHOULDN'T BE CREATED
            }
        }

        let createAccount = undefined
        if (passObj.type == 1 && _AccountsInterface.ui.createType == 1) {
            createAccount = {createAccount: 2} // storagewallet
        }

        const response = await fetch.POSTJSON('saveApp', { data: passObj, ...createAccount });
        if (response.ok) {
            // IF NOT WALLET ACCOUNT (WALLETS ACCOUNT DON'T NEED RUNNING saveAccount SEPARATLY, SERVER DOES IT AUTOMATICALLY BASED ON API FLAG )
            if (passObj.type != 1 || (passObj.type == 1 && _AccountsInterface.ui.createType != 1)) { // NOT NEW WALLET (ALL OTHERS AND IMPORT/MONITOR WALLET)
                let appResponse = await response.json();
    
                // CREATE ACCOUNT FOR JUST CREATED APP
                let accountObj: any = {};
                accountObj.id = -1;
                accountObj.type = _AccountsInterface.account.type == 1 ? 2 : _AccountsInterface.account.type;
                accountObj.appID = appResponse.app.id;
                accountObj.name = appResponse.app.name;
                accountObj.favorite = _AccountsInterface.account.favorite;
                if (appResponse.app.exchangeID) accountObj.exchangeID = appResponse.app.exchangeID;
                accountObj.status = 2;
    
                const accountRes = await fetch.POSTJSON('saveAccount', { data: accountObj });
    
                if (accountRes.ok && _AccountsInterface.objects.modal) {
                    _AccountsInterface.objects.modal.open = true;
                    _AccountsInterface.objects.modal.title = `${_AccountsInterface.ui.wizardTitle} Created`;
    
                    updateStore.store = AccountsInterface;
                    updateStore.value = _AccountsInterface;
                    updateStore.update();
                }
            } else {
                _AccountsInterface.objects.modal.open = true;
                _AccountsInterface.objects.modal.title = `${_AccountsInterface.ui.wizardTitle} Created`;

                updateStore.store = AccountsInterface;
                updateStore.value = _AccountsInterface;
                updateStore.update();
            }
        }
    };

    handleType = async (reset?) => {
        const _AccountsInterface = get(AccountsInterface);

        if (reset) {
            // reset selected coins
            _AccountsInterface.account.coins = [];
        }

        if (_AccountsInterface.account.type == 1) {
            // IF WALLET
            if (_AccountsInterface.ui.createType == 1) {
                _AccountsInterface.ui.wizardTitle = 'New Wallet';
                if (
                    _AccountsInterface.account.name == '' ||
                    (_AccountsInterface.account.name.startsWith('My') && _AccountsInterface.account.name.endsWith('Wallet'))
                ) {
                    // _AccountsInterface.account.name = `My ${_AccountsInterface.account.bankName} Wallet`;
                    if (_AccountsInterface.account.coins.length) {
                        if (_AccountsInterface.account.coins.length == 1) {
                            _AccountsInterface.account.name = `My ${_AccountsInterface.account.coins[0].coinCode} Wallet`;
                        } else if (_AccountsInterface.account.coins.length > 1) {
                            _AccountsInterface.account.name = `My Multicoin Wallet`;
                            _AccountsInterface.account.forceOriginalBlockchain = false;
                        }
                    }
                }
            } else if (_AccountsInterface.ui.createType == 2) {
                _AccountsInterface.account.name = '';
                _AccountsInterface.ui.wizardTitle = 'Import Wallet';
            } else {
                _AccountsInterface.account.name = '';
                _AccountsInterface.ui.wizardTitle = 'Monitor Wallet';
            }
        } else if (_AccountsInterface.account.type == 5) {
            // IF API CONNECTOR
            _AccountsInterface.ui.wizardTitle = 'New API Connector';
            const selectedAPI: any = _AccountsInterface.ui.apiConnectors.filter((type) => type.value == _AccountsInterface.account.exchangeID);
            _AccountsInterface.account.apiKey = '';
            _AccountsInterface.account.secretKey = '';
            _AccountsInterface.account.proxyID = 0;
            _AccountsInterface.account.lockedType = 0; // coin exchanges
            _AccountsInterface.account.tag = '';
            if (
                (selectedAPI && selectedAPI.length > 0 && _AccountsInterface.account.name == '') ||
                (_AccountsInterface.account.name.startsWith('My') && _AccountsInterface.account.name.endsWith('Connector'))
            ) {
                _AccountsInterface.account.name = `My ${selectedAPI[0].text} Connector`;
            }

            if (_AccountsInterface.objects.proxyList.length == 0) {
                const response = await fetch.POSTJSONSILENT('getProxies', {});
                if (response.ok) {
                    _AccountsInterface.objects.proxyList = await response.json();
                }
            }
        } else if (_AccountsInterface.account.type == 4) {
            // BANK
            this.loadPlaid();
            _AccountsInterface.ui.wizardTitle = 'New Bank Connector';
        }

        updateStore.store = AccountsInterface;
        updateStore.value = _AccountsInterface;
        updateStore.update();
    };

    // availableNetwork = async () => {
    //     const _AccountsInterface = get(AccountsInterface);
    //     const response = await fetch.POSTJSON('availableNetworks', { coinCode: _AccountsInterface.objects.monitorWallet.coinCode });
    //     if (response.ok) {
    //         const res = await response.json();
    //         res.sort((a, b) => b.isDefault - a.isDefault);
    //         let defaultNetwork = undefined;
    //         for (let network of res) {
    //             if (network.isDefault) {
    //                 defaultNetwork = network.network;
    //                 break;
    //             }
    //         }
    //         _AccountsInterface.objects.monitorWallet.availableNetworks = res;
    //         _AccountsInterface.objects.monitorWallet.network = defaultNetwork;
    //         updateStore.store = AccountsInterface;
    //         updateStore.value = _AccountsInterface;
    //         updateStore.update();
    //         return defaultNetwork;
    //     }
    // };

    getWallet = async (key?) => {
        let passObj = {};
        if (key) passObj = { key: key };
        const response = await fetch.POSTJSON('getWallet', passObj);
    };

    resetWizard = async (type?) => {
        const _AccountsInterface = get(AccountsInterface);
        let _AccountsMethods = clone(AccountsMethods);
        let currentType = _AccountsInterface.account.type;

        if (type && type > 0) {
            // tab switch only
            _AccountsMethods.account.type = currentType;
        }

        if (window['linkHandler']) {
            window['linkHandler'].destory();
            delete window['linkHandler'];
        }

        // if (_AccountsMethods.account.type == 1) { // IF WALLET
        //     _AccountsMethods.ui.createType = 1
        // } else if (_AccountsMethods.account.type == 5) { // API CONNECTOR
        //     _AccountsMethods.account.exchangeID = undefined
        // }

        //_AccountsMethods.objects.modal.open = false;
        updateStore.store = AccountsInterface;
        updateStore.value = _AccountsMethods;
        updateStore.update();

        if (type && type > 0) {
            // tab switch only
            this.init();
        }
    };

    handleAPIInput = async () => {
        if (handleAPIInput_tmr) clearTimeout(handleAPIInput_tmr);
        handleAPIInput_tmr = setTimeout(async () => {
            const _AccountsInterface = get(AccountsInterface);

            if (_AccountsInterface.account.apiKey == '' || _AccountsInterface.account.secretKey == '') return false;

            let passObj = {};
            passObj['exchangeID'] = _AccountsInterface.account.exchangeID;
            passObj['apiK'] = _AccountsInterface.account.apiKey;
            passObj['secretK'] = _AccountsInterface.account.secretKey;
            passObj['appID'] = _AccountsInterface.account.appID;
            passObj['proxy'] = _AccountsInterface.account.proxy;

            const response = await fetch.POSTJSON('getBankAccount', passObj);
            if (response.ok) {
                let bankResponse = await response.json();
                _AccountsInterface.objects.bankAccounts = bankResponse;
                updateStore.store = AccountsInterface;
                updateStore.value = _AccountsInterface;
                updateStore.update();
            }
        }, 1000);
    };

    extractProxyName = (selectedID, list) => {
        const _AccountsInterface = get(AccountsInterface);
        let proxyString = '';
        if (list.length > 0 && selectedID > 0) {
            let ps = list.filter((proxy) => proxy.id == selectedID);
            proxyString = ps[0].proxy;
        }
        _AccountsInterface.account.proxy = proxyString;
        updateStore.store = AccountsInterface;
        updateStore.value = _AccountsInterface;
        updateStore.update();
    };

    loadPlaid = async () => {
        const _AccountsInterface = get(AccountsInterface);

        if (!window['Plaid']) {
            loadScript('https://cdn.plaid.com/link/v2/stable/link-initialize.js')
                .then((data) => {
                    this.initPlaid();
                })
                .catch((err) => {
                    _AccountsInterface.objects.plaid.plaidLoaded = true;
                    _AccountsInterface.objects.plaid.plaidError = err;
                    updateStore.store = AccountsInterface;
                    updateStore.value = _AccountsInterface;
                    updateStore.update();
                });
        } else {
            this.initPlaid();
        }
    };

    initPlaid = async () => {
        const _AccountsInterface = get(AccountsInterface);

        const fetchLinkToken = async () => {
            const response = await fetch.fetch(`${LOCATION_API}/api/PlaidToken/CreateLinkToken`, { method: 'POST' });
            const responseJSON = await response.json();
            return responseJSON.link_token;
        };

        const configs = {
            // 1. Pass a new link_token to Link.
            token: await fetchLinkToken(),
            onLoad: () => {
                _AccountsInterface.objects.plaid.plaidLoaded = true;
                _AccountsInterface.objects.plaid.plaidError = undefined;
                updateStore.store = AccountsInterface;
                updateStore.value = _AccountsInterface;
                updateStore.update();
            },
            onSuccess: async function (public_token, metadata) {
                const _AccountsInterface = get(AccountsInterface);
                _AccountsInterface.objects.plaid.plaidToken = public_token;
                _AccountsInterface.objects.plaid.plaidMeta = metadata;
                _AccountsInterface.account.name = metadata['institution'].name;
                updateStore.store = AccountsInterface;
                updateStore.value = _AccountsInterface;
                updateStore.update();
            },
            onExit: async function (err, metadata) {
                if (!window['linkHandler']) return;
                window['linkHandler'].destroy();
                delete window['linkHandler'];
            },
        };

        window['linkHandler'] = window['Plaid'].create(configs);
        window['linkHandler'].open();
    };

    getApps = async () => {
        let response = await fetch.POSTJSON('getApps', {});
        let res;
        if (response.ok) {
            res = await response.json();
        }
        return res;
    }
}

/* Public Enum eAccountType
    None = 0
    IncomeWallet = 1
    StorageWallet = 2
    InterestWalet = 3
    Bank = 4
    Exchange = 5
    DebitCard = 6
    InternalUse = 7
End Enum

Public Enum eAppType
    None = 0
    Wallet = 1
    Bank = 4
    Exchange = 5
    DebitCard = 6
End Enum
*/
