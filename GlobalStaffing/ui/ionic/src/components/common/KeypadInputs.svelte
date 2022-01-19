<script lang="ts">
  import KeypadInput from "./KeypadInput.svelte";

  export let values;
  export let activeIndex;
  export let inCorrect;
  export let correct;

  let className = '';

  $: {
    className = correct ? 'correct' : inCorrect ? 'inCorrect' : '';
    if (inCorrect) {
      setTimeout(() => {
        className = '';
      }, 1000);
    }
  }
</script>

<ion-row class="justify-content-center {className}">
  {#each values as value, index}
    <KeypadInput correct={correct} inCorrect={inCorrect} isFilled={value !== "" ? true : false} isActive={index === activeIndex} value={value } />
  {/each}
</ion-row>

<style>
</style>