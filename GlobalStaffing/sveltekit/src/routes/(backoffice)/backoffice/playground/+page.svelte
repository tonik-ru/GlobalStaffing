<script lang="ts">
	import type { PageData } from './$types';
	import { MpcWallet } from '$lib/services/mpcWallet/services';
	import { Button } from '$lib/services/elements';

	export let data: PageData;

	const mpcWallet = new MpcWallet();
</script>

<Button text="Generate Key" onClick={() => mpcWallet.test3_GenKeys()} />

<slot />
