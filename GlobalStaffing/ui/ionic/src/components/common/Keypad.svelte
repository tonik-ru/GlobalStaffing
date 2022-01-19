<script lang="ts">
  import KeypadButton from "./KeypadButton.svelte";

  export let activeIndex;
  export let handleClick;
  export let handleRemove;
  export let amount;
  export let correct;

  const keypadButtons = [
    [
      { value: "1", handleClick: () => handleClick(activeIndex, 1), small: false, remove: false, reset: false },
      { value: "2", handleClick: () => handleClick(activeIndex, 2), small: false, remove: false, reset: false },
      { value: "3", handleClick: () => handleClick(activeIndex, 3), small: false, remove: false, reset: false }
    ],
    [
      { value: "4", handleClick: () => handleClick(activeIndex, 4), small: false, remove: false, reset: false },
      { value: "5", handleClick: () => handleClick(activeIndex, 5), small: false, remove: false, reset: false },
      { value: "6", handleClick: () => handleClick(activeIndex, 6), small: false, remove: false, reset: false }
    ],
    [
      { value: "7", handleClick: () => handleClick(activeIndex, 7), small: false, remove: false, reset: false },
      { value: "8", handleClick: () => handleClick(activeIndex, 8), small: false, remove: false, reset: false },
      { value: "9", handleClick: () => handleClick(activeIndex, 9), small: false, remove: false, reset: false }
    ],
    [
      { value: "", handleClick: () => handleClick(activeIndex, -1), small: true, remove: false, reset: true },
      { value: "0", handleClick: () => handleClick(activeIndex, 2), small: false, remove: false, reset: false },
      { value: "", handleClick: () => handleRemove(), small: true, remove: true }
    ]
  ];

</script>

<div class="keypad">
  {#each keypadButtons as keypadRow}
    <div class="row d-flex justify-content-center">
      <div class="sub-row">
        {#each keypadRow as keypadButton}
          <KeypadButton 
            correct={correct}
            isDisabled={activeIndex === amount}
            value={keypadButton.value} 
            handleClick={keypadButton.handleClick} 
            small={keypadButton.small} 
            remove={keypadButton.remove}
            reset={keypadButton.reset}
          />
        {/each}
      </div>
    </div>
  {/each}
</div>

<style>
  .keypad {
    width: 100%;
    margin-bottom: 20px;
  }
  .sub-row {
    width: fit-content;
  }
</style>
