<script>
	import { accountInformation } from '../services/utilities/stores';
	import { onMount } from 'svelte';
	import { page } from '$app/stores';
	import { gotoAdvanced } from '../services/utilities/urls';

	let openWizard = true;
	let startingType = 1;
	let startingSourceID = null;
	let startingDestinationID = null;

	onMount(() => {
		if ($accountInformation?.loginStatus == 200) {
			startingSourceID = $page.params.s ? { s: $page.params.s } : null;
			startingDestinationID = $page.params.d ? { d: $page.params.d } : null;
			if (!$page.params.w || ($page.params.w == 'pay' && startingType != 1) || ($page.params.w == 'transfer' && startingType != 0)) {
				gotoAdvanced('/', { w: startingType == 1 ? 'pay' : 'transfer', ...startingSourceID, ...startingDestinationID });
			}
		}
	});
</script>
