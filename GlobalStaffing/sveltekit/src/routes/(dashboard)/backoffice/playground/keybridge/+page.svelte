<script lang="ts">
	import type { PageData } from './$types';
	import MPCKeyBridge from '$lib/components/MPC/MPCKeyBridge.svelte';

	export let data: PageData;

	let mode: 'desktop' | 'mobile' = 'desktop';
	let testKey =
		'partyKeys-3-5376656c-feee-487f-b484-ba50c562cd97~~!ii!~~59~~!!!!~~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~~????~~';
	let customKey = '';
	let reconstructedKey = '';

	function handleKeyReconstructed(key: string) {
		reconstructedKey = key;
		console.log('Key reconstructed:', key);
	}

	function switchMode(newMode: 'desktop' | 'mobile') {
		mode = newMode;
		reconstructedKey = ''; // Clear previous results
	}

	function generateRandomKey() {
		const chars = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/=';
		let result = '';
		for (let i = 0; i < 800; i++) {
			result += chars.charAt(Math.floor(Math.random() * chars.length));
		}
		customKey = result;
	}

	function useCustomKey() {
		testKey = customKey;
	}

	function resetToDefaultKey() {
		testKey =
			'partyKeys-3-5376656c-feee-487f-b484-ba50c562cd97~~!ii!~~59~~!!!!~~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~~????~~';
	}
</script>

<div class="test-page">
	<h1>1MPC Key Bridge Test Page</h1>
	<p>Test the transfer of MPC keys between desktop and mobile devices using QR codes.</p>

	<div class="mode-selector">
		<h2>Select Mode</h2>
		<div class="mode-buttons">
			<button class="mode-btn {mode === 'desktop' ? 'active' : ''}" on:click={() => switchMode('desktop')}> 🖥️ Desktop (Send Key) </button>
			<button class="mode-btn {mode === 'mobile' ? 'active' : ''}" on:click={() => switchMode('mobile')}> 📱 Mobile (Receive Key) </button>
		</div>
	</div>

	{#if mode === 'desktop'}
		<div class="desktop-controls">
			<h2>Desktop Configuration</h2>

			<div class="control-group w-full!">
				<label for="key-input">Test Key Data:</label>
				<textarea style="opacity:0.7;min-width:100%;" readonly disabled id="key-input" bind:value={testKey} placeholder="Enter the MPC key to transfer..." rows="4"></textarea>
				<!-- <div class="key-actions">
					<button on:click={generateRandomKey} class="action-btn">Generate Random Key</button>
					<button on:click={resetToDefaultKey} class="action-btn">Reset to Default</button>
					{#if customKey}
						<button on:click={useCustomKey} class="action-btn">Use Generated Key</button>
					{/if}
				</div> -->
				<small>Key length: {testKey.length} characters</small>
			</div>
		</div>
	{:else}
		<div class="mobile-info">
			<h2>Mobile Scanner</h2>
			<p>Use your mobile device's camera to scan the QR codes generated on desktop.</p>
			{#if reconstructedKey}
				<div class="reconstructed-key">
					<h3>Reconstructed Key:</h3>
					<textarea readonly value={reconstructedKey} rows="6"></textarea>
					<div class="key-comparison">
						<p><strong>Original length:</strong> {testKey.length}</p>
						<p><strong>Reconstructed length:</strong> {reconstructedKey.length}</p>
						<p>
							<strong>Match:</strong>
							<span class="match-status {testKey === reconstructedKey ? 'success' : 'error'}">
								{testKey === reconstructedKey ? '✅ Perfect Match' : '❌ Mismatch'}
							</span>
						</p>
					</div>
				</div>
			{/if}
		</div>
	{/if}

	<div class="component-container">
		<MPCKeyBridge {mode} keyData={testKey} onKeyReconstructed={handleKeyReconstructed} />
	</div>

	<div class="info-section">
		<h2>How It Works</h2>
		<div class="info-grid">
			<div class="info-card">
				<h3>🖥️ Desktop Mode</h3>
				<ul>
					<li>Splits large keys into chunks</li>
					<li>Adds metadata and checksums</li>
					<li>Displays rotating QR codes</li>
					<li>Configurable speed and chunk size</li>
				</ul>
			</div>
			<div class="info-card">
				<h3>📱 Mobile Mode</h3>
				<ul>
					<li>Scans QR codes with camera</li>
					<li>Validates chunk integrity</li>
					<li>Tracks progress in real-time</li>
					<li>Reconstructs original key</li>
				</ul>
			</div>
		</div>
	</div>
</div>

<style>
	.test-page {
		max-width: 900px;
		width: 100%;
		margin: 0 auto;
		padding: 20px;
		font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
	}

	h1 {
		text-align: center;
		color: #333;
		margin-bottom: 10px;
	}

	.test-page > p {
		text-align: center;
		color: #666;
		margin-bottom: 30px;
	}

	.mode-selector {
		text-align: center;
		margin-bottom: 30px;
	}

	.mode-buttons {
		display: flex;
		gap: 10px;
		justify-content: center;
	}

	.mode-btn {
		padding: 12px 24px;
		border: 2px solid #007bff;
		border-radius: 8px;
		background: white;
		color: #007bff;
		font-size: 16px;
		cursor: pointer;
		transition: all 0.2s;
	}

	.mode-btn:hover {
		background: #f8f9fa;
	}

	.mode-btn.active {
		background: #007bff;
		color: white;
	}

	.desktop-controls {
		background: #f8f9fa;
		border-radius: 8px;
		padding: 20px;
		margin-bottom: 30px;
	}

	.mobile-info {
		background: #e3f2fd;
		border-radius: 8px;
		padding: 20px;
		margin-bottom: 30px;
	}

	.control-group {
		margin-bottom: 20px;
	}

	.control-group label {
		display: block;
		margin-bottom: 5px;
		font-weight: 500;
		color: #333;
	}

	.control-group textarea,
	.control-group input {
		width: 100%;
		padding: 8px 12px;
		border: 1px solid #ddd;
		border-radius: 4px;
		font-family: monospace;
		font-size: 14px;
	}

	.control-group textarea {
		resize: vertical;
		min-height: 100px;
	}

	.control-group small {
		display: block;
		margin-top: 5px;
		color: #666;
		font-size: 12px;
	}

	.key-actions {
		display: flex;
		gap: 10px;
		margin: 10px 0;
		flex-wrap: wrap;
	}

	.action-btn {
		padding: 6px 12px;
		border: 1px solid #6c757d;
		border-radius: 4px;
		background: #6c757d;
		color: white;
		font-size: 12px;
		cursor: pointer;
		transition: background-color 0.2s;
	}

	.action-btn:hover {
		background: #545b62;
	}

	.component-container {
		margin: 30px 0;
		border: 2px dashed #ddd;
		border-radius: 8px;
		padding: 0;
		background: white;
	}

	.reconstructed-key {
		margin-top: 20px;
		padding: 15px;
		background: #d4edda;
		border-radius: 6px;
		border: 1px solid #c3e6cb;
	}

	.reconstructed-key h3 {
		margin: 0 0 10px 0;
		color: #155724;
	}

	.reconstructed-key textarea {
		width: 100%;
		background: white;
		border: 1px solid #c3e6cb;
		font-family: monospace;
		font-size: 12px;
	}

	.key-comparison {
		margin-top: 10px;
		display: grid;
		grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
		gap: 10px;
	}

	.key-comparison p {
		margin: 5px 0;
		font-size: 14px;
	}

	.match-status.success {
		color: #28a745;
		font-weight: bold;
	}

	.match-status.error {
		color: #dc3545;
		font-weight: bold;
	}

	.info-section {
		margin-top: 40px;
		text-align: center;
	}

	.info-grid {
		display: grid;
		grid-template-columns: repeat(auto-fit, minmax(300px, 1fr));
		gap: 20px;
		margin-top: 20px;
	}

	.info-card {
		background: white;
		border: 1px solid #ddd;
		border-radius: 8px;
		padding: 20px;
		text-align: left;
	}

	.info-card h3 {
		margin: 0 0 15px 0;
		color: #333;
	}

	.info-card ul {
		margin: 0;
		padding-left: 20px;
	}

	.info-card li {
		margin-bottom: 8px;
		color: #666;
	}

	@media (max-width: 768px) {
		.test-page {
			padding: 15px;
		}

		.mode-buttons {
			flex-direction: column;
			align-items: center;
		}

		.mode-btn {
			width: 200px;
		}

		.key-actions {
			flex-direction: column;
		}

		.action-btn {
			width: 100%;
		}

		.key-comparison {
			grid-template-columns: 1fr;
		}
	}
</style>
