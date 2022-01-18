<script lang="ts">
  import KeypadInput from "./KeypadInput.svelte";

  export let values;
  export let activeIndex;
  export let inCorrect;
  export let correct;

</script>

<ion-row class="ion-justify-content-center">
  {#each values as value, index}
    <KeypadInput correct={correct} inCorrect={inCorrect} isFilled={value !== "" ? true : false} isActive={index === activeIndex} value={value } />
  {/each}
</ion-row>

<style>
</style>