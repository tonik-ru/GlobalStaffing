<script>
  import Keypad from '../common/Keypad.svelte';

  let keypadValues = ['', '', '', '', '', ''];
  let activeIndex = 0;
  let incorrect = false;
  let correct = false;

  const handleRemove = () => {
    activeIndex > 0 && activeIndex--;
    keypadValues[activeIndex] = '';
    incorrect = false;
    correct = false;
  }

  const handleClick = (index, value) => {
    activeIndex = index + 1;
    keypadValues[index] = value;
  }

  const closeModal = () => {}
</script>

<ion-content fullscreen>
  <ion-button on:click="{closeModal}">
    <ion-icon slot="icon-only" name="close"></ion-icon>
  </ion-button>
  <Keypad handleRemove={ handleRemove } handleClick={ handleClick } activeIndex={ activeIndex } amount={ keypadValues.length } correct={ correct } />
</ion-content>

<style>
  ion-icon {
    color: white;
  }
  ion-content {
    --background: rgba(0, 0, 0, 0.5);
  }
  ion-button {
    --background: none;
    --box-shadow: none;
  }
</style>