<script lang="ts">
	import type { PageData } from './$types';
	import { onMount } from 'svelte';
	import { route } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import { gotoAdvanced, reservedURLParameters } from '$lib/services/utilities/urls';

	let startingType: number = 0;
	let startingSourceID: null | Record<string, string | number> = null;
	let startingDestinationID: null | Record<string, string | number> = null;

	onMount(() => {
		if ($permissions.isLoggedIn) {
			startingSourceID = $route.params ? { [reservedURLParameters.payment_wizard_source_key]: $route.params[reservedURLParameters.payment_wizard_source_key] } : null;
			startingDestinationID = $route.params[reservedURLParameters.payment_wizard_destination_key]
				? { [reservedURLParameters.payment_wizard_destination_key]: $route.params[reservedURLParameters.payment_wizard_destination_key] }
				: null;
			if (
				!$route.params[reservedURLParameters.accounts_wizard_key] ||
				($route.params[reservedURLParameters.accounts_wizard_key] == reservedURLParameters.payment_wizard_value.pay && startingType != 1) ||
				($route.params[reservedURLParameters.accounts_wizard_key] == reservedURLParameters.payment_wizard_value.transfer && startingType != 0)
			) {
				gotoAdvanced(
					'./',
					{
						[reservedURLParameters.accounts_wizard_key]: startingType == 1 ? reservedURLParameters.payment_wizard_value.pay : reservedURLParameters.payment_wizard_value.transfer,
						...startingSourceID,
						...startingDestinationID
					},
					{ replaceState: true }
				);
			}
		}
	});

	export let data: PageData;
</script>
