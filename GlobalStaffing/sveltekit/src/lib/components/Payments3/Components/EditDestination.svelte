<script lang="ts">
	import type { Writable } from 'svelte/store';
	import { Ticket, SvgIcon } from '$lib/services/elements';
	import { permissions } from '$lib/services/utilities/permissions';
	import { eDestinationTypes } from '$lib/services/misc/types';
	import WalletConfig from '$lib/components/Payments2/Components/WalletConfig.svelte';

	import WireConfig from '$lib/components/Payments2/Components/WireConfig.svelte';
	import WithdrawConfig from '$lib/components/Payments2/Components/WithdrawConfig.svelte';
	import ExchangeConfig from '$lib/components/Payments2/Components/ExchangeConfig.svelte';
	import SpritzConfig from '$lib/components/Payments2/Components/SpritzConfig.svelte';
	import { onMount } from 'svelte';

	import { NewProfile, PaymentsInterface } from '../services';
	import { recipientGet } from '$lib/components/Invoices/services';
	import WalletLoader from '$lib/components/loaders/components/WalletLoader.svelte';
	import PaymentWizardLoader from '$lib/components/loaders/components/PaymentWizardLoader.svelte';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';

	export let profile: iProfileViewFull;
	export let NewRecipient: iAddress;
	export let reinitializePayments: boolean = false; // if true it will reinitialize the payments interface making sure store is populated
	export let reinitializePaymentsType: 'new' | 'edit' = 'new';

	let isMounted = false;
	onMount(async () => {
		if (reinitializePayments) {
			$NewProfile = { ...profile, _dynamicWallet: false };
			$PaymentsInterface.ui.newProfile = true;
			if (reinitializePaymentsType === 'edit') {
				$PaymentsInterface.ui.editProfile = true;
			}
			const recipient = await recipientGet(NewRecipient.id);
			$PaymentsInterface.recipient.data = recipient.fullRecipient;
		}

		isMounted = true;
	});

	$: profileData = profile as iProfileViewFull;
	$: recipientData = NewRecipient;

	//eDestinationTypes._SpritzUniversal
</script>

{#if isMounted}
	{#if $PaymentsInterface.ui.isSpritz || recipientData.tag === 'spritz' || profileData.type == eDestinationTypes._SpritzUniversal}
		<SpritzConfig bind:NewRecipient={recipientData} />
	{:else if profileData.type === eDestinationTypes.Wallet || profileData.type === eDestinationTypes.Withdraw}
		<!-- CRYPTO WALLET -->
		<WalletConfig />
	{:else if profileData.type == eDestinationTypes.Exchange}
		<!-- EXCHANGE APP -->
		<ExchangeConfig bind:NewRecipient={recipientData} />
		<!-- {:else if profileData.type == eDestinationTypes.Wire} -->
		<!-- WIRE TRANSFER -->
		<!-- <WireConfig bind:NewRecipient={recipientData} /> -->
		<!-- {:else if $NewProfile.type == eDestinationTypes.Withdraw} -->
		<!-- BANK WITHDRAWAL -->
		<!-- <WithdrawConfig /> -->
	{:else}
		<span class="text-center fs110 t-6 db mb-3">Unsupported destination type</span>
	{/if}
{:else}
	<PaymentWizardLoader />
	<ActivityLoader height="240" />
	<!-- <WalletLoader /> -->
{/if}
