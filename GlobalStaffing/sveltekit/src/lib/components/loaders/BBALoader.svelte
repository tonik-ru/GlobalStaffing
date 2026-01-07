<script context="module" lang="ts">
	import { writable, get } from 'svelte/store';
	import { fade } from 'svelte/transition';
	import { storeUpdate, fetchPendingCount } from '$lib/services/utilities/stores';

	let loaderCount = 0;

	type tLoaderConfig = {
		open: boolean;
		message?: string;
		showMessage?: boolean;
		showReload?: boolean;
		timeout?: number;
		identifier?: string;
	};

	export const bbaLoaderComponent = async (config: tLoaderConfig) => {
		config = await handleOpen(config);
		storeUpdate(bbaLoader, { config });
	};
	let messageTmr: NodeJS.Timeout;
	let reloadTmr: NodeJS.Timeout;
	const handleOpen = async (config: tLoaderConfig) => {
		config.showMessage = false;
		config.showReload = false;
		clearTimeout(messageTmr);
		if (config.open) {
			loaderCount += 1;
		} else {
			loaderCount -= 1;
			clearTimeout(reloadTmr);
		}
		if (loaderCount < 0) loaderCount = 0;
		if (loaderCount > 0) {
			config.open = true;
			messageTmr = setTimeout(async () => {
				config.showMessage = true;
				await storeUpdate(bbaLoader, { config });
			}, 3000);

			reloadTmr = setTimeout(async () => {
				config.showReload = true;
				await storeUpdate(bbaLoader, { config });
			}, 15000);
		} else {
			await new Promise((resolve) => setTimeout(resolve, 100));
			clearTimeout(messageTmr);
			clearTimeout(reloadTmr);
			config.open = false;
		}

		return config;
	};

	export class BBALoader {
		config: tLoaderConfig = {
			open: false,
			message: '',
			timeout: 6000
		};
		open = async (config: tLoaderConfig) => {
			config.open = true;
			config = await handleOpen(config);
			// if (!config.timeout) config.timeout = 6000;
			await storeUpdate(bbaLoader, { config });
		};
	}
	export const bbaLoader = writable(new BBALoader());
</script>

<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { device, isProduction } from '$lib/services/utilities/general';
	import { permissions } from '$lib/services/utilities/permissions';
	import { eTestingLevel } from '$lib/services/misc/types';
	import { page } from '$app/stores';
	import CanvasOrbLoader from './CanvasOrbLoader.svelte';
	import { reducedMotionStore } from '$lib/services/misc/reducedMotion';
	import SpinLoader from './SpinLoader.svelte';
	const dictHelp: any = window['dictHelp'] ?? "Don't worry, this may take a minute.";

	export let forceVisible = false;
	export let preventUserInteraction = true;
</script>

{#if ($bbaLoader.config.open && $fetchPendingCount > 0) || forceVisible}
	<div
		in:fade|global={{ delay: forceVisible ? 0 : 300, duration: 400 }}
		out:fade|global={{ delay: forceVisible ? 0 : 80, duration: 200 }}
		class="loadingAnimation full-height ns flex w-full! items-center justify-center {preventUserInteraction ? '' : 'ni'}"
	>
		<div class="canvasOrbLoader">
			{#if $reducedMotionStore}
				<SpinLoader size={60} />
			{:else}
				<CanvasOrbLoader size={100} />
			{/if}
		</div>
		{#if $bbaLoader.config.showMessage && !forceVisible}
			<span class="message" in:fade|global={{ delay: 800, duration: 300 }}>
				{dictHelp.hdontworryminute}
			</span>
		{/if}
		{#if !isProduction || ($page.url.hostname.includes('stage') && ($permissions.testingLevel === eTestingLevel.Beta || $permissions.testingLevel === eTestingLevel.Alpha) && !forceVisible)}
			<span class="beta-message fs80 db fixed top-0 left-0 mt-2 bg-white p-3">Staging identifier: {$bbaLoader.config.identifier ?? 'General'} Pending Count: {$fetchPendingCount}</span>
		{/if}
	</div>
{/if}

<style>
	.loadingAnimation {
		width: 100%;
		height: 100%;
		position: fixed;
		top: 0;
		left: 0;
		z-index: 9999;
		background: rgba(116, 118, 127, 0.1);
		background-position: center center;
	}
	.message {
		content: attr(data-text);
		font-size: 12px;
		line-height: 17px;
		color: #4d4d4dab;
		position: fixed;
		top: calc(50% + 60px);
		left: calc(50% - 75px);
		width: 150px;
		text-align: center;
		display: block;
		font-weight: 600;
		text-shadow: 0px 3px 23px rgba(12, 25, 68, 0.4);
	}
	:global(html[data-theme='dark']) .message {
		color: #ffffff7d;
	}
</style>
