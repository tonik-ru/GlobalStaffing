<script lang="ts">
    import { Button, Tabs } from '../../services/elements';
    import Access from './Security/Access.svelte';
    import Activity from './Security/Activity.svelte';
    import Devices from './Security/Devices.svelte';
    import Verification from './Security/Verification.svelte';
    import History from './Security/History.svelte';
    import Approval from './Approvals.svelte';
    import { accountInformation } from '../../services/utilities/stores';

    let activeComponent = 'Access';
</script>

<div class="bg-white shadow-ticket">
    <h4 class="p30">Security</h4>

    <Tabs
        sub
        tabs={[
            { name: 'Access', title: 'Access', icon: 'shield' },
            { name: 'Verification', title: 'Verification', icon: 'payees' },
            { name: 'History', title: 'History', icon: 'commenting-o' },
            { name: 'Devices', title: 'Devices', icon: 'invest' },
            { name: 'Activity', title: 'Activity', icon: 'table' },
            {
                name: 'Approval',
                title: 'Approval',
                icon: 'table',
                visibility: $accountInformation.isMasterUser,
            },
        ]}
        bind:activeComponent
    />

    <div class="px-4 pb-4">
        {#if activeComponent == 'Access'}
            <Access />
        {/if}

        {#if activeComponent == 'Verification'}
            <Verification />
        {/if}

        {#if activeComponent == 'History'}
            <History />
        {/if}

        {#if activeComponent == 'Devices'}
            <Devices />
        {/if}

        {#if activeComponent == 'Activity'}
            <Activity />
        {/if}

        {#if activeComponent == 'Approval'}
            <Approval />
        {/if}
    </div>
</div>
