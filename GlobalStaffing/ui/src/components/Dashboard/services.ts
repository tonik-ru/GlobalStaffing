import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { Regex } from '../../services/utilities/regex'

const AccountsMethods = {
    objects: {
        accounts: [],
        availableAccTypes: [],
        availableAssets: [],
        accountsTotal : 0
    }
}
export const AccountsInterface = writable(clone(AccountsMethods));
export const updateAccounts = {
    objects : (key : string, object) => {
        AccountsInterface.update(value => {
            value.objects[key] = object;
            console.log(value)
            return value;
        });
    }
}

export class Accounts {

    getAccounts = async () => {

		const request = await fetch.POSTJSONSILENT("getAccounts", {dashboard:true});
        if (request.ok) {
            const _AccountsInterface = get(AccountsInterface);

            _AccountsInterface.objects.accounts = await request.json();
            for (let a of _AccountsInterface.objects.accounts) {
                if (a.typeName) {
                    a["typeAccount"] = a.typeName.toLowerCase().replace(Regex.Space(),'').trim();
                    if (!_AccountsInterface.objects.availableAccTypes.includes(a["typeAccount"])) {
                        _AccountsInterface.objects.availableAccTypes.push(a["typeAccount"])
                    }
                    if (!_AccountsInterface.objects.availableAssets.includes(a["coinCode"])) {
                        _AccountsInterface.objects.availableAssets.push(a["coinCode"])
                    }
                }
                if (a.balanceFiat) {
                    _AccountsInterface.objects.accountsTotal += a.balanceFiat
                }
            }
            AccountsInterface.update(value => value = _AccountsInterface);
            //parsedData = true;
            console.log(_AccountsInterface.objects.accounts); 
        }
	}

    favoriteAccount = (account) => {
        let currentState = account.favorite;
        account.favorite = !currentState;
        console.log(account)
    }
}