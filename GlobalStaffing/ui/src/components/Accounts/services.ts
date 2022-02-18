import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, accounts } from '../../services/utilities/stores';

const updateStore = new UpdateStore;

const AccountsMethods = {
    ui: {
        createType: 1, // used on UI to determine what account type is being created
        wizardTitle: "New Wallet"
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
        secretKey : "", //
        status: 2,
        favorite: true,
        recreateInterval: 0,
        autoReplenish: false,
        useIntermediate: false,
        threatMonitor: false,
        forwardToGroupID: undefined
    },
    objects: {
        availableNetworks: undefined,
        forwardToWallets: [],
        modal: {
            open: false,
            title: "",
            text: ""
        }
    }
}
export const AccountsInterface = writable(clone(AccountsMethods));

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
        
    handleType = () => {
        const _AccountsInterface = get(AccountsInterface);
        
        // IF WALLET
        if (_AccountsInterface.account.appType == 1) {
            if (_AccountsInterface.ui.createType == 1) {
                _AccountsInterface.ui.wizardTitle = "New Wallet";
                if (_AccountsInterface.account.name == "" || (_AccountsInterface.account.name.startsWith("My") && _AccountsInterface.account.name.endsWith("Wallet"))) {
                    _AccountsInterface.account.name = `My ${_AccountsInterface.account.bankName} Wallet`;
                }
            } else {
                _AccountsInterface.account.name = "";
                _AccountsInterface.ui.wizardTitle = "Import Wallet";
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
    
    // listWallets = () => {
    //     const _accounts = get(accounts);
    //     let wallets = [];
    //     for (let wallet of _accounts.accounts) {
    //         if (wallet.type == 2) wallets.push(wallet);
    //     }
    //     updateStore.store = AccountsInterface;
    //     updateStore.object = "objects";
    //     updateStore.key = "existingWallets";
    //     updateStore.value = wallets;
    //     updateStore.update();
    //     return wallets;
    // }
    
    getWallet = async (key?) => {
        let passObj = {};
        if (key) passObj = {key: key}
        const response = await fetch.POSTJSON("getWallet", passObj);

    }

    resetWizard = async () => {

        const _AccountsMethods = clone(AccountsMethods);
        //_AccountsMethods.objects.modal.open = false;
        updateStore.store = AccountsInterface;
        updateStore.value = _AccountsMethods;
        updateStore.update();
        
        let test = get(AccountsInterface)
        console.log(test)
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
