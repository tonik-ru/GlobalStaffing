<script>
    import { Tabs, ModalHandler } from '../../services/elements';
    import { onMount } from 'svelte';
    import CustomerSettings from './CustomerInfo/CustomerSettings.svelte';
    import FeeSettings from './CustomerInfo/FeeSettings.svelte';
    import { accountInformation } from '../../services/utilities/stores';
    import { Settings, SettingsInterface } from './services';

    const coreSettings = new Settings();
    let activeComponent = 'CustomerSettings';

    let customer = null;

    onMount(() => {
        customer = $SettingsInterface.data.customer;
    });
</script>

<div class="bg-white shadow-ticket">
    <h4 class="p30">Customer Information</h4>

    {#if $accountInformation.isSuperUser}
        <Tabs
            sub
            tabs={[
                { name: 'CustomerSettings', title: 'Customer Settings', icon: 'shield' },
                { name: 'FeeSettings', title: 'Fee Settings', icon: 'payees' },
            ]}
            bind:activeComponent
        />

        <div class="pb-4">
            {#if activeComponent == 'CustomerSettings'}
                <CustomerSettings
                    bind:customer
                    on:submit={() => coreSettings.saveCustomer(false, customer)}
                />
            {/if}

            {#if activeComponent == 'FeeSettings'}
                <FeeSettings
                    bind:customer
                    on:submit={() => coreSettings.saveCustomer(false, customer)}
                />
            {/if}
        </div>

        {#if $SettingsInterface.states.saveSuccess}
            <ModalHandler
                title="Save Successful"
                type="Modal"
                kind="success"
                bind:open={$SettingsInterface.states.saveSuccess}
            />
        {/if}
    {/if}
</div>
