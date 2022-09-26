<!-- routify:meta wide=false -->
<script>
	import { url, goto, activeRoute, params } from '@roxi/routify';
	import { accountInformation, menus } from '../services/utilities/stores';
	import { onMount } from 'svelte';

	let openWizard = true;
	let startingType = 1;
	let startingSourceID = null;
	let startingDestinationID = null;

	onMount(() => {
		if ($accountInformation?.loginStatus == 200) {
			startingSourceID = $params.s ? { s: $params.s } : null;
			startingDestinationID = $params.d ? { d: $params.d } : null;
			if (!$params.w || ($params.w == 'pay' && startingType != 1) || ($params.w == 'transfer' && startingType != 0)) {
				$goto('/', { w: startingType == 1 ? 'pay' : 'transfer', ...startingSourceID, ...startingDestinationID });
			}
		}
	});
</script>
