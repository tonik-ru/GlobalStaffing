<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Modal, Link } from '$lib/services/elements';
	import { cryptoAddressValidator } from '$lib/services/utilities/format';
	import { createEventDispatcher, onMount } from 'svelte';

	export let address: string;
	export let coinCode: string;
	export let network: string;
	export let size = '60';
	export let title = '';
	export let text = '';
	export let html = '';

	let QrCode;
	let open = false;
	const dispatch = createEventDispatcher();

	async function loadQrCode() {
		const module = await import('svelte-qrcode');
		QrCode = module.default;
	}

	onMount(async () => {
		await loadQrCode();
		address = cryptoAddressValidator(address, coinCode, network);
	});
</script>

{#if QrCode}
	<Link onClick={() => (open = true)}>
		<svelte:component this={QrCode} {address} {size} padding="0" />
	</Link>

	{#if open}
		<svelte:component this={Modal} bind:open {title} {text} {html} width={500} widget kind="noaction" on:close={() => dispatch('close')}>
			<span class="AlignCenter">
				<svelte:component this={QrCode} {address} size="300" padding="0" />
			</span>
		</svelte:component>
	{/if}
{/if}
