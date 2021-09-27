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
  object {touch-action: none !important; pointer-events: none; color: inherit; fill:inherit;}
  .sm {
    width: 32px;
    height: 32px;
  }

  .md {
    width: 45px;
    height: 45px;
  }

  .lg {
    width: 90px;
    height: 90px;
  }

  .button-xs {}
  .button-sm {}
  .button-md {}
  .button-lg {width:auto; height: 19px;}

  .left {
    margin-right: 10px;
  }

  .right {
    margin-left: 10px;
  }

</style>


<object
  type="image/svg+xml"
  data="{_source}{icon}.svg"
  title=""
  class="{iconAlign} {size} {className}"
  {...$$restProps}>
</object>
