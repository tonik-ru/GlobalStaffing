<script lang="ts">
	import type { PageData } from './$types';
	// import { MpcWallet } from '$lib/services/mpcWallet/services';
	import { Button } from '$lib/services/elements';
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';

	export let data: PageData;

	let mpcGenerating = false;

	const handleMPCGenerate = async () => {
		mpcGenerating = true;
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			await mpcWallet.test3_GenKeys();
			mpcGenerating = false;
		});
	};
</script>

{#if mpcGenerating}
	<div class="d-flex ai-c jc-c flex-column gap-1 p-r">
		<div class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 overflow-hidden">
			<div class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 p-4">
				<CubeLoader />
				<h6 class="mt-2 mb-0">Creating Your Wallet</h6>
				<span class="t-6 fs80 lh-1">This may take a few minutes</span>
			</div>
			<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} />
		</div>
	</div>
{/if}

<Button text="Generate Key" onClick={handleMPCGenerate} disabled={mpcGenerating} />

<slot />
