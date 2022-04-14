<script type="ts">
	import { onMount } from 'svelte';
	import Components from '../services/listComponents';
	import { ModalHandler } from '../services/elements';
	import 'external-svg-loader';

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
	});
</script>

{#if firstLoad}
	<ModalHandler bind:open={modalOpen} uniqueID={1} />
{/if}
<svelte:component this={LoadComponent} {...passProps} />
