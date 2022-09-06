<script lang="ts">
    //   import Settings from "../../../components/Settings/Settings.svelte";
    import {Tabs} from '../../../services/elements'
    import {onMount} from 'svelte'
    import {menus, accountInformation} from '../../../services/utilities/stores';
    import { url,goto, isActive, meta, activeRoute  } from '@roxi/routify';

    import Access from '../../../components/Settings/Security/Access.svelte';

    export let context
    const {node} = context

    let activeComponent = $activeRoute.fragments.pop().node.name
    let activePath;

    console.log($activeRoute)
    onMount(async ()=> {
    });

    const handleTabNav = () => {
        $goto(activePath)
    }

</script>

<div class="bg-white shadow-ticket msn">
	<h4 class="p-4">Security</h4>

    <Tabs
		sub
		tabs={[
			{ name: 'Access', path:"./access", title: 'Access', icon: 'shield' },
			{ name: 'Verification', path:"./verification", title: 'Verification', icon: 'payees' },
			// { name: 'History', title: 'History', icon: 'commenting-o' },
			{ name: 'Devices', path:"./devices", title: 'Devices', icon: 'invest' },
			{ name: 'Activity', path:"./activity", title: 'Activity', icon: 'table' },
			{
				name: 'Approval',
                path:"./approval",
				title: 'Approval',
				icon: 'table',
				visibility: $accountInformation.isMasterUser,
			},
		]}
		on:select
		bind:activeComponent
		bind:activePath
        on:select={handleTabNav}
        />

    <div class="px-4 pb-4">
        <slot/>
    </div>
</div>