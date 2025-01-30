<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { viewportSize } from '$lib/services/misc/window-stores/viewport';
	import { fly } from 'svelte/transition';
	import { device } from '$lib/services/utilities/general';
	import { SvgIcon } from '$lib/services/elements';
	import { helloBar } from './services';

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
		class:bg-success-text={$helloBar.config.type === 'success'}
		class:bg-warning={$helloBar.config.type === 'warning'}
		class:bg-warning-text={$helloBar.config.type === 'warning'}
		class:bg-danger={$helloBar.config.type === 'error'}
		class:bg-danger-text={$helloBar.config.type === 'error'}
		class:bg-info={$helloBar.config.type === 'info'}
		class:bg-info-text={$helloBar.config.type === 'info'}
	>
		<div class="flow" in:fly={{ x: -$viewportSize.width, duration: $helloBar.config.timeout }} />
		<!-- {#key $helloBar.config.timeout}{/key} -->
		{#key $helloBar.config.title}
			<div class="d-flex w100 ai-c jc-c p-2 mfs85 fs100 text-start {!$device.desktop ? 'gap-1 flex-column pe-5 ps-3' : 'gap-2 '}" in:fly={{ y: -50, duration: 300 }}>
				{#if $helloBar.config.title}
					<span class="bb_hb_title t-6 nowrap lh-sm">{$helloBar.config.title}</span>
				{/if}
				{#if $helloBar.config.message}
					<span class="bb_hb_message t-4 lh-sm word-break text-start">
						{#if $helloBar.config.title && $device.desktop}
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
		height: 45px;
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
	/* 
	.bb_hb_title {
		font-size: 16px;
	}
	.bb_hb_message {
		font-size: 16px;
		text-align: left;
	} */

	@media (max-width: 767px), only screen and (max-width: 991px) and (orientation: landscape) {
		.bb_hb {
			height: 70px;
		}
		.bb_hb_message {
			font-size: 12px;
		}
	}
</style>
