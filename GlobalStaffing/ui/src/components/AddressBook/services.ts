import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore } from '../../services/utilities/stores'
import { Unformat, FormatString, number } from '../../services/utilities/format';
import { ModalCreate } from '../modals/modalHandler';


const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate();

const AddressBookMethods = {
    states: {
        editRecipeint: false,
        missingData: true,
        isLoad: false,
        modalOpen: false,
        isNew: false,
    },
    objects: {},
    modal: {
        type: undefined,
        title: 'Add Recipient',
        modalData: undefined,
    },
    data:undefined,
}

export const AddressBookInterface = writable(clone(AddressBookMethods));
export class Customers {
    loadCustomers = async() => {
        const response = await fetch.POSTJSON("getProfiles", {profileType: "Customer"});
        if (response.ok) {
            let customers = await response.json();

            if (customers != undefined && customers.length == 0) {
                updateStore.store = AddressBookInterface;
                updateStore.object = "states";
                updateStore.key = "missingData";
                updateStore.value = true;
                updateStore.update();                
			}

            for (let i = 0; i < customers.length ; i++){                
                customers[i].recipient = await this.loadNewRecipients(customers[i].addressID);
            }
            
            updateStore.store = AddressBookInterface;
            updateStore.object = "data";
            updateStore.value = customers;
            updateStore.update();

            updateStore.store = AddressBookInterface;
            updateStore.object = "states";
            updateStore.key = "isLoad";
            updateStore.value = true;
            updateStore.update();

            console.log(customers);
        }    
    }

    loadNewRecipients = async (id, isClone = false) => {
		const response = await fetch.POSTJSON("recipientsGet", {id:id, details:1, status:id == -1?0:1})
        if (response.ok) {
            let fullRecipient = await response.json();
            let recipient = fullRecipient.recipients ? fullRecipient.recipients[0] : undefined;
            if (recipient !== undefined){
                if (isClone){
                    recipient.id = -1;
                }
            }  
            return recipient;
        }
        return undefined;
	}


    loadRecipients = async (id, isClone = false) => {
		const response = await fetch.POSTJSON("recipientsGet", {id:0})
        if (response.ok) {
            let fullRecipient = await response.json();
            let recipient = fullRecipient.recipients ? fullRecipient.recipients : undefined;
            if (recipient !== undefined){
                if (isClone){
                    recipient.id = -1;
                }
            }  
            console.log(recipient);
            return [fullRecipient, recipient];
        }
        return undefined;
	}


    saveProfile = async(profile) => {
        // saveProfile
        console.log(profile);
        let res = await  fetch.POSTJSON("saveProfile?id=income-1", { data: profile});
			if (res.ok) {
				return true;
			} else {
				return false;
			}
		
       
    }

    availableNetwors = async() =>{
        const response = await fetch.POSTJSON("availableNetworks", {  });
        if (response.ok) {
            let res = await response.json();
            console.log(res);
        }
    }

}
export class AddressBook {
    loadRecipients = async () => {
        // const _AddressBookInterface = get(AddressBookInterface);
        const response = await fetch.POSTJSON("recipientsGet", {id:0});
        if (response.ok) {
            let recipients = await response.json();
            if (recipients.recipients != undefined && recipients.recipients.length == 0) {
                updateStore.store = AddressBookInterface;
                updateStore.object = "states";
                updateStore.key = "missingData";
                updateStore.value = true;
                updateStore.update();

                
			}
            
            updateStore.store = AddressBookInterface;
            updateStore.object = "data";
            updateStore.value = recipients.recipients;
            updateStore.update();

            updateStore.store = AddressBookInterface;
            updateStore.object = "states";
            updateStore.key = "isLoad";
            updateStore.value = true;
            updateStore.update();

            console.log(recipients);
            return recipients;
        }
    }
    removeRecipient = async(id) =>{
        const response = await fetch.POSTJSON("recipientsRemove?id="+id);
        if (response.ok) {
            this.loadRecipients();
        }        
    }


}