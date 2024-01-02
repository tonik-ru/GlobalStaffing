<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Modal, Link } from '$lib/services/elements';
	import QrCode from 'svelte-qrcode';
	import { cryptoAddressValidator } from '$lib/services/utilities/format';
	import { createEventDispatcher, onMount } from 'svelte';

	export let address: string;
	export let coinCode: string;
	export let network: string;
	export let size = '60';
	export let title = '';
	export let text = '';
	export let html = '';

	let open = false;
	const dispatch = createEventDispatcher();

	onMount(async () => {
		address = cryptoAddressValidator(address, coinCode, network);
	});
</script>

<Link onClick={() => (open = true)}>
	<QrCode {address} {size} padding="0" />
</Link>

{#if open}
	<svelte:component this={Modal} bind:open {title} {text} {html} width={500} widget kind="noaction" on:close={() => dispatch('close')}>
		<span class="AlignCenter">
			<QrCode {address} size="300" padding="0" />
		</span>
	</svelte:component>
{/if}
