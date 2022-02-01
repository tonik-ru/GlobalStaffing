<script>
  import {createEventDispatcher} from 'svelte';

  import Keypad from '../common/Keypad.svelte';
  import KeypadInputs from '../common/KeypadInputs.svelte';

  export let user2FACode;
  export let rememberDevice;

  const dispatch = createEventDispatcher();

  let keypadValues = ['', '', '', '', '', ''];
  let activeIndex = 0;
  let inCorrect = false;
  let correct = false;

  const handleRemove = () => {
    activeIndex > 0 && activeIndex--;
    keypadValues[activeIndex] = '';
    inCorrect = false;
    correct = false;
  }

  const handleClick = (index, value) => {
    if (value === -1) {
      activeIndex = 0;
      inCorrect = false;
      correct = false;
      for(let i = 0; i < keypadValues.length; i++) {
        keypadValues[i] = '';
      }
    } else {
      activeIndex = index + 1;
      keypadValues[index] = value;

      // if (activeIndex === keypadValues.length) {}
    }
  }

  const closeModal = () => {
    dispatch("userLogoff");
  }

  const submit2FA = () => {
    dispatch("submit2FA");
  }

  $: user2FACode = keypadValues.join("");

</script>

<div class="two-factor-verify-modal">
  <ion-button class="close-btn" on:click="{closeModal}">
    <ion-icon slot="icon-only" name="close"></ion-icon>
  </ion-button>
  <KeypadInputs inCorrect={inCorrect} correct={correct} values={keypadValues} bind:rememberDevice={rememberDevice} on:onSubmit2FA={submit2FA} />
  <Keypad handleRemove={handleRemove} handleClick={handleClick} activeIndex={activeIndex} amount={keypadValues.length} correct={correct} />
</div>

<style>
  .two-factor-verify-modal {
    display: flex;
    flex-direction: column;
    position: absolute;
    top: 0;
    left: 0;
    right: 0;
    bottom: 0;
    background: rgba(0, 0, 0, 1);
  }
  .close-btn {
    position: absolute;
    --background: none;
    --box-shadow: none;
  }
  .submit-btn {
    
  }
  ion-icon {
    color: white;
  }
</style>