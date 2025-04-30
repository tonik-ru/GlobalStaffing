<script lang="ts">
	import { onMount } from 'svelte';
	import { device } from '$lib/services/utilities/general';
	import { viewportSize } from '$lib/services/misc/window-stores/viewport';
	export let className: string = '';
	export let direction: 'row' | 'column' | 'row-reverse' | 'column-reverse' = 'column';
	export let mode: 'app' | 'app-page' | 'page' | '' = '';
	export let padding: 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 = 0;
	export let paddingMobile: 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | undefined = undefined;

	let shell: HTMLElement;
	let overflows = false;
	let naturalHeight = 0;
	let parentHeight = 0;

	onMount(() => {
		checkSize();
		if (mode === 'app-page' && shell) {
			const resizeObserver = new ResizeObserver((entries) => {
				const parent = shell.parentElement;
				if (parent) {
					parentHeight = parent.clientHeight;
				}
			});
			const parent = shell.parentElement;
			if (parent) {
				resizeObserver.observe(parent);
				parentHeight = parent.clientHeight;
			}
			return () => resizeObserver.disconnect();
		}
	});

	const checkSize = () => {
		if (shell) {
			if (!overflows) {
				naturalHeight = shell.scrollHeight;
			}
			if (mode === 'app') {
				overflows = naturalHeight > $viewportSize.height;
			}
		}
	};

	$: if ($viewportSize.height) {
		checkSize();
	}

	$: setPadding = paddingMobile ? `p-${paddingMobile} p-md-${padding}` : `p-${padding}`;
</script>

<flex-parent
	bind:this={shell}
	class:shell-overflows={overflows && mode === 'app'}
	class:page-overflows={overflows && mode === 'app-page'}
	class="bbFlexShell d-flex {className} flex-{direction} mode-{mode ?? 'default'} {setPadding} {mode === 'app' ? 'mhviewport' : ''} "
	style={mode === 'app-page' ? `height: ${parentHeight}px;` : ''}
	{...$$restProps}
>
	<slot />
</flex-parent>

<style>
	:global(.bbFlexShell.mode-app, .bbFlexShell.mode-app-page) {
		height: 100%;
	}

	:global(.bbFlexShell.mode-app-page) {
		width: 100%;
		overflow: auto;
	}

	.shell-overflows {
		max-height: 100vh;
		max-height: 100dvh;
		max-height: calc(var(--app-height) * 100);
	}
	.page-overflows {
		height: 100%;
	}

	@media (max-width: 992px) {
		:global(.bbFlexShell.mode-app, .bbFlexShell.mode-app-page) {
			overflow: hidden;
			width: 100%;
		}
	}
</style>
