<script lang="ts">
	import type { PageData } from './$types';
	import { onMount } from 'svelte';
	import { route } from '../../../services/utilities/stores';
	import { permissions } from './../../../services/utilities/permissions';
	import { gotoAdvanced } from './../../../services/utilities/urls';

	let startingType: number = 0;
	let startingSourceID: null | Record<string, string | number> = null;
	let startingDestinationID: null | Record<string, string | number> = null;

	onMount(() => {
		if ($permissions.isLoggedIn) {
			startingSourceID = $route.params ? { s: $route.params.s } : null;
			startingDestinationID = $route.params.d ? { d: $route.params.d } : null;
			console.log('startingDestinationID', startingDestinationID);
			if (!$route.params.w || ($route.params.w == 'pay' && startingType != 1) || ($route.params.w == 'transfer' && startingType != 0)) {
				gotoAdvanced('./', { w: startingType == 1 ? 'pay' : 'transfer', ...startingSourceID, ...startingDestinationID }, { replaceState: true });
			}
		}
	});

	export let data: PageData;
</script>
