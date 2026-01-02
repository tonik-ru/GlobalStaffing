<script lang="ts">
	import { walletDetailsListStore, walletDetailsListOpen, NewProfile } from '../services';
	import { device } from '$services/utilities/general';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import { onMount, onDestroy } from 'svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';

	export let minimal = false;
	export let className: string = '';
	export let address: string = '';

	let container: HTMLSpanElement | undefined = undefined;
	const alignToInput = () => {
		setTimeout(() => {
			if (container) {
				const input = container?.parentElement?.querySelector('input.form-control') as HTMLInputElement;
				console.log(input);
				if (input) {
					container.style.left = input.offsetWidth - container.offsetWidth + 'px';
					container.style.right = 'auto';
					input.style.paddingRight = container.clientWidth + 5 + 'px';
				}
			}
		}, 0);
	};

	onMount(() => {
		alignToInput();
	});

	onDestroy(() => {
		const input = container?.parentElement?.querySelector('input.form-control') as HTMLInputElement;
		if (input) {
			input.style.paddingRight = '';
		}
	});
</script>

{#if $walletDetailsListStore?.list?.[address || $NewProfile.toAddress] || $walletDetailsListStore.loading}
	<span
		bind:this={container}
		class="fs90 t-4 flex flex-row {minimal ? 'flex-row-reverse items-center justify-start gap-0' : 'c-p walletShield b-r absolute right-0 h-full items-center justify-center gap-1'} {className}"
		data-tippy="See Wallet Address Details"
		class:walletShieldSafe={$walletDetailsListStore?.shieldSafe}
		on:click={() => !$walletDetailsListStore?.loading && walletDetailsListOpen(address || $NewProfile.toAddress)}
		on:keydown={(e) => {
			if (e.key === 'Enter') {
				!$walletDetailsListStore?.loading && walletDetailsListOpen(address || $NewProfile.toAddress);
			}
		}}
		role="button"
		tabindex="0"
	>
		{#if !$walletDetailsListStore?.loading}
			{#if $device.desktop}
				<div class="btn {$walletDetailsListStore?.shieldSafe ? 'btn-success' : 'btn-warning'} btn-xxxs {minimal ? 'lh-md ha fs75 px-1 py-1' : 'fs85 p-1'}  lh-1">
					{#if $walletDetailsListStore?.shieldSafe}
						Safe
					{:else if $walletDetailsListStore?.list?.[address || $NewProfile.toAddress]?.isContract}
						Contract
					{:else}
						Unknown
					{/if}
				</div>
			{/if}
			<SvgIcon
				icon={$walletDetailsListStore?.shieldSafe ? 'outline/shield-checkered' : 'warning-black'}
				size={minimal ? 14 : 16}
				className="{$walletDetailsListStore?.shieldSafe ? 'text-success' : 'text-warning'} me-1"
			/>
		{:else}
			<ContentLoader width="30" height="14" />
		{/if}
	</span>
{/if}

<style>
	.walletShield {
		cursor: pointer;
		background: linear-gradient(-90deg, rgba(224, 185, 8, 0.178) 0%, rgba(255, 255, 255, 0) 100%) 100%;
	}
	.walletShield.walletShieldSafe {
		background: linear-gradient(-90deg, rgba(11, 179, 5, 0.178) 0%, rgba(255, 255, 255, 0) 100%) 100%;
	}
</style>
