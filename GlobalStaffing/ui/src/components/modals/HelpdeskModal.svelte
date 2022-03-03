<script lang="ts">
    import { onMount } from 'svelte';
	import {Modal} from '../../services/elements'
    import _ from '../../services/utilities/languages'
    import { createEventDispatcher } from 'svelte';
    import Helpdesk from '../Helpdesk/Helpdesk.svelte'
    import {Helpdesk as HD} from '../Helpdesk/services'
    import ActivityLoader from '../loaders/ActivityLoader.svelte'

    export let open         = false;
    export let taskID       = 0; // *see IDs binding below
    export let title        = "Create new Support Request";
    export let text         = ""
    export let addonData    = undefined

    const dispatch = createEventDispatcher();
    const core = new HD;
    let loaded = false;

    onMount(async ()=> {
        let data = await core.loadTickets();
        let tasks = data && data.boards[0] ? data.boards[0].tasks : [];

        for (let task of tasks) {
            let taskName = task.Value.toLowerCase().trim();
            if (
                (taskID == 1 && taskName == "account issue") ||
                (taskID == 2 && taskName == "transaction issue") ||
                (taskID == 3 && taskName == "general issue") ||
                (taskID == 0 && taskName == "non-assigned")
            ) {
                taskID = task.ID; break;
            }
        }
 
        loaded = true;
        console.log(data);
        
        // * handle TASK ID
        // 1 = Account Issue
        // 2 = Transaction Issue
        // 3 = General Issue
        // 0 = Non-Assigned

    });

    const handleClose = () => {
        core.exitTicket();
        open = false
    }

</script>

{#if open}
    <svelte:component
        bind:open={open}
        this={Modal}
        title={title}
        widget
        actionText="Submit a Ticket"
        validate="sup_ticket"
        text={text} {...$$restProps}
        on:submit={()=> {core.submitTicket(); dispatch("submit")}}
        on:close={handleClose}
        on:close={()=> {dispatch("close")}}
        on:clickclose={()=> dispatch("clickclose")}
    >
    {#if loaded}
        <Helpdesk taskID={taskID} isModal addonData={addonData} on:close={handleClose} />
    {:else}
        <ActivityLoader/>
    {/if}
    </svelte:component>
{/if}
