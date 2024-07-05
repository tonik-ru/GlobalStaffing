<script lang="ts">
	import type { PageData } from './$types';
	import { Button, Input } from '$lib/services/elements';

	export let data: PageData;

	$: rsaPublic = '';
	$: rsaPrivate = '';
	$: pass = '';
	const handleRSAGenerate = async () => {
		const imp = await import('$lib/services/mpcWallet/services/dataEncryptorService');
		const module = new imp.RSA();
		const rsa = await module.generateRSAKeyPair();
		rsaPublic = rsa?.publicKey;
		rsaPrivate = rsa?.privateKey;
	};
</script>

<div class="row mb-4">
	<div class="col-12">
		<div class="d-flex gap-2 dmaxW40">
			<Input required bind:value={pass} placeholder="Password..." />
			<Button text="Generate" onClick={handleRSAGenerate} />
		</div>
	</div>
</div>

<div class="row">
	<div class="col-12 col-md-6 d-flex flex-column">
		<span class="t-6 fs110">Public</span>
		<textarea class="form-control fs80" readonly bind:value={rsaPublic} style="height:250px;" />
	</div>
	<div class="col-12 col-md-6 d-flex flex-column">
		<span class="t-6 fs110">Private</span>
		<textarea class="form-control fs80" readonly bind:value={rsaPrivate} style="height:250px;" />
	</div>
</div>
