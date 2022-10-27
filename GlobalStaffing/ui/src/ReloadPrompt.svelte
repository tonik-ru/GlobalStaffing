<script context="module">
	export let registeredSWR;
	export let updateSW;
</script>

<script lang="ts">
	import { onDestroy } from 'svelte';
	import { useRegisterSW } from 'virtual:pwa-register/svelte';
	import { SvgIcon } from './services/elements';
	import { LoginInterface } from './components/Login/services';

	let swrInterval = null;

	onDestroy(() => {
		if (swrInterval) {
			clearInterval(swrInterval);
			swrInterval = null;
		}
	});

	const { offlineReady, needRefresh, updateServiceWorker } = useRegisterSW({
		immediate: true,
		onRegistered(swr) {
			registeredSWR = swr;
			console.log(`SW registered: ${swr}`);
			if (swr) {
				swr.update();
				swrInterval = setInterval(() => {
					swr.update();
				}, 1 * 60 * 1000); // 1 minute
			}
		},
		onRegisterError(error) {
			console.log('SW registration error', error);
		},
		onNeedRefresh() {
			if (registeredSWR) {
				registeredSWR.update();
			}
		},
	});
	updateSW = updateServiceWorker;
	const autoUpdateSW = () => {
		console.log('auto update cache');
		updateServiceWorker(true);
		close();
	};

	function close() {
		offlineReady.set(false);
		needRefresh.set(false);
	}

	$: if ($needRefresh || $offlineReady) {
		if (window.location.pathname == '/login' && window.location.search == '') {
			if ($LoginInterface && $LoginInterface.screens?.login && $LoginInterface.states?.login) {
				autoUpdateSW();
			}
		}
	}
</script>

{#key $needRefresh || $offlineReady}
	{#if ($needRefresh || $offlineReady) && window.location.pathname != '/login'}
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
