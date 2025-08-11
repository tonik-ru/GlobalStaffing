<script lang="ts">
	import { eActiveStatus } from '$lib/services/misc/types';
	import type { PageData } from './$types';
	import { onMount } from 'svelte';
	import { route, accountInformation } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import { gotoAdvanced, reservedURLParameters } from '$lib/services/utilities/urls';
	import { RecurringModals } from '$lib/components/modals/recurringModals';
	import { redirect } from '@sveltejs/kit';
	import { get } from 'svelte/store';
	import { goto } from '$app/navigation';

	export let data: PageData;
	const _accountInformation = get(accountInformation);
	let startingType: number = 1;
	let startingSourceID: null | Record<string, string | number> = null;
	let startingDestinationID: null | Record<string, string | number> = null;

	onMount(() => {
		if (_accountInformation.systemState !== eActiveStatus.Active) {
			const recurringModals = new RecurringModals();
			recurringModals.hellobar_error({ open: true, type: 'error', message: `Your account is not active. Please contact support.`, timeout: 2500 });
			return goto('/');
		}

		if ($permissions.isLoggedIn) {
			startingSourceID = $route.params ? { [reservedURLParameters.payment_wizard_source_key]: $route.params[reservedURLParameters.payment_wizard_source_key] } : null;
			startingDestinationID = $route.params[reservedURLParameters.payment_wizard_destination_key]
				? { [reservedURLParameters.payment_wizard_destination_key]: $route.params[reservedURLParameters.payment_wizard_destination_key] }
				: null;
			if (
				!$route.params[reservedURLParameters.payment_wizard_key] ||
				($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.pay && startingType != 1) ||
				($route.params[reservedURLParameters.payment_wizard_key] == reservedURLParameters.payment_wizard_value.transfer && startingType != 0)
			) {
				gotoAdvanced(
					'./',
					{
						[reservedURLParameters.payment_wizard_key]: startingType == 1 ? reservedURLParameters.payment_wizard_value.pay : reservedURLParameters.payment_wizard_value.transfer,
						...startingSourceID,
						...startingDestinationID
					},
					{ replaceState: true }
				);
			}
		}
	});
</script>
