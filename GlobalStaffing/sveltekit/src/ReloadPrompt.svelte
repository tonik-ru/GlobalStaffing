<script context="module" lang="ts">
	// Fetch the latest Service Worker registration
	export const getReg = async () => {
		console.log('getReg: Fetching service worker registrations');
		const registrations = await navigator.serviceWorker.getRegistrations();
		const _registration: ServiceWorkerRegistration = registrations.length ? registrations[registrations.length - 1] : ({} as ServiceWorkerRegistration);
		console.log('getReg: Retrieved registration:', _registration);
		return _registration;
	};

	// Get version from a service worker via message passing
	export const getSwVersion = (sw: ServiceWorker): Promise<string | null> => {
		return new Promise((resolve) => {
			const timeout = setTimeout(() => resolve(null), 2000);
			const handler = (event: MessageEvent) => {
				if (event.data.type === 'VERSION_INFO') {
					clearTimeout(timeout);
					navigator.serviceWorker.removeEventListener('message', handler);
					resolve(event.data.version);
				}
			};
			navigator.serviceWorker.addEventListener('message', handler);
			sw.postMessage({ type: 'GET_VERSION' });
		});
	};

	// Check if there's a genuine version mismatch between active and waiting SW
	export const hasGenuineUpdate = async (registration: ServiceWorkerRegistration): Promise<boolean> => {
		if (!registration.waiting) return false;

		const waitingVersion = await getSwVersion(registration.waiting);
		const activeVersion = registration.active ? await getSwVersion(registration.active) : null;

		console.log('hasGenuineUpdate: active =', activeVersion, ', waiting =', waitingVersion);

		// If we can get the waiting version and it differs from active, it's a genuine update
		if (waitingVersion && waitingVersion !== activeVersion) {
			return true;
		}
		return false;
	};

	// Trigger a manual update of the Service Worker if one is waiting
	export const externalUpdatePWA = async () => {
		console.log('externalUpdatePWA: Starting update check');
		const registration: ServiceWorkerRegistration = await getReg();
		let latest = true;

		if (registration && registration.waiting) {
			const isGenuine = await hasGenuineUpdate(registration);
			if (isGenuine) {
				console.log('externalUpdatePWA: Genuine update available, triggering refresh');
				latest = false;
				registration.waiting.postMessage('SKIP_WAITING');
				setTimeout(() => {
					window.location.href = window.location.href;
				}, 500);
			} else {
				console.log('externalUpdatePWA: Waiting SW exists but no version mismatch');
			}
		}

		console.log('externalUpdatePWA: Completed with latest =', latest);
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

	// Trigger update flow for Service Worker
	export const invokeServiceWorkerUpdateFlow = async () => {
		console.log('invokeServiceWorkerUpdateFlow: Starting update flow');
		try {
			const registration = await getReg();
			if (registration && (registration.waiting || registration.active?.state === 'redundant')) {
				console.log('invokeServiceWorkerUpdateFlow: Update available, triggering refresh');
				if (registration.waiting) {
					registration.waiting.postMessage('SKIP_WAITING');
				}
				clearTimeout(invokeTmr);
				invokeTmr = setTimeout(() => {
					storage.setCookie('pwaUpdated', '1', 120);
					window.location.href = window.location.href;
				}, 500);
			} else {
				console.log('invokeServiceWorkerUpdateFlow: No update waiting');
			}
		} catch (error) {
			console.error('Error in update flow:', error);
		}
		showNotification = false;
	};

	let updateDebounceTimer: NodeJS.Timeout;
	let swTmr: NodeJS.Timeout;
	let autoUpdate = false;
	$: appUpdated = false;
	$: showNotification = false;

	// Add debounced update function
	const debouncedUpdate = async () => {
		clearTimeout(updateDebounceTimer);
		updateDebounceTimer = setTimeout(async () => {
			await checkUpdate();
		}, 1000);
	};

	// Update onMount to use debounced update
	onMount(async () => {
		if (isProduction) {
			await new Promise((resolve) => setTimeout(resolve, 5000));
			console.log('check for update');
			appUpdated = storage.getCookie('pwaUpdated') === '1';
			await check();

			clearInterval(swTmr);
			swTmr = setInterval(
				async () => {
					console.log('check for update');
					await debouncedUpdate();
				},
				1000 * 60 * 3
			);
		}
	});

	// Update onDestroy to clear both timers
	onDestroy(() => {
		clearInterval(swTmr);
		clearTimeout(updateDebounceTimer);
	});

	// Check for Service Worker updates
	const checkUpdate = async () => {
		console.log('checkUpdate: Starting update check');
		if ('serviceWorker' in navigator) {
			appUpdated = storage.getCookie('pwaUpdated') === '1';
			if (appUpdated) {
				console.log('checkUpdate: App was just updated, skipping notification');
				return;
			}
			const _registration = await getReg();
			if (_registration && typeof _registration.update === 'function') {
				try {
					await _registration.update();

					if (_registration.waiting) {
						// Compare versions from active vs waiting service workers
						const isGenuine = await hasGenuineUpdate(_registration);
						if (isGenuine) {
							console.log('checkUpdate: Genuine update ready and waiting');
							showNotification = true;
							updateColor = '#f13939';
						} else {
							console.log('checkUpdate: Waiting worker exists but no version mismatch');
						}
					}

					if (_registration.installing) {
						_registration.installing.addEventListener('statechange', async () => {
							if (_registration.waiting && !appUpdated) {
								const isGenuine = await hasGenuineUpdate(_registration);
								if (isGenuine) {
									console.log('checkUpdate: Update now ready and waiting');
									showNotification = true;
									updateColor = '#f13939';
								}
							}
						});
					}
				} catch (error) {
					console.error('Error checking for updates:', error);
				}
			}
		}
	};

	// Monitor and manage Service Worker state changes
	let checkTmr: NodeJS.Timeout;
	let checkTmr2: NodeJS.Timeout;
	const check = async () => {
		console.log('check: Starting service worker check');
		appUpdated = storage.getCookie('pwaUpdated') === '1';
		if ('serviceWorker' in navigator) {
			const _registration = await getReg();
			if (_registration) {
				console.log('check: Registration found, checking for updates');

				// Only show notification if there's a genuine version mismatch
				if ((_registration.installing || _registration.waiting) && !appUpdated) {
					const isGenuine = await hasGenuineUpdate(_registration);
					if (isGenuine) {
						console.log('check: Genuine update available');
						showNotification = true;
						updateColor = '#21da50';
					}
				}

				if (typeof _registration.addEventListener === 'function') {
					_registration.addEventListener('updatefound', () => {
						const newWorker = _registration.installing;
						if (newWorker) {
							newWorker.addEventListener('statechange', async () => {
								// Re-check conditions when state changes
								const updatedAppUpdated = storage.getCookie('pwaUpdated') === '1';
								if (newWorker.state === 'installed' && !updatedAppUpdated) {
									const isGenuine = await hasGenuineUpdate(_registration);
									if (isGenuine) {
										console.log('check: New worker installed, showing notification');
										showNotification = true;
										updateColor = '#f13939';
									}
								}
							});
						}
					});
				}

				let refreshing = false;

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
		<div class="message fs100 lh-1 md:p-0 flex flex-row items-center gap-1 p-2">
			<span class="md:ps-4 flex flex-1 items-center ps-2"
				><span class="block" style="width:5px; height:5px; background:{updateColor}; margin-right:5px; border-radius:25px" /> A new version is available</span
			>
			<span class="lh-1 ms-auto flex items-center">
				<span
					class="t-6 fs110 c-p lh-1 px-1 py-3"
					style="color:#a1c2fa !important;"
					on:click={() => invokeServiceWorkerUpdateFlow()}
					on:keypress={(e) => e.key === 'Enter' && invokeServiceWorkerUpdateFlow()}
					role="button"
					tabindex="0">REFRESH</span
				>
				<span on:click={() => (showNotification = false)} on:keypress={(e) => e.key === 'Enter' && (showNotification = false)} class=" c-p lh-1 p-3" role="button" tabindex="0">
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
		box-shadow: 2px 3px 5px 0 rgba(11, 11, 30, 0.411);
		background-color: rgba(58, 57, 70, 0.827) !important;
		backdrop-filter: blur(10px);
		-webkit-backdrop-filter: blur(10px);
	}

	@media (max-width: 992px) {
		.pwa-toast {
			width: 92%;
			left: 4%;
			right: auto;
			margin: 0;
			top: auto;
			bottom: 15px;
		}
		:global(html.pwa .pwa-toast) {
			bottom: 100px;
		}
	}
</style>
