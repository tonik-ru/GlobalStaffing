<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import QRious from 'qrious';
	import QrScanner from 'qr-scanner';
	import { Fetch } from '$lib/services/utilities/fetch';

	export let keyData: string = '';
	export let mode: 'desktop' | 'mobile' = 'desktop';
	export let onKeyReconstructed: ((key: string) => void) | undefined = undefined;
	export let onTransferComplete: ((success: boolean) => void) | undefined = undefined;

	// Configuration variables - now internal to component
	let chunkSize: number = 450; // Maximum characters per QR code (dynamic range: 400-800)
	let displayInterval: number = 80; // milliseconds between QR codes (will be auto-adjusted based on framerate)
	let qrSize: number = 300; // QR code display size (will be auto-adjusted based on chunk size)

	// Component state
	let qrCanvas: HTMLCanvasElement;
	let qr: QRious;
	let videoElement: HTMLVideoElement;
	let qrScanner: QrScanner | null = null;
	let scanning = false;
	let currentChunkIndex = 0;
	let displayTimer: NodeJS.Timeout;
	let chunks: string[] = [];
	let receivedChunks: Map<number, string> = new Map();
	let totalChunks = 0;
	let reconstructedKey = '';
	let progress = 0;
	let errorMessage = '';
	let transferComplete = false;
	let transferStarted = false;

	// Dynamic chunk sizing
	let adaptiveChunking = true;
	let scanSuccessRate = 0;
	let failedScansCount = 0;
	let successfulScansCount = 0;

	// Progressive completion reporting
	let receivedChunksForDesktop: Set<number> = new Set();
	let progressReportInterval: NodeJS.Timeout | null = null;
	let lastProgressReport = 0;

	// API-based completion notification
	let completionSessionId = '';
	let pollInterval: NodeJS.Timeout | null = null;
	let pollingActive = false;
	const fetch = new Fetch();

	// Scanner feedback
	let lastScanTime = 0;
	let scanFeedback = '';
	let detectedFrameRate = 60; // Default fallback

	// Local server for completion notification
	let localServerPort = 0;
	let serverRunning = false;
	let completionUrl = '';

	// Reset all transfer state
	function resetTransfer() {
		// Stop any active processes
		stopQRDisplay();
		stopScanning();
		stopCompletionPolling();

		// Reset state
		chunks = [];
		receivedChunks.clear();
		totalChunks = 0;
		reconstructedKey = '';
		progress = 0;
		errorMessage = '';
		transferComplete = false;
		transferStarted = false;
		currentChunkIndex = 0;
		scanFeedback = '';
		completionSessionId = '';

		// Reset scan statistics
		scanSuccessRate = 0;
		failedScansCount = 0;
		successfulScansCount = 0;

		// Reset progress reporting
		receivedChunksForDesktop.clear();
		if (progressReportInterval) {
			clearInterval(progressReportInterval);
			progressReportInterval = null;
		}
		lastProgressReport = 0;

		console.log('Transfer state reset');
	}

	// Start the transfer with current settings
	function startTransfer() {
		resetTransfer();
		transferStarted = true;

		if (mode === 'desktop' && keyData) {
			startDesktopTransfer();
		} else if (mode === 'mobile') {
			// Mobile will start scanning when user clicks the scan button
		}
	}

	async function startDesktopTransfer() {
		// Generate session ID
		completionSessionId = Math.random().toString(36).substring(2, 15);

		// Adjust display interval based on frame rate if not already done
		if (detectedFrameRate === 60) {
			detectedFrameRate = await detectFrameRate();
		}
		displayInterval = calculateDisplayInterval(detectedFrameRate);

		// Find optimal chunk size for this key
		const optimalChunkSize = findOptimalChunkSize(keyData.length);
		if (optimalChunkSize !== chunkSize) {
			console.log(`Adjusting chunk size from ${chunkSize} to ${optimalChunkSize} for better QR compatibility`);
			chunkSize = optimalChunkSize;
		}

		// Calculate optimal QR size for the chunk size
		qrSize = calculateQRSize(chunkSize);

		// Split key into chunks with optimized settings
		chunks = splitKeyIntoChunks(keyData);

		// Small delay to ensure canvas is rendered
		setTimeout(() => {
			// Ensure QR canvas is ready and initialize/reinitialize QR
			if (qrCanvas) {
				qr = new QRious({
					element: qrCanvas,
					size: qrSize,
					value: chunks[0] || 'No data'
				});
				console.log('QR initialized with first chunk:', chunks[0]?.substring(0, 50) + '...');

				// Start polling and display
				startCompletionPolling();
				startQRDisplay();
			} else {
				console.error('QR Canvas not available after delay');
			}
		}, 50);

		console.log(`Desktop transfer started: ${chunks.length} chunks, ${displayInterval}ms interval (optimized for ${detectedFrameRate}Hz display), QR size: ${qrSize}px`);
	}

	// Split key into chunks with metadata
	function splitKeyIntoChunks(key: string): string[] {
		const maxDataSize = chunkSize - 100; // Reserve more space for metadata including session info
		const chunks: string[] = [];
		const totalChunks = Math.ceil(key.length / maxDataSize);

		for (let i = 0; i < totalChunks; i++) {
			const start = i * maxDataSize;
			const end = Math.min(start + maxDataSize, key.length);
			const chunk = key.slice(start, end);

			// Create metadata packet including session ID
			const metadata = {
				index: i,
				total: totalChunks,
				data: chunk,
				checksum: simpleHash(chunk),
				sessionId: completionSessionId || 'default'
			};

			chunks.push(JSON.stringify(metadata));
		}

		return chunks;
	}

	// Simple hash function for basic integrity check
	function simpleHash(str: string): string {
		let hash = 0;
		for (let i = 0; i < str.length; i++) {
			const char = str.charCodeAt(i);
			hash = (hash << 5) - hash + char;
			hash = hash & hash; // Convert to 32bit integer
		}
		return hash.toString(36);
	}

	// Get chunks that haven't been received by mobile yet
	function getUnreceivedChunks(): number[] {
		const allChunks = Array.from({ length: chunks.length }, (_, i) => i);
		return allChunks.filter((i) => !receivedChunksForDesktop.has(i));
	}

	// Display QR codes in sequence for desktop mode (optimized to show only missing chunks)
	function startQRDisplay() {
		if (chunks.length === 0) {
			console.log('❌ No chunks to display');
			return;
		}

		console.log(`▶️ Starting QR display with ${chunks.length} chunks, interval: ${displayInterval}ms`);

		displayTimer = setInterval(() => {
			if (qr && !transferComplete) {
				const unreceivedChunks = getUnreceivedChunks();

				if (unreceivedChunks.length === 0) {
					console.log('🎉 All chunks received by mobile! Waiting for completion signal...');
					return;
				}

				// Show only chunks that mobile hasn't received yet
				const unreceivedIndex = currentChunkIndex % unreceivedChunks.length;
				const actualChunkIndex = unreceivedChunks[unreceivedIndex];

				qr.value = chunks[actualChunkIndex];
				currentChunkIndex = (currentChunkIndex + 1) % unreceivedChunks.length;

				console.log(`📱 Showing unreceived chunk ${actualChunkIndex + 1}/${chunks.length} (${unreceivedChunks.length} remaining)`);
			} else if (transferComplete) {
				console.log('🛑 Transfer complete - stopping QR display in timer');
				clearInterval(displayTimer);
			}
		}, displayInterval);
	}

	function stopQRDisplay() {
		console.log('🛑 stopQRDisplay called');
		if (displayTimer) {
			clearInterval(displayTimer);
			console.log('✅ QR display timer cleared');
		}
	}

	// Mobile camera scanning functions
	async function startScanning() {
		try {
			errorMessage = '';

			// Ensure video element is available
			if (!videoElement) {
				errorMessage = 'Video element not ready. Please try again.';
				return;
			}

			// Check if camera is available
			const hasCamera = await QrScanner.hasCamera();
			if (!hasCamera) {
				errorMessage = 'No camera found on this device';
				return;
			}

			// Detect display framerate for optimal scanning (use pre-detected if available)
			if (detectedFrameRate === 60) {
				detectedFrameRate = await detectFrameRate();
			}
			const optimalScanRate = Math.max(10, Math.min(detectedFrameRate, 120)); // Min 10, Max 120
			console.log(`Using scan rate: ${optimalScanRate} scans/second (detected ${detectedFrameRate} FPS)`);

			// Create QR scanner instance - let it handle overlays naturally
			qrScanner = new QrScanner(videoElement, (result) => processDetectedQR(result.data), {
				returnDetailedScanResult: true,
				highlightScanRegion: true,
				highlightCodeOutline: true,
				preferredCamera: 'environment',
				maxScansPerSecond: optimalScanRate
			});

			// Start the scanner
			await qrScanner.start();

			scanning = true;
		} catch (error) {
			console.error('Error starting scanner:', error);
			errorMessage = `Failed to start camera: ${error instanceof Error ? error.message : String(error)}`;
			scanning = false;
		}
	}

	async function stopScanning() {
		if (qrScanner) {
			qrScanner.stop();
			qrScanner.destroy();
			qrScanner = null;
		}
		scanning = false;

		// Stop progress reporting
		if (progressReportInterval) {
			clearInterval(progressReportInterval);
			progressReportInterval = null;
		}
	}

	// Start sending progress updates every 3 seconds
	function startProgressReporting() {
		if (progressReportInterval) return; // Already started

		progressReportInterval = setInterval(async () => {
			await sendProgressNotification();
		}, 2000);

		// Send initial progress immediately
		setTimeout(() => sendProgressNotification(), 500);
	}

	function processDetectedQR(result) {
		try {
			// Prevent rapid duplicate scanning
			const now = Date.now();
			if (now - lastScanTime < 100) return;

			const metadata = JSON.parse(result);

			// Validate chunk structure
			if (typeof metadata.index !== 'number' || typeof metadata.total !== 'number') {
				failedScansCount++;
				return;
			}

			// Store session ID from first chunk
			if (metadata.sessionId && !completionSessionId) {
				completionSessionId = metadata.sessionId;
			}

			// Store chunk if not already received
			if (!receivedChunks.has(metadata.index)) {
				receivedChunks.set(metadata.index, metadata.data);
				totalChunks = metadata.total;
				lastScanTime = now;
				successfulScansCount++;

				// Update scan success rate
				const totalScans = successfulScansCount + failedScansCount;
				scanSuccessRate = totalScans > 0 ? (successfulScansCount / totalScans) * 100 : 0;

				// Show success feedback with scan rate
				scanFeedback = `✅ Chunk ${metadata.index + 1}/${metadata.total} (${scanSuccessRate.toFixed(0)}% success rate)`;
				setTimeout(() => (scanFeedback = ''), 1500);

				// Update progress
				progress = (receivedChunks.size / totalChunks) * 100;

				// Start progress reporting after first chunk
				if (!progressReportInterval && receivedChunks.size >= 1) {
					startProgressReporting();
				}

				// Check if all chunks received
				if (receivedChunks.size === totalChunks) {
					reconstructKey();
				}
			} else {
				// Duplicate chunk - still count as successful scan
				successfulScansCount++;
				const totalScans = successfulScansCount + failedScansCount;
				scanSuccessRate = totalScans > 0 ? (successfulScansCount / totalScans) * 100 : 0;
			}
		} catch (error) {
			// Non-JSON QR codes or parsing errors
			failedScansCount++;
			const totalScans = successfulScansCount + failedScansCount;
			scanSuccessRate = totalScans > 0 ? (successfulScansCount / totalScans) * 100 : 0;
		}
	}

	function reconstructKey() {
		let key = '';

		// Reconstruct key in correct order
		for (let i = 0; i < totalChunks; i++) {
			if (receivedChunks.has(i)) {
				key += receivedChunks.get(i);
			} else {
				console.error('Missing chunk:', i);
				errorMessage = `Missing chunk ${i + 1} of ${totalChunks}`;
				return;
			}
		}

		reconstructedKey = key;
		transferComplete = true;

		// CRITICAL: Stop ALL timers and API calls that could interfere with completion signal
		console.log('🛑 STOPPING ALL TIMERS - Transfer complete, sending completion signal');

		// Stop progress reporting immediately
		if (progressReportInterval) {
			clearInterval(progressReportInterval);
			progressReportInterval = null;
			console.log('✅ Progress reporting timer stopped');
		}

		// Stop any scanning processes
		stopScanning();

		// Send completion notification immediately - no delay needed since all interfering timers are stopped
		console.log('📡 Sending completion notification (value=1) with highest priority');
		sendCompletionNotification();

		if (onKeyReconstructed) {
			onKeyReconstructed(key);
		}
	}

	// Format received chunks for Int64 constraint (up to 8 chunks per update)
	function formatChunksForHandshake(chunkIndices: number[]): number {
		if (chunkIndices.length === 0) return 0;

		// Sort and limit to max 8 chunks (16 digits safe for JavaScript)
		const sorted = chunkIndices.sort((a, b) => a - b);
		const limited = sorted.slice(0, 8); // Max 8 chunks = 16 digits

		// Convert to two-digit strings and concatenate
		const concatenated = limited.map((i) => i.toString().padStart(2, '0')).join('');
		const result = parseInt(concatenated) || 0;

		// Safety check for JavaScript's safe integer range
		if (result <= Number.MAX_SAFE_INTEGER) {
			return result;
		}

		// Fallback to fewer chunks if somehow too large
		const fallbackLimited = sorted.slice(0, 4);
		const fallbackConcatenated = fallbackLimited.map((i) => i.toString().padStart(2, '0')).join('');
		return parseInt(fallbackConcatenated) || 0;
	}

	// Parse handshake value back to chunk indices (Int64 - up to 8 chunks)
	function parseChunksFromHandshake(value: number): number[] {
		if (value <= 1) return []; // 0 or 1 are special values (no progress or completion)

		let str = value.toString();

		// Ensure even length by padding with leading zero if needed
		if (str.length % 2 !== 0) {
			str = '0' + str;
		}

		// Safety check for reasonable size (max 16 digits for 8 chunks)
		if (str.length > 16) {
			console.error(`Value too long: ${str.length} digits (max 16 for 8 chunks)`);
			return [];
		}

		const chunks: number[] = [];
		for (let i = 0; i < str.length; i += 2) {
			const chunkStr = str.slice(i, i + 2);
			const chunkIndex = parseInt(chunkStr);
			if (!isNaN(chunkIndex)) {
				chunks.push(chunkIndex);
			}
		}

		console.log(`Parsed ${value} -> "${str}" -> chunks [${chunks.join(',')}]`);
		return chunks;
	}

	async function sendProgressNotification() {
		// SAFETY CHECK: Do not send progress updates if transfer is complete
		if (transferComplete) {
			console.log('🚫 Blocked progress notification - transfer is complete, preserving completion signal');
			return;
		}

		// Send progress update with received chunks
		try {
			const sessionId = completionSessionId || 'default';
			const sessionIdShort = sessionId.slice(-4);
			const idValue = parseInt(sessionIdShort, 36) % 32767;

			// Get received chunk indices
			const receivedIndices = Array.from(receivedChunks.keys());

			if (receivedIndices.length === 0) return;

			// Format as handshake value (limited to 5 chunks at a time)
			const progressValue = formatChunksForHandshake(receivedIndices);

			const handshakeData = {
				id: idValue,
				value: progressValue
			};

			console.log('📊 Sending progress update:', handshakeData);
			await fetch.POSTJSONSILENT('SetHandshakeValue', handshakeData);
		} catch (error) {
			console.error('Failed to send progress update:', error);
		}
	}

	async function sendCompletionNotification() {
		// Send final completion signal
		try {
			const sessionId = completionSessionId || 'default';
			const sessionIdShort = sessionId.slice(-4);
			const idValue = parseInt(sessionIdShort, 36) % 32767;

			const handshakeData = {
				id: idValue,
				value: 1 // 1 = completed (special value)
			};

			await fetch.POSTJSONSILENT('SetHandshakeValue', handshakeData);
			console.log('Final completion handshake sent:', handshakeData);
		} catch (error) {
			console.error('Failed to send completion handshake:', error);
		}
	}

	async function resetHandshakeValue(idValue: number) {
		// SAFETY CHECK: Never reset handshake if transfer is complete (preserve completion signal)
		if (transferComplete) {
			console.log('🚫 Blocked handshake reset - transfer is complete, preserving completion signal');
			return;
		}

		// Reset handshake value to 0 after reading progress
		try {
			const resetData = {
				id: idValue,
				value: 0
			};

			console.log('🔄 Resetting handshake value to 0');
			await fetch.POSTJSONSILENT('SetHandshakeValue', resetData);
		} catch (error) {
			console.error('Failed to reset handshake value:', error);
		}
	}

	// Desktop polling functions
	function startCompletionPolling() {
		if (!completionSessionId) {
			completionSessionId = Math.random().toString(36).substring(2, 15);
		}

		pollingActive = true;
		startPollingForCompletion();
		console.log(`Started handshake polling for completion with session: ${completionSessionId}`);
	}

	function startPollingForCompletion() {
		// Convert session ID to a short value for the API
		const sessionIdShort = completionSessionId.slice(-4); // Use last 4 chars
		const idValue = parseInt(sessionIdShort, 36) % 32767; // Convert to short range

		console.log(`Starting handshake polling with ID: ${idValue} (from session: ${completionSessionId})`);

		pollInterval = setInterval(async () => {
			try {
				const response = await fetch.POSTJSONSILENT('GetHandshakeValue', {
					id: idValue
				});
				const res = await response.json();
				console.log('Handshake poll response:', res);

				if (res && res.value === 1) {
					console.log('🎉 Transfer completed - received completion signal!');
					// Transfer completed - show success and stop polling
					handleCompletionReceived();
				} else if (res && res.value > 1) {
					// Progress update - parse received chunks
					const receivedIndices = parseChunksFromHandshake(res.value);
					handleProgressUpdate(receivedIndices);

					// Reset handshake value to 0 so we can detect new progress
					// But ONLY if transfer is not complete (preserve completion signal)
					if (!transferComplete) {
						await resetHandshakeValue(idValue);
					} else {
						console.log('🚫 Skipping handshake reset - transfer is complete');
					}
				}
				// Don't reset value=0 or value=1, only reset progress values >1
			} catch (error) {
				console.error('Handshake polling error:', error);
			}
		}, 3000); // Poll every 3 seconds
	}

	function handleProgressUpdate(receivedIndices: number[]) {
		const previousCount = receivedChunksForDesktop.size;

		// Update received chunks set
		receivedIndices.forEach((index) => receivedChunksForDesktop.add(index));

		const newCount = receivedChunksForDesktop.size;

		if (newCount > previousCount) {
			// Reset current chunk index to ensure we start fresh with unreceived chunks
			currentChunkIndex = 0;

			// Force UI update by creating new Set (triggers Svelte reactivity)
			receivedChunksForDesktop = new Set(receivedChunksForDesktop);

			console.log(`Progress: ${newCount}/${chunks.length} chunks received by mobile`);
		}
	}

	function handleCompletionReceived() {
		console.log('🔄 handleCompletionReceived called - starting cleanup...');

		// Stop QR display first
		if (displayTimer) {
			console.log('🛑 Stopping QR display timer');
			clearInterval(displayTimer);
		}

		// Stop polling
		console.log('🛑 Stopping handshake polling');
		if (pollInterval) {
			clearInterval(pollInterval);
			pollInterval = null;
		}
		pollingActive = false;

		// Show success state - this should trigger UI update
		console.log('✅ Setting transferComplete = true');
		transferComplete = true;

		// Force a re-render by updating a dummy variable
		chunks = [...chunks]; // This will trigger reactivity

		// Notify parent component
		if (onTransferComplete) {
			console.log('📞 Calling onTransferComplete callback');
			onTransferComplete(true);
		}

		console.log('🎊 Transfer completion confirmed via handshake - UI should show SUCCESS');
	}

	function stopCompletionPolling() {
		if (pollInterval) {
			clearInterval(pollInterval);
			pollInterval = null;
		}
		pollingActive = false;
		console.log('Handshake polling stopped');
	}

	// Detect display framerate for optimal scanning and QR display
	function detectFrameRate(): Promise<number> {
		return new Promise((resolve) => {
			let lastTime = performance.now();
			let frameCount = 0;
			const samples: number[] = [];

			function measureFrame(currentTime: number) {
				if (lastTime) {
					const delta = currentTime - lastTime;
					samples.push(1000 / delta); // Convert to FPS
					frameCount++;
				}

				lastTime = currentTime;

				// Collect 30 samples for accuracy
				if (frameCount < 30) {
					requestAnimationFrame(measureFrame);
				} else {
					// Calculate average FPS
					const avgFPS = samples.reduce((a, b) => a + b, 0) / samples.length;
					const roundedFPS = Math.round(avgFPS);
					console.log(`Detected display framerate: ${roundedFPS} FPS`);
					resolve(roundedFPS);
				}
			}

			requestAnimationFrame(measureFrame);
		});
	}

	// Calculate optimal display interval based on frame rate
	function calculateDisplayInterval(frameRate: number): number {
		// Target: 6-8 frames per QR code for good mobile camera capture
		const targetFramesPerQR = 7;
		const calculatedInterval = Math.round((targetFramesPerQR / frameRate) * 1000);

		// Ensure reasonable bounds: 80ms minimum, 300ms maximum
		const optimalInterval = Math.max(80, Math.min(calculatedInterval, 300));

		console.log(`Frame rate: ${frameRate}Hz → Display interval: ${optimalInterval}ms (${((optimalInterval * frameRate) / 1000).toFixed(1)} frames per QR)`);
		return optimalInterval;
	}

	// Calculate optimal QR size based on chunk size
	function calculateQRSize(chunkSize: number): number {
		// Larger chunks need bigger QR codes for better mobile readability
		// Base size 300px for 400 chars, scale up to 450px for 800 chars
		const baseSize = 300;
		const maxSize = 450;
		const minChunk = 400;
		const maxChunk = 800;

		const ratio = (chunkSize - minChunk) / (maxChunk - minChunk);
		const calculatedSize = Math.round(baseSize + (maxSize - baseSize) * ratio);

		console.log(`Chunk size: ${chunkSize} → QR size: ${calculatedSize}px`);
		return calculatedSize;
	}

	// Test if a chunk size works well with QR generation
	function testChunkSize(size: number): boolean {
		try {
			const testData = 'x'.repeat(size - 50); // Test with near-max data
			const metadata = {
				index: 0,
				total: 1,
				data: testData,
				checksum: 'test',
				sessionId: 'test'
			};

			// Try to create QR code with this data
			const testQR = new QRious({
				value: JSON.stringify(metadata),
				size: calculateQRSize(size)
			});

			return testQR.value.length > 0; // Successfully created
		} catch (error) {
			console.warn(`Chunk size ${size} failed QR test:`, error);
			return false;
		}
	}

	// Find optimal chunk size based on key length and QR capacity
	function findOptimalChunkSize(keyLength: number): number {
		if (!adaptiveChunking) return chunkSize;

		// Start with larger chunks and work down if needed
		const testSizes = [800, 700, 600, 550, 500, 450, 400];

		for (const size of testSizes) {
			if (testChunkSize(size)) {
				const chunksNeeded = Math.ceil(keyLength / (size - 100));
				console.log(`Optimal chunk size: ${size} (${chunksNeeded} chunks for ${keyLength} char key)`);
				return size;
			}
		}

		// Fallback to minimum
		console.warn('Using fallback chunk size: 400');
		return 400;
	}

	onMount(() => {
		if (mode === 'desktop') {
			console.log('Desktop mode mounted, canvas element:', qrCanvas);
			// Don't initialize QR here - wait for user to start transfer
		}

		// Pre-detect framerate for faster scanner initialization and display optimization
		detectFrameRate().then((fps) => {
			detectedFrameRate = fps;
			// Pre-calculate optimal display interval for desktop mode
			if (mode === 'desktop') {
				displayInterval = calculateDisplayInterval(fps);
			}
			console.log(`Pre-detected framerate: ${fps} FPS`);
		});
	});

	onDestroy(() => {
		stopQRDisplay();
		stopScanning();
		stopCompletionPolling();
	});

	// Reactive statements - removed automatic initialization
	// Users must now explicitly click "Start Transfer" button
</script>

{#if mode === 'desktop'}
	<div class="desktop-bridge">
		<h3>Transfer MPC Key to Mobile</h3>

		<div class="configuration-section">
			<h4>Configuration</h4>
			<div class="config-controls">
				<div class="config-group">
					<label for="chunk-size">Chunk Size:</label>
					<input id="chunk-size" type="number" bind:value={chunkSize} min="400" max="800" step="50" disabled={transferStarted} />
					<small>Chunks: {keyData ? Math.ceil(keyData.length / (chunkSize - 100)) : 0} | QR Size: {calculateQRSize(chunkSize)}px</small>
				</div>

				<div class="config-group">
					<label for="adaptive-chunking">
						<input id="adaptive-chunking" type="checkbox" bind:checked={adaptiveChunking} disabled={transferStarted} />
						Adaptive Chunking
					</label>
					<small>Automatically finds optimal chunk size for QR compatibility</small>
				</div>

				<div class="config-group">
					<label for="display-interval">Display Speed:</label>
					<input id="display-interval" type="number" bind:value={displayInterval} min="80" max="300" step="10" disabled={transferStarted} />
					<small>{displayInterval}ms per QR (auto-optimized for {detectedFrameRate}Hz display)</small>
				</div>
			</div>
		</div>

		{#if !transferStarted}
			<div class="start-section">
				<button on:click={startTransfer} class="start-transfer-btn" disabled={!keyData}> 🚀 Start Transfer </button>
				{#if !keyData}
					<p class="no-key-warning">⚠️ No key data provided</p>
				{/if}
			</div>
		{:else if !transferComplete}
			<!-- DEBUG: transferStarted={transferStarted}, transferComplete={transferComplete} -->
			<p>Scan these QR codes with your mobile device</p>

			<div class="qr-container">
				<canvas bind:this={qrCanvas}></canvas>
				{#if chunks.length > 0}
					{@const unreceivedChunks = getUnreceivedChunks()}
					<div class="chunk-info">
						{#if unreceivedChunks.length === 0}
							🎉 All chunks received! Waiting for completion...
						{:else}
							Showing missing chunks ({unreceivedChunks.length}/{chunks.length} remaining)
						{/if}
					</div>
					{#if receivedChunksForDesktop.size > 0}
						<div class="progress-info">
							<small
								>Mobile received: {Array.from(receivedChunksForDesktop)
									.sort((a, b) => a - b)
									.map((i) => i + 1)
									.join(', ')}</small
							>
						</div>
					{/if}
					<div class="rotation-indicator">
						<div class="corner-indicators">
							<div class="corner corner-tl"></div>
							<div class="corner corner-tr"></div>
							<div class="corner corner-bl"></div>
							<div class="corner corner-br"></div>
						</div>
					</div>
				{:else}
					<div class="chunk-info">Preparing QR codes...</div>
				{/if}
			</div>

			{#if chunks.length > 0}
				<div class="controls">
					<button on:click={startQRDisplay} disabled={!!displayTimer}>▶️ Resume</button>
					<button on:click={stopQRDisplay} disabled={!displayTimer}>⏸️ Pause</button>
					<button on:click={resetTransfer} class="reset-transfer-btn">🔄 Reset & Reconfigure</button>
				</div>

				<div class="completion-scanning">
					<h4>Waiting for Mobile Completion</h4>
					<p>Polling handshake every 3 seconds for mobile completion confirmation.</p>

					{#if !pollingActive}
						<div class="polling-stopped">
							<p class="status-text">⏸️ Handshake polling stopped</p>
							<button on:click={startCompletionPolling} class="restart-polling-btn"> 🔄 Restart Polling </button>
						</div>
					{:else}
						<div class="polling-active">
							<p class="status-text">🔄 Actively polling handshake for completion...</p>
							<p><small>Session ID: {completionSessionId}</small></p>
							<button on:click={stopCompletionPolling} class="stop-polling-btn"> ⏹️ Stop Polling </button>
						</div>
					{/if}
				</div>

				<div class="transfer-instructions">
					<h4>Instructions:</h4>
					<ol>
						<li>Open your mobile device's camera or QR scanner app</li>
						<li>Point the camera at the QR codes above</li>
						<li>The codes will cycle automatically every {displayInterval}ms</li>
						<li>Scan all {chunks.length} chunks to reconstruct the key</li>
						<li>Mobile will send handshake notification when complete</li>
						<li>Desktop will automatically detect completion via handshake polling</li>
					</ol>
				</div>
			{/if}
		{:else}
			<!-- DEBUG: transferComplete = {transferComplete} -->
			<div class="desktop-success">
				<h4>🎉 Transfer Complete!</h4>
				<p>The mobile device has successfully received and reconstructed the MPC key via handshake.</p>
				<div class="transfer-summary">
					<p><strong>Key length:</strong> {keyData.length} characters</p>
					<p><strong>Chunks sent:</strong> {chunks.length}</p>
					<p><strong>Handshake confirmed:</strong> ✅</p>
					<p><strong>Session ID:</strong> {completionSessionId}</p>
				</div>
				<button on:click={resetTransfer} class="restart-btn"> 🔄 Start New Transfer </button>
			</div>
		{/if}
	</div>
{:else}
	<div class="mobile-bridge">
		<h3>Import MPC Key from Desktop</h3>

		{#if !transferStarted}
			<div class="start-section">
				<button on:click={startTransfer} class="start-transfer-btn"> 🚀 Start Mobile Scanner </button>
				<p>Ready to scan QR codes from desktop</p>
			</div>
		{:else}
			{#if errorMessage}
				<div class="error-container">
					<p class="error-message">❌ {errorMessage}</p>
					<div class="error-actions">
						<button on:click={resetTransfer} class="retry-btn">Reset & Try Again</button>
						{#if errorMessage.includes('Video element not ready')}
							<button
								on:click={() => {
									errorMessage = '';
									setTimeout(startScanning, 200);
								}}
								class="retry-btn"
							>
								⏱️ Retry with Delay
							</button>
						{/if}
					</div>
				</div>
			{/if}

			{#if !scanning}
				<div class="scan-controls">
					<button on:click={startScanning} class="start-scan-btn" disabled={!!errorMessage && !errorMessage.includes('Video element not ready')}> 🎥 Start Camera Scan </button>
					{#if receivedChunks.size > 0}
						<button on:click={resetTransfer} class="reset-btn"> 🔄 Reset </button>
					{/if}
					<button on:click={resetTransfer} class="stop-transfer-btn"> ⏹️ Stop Transfer </button>
				</div>
			{/if}

			<!-- Video element always rendered but hidden when not scanning -->
			<div class="camera-container" class:hidden={!scanning}>
				<video bind:this={videoElement} autoplay muted playsinline disablePictureInPicture></video>

				{#if scanFeedback}
					<div class="scan-feedback">
						{scanFeedback}
					</div>
				{/if}
			</div>

			{#if scanning}
				<button on:click={stopScanning} class="stop-scan-btn"> ⏹️ Stop Scanning </button>
			{/if}

			{#if progress > 0}
				<div class="progress-container">
					<div class="progress-bar">
						<div class="progress-fill" style="width: {progress}%"></div>
					</div>
					<p>Progress: {Math.round(progress)}% ({receivedChunks.size}/{totalChunks} chunks received)</p>

					{#if successfulScansCount > 0 || failedScansCount > 0}
						<div class="scan-stats">
							<small>
								Scan Performance: {scanSuccessRate.toFixed(0)}% success rate ({successfulScansCount} successful / {successfulScansCount + failedScansCount} total scans)
							</small>
						</div>
					{/if}

					{#if receivedChunks.size > 0}
						<div class="received-chunks">
							<small
								>Received chunks:
								{Array.from(receivedChunks.keys())
									.sort((a, b) => a - b)
									.map((i) => i + 1)
									.join(', ')}
							</small>
						</div>
					{/if}
				</div>
			{/if}

			{#if reconstructedKey}
				<div class="success-container">
					<h4>✅ Key Successfully Imported!</h4>
					<p>Key length: {reconstructedKey.length} characters</p>
					<button on:click={() => navigator.clipboard?.writeText(reconstructedKey)} class="copy-btn"> 📋 Copy Key to Clipboard </button>

					{#if transferComplete}
						<div class="completion-notification">
							<h4>📡 Handshake Sent!</h4>
							<p>Desktop has been notified of successful transfer via handshake.</p>
							<p><small>Session ID: {completionSessionId}</small></p>
						</div>
					{/if}

					<button on:click={resetTransfer} class="restart-btn"> 🔄 Start New Transfer </button>
				</div>
			{/if}

			<div class="scanning-tips">
				<h4>Scanning Tips:</h4>
				<ul>
					<li>Hold your device steady</li>
					<li>Ensure good lighting</li>
					<li>Position QR codes within the camera frame</li>
					<li>Wait for all chunks to be scanned</li>
				</ul>
			</div>
		{/if}
	</div>
{/if}

<style>
	.desktop-bridge,
	.mobile-bridge {
		padding: 20px;
		border: 1px solid #ddd;
		border-radius: 8px;
		max-width: 500px;
		margin: 0 auto;
		font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
		background: #ffffff;
	}

	.desktop-success {
		background: #d4edda;
		border: 2px solid #28a745;
		border-radius: 8px;
		padding: 20px;
		margin: 20px 0;
		text-align: center;
		animation: fadeIn 0.5s ease-in;
	}

	.desktop-success h4 {
		margin: 0 0 15px 0;
		color: #155724;
		font-size: 18px;
	}

	.transfer-summary {
		background: rgba(255, 255, 255, 0.8);
		border-radius: 6px;
		padding: 15px;
		margin: 15px 0;
		text-align: left;
	}

	.transfer-summary p {
		margin: 8px 0;
		font-size: 14px;
		color: #333;
	}

	.restart-btn {
		background: #28a745;
		color: white;
		border: 1px solid #28a745;
		padding: 10px 20px;
		border-radius: 6px;
		font-size: 16px;
		cursor: pointer;
		margin-top: 15px;
		transition: background-color 0.2s;
	}

	.restart-btn:hover {
		background: #218838;
		border-color: #218838;
	}

	@keyframes fadeIn {
		from {
			opacity: 0;
			transform: translateY(-10px);
		}
		to {
			opacity: 1;
			transform: translateY(0);
		}
	}

	.configuration-section {
		background: #f8f9fa;
		border-radius: 6px;
		padding: 15px;
		margin-bottom: 20px;
		border: 1px solid #e9ecef;
	}

	.configuration-section h4 {
		margin: 0 0 15px 0;
		color: #007bff;
		font-size: 16px;
	}

	.config-controls {
		display: grid;
		grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
		gap: 15px;
	}

	.config-group {
		display: flex;
		flex-direction: column;
		gap: 5px;
	}

	.config-group label {
		font-weight: 500;
		color: #333;
		font-size: 14px;
	}

	.config-group input {
		padding: 8px 12px;
		border: 1px solid #ddd;
		border-radius: 4px;
		font-size: 14px;
		background: #ffffff;
	}

	.config-group input:disabled {
		background: #f5f5f5;
		cursor: not-allowed;
	}

	.config-group small {
		color: #666;
		font-size: 12px;
	}

	.config-group input[type='checkbox'] {
		width: auto;
		margin-right: 8px;
	}

	.scan-stats {
		margin: 8px 0;
		padding: 6px 10px;
		background: #e3f2fd;
		border-radius: 4px;
		border: 1px solid #bbdefb;
	}

	.scan-stats small {
		color: #1565c0;
		font-weight: 500;
	}

	.start-section {
		text-align: center;
		margin: 20px 0;
		padding: 20px;
		background: #f8f9fa;
		border-radius: 6px;
		border: 1px solid #e9ecef;
	}

	.start-transfer-btn {
		padding: 12px 24px;
		border: none;
		border-radius: 6px;
		font-size: 16px;
		font-weight: 500;
		cursor: pointer;
		background: #007bff;
		color: white;
		transition: background-color 0.2s;
	}

	.start-transfer-btn:hover:not(:disabled) {
		background: #0056b3;
	}

	.start-transfer-btn:disabled {
		background: #6c757d;
		cursor: not-allowed;
	}

	.qr-container {
		text-align: center;
		margin: 20px 0;
		position: relative;
	}

	.qr-container canvas {
		border: 1px solid #ddd;
		border-radius: 4px;
		background: white;
		width: 100%;
	}

	.chunk-info {
		margin-top: 10px;
		font-size: 14px;
		color: #666;
	}

	.progress-info {
		margin: 8px 0;
		padding: 6px 10px;
		background: #e8f5e8;
		border-radius: 4px;
		border: 1px solid #c3e6cb;
		max-width: 400px;
		margin: 8px auto;
	}

	.progress-info small {
		color: #155724;
		font-weight: 500;
		word-break: break-all;
	}

	.controls {
		display: flex;
		gap: 10px;
		justify-content: center;
		margin: 20px 0;
		flex-wrap: wrap;
	}

	.controls button {
		padding: 8px 16px;
		border: 1px solid #ddd;
		border-radius: 4px;
		background: #f8f9fa;
		cursor: pointer;
		font-size: 14px;
		transition: background-color 0.2s;
	}

	.controls button:hover:not(:disabled) {
		background: #e9ecef;
	}

	.controls button:disabled {
		opacity: 0.5;
		cursor: not-allowed;
	}

	.camera-container {
		position: relative;
		margin: 20px auto;
		text-align: center;
		display: inline-block;
		max-width: 400px;
		width: 100%;
	}

	.camera-container.hidden {
		display: none;
	}

	.camera-container video {
		width: 100%;
		height: auto;
		border-radius: 4px;
		border: 1px solid #ddd;
		display: block;
	}

	.scan-feedback {
		position: absolute;
		top: 10px;
		left: 50%;
		transform: translateX(-50%);
		background: rgba(0, 0, 0, 0.8);
		color: white;
		padding: 6px 12px;
		border-radius: 4px;
		font-size: 12px;
		z-index: 10;
	}

	.scan-controls {
		display: flex;
		flex-direction: column;
		gap: 10px;
		margin: 20px 0;
		align-items: center;
	}

	.progress-container {
		margin: 20px 0;
	}

	.progress-bar {
		width: 100%;
		height: 20px;
		background: #f0f0f0;
		border-radius: 10px;
		overflow: hidden;
		border: 1px solid #ddd;
	}

	.progress-fill {
		height: 100%;
		background: #007bff;
		transition: width 0.3s ease;
	}

	.received-chunks {
		margin-top: 10px;
		padding: 8px;
		background: #f8f9fa;
		border-radius: 4px;
		font-size: 12px;
		color: #666;
		border: 1px solid #e9ecef;
	}

	.success-container {
		background: #d4edda;
		border: 1px solid #c3e6cb;
		border-radius: 6px;
		padding: 15px;
		margin-top: 20px;
		text-align: center;
	}

	.error-container {
		background: #f8d7da;
		border: 1px solid #f5c6cb;
		border-radius: 6px;
		padding: 15px;
		margin: 20px 0;
		text-align: center;
	}

	.error-message {
		margin: 0 0 10px 0;
		color: #721c24;
		font-weight: 500;
	}

	.scanning-tips {
		margin-top: 20px;
		padding: 15px;
		background: #fff3cd;
		border-radius: 6px;
		border: 1px solid #ffeaa7;
	}

	.scanning-tips h4 {
		margin: 0 0 10px 0;
		color: #856404;
		font-size: 14px;
	}

	.scanning-tips ul {
		margin: 0;
		padding-left: 20px;
	}

	.scanning-tips li {
		margin-bottom: 5px;
		font-size: 13px;
		color: #333;
	}

	/* Simple button styles */
	button {
		padding: 8px 16px;
		border: 1px solid #ddd;
		border-radius: 4px;
		background: #f8f9fa;
		cursor: pointer;
		font-size: 14px;
		transition: background-color 0.2s;
		margin: 5px;
	}

	button:hover:not(:disabled) {
		background: #e9ecef;
	}

	button:disabled {
		opacity: 0.5;
		cursor: not-allowed;
	}

	/* Primary button style */
	.start-transfer-btn,
	.start-scan-btn {
		background: #007bff;
		color: white;
		border-color: #007bff;
	}

	.start-transfer-btn:hover:not(:disabled),
	.start-scan-btn:hover:not(:disabled) {
		background: #0056b3;
		border-color: #0056b3;
	}

	/* Utility classes */
	.hidden {
		display: none;
	}

	@media (max-width: 600px) {
		.desktop-bridge,
		.mobile-bridge {
			margin: 10px;
			padding: 0;
		}

		.config-controls {
			grid-template-columns: 1fr;
		}

		.controls {
			flex-direction: column;
			align-items: center;
		}
	}

	.camera-container.hidden {
		display: none;
	}
</style>
