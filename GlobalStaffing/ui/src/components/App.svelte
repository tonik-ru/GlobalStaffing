<script type="ts">
	import { onMount } from 'svelte';
	import Components from '../services/listComponents';
	import { ModalHandler } from '../services/elements';
	import 'external-svg-loader';
	import * as Sentry from '@sentry/browser';
	import { Integrations } from '@sentry/tracing';
	import { isProduction } from '../services/utilities/general';
	import Storage from '../services/utilities/storage';
	import { accountInformation } from '../services/utilities/stores';

	const storage = new Storage();

	export let component = '';

	let LoadComponent: any;
	let passProps = $$props;
	let componentName = '';
	let firstLoad = passProps.firstLoad ? passProps.firstLoad : false;
	let modalOpen = false;

	onMount(async () => {
		const res = await Components.Get(component);
		LoadComponent = res.load;
		componentName = res.name;

		let dark = storage.getCookie('dark');
		let html = document.getElementsByTagName('html')[0];
		if (html) {
			html.setAttribute('data-theme', dark === 'true' ? 'dark' : 'light');
		}

		if (isProduction && firstLoad) {
			Sentry.init({
				dsn: 'https://ac5afaa9a46747ba85ccff6011dba6f0@sentry.wphcube.com/18',
				integrations: [new Integrations.BrowserTracing()],
				tracesSampleRate: 1.0,
			});
			if (Sentry && $accountInformation && $accountInformation.uid) {
				Sentry.setTag('uid', $accountInformation.uid);
				Sentry.setTag('uname', $accountInformation.firstName);
				Sentry.setTag('cid', $accountInformation.cid);
				Sentry.setTag('cname', $accountInformation.customerName);
			}
		}
	});
	// Temp fix untill implemented in Router
	$: {
		if (!window.location.href.includes('/settings')) {
			storage.deleteCookie('settingsActiveTab');
		}
	}
</script>

{#if firstLoad}
	<ModalHandler bind:open={modalOpen} uniqueID={1} />
{/if}
<svelte:component this={LoadComponent} {...passProps} />
