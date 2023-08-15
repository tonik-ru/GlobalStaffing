<script context="module" lang="ts">
	import { writable } from 'svelte/store';
	import { fly } from 'svelte/transition';
	import { storeUpdate } from '$lib/services/utilities/stores';
	import { hover, device } from '$lib/services/utilities/general';
	import { SvgIcon } from '$lib/services/elements';

	type tHBConfig = {
		open: boolean;
		title?: string;
		message?: string;
		sub?: string;
		type: 'info' | 'warning' | 'error' | 'success';
		timeout?: number;
	};

	let hbTimer: NodeJS.Timeout;

	export class HelloBar {
		config: tHBConfig = {
			open: false,
			title: '',
			message: '',
			sub: '',
			type: 'success',
			timeout: 6000
		};

		tmr: NodeJS.Timeout | undefined;
		preventResetRequested = false;

		open = async (config: tHBConfig) => {
			config.open = true;
			if (!config.timeout) config.timeout = 6000;
			storeUpdate(helloBar, { config });
			if (!this.preventResetRequested) {
				await this.reset(config.timeout);
			}
		};

		preventReset = async () => {
			clearTimeout(hbTimer);
			this.preventResetRequested = true;
		};

		reset = async (timeout: number) => {
			clearTimeout(hbTimer);
			hbTimer = setTimeout(async () => {
				console.log(timeout);
				storeUpdate(helloBar, new HelloBar());
				this.preventResetRequested = false;
			}, timeout);
		};
	}
	export const helloBar = writable(new HelloBar());
</script>

<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { viewportSize } from '$lib/services/misc/window-stores/viewport';

	let ref;

	const keepOpen = (open) => {
		if (open) {
			$helloBar.preventReset();
		} else {
			$helloBar.reset(0);
		}
	};
</script>

{#if $helloBar.config.open}
	<div
		bind:this={ref}
		transition:fly={{ y: 55, duration: 200 }}
		class="bb_hb w100 p-f d-flex"
		class:bg-success={$helloBar.config.type === 'success'}
		class:bg-danger={$helloBar.config.type === 'error'}
	>
		{#key $helloBar.config.timeout}
			<div
				class="flow"
				in:fly={{ x: -$viewportSize.width, duration: $helloBar.config.timeout, easing: undefined }}
			/>
		{/key}
		{#key $helloBar.config.title}
			<div
				class="d-flex w100 ai-c jc-c p-2 {$device.mobile ? 'gap-1 flex-column' : 'gap-2 '}"
				in:fly={{ y: -50, duration: 300 }}
			>
				{#if $helloBar.config.title}
					<span
						class="bb_hb_title t-6 nowrap lh-1"
						class:text-white={$helloBar.config.type !== 'info'}>{$helloBar.config.title}</span
					>
				{/if}
				{#if $helloBar.config.message}
					<span
						class="bb_hb_message t-4 lh-1"
						class:text-white={$helloBar.config.type !== 'info'}
						class:text-center={$device.mobile}
					>
						{#if $helloBar.config.title && !$device.mobile}
							–
						{/if}
						{$helloBar.config.message}
					</span>
				{/if}
			</div>
		{/key}

		<span class="p-a p-3 l-r c-p" on:click={() => keepOpen(false)}>
			<SvgIcon icon="close" className="bg-success-text" size={18} />
		</span>
	</div>
{/if}

<style>
	.bb_hb {
		height: 55px;
		bottom: 0;
		left: 0;
		z-index: 10001;
	}
	.flow {
		width: 100%;
		height: 5px;
		background: rgba(255, 255, 255, 0.5);
		position: absolute;
		top: 0;
		left: 0;
		z-index: 2;
	}

	.bb_hb_title {
		font-size: 16px;
	}
	.bb_hb_message {
		font-size: 16px;
	}

	@media (max-width: 767px) {
		.bb_hb {
			height: 70px;
		}
		.bb_hb_message {
			font-size: 12px;
		}
	}
</style>
