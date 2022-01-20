import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import clone from 'just-clone';
import { UpdateStore } from '../../services/utilities/stores'

const updateStore = new UpdateStore;

const HelpdeskMethods = {
    states: {
        loadingTickets: false
    },
    objects: {
        tickets : [],
        modal : undefined
    }
}
export const HelpdeskInterface = writable(clone(HelpdeskMethods));

export class Helpdesk {

    loadTickets = async () => {
        const _HelpdeskInterface = get(HelpdeskInterface);
        const response = await fetch.POSTJSONSILENT("gettickets", {});
        const boards = await fetch.POSTJSONSILENT("GetTicketBoards", {});
        if (response.ok) {
            let tickets = await response.json();
            console.log(tickets);
                
            updateStore.store = HelpdeskInterface;
            updateStore.object = "objects";
            updateStore.key = "tickets";
            updateStore.value = tickets;
            updateStore.update();
        }
        if (boards.ok) {
            console.log(boards)
        }
    }

    submitTicket = async (id?) => {
        const ticketID = id ? id : -1;
        const response = await fetch.POSTJSON("addTicket", {id:ticketID});
    }

}
