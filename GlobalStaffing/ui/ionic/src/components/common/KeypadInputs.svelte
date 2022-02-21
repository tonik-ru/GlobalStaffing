<script lang="ts">
  import {createEventDispatcher} from 'svelte';
  import KeypadInput from "./KeypadInput.svelte";

  export let values;
  export let inCorrect;
  export let correct;
  export let rememberDevice;

  let className = '';

  const dispatch = createEventDispatcher();

  const checkBoxChange = (event) => {
    rememberDevice = event.detail.checked;
  };

  const onSubmit2FA = () => {
    dispatch("onSubmit2FA");
  }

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
    <ion-checkbox checked="{rememberDevice}" on:ionChange="{checkBoxChange}"></ion-checkbox>
    <ion-label>
      Remember this device
    </ion-label>
  </ion-item>
  <ion-button class="submit-btn" on:click="{onSubmit2FA}">Submit</ion-button>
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
    height: 40px;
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