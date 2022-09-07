
<script lang="ts">
    import {Tabs} from '../../services/elements'
    import { url,goto } from '@roxi/routify';
    import { onMount } from 'svelte';
    import PageTitle from '../../components/PageTitle.svelte'
    import ActivityLoader from '../../components/loaders/ActivityLoader.svelte';

    export let context
    const {node} = context

    let activePath
    let title = "Wattum Dashboard"

    onMount(async()=> {
        
    })
    const handleTabNav = () => {
        if (Array.isArray(activePath)) {
            $goto(activePath[0],activePath[1])
        } else {
            $goto(activePath)
        }
    }
</script>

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

<slot/>
