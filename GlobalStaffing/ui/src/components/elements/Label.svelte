<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Link url="https://google.com" icon="close-white" iconAlign="right" text="Click here to visit" />
-->

<script lang="ts">
  import {SvgIcon} from '../../services/elements';

  export let text : string = '';
  export let className : string = '';
  export let labelFor : string = '';

</script>

<label class="form-label {className}" for="{labelFor}">{text}</label>