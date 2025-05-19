<script lang="ts">
	import { walletDetailsListStore, walletDetailsListOpen, NewProfile } from '../services';
	import { device } from '$services/utilities/general';
	import SvgIcon from '$elements/SvgIcon.svelte';
</script>

<span
	class="fs90 t-4 d-flex flex-row gap-1 jc-c ai-c p-a c-p h-100 px-2 walletShield b-r"
	data-tippy="See Wallet Address Details"
	class:walletShieldSafe={$walletDetailsListStore?.shieldSafe}
	style="position: absolute; right: 0; top: 0; bottom: 0;"
	on:click={() => walletDetailsListOpen($NewProfile.toAddress)}
	on:keydown={(e) => {
		if (e.key === 'Enter') {
			walletDetailsListOpen($NewProfile.toAddress);
		}
	}}
	role="button"
	tabindex="0"
>
	{#if $device.desktop}
		<div class="btn {$walletDetailsListStore?.shieldSafe ? 'btn-success' : 'btn-warning'} btn-xxxs fs85 p-a p-1 lh-1" style="right:35px">
			{#if $walletDetailsListStore?.shieldSafe}
				Safe
			{:else if $walletDetailsListStore?.list?.[$NewProfile.toAddress]?.isContract}
				Contract
			{:else}
				Unknown
			{/if}
		</div>
	{/if}
	<SvgIcon
		icon={$walletDetailsListStore?.shieldSafe ? 'outline/shield-checkered' : 'warning-black'}
		size={16}
		className="{$walletDetailsListStore?.shieldSafe ? 'text-success' : 'text-warning'} me-1"
	/>
</span>

<style>
	.walletShield {
		cursor: pointer;
		background: linear-gradient(-90deg, rgba(224, 185, 8, 0.178) 0%, rgba(255, 255, 255, 0) 100%) 100%;
	}
	.walletShield.walletShieldSafe {
		background: linear-gradient(-90deg, rgba(11, 179, 5, 0.178) 0%, rgba(255, 255, 255, 0) 100%) 100%;
	}
</style>
