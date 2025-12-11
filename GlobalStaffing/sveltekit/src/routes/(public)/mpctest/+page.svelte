<script lang="ts">
	import fetch from '$lib/services/utilities/fetch';
	import { Button } from '$lib/services/elements';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { MpcWallet } from '$lib/services/mpcWallet/services';
	import { MPCKeysImport, MPCSystemInterface } from '$lib/components/MPC/services';
	import { MPCInterface } from '$lib/components/MPC/services';

	import { get } from 'svelte/store';
	import type { PageData } from './$types';
	import { getAccounts } from '$lib/components/Dashboard/services';
	import { paddedBigintToHex } from '$lib/components/Accounts/services';
	import { onMount } from 'svelte';
	export let data: PageData;

	let testing = false;
	let results: {
		walletAddress: string;
		success: boolean;
		error?: string;
		testNumber: number;
	}[] = [];
	let currentTest = 0;
	let walletAddress = '';
	let keyPair = '';
	let testCount = 100;
	$: account = undefined as iAccountView3 | undefined;

	onMount(async () => {
		if (!$accountsIncludingSub.length) {
			$accountsIncludingSub = (await getAccounts({ forceRerender: false, loader: false, returnIncludingSubAccounts: true, cache: true })) || [];
		}
	});

	const findAccount = async (address) => {
		const accounts = get(accountsIncludingSub);
		account = accounts.find((a) => a.address === address);
	};

	async function runSigningTest(mpcWallet: MpcWallet, address: string) {
		try {
			// if (!account) throw new Error('Account not found');
			// Step 2: Get transaction signing details
			const signingDetails = await fetch.POSTJSON('mpcTestGetTransactionSigningDetailsV2', {
				FromAddress: address
			});

			if (!signingDetails) throw new Error('Failed to get transaction signing details');
			const response: ServerAPI.MPC.TransactionSigningDetailsResponseDto = await signingDetails.json();

			if (!response.TransactionId || !response.SessionUuid) throw new Error('Failed to get transaction signing details');

			// Step 3: Start transaction signingdeb
			const startResp = await fetch.POSTJSON('mpcTestStartTransactionSigningV2', {
				TransactionId: response.TransactionId,
				SessionUuid: response.SessionUuid
			});

			if (!startResp || startResp?.status !== 200) throw new Error('Failed to start transaction signing');

			const p: MpcWallet.Model.GenerateKeyParams = {
				shareCount: 3,
				threshold: 1,
				uuid: response.SessionUuid
			};
			const core = new MPCKeysImport();
			const imported = await core.importKeys({ keys: [keyPair], announceResult: false, seekKey: '', importedByFile: false, storeKey: false });

			imported.keyPair['cid'] = keyPair.split('~~!ii!~~')[1].split('~~!!!!~~')[0];
			debugger;

			// Step 4: Regular signing process
			const signature = await mpcWallet.sign(p, response, keyPair.split(/partyKeys-\d+-/)[1].split('~~!ii!~~')[0], '', imported.keyPair);

			let signed = false;
			if (Array.isArray(signature) && signature.length) {
				const sig = signature[0] ?? undefined;
				if (sig) {
					// const test = paddedBigintToHex(10n).padStart(64, '0');
					const prepSignature = `${paddedBigintToHex(sig.r)}${paddedBigintToHex(sig.s)}0${sig.recid}`;

					// Step 5: Finish transaction signing
					const finishResp = await fetch.POSTJSON('mpcTestFinishTransactionSigningV2', {
						TransactionId: response.TransactionId,
						SessionUuid: response.SessionUuid,
						ExtSignature: prepSignature
					});

					const finishRespResponse = finishResp && finishResp?.status !== 200 ? await finishResp.json() : undefined;
					if (finishResp && finishResp?.status === 200) {
						signed = true;
					}

					if (!finishResp || finishResp?.status !== 200) throw new Error(`Failed to finish transaction signing ${JSON.stringify(finishRespResponse)}`);
				}
			}
			return signed;
		} catch (error) {
			console.error('Signing test failed:', error);
			return error instanceof Error ? error : new Error('Unknown error occurred');
		}
	}

	async function runBulkTest() {
		if (!walletAddress) {
			alert('Please enter a wallet address');
			return;
		}

		testing = true;
		results = [];
		const mpcWallet = new MpcWallet();

		try {
			// Run specified number of signing tests
			for (let i = 0; i < testCount; i++) {
				currentTest = i + 1;
				const testResult = await runSigningTest(mpcWallet, walletAddress);
				results.push({
					walletAddress,
					success: testResult === true,
					error: testResult instanceof Error ? testResult.message : undefined,
					testNumber: i + 1
				});
			}
			results = results;
		} catch (error) {
			console.error('Bulk test failed:', error);
		} finally {
			testing = false;
		}
	}
</script>

<div class="container">
	<h2>MPC Bulk Testing</h2>

	<div class="input-section mb-4">
		<div class="input-group">
			<label for="walletAddress">Wallet Address:</label>
			<input type="text" id="walletAddress" bind:value={walletAddress} placeholder="Enter MPC wallet address" class="!w-full mb-2" on:input={() => findAccount(walletAddress)} />
		</div>
		{#if account}
			<span class="bg-default p-2 br-100 mb-3 db">Required Private Key: "{account.id}-{account.name}"</span>
		{/if}
		<div class="input-group">
			<label for="keyPair">Key:</label>
			<input type="text" id="keyPair" bind:value={keyPair} placeholder="Enter MPC wallet key pair" class="!w-full mb-2" />
		</div>
		<div class="input-group">
			<label for="testCount">Number of Tests:</label>
			<input type="number" id="testCount" bind:value={testCount} min="1" max="1000" class="!w-full mb-2" />
		</div>
		<Button text="Start Bulk Test" onClick={runBulkTest} disabled={testing} />
	</div>

	{#if testing}
		<div class="progress-info mb-4">
			<p>Testing wallet: {walletAddress}</p>
			<p>Current test: {currentTest}/{testCount}</p>
		</div>
	{/if}

	{#key results}
		<div class="results">
			<h3>Test Results</h3>
			<span>All tests: {results.length} / Success: {results.filter((r) => r.success).length} / Failed: {results.filter((r) => !r.success).length}</span>
			<div class="results-grid">
				{#each results as result}
					<div class="result-item overflow-auto" class:success={result.success} class:error={!result.success}>
						<p>Wallet: {result.walletAddress}</p>
						<p>Test: {result.testNumber}</p>
						<p>Status: {result.success ? 'Success' : 'Failed'}</p>
						{#if result.error}
							<p class="error-message">Error: {result.error}</p>
						{/if}
					</div>
				{/each}
			</div>
		</div>
	{/key}
</div>

<style>
	.container {
		padding: 20px;
	}

	.input-section {
		max-width: 500px;
	}

	.input-group {
		margin-bottom: 1rem;
	}

	.input-group label {
		display: block;
		margin-bottom: 0.5rem;
	}

	.input-group input {
		width: 100%;
		padding: 0.5rem;
		border: 1px solid #ddd;
		border-radius: 4px;
	}

	.progress-info {
		background: #f5f5f5;
		padding: 15px;
		border-radius: 4px;
	}

	.results-grid {
		display: grid;
		grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
		gap: 15px;
		margin-top: 20px;
	}

	.result-item {
		padding: 15px;
		border-radius: 4px;
		border: 1px solid #ddd;
	}

	.result-item.success {
		background: #e8f5e9;
		border-color: #a5d6a7;
	}

	.result-item.error {
		background: #ffebee;
		border-color: #ef9a9a;
	}

	.error-message {
		color: #c62828;
		font-size: 0.9em;
	}
</style>
