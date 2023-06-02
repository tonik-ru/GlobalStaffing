<script lang="ts">
	import type { PageData } from './$types';
	import { onMount } from 'svelte';
	import { route } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import { gotoAdvanced, reservedURLParameters } from '$lib/services/utilities/urls';

	let startingType: number = 1;
	let startingSourceID: null | Record<string, string | number> = null;

	onMount(() => {
		if ($permissions.isLoggedIn) {
			startingSourceID = $route.params ? { [reservedURLParameters.payment_wizard_source_key]: $route.params[reservedURLParameters.payment_wizard_source_key] } : null;

			if (
				!$route.params[reservedURLParameters.payment_wizard_key] ||
				($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay && startingType != 1) ||
				($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.transfer && startingType != 0) ||
				($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.transfer && startingType != 2)
			) {
				let typePass = 0;
				if ($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay) {
					typePass = 1;
				} else if ($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.transfer) {
					typePass = 2;
				}
				gotoAdvanced(
					'./',
					{
						[reservedURLParameters.payment_wizard_key]: typePass,
						...startingSourceID
					},
					{ replaceState: true }
				);
			}
		}
	});

	export let data: PageData;
</script>
