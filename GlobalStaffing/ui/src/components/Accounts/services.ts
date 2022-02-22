import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, accounts } from '../../services/utilities/stores';
import { debounce } from '../../services/utilities/general'

const updateStore = new UpdateStore;

const AccountsMethods = {
    ui: {
        createType: 1, // used on UI to determine what account type is being created
        wizardTitle: "New Wallet",
        apiConnectors: [
            {text: "Binance", value: 1},
            {text: "Coinbase", value: 2},
            {text: "SendWyre", value: 3},
            {text: "Bitpay Card", value: 99}
        ]
        //allowCreate : false
    },
    account: {
        appType: 1, // app type
        type: 2, // account type
        bankID: undefined, // wallet address or < NEW > if new wallet
        name: "", // app name
        bankName: undefined, // coinCode
        network: undefined,
        id: -1,
        exchangeID : undefined,
        apiKey : "", //
        secretKey : "", //
        appID : "", //
        proxyID : 0, //
        proxy : "", //
        tag : "", //
        lockedType : 0, // coin exchange dropdown
        status: 2,
        favorite: true,
        recreateInterval: 0,
        autoReplenish: false,
        useIntermediate: false,
        threatMonitor: false,
        forwardToGroupID: undefined
    },
    objects: {
        bankAccounts: [],
        coinExchanges: [{ text: "Not Used", value: 0 }, {text:"Coin Exchange", value:1}, {text:"Anonymous Exchange", value:2}],
        availableNetworks: undefined,
        forwardToWallets: [],
        proxyList: [],
        modal: {
            open: false,
            title: "",
            text: ""
        }
    }
}
export const AccountsInterface = writable(clone(AccountsMethods));

let handleAPIInput_tmr;
export class Accounts {

    init = async () => {
        const _AccountsInterface = get(AccountsInterface);
        const _accounts = get(accounts);

        let wallets = [];
        for (let account of _accounts.accounts) {
            if (account.type == 2) wallets.push(account);
        }
        
        _AccountsInterface.objects.forwardToWallets = wallets;

        updateStore.store = AccountsInterface;
        updateStore.value = _AccountsInterface;
        updateStore.update();
    }

    create = async () => {
        const _AccountsInterface = get(AccountsInterface);
        
        let passObj = _AccountsInterface.account;
        if (passObj.appType == 1 && _AccountsInterface.ui.createType == 1) {
            passObj.type = 1;
            passObj.bankID = "< NEW >";
        }

        const response = await fetch.POSTJSON("saveApp",{data: passObj});
        
        if (response.ok) {
            let appResponse = await response.json();
            console.log(appResponse);

            // CREATE ACCOUNT FOR JUST CREATED APP
            let accountObj:any = {};
            if (appResponse.app.type == 1) { // WALLET
                accountObj.id = -1;
                accountObj.type = 2; // storage wallet type
                accountObj.appID = appResponse.app.id;
                accountObj.name = appResponse.app.name;
                accountObj.status = 2;
            }

            const accountRes = await fetch.POSTJSON("saveAccount", { data: accountObj });
            
            if (accountRes.ok && _AccountsInterface.objects.modal) {
                _AccountsInterface.objects.modal.open = true;
                _AccountsInterface.objects.modal.title = "Wallet Created Successfully";

                updateStore.store = AccountsInterface;
                updateStore.value = _AccountsInterface;
                updateStore.update();
            }
        }
    }
        
    handleType = async () => {
        const _AccountsInterface = get(AccountsInterface);
        
        if (_AccountsInterface.account.appType == 1) { // IF WALLET
            if (_AccountsInterface.ui.createType == 1) {
                _AccountsInterface.ui.wizardTitle = "New Wallet";
                if (_AccountsInterface.account.name == "" || (_AccountsInterface.account.name.startsWith("My") && _AccountsInterface.account.name.endsWith("Wallet"))) {
                    _AccountsInterface.account.name = `My ${_AccountsInterface.account.bankName} Wallet`;
                }
            } else {
                _AccountsInterface.account.name = "";
                _AccountsInterface.ui.wizardTitle = "Import Wallet";
            }
        } else if (_AccountsInterface.account.appType == 5) { // IF API CONNECTOR
            _AccountsInterface.ui.wizardTitle = "New API Connector";
            const selectedAPI: any = _AccountsInterface.ui.apiConnectors.filter(type => type.value == _AccountsInterface.ui.createType);
            _AccountsInterface.account.apiKey = "";
            _AccountsInterface.account.secretKey = "";
            _AccountsInterface.account.proxyID = 0;
            _AccountsInterface.account.lockedType = 0; // coin exchanges
            _AccountsInterface.account.tag = "";
            if (selectedAPI && selectedAPI.length > 0 && _AccountsInterface.account.name == "" || (_AccountsInterface.account.name.startsWith("My") && _AccountsInterface.account.name.endsWith("Connector"))) {
                _AccountsInterface.account.name = `My ${selectedAPI[0].text} Connector`;
            }

            if (_AccountsInterface.objects.proxyList.length == 0) {
                const response = await fetch.POSTJSONSILENT("getProxies", {});
                if (response.ok) {
                    _AccountsInterface.objects.proxyList = await response.json();
                    updateStore.store = AccountsInterface;
                    updateStore.value = _AccountsInterface;
                    updateStore.update();
                }
            }
        }


        updateStore.store = AccountsInterface;
        updateStore.value = _AccountsInterface;
        updateStore.update();
    }
        
    availableNetwork = async (coinCode) => { 
        const _AccountsInterface = get(AccountsInterface);
        const response = await fetch.POSTJSON("availableNetworks", { coinCode: coinCode });
        if (response.ok) {
            const res = await response.json();
            let defaultNetwork = undefined;
            for (let network of res) {
                if (network.isDefault) {
                    defaultNetwork = network.network;
                    break;
                }
            }
            _AccountsInterface.account.network = defaultNetwork;
            // let networks = [];
            // for (let network of res) {
            //     // add logic to put isDefault on first position
            //     networks.push({text:network.network,value:network.network,description:network.title, selected:network.isDefault ? true : false})
            // }
            // _AccountsInterface.objects.availableNetworks = networks;
            updateStore.store = AccountsInterface;
            updateStore.value = _AccountsInterface;
            updateStore.update();
            return defaultNetwork;
        }
        
    }
    
    getWallet = async (key?) => {
        let passObj = {};
        if (key) passObj = {key: key}
        const response = await fetch.POSTJSON("getWallet", passObj);

    }

    resetWizard = async () => {
        const _AccountsInterface = get(AccountsInterface);
        let appType = _AccountsInterface.account.appType;
        const _AccountsMethods = clone(AccountsMethods);
        
        _AccountsMethods.account.appType = appType;
        if (appType == 1) { // IF WALLET
            _AccountsMethods.ui.createType = 1
        } else if (appType == 5) {
            _AccountsMethods.ui.createType = 1
        }

        //_AccountsMethods.objects.modal.open = false;
        updateStore.store = AccountsInterface;
        updateStore.value = _AccountsMethods;
        updateStore.update();
        
        let test = get(AccountsInterface)
        console.log(test)
    }

    
    handleAPIInput = async () => {
        if(handleAPIInput_tmr) clearTimeout(handleAPIInput_tmr);
        handleAPIInput_tmr = setTimeout(async () => {
            const _AccountsInterface = get(AccountsInterface);

            if (_AccountsInterface.account.apiKey == "" || _AccountsInterface.account.secretKey == "") return false;

            let passObj = {};
            passObj["exchangeID"] = _AccountsInterface.ui.createType;
            passObj["apiK"] = _AccountsInterface.account.apiKey;
            passObj["secretK"] = _AccountsInterface.account.secretKey;
            passObj["appID"] = _AccountsInterface.account.appID;
            passObj["proxy"] = _AccountsInterface.account.proxy;

            const response = await fetch.POSTJSON("getBankAccount", passObj);
            if (response.ok) {
                let bankResponse = await response.json();
                _AccountsInterface.objects.bankAccounts = bankResponse;
                updateStore.store = AccountsInterface;
                updateStore.value = _AccountsInterface;
                updateStore.update();
            }
            
        }, 1000);
    }

    extractProxyName = (selectedID, list) => {
        const _AccountsInterface = get(AccountsInterface);
        let proxyString = ""
        if (list.length > 0 && selectedID > 0) {
            let ps = list.filter(proxy => proxy.id == selectedID);
            proxyString = ps[0].proxy;
        }
        _AccountsInterface.account.proxy = proxyString;
        updateStore.store = AccountsInterface;
        updateStore.value = _AccountsInterface;
        updateStore.update();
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
