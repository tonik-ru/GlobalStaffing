<script lang="ts">
	import type { Writable } from 'svelte/store';
	import { Ticket, SvgIcon } from '$lib/services/elements';
	import { permissions } from '$lib/services/utilities/permissions';
	import { eDestinationTypes } from '$lib/services/misc/types';
	import WalletConfig from '$lib/components/Payments/Components/WalletConfig.svelte';
	import WireConfig from '$lib/components/Payments/Components/WireConfig.svelte';
	import WithdrawConfig from '$lib/components/Payments/Components/WithdrawConfig.svelte';
	import ExchangeConfig from '$lib/components/Payments/Components/ExchangeConfig.svelte';

	export let profile: iProfileViewFull;
	export let NewRecipient: iAddress;

	$: profileData = profile;
	$: recipientData = NewRecipient;
</script>

{#if profileData.type === eDestinationTypes.Wallet}
	<!-- CRYPTO WALLET -->
	<WalletConfig />
{:else if profileData.type == eDestinationTypes.Exchange}
	<!-- EXCHANGE APP -->
	<ExchangeConfig bind:NewRecipient={recipientData} />
{:else if profileData.type == eDestinationTypes.Wire}
	<!-- WIRE TRANSFER -->
	<WireConfig bind:NewRecipient={recipientData} />
	<!-- {:else if $NewProfile.type == eDestinationTypes.Withdraw} -->
	<!-- BANK WITHDRAWAL -->
	<!-- <WithdrawConfig /> -->
{/if}
