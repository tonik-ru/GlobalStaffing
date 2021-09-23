<!--
    BBA SvgIcon
    Developer: Kawsar Ahmed
    Example of use:
        <Icon icon="close-white" size="small" />
-->

<script lang="ts">

export let icon : string = '';
export let size : string = 'medium';

//made compatible even if icon name passed with/wihtout .svg extension
$: icon = icon.replace(/\.svg+$/g, "")

const _source = '/ui/src/content/icons/';

</script>

<style>
  .small {
    width: 1vw;
  }

  .medium {
    width: 2vw;
  }

  .large {
    width: 3vw;
  }
</style>

<object type="image/svg+xml" data="{_source}{icon}.svg" title="icon" class="{size}">
  
</object>