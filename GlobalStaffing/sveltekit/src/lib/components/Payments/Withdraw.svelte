<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { onMount, createEventDispatcher } from 'svelte';
	import { SvgIcon, ToggleButton, Input, Dropdown, SectionReveal, Label, Button, Ticket, TicketsGroup, RegexMatch, Tip, ToggleSwitch } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import AmountScreen from './AmountScreen.svelte';
	import Estimates from './Estimates.svelte';
	import { NewRecipient, NewProfile } from './services';
	import WalletConfig from '$lib/components/Payments/Components/WalletConfig.svelte';
	import WireConfig from '$lib/components/Payments/Components/WireConfig.svelte';
	import WithdrawConfig from '$lib/components/Payments/Components/WithdrawConfig.svelte';
	import ExchangeConfig from '$lib/components/Payments/Components/ExchangeConfig.svelte';
	import { permissions } from '$lib/services/utilities/permissions';
	import RecipientInformation from './RecipientInformation.svelte';
	import { runA11yKeyup } from '$lib/services/utilities/general';
	import { gotoAdvanced } from '$lib/services/utilities/urls';
	import { eDestinationTypes, eProfileSegments } from '$lib/services/misc/types';
	import { PaymentsInterface } from './services';
	import TransactionSuccessMessage from './Components/TransactionSuccessMessage.svelte';

	export let payments: any = [];
	export let startingSourceID: number = 0;

	const dispatch = createEventDispatcher();

	let isMounted = false;
	let acMobileModalOpen = false;

	$: sourceAccounts = $PaymentsInterface.objects.fromAccounts.filter((i: Partial<iAccountView3>) => i.type == 1 || i.type == 2);

	onMount(() => {
		if (startingSourceID) {
			$PaymentsInterface.transactionInput.fromAccountID = startingSourceID;
			startingSourceID = 0;
		}
		dispatch('load');
		isMounted = true;
	});

	const handleKeyUp = (e: any) => {
		runA11yKeyup(e, payments.paySomeoneNew);
	};

	const handleKeyUp2 = (arg1: any, arg2: any) => (e: any) => {
		runA11yKeyup(e, arg1, arg2);
	};
</script>

{#if isMounted}
	<div id="wiz_transfer" class="row g-4 g-md-3">
		{#if !$PaymentsInterface.ui.transactionSuccess}
			{#if $PaymentsInterface.ui.wizardStep == 1}
				<div class="col-12">
					<Dropdown
						size="xl"
						search
						required
						placeholder="Select Source"
						accounts={sourceAccounts}
						label="Source of withdrawal"
						bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID}
					/>
				</div>
			{:else if $PaymentsInterface.ui.wizardStep == 2}
				<WithdrawConfig />
			{:else if $PaymentsInterface.ui.wizardStep == 3}
				<AmountScreen {payments} />
			{:else if $PaymentsInterface.ui.wizardStep == 4}
				<Estimates {payments} />
			{/if}
		{:else}
			<TransactionSuccessMessage />
		{/if}
	</div>
{/if}

<style>
	.acc_i_c {
		background-color: #0d64d6;
	}

	:global(.wiz_am_sw) {
		position: absolute;
		top: calc(50% - 25px);
		right: 0;
	}

	:global(.wiz_cc_dd) {
		top: 0;
		right: 0;
	}
</style>
