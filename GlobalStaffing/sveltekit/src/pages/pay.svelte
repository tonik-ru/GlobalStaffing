<script>
	import { accountInformation } from '../services/utilities/stores';
	import { onMount } from 'svelte';
	import { page } from '$app/stores';
	import { gotoAdvanced, getAllParams } from '../services/utilities/urls';

	let openWizard = true;
	let startingType = 1;
	let startingSourceID = null;
	let startingDestinationID = null;

	onMount(() => {
		if ($accountInformation?.loginStatus == 200) {
			startingSourceID = getAllParams().s ? { s: getAllParams().s } : null;
			startingDestinationID = getAllParams().d ? { d: getAllParams().d } : null;
			if (!getAllParams().w || (getAllParams().w == 'pay' && startingType != 1) || (getAllParams().w == 'transfer' && startingType != 0)) {
				gotoAdvanced('/', { w: startingType == 1 ? 'pay' : 'transfer', ...startingSourceID, ...startingDestinationID });
			}
		}
	});
</script>
