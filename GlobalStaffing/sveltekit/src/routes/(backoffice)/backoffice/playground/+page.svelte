<script lang="ts">
	import type { PageData } from './$types';
	// import { MpcWallet } from '$lib/services/mpcWallet/services';
	import { Button } from '$lib/services/elements';

	export let data: PageData;

	const handleMPCGenerate = async () => {
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			await mpcWallet.test3_GenKeys();
		});
	};
</script>

<Button text="Generate Key" onClick={handleMPCGenerate} />

<slot />
