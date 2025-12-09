<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { viewportSize } from '$lib/services/misc/window-stores/viewport';
	import { fly } from 'svelte/transition';
	import { device } from '$lib/services/utilities/general';
	import { SvgIcon } from '$lib/services/elements';
	import { helloBar, HelloBar } from './services';

	let ref;
	const _HelloBar = new HelloBar();
	const keepOpen = (open) => {
		if (open) {
			_HelloBar.preventReset();
		} else {
			_HelloBar.reset(0);
		}
	};

	// $helloBar.config.open = true;
	// $helloBar.config.type = 'success';
	// $helloBar.config.title = 'Test Title';
	// $helloBar.config.message = 'This is a success message';
</script>

{#if $helloBar.config.open}
	<div
		bind:this={ref}
		transition:fly={{ y: 55, duration: 200 }}
		class="bb_hb w100 position-fixed d-flex justify-content-center"
		class:bg-success={$helloBar.config.type === 'success'}
		class:bg-success-text={$helloBar.config.type === 'success'}
		class:bg-warning={$helloBar.config.type === 'warning'}
		class:bg-warning-text={$helloBar.config.type === 'warning'}
		class:bg-danger={$helloBar.config.type === 'error'}
		class:bg-danger-text={$helloBar.config.type === 'error'}
		class:bg-blur={$helloBar.config.type === 'info'}
		class:text-default={$helloBar.config.type === 'info'}
	>
		<div class="flow" in:fly={{ x: -$viewportSize.width, duration: $helloBar.config.timeout }} />
		<!-- {#key $helloBar.config.timeout}{/key} -->

		<div
			id="bbHBContent"
			class="d-flex w100 ai-c jc-c p-2 mfs85 fs90 t-5 text-start {!$device.desktop ? 'gap-1 flex-column pe-3 ps-3' : 'gap-2 '}"
			in:fly={{ y: -50, duration: 300 }}
			style={$device.desktop ? '' : 'max-width:95%;'}
		>
			{#if $helloBar.config.title}
				<span class="bb_hb_title nowrap lh-sm t-6">{$helloBar.config.title}</span>
			{/if}
			{#if $helloBar.config.message}
				<span class="bb_hb_message lh-sm word-break text-start">
					{#if $helloBar.config.title && $device.desktop}
						–
					{/if}
					{@html $helloBar.config.message}
				</span>
			{/if}
		</div>

		<span
			class="position-absolute p-3 l-r c-p"
			style="margin-top: -5px;"
			on:click={() => keepOpen(false)}
			on:keyup={(e) => {
				if (e.key === 'Enter' || e.key === ' ') {
					keepOpen(false);
				}
			}}
			role="button"
			tabindex="0"
		>
			<SvgIcon icon="close" className={$helloBar.config.type === 'info' ? 'text-default' : 'bg-success-text'} size={14} />
		</span>
	</div>
{/if}

<style>
	.bb_hb {
		height: 40px;
		bottom: 0;
		left: 0;
		z-index: 10001;
		box-shadow: 0 0 10px 0 rgba(12, 12, 24, 0.05);
	}
	.flow {
		width: 100%;
		height: 3px;
		background: rgba(122, 122, 122, 0.447);
		position: absolute;
		top: 0;
		left: 0;
		z-index: 2;
		border-radius: 100px;
	}
	.bg-blur .flow {
		background: rgba(114, 114, 114, 0.523);
	}
	/* 
	.bb_hb_title {
		font-size: 16px;
	}
	.bb_hb_message {
		font-size: 16px;
		text-align: left;
	} */

	@media (max-width: 992px) {
		.bb_hb {
			height: 70px;
		}
		.bb_hb_message {
			font-size: 12px;
		}
	}
</style>
