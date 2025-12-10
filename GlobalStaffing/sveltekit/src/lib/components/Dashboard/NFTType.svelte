<script lang="ts">
	import SvgIcon from '$elements/SvgIcon.svelte';

	export let type: number;
	export let className: string = '';
</script>

<span class="bbNFTType {className} ns ni">
	{#if type == 1}
		<span class="flex items-center justify-items-center gap-1">
			<div class="nft flex items-center justify-center">
				<SvgIcon icon="server" size={12} />
			</div>
			<span class="nowrap fs80">ASIC Miner</span>
		</span>
	{:else}
		<span class="flex items-center justify-items-center gap-1">
			<div class="nft flex items-center justify-center">
				<SvgIcon icon="server" size={12} />
			</div>
			<span class="nowrap fs80">ASIC Miner</span>
		</span>
	{/if}
</span>

<style>
	.bbNFTType > span > div {
		border-radius: 50px;
		padding: 2px;
		width: 22px;
		height: 22px;
	}
	.nft {
		background-color: #ffda44;
		color: var(--text-color);
	}
</style>
