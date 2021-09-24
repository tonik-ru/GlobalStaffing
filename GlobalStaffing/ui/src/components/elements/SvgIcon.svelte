<!--
    BBA SvgIcon
    Developer: Kawsar Ahmed
    Example of use:
        <Icon icon="close-white" size="md" />
-->

<script lang="ts">

export let icon : string = ''; // icon name from icons folder only. 
export let size : string = ''; // sizes are sm, md, lg
export let iconAlign : string = '' // fro parent component of SvgIcon, like Button
export let className = "";

//made compatible even if icon name passed with/wihtout .svg extension
$: icon = icon.replace(/\.svg+$/g, "")
$: size = size ? size : 'sm'

const _source = '/ui/src/content/icons/';

</script>

<style>
  object {touch-action: none !important; pointer-events: none;}
  .sm {
    width: 1vw;
  }

  .md {
    width: 1.6vw;
  }

  .lg {
    width: 2.5vw;
  }

  .left {
    margin-right: 5px;
  }

  .right {
    margin-left: 5px;
  }
</style>

<object
  type="image/svg+xml"
  data="{_source}{icon}.svg"
  title=""
  class="{iconAlign} {size} {className}"
  {...$$restProps}>
</object>
