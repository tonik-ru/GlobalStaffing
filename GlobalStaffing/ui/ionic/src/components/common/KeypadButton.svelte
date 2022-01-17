<script lang="ts">

  export let small;
  export let value;
  export let remove;
  export let handleClick;
  export let isDisabled = false;
  export let correct;
</script>

<ion-col col-4>
  <ion-button 
    class="keypadButton {small && 'smallKeypadButton'}"
    disabled={(!small || correct) && isDisabled}
    on:click="{handleClick}"
  >
    {#if remove}
      <ion-icon name="backspace-outline"></ion-icon>
    {:else}
      {value}
    {/if}
  </ion-button>
</ion-col>

<style>
  ion-col {
    display: flex;
    align-items: center;
    justify-content: center;
  }

  .keypadButton {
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

  .smallKeypadButton {
    font-size: 1.4rem;
  }
</style>