<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Link url="https://google.com" icon="close-white" iconAlign="right" text="Click here to visit" />
-->

<script lang="ts">

  export let title="";
  export let className = "";
  export let onClick: any = [];
</script>

<div class="bbTicket bg-white b-r p-3 ss w100 {className}" {...$$restProps} on:click|preventDefault={onClick}>
    <div class="bbTC">
        {#if title != ""}
        <span class="fs120 t-6 db">{title}</span>
        {/if}
        <slot/>
    </div>
</div>

<style>
    .bbTicket {box-shadow: var(--shadow-ticket); border:2px solid transparent; cursor: pointer;}
    .bbTicket:hover {border-color: var(--ticket-border-hover);}
</style>
