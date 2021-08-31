<!--
    BBA Dropdown
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
-->

<script lang="ts">
  import {afterUpdate, setContext} from 'svelte'

  export const items = [];
  export let sharedItems = undefined;
  export let className : string = "";
  export let sequential = ""; // Set an ID as a string to activate sequential logic
  export let itemsConstructor : string = ""; // adjust keys of response array keys if not matching the element construct
  
  let ref = null;
  // let itemTextKey = "text"
  // let itemValueKey = "value";
  
  if (sharedItems != undefined) {
    if (itemsConstructor != "") {
      setContext("DDGroup-itemsConstructor", itemsConstructor)
    }
    setContext("DDGroup-sharedItems", sharedItems)
  }
  if (sequential != "") {
    setContext("DDGroup-sequential", sequential);
  }
  
  // let test = 0;
  // afterUpdate(async () => {
    
  //   test += 1;
    
  // });

</script>

<div class="bbDDG{className != "" ? " " + className : ""}" bind:this={ref} data-seqID="{sequential}">
  <slot/>
  <!-- {#key test}
  {#if sequential == "" || (sequential != "" && test > 0) }
  {/if}
  {/key} -->
</div>

<svelte:options immutable={false} accessors={true}/>