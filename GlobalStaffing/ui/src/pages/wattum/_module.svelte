
<script lang="ts">
    import {Tabs} from '../../services/elements'
    import { url,goto } from '@roxi/routify';
    import { onMount } from 'svelte';
    import PageTitle from '../../components/PageTitle.svelte'
    import ActivityLoader from '../../components/loaders/ActivityLoader.svelte';
    import {menus, accountInformation} from '../../services/utilities/stores'
    import {permissions} from '../../services/utilities/permissions';
    import { RecurringModals } from '../../components/modals/recurringModals';

    export let context
    const {node} = context

    let activePath
    let title = "Wattum Dashboard"
    let _RecurringModals = new RecurringModals;
    let isMounted = false;

    onMount(async()=> {
        if (!$permissions.NFTView && !$permissions.NFTEdit) {
            isMounted = false;
            _RecurringModals.noPermissions("Wattum");
            $goto("../");
            return;
        }
        isMounted = true;
    })
    const handleTabNav = () => {
        if (Array.isArray(activePath)) {
            $goto(activePath[0],activePath[1])
        } else {
            $goto(activePath)
        }
    }
</script>

{#if isMounted}
    <PageTitle {title}>
        <svelte:fragment slot="button" />
        <svelte:fragment slot="tabs">
            <Tabs
                full={false}
                preselect
                bind:activePath={activePath}
                bind:title={title}
                on:select={handleTabNav}
                tabs={[
                    { title: 'Dashboard', pageTitle:"Wattum Dashboard", path:"./" },
                    { title: 'Workers', path:"./workers" },
                    { title: 'Credits', path:"./credits" },
                ]}
                />
        </svelte:fragment>
    </PageTitle>

    <slot options={{noScroll: true}} />
{/if}
