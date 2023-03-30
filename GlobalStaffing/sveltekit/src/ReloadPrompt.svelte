<script context="module">
	export let registeredSWR;
	export let updateSW;
</script>

<script lang="ts">
	// import { onDestroy } from 'svelte';
	// // import { useRegisterSW } from 'virtual:pwa-register/svelte';
	// import { SvgIcon } from '$lib/services/elements';
	// import { LoginInterface } from '$lib/components/Login/services';
	// import { eSwInstallingState } from '$lib/services/misc/types';

	// let swrInterval: NodeJS.Timer | null = null;
	// let installingWorkerState = eSwInstallingState.initial;

	// onDestroy(() => {
	// 	if (swrInterval) {
	// 		clearInterval(swrInterval);
	// 		swrInterval = null;
	// 	}
	// });

	// const { offlineReady, needRefresh, updateServiceWorker } = useRegisterSW({
	// 	immediate: true,
	// 	onRegistered(swr: ServiceWorkerRegistration | undefined) {
	// 		registeredSWR = swr;
	// 		console.log(`SW registered: ${swr}`);
	// 		if (swr) {
	// 			swr.update();
	// 			swrInterval = setInterval(() => {
	// 				swr.update();
	// 			}, 1 * 60 * 1000); // 1 minute

	// 			swr.addEventListener('updatefound', async () => {
	// 				if (swr.installing) {
	// 					const cacheNames = await caches.keys();
	// 					if (cacheNames.length > 0 && (await isBBABundleCssMissing())) {
	// 						const appStartLoader = document.getElementById('appStartLoader');
	// 						if (!appStartLoader) {
	// 							const div = document.createElement('div');
	// 							div.setAttribute('id', 'appStartLoader');
	// 							div.setAttribute('class', 'loadingAnimation visible');
	// 							document.body.appendChild(div);
	// 						}
	// 					}
	// 					const installingWorker = swr.installing || swr.waiting;
	// 					installingWorker.addEventListener('statechange', () => {
	// 						if (installingWorker.state === eSwInstallingState.activated) {
	// 							document.getElementById('appStartLoader')?.remove();
	// 							installingWorkerState = eSwInstallingState.activated;
	// 						} else if (installingWorker.state === eSwInstallingState.activating) {
	// 							installingWorkerState = eSwInstallingState.activating;
	// 						} else if (installingWorker.state === eSwInstallingState.installed) {
	// 							installingWorkerState = eSwInstallingState.installed;
	// 						} else if (installingWorker.state === eSwInstallingState.installing) {
	// 							installingWorkerState = eSwInstallingState.installing;
	// 						} else if (installingWorker.state === eSwInstallingState.parsed) {
	// 							installingWorkerState = eSwInstallingState.parsed;
	// 						} else if (installingWorker.state === eSwInstallingState.redundant) {
	// 							installingWorkerState = eSwInstallingState.redundant;
	// 						}
	// 					});
	// 				}
	// 			});
	// 		}
	// 	},
	// 	onRegisterError(error: any) {
	// 		console.log('SW registration error', error);
	// 	},
	// 	onNeedRefresh() {}
	// });
	// updateSW = updateServiceWorker;
	// const autoUpdateSW = async () => {
	// 	console.log('auto update cache');
	// 	close();
	// 	await updateServiceWorker(true);
	// 	installingWorkerState = eSwInstallingState.initial;
	// };

	// function close() {
	// 	offlineReady.set(false);
	// 	needRefresh.set(false);
	// }

	// const isBBABundleCssMissing = async () => {
	// 	return new Promise((resolve, reject) => {
	// 		const links = Array.prototype.slice.call(document.getElementsByTagName('link'));
	// 		links.forEach(async (link) => {
	// 			if (link.getAttribute('href').startsWith('/build/bba-bundle') && (link.sheet?.cssRules?.length == undefined || link.sheet?.cssRules?.length == 0)) {
	// 				resolve(true);
	// 			}
	// 		});
	// 		resolve(false);
	// 	});
	// };

	// const refresh = async () => {
	// 	if (
	// 		($needRefresh || $offlineReady) &&
	// 		(installingWorkerState === eSwInstallingState.initial || installingWorkerState === eSwInstallingState.installed || installingWorkerState === eSwInstallingState.activated)
	// 	) {
	// 		if (window.location.pathname != '/login') {
	// 			if (await isBBABundleCssMissing()) {
	// 				let cacheNames = await caches.keys();
	// 				if (cacheNames.length > 1) {
	// 					cacheNames.sort((cacheNameA, cacheNameB) => {
	// 						const versionA = Number(cacheNameA.split('-')[0]);
	// 						const versionB = Number(cacheNameB.split('-')[0]);

	// 						return versionB - versionA;
	// 					});
	// 					cacheNames = cacheNames.slice(1);
	// 					cacheNames.forEach(async (cacheName) => {
	// 						await caches.delete(cacheName);
	// 					});
	// 				}
	// 				window.location.reload();
	// 			}
	// 		} else if (window.location.pathname == '/login' && window.location.search == '' && $LoginInterface && $LoginInterface.screens?.login && $LoginInterface.states?.login) {
	// 			await autoUpdateSW();
	// 		}
	// 	}
	// };

	// $: if ($needRefresh || $offlineReady || installingWorkerState) {
	// 	refresh();
	// }
</script>

<!-- {#if $needRefresh && window.location.pathname != '/login'}
	<div class="pwa-toast" role="alert">
		<div class="message fs100 d-flex flex-row gap-3 ai-c lh-1">
			<span class="">A new version is available</span>
			<span class="t-6 fs110 c-p lh-1" style="color:#a1c2fa !important;" on:click={() => autoUpdateSW()}>REFRESH</span>
			<span on:click={close} class="ms-1 c-p lh-1">
				<SvgIcon icon="close" size={12} />
			</span>
		</div>
	</div>
{/if} -->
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
