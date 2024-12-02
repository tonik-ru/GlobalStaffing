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

<div class="d-flex gap-1 mb-4">
	<!-- <Button text="Generate Key" onClick={() => handleMPCGenerate(0)} disabled={mpcGenerating} />
	<Button text="Sign Key" onClick={handleMPCSign} disabled={mpcGenerating} /> -->
	<Button text="Grab Key Test" onClick={grabKeyTest} disabled={mpcGenerating} />
</div>

<slot />

<div class="row">
	<div class="col-6">
		<span>Test Key Decode</span>
		<textarea class="db d-flex w100" style="height:300px; font-size:12px; line-height:1.2" bind:value={testKeyDecode}></textarea>
		<Button text="Decode" onClick={decodeTestKey} />
	</div>
	<div class="col-6">
		<span>Decoded</span>
		<textarea class="db d-flex w100" style="height:300px; font-size:12px; line-height:1.2" bind:value={decodedTestKey}></textarea>
	</div>
</div>

<!-- compressed:
<input class="db w100" bind:value={compressed} /> -->
<!-- <textarea class="db d-flex w50 mb-4" style="height:300px; font-size:12px; line-height:1.2">{compressed}</textarea> -->
<!-- <Swiper navigation={true} pagination={true} config={{centeredSlides:true, slidesPerView:1}} >
	{#each compressed.match(/.{1,1200}/g) ?? [] as line, i}
	<div class="swiper-slide">
		<span>Key Part {i+1}/{(compressed.match(/.{1,1200}/g) ?? []).length}</span>
		
		</div>
	{/each}
</Swiper> -->
<!-- decompressed:
<textarea class="db d-flex w50" style="height:200px; font-size:12px; line-height:1.2">{decompressed}</textarea>

encrypted:
<textarea class="db d-flex w50" style="height:200px; font-size:12px; line-height:1.2">{encrypted}</textarea>

decrypted:
<textarea class="db d-flex w50" style="height:200px; font-size:12px; line-height:1.2">{decrypted}</textarea> -->
