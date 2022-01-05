import { writable } from "svelte/store";
import fetch from '../../services/utilities/fetch';
import { UpdateStore } from '../../services/utilities/stores'

const updateStore = new UpdateStore;

export const rulesData = writable(null);

export class Approvals {

  getRulesData = async () => {
    const response = await fetch.POST("usersTransactionApprovalRules", {})
    // const response = await fetch.POST("getApprovalRules", {})
    if(response.ok) {
      // rulesData = await response.json();

      updateStore.store = rulesData;
      updateStore.value = await response.json();
      updateStore.update();
    }
    return undefined;

	}


}