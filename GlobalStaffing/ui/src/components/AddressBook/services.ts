import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore, MultiUpdateStore } from '../../services/utilities/stores'
import { Unformat, FormatString, number } from '../../services/utilities/format';
import { ModalCreate } from '../modals/modalHandler';
import { AccountsInterface } from '../Dashboard/services';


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
    objects: {
        income: {
            addressID: 0,
            name: '',
            description: '',
            incomingWallet: '',
            type: 1,
            toCoinCode: '',
            anonymous: 0,
            status: 2,
            segment: 2,
            id: -1,
            isClone: false,
            active: true,            
        }
    },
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


    loadRecipients = async () => {
		const response = await fetch.POSTJSON("recipientsGet", {id:0})
        if (response.ok) {
            let fullRecipient = await response.json();
            let recipient = fullRecipient.recipients ? fullRecipient.recipients : undefined;
            return [fullRecipient, recipient];
        }
        return undefined;
	}


    saveProfile = async() => {
        const _AddressBookInterface = get(AddressBookInterface);
        let data = _AddressBookInterface.objects.income;
        let res = await  fetch.POSTJSON("saveProfile", { data });
        if (res.ok) {
            modal.modalType = 'success';
			modal.modalOpen = true;
			modal.modalTitle = `Customer ${_AddressBookInterface.objects.income.id > -1 ? 'Updated' : 'Created'} Successfully.`;
			modal.modalOnClose = async () => {
                await this.clearStore();
				await this.loadCustomers();				
			};
			modal.create();
        } else {
            return false;
        }
    }

    clearStore = async() => {
        const _AddressBookMethods = clone(AddressBookMethods);
        updateStore.store = AddressBookInterface;
        updateStore.object = "objects";
        updateStore.key = "income";
        updateStore.value = _AddressBookMethods.objects.income;
        updateStore.update();
    }

    editCustomer = async(profile) => {

        let data = {
            addressID: profile.addressID,
            name:  profile.name,
            description:  profile.description,
            incomingWallet:  profile.incomingWallet,
            type: profile.type,
            toCoinCode:  profile.toCoinCode,
            anonymous: profile.anonymous,
            status: profile.status == 1 ? 3 : 2,
            segment: profile.segment,
            id: profile.id, 
            isClone: profile.isClone !== undefined ? profile.isClone : false,
            active: profile.active
        };

        updateStore.store = AddressBookInterface;
        updateStore.object = "objects";
        updateStore.key = "income";
        updateStore.value = data;
        updateStore.update();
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

    removeCustomer = async(profile) => {
        let data = {
            addressID: profile.addressID,
            name:  profile.name,
            description:  profile.description,
            incomingWallet:  profile.incomingWallet,
            type: profile.type,
            toCoinCode:  profile.toCoinCode,
            anonymous: profile.anonymous,
            status: profile.status,
            segment: profile.segment,
            id: profile.id, 
            isClone: profile.isClone !== undefined ? profile.isClone : false,
            active: profile.active
        };
        let res = await  fetch.POSTJSON("saveProfile", { data });
        if (res.ok) {
            this.loadCustomers();
        }
    } 

      destroyCustomers = async() => {
        updateStore.store = AddressBookInterface;
        updateStore.object = "states";
        updateStore.key = "isLoad";
        updateStore.value = false;
        updateStore.update();    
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

            return recipients;
        }
    }
    removeRecipient = async(id) =>{
        const response = await fetch.POSTJSON("recipientsRemove?id="+id);
        if (response.ok) {
            this.loadRecipients();
        }        
    }

    destroyRecipients = async() => {
        updateStore.store = AddressBookInterface;
        updateStore.object = "states";
        updateStore.key = "isLoad";
        updateStore.value = false;
        updateStore.update();    
    }


}