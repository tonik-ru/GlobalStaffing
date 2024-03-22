<script context="module" lang="ts">
	export const getReg = async () => {
		const registration = await navigator.serviceWorker.getRegistrations();
		const _registration: ServiceWorkerRegistration = registration.length ? registration[registration.length - 1] : ({} as ServiceWorkerRegistration);
		return _registration;
	};

	export const externalUpdatePWA = async () => {
		const registration: ServiceWorkerRegistration = await getReg();
		let latest = true;
		if (registration && registration.waiting) {
			latest = false;
			registration.waiting.postMessage('SKIP_WAITING');
			setTimeout(() => {
				window.location.href = window.location.href;
			}, 500);
		}
		return latest;
	};
</script>

<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { get } from 'svelte/store';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import { page } from '$app/stores';
	import { LoginInterface } from '$lib/components/Login/services';
	import { eLoginStates } from '$lib/services/misc/types';
	import Storage from '$lib/services/utilities/storage';
	import { isProduction } from '$lib/services/utilities/general';

	const storage = new Storage();
	let invokeTmr: NodeJS.Timeout;
	let updateColor = '#4f98fc';

	export const invokeServiceWorkerUpdateFlow = async () => {
		const registration: ServiceWorkerRegistration = await getReg();
		if (registration && registration.waiting) {
			// let waiting Service Worker know it should became active
			registration.waiting.postMessage('SKIP_WAITING');
			clearTimeout(invokeTmr);
			invokeTmr = setTimeout(() => {
				storage.setCookie('pwaUpdated', '1', 120);
				window.location.href = window.location.href;
			}, 500);
		}
		showNotification = false;
	};

	let swTmr;
	let autoUpdate = false;
	$: appUpdated = false;
	$: showNotification = false;

	onMount(async () => {
		if (isProduction) {
			await new Promise((resolve) => setTimeout(resolve, 5000));
			console.log('check for update');
			appUpdated = storage.getCookie('pwaUpdated') === '1' ? true : false;
			await check();

			clearInterval(swTmr);
			swTmr = setInterval(
				async () => {
					console.log('check for update');
					await checkUpdate();
				},
				1000 * 60 * 3
			);
		}
	});

	onDestroy(() => {
		clearInterval(swTmr);
	});

	const checkUpdate = async () => {
		if ('serviceWorker' in navigator) {
			appUpdated = storage.getCookie('pwaUpdated') === '1' ? true : false;
			const _registration = await getReg();
			if (_registration && typeof _registration.update !== 'undefined') {
				_registration.update();
			}
		}
	};

	let checkTmr: NodeJS.Timeout;
	let checkTmr2: NodeJS.Timeout;
	const check = async () => {
		appUpdated = storage.getCookie('pwaUpdated') === '1' ? true : false;
		if ('serviceWorker' in navigator) {
			const _registration = await getReg();
			if (_registration) {
				// ensure the case when the updatefound event was missed is also handled
				// by re-invoking the prompt when there's a waiting Service Worker
				if (_registration.waiting) {
					showNotification = true;
					updateColor = '#21da50';
				}

				// detect Service Worker update available and wait for it to become installed
				if (_registration && typeof _registration.addEventListener !== 'undefined') {
					_registration.addEventListener('updatefound', () => {
						if (_registration.installing) {
							// wait until the new Service worker is actually installed (ready to take over)
							_registration.installing.addEventListener('statechange', () => {
								if (_registration.waiting) {
									// if there's an existing controller (previous Service Worker), show the prompt
									if (navigator.serviceWorker.controller) {
										showNotification = true;
										updateColor = '#f13939';
									} else {
										// otherwise it's the first install, nothing to do
										console.log('Service Worker initialized for the first time');
									}
								}
							});
						}
					});
				}

				let refreshing = false;

				// detect controller change and refresh the page
				navigator.serviceWorker.addEventListener('controllerchange', () => {
					if (!refreshing) {
						clearTimeout(checkTmr2);
						checkTmr2 = setTimeout(() => {
							window.location.reload();
							refreshing = true;
						}, 10);
					}
				});

				if (showNotification && $page.route.id && $page.route.id.endsWith('/login')) {
					clearTimeout(checkTmr);
					checkTmr = setTimeout(async () => {
						const _LoginInterface = get(LoginInterface);
						if (_LoginInterface && _LoginInterface.screens.login && _LoginInterface.state === eLoginStates.Login && !_LoginInterface.ui.loginAttempted) {
							autoUpdate = true;
						}
						if (autoUpdate) {
							await invokeServiceWorkerUpdateFlow();
						}
					}, 500);
				}
			}
		}
	};
</script>

{#if showNotification && !appUpdated}
	<div class="pwa-toast" role="alert">
		<div class="message fs100 d-flex flex-row gap-1 ai-c lh-1 p-2 p-md-0">
			<span class="ps-2 ps-md-3 flex-1 d-flex ai-c"
				><span class="d-block" style="width:5px; height:5px; background:{updateColor}; margin-right:5px; border-radius:25px" /> A new version is available</span
			>
			<span class="ms-auto d-flex ai-c lh-1">
				<span class="t-6 fs110 c-p lh-1 py-3 px-1" style="color:#a1c2fa !important;" on:click={() => invokeServiceWorkerUpdateFlow()} on:keypress={() => invokeServiceWorkerUpdateFlow()}>REFRESH</span>
				<span on:click={() => (showNotification = false)} on:keypress={() => (showNotification = false)} class=" c-p lh-1 p-3">
					<SvgIcon icon="close" size={12} />
				</span>
			</span>
		</div>
	</div>
{/if}

<style>
	.pwa-toast {
		color: white;
		z-index: 9999;
		position: fixed;
		right: 20px;
		bottom: 0;
		margin: 16px;
		padding: 0px;
		border-radius: 4px;
		text-align: left;
		box-shadow: 3px 4px 5px 0 #8885;
		background-color: #404040;
	}

	@media (max-width: 767px), only screen and (max-width: 991px) and (orientation: landscape) {
		.pwa-toast {
			width: 92%;
			left: 4%;
			right: auto;
			margin: 0;
			top: auto;
			bottom: 15px;
		}
	}
</style>
