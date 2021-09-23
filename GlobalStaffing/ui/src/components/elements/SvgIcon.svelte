<!--
    BBA Input
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Icon icon="close-white" size="small" />
-->

<script lang="ts">

export let icon : string = '';
export let size : string = 'medium';

//made compatible even if icon name passed with/wihtout .svg
$: icon = icon.replace(/\.svg+$/g, "")

const _source = '/ui/src/content/icons/';

</script>

<style>
  .small {
    width: 15px;
  }

  .medium {
    width: 30px;
  }

  .large {
    width: 45px;
  }
</style>

<object type="image/svg+xml" data="{_source}{icon}.svg" title="icon" class="{size}">
  
</object>