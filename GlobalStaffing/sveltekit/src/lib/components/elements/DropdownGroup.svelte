<svelte:options immutable={false} accessors={true} />

<!--
    BBA Dropdown
    Developer: Nejc 
    Example of use:
-->

<script lang="ts">
	import { setContext } from 'svelte';

	export let ID:string ;
	export const items: any = [];
	export let sharedItems: any = undefined;
	export let className: string = '';
	export let sequential = ''; // Set an ID as a string to activate sequential logic
	export let itemsConstructor: string = ''; // adjust keys of response array keys if not matching the element construct

	let ref: HTMLDivElement | null = null;

	if (sharedItems != undefined) {
		if (itemsConstructor != '') {
			setContext('DDGroup-itemsConstructor', {ID: ID, itemsConstructor: itemsConstructor});
		}
		setContext('DDGroup-sharedItems', {ID: ID, sharedItems: sharedItems});
	}
	if (sequential != '') {
		setContext('DDGroup-sequential', {ID: ID, sequential: sequential});
	}
</script>

<div class="bbDDG{className != '' ? ' ' + className : ''}" data-groupID={ID} bind:this={ref} data-seqID={sequential}>
	<slot />
	<!-- {#key test}
  {#if sequential == "" || (sequential != "" && test > 0) }
  {/if}
  {/key} -->
</div>
