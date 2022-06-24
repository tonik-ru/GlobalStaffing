<!--
    BBA Label
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Label text="Label Text" LabelFor="" />
-->

<script lang="ts">
  import {SvgIcon} from '../../services/elements';

  export let text : string = '';
  export let className : string = '';
  export let labelFor : string = '';

</script>

<label class="form-label ns {className}" for="{labelFor}">{text}</label>