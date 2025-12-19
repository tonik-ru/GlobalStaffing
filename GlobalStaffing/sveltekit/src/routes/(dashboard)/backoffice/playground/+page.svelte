<script lang="ts">
	import type { PageData } from './$types';
	import { Button } from '$lib/services/elements';
	import { FeldmanVssService } from '$lib/services/mpcWallet/services/feldmanVssService';
	import DownloadMPCKeysRich from '$lib/components/MPC/DownloadMPCKeysRich.svelte';
	import { goto } from '$app/navigation';

	export let data: PageData;

	const FS = new FeldmanVssService();
	const vss: MpcWallet.Model.VerifiableSS = {
		Commitments: [],
		Parameters: {
			Threshold: 1,
			ShareCount: 3
		}
	};

	let mpcGenerating = false;

	const grabKeyTest = async () => {
		mpcGenerating = true;
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			await mpcWallet.grabKeyTest();
			mpcGenerating = false;
		});
	};

	let testKeyDecode = '';
	let decodedTestKey = '';
	const decodeTestKey = () => {
		import('$lib/services/mpcWallet/services').then(async (module) => {
			const mpcWallet = new module.MpcWallet();
			let keyID = testKeyDecode.split('-')[2].split('~~!ii!~~')[0];
			let key = testKeyDecode.split('~~!!!!~~')[1].split('~~????~~')[0];
			const decoded = await mpcWallet.grabKeys(3, keyID, true, { name: 'keyID', key: key });
			decodedTestKey = JSON.stringify(decoded, null, 2);
		});
	};
</script>

<div class="mb-4 flex gap-1">
	<Button text="Grab Key Test" onClick={grabKeyTest} disabled={mpcGenerating} />
</div>

<slot />

<div class="row">
	<div class="col-6">
		<span>Test Key Decode</span>
		<textarea class="db w-full! flex" style="height:300px; font-size:12px; line-height:1.2" bind:value={testKeyDecode}></textarea>
		<Button text="Decode" onClick={decodeTestKey} />
	</div>
	<div class="col-6">
		<span>Decoded</span>
		<textarea class="db w-full! flex" style="height:300px; font-size:12px; line-height:1.2" bind:value={decodedTestKey}></textarea>
	</div>
</div>
