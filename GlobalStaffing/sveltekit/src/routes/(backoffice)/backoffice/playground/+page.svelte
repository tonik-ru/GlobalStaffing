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
	<CubeLoader />
{/if}
<Button text="Generate Key" onClick={handleMPCGenerate} />

<slot />
