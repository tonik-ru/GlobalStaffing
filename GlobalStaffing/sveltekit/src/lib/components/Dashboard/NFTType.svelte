<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';

	export let type: number;
	export let className: string = '';
</script>

<span class="bbNFTType {className} ns ni">
	{#if type == 1}
		<span class="d-flex ai-c justify-items-center gap-2">
			<div class="nft d-flex ai-c jc-c">
				<SvgIcon icon="server" size={16} />
			</div>
			<span class="nowrap fs80">ASIC Miner</span>
		</span>
	{:else}
		<span class="d-flex ai-c justify-items-center gap-2">
			<div class="nft d-flex ai-c jc-c">
				<SvgIcon icon="server" size={16} />
			</div>
			<span class="nowrap fs80">ASIC Miner</span>
		</span>
	{/if}
</span>

<style>
	.bbNFTType > span > div {
		border-radius: 50px;
		padding: 2px;
		width: 27px;
		height: 27px;
	}
	.nft {
		background-color: #ffda44;
		color: var(--text-color);
	}
</style>
