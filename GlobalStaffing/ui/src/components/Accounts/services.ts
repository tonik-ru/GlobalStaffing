import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, accounts } from '../../services/utilities/stores';

const updateStore = new UpdateStore;

const AccountsMethods = {
    account: {
        createType: 1, // used on UI to determine what account type is being created
        type: 2,
        name: "test",
        asset: undefined,
        id: -1,
        status: 2,
        favorite: true,
        recreateInterval: -1,
        replenish: false,
        proxy: false,
        threatMonitor: false,
        forwardID:undefined
    },
    objects: {
        availableNetworks: undefined,
        existingWallets : []
    }
}
export const AccountsInterface = writable(clone(AccountsMethods));

export class Accounts {

    create = async () => {
        const _AccountsInterface = get(AccountsInterface);



        // const response = await fetch.POSTJSONSILENT("gettickets", {});
        // if (response.ok) {
            //     let tickets = await response.json();
            //     console.log(tickets);
            
            
            // }
            
    }
        
    availableNetwork = async (coinCode) => { 
        const _AccountsInterface = get(AccountsInterface);
        const response = await fetch.POSTJSON("availableNetworks", { coinCode: coinCode });
        if (response.ok) {
            const res = await response.json();
            let networks = [];
            for (let network of res) {
                networks.push({text:network.network,value:network.network,description:network.title, selected:network.isDefault ? true : false})
            }
            _AccountsInterface.objects.availableNetworks = networks;
            updateStore.store = AccountsInterface;
            updateStore.value = _AccountsInterface;
            updateStore.update();
            return networks;
        }
            
    }

    listWallets = () => {
        const _accounts = get(accounts);
        let wallets = [];
        for (let wallet of _accounts.accounts) {
            if (wallet.type == 2) wallets.push(wallet);
        }
        updateStore.store = AccountsInterface;
        updateStore.object = "objects";
        updateStore.key = "existingWallets";
        updateStore.value = wallets;
        updateStore.update();
        return wallets;
    }

    resetWizard = async () => {
        const _AccountsMethods = clone(AccountsMethods);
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
End Enum*/
