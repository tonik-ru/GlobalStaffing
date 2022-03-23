import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import Data from '../../services/utilities/data';
import clone from 'just-clone';
import { Regex } from '../../services/utilities/regex'
import Storage from '../../services/utilities/storage';
import { accountInformation, accounts, UpdateStore, MultiUpdateStore, availableAssets } from '../../services/utilities/stores';

let data = new Data;
const storage = new Storage();
const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const accInfo = get(accountInformation);
const filterKey = (accInfo && accInfo['firstName'] ? accInfo['firstName'] : '') + (accInfo && accInfo['customerName'] ? accInfo['customerName'] : '');

const AccountsMethods = {
    objects: {
        accounts: [],
        accountsVersion: 0,
        largeList: false,
        availableAccTypes: [],
        availableAssets: [],
        accountsTotal: 0,
        details: false,
        detailsData: undefined,
        transactions: {
            processed : false,
            recent: [],
            pending: [],
            transactionsExist: false
        },
        detailsTransactions: undefined
    }
}
export const AccountsInterface = writable(clone(AccountsMethods));

export const MachinesData = writable([]);

export const updateAccounts = {
    objects: (key: string = "", object) => {
        AccountsInterface.update(value => {
            if (key) {
                value.objects[key] = object;
            } else {
                value.objects = object;
            }
            // console.log(value)
            return value;
        });
    }
}

export const getAccounts = async (forceFetch?) => {
    const _AccountsInterface = get(AccountsInterface);
    if (forceFetch) data.remove("getAccounts")
    let oldData = data.get("getAccounts");
    if (oldData && !forceFetch) {
        let d = await processAccounts(oldData);
        updateAccounts.objects("accounts", d.accounts);
        return;
    }
    // updateAccounts.objects("accounts", undefined);
    
    // const request = await fetch.POSTJSONSILENT("getAccounts", {dashboard:true});
    const request = await data.download("getAccounts", { dashboard: true });
    let d = await processAccounts(request);

    _AccountsInterface.objects.accountsVersion += 1;

    multiUpdateStore.store = AccountsInterface;
    multiUpdateStore.set = [
        {object: "objects", key:"accounts", value:d.accounts},
        {object: "objects", key:"accountsVersion", value:_AccountsInterface.objects.accountsVersion}
    ]
    multiUpdateStore.update();

    // updateAccounts.objects("", d);
    // updateStore.store = accounts;
    // updateStore.value = d;
    // updateStore.update();
    console.log(d.accounts); 
    return d;
}
    
export const processAccounts = async (accounts) => {
    const _AccountsInterface = get(AccountsInterface);
    _AccountsInterface.objects.accounts = accounts;
    _AccountsInterface.objects.accountsTotal = 0;

    let countDashboardList = 0;
    for (let a of _AccountsInterface.objects.accounts) {
        a.showSubAccounts = true; // currently showing subs, add logic to hide >3 later... add to accounts object to be used to toggle sub accounts on multi wallet accounts

        if (a.favorite) countDashboardList += 1;

        if (a.typeName) {
            a["typeAccount"] = a.typeName.toLowerCase().replace(Regex.Space(),'').trim();
            if (!_AccountsInterface.objects.availableAccTypes.includes(a["typeAccount"])) {
                _AccountsInterface.objects.availableAccTypes.push(a["typeAccount"])
            }
            if (a.nftStore) {
                a.typeName = "Mining Machines";
            }
            if (a["typeAccount"] != "apiconnector"  && a.coins && a.coins.length > 0) {
                for (let c of a.coins) {
                    if (!_AccountsInterface.objects.availableAssets.includes(c["coinCode"])) {
                        _AccountsInterface.objects.availableAssets.push(c["coinCode"])
                    }
                }

                // update global availableassets store
                updateStore.store = availableAssets;
                updateStore.value = _AccountsInterface.objects.availableAssets;
                updateStore.update();
            }
            // if (a["typeAccount"] != "apiconnector" && !_AccountsInterface.objects.availableAssets.includes(a["coinCode"])) {
            //     _AccountsInterface.objects.availableAssets.push(a["coinCode"])
            // }
        }
        if (a.balanceFiat) {
            _AccountsInterface.objects.accountsTotal += a.balanceFiat
        }

        if (countDashboardList > 10) {
            _AccountsInterface.objects.largeList = true;
        } else {
            _AccountsInterface.objects.largeList = false;
        }
    }
    return _AccountsInterface.objects;
}

export class Accounts {

    

    

    favoriteAccount = async (account) => {
        const _AccountsInterface = get(AccountsInterface);
        let currentObject = _AccountsInterface.objects.accounts;
        let currentState = account.favorite;
        let accound_id = account.id;
        account.favorite = !currentState;
        account.status = 3 // update date Enum eStatus;
        let findIndex = currentObject.findIndex(a => a.id == accound_id);
        currentObject[findIndex] = { ...account };
        await fetch.POSTJSONSILENT("saveAccount", { data: account });
        updateAccounts.objects("accounts", currentObject);
        data.remove("getAccounts");
    }

    sortAccounts = async (accounts) => {
        const _AccountsInterface = get(AccountsInterface);
        let _accounts:any = _AccountsInterface.objects.accounts
        let ids = accounts.length ? accounts : [];
        await fetch.POSTJSONSILENT("saveAccountSortOrder", { IDs: ids });
        data.remove("getAccounts");

        // let result = _accounts.map(function (item) {
        //     var n = ids.indexOf(String(item.id));
        //     ids[n] = '';
        //     return [n, item]
        // }).sort().map(function (j) { return j[1] });

        // _AccountsInterface.objects.accounts = result;
        // console.log(result);
        // updateStore.store = AccountsInterface;
        // updateStore.object = "objects";
        // updateStore.key = "accounts"
        // updateStore.value = _AccountsInterface.objects.accounts;
        // updateStore.update();
    }

    details = object => {
         const _AccountsInterface = get(AccountsInterface);
         _AccountsInterface.objects.detailsData = object;
         _AccountsInterface.objects.details = true;
         updateAccounts.objects("", _AccountsInterface.objects);
    }

    detailsClose = () => {
        const _AccountsInterface = get(AccountsInterface);
         _AccountsInterface.objects.detailsData = undefined;
         _AccountsInterface.objects.details = false;
         updateAccounts.objects("", _AccountsInterface.objects);
    }

    getFilters = () => {
        let hasFilter = storage.get(filterKey);
        if(hasFilter){
            return JSON.parse(hasFilter);        
        }
        return false;
    }

    saveFilters = (filters) => {
        storage.set(filterKey, JSON.stringify(filters) );
    }

    removeFilter = () => {
        storage.remove(filterKey);
    }
}

export class Transactions {

    getTransactions = async (walletAddress?, days = 30) => {
        let toDate, fromDate;
        let tObject = {recent: [], pending: [], transactionsExist: false, processed: false};
        if (walletAddress) {
            toDate = new Date();
            fromDate = new Date();
            fromDate = new Date(fromDate.setDate( toDate.getDate() - days ));
        }
        let sendObj: object = walletAddress ? { walletAddress: walletAddress, fromDate: fromDate, toDate: toDate } : { recentOnly: true };
        const request = await fetch.POSTJSONSILENT("GetTransactions", sendObj);
        let transactions = []
        if (request.ok) {
            transactions = await request.json();
            tObject.recent = [];
            tObject.pending = [];
            tObject.transactionsExist = false;
            // parsedData = false;
            for (let transaction of transactions) {
                if (transaction.confirmStatus === 2 || transaction.confirmStatus === 3) {
                    tObject.recent.push(transaction);
                } else {
                    tObject.pending.push(transaction);
                }
            }
            tObject.transactionsExist = transactions.length > 0 ? true : false;
            tObject.processed = true;
            return tObject;
            // parsedData = true;
        } else {
            return undefined;
        }
    }

    dashboardRecentTransactions = async () => {
        let transactions = await this.getTransactions();
        updateAccounts.objects("transactions", transactions);
	}
    cancelTransaction = async (id) => {
        const request = await fetch.POSTJSONSILENT("SaveTransaction", {ID: id, Cancel:true});
        if (request.ok) {
            this.dashboardRecentTransactions()
        }
    }

    expediteTransaction = async (id) => {
        const request = await fetch.POSTJSONSILENT("SaveTransaction", {ID: id, Speed:10});
        if (request.ok) {
            this.dashboardRecentTransactions()
        }
    }

    accountDetailsGetTransactions = async (wallet, days) => {
        let transactions = await this.getTransactions(wallet, days);
        updateAccounts.objects("detailsTransactions", {...transactions});
        return transactions;
    }
    
    loadMachineStats = async (data, type = 2) => {
        let _MachinesData = get(MachinesData);

        let nfts = data["nfts"];
        if (nfts.length > 0) {
            _MachinesData = [];
            for (let nft of nfts) {
                let minerData = await this.machineStats(nft.id, type);
                if (minerData) {
                    minerData["type"] = type
                    _MachinesData.push(minerData)
                }
            }
            console.log(_MachinesData);
            updateStore.store = MachinesData;
            updateStore.value = _MachinesData;
            updateStore.update();
        }
    }

    machineResolution = async (nftID, type, index) => {
        let _MachinesData = get(MachinesData);
        let minerData = await this.machineStats(nftID, type);
        minerData["type"] = type
        _MachinesData[index] = minerData;

        updateStore.store = MachinesData;
        updateStore.value = _MachinesData;
        updateStore.update();
    }

    machineStats = async (nftID: number, type: number = 2) => {
        //type  None = 0 Hourly = 1 Daily = 2
        const request = await fetch.POSTJSONSILENT("getNFTStats", {nftID:nftID, type:type });
        if (request.ok) {
            let machineStats = await request.json();
            return machineStats
        } else {
            return undefined;
        }
    }

    getReceipt = async (id) => {
        const request = await fetch.POSTJSON("GetReciept", {invoiceID:id, renderHTML: false });
        if (request.ok) {
            let invoice = await request.text();
            var byteCharacters = atob(invoice);
            var byteNumbers = new Array(byteCharacters.length);
            for (var i = 0; i < byteCharacters.length; i++) {
            byteNumbers[i] = byteCharacters.charCodeAt(i);
            }
            var byteArray = new Uint8Array(byteNumbers);
            var file = new Blob([byteArray], { type: 'application/pdf;base64' });
            var fileURL = URL.createObjectURL(file);
            window.open(fileURL);
            
        }
    }
}

let gasObject = {
    gasPrices: {},
    activeModal: false,
}

export class Gas {
    
    getGas = async (coinCode) => {
        // gasHeatmap endpoint required to pass coinCode as Request Parameter,
        // that's why needed to call with POST method.
        const request = await fetch.POST("gasHeatmap", { coinCode: coinCode });
        if (request.ok) {
            let gas = await request.json();
            gasObject.gasPrices = gas;
            gasObject.activeModal = true;
            return gasObject;

        }else {
            return undefined;
        }
    }
}


export const accountActivity = (object) => {
        // exchange no activtiy
        // banks and cards = aid
        // wallets = w
        // connector/exchange activity not allowed
        let t = "w";
        let id = "";
        if (object.typeAccount == "debitcard" || object.typeAccount == "bankconnector") {
            t = "aid";
            id = object.id;
        } else {
            id = object.address;
        }
        if (id) {
            location.replace(`Transactions?${t}=${id}`);
        } else {
            location.replace(`/Transactions`);
        }
    }
