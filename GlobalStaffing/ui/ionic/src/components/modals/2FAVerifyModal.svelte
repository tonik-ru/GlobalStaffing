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
</script>

<Keypad handleRemove={ handleRemove } handleClick={ handleClick } activeIndex={ activeIndex } amount={ keypadValues.length } correct={ correct } />