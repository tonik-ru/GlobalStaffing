<script lang="ts">
	import { onMount } from 'svelte';
	import { device } from '$lib/services/utilities/general';
	import { viewportSize } from '$lib/services/misc/window-stores/viewport';
	export let className: string = '';
	export let direction: 'row' | 'column' | 'row-reverse' | 'column-reverse' = 'row';
	export let mode: 'app' | 'page' | '' = '';
	export let padding: 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 = 0;
	export let paddingMobile: 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | undefined = undefined;

	let shell: HTMLElement;
	let overflows = false;
	let naturalHeight = 0;

	onMount(() => {
		checkSize();
	});

	const checkSize = () => {
		if (shell) {
			if (!overflows) {
				naturalHeight = shell.scrollHeight;
			}
			overflows = naturalHeight > $viewportSize.height;
		}
	};

	$: if ($viewportSize.height) {
		checkSize();
	}

	$: setPadding = paddingMobile ? `p-${paddingMobile} p-md-${padding}` : `p-${padding}`;
</script>

<flex-parent bind:this={shell} class="bbFlexShell {overflows ? 'shell-overflows' : ''} d-flex {className} flex-{direction} mode-{mode ?? 'default'} {setPadding} mhviewport" {...$$restProps}>
	<slot />
</flex-parent>

<style>
	:global(.bbFlexShell.mode-app) {
		height: 100%;
	}

	.shell-overflows {
		max-height: 100vh;
		max-height: 100dvh;
		max-height: calc(var(--app-height) * 100);
	}

	@media (max-width: 991px) {
		:global(.bbFlexShell.mode-app) {
			overflow: hidden;
			width: 100%;
		}
	}
</style>
