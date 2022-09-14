<script lang="ts">
	import { onMount } from 'svelte';
	import { LOCATION_API } from '../../services/utilities/urls';
	import { headerH } from './_module.svelte';
	import { params } from '@roxi/routify';
	let isMounted = false;
	onMount(() => {
		isMounted = true;
	});
	$: console.log($params);
	$: hh = $headerH;
	$: url = $params.any ? $params.any.replace('v0', '') + ($params.date ? '?date=' + $params.date : '') : '';
	// path needs to be set to /v0/ and NOT /v1/ because v1 will be rewritten by ASP.NET for its purposes. To stay in svelte it has to be v0
</script>

{#if isMounted}
	<embed type="text/html" src="{LOCATION_API}/{url}" width="1000" height="1000" style="width:100vw !important; height:calc(100vh - {hh}px) !important; position:fixed; top:{hh}px; left:0;" />
{/if}
