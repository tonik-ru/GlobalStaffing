<script lang="ts">
	export let className: string = '';
	export let flex: number | string | undefined = undefined;
	export let mode: 'header' | 'footer' | 'content' = 'content';
</script>

<flex-child class="bbFlexChild {className} mode-{mode} flex-shrink-0" {...$$restProps} style={flex ? `flex: ${flex}` : ''}>
	<slot />
</flex-child>

<style>
	:global(.bbFlexChild.mode-content) {
		overflow-y: auto;
		overflow-x: hidden;
		height: 100%;
	}
</style>
