<script lang="ts">
  export let value;
  export let inCorrect;
  export let correct;
</script>

<div class="keypad-input {inCorrect && 'inCorrect'} {correct && 'correct'}">
  {value}
</div>

<style>
  .keypad-input {
    display: flex;
    flex-direction: row;
    justify-content: center;
    align-content: center;
    align-items: center;
    width: 30px;
    height: 50px;
    margin-left: 5px;
    margin-right: 5px;
    border-bottom: 2px solid white;
    font-size: 1.5rem;
    color: white;
    transition: 0.2s linear;
  }

  .inCorrect {
    background-color: rgba(251, 26, 26, 0.2);
    color: rgb(218, 67, 67);
    transition: 0.2s linear;
  }

  .correct {
    background-color: rgba(26, 251, 120, 0.2);
    color: rgb(67, 218, 112);
    transition: 0.2s linear;
  }
</style>