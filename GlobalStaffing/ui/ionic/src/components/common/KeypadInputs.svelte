<script lang="ts">
  import KeypadInput from "./KeypadInput.svelte";

  export let values;
  export let inCorrect;
  export let correct;
  export let checked;

  let className = '';

  const checkBoxChange = (event) => {
    checked = event.detail.checked;
  };

  $: {
    className = correct ? 'correct' : inCorrect ? 'inCorrect' : '';
    if (inCorrect) {
      setTimeout(() => {
        className = '';
      }, 1000);
    }
  }
</script>

<div class="keypad-inputs {className}">
  <!-- svelte-ignore a11y-missing-attribute -->
  <ion-img src="../../../src/assets/imgs/lock.png" />
  <div class="enter-2fa-text">
    Enter 2FA code
  </div>
  <div class="d-flex justify-content-center {className}">
    {#each values as value}
      <KeypadInput correct={correct} inCorrect={inCorrect} value={value } />
    {/each}
  </div>
  <ion-item>
    <ion-checkbox checked="{checked}" on:ionChange="{checkBoxChange}"></ion-checkbox>
    <ion-label>
      Remember this device
    </ion-label>
  </ion-item>
</div>

<style>
  .keypad-inputs {
    flex: 1;
    display: flex;
    flex-direction: column;
    justify-content: center;
    align-items: center;
  }
  .enter-2fa-text {
    font-size: 1rem;
    color: white;
  }
  ion-img {
    width: 40px;
    margin-top: 20px;
    margin-bottom: 20px;
  }
  ion-item {
    margin-top: 20px;
    --background: transparent;
    --inner-border-width: 0;
  }
  ion-checkbox {
    margin-right: 5px;
  }
  ion-label {
    color: white !important;
  }
</style>