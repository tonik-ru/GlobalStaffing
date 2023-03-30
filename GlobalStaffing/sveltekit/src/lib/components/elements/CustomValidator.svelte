<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Always place this component right before the element/component you need validated (will select nextSibling for error class)
    Example of use: 
        
-->

<script lang="ts">
  export let required : boolean = true;
  export let selected : boolean = false;
  export let disabled : boolean = false;
</script>

<div
  class="bbCustomValidator"
  class:dn-i={true}
  aria-required={required}
  aria-selected={selected}
  aria-disabled={disabled}
  aria-hidden="true"
>
</div>
