<script lang="ts">

  export let small;
  export let value;
  export let remove;
  export let reset;
  export let handleClick;
  export let isDisabled = false;
  export let correct;
</script>

<ion-button 
  class="keypad-button {small && 'small'}"
  disabled={(!small || correct) && isDisabled}
  on:click="{handleClick}"
>
  {#if remove}
    <ion-icon name="backspace-outline"></ion-icon>
  {:else if reset}
    <ion-icon name="refresh-outline"></ion-icon>
  {:else}
    {value}
  {/if}
</ion-button>

<style>
  .keypad-button {
    width: 100px;
    height: 50px;
    --background: none;
    --box-shadow: none;
    --padding-start: 0;
    --padding-end: 0;
    --padding-top: 0;
    --padding-bottom: 0;
    color: white;
    font-size: 2rem;
    font-weight: 700;
    outline: none;
    border: none;
  }

  .small {
    font-size: 1.4rem;
  }
</style>