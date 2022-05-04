<script type="ts">
	import { onMount } from 'svelte';
	import Components from '../services/listComponents';
	import { ModalHandler } from '../services/elements';
	import 'external-svg-loader';
	import * as Sentry from '@sentry/browser';
	import { Integrations } from '@sentry/tracing';
	import { isProduction } from '../services/utilities/general';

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

		if (isProduction && !location.hostname.startsWith('www.globaltest') && location.hostname != 'localhost') {
			Sentry.init({
				dsn: 'https://ac5afaa9a46747ba85ccff6011dba6f0@sentry.wphcube.com/18',
				integrations: [new Integrations.BrowserTracing()],
				tracesSampleRate: 1.0,
			});
		}
	});
</script>

{#if firstLoad}
	<ModalHandler bind:open={modalOpen} uniqueID={1} />
{/if}
<svelte:component this={LoadComponent} {...passProps} />
