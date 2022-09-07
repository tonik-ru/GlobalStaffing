import { writable, get,  } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore, accounts, accountsIncludingSub, accountInformation } from '../../services/utilities/stores';
import { loadScript } from '../../services/utilities/general';
import { getAccounts } from '../Dashboard/services'
import {LOCATION_API} from '../../services/utilities/urls'

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore;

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
        accounts: [],
        wallets: [],
        apps: [],
        cards: [],
        banks: [],
        authentication_atempt: 0,
        authentication  : {},
        wallet_id: 0,
    },
    states:{
        isLoad: false,
        isLoadApps: false,
        isLoadWallets: false,
        isLoadCards: false,
        isLoadBanks: false,
        authOpen: false,
        appAdd: false,
        cardAdd: false,
        proxyState: 'default',
        appState: 'default',
    }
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

        console.log(wallets);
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
        let res = undefined;
        if (response.ok) {
            res = await response.json();
        }
        console.log(res);
        return res;
    };
    getAccounts = async () => {
        
        const response = await fetch.POSTJSON('getAccounts', {all: true});
        let res = undefined;
        if (response.ok) {
            res = await response.json();
            updateStore.store = AccountsInterface;
            updateStore.object = "objects";
            updateStore.key = "accounts";
            updateStore.value = res;
            updateStore.update();

            updateStore.store = AccountsInterface;
            updateStore.object = "states";
            updateStore.key = "isLoad";
            updateStore.value = true;
            updateStore.update();

            

        }
        console.log(res);
        return res;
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

            let accs =  await this.getAccounts();

            for (let i = 0; i < res.length; i++){
                res[i].usage = accs.filter((e) => { return e.appID == res[i].id});
            }

            updateStore.store = AccountsInterface;
            updateStore.object = "objects";
            updateStore.key = "apps";
            updateStore.value = res;
            updateStore.update();

            console.log(res);

            updateStore.store = AccountsInterface;
            updateStore.object = "states";
            updateStore.key = "isLoadApps";
            updateStore.value = true;
            updateStore.update();
        }
        return res;
    }

    getWallets = async () => {
        await this.getApps();
        let _AccountsInterface = get(AccountsInterface);
        if (_AccountsInterface.objects.apps.length > 0){
            let wallets = _AccountsInterface.objects.apps.filter(e => { return e.exchangeID == 0 && e.plaidID == 0 && e.cardExternalID == '' && e.archiveDate == "0001-01-01T00:00:00"})
            console.log(wallets);
            updateStore.store = AccountsInterface;
            updateStore.object = "objects";
            updateStore.key = "wallets";
            updateStore.value = wallets;
            updateStore.update();

            updateStore.store = AccountsInterface;
            updateStore.object = "objects";
            updateStore.key = "apps";
            updateStore.value = [];
            await updateStore.update();

            updateStore.store = AccountsInterface;
            updateStore.object = "states";
            updateStore.key = "isLoadWallets";
            updateStore.value = true;
            updateStore.update();
        }

       
    }
    getCards = async () => {
        await this.getApps();
        let _AccountsInterface = get(AccountsInterface);
        if (_AccountsInterface.objects.apps.length > 0){
            let cards = _AccountsInterface.objects.apps.filter(e => { return e.cardExternalID !== ''})
            updateStore.store = AccountsInterface;
            updateStore.object = "objects";
            updateStore.key = "cards";
            updateStore.value = cards;
            updateStore.update();

            updateStore.store = AccountsInterface;
            updateStore.object = "objects";
            updateStore.key = "apps";
            updateStore.value = [];
            await updateStore.update();

            updateStore.store = AccountsInterface;
            updateStore.object = "states";
            updateStore.key = "isLoadCards";
            updateStore.value = true;
            updateStore.update();
        }

        console.log(_AccountsInterface.objects);
    }
    getBanks = async () => {
        let response = await fetch.POSTJSON('getPlaids', {id: 0});
        let res;
        if (response.ok) {
            res = await response.json();
            updateStore.store = AccountsInterface;
            updateStore.object = "objects";
            updateStore.key = "banks";
            updateStore.value = res;
            updateStore.update();

            updateStore.store = AccountsInterface;
            updateStore.object = "states";
            updateStore.key = "isLoadBanks";
            updateStore.value = true;
            updateStore.update();
        }
    }

    close = async() =>{
        const _AccountsMethods = clone(AccountsMethods);
        updateStore.store = AccountsInterface;
        updateStore.object = "objects";
        updateStore.value = _AccountsMethods.objects;
        updateStore.update();

        updateStore.store = AccountsInterface;
        updateStore.object = "states";
        updateStore.value = _AccountsMethods.states;
        updateStore.update();

        updateStore.store = AccountsInterface;
        updateStore.object = "account";
        updateStore.value = _AccountsMethods.account;
        updateStore.update();

        updateStore.store = AccountsInterface;
        updateStore.object = "objects";
        updateStore.key = "proxyList";
        updateStore.value = _AccountsMethods.objects.proxyList;
        updateStore.update();
    }

    saveAccount = async(e) => {
        let response = await fetch.POSTJSON('SaveAccount', {data: e});
        let res;
        if (response.ok) {
            res = await response.json();
            return true;
        }
        return false;
    }

    availableNetwors = async(coinCode) =>{
        if (!coinCode) return;
        const response = await fetch.POSTJSON("availableNetworks", { coinCode });
        if (response.ok) {
            let res = await response.json();
            let defaultNet = res.filter(i => i.isDefault);
            return defaultNet;
        }
        return []; 
    }
    getProxies = async() =>{
      
        const response = await fetch.POSTJSON("getProxies", {});
        if (response.ok) {
            let res = await response.json();

            updateStore.store = AccountsInterface;
            updateStore.object = "objects";
            updateStore.key = "proxyList";
            updateStore.value = res;
            updateStore.update();

            console.log(res);
            return res;
        }
        return []; 
    }

    checkProxy = async(e) =>{
        
        updateStore.store = AccountsInterface;
        updateStore.object = "states";
        updateStore.key = "proxyState";
        updateStore.value = 'load';
        updateStore.update();

        const response = await fetch.POSTJSONSILENT("checkProxy?value="+e, {});
        if (response.ok) {
            let res = await response.text();
            if (res == "False"){
                updateStore.store = AccountsInterface;
                updateStore.object = "states";
                updateStore.key = "proxyState";
                updateStore.value = 'failed';
                updateStore.update();
            }else{
                updateStore.store = AccountsInterface;
                updateStore.object = "states";
                updateStore.key = "proxyState";
                updateStore.value = 'success';
                updateStore.update();
            }
        }else{
            console.log('failed');
            setTimeout(() => {
                updateStore.store = AccountsInterface;
                updateStore.object = "states";
                updateStore.key = "proxyState";
                updateStore.value = 'failed';
                updateStore.update();
            }, 2500)
        }

        setTimeout(() => {
            updateStore.store = AccountsInterface;
                updateStore.object = "states";
                updateStore.key = "proxyState";
                updateStore.value = 'default';
                updateStore.update();
        }, 5500)
    }

    checkApp = async(e) => {
        updateStore.store = AccountsInterface;
        updateStore.object = "states";
        updateStore.key = "appState";
        updateStore.value = 'load';
        updateStore.update();

        let postData = {            
            cboProxy: e.proxyID,
            txtAPIkey: e.apiKey,
            cboExchange: e.exchangeID,
        }
         
        const response = await fetch.POSTJSONSILENT("checkAppAPI?id=app"+e.id, postData);
        if (response.ok) {
            let res = await response.text();
            if (res == "False"){
                updateStore.store = AccountsInterface;
                updateStore.object = "states";
                updateStore.key = "appState";
                updateStore.value = 'failed';
                updateStore.update();
            }else{
                updateStore.store = AccountsInterface;
                updateStore.object = "states";
                updateStore.key = "appState";
                updateStore.value = 'success';
                updateStore.update();
            }
        }else{
            console.log('failed');
            setTimeout(() => {
                updateStore.store = AccountsInterface;
                updateStore.object = "states";
                updateStore.key = "appState";
                updateStore.value = 'failed';
                updateStore.update();
            }, 2500)
        }

        setTimeout(() => {
            updateStore.store = AccountsInterface;
                updateStore.object = "states";
                updateStore.key = "appState";
                updateStore.value = 'default';
                updateStore.update();
        }, 5500)
    }

    saveApp = async(e) => {
        let response = await fetch.POSTJSON('SaveApp', {data: e});
        let res;
        if (response.ok) {
            res = await response.json();
            if (res.errors.length == 0 ){
                console.log('ok ->');
                return true;
            }
        }
        return false;
    }

    exportW = async(id) => {
        updateStore.store = AccountsInterface;
        updateStore.object = "objects";
        updateStore.key = "wallet_id";
        updateStore.value = id;
        updateStore.update();


        const _AccountsInterface = get(AccountsInterface);
        let passData = {
            id: id,
            authentication: _AccountsInterface.objects.authentication
        } 

        console.log(passData);
        let response = await fetch.POSTJSON('WalletExport', passData);
        let res;
        let success = false;
        if (response.ok) {
            res = await response.json();
            if (res && res.authentication && res.authentication.success) {
                success = true;
                return true;
            }else{
                success = false;

                multiUpdateStore.store = AccountsInterface;
                multiUpdateStore.set = [
                    {object: "states", key: "authOpen", value: true},
                    {object: "objects",  key: "authentication", value: res.authentication },
                    {object: "objects",  key: "authentication_atempt", value: 0 }
                ];
                multiUpdateStore.update();

            }
        }
        return false;
        // https://www.globaltest.com/api/Site/accountsExport
    }

    // appsAddPopup = async() => {
    //     await this.getProxies();
    //     updateStore.store = AccountsInterface;
    //     updateStore.object = "states";
    //     updateStore.key = "appAdd";
    //     updateStore.value = true;
    //     updateStore.update();
       
    // }

    // https://www.globaltest.com/api/Site/saveApp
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
