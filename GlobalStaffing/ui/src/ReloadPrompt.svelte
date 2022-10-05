<script lang="ts">
	import { onDestroy } from 'svelte';
	import { useRegisterSW } from 'virtual:pwa-register/svelte';
	import { getAllParams } from './services/utilities/urls';
	import { SvgIcon } from './services/elements';

	let swrInterval = null;

	onDestroy(() => {
		if (swrInterval) clearInterval(swrInterval);
	});

	const { offlineReady, needRefresh, updateServiceWorker } = useRegisterSW({
		onRegistered(swr) {
			console.log(`SW registered: ${swr}`);
			if ($needRefresh || $offlineReady) {
				autoUpdateSW();
			}
			if (swr) {
				swrInterval = setInterval(async () => {
					close();
					await swr.update();
					console.log('auto');
				}, 5 * 60 * 1000); // 5 minutes
			}
		},
		onRegisterError(error) {
			console.log('SW registration error', error);
		},
	});

	const autoUpdateSW = async () => {
		console.log('auto update cache');
		close();
		await updateServiceWorker(true);
	};

	function close() {
		offlineReady.set(false);
		needRefresh.set(false);
	}

	$: if ($needRefresh || $offlineReady) {
		if (window.location.pathname == '/login' && window.location.search == '') autoUpdateSW();
	}
</script>

{#key $needRefresh || $offlineReady}
	{#if $needRefresh || $offlineReady}
		<div class="pwa-toast" role="alert">
			<div class="message fs100 d-flex flex-row gap-3 ai-c lh-1">
				<span class="">A new version is available</span>
				<span class="t-6 fs110 c-p lh-1" style="color:#a1c2fa !important;" on:click={() => autoUpdateSW()}>REFRESH</span>
				<span on:click={close} class="ms-1 c-p lh-1">
					<SvgIcon icon="close" size={12} />
				</span>
			</div>
		</div>
	{/if}
{/key}

<style>
	.pwa-toast {
		color: white;
		z-index: 9999;
		position: fixed;
		right: 0;
		bottom: 0;
		margin: 16px;
		padding: 20px;
		border-radius: 4px;
		text-align: left;
		box-shadow: 3px 4px 5px 0 #8885;
		background-color: #404040;
	}
</style>
