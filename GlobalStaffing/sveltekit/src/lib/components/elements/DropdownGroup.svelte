<!--
    BBA Dropdown
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
-->

<script lang="ts">
  import {setContext} from 'svelte'
  
  export const items: any = [];
  export let sharedItems = undefined;
  export let className : string = "";
  export let sequential = ""; // Set an ID as a string to activate sequential logic
  export let itemsConstructor : string = ""; // adjust keys of response array keys if not matching the element construct

  let ref: HTMLDivElement | null = null;

  if (sharedItems != undefined) {
    if (itemsConstructor != "") {
      setContext("DDGroup-itemsConstructor", itemsConstructor)
    }
    setContext("DDGroup-sharedItems", sharedItems)
  }
  if (sequential != "") {
    setContext("DDGroup-sequential", sequential);
  }

</script>

<div class="bbDDG{className != "" ? " " + className : ""}" bind:this={ref} data-seqID="{sequential}">
  <slot/>
  <!-- {#key test}
  {#if sequential == "" || (sequential != "" && test > 0) }
  {/if}
  {/key} -->
</div>

<svelte:options immutable={false} accessors={true}/>