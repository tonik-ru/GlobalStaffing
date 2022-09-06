
<script lang="ts">
    import {Tabs} from '../../services/elements'
    import {menus, accountInformation} from '../../services/utilities/stores'
    import { Settings } from '../../components/Settings/services';
    import { url,goto } from '@roxi/routify';
    import ActivityLoader from '../../components/loaders/ActivityLoader.svelte';
    import { onMount } from 'svelte';

    export let context
    const {node} = context

    let activeComponent
    let activePath
    const coreSettings = new Settings();
    
    onMount(async()=> {
        await coreSettings.getSettingsData();
    })
    const handleTabNav = () => {
        if (Array.isArray(activePath)) {
            $goto(activePath[0],activePath[1])
        } else {
            $goto(activePath)
        }
    }
</script>
<div class="row g-1">
    <div class="col-3">
        <Tabs
            side
            mobileTabStyle="accordion"
            tabs={[
                { group: 'Account Settings' },
                { title: 'Security', name: 'Security', path:"./security/access", icon: 'shield' },
                { title: 'Users', name: 'Users', path:"./users", icon: 'payees', visibility: Boolean($menus['Users']) },
                { title: 'Notifications', path: './notifications', icon: 'commenting-o' },
                // {name: 'Gas Account', icon: 'invest', url: '/Billing'},
                { title: 'Gas Account', name: 'Gas', path: './gas', icon: 'gas' },
                { group: 'Address Book' },
                { name: "Recipients", title: 'Recipients', path: './recipients', visibility: Boolean($menus['Recipients']), icon: 'payees' },
                { name: "Destinations", title: 'Destinations', path: ['/v0/[any]', {any: "Profile/Vendor"}], visibility: Boolean($menus['Pay Bills']), icon: 'arrow-point-right' },
                // { title: 'Address Book', name: 'AddressBook', icon: 'shield' },
                { group: 'Accounting' },
                { name:"Reports", title: 'Reports', path:"../reports", icon: 'invest', visibility: Boolean($menus['Reports']) },
                { title: 'QuickBooks', name: 'Quickbooks', path: "./quickbooks", icon: 'table' },
                { group: 'Advanced' },
                { name:"Wallets", title: 'Manage Wallets/Connectors', path: ['/v0/[any]', {any: "accounts"}], icon: 'checking', visibility: Boolean($menus['Accounts']) },
                {
                    title: 'Processing Gateway',
                    name: 'Gateway',
                    path: "./gateway",
                    icon: 'cart',
                    visibility: Boolean($accountInformation.isSuperUser),
                },
            ]}
            bind:activeComponent
            bind:activePath
            on:select={handleTabNav}
            >
        </Tabs>
    </div>
    <div class="col-9">
        <slot/>
    </div>
</div>